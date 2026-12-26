using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using Enigma.Tasks.Core.Services;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// Collections of ViewModels that follow their models in place.
/// </summary>
public sealed class ObservableCollectionExtensionsTests
{
    private readonly Model[] _models = [.. "ABCDE".Select(name => new Model(name.ToString()))];
    private readonly ObservableCollection<Row> _rows = [];
    private readonly List<NotifyCollectionChangedAction> _changes = [];

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    public ObservableCollectionExtensionsTests()
    {
        Sync(_models);
        _rows.CollectionChanged += (_, e) => _changes.Add(e.Action);
    }

    [Theory]
    [InlineData("ABCDE", "")]
    [InlineData("BCDE", "Remove")]
    [InlineData("AE", "Remove Remove Remove")]
    [InlineData("", "Remove Remove Remove Remove Remove")]
    [InlineData("BACDE", "Move")]
    [InlineData("EABCD", "Move")]
    [InlineData("EDCBA", "Move Move Move Move")]
    [InlineData("AXBCDE", "Add")]
    [InlineData("XCAY", "Remove Remove Remove Add Move Add")]
    public void WhatIsStillThere_IsKept_AndNothingElseChanges(string names, string changes)
    {
        Dictionary<string, Row> before = _rows.ToDictionary(row => row.Model.Name);

        Sync([.. names.Select(name => _models.FirstOrDefault(model => model.Name == name.ToString()) ?? new Model(name.ToString()))]);

        Assert.Equal(names, string.Concat(_rows.Select(row => row.Model.Name)));
        Assert.Equal(changes, string.Join(' ', _changes));
        Assert.Equal(
            _rows.Select(row => (before.GetValueOrDefault(row.Model.Name) ?? row, before.ContainsKey(row.Model.Name) ? 1 : 0)),
            _rows.Select(row => (row, row.Updates)));
    }

    [Fact]
    public void AModelThatOnlyLooksTheSame_IsAnotherOne()
    {
        Row before = _rows[0];

        Sync([new Model("A"), .. _models[1..]]);

        Assert.NotSame(before, _rows[0]);
        Assert.Equal(5, _rows.Count);
    }

    private void Sync(IReadOnlyList<Model> models)
        => _rows.SyncWith(models, row => row.Model, model => new Row(model), row => row.Updates++);

    /// <summary>
    /// Equal to any other of the same name, which must not count.
    /// </summary>
    private sealed record Model(string Name);

    private sealed class Row(Model model)
    {
        public Model Model { get; } = model;

        public int Updates { get; set; }
    }
}
