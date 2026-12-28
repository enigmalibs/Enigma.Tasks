using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using Enigma.Tasks.Core.Resources;
using Enigma.Tasks.Core.Settings;
using Npgsql;

namespace Enigma.Tasks.Core.Storage.Remote;

/// <summary>
/// Turns connection settings into the string Npgsql reads, and pasted strings into settings.
/// </summary>
/// <remarks>
/// Every value goes through <see cref="NpgsqlConnectionStringBuilder"/>, which quotes it: a password
/// holding <c>;</c> or <c>=</c> substituted into text would break the string, or add keys to it.
/// </remarks>
public static class PostgresConnectionString
{
    /// <summary>
    /// What stands for the password in a connection string that is shown.
    /// </summary>
    public const string PasswordPlaceholder = "%password%";

    /// <summary>
    /// Looks for the first thing wrong with a connection.
    /// </summary>
    /// <param name="settings">The connection.</param>
    /// <returns>A sentence to show, or <see langword="null"/> when nothing is wrong.</returns>
    public static string? Check(RemoteDatabaseSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (string.IsNullOrWhiteSpace(settings.Host) || settings.Host.Any(char.IsWhiteSpace))
        {
            return CoreText.HostMissing;
        }

        if (settings.Port is < 1 or > 65535)
        {
            return CoreText.BadPort;
        }

        if (string.IsNullOrWhiteSpace(settings.Database))
        {
            return CoreText.DatabaseMissing;
        }

        if (string.IsNullOrWhiteSpace(settings.Username))
        {
            return CoreText.UsernameMissing;
        }

        return CheckParameters(settings.Parameters);
    }

    /// <summary>
    /// Assembles the connection string.
    /// </summary>
    /// <param name="settings">The connection; <see cref="Check"/> finds nothing wrong with it.</param>
    /// <param name="password">The password; left out when empty.</param>
    /// <returns>The string, which holds the password: never show or log it.</returns>
    /// <exception cref="ArgumentException">Something is wrong with <paramref name="settings"/>.</exception>
    public static string Build(RemoteDatabaseSettings settings, string password)
    {
        ArgumentNullException.ThrowIfNull(password);

        if (Check(settings) is { } problem)
        {
            throw new ArgumentException(problem, nameof(settings));
        }

        NpgsqlConnectionStringBuilder builder = WithDefaults(settings.Parameters);
        builder.Host = settings.Host;
        builder.Port = settings.Port;
        builder.Database = settings.Database;
        builder.Username = settings.Username;

        // Without a checked certificate anybody on the way can answer as the server, and has the password if
        // it is sent as it is: SCRAM proves it is known without giving it away.
        if (builder.SslMode < SslMode.VerifyCA && string.IsNullOrEmpty(builder.RequireAuth))
        {
            builder.RequireAuth = "ScramSHA256";
        }

        if (password.Length > 0)
        {
            builder.Password = password;
        }

        return builder.ConnectionString;
    }

    /// <summary>
    /// Writes a connection as text to show and edit, with <see cref="PasswordPlaceholder"/> where the
    /// password goes. <see cref="TryParse"/> reads it back.
    /// </summary>
    /// <param name="settings">The connection.</param>
    /// <returns>The text, empty when there is no connection yet. It never holds a password.</returns>
    public static string ToTemplate(RemoteDatabaseSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (string.IsNullOrWhiteSpace(settings.Host))
        {
            return "";
        }

        NpgsqlConnectionStringBuilder builder = new()
        {
            Host = settings.Host,
            Port = settings.Port,
            Database = settings.Database,
            Username = settings.Username,
            Password = PasswordPlaceholder,
        };

        return string.IsNullOrEmpty(settings.Parameters)
            ? builder.ConnectionString
            : builder.ConnectionString + ";" + settings.Parameters;
    }

    /// <summary>
    /// Tells how a connection is protected, the default included.
    /// </summary>
    /// <param name="settings">The connection; <see cref="Check"/> finds nothing wrong with it.</param>
    /// <returns>The mode <see cref="Build"/> uses.</returns>
    internal static SslMode EffectiveSslMode(RemoteDatabaseSettings settings)
        => WithDefaults(settings.Parameters).SslMode;

    /// <summary>
    /// Says which tables a connection leads to, whoever connects and however.
    /// </summary>
    /// <param name="settings">The connection; <see cref="Check"/> finds nothing wrong with it.</param>
    /// <returns>The server, the database and, when the parameters name one, the schema.</returns>
    internal static string Describe(RemoteDatabaseSettings settings)
    {
        NpgsqlConnectionStringBuilder builder = WithDefaults(settings.Parameters);

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{settings.Host.ToLowerInvariant()}:{settings.Port}/{settings.Database}")
            + (string.IsNullOrEmpty(builder.SearchPath) ? "" : "?" + builder.SearchPath)
            + (string.IsNullOrEmpty(builder.Options) ? "" : "?" + builder.Options);
    }

