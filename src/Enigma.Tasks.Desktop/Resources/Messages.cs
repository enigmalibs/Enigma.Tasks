using System;
using System.Collections.Generic;
using System.Globalization;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Remote;
using Enigma.Tasks.Core.Workspace;
using static Enigma.Tasks.Core.Localization.Localizer;

namespace Enigma.Tasks.Desktop.Resources;

/// <summary>
/// The sentences that take a value — kept beside <see cref="Strings"/>, in both languages too.
/// </summary>
public static class Messages
{
    /// <summary>
    /// Says a list was added.
    /// </summary>
    /// <param name="entry">The list that was added.</param>
    /// <returns>The sentence.</returns>
    public static string Imported(WorkspaceEntry entry)
        => Text(
            $"\"{entry.List.Name}\" was added to your lists.",
            $"« {entry.List.Name} » a été ajoutée à vos listes.");

    /// <summary>Says that a catalog was added.</summary>
    /// <param name="entry">The new catalog.</param>
    /// <returns>The message.</returns>
    public static string CatalogImported(WorkspaceEntry entry)
        => Text(
            $"\"{entry.List.Name}\" was added to your catalogs.",
            $"« {entry.List.Name} » a été ajouté à vos catalogues.");

    /// <summary>
    /// Says how many lists a drop added.
    /// </summary>
    /// <param name="count">How many were added.</param>
    /// <returns>The sentence.</returns>
    public static string ImportedSeveral(int count)
        => Count(
            count,
            $"{count} list was added to your lists.",
            $"{count} lists were added to your lists.",
            $"{count} liste a été ajoutée à vos listes.",
            $"{count} listes ont été ajoutées à vos listes.");

    /// <summary>
    /// Says that the lists are those of the copy, for as long as the remote database gives no answer.
    /// </summary>
    /// <param name="reason">Why it gives none, in a sentence.</param>
    /// <returns>The sentences.</returns>
    public static string Offline(string reason)
        => Text(
            $"Offline. {reason} Your changes are kept on this computer and will be sent later.",
            $"Hors ligne. {reason} Vos modifications sont conservées sur cet ordinateur et seront envoyées plus tard.");

    /// <summary>
    /// Says a list was written somewhere.
    /// </summary>
    /// <param name="path">Where it went.</param>
    /// <returns>The sentence.</returns>
    public static string Exported(string path)
        => Text($"Saved to \"{path}\".", $"Enregistré dans « {path} ».");

    /// <summary>
    /// Says a list was copied.
    /// </summary>
    /// <param name="entry">The copy.</param>
    /// <returns>The sentence.</returns>
    public static string Duplicated(WorkspaceEntry entry)
        => Text($"\"{entry.List.Name}\" was created.", $"« {entry.List.Name} » a été créé.");

    /// <summary>
    /// Says a list was deleted.
    /// </summary>
    /// <param name="name">Its name.</param>
    /// <returns>The sentence.</returns>
    public static string Deleted(string name)
        => Text($"\"{name}\" was deleted.", $"« {name} » a été supprimé.");

    /// <summary>
    /// Warns what deleting a list would take with it.
    /// </summary>
    /// <param name="name">The list's name.</param>
    /// <param name="items">How many items it holds.</param>
    /// <returns>The sentence.</returns>
    public static string ConfirmDeleteList(string name, int items)
        => items == 0
            ? Text($"\"{name}\" is empty. It will be deleted.", $"« {name} » est vide. La liste sera supprimée.")
            : Count(
                items,
                $"\"{name}\" holds {items} item. The whole list will be deleted.",
                $"\"{name}\" holds {items} items. The whole list will be deleted.",
                $"« {name} » contient {items} élément. Toute la liste sera supprimée.",
                $"« {name} » contient {items} éléments. Toute la liste sera supprimée.");

    /// <summary>What deleting a catalog takes with it.</summary>
    /// <param name="name">The catalog's name.</param>
    /// <param name="items">How many items it holds.</param>
    /// <returns>The message.</returns>
    public static string ConfirmDeleteCatalog(string name, int items)
        => Count(
            items,
            $"\"{name}\" holds {items} item. The lists made from it are not affected.",
            $"\"{name}\" holds {items} items. The lists made from it are not affected.",
            $"« {name} » contient {items} élément. Les listes qui en viennent ne changent pas.",
            $"« {name} » contient {items} éléments. Les listes qui en viennent ne changent pas.");

    /// <summary>
    /// Says an item was deleted, and how to get it back.
    /// </summary>
    /// <param name="text">Its label.</param>
    /// <returns>The sentence.</returns>
    public static string ItemDeleted(string text)
        => Text($"\"{text}\" deleted. Ctrl+Z to undo.", $"« {text} » supprimé. Ctrl+Z pour annuler.");

    /// <summary>
    /// Says a category was deleted, and how to get it back.
    /// </summary>
    /// <param name="name">Its name.</param>
    /// <returns>The sentence.</returns>
    public static string CategoryDeleted(string name)
        => Text(
            $"Category \"{name}\" deleted. Ctrl+Z to undo.",
            $"Catégorie « {name} » supprimée. Ctrl+Z pour annuler.");

