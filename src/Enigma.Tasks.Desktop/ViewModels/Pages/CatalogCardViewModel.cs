using System;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Desktop.ViewModels.Pages;

/// <summary>
/// One catalog on the catalogs page.
/// </summary>
public sealed class CatalogCardViewModel : ViewModelBase
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="entry">The catalog.</param>
    /// <param name="page">The page it is on, which does the work.</param>
    public CatalogCardViewModel(WorkspaceEntry entry, CatalogsPageViewModel page)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(page);

        Entry = entry;

        OpenCommand = new AsyncRelayCommand(() => page.OpenAsync(this));
        NewListCommand = new RelayCommand(() => page.StartList(this));
        RenameCommand = new AsyncRelayCommand(() => page.RenameAsync(this));
        DuplicateCommand = new AsyncRelayCommand(() => page.DuplicateAsync(this));
        ExportJsonCommand = new AsyncRelayCommand(() => page.ExportAsync(this, ListFormat.Json));
        ExportMarkdownCommand = new AsyncRelayCommand(() => page.ExportAsync(this, ListFormat.Markdown));
        DeleteCommand = new AsyncRelayCommand(() => page.DeleteAsync(this));
    }

    /// <summary>Gets the catalog.</summary>
    public WorkspaceEntry Entry { get; }

    /// <summary>Gets the catalog's name.</summary>
    public string Name => Entry.List.Name;

    /// <summary>Gets how many categories and items it holds.</summary>
    public string Composition
        => Messages.Composition(Entry.List.Categories.Count, ListProgress.Of(Entry.List).Total);

    /// <summary>Gets the command that opens the catalog to edit it.</summary>
    public AsyncRelayCommand OpenCommand { get; }

    /// <summary>Gets the command that picks a new list's items in the catalog.</summary>
    public RelayCommand NewListCommand { get; }

    /// <summary>Gets the command that renames the catalog.</summary>
    public AsyncRelayCommand RenameCommand { get; }

    /// <summary>Gets the command that copies the catalog.</summary>
    public AsyncRelayCommand DuplicateCommand { get; }

    /// <summary>Gets the command that writes the catalog out as JSON.</summary>
    public AsyncRelayCommand ExportJsonCommand { get; }

    /// <summary>Gets the command that writes the catalog out as Markdown.</summary>
    public AsyncRelayCommand ExportMarkdownCommand { get; }

    /// <summary>Gets the command that deletes the catalog, after asking.</summary>
    public AsyncRelayCommand DeleteCommand { get; }
}