    /// <summary>
    /// Reads a pasted connection string: a <c>postgresql://</c> URI or Npgsql's <c>Key=Value;</c> syntax.
    /// </summary>
    /// <param name="text">The pasted text.</param>
    /// <param name="import">What it says, when it was understood.</param>
    /// <param name="problem">A sentence to show, when it was not.</param>
    /// <returns><see langword="true"/> when the text was understood.</returns>
    public static bool TryParse(
        string? text,
        [NotNullWhen(true)] out PostgresConnectionImport? import,
        [NotNullWhen(false)] out string? problem)
    {
        string trimmed = text?.Trim() ?? "";

        import = IsUri(trimmed) ? ReadUri(trimmed) : ReadKeyValues(trimmed);
        problem = import is null ? CoreText.ConnectionNotUnderstood : null;

        return import is not null;
    }

    /// <summary>
    /// Reads a connection string that was just pasted into a box that shows its text, when the text has to
    /// be replaced by <see cref="ToTemplate"/>: it is a URI, or holds something that must not stay on
    /// screen or will not be saved.
    /// </summary>
    /// <param name="before">What the box held.</param>
    /// <param name="after">What it holds now.</param>
    /// <param name="import">What the text says, when it has to be replaced.</param>
    /// <returns>
    /// <see langword="false"/> when nothing has to be done, and also after a single keystroke: rewriting a
    /// text under the hands of somebody typing it would be worse than waiting for them to finish.
    /// </returns>
    public static bool TryReadPaste(
        string? before,
        string? after,
        [NotNullWhen(true)] out PostgresConnectionImport? import)
    {
        import = null;
        string pasted = after ?? "";

        if (CountInserted(before ?? "", pasted) < 2 || !TryParse(pasted, out PostgresConnectionImport? read, out _))
        {
            return false;
        }

        if (read.Password is not null || read.Ignored.Count > 0 || IsUri(pasted.Trim()))
        {
            import = read;
        }

        return import is not null;
    }

    private static bool IsUri(string text)
        => text.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
            text.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Counts the characters one edit put in, between what stayed on its left and on its right.
    /// </summary>
    private static int CountInserted(string before, string after)
    {
        int shorter = Math.Min(before.Length, after.Length);
        int left = 0;

        while (left < shorter && before[left] == after[left])
        {
            left++;
        }

        int right = 0;

        while (right < shorter - left && before[^(right + 1)] == after[^(right + 1)])
        {
            right++;
        }

        return after.Length - left - right;
    }

    private static NpgsqlConnectionStringBuilder WithDefaults(string? parameters)
    {
        NpgsqlConnectionStringBuilder defaults = new()
        {
            // Npgsql's own default neither requires encryption nor checks who answers.
            SslMode = SslMode.VerifyFull,

            // Never used here, and trying it loads a library Android and many Linux machines lack.
            GssEncryptionMode = GssEncryptionMode.Disable,
            ApplicationName = "Enigma.Tasks",
        };

        // A key given twice takes its last value, so the parameters win over the defaults.
        return new NpgsqlConnectionStringBuilder(defaults.ConnectionString + ";" + parameters);
    }

    /// <summary>
    /// Finds which of the parameters is refused, by trying them one at a time.
    /// </summary>
    private static string DescribeRefused(string? parameters)
    {
        DbConnectionStringBuilder pairs = [];

        try
        {
            pairs.ConnectionString = parameters;
        }
        catch (ArgumentException)
        {
            return CoreText.ParametersNotUnderstood;
        }

        foreach (string name in pairs.Keys)
        {
            try
            {
                _ = new NpgsqlConnectionStringBuilder { [name] = pairs[name] };
            }
            catch (Exception exception) when (exception is ArgumentException or FormatException)
            {
                return CoreText.ParameterRefused(name);
            }
        }

        return CoreText.ParametersNotUnderstood;
    }

    private static string? CheckParameters(string? parameters)
    {
        NpgsqlConnectionStringBuilder parsed;

        try
        {
            parsed = new NpgsqlConnectionStringBuilder(parameters);
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException)
        {
            return DescribeRefused(parameters);
        }

        bool setsAField = parsed.Host is not null ||
            parsed.Database is not null ||
            parsed.Username is not null ||
            parsed.Password is not null ||
            parsed.Passfile is not null;

        if (setsAField)
        {
            return CoreText.ParameterTwice;
        }

        // The parameters go to the settings file, which is plain text.
        return parsed.SslPassword is not null
            ? CoreText.SslPasswordRefused
            : null;
    }

