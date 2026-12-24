using System;
using System.Collections.Generic;
using System.Globalization;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Remote;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Desktop.Resources;

/// <summary>
/// The sentences that take a value — kept beside <see cref="Strings"/>, in the same one place a
/// translation would touch.
/// </summary>
public static class Messages
{
    /// <summary>
    /// Says a list was added.
    /// </summary>
    /// <param name="entry">The list that was added.</param>
    /// <returns>The sentence.</returns>
    public static string Imported(WorkspaceEntry entry)
        => string.Create(
            CultureInfo.CurrentCulture,
            $"\"{entry.List.Name}\" was added to your lists.");

    /// <summary>Says that a catalog was added.</summary>
    /// <param name="entry">The new catalog.</param>
    /// <returns>The message.</returns>
    public static string CatalogImported(WorkspaceEntry entry)
        => string.Create(
            CultureInfo.CurrentCulture,
            $"\"{entry.List.Name}\" was added to your catalogs.");

    /// <summary>
    /// Says how many lists a drop added.
    /// </summary>
    /// <param name="count">How many were added.</param>
    /// <returns>The sentence.</returns>
    public static string ImportedSeveral(int count)
        => string.Create(CultureInfo.CurrentCulture, $"{count} lists were added to your lists.");

    /// <summary>
    /// Says a list was written somewhere.
    /// </summary>
    /// <param name="path">Where it went.</param>
    /// <returns>The sentence.</returns>
    public static string Exported(string path)
        => string.Create(CultureInfo.CurrentCulture, $"Saved to \"{path}\".");

    /// <summary>
    /// Says a list was copied.
    /// </summary>
    /// <param name="entry">The copy.</param>
    /// <returns>The sentence.</returns>
    public static string Duplicated(WorkspaceEntry entry)
        => string.Create(CultureInfo.CurrentCulture, $"\"{entry.List.Name}\" was created.");

    /// <summary>
    /// Says a list was deleted.
    /// </summary>
    /// <param name="name">Its name.</param>
    /// <returns>The sentence.</returns>
    public static string Deleted(string name)
        => string.Create(CultureInfo.CurrentCulture, $"\"{name}\" was deleted.");

    /// <summary>
    /// Warns what deleting a list would take with it.
    /// </summary>
    /// <param name="name">The list's name.</param>
    /// <param name="items">How many items it holds.</param>
    /// <returns>The sentence.</returns>
    public static string ConfirmDeleteList(string name, int items)
        => items switch
        {
            0 => string.Create(CultureInfo.CurrentCulture, $"\"{name}\" is empty. It will be deleted."),
            1 => string.Create(CultureInfo.CurrentCulture, $"\"{name}\" holds 1 item. The whole list will be deleted."),
            _ => string.Create(CultureInfo.CurrentCulture, $"\"{name}\" holds {items} items. The whole list will be deleted."),
        };

    /// <summary>What deleting a catalog takes with it.</summary>
    /// <param name="name">The catalog's name.</param>
    /// <param name="items">How many items it holds.</param>
    /// <returns>The message.</returns>
    public static string ConfirmDeleteCatalog(string name, int items)
        => string.Create(
            CultureInfo.CurrentCulture,
            $"\"{name}\" holds {items} {(items == 1 ? "item" : "items")}. The lists made from it are not affected.");

    /// <summary>
    /// Says an item was deleted, and how to get it back.
    /// </summary>
    /// <param name="text">Its label.</param>
    /// <returns>The sentence.</returns>
    public static string ItemDeleted(string text)
        => string.Create(CultureInfo.CurrentCulture, $"\"{text}\" deleted. Ctrl+Z to undo.");

    /// <summary>
    /// Says a category was deleted, and how to get it back.
    /// </summary>
    /// <param name="name">Its name.</param>
    /// <returns>The sentence.</returns>
    public static string CategoryDeleted(string name)
        => string.Create(CultureInfo.CurrentCulture, $"Category \"{name}\" deleted. Ctrl+Z to undo.");

