using System;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage.Remote;
using Npgsql;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// The fields, the pasted strings, and what they become.
/// </summary>
public sealed class PostgresConnectionStringTests
{
    private const string NeonUri =
        "postgresql://alex:p%40ss%3Bword@ep-cool-darkness-a1b2c3d4-pooler.eu-central-1.aws.neon.tech/neondb" +
        "?sslmode=require&channel_binding=require";

    private const string NamedTwice =
        "The connection's other parameters cannot name the host, the database, the user name or the password a second time.";

    private static readonly RemoteDatabaseSettings _valid = new()
    {
        Host = "db.example.org",
        Port = 6543,
        Database = "tasks",
        Username = "alex",
    };

    [Fact]
    public void Build_KeepsAPasswordFullOfSeparators()
    {
        const string Password = "p;a'ss=\"w=d";

        Assert.Equal(Password, new NpgsqlConnectionStringBuilder(PostgresConnectionString.Build(_valid, Password)).Password);
    }

    [Fact]
    public void Build_StartsFromStrictDefaults()
    {
        NpgsqlConnectionStringBuilder built = new(PostgresConnectionString.Build(_valid, ""));

        Assert.Equal(SslMode.VerifyFull, built.SslMode);
        Assert.Equal(GssEncryptionMode.Disable, built.GssEncryptionMode);
        Assert.Equal("Enigma.Tasks", built.ApplicationName);
        Assert.Null(built.Password);
    }

    [Fact]
    public void Build_LetsTheParametersWinOverTheDefaultsAndTheFieldsOverAll()
    {
        NpgsqlConnectionStringBuilder built = new(PostgresConnectionString.Build(
            _valid with { Parameters = "SSL Mode=Require;Timeout=5;Port=1" },
            "secret"));

        Assert.Equal(SslMode.Require, built.SslMode);
        Assert.Equal(5, built.Timeout);
        Assert.Equal("db.example.org", built.Host);
        Assert.Equal(6543, built.Port);
        Assert.Equal("tasks", built.Database);
        Assert.Equal("alex", built.Username);
    }

    [Theory]
    [InlineData(null, SslMode.VerifyFull)]
    [InlineData("Timeout=5", SslMode.VerifyFull)]
    [InlineData("SSL Mode=Require", SslMode.Require)]
    [InlineData("sslmode=disable", SslMode.Disable)]
    [InlineData("SSL Mode=", SslMode.Prefer)]
    public void EffectiveSslMode_IsTheOneBuildUses(string? parameters, SslMode expected)
    {
        RemoteDatabaseSettings settings = _valid with { Parameters = parameters };

        Assert.Equal(expected, PostgresConnectionString.EffectiveSslMode(settings));
        Assert.Equal(expected, new NpgsqlConnectionStringBuilder(PostgresConnectionString.Build(settings, "x")).SslMode);
    }

    [Theory]
    [InlineData("SSL Mode=Disable", "ScramSHA256")]
    [InlineData("SSL Mode=Allow", "ScramSHA256")]
    [InlineData("SSL Mode=Prefer", "ScramSHA256")]
    [InlineData("SSL Mode=", "ScramSHA256")]
    [InlineData("SSL Mode=Require", "ScramSHA256")]
    [InlineData("SSL Mode=Require;Require Auth=", "ScramSHA256")]
    [InlineData("SSL Mode=Require;Require Auth=MD5", "MD5")]
    [InlineData("SSL Mode=VerifyCA", null)]
    [InlineData("SSL Mode=VerifyFull", null)]
    [InlineData(null, null)]
    public void Build_DemandsScramWhereTheCertificateIsNotChecked(string? parameters, string? expected)
        => Assert.Equal(
            expected,
            new NpgsqlConnectionStringBuilder(
                PostgresConnectionString.Build(_valid with { Parameters = parameters }, "secret")).RequireAuth);

    [Fact]
    public void Build_RefusesWhatCheckRefuses()
        => Assert.Throws<ArgumentException>(() => PostgresConnectionString.Build(_valid with { Host = "" }, "secret"));

    [Theory]
    [InlineData("", 5432, "d", "u", "The connection string needs the server's host name: Host=…")]
    [InlineData("a b", 5432, "d", "u", "The connection string needs the server's host name: Host=…")]
    [InlineData("h", 0, "d", "u", "The port must be a number between 1 and 65535.")]
    [InlineData("h", 65536, "d", "u", "The port must be a number between 1 and 65535.")]
    [InlineData("h", 5432, " ", "u", "The connection string needs the database's name: Database=…")]
    [InlineData("h", 5432, "d", "", "The connection string needs the user name: Username=…")]
    [InlineData("h", 5432, "d", "u", null)]
    public void Check_NamesTheFirstProblem(string host, int port, string database, string username, string? expected)
        => Assert.Equal(
            expected,
            PostgresConnectionString.Check(new RemoteDatabaseSettings
            {
                Host = host,
                Port = port,
                Database = database,
                Username = username,
            }));

