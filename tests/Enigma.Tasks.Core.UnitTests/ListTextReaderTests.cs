using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// What happens when a file is dropped on the window or a list is pasted into the box: the
/// format is worked out from the text itself.
/// </summary>
public sealed class ListTextReaderTests
{
    private readonly ListTextReader _reader;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    public ListTextReaderTests()
    {
        SequentialIdGenerator ids = new();
        ListOperations operations = new(ids);

        _reader = new ListTextReader(new ListJsonSerializer(ids), new MarkdownListSerializer(operations));
    }

    [Theory]
    [InlineData("""{ "categories": [] }""", ListFormat.Json)]
    [InlineData("\n   \t { }", ListFormat.Json)]
    [InlineData("# Liste", ListFormat.Markdown)]
    [InlineData("- [ ] Bodys", ListFormat.Markdown)]
    [InlineData("", ListFormat.Markdown)]
    [InlineData(null, ListFormat.Markdown)]
    public void DetectFormat_ReadsTheFirstCharacterThatMatters(string? text, ListFormat expected)
        => Assert.Equal(expected, ListTextReader.DetectFormat(text));

    [Fact]
    public void Parse_ReadsAJsonList()
    {
        TaskList list = _reader.Parse(TestLists.ReadJudithJson());

        Assert.Equal("Liste Judith", list.Name);
        Assert.Equal(94, ListProgress.Of(list).Total);
    }

    [Fact]
    public void Parse_ReadsAMarkdownList()
    {
        TaskList list = _reader.Parse(TestLists.ReadJudithMarkdown());

        Assert.Equal("Liste Judith", list.Name);
        Assert.Equal(87, ListProgress.Of(list).Total);
    }

    [Fact]
    public void Parse_OfBrokenJson_ReportsTheJsonProblemRatherThanTheMarkdownOne()
    {
        ListValidationException exception = Assert.Throws<ListValidationException>(
            () => _reader.Parse("{ \"categories\": ["));

        Assert.Equal("bad-json", exception.Errors[0].Code);
    }
}