    /// <summary>
    /// Says something deleted was put back.
    /// </summary>
    /// <param name="label">What came back.</param>
    /// <returns>The sentence.</returns>
    public static string Restored(string label)
        => string.Create(CultureInfo.CurrentCulture, $"\"{label}\" is back.");

    /// <summary>
    /// Warns what deleting a category would take with it.
    /// </summary>
    /// <param name="name">The category's name.</param>
    /// <param name="items">How many items it holds.</param>
    /// <returns>The sentence.</returns>
    public static string ConfirmDeleteCategory(string name, int items)
        => items == 1
            ? string.Create(CultureInfo.CurrentCulture, $"\"{name}\" holds 1 item. It will be deleted with the category.")
            : string.Create(CultureInfo.CurrentCulture, $"\"{name}\" holds {items} items. They will be deleted with the category.");

    /// <summary>
    /// The "12 / 94" a progress indicator shows.
    /// </summary>
    /// <param name="done">How many are ticked.</param>
    /// <param name="total">How many there are.</param>
    /// <returns>The text.</returns>
    public static string Progress(int done, int total)
        => string.Create(CultureInfo.CurrentCulture, $"{done} / {total}");

    /// <summary>How many items there are.</summary>
    /// <param name="count">The number of items.</param>
    /// <returns>The message.</returns>
    public static string Items(int count)
        => string.Create(CultureInfo.CurrentCulture, $"{count} {(count == 1 ? "item" : "items")}");

    /// <summary>The pick page's heading when it adds to a list.</summary>
    /// <param name="listName">The list's name.</param>
    /// <returns>The heading.</returns>
    public static string AddTo(string listName)
        => string.Create(CultureInfo.CurrentCulture, $"Add to \"{listName}\"");

    /// <summary>Says how many items went into a list.</summary>
    /// <param name="count">The number of items.</param>
    /// <param name="listName">The list's name.</param>
    /// <returns>The message.</returns>
    public static string ItemsAdded(int count, string listName)
        => string.Create(CultureInfo.CurrentCulture, $"{Items(count)} added to \"{listName}\".");

    /// <summary>How many items are picked in a catalog.</summary>
    /// <param name="count">The number of items.</param>
    /// <returns>The message.</returns>
    public static string Picked(int count)
        => string.Create(CultureInfo.CurrentCulture, $"{Items(count)} picked");

    /// <summary>
    /// Says how a list is made up.
    /// </summary>
    /// <param name="categories">How many categories it has.</param>
    /// <param name="items">How many items it has.</param>
    /// <returns>The sentence.</returns>
    public static string Composition(int categories, int items)
        => string.Create(
            CultureInfo.CurrentCulture,
            $"{categories} {(categories == 1 ? "category" : "categories")} · {items} {(items == 1 ? "item" : "items")}");

    /// <summary>
    /// Names the file, or the list, something went wrong with, and says what.
    /// </summary>
    /// <param name="fileName">Its name, not its whole path.</param>
    /// <param name="message">What the model layer reported, already in the interface's language.</param>
    /// <returns>The sentence.</returns>
    /// <remarks>
    /// The four places that report a file problem used to format this themselves, which is how a
    /// French fragment survives a translation of everything else. There is one of them now.
    /// </remarks>
    public static string FileProblem(string fileName, string message)
        => string.Create(CultureInfo.CurrentCulture, $"\"{fileName}\": {message}");

    /// <summary>
    /// Says that the lists were read again after a save was refused.
    /// </summary>
    /// <param name="message">Why it was refused, as a sentence.</param>
    /// <returns>The sentences.</returns>
    public static string Reloaded(string message)
        => string.Create(CultureInfo.CurrentCulture, $"{message} The lists were read again.");

