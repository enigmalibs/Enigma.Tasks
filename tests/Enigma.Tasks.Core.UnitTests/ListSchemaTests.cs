using Enigma.Tasks.Core.Model;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// Guards the constants that define the file format, and doubles as the smoke test proving the
/// solution builds and the test runner works.
/// </summary>
public sealed class ListSchemaTests
{
    [Fact]
    public void Version_IsTheFormatTheWebAppWrites()
        => Assert.Equal(1, ListSchema.Version);

    [Fact]
    public void Defaults_MatchTheWebAppStrings()
    {
        Assert.Equal("Nouvelle liste", ListSchema.DefaultListName);
        Assert.Equal("Nouvelle catégorie", ListSchema.DefaultCategoryName);
        Assert.Equal("Sans catégorie", ListSchema.LooseCategoryName);
    }
}