    /// <summary>
    /// Says something deleted was put back.
    /// </summary>
    /// <param name="label">What came back.</param>
    /// <returns>The sentence.</returns>
    public static string Restored(string label)
        => Text($"\"{label}\" is back.", $"« {label} » a été rétabli.");

    /// <summary>
    /// Warns what deleting a category would take with it.
    /// </summary>
    /// <param name="name">The category's name.</param>
    /// <param name="items">How many items it holds.</param>
    /// <returns>The sentence.</returns>
    public static string ConfirmDeleteCategory(string name, int items)
        => Count(
            items,
            $"\"{name}\" holds {items} item. It will be deleted with the category.",
            $"\"{name}\" holds {items} items. They will be deleted with the category.",
            $"« {name} » contient {items} élément. Il sera supprimé avec la catégorie.",
            $"« {name} » contient {items} éléments. Ils seront supprimés avec la catégorie.");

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
        => Count(count, $"{count} item", $"{count} items", $"{count} élément", $"{count} éléments");

    /// <summary>The pick page's heading when it adds to a list.</summary>
    /// <param name="listName">The list's name.</param>
    /// <returns>The heading.</returns>
    public static string AddTo(string listName)
        => Text($"Add to \"{listName}\"", $"Ajouter à « {listName} »");

    /// <summary>Says how many items went into a list.</summary>
    /// <param name="count">The number of items.</param>
    /// <param name="listName">The list's name.</param>
    /// <returns>The message.</returns>
    public static string ItemsAdded(int count, string listName)
        => Count(
            count,
            $"{count} item added to \"{listName}\".",
            $"{count} items added to \"{listName}\".",
            $"{count} élément ajouté à « {listName} ».",
            $"{count} éléments ajoutés à « {listName} ».");

    /// <summary>How many items are picked in a catalog.</summary>
    /// <param name="count">The number of items.</param>
    /// <returns>The message.</returns>
    public static string Picked(int count)
        => Count(
            count,
            $"{count} item picked",
            $"{count} items picked",
            $"{count} élément choisi",
            $"{count} éléments choisis");

    /// <summary>
    /// Says how a list is made up.
    /// </summary>
    /// <param name="categories">How many categories it has.</param>
    /// <param name="items">How many items it has.</param>
    /// <returns>The sentence.</returns>
    public static string Composition(int categories, int items)
        => Count(
            categories,
            $"{categories} category",
            $"{categories} categories",
            $"{categories} catégorie",
            $"{categories} catégories") + " · " + Items(items);

    /// <summary>
    /// Names the file, or the list, something went wrong with, and says what.
    /// </summary>
    /// <param name="fileName">Its name, not its whole path.</param>
    /// <param name="message">What the model layer reported, already in the interface's language.</param>
    /// <returns>The sentence.</returns>
    /// <remarks>
    /// The four places that report a file problem all go through this one.
    /// </remarks>
    public static string FileProblem(string fileName, string message)
        => Text($"\"{fileName}\": {message}", $"« {fileName} » : {message}");