    /// <summary>
    /// Adds "and N more" to a problem reported for the first of several files.
    /// </summary>
    /// <param name="head">The sentence about the first file, from <see cref="FileProblem"/>.</param>
    /// <param name="others">How many other files had a problem — at least one.</param>
    /// <returns>The sentence.</returns>
    public static string MoreFiles(string head, int others)
        => string.Create(
            CultureInfo.CurrentCulture,
            $"{head} (and {others} more {(others == 1 ? "file" : "files")})");

    /// <summary>
    /// Says which connection is saved.
    /// </summary>
    /// <param name="username">The user name.</param>
    /// <param name="host">The server.</param>
    /// <param name="database">The database.</param>
    /// <returns>The sentence.</returns>
    public static string RemoteSaved(string username, string host, string database)
        => string.Create(CultureInfo.CurrentCulture, $"{username}@{host}/{database}.");

    /// <summary>
    /// Says what to know about a pasted connection string: a server it does not check, and the parameters
    /// left out.
    /// </summary>
    /// <param name="import">What the string says.</param>
    /// <returns>The sentences, or <see langword="null"/> when there is nothing to say.</returns>
    public static string? RemoteImported(PostgresConnectionImport import)
    {
        ArgumentNullException.ThrowIfNull(import);

        List<string> sentences = [];

        if (!import.ChecksServerIdentity)
        {
            sentences.Add(Strings.RemoteServerNotChecked);
        }

        if (import.Ignored.Count > 0)
        {
            sentences.Add(string.Create(
                CultureInfo.CurrentCulture,
                $"Not carried over: {string.Join(", ", import.Ignored)}."));
        }

        return sentences.Count == 0 ? null : string.Join(' ', sentences);
    }

    /// <summary>
    /// Says that a connection stays because its password could not be deleted.
    /// </summary>
    /// <param name="reason">Why not, as a sentence.</param>
    /// <returns>The sentences.</returns>
    public static string RemoteNotRemoved(string reason)
        => string.Create(CultureInfo.CurrentCulture, $"Nothing was removed: the password is still stored. {reason}");

    /// <summary>
    /// Says what a backup holds.
    /// </summary>
    /// <param name="lists">How many lists.</param>
    /// <param name="catalogs">How many catalogs.</param>
    /// <param name="fileName">The file's name, not its whole path.</param>
    /// <returns>The sentence.</returns>
    public static string BackupExported(int lists, int catalogs, string fileName)
        => string.Create(CultureInfo.CurrentCulture, $"{BackupCounts(lists, catalogs)} written to \"{fileName}\".");

    /// <summary>
    /// Says what a backup added.
    /// </summary>
    /// <param name="lists">How many lists.</param>
    /// <param name="catalogs">How many catalogs.</param>
    /// <returns>The sentence.</returns>
    public static string BackupImported(int lists, int catalogs)
        => string.Create(CultureInfo.CurrentCulture, $"{BackupCounts(lists, catalogs)} added.");

    private static string BackupCounts(int lists, int catalogs)
        => string.Create(
            CultureInfo.CurrentCulture,
            $"{lists} {(lists == 1 ? "list" : "lists")} and {catalogs} {(catalogs == 1 ? "catalog" : "catalogs")}");

    /// <summary>
    /// Asks who to share a list or a catalog with. This sentence and those below suit both.
    /// </summary>
    /// <param name="list">The list's name.</param>
    /// <returns>The text.</returns>
    public static string ShareWith(string list)
        => string.Create(CultureInfo.CurrentCulture, $"Share \"{list}\" with — type their name");

    /// <summary>
    /// Says who a list is shared with, now that somebody was added.
    /// </summary>
    /// <param name="list">The list's name.</param>
    /// <param name="members">Who it is shared with.</param>
    /// <returns>The text.</returns>
    public static string SharedWith(string list, IReadOnlyList<string> members)
        => string.Create(CultureInfo.CurrentCulture, $"\"{list}\" is now shared with {string.Join(", ", members)}.");

