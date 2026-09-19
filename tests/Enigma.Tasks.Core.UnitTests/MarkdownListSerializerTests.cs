using System;
using System.Linq;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// The other format these lists travel in — forgiving on the way in, canonical on the way out.
/// </summary>
public sealed class MarkdownListSerializerTests
{
    private readonly SequentialIdGenerator _ids = new();
    private readonly MarkdownListSerializer _markdown;
    private readonly ListJsonSerializer _json;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    public MarkdownListSerializerTests()
    {
        ListOperations operations = new(_ids);
        _markdown = new MarkdownListSerializer(operations);
        _json = new ListJsonSerializer(_ids);
    }

    [Fact]
    public void Parse_ReadsTheReferenceMarkdownList()
    {
        TaskList list = _markdown.Parse(TestLists.ReadJudithMarkdown());

        Assert.Equal("Liste Judith", list.Name);
        Assert.Equal(
            ["Habits", "Dormir", "Change / bain", "Pharmacie", "Jouets", "Manger", "Promener", "Autre"],
            list.Categories.Select(category => category.Name));
        Assert.Equal(
            [16, 13, 6, 10, 4, 18, 13, 7],
            list.Categories.Select(category => category.Items.Count));
        Assert.Equal(87, ListProgress.Of(list).Total);
        Assert.Equal(0, ListProgress.Of(list).Done);
    }

    [Fact]
    public void Write_ReproducesTheReferenceMarkdownExactly()
    {
        string expected = TestLists.ReadJudithMarkdown();

        string actual = MarkdownListSerializer.Write(_markdown.Parse(expected));

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Write_IsIdempotent()
    {
        string once = MarkdownListSerializer.Write(_markdown.Parse(TestLists.ReadJudithMarkdown()));

        Assert.Equal(once, MarkdownListSerializer.Write(_markdown.Parse(once)));
    }

    [Fact]
    public void Markdown_CarriesEverythingButTheIdentifiers()
    {
        TaskList original = _json.Deserialize(TestLists.ReadJudithJson());

        TaskList through = _markdown.Parse(MarkdownListSerializer.Write(original));

        Assert.Equal(Shape(original), Shape(through));
        Assert.NotEqual(original.Categories[0].Id, through.Categories[0].Id);
    }

    [Fact]
    public void Write_MarksTickedItemsWithAnX()
    {
        string markdown = MarkdownListSerializer.Write(TestLists.Sample(_ids));

        Assert.Equal(
            "# Essai\n\n## Habits\n\n- [ ] Bodys\n- [x] Chaussettes\n\n## Dormir\n\n- [ ] Doudou\n",
            markdown);
    }

    [Theory]
    [InlineData("* Bodys")]
    [InlineData("+ Bodys")]
    [InlineData("- Bodys")]
    [InlineData("-   [ ]   Bodys")]
    public void Parse_AcceptsEveryBulletShape(string bullet)
    {
        TaskList list = _markdown.Parse("# L\n\n## Habits\n\n" + bullet + "\n");

        Assert.Equal("Bodys", Assert.Single(list.Categories[0].Items).Text);
    }

    [Fact]
    public void Parse_AcceptsWindowsAndOldMacLineEndings()
    {
        TaskList windows = _markdown.Parse("# L\r\n\r\n## C\r\n\r\n- [x] A\r\n- [ ] B\r\n");
        TaskList mac = _markdown.Parse("# L\r\r## C\r\r- [x] A\r- [ ] B\r");

        foreach (TaskList list in (TaskList[])[windows, mac])
        {
            Assert.Equal("L", list.Name);
            Assert.Equal(["A", "B"], Assert.Single(list.Categories).Items.Select(item => item.Text));
            Assert.True(list.Categories[0].Items[0].Done);
        }
    }

    [Fact]
    public void Parse_AcceptsDeeperHeadingsAsCategories()
    {
        TaskList list = _markdown.Parse("# L\n\n### Habits\n\n- A\n\n#### Dormir\n\n- B\n");

        Assert.Equal(["Habits", "Dormir"], list.Categories.Select(category => category.Name));
    }

    [Fact]
    public void Parse_IgnoresProseAroundTheList()
    {
        TaskList list = _markdown.Parse("""
            Voici la liste pour le week-end.

            # Liste

            Ne pas oublier le doudou #important

            ## Habits

            - [ ] Bodys

            Merci !
            """);

        Assert.Equal("Liste", list.Name);
        Assert.Equal("Bodys", Assert.Single(Assert.Single(list.Categories).Items).Text);
    }

    [Fact]
    public void Parse_PutsItemsWrittenBeforeAnyHeadingInTheLooseCategory()
    {
        TaskList list = _markdown.Parse("- [ ] Bodys\n- [x] Pulls\n");

        Assert.Equal(ListSchema.DefaultListName, list.Name);
        Assert.Equal(ListSchema.LooseCategoryName, Assert.Single(list.Categories).Name);
        Assert.Equal(2, list.Categories[0].Items.Count);
    }

    [Fact]
    public void Parse_NamesAHeadinglessCategory()
    {
        TaskList list = _markdown.Parse("# L\n\n##\n\n- A\n");

        Assert.Equal(ListSchema.DefaultCategoryName, Assert.Single(list.Categories).Name);
    }

    [Fact]
    public void Parse_KeepsOnlyTheFirstTitle()
    {
        TaskList list = _markdown.Parse("# Premier\n\n## C\n\n- A\n\n# Second\n");

        Assert.Equal("Premier", list.Name);
    }

    [Fact]
    public void Parse_SkipsABulletWithNoLabel()
    {
        TaskList list = _markdown.Parse("# L\n\n## C\n\n- [ ] \n- A\n");

        Assert.Equal("A", Assert.Single(list.Categories[0].Items).Text);
    }

    [Fact]
    public void Parse_RefusesTextThatHoldsNoList()
    {
        ListValidationException exception = Assert.Throws<ListValidationException>(
            () => _markdown.Parse("Rien à voir ici."));

        Assert.Equal("empty-markdown", exception.Errors[0].Code);
        Assert.StartsWith("Aucune liste trouvée", exception.Message, StringComparison.Ordinal);

        Assert.Throws<ListValidationException>(() => _markdown.Parse(string.Empty));
        Assert.Throws<ListValidationException>(() => _markdown.Parse(null));
    }

    private static string Shape(TaskList list)
        => list.Name + "\n" + string.Join(
            "\n",
            list.Categories.Select(category =>
                $"{category.Name}: {string.Join(", ", category.Items.Select(item => $"{item.Text}={item.Done}"))}"));
}
