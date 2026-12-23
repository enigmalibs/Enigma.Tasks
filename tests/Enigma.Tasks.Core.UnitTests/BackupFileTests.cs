using System;
using System.Linq;
using Enigma.Tasks.Core.Backup;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// The backup format: what it looks like, and what is refused.
/// </summary>
public sealed class BackupFileTests
{
    private const string Good = """{ "name": "Good", "categories": [] }""";

    private readonly ListJsonSerializer _json = new(new SequentialIdGenerator());

    [Fact]
    public void Write_IsTheDocumentedFile()
    {
        TaskList groceries = new("Épicerie", [new TaskCategory("c1", "Fruit", [new TaskItem("i1", "Pommes \"Gala\"", true)])]);

        Assert.Equal(
            """
            {
              "format": "enigma-tasks-backup",
              "version": 1,
              "lists": [
                {
                  "schemaVersion": 1,
                  "name": "Épicerie",
                  "categories": [
                    {
                      "id": "c1",
                      "name": "Fruit",
                      "items": [
                        {
                          "id": "i1",
                          "text": "Pommes \"Gala\"",
                          "done": true
                        }
                      ]
                    }
                  ]
                }
              ],
              "catalogs": []
            }
            """.ReplaceLineEndings("\n"),
            BackupFile.Write(new BackupContent([groceries], [])));
    }

    [Fact]
    public void WhatIsWritten_IsReadBack_TicksIncluded()
    {
        TaskList judith = _json.Deserialize(TestLists.ReadJudithJson());
        TaskList other = new("Other", [new TaskCategory("c", "C", [new TaskItem("i", "I", true)])]);

        BackupContent read = BackupFile.Read(BackupFile.Write(new BackupContent([judith, other], [judith])), _json);

        Assert.Equal(
            new[] { judith, other }.Select(ListJsonSerializer.Serialize),
            read.Lists.Select(ListJsonSerializer.Serialize));
        Assert.Equal(ListJsonSerializer.Serialize(judith), ListJsonSerializer.Serialize(Assert.Single(read.Catalogs)));
    }

    [Theory]
    [InlineData("""{ "format": "enigma-tasks-backup" }""")]
    [InlineData("""{ "format": "enigma-tasks-backup", "version": 1, "lists": [] }""")]
    [InlineData("""{ "catalogs": [], "version": 1, "format": "enigma-tasks-backup", "more": 1 }""")]
    public void WhatIsMissing_IsEmpty(string text)
    {
        BackupContent read = BackupFile.Read(text, _json);

        Assert.Empty(read.Lists);
        Assert.Empty(read.Catalogs);
    }

    [Theory]
    [InlineData("# A list", "backup-not-json", "This file is not JSON.")]
    [InlineData("", "backup-not-json", "This file is not JSON.")]
    [InlineData(Good, "backup-is-a-list", "This file is one list, not a backup: import it from the lists page.")]
    [InlineData("[]", "backup-not-a-backup", "This file is not an Enigma.Tasks backup.")]
    [InlineData("null", "backup-not-a-backup", "This file is not an Enigma.Tasks backup.")]
    [InlineData("{}", "backup-not-a-backup", "This file is not an Enigma.Tasks backup.")]
    [InlineData("""{ "format": 1 }""", "backup-not-a-backup", "This file is not an Enigma.Tasks backup.")]
    [InlineData("""{ "format": "other", "categories": [] }""", "backup-not-a-backup", "This file is not an Enigma.Tasks backup.")]
    [InlineData("""{ "format": "enigma-tasks-backup", "lists": {} }""", "backup-not-a-backup", "This file is not an Enigma.Tasks backup.")]
    [InlineData("""{ "format": "enigma-tasks-backup", "catalogs": null }""", "backup-not-a-backup", "This file is not an Enigma.Tasks backup.")]
    [InlineData("""{ "format": "enigma-tasks-backup", "version": "1" }""", "backup-not-a-backup", "This file is not an Enigma.Tasks backup.")]
    [InlineData("""{ "format": "enigma-tasks-backup", "version": 2 }""", "backup-from-the-future", "This backup was written by a newer version of the application.")]
    [InlineData("""{ "format": "enigma-tasks-backup", "version": 2, "lists": {} }""", "backup-from-the-future", "This backup was written by a newer version of the application.")]
    public void WhatIsNotABackup_IsRefused_WithASentence(string text, string code, string message)
    {
        ListValidationException refusal = Assert.Throws<ListValidationException>(() => BackupFile.Read(text, _json));

        Assert.Equal(message, refusal.Message);
        Assert.Equal(code, Assert.Single(refusal.Errors).Code);
    }

    [Theory]
    [InlineData("lists", 2, "List 3 of the backup: ")]
    [InlineData("catalogs", 0, "Catalog 1 of the backup: ")]
    public void ABadEntry_IsNamedByItsPosition(string property, int index, string start)
    {
        const string Bad = """{ "name": "Bad" }""";
        string entries = string.Join(", ", Enumerable.Repeat(Good, index).Append(Bad).Append(Good));
        ListValidationError own = Assert.Throws<ListValidationException>(() => _json.Deserialize(Bad)).Errors[0];

        ListValidationException refusal = Assert.Throws<ListValidationException>(
            () => BackupFile.Read($$"""{ "format": "enigma-tasks-backup", "{{property}}": [ {{entries}} ] }""", _json));

        ListValidationError error = Assert.Single(refusal.Errors);
        Assert.Equal((own.Code, $"{property}[{index}]", start + own.Message), (error.Code, error.Path, error.Message));
    }
}