    private static PostgresConnectionImport? ReadUri(string text)
    {
        if (!Uri.TryCreate(text, UriKind.Absolute, out Uri? uri) || uri.Host.Length == 0)
        {
            return null;
        }

        string[] user = uri.UserInfo.Split(':', 2);
        NpgsqlConnectionStringBuilder extras = new();
        List<string> ignored = [];

        foreach (string pair in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = pair.Split('=', 2);
            string name = Uri.UnescapeDataString(parts[0]);
            string value = parts.Length == 2 ? Uri.UnescapeDataString(parts[1]) : "";

            if (!TryCarryOver(extras, name, value))
            {
                ignored.Add(name);
            }
        }

        RemoteDatabaseSettings settings = new()
        {
            // An IPv6 address is in brackets in a URI, and only there.
            Host = uri.Host.Trim('[', ']'),
            Port = uri.Port == -1 ? RemoteDatabaseSettings.DefaultPort : uri.Port,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(user[0]),
            Parameters = NullIfEmpty(extras.ConnectionString),
        };

        return new PostgresConnectionImport(
            settings,
            user.Length == 2 ? ReadPassword(Uri.UnescapeDataString(user[1])) : null,
            ignored);
    }

    private static bool TryCarryOver(NpgsqlConnectionStringBuilder extras, string name, string value)
    {
        try
        {
            switch (name)
            {
                case "sslmode":
                    return TryCarryOverSslMode(extras, value);

                case "channel_binding" when Enum.TryParse(value, ignoreCase: true, out ChannelBinding binding) &&
                    Enum.IsDefined(binding):
                    extras.ChannelBinding = binding;
                    return true;

                case "options":
                    extras.Options = value;
                    return true;

                case "application_name":
                    extras.ApplicationName = value;
                    return true;

                case "connect_timeout" when int.TryParse(
                    value,
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out int seconds):
                    extras.Timeout = seconds;
                    return true;

                default:
                    return false;
            }
        }
        catch (ArgumentException)
        {
            // The property refused the value.
            return false;
        }
    }

    private static bool TryCarryOverSslMode(NpgsqlConnectionStringBuilder extras, string value)
    {
        SslMode? mode = value switch
        {
            "verify-ca" => SslMode.VerifyCA,
            "disable" => SslMode.Disable,
            "allow" => SslMode.Allow,
            "prefer" => SslMode.Prefer,
            _ => null,
        };

        if (mode is { } known)
        {
            extras.SslMode = known;
            return true;
        }

        // The default is at least as strict as these two, so there is nothing to carry over.
        return value is "require" or "verify-full";
    }

    private static PostgresConnectionImport? ReadKeyValues(string text)
    {
        NpgsqlConnectionStringBuilder builder;

        try
        {
            builder = new NpgsqlConnectionStringBuilder(text);
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(builder.Host))
        {
            return null;
        }

        RemoteDatabaseSettings settings = new()
        {
            Host = builder.Host,
            Port = builder.Port,
            Database = builder.Database ?? "",
            Username = builder.Username ?? "",
        };
        bool isTemplate = IsPlaceholder(builder.Password);
        string? password = ReadPassword(builder.Password);

        // The client key's password: there is no safe place for it, so it is left out, and its name is said.
        string[] ignored = builder.SslPassword is null ? [] : ["SSL Password"];

        foreach (string key in (string[])["Host", "Port", "Database", "Username", "Password", "Passfile", "SSL Password"])
        {
            builder.Remove(key);
        }

        // As in a URI: Require does not check the certificate, and the default does. In a string this
        // application wrote, somebody chose it: it is the only place left to say so.
        if (builder.SslMode is SslMode.Require && !isTemplate)
        {
            builder.Remove("SSL Mode");
        }

        return new PostgresConnectionImport(
            settings with { Parameters = NullIfEmpty(builder.ConnectionString) },
            password,
            ignored);
    }

    private static bool IsPlaceholder(string? text)
        => string.Equals(text, PasswordPlaceholder, StringComparison.OrdinalIgnoreCase);

    private static string? ReadPassword(string? text) => IsPlaceholder(text) ? null : NullIfEmpty(text);

    private static string? NullIfEmpty(string? text) => string.IsNullOrEmpty(text) ? null : text;
}