    /// <summary>
    /// Adds "and N more" to a problem reported for the first of several files.
    /// </summary>
    /// <param name="head">The sentence about the first file, from <see cref="FileProblem"/>.</param>
    /// <param name="others">How many other files had a problem — at least one.</param>
    /// <returns>The sentence.</returns>
    public static string MoreFiles(string head, int others)
        => Count(
            others,
            $"{head} (and {others} more file)",
            $"{head} (and {others} more files)",
            $"{head} (et {others} autre fichier)",
            $"{head} (et {others} autres fichiers)");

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
            string ignored = string.Join(", ", import.Ignored);
            sentences.Add(Text($"Not carried over: {ignored}.", $"Non repris : {ignored}."));
        }

        return sentences.Count == 0 ? null : string.Join(' ', sentences);
    }

    /// <summary>
    /// Says that a connection stays because its password could not be deleted.
    /// </summary>
    /// <param name="reason">Why not, as a sentence.</param>
    /// <returns>The sentences.</returns>
    public static string RemoteNotRemoved(string reason)
        => Text(
            $"Nothing was removed: the password is still stored. {reason}",
            $"Rien n’a été retiré : le mot de passe est toujours enregistré. {reason}");

    /// <summary>
    /// Says that the keyring refused, when it does not say why itself.
    /// </summary>
    /// <param name="command">The program that was run.</param>
    /// <param name="exitCode">What it returned.</param>
    /// <returns>The sentence.</returns>
    public static string KeyringFailed(string command, int exitCode) => Text(
        $"{command} failed with exit code {exitCode}.",
        $"{command} a échoué avec le code {exitCode}.");

    /// <summary>
    /// Says what a backup holds.
    /// </summary>
    /// <param name="lists">How many lists.</param>
    /// <param name="catalogs">How many catalogs.</param>
    /// <param name="fileName">The file's name, not its whole path.</param>
    /// <returns>The sentence.</returns>
    public static string BackupExported(int lists, int catalogs, string fileName)
        => Text(
            $"{BackupCounts(lists, catalogs)} written to \"{fileName}\".",
            $"{BackupCounts(lists, catalogs)} enregistrés dans « {fileName} ».");

    /// <summary>
    /// Says what a backup added.
    /// </summary>
    /// <param name="lists">How many lists.</param>
    /// <param name="catalogs">How many catalogs.</param>
    /// <returns>The sentence.</returns>
    public static string BackupImported(int lists, int catalogs)
        => Text($"{BackupCounts(lists, catalogs)} added.", $"{BackupCounts(lists, catalogs)} ajoutés.");

    private static string BackupCounts(int lists, int catalogs)
        => Count(lists, $"{lists} list", $"{lists} lists", $"{lists} liste", $"{lists} listes") +
            Text(" and ", " et ") +
            Count(catalogs, $"{catalogs} catalog", $"{catalogs} catalogs", $"{catalogs} catalogue", $"{catalogs} catalogues");

    /// <summary>
    /// Asks who to share a list or a catalog with. This sentence and those below suit both.
    /// </summary>
    /// <param name="list">The list's name.</param>
    /// <returns>The text.</returns>
    public static string ShareWith(string list)
        => Text($"Share \"{list}\" with — type their name", $"Partager « {list} » avec — saisissez son nom");

    /// <summary>
    /// Says who a list is shared with, now that somebody was added.
    /// </summary>
    /// <param name="list">The list's name.</param>
    /// <param name="members">Who it is shared with.</param>
    /// <returns>The text.</returns>
    public static string SharedWith(string list, IReadOnlyList<string> members)
        => Text(
            $"\"{list}\" is now shared with {string.Join(", ", members)}.",
            $"« {list} » est maintenant partagé avec {string.Join(", ", members)}.");

    /// <summary>
    /// Says that somebody already had a list.
    /// </summary>
    /// <param name="list">The list's name.</param>
    /// <param name="name">The name, as typed.</param>
    /// <returns>The text.</returns>
    public static string AlreadyShared(string list, string name)
        => Text($"\"{list}\" is already shared with {name}.", $"« {list} » est déjà partagé avec {name}.");

    /// <summary>
    /// Says that nobody has a name, and what it takes to have one.
    /// </summary>
    /// <param name="name">The name, as typed.</param>
    /// <returns>The text.</returns>
    public static string ShareUnknown(string name)
        => Text(
            $"Nobody called \"{name}\" uses this database yet. They appear once they have opened Enigma.Tasks with that name on the same remote database.",
            $"Personne ne s’appelle « {name} » dans cette base de données. Un nom y apparaît quand cette personne a ouvert Enigma.Tasks sous ce nom, sur la même base de données distante.");

    /// <summary>
    /// The caption of one's own list that others have too.
    /// </summary>
    /// <param name="members">Who it is shared with.</param>
    /// <returns>The text.</returns>
    public static string SharedWithCaption(IReadOnlyList<string> members)
        => Text($"Shared with {string.Join(", ", members)}", $"Partagé avec {string.Join(", ", members)}");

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
        => Text($"Stop sharing \"{list}\"?", $"Ne plus partager « {list} » ?");

    /// <summary>
    /// Says what taking a list back does.
    /// </summary>
    /// <param name="members">Who it is shared with.</param>
    /// <returns>The text.</returns>
    public static string StopSharingMessage(IReadOnlyList<string> members)
        => Text(
            $"{string.Join(", ", members)} will no longer see it. It stays with you.",
            $"Plus d’accès pour {string.Join(", ", members)}. Vous le gardez.");

    /// <summary>
    /// Says that a list could not be taken back, being somebody else's or gone.
    /// </summary>
    /// <param name="list">The list's name.</param>
    /// <returns>The text.</returns>
    public static string NotYours(string list)
        => Text($"\"{list}\" is not yours any more.", $"« {list} » n’est plus à vous.");

    /// <summary>
    /// Asks before a list is left.
    /// </summary>
    /// <param name="list">The list's name.</param>
    /// <returns>The text.</returns>
    public static string LeaveTitle(string list)
        => Text($"Leave \"{list}\"?", $"Quitter « {list} » ?");

    /// <summary>
    /// Says what leaving a list does.
    /// </summary>
    /// <param name="owner">Who it belongs to.</param>
    /// <returns>The text.</returns>
    public static string LeaveMessage(string owner)
        => Text(
            $"You will no longer see it. It stays with {owner}, who shared it.",
            $"Vous ne le verrez plus. {owner}, qui l’a partagé, le garde.");

    /// <summary>
    /// Says that a list was left.
    /// </summary>
    /// <param name="list">The list's name.</param>
    /// <returns>The text.</returns>
    public static string Left(string list)
        => Text($"You left \"{list}\".", $"Vous avez quitté « {list} ».");
}