    [Theory]
    [InlineData("Password=x")]
    [InlineData("host=evil")]
    [InlineData("Database=other")]
    [InlineData("User Id=bob")]
    [InlineData("Passfile=/x")]
    public void Check_KeepsTheFieldsOutOfTheParameters(string parameters)
        => Assert.Equal(NamedTwice, PostgresConnectionString.Check(_valid with { Parameters = parameters }));

    [Theory]
    [InlineData("SSL Password=KEYPASS")]
    [InlineData("SSL Certificate=/c.pfx;sslpassword=KEYPASS")]
    public void Check_RefusesTheClientKeysPassword(string parameters)
        => Assert.Equal(
            "SSL Password cannot be used: it would be saved in clear.",
            PostgresConnectionString.Check(_valid with { Parameters = parameters }));

    [Theory]
    [InlineData("NotAKeyword=1", "\"notakeyword\" is not a known parameter, or its value is not valid.")]
    [InlineData("Multiplexing=false", "\"multiplexing\" is not a known parameter, or its value is not valid.")]
    [InlineData("Keepalive=30;Timeout=soon", "\"timeout\" is not a known parameter, or its value is not valid.")]
    [InlineData("nonsense", "the other parameters are not understood. Write them like this: Name=value;Name=value")]
    public void Check_NamesTheParameterNpgsqlRefuses(string parameters, string problem)
        => Assert.Equal(
            "The connection string: " + problem,
            PostgresConnectionString.Check(_valid with { Parameters = parameters }));

    [Fact]
    public void TryParse_ReadsNeonsUri()
    {
        PostgresConnectionImport import = Parse(NeonUri);

        Assert.Equal("ep-cool-darkness-a1b2c3d4-pooler.eu-central-1.aws.neon.tech", import.Settings.Host);
        Assert.Equal(5432, import.Settings.Port);
        Assert.Equal("neondb", import.Settings.Database);
        Assert.Equal("alex", import.Settings.Username);
        Assert.Equal("p@ss;word", import.Password);
        Assert.Empty(import.Ignored);

        NpgsqlConnectionStringBuilder parameters = new(import.Settings.Parameters);
        Assert.Equal(ChannelBinding.Require, parameters.ChannelBinding);
        Assert.DoesNotContain("SSL Mode", import.Settings.Parameters, StringComparison.OrdinalIgnoreCase);
        Assert.Null(PostgresConnectionString.Check(import.Settings));
    }

    [Fact]
    public void TryParse_ReadsAUriWithAPortAndAnUnknownParameter()
    {
        PostgresConnectionImport import = Parse("postgres://u@h:6543/d?sslmode=disable&foo=bar");

        Assert.Equal(6543, import.Settings.Port);
        Assert.Null(import.Password);
        Assert.Equal(SslMode.Disable, new NpgsqlConnectionStringBuilder(import.Settings.Parameters).SslMode);
        Assert.Equal(["foo"], import.Ignored);
    }

    [Fact]
    public void TryParse_CarriesOverWhatNpgsqlHasANameFor()
    {
        PostgresConnectionImport import = Parse(
            "POSTGRESQL://u:p@[::1]/d?options=endpoint%3Dabc&application_name=me&connect_timeout=7&sslmode=verify-ca");

        NpgsqlConnectionStringBuilder parameters = new(import.Settings.Parameters);
        Assert.Equal("::1", import.Settings.Host);
        Assert.Equal("endpoint=abc", parameters.Options);
        Assert.Equal("me", parameters.ApplicationName);
        Assert.Equal(7, parameters.Timeout);
        Assert.Equal(SslMode.VerifyCA, parameters.SslMode);
        Assert.Empty(import.Ignored);
    }

    [Fact]
    public void TryParse_IgnoresAValueNpgsqlRefuses()
    {
        PostgresConnectionImport import = Parse(
            "postgres://u@h/d?connect_timeout=99999&channel_binding=maybe&sslmode=sometimes");

        Assert.Null(import.Settings.Parameters);
        Assert.Equal(["connect_timeout", "channel_binding", "sslmode"], import.Ignored);
    }

    [Fact]
    public void TryParse_ReadsNpgsqlsOwnSyntax()
    {
        PostgresConnectionImport import = Parse("Host=h;Port=6543;Database=d;Username=u;Password=p;Timeout=5");

        Assert.Equal(
            new RemoteDatabaseSettings { Host = "h", Port = 6543, Database = "d", Username = "u", Parameters = "Timeout=5" },
            import.Settings);
        Assert.Equal("p", import.Password);
    }