    /// <summary>
    /// Says that somebody already had a list.
    /// </summary>
    /// <param name="list">The list's name.</param>
    /// <param name="name">The name, as typed.</param>
    /// <returns>The text.</returns>
    public static string AlreadyShared(string list, string name)
        => string.Create(CultureInfo.CurrentCulture, $"\"{list}\" is already shared with {name}.");

    /// <summary>
    /// Says that nobody has a name, and what it takes to have one.
    /// </summary>
    /// <param name="name">The name, as typed.</param>
    /// <returns>The text.</returns>
    public static string ShareUnknown(string name)
        => string.Create(
            CultureInfo.CurrentCulture,
            $"Nobody called \"{name}\" uses this database yet. They appear once they have opened Enigma.Tasks with that name on the same remote database.");

    /// <summary>
    /// The caption of one's own list that others have too.
    /// </summary>
    /// <param name="members">Who it is shared with.</param>
    /// <returns>The text.</returns>
    public static string SharedWithCaption(IReadOnlyList<string> members)
        => string.Create(CultureInfo.CurrentCulture, $"Shared with {string.Join(", ", members)}");

    /// <summary>
    /// The caption of somebody else's list.
    /// </summary>
    /// <param name="owner">Who it belongs to.</param>
    /// <returns>The text.</returns>
    public static string SharedByCaption(string owner)
        => string.Format(CultureInfo.CurrentCulture, Strings.SharedByFormat, owner);

    /// <summary>
    /// Says on a card who else has a list or a catalog, or who shared it.
    /// </summary>
    /// <param name="sharing">Who has it.</param>
    /// <returns>The text; empty when it is one's own and nobody else has it.</returns>
    public static string SharingCaption(ListSharing sharing)
        => !sharing.IsOwner ? SharedByCaption(sharing.OwnerName)
            : sharing.IsShared ? SharedWithCaption(sharing.Members)
            : string.Empty;

    /// <summary>
    /// Asks before a list is taken back.
    /// </summary>
    /// <param name="list">The list's name.</param>
    /// <returns>The text.</returns>
    public static string StopSharingTitle(string list)
        => string.Create(CultureInfo.CurrentCulture, $"Stop sharing \"{list}\"?");

    /// <summary>
    /// Says what taking a list back does.
    /// </summary>
    /// <param name="members">Who it is shared with.</param>
    /// <returns>The text.</returns>
    public static string StopSharingMessage(IReadOnlyList<string> members)
        => string.Create(CultureInfo.CurrentCulture, $"{string.Join(", ", members)} will no longer see it. It stays with you.");

    /// <summary>
    /// Says that a list could not be taken back, being somebody else's or gone.
    /// </summary>
    /// <param name="list">The list's name.</param>
    /// <returns>The text.</returns>
    public static string NotYours(string list)
        => string.Create(CultureInfo.CurrentCulture, $"\"{list}\" is not yours any more.");

    /// <summary>
    /// Asks before a list is left.
    /// </summary>
    /// <param name="list">The list's name.</param>
    /// <returns>The text.</returns>
    public static string LeaveTitle(string list)
        => string.Create(CultureInfo.CurrentCulture, $"Leave \"{list}\"?");

    /// <summary>
    /// Says what leaving a list does.
    /// </summary>
    /// <param name="owner">Who it belongs to.</param>
    /// <returns>The text.</returns>
    public static string LeaveMessage(string owner)
        => string.Create(CultureInfo.CurrentCulture, $"You will no longer see it. It stays with {owner}, who shared it.");

    /// <summary>
    /// Says that a list was left.
    /// </summary>
    /// <param name="list">The list's name.</param>
    /// <returns>The text.</returns>
    public static string Left(string list)
        => string.Create(CultureInfo.CurrentCulture, $"You left \"{list}\".");
}
