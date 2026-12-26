using System;
using System.Buffers.Binary;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage.Remote;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// What a connection that does not work is reported as, and what it gives away. No real PostgreSQL server is
/// involved.
/// </summary>
public sealed class PostgresConnectionTesterTests
{
    [Fact]
    public async Task APortNobodyListensOn_IsUnreachable()
    {
        string connectionString = ToAFreedPort();

        RemoteConnectionResult result = await new PostgresConnectionTester(NullLogger<PostgresConnectionTester>.Instance)
            .TestAsync(connectionString, TestContext.Current.CancellationToken);

        Assert.False(result.Succeeded);
        Assert.Equal(RemoteConnectionFailure.Unreachable, result.Failure);
        Assert.DoesNotContain("hunter2", result.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(connectionString, result.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ACancelledTest_Throws()
    {
        using CancellationTokenSource cancelled = new();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => new PostgresConnectionTester(NullLogger<PostgresConnectionTester>.Instance).TestAsync(ToAFreedPort(), cancelled.Token));
    }

    [Theory]
    [InlineData("28P01", RemoteConnectionFailure.Rejected)]
    [InlineData("28000", RemoteConnectionFailure.Rejected)]
    [InlineData("3D000", RemoteConnectionFailure.DatabaseNotFound)]
    [InlineData("53300", RemoteConnectionFailure.Other)]
    public void Classify_ReadsTheServersCode(string sqlState, RemoteConnectionFailure expected)
        => Assert.Equal(expected, PostgresConnectionTester.Classify(sqlState));

    [Theory]
    [InlineData("28P01", RemoteConnectionFailure.Rejected, "The server refused this user name or password.")]
    [InlineData("3D000", RemoteConnectionFailure.DatabaseNotFound, "The server has no database of that name.")]
    [InlineData("53300", RemoteConnectionFailure.Other, "The server answered: too many clients")]
    public void Describe_ReadsAServersAnswer(string sqlState, RemoteConnectionFailure failure, string message)
        => Assert.Equal(
            new RemoteConnectionResult(failure, message),
            PostgresConnectionTester.Describe(new PostgresException("too many clients", "FATAL", "FATAL", sqlState)));

    [Fact]
    public void Describe_LooksThroughTheInnerExceptions()
    {
        Assert.Equal(
            new RemoteConnectionResult(RemoteConnectionFailure.NotSecure, "The connection could not be secured: the server's certificate was refused, or it has none."),
            PostgresConnectionTester.Describe(new NpgsqlException("outer", new AuthenticationException("bad certificate"))));
        Assert.Equal(
            new RemoteConnectionResult(RemoteConnectionFailure.TimedOut, "The server did not answer in time."),
            PostgresConnectionTester.Describe(new NpgsqlException("outer", new TimeoutException())));
        Assert.Equal(
            RemoteConnectionFailure.Unreachable,
            PostgresConnectionTester.Describe(new NpgsqlException("outer", new IOException("io", new SocketException()))).Failure);
        Assert.Equal(
            new RemoteConnectionResult(RemoteConnectionFailure.Other, "The connection failed. Check that the server accepts secure connections; the application's log says more."),
            PostgresConnectionTester.Describe(new NpgsqlException("outer", new IOException("inner"))));
    }

    /// <summary>
    /// The second row shows that the server would get the password, were it not for the rule.
    /// </summary>
    [Theory]
    [InlineData("SSL Mode=Disable", false)]
    [InlineData("SSL Mode=Disable;Require Auth=Password", true)]
    public async Task AServerAskingForThePasswordInClear_OnlyGetsItWhenTheUserAllowsIt(string parameters, bool gets)
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        using TcpListener listener = new(IPAddress.Loopback, 0);
        listener.Start();
        Task<string> received = AskForThePasswordInClearAsync(listener, cancellationToken);
        RemoteDatabaseSettings settings = new()
        {
            Host = "127.0.0.1",
            Port = ((IPEndPoint)listener.LocalEndpoint).Port,
            Database = "d",
            Username = "u",
            Parameters = "Timeout=5;" + parameters,
        };

        RemoteConnectionResult result = await new PostgresConnectionTester(NullLogger<PostgresConnectionTester>.Instance)
            .TestAsync(PostgresConnectionString.Build(settings, "hunter2"), cancellationToken);

        Assert.False(result.Succeeded);
        Assert.DoesNotContain("hunter2", result.Message, StringComparison.Ordinal);
        Assert.Equal(gets, (await received).Contains("hunter2", StringComparison.Ordinal));
    }

    /// <summary>
    /// Plays a server that wants the password as it is, and hangs up once it has an answer.
    /// </summary>
    /// <returns>Everything the client sent after its start-up message.</returns>
    private static async Task<string> AskForThePasswordInClearAsync(
        TcpListener listener,
        CancellationToken cancellationToken)
    {
        using TcpClient client = await listener.AcceptTcpClientAsync(cancellationToken);
        NetworkStream stream = client.GetStream();

        byte[] length = new byte[4];
        await stream.ReadExactlyAsync(length, cancellationToken);
        await stream.ReadExactlyAsync(new byte[BinaryPrimitives.ReadInt32BigEndian(length) - 4], cancellationToken);

        // AuthenticationCleartextPassword.
        await stream.WriteAsync(new byte[] { (byte)'R', 0, 0, 0, 8, 0, 0, 0, 3 }, cancellationToken);

        byte[] answer = new byte[1024];

        try
        {
            return Encoding.UTF8.GetString(answer, 0, await stream.ReadAsync(answer, cancellationToken));
        }
        catch (IOException)
        {
            // The client hung up without an answer.
            return "";
        }
    }

    private static string ToAFreedPort()
    {
        using TcpListener listener = new(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();

        return $"Host=127.0.0.1;Port={port};Database=d;Username=u;Password=hunter2;SSL Mode=Disable;Timeout=3";
    }
}