    [Fact]
    public void TryParse_LeavesTheClientKeysPasswordOutAndNamesIt()
    {
        PostgresConnectionImport import = Parse(
            "Host=h;Database=d;Username=u;Password=p;SSL Certificate=/c.pfx;SslPassword=KEYPASS");

        Assert.Equal(
            new RemoteDatabaseSettings { Host = "h", Database = "d", Username = "u", Parameters = "SSL Certificate=/c.pfx" },
            import.Settings);
        Assert.Equal("p", import.Password);
        Assert.Equal(["SSL Password"], import.Ignored);
        Assert.Null(PostgresConnectionString.Check(import.Settings));
        Assert.Equal(["sslpassword"], Parse("postgres://u@h/d?sslpassword=KEYPASS").Ignored);
    }

    [Fact]
    public void TryParse_DoesNotLowerTheDefaultForAPastedRequire()
        => Assert.Null(Parse("Host=h;Database=d;Username=u;SSL Mode=Require").Settings.Parameters);

    [Theory]
    [InlineData("postgres://u@h/d", true)]
    [InlineData("postgres://u@h/d?sslmode=require", true)]
    [InlineData("postgres://u@h/d?sslmode=verify-full", true)]
    [InlineData("postgres://u@h/d?sslmode=verify-ca", false)]
    [InlineData("postgres://u@h/d?sslmode=prefer", false)]
    [InlineData("postgres://u@h/d?sslmode=allow", false)]
    [InlineData("postgres://u@h/d?sslmode=disable", false)]
    [InlineData("Host=h;SSL Mode=Require", true)]
    [InlineData("Host=h;SSL Mode=Prefer", false)]
    public void AnImport_SaysWhetherTheServerIsChecked(string text, bool expected)
        => Assert.Equal(expected, Parse(text).ChecksServerIdentity);

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("hello")]
    [InlineData("Timeout=5")]
    [InlineData("postgres://")]
    public void TryParse_RefusesAnythingElse(string? text)
    {
        Assert.False(PostgresConnectionString.TryParse(text, out PostgresConnectionImport? import, out string? problem));
        Assert.Null(import);
        Assert.Equal("This is not a connection string this application understands.", problem);
    }

    [Fact]
    public void AnImport_DoesNotPrintItsPassword()
        => Assert.DoesNotContain("p@ss;word", Parse(NeonUri).ToString(), StringComparison.Ordinal);

    [Theory]
    [InlineData("db.example.org", 5432, null)]
    [InlineData("db.example.org", 6543, null)]
    [InlineData("db.example.org", 5432, "SSL Mode=VerifyCA;Timeout=20")]
    [InlineData("db.example.org", 5432, "SSL Mode=Require")]
    [InlineData("/var/run/post;gres", 5432, null)]
    public void ToTemplate_IsReadBackAsTheSameConnection(string host, int port, string? parameters)
    {
        RemoteDatabaseSettings settings = _valid with { Host = host, Port = port, Parameters = parameters };

        string template = PostgresConnectionString.ToTemplate(settings);
        PostgresConnectionImport import = Parse(template);

        Assert.Contains("Password=%password%", template, StringComparison.Ordinal);
        Assert.Equal(settings, import.Settings);
        Assert.Null(import.Password);
        Assert.Empty(import.Ignored);
    }

    [Fact]
    public void ToTemplate_OfNoConnection_IsEmpty()
        => Assert.Equal("", PostgresConnectionString.ToTemplate(new RemoteDatabaseSettings { ProfileName = "Jo" }));

    [Theory]
    [InlineData("postgresql://u:%password%@h/d", null)]
    [InlineData("postgresql://u:%25password%25@h/d", null)]
    [InlineData("Host=h;Database=d;Username=u;Password=%PASSWORD%", null)]
    [InlineData("Host=h;Database=d;Username=u;Password=%password", "%password")]
    [InlineData("postgresql://u:secret@h/d", "secret")]
    public void TryParse_TakesThePlaceholderForNoPassword(string text, string? expected)
        => Assert.Equal(expected, Parse(text).Password);

    [Theory]
    [InlineData("", "postgresql://u:secret@h/d", true)]
    [InlineData("", "  postgresql://u@h/d", true)]
    [InlineData("", "Host=h;Password=secret", true)]
    [InlineData("Host=h;Password=%password%", "Host=h;Password=secret", true)]
    [InlineData("Host=h;Password=secre", "Host=h;Password=secret", false)]
    [InlineData("Host=h;Password=secret", "Host=h;Password=secre", false)]
    [InlineData("", "Host=h;Username=u;Password=%password%", false)]
    [InlineData("", "Host=h;Username=u;SSL Password=KEYPASS", true)]
    [InlineData("", "hello", false)]
    [InlineData("Host=h;Password=secret", "", false)]
    [InlineData(null, null, false)]
    public void TryReadPaste_TakesWhatMustNotStayOnScreen(string? before, string? after, bool expected)
    {
        Assert.Equal(expected, PostgresConnectionString.TryReadPaste(before, after, out PostgresConnectionImport? import));
        Assert.Equal(expected, import is not null);
    }

    private static PostgresConnectionImport Parse(string text)
    {
        Assert.True(PostgresConnectionString.TryParse(text, out PostgresConnectionImport? import, out string? problem), problem);

        return import;
    }
}
