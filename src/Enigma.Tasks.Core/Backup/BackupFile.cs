using System;
using System.Buffers;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Serialization;

namespace Enigma.Tasks.Core.Backup;

/// <summary>
/// The backup format: one JSON file with every list and every catalog, each written as its own list file
/// would be.
/// </summary>
/// <remarks>
/// It holds the lists and nothing else: no owner, no member and no date, so two backups of the same lists
/// are the same file.
/// </remarks>
public static class BackupFile
{
    /// <summary>
    /// What the file calls itself, which tells it from a list file.
    /// </summary>
    public const string Format = "enigma-tasks-backup";

    /// <summary>
    /// The newest version of the format this application reads, and the one it writes.
    /// </summary>
    public const int Version = 1;

    /// <summary>
    /// The largest file read, in bytes. Far more than lists ever need, and small enough to refuse a video
    /// picked by mistake.
    /// </summary>
    public const int MaxBytes = 16 * 1024 * 1024;

    /// <summary>
    /// The file name to suggest.
    /// </summary>
    public const string SuggestedName = "Enigma.Tasks backup.json";

    // As the list files are written, so that a list looks the same in both.
    private static readonly JsonWriterOptions WriterOptions = new()
    {
        Indented = true,
        IndentCharacter = ' ',
        IndentSize = 2,
        NewLine = "\n",
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>
    /// Writes a backup.
    /// </summary>
    /// <param name="content">What to write.</param>
    /// <returns>The file's text.</returns>
    public static string Write(BackupContent content)
    {
        ArgumentNullException.ThrowIfNull(content);

        ArrayBufferWriter<byte> buffer = new();

        using (Utf8JsonWriter writer = new(buffer, WriterOptions))
        {
            writer.WriteStartObject();
            writer.WriteString("format", Format);
            writer.WriteNumber("version", Version);
            WriteLists(writer, "lists", content.Lists);
            WriteLists(writer, "catalogs", content.Catalogs);
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    /// <summary>
    /// Reads a backup, all of it or none.
    /// </summary>
    /// <param name="text">The file's text.</param>
    /// <param name="json">Reads each list.</param>
    /// <returns>What the file holds.</returns>
    /// <exception cref="ListValidationException">
    /// The file is not a backup this application can read. The message is the one to show the user.
    /// </exception>
    public static BackupContent Read(string text, ListJsonSerializer json)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(json);

        JsonDocument document;

        try
        {
            document = JsonDocument.Parse(text);
        }
        catch (JsonException)
        {
            throw Refuse("backup-not-json", "This file is not JSON.");
        }

        using (document)
        {
            JsonElement root = document.RootElement;
            CheckHeader(root);

            return new BackupContent(
                ReadLists(root, "lists", "List", json),
                ReadLists(root, "catalogs", "Catalog", json));
        }
    }

    private static void WriteLists(Utf8JsonWriter writer, string property, IReadOnlyList<TaskList> lists)
    {
        writer.WriteStartArray(property);

        foreach (TaskList list in lists)
        {
            // Through the list format's own writer, so that there is only one; parsed again so that the
            // indentation follows the file it is in.
            using JsonDocument document = JsonDocument.Parse(ListJsonSerializer.Serialize(list));
            document.RootElement.WriteTo(writer);
        }

        writer.WriteEndArray();
    }

    private static void CheckHeader(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw NotABackup();
        }

        if (!root.TryGetProperty("format", out JsonElement format))
        {
            throw root.TryGetProperty("categories", out _)
                ? Refuse("backup-is-a-list", "This file is one list, not a backup: import it from the lists page.")
                : NotABackup();
        }

        if (format.ValueKind != JsonValueKind.String || !format.ValueEquals(Format))
        {
            throw NotABackup();
        }

        if (!root.TryGetProperty("version", out JsonElement version))
        {
            return;
        }

        if (version.ValueKind != JsonValueKind.Number)
        {
            throw NotABackup();
        }

        // Before the rest is looked at: a newer version may well hold something else than arrays.
        if (!version.TryGetDouble(out double number) || number > Version)
        {
            throw Refuse(
                "backup-from-the-future",
                "This backup was written by a newer version of the application.");
        }
    }

    private static List<TaskList> ReadLists(JsonElement root, string property, string label, ListJsonSerializer json)
    {
        if (!root.TryGetProperty(property, out JsonElement entries))
        {
            return [];
        }

        if (entries.ValueKind != JsonValueKind.Array)
        {
            throw NotABackup();
        }

        List<TaskList> lists = [];

        foreach (JsonElement entry in entries.EnumerateArray())
        {
            try
            {
                lists.Add(json.Normalize(entry));
            }
            catch (ListValidationException exception)
            {
                throw new ListValidationException(new ListValidationError(
                    exception.Errors[0].Code,
                    string.Create(CultureInfo.InvariantCulture, $"{property}[{lists.Count}]"),
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"{label} {lists.Count + 1} of the backup: {exception.Message}")));
            }
        }

        return lists;
    }

    private static ListValidationException NotABackup()
        => Refuse("backup-not-a-backup", "This file is not an Enigma.Tasks backup.");

    private static ListValidationException Refuse(string code, string message)
        => new(new ListValidationError(code, string.Empty, message));
}
