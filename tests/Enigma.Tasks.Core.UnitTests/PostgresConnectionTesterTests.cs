using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Storage.Remote;
using Npgsql;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// What a connection that does not work is reported as. No PostgreSQL server is involved.
/// </summary>
public sealed class PostgresConnectionTesterTests
{
    [Fact]
    public async Task APortNobodyListensOn_IsUnreachable()
    {
        string connectionString = ToAFreedPort();

        RemoteConnectionResult result = await new PostgresConnectionTester()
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
            () => new PostgresConnectionTester().TestAsync(ToAFreedPort(), cancelled.Token));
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
            new RemoteConnectionResult(RemoteConnectionFailure.NotSecure, "The connection could not be secured: bad certificate"),
            PostgresConnectionTester.Describe(new NpgsqlException("outer", new AuthenticationException("bad certificate"))));
        Assert.Equal(
            new RemoteConnectionResult(RemoteConnectionFailure.TimedOut, "The server did not answer in time."),
            PostgresConnectionTester.Describe(new NpgsqlException("outer", new TimeoutException())));
        Assert.Equal(
            RemoteConnectionFailure.Unreachable,
            PostgresConnectionTester.Describe(new NpgsqlException("outer", new IOException("io", new SocketException()))).Failure);
        Assert.Equal(
            new RemoteConnectionResult(RemoteConnectionFailure.Other, "The connection failed: outer"),
            PostgresConnectionTester.Describe(new NpgsqlException("outer", new IOException("inner"))));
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
