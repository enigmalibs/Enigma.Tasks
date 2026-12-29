using static Enigma.Tasks.Core.Localization.Localizer;

namespace Enigma.Tasks.Core.Resources;

/// <summary>
/// Every text of this library a user can read, in both languages.
/// </summary>
internal static class CoreText
{
    /// <summary>The name given to a list that has none.</summary>
    public static string DefaultListName => Text("New list", "Nouvelle liste");

    /// <summary>The name given to a category that has none.</summary>
    public static string DefaultCategoryName => Text("New category", "Nouvelle catégorie");

    /// <summary>The category of the items a Markdown file lists before its first heading.</summary>
    public static string LooseCategoryName => Text("Uncategorized", "Sans catégorie");

    /// <summary>The file name, without extension, of a list whose name has nothing a file name can keep.</summary>
    public static string FallbackFileName => Text("list", "liste");

    /// <summary>The name of a list's copy.</summary>
    public static string CopyOf(string name) => Text($"{name} (copy)", $"{name} (copie)");

    // --- Settings ---------------------------------------------------------------------------------

    /// <summary>The settings file holds nothing.</summary>
    public static string SettingsEmpty => Text(
        "The saved preferences are empty; the default values are used.",
        "Les préférences enregistrées sont vides ; les valeurs par défaut sont utilisées.");

    /// <summary>The settings file cannot be read.</summary>
    public static string SettingsUnreadable(string reason) => Text(
        $"The saved preferences could not be read back ({reason}); the default values are used.",
        $"Les préférences enregistrées n’ont pas pu être relues ({reason}) ; les valeurs par défaut sont utilisées.");

    /// <summary>The settings changed, and the file could not be written.</summary>
    public static string SettingsNotSaved(string reason) => Text(
        $"The preferences could not be saved ({reason}). What you chose applies until the application is closed.",
        $"Les préférences n’ont pas pu être enregistrées ({reason}). Votre choix s’applique jusqu’à la fermeture de l’application.");

    // --- What nobody expected -----------------------------------------------------------------------

    /// <summary>Something failed for a reason the user can do nothing about.</summary>
    public static string UnexpectedFailure => Text(
        "Something went wrong. The last thing you did may not be complete.",
        "Un problème est survenu. Votre dernière action n’est peut-être pas terminée.");

    // --- What the system refuses ----------------------------------------------------------------------

    /// <summary>The file is somebody else's, or protected.</summary>
    public static string NoAccess => Text(
        "The application has no access to this file or folder.",
        "L’application n’a pas accès à ce fichier ou à ce dossier.");

    /// <summary>The file is not where it was.</summary>
    public static string NotFound => Text(
        "The file or folder was not found.",
        "Le fichier ou le dossier est introuvable.");

    /// <summary>There is no room left.</summary>
    public static string DiskFull => Text("The disk is full.", "Le disque est plein.");

    /// <summary>Any other failure of a file.</summary>
    public static string NotReadOrWritten => Text(
        "The file could not be read or written.",
        "Le fichier n’a pas pu être lu ou écrit.");

    /// <summary>The file holds something else than it did.</summary>
    public static string FileDamaged => Text("The file is damaged.", "Le fichier est endommagé.");

    /// <summary>What SQLite answers, when nothing better can be said.</summary>
    public static string SqliteError(int code) => Text(
        $"SQLite answered with error {code}.",
        $"SQLite a répondu par l’erreur {code}.");

    /// <summary>The JSON is not JSON.</summary>
    public static string MistakeOnLine(int line) => Text(
        $"There is a mistake on line {line}.",
        $"Il y a une erreur à la ligne {line}.");

    /// <summary>The JSON holds a value of the wrong kind.</summary>
    public static string ValueNotUnderstood => Text(
        "One of its values is not one this application knows.",
        "Une de ses valeurs n’est pas connue de cette application.");

    /// <summary>The system would not encrypt or decrypt the password.</summary>
    public static string NotEncrypted => Text(
        "The system could not encrypt or decrypt it.",
        "Le système n’a pas pu le chiffrer ou le déchiffrer.");

    // --- Lists that changed elsewhere ---------------------------------------------------------------

    /// <summary>A save was refused as the list changed elsewhere, and what is shown is up to date again.</summary>
    public static string Reloaded(string refusal) => Text(
        $"{refusal} The lists were read again.",
        $"{refusal} Les listes ont été relues.");

    // --- Files that are refused ---------------------------------------------------------------------

    /// <summary>The text is not JSON.</summary>
    public static string UnreadableJson(string reason) => Text(
        $"Unreadable JSON file: {reason}",
        $"Fichier JSON illisible : {reason}");

    /// <summary>The JSON is a number, a text, an array.</summary>
    public static string NotAnObject => Text(
        "The content is not a JSON object.",
        "Le contenu n’est pas un objet JSON.");

    /// <summary>The list has no categories at all.</summary>
    public static string CategoriesMissing => Text(
        "The file has no \"categories\" array.",
        "Le fichier ne contient pas de tableau « categories ».");

    /// <summary>The version of the format is not a version.</summary>
    public static string BadSchemaVersion => Text(
        "The \"schemaVersion\" field is invalid.",
        "Le champ « schemaVersion » est invalide.");

    /// <summary>The version of the format is not known here.</summary>
    public static string SchemaTooNew(string version, int highest) => Text(
        $"This file comes from a newer version of the application (schemaVersion {version}, highest supported: {highest}).",
        $"Ce fichier vient d’une version plus récente de l’application (schemaVersion {version}, maximum pris en charge : {highest}).");

    /// <summary>The list's name is not text.</summary>
    public static string BadName => Text(
        "The list's name must be text.",
        "Le nom de la liste doit être du texte.");

    /// <summary>A category is something else.</summary>
    public static string CategoryNotAnObject(int category) => Text(
        $"Category {category} is not an object.",
        $"La catégorie {category} n’est pas un objet.");

    /// <summary>A category has no name.</summary>
    public static string CategoryNameMissing(int category) => Text(
        $"Category {category} has no name.",
        $"La catégorie {category} n’a pas de nom.");

    /// <summary>A category's items are something else.</summary>
    public static string ItemsNotAnArray(int category) => Text(
        $"The items of category {category} are not an array.",
        $"Les éléments de la catégorie {category} ne forment pas un tableau.");

    /// <summary>An item is something else.</summary>
    public static string ItemNotAnObject(int item, int category) => Text(
        $"Item {item} of category {category} is not an object.",
        $"L’élément {item} de la catégorie {category} n’est pas un objet.");

    /// <summary>An item has no text.</summary>
    public static string ItemTextMissing(int item, int category) => Text(
        $"Item {item} of category {category} has no text.",
        $"L’élément {item} de la catégorie {category} n’a pas de texte.");

    /// <summary>An item is neither ticked nor unticked.</summary>
    public static string ItemDoneInvalid(int item, int category) => Text(
        $"The ticked state of item {item} of category {category} is invalid.",
        $"L’état coché de l’élément {item} de la catégorie {category} est invalide.");

    /// <summary>The Markdown text holds no list.</summary>
    public static string EmptyMarkdown => Text(
        "No list found in this text. Expected \"# Title\", \"## Category\" and \"- [ ] item\".",
        "Aucune liste trouvée dans ce texte. Attendu : « # Titre », « ## Catégorie » et « - [ ] élément ».");

    /// <summary>The file is larger than any list.</summary>
    public static string ListTooLarge(int megabytes) => Text(
        $"This file is too large to be a list (more than {megabytes} MB).",
        $"Ce fichier est trop volumineux pour être une liste (plus de {megabytes} Mo).");

    // --- Backups ------------------------------------------------------------------------------------

    /// <summary>The file name to suggest for a backup.</summary>
    public static string BackupFileName => Text("Enigma.Tasks backup.json", "Sauvegarde Enigma.Tasks.json");

    /// <summary>The backup is not JSON.</summary>
    public static string BackupNotJson => Text("This file is not JSON.", "Ce fichier n’est pas du JSON.");

    /// <summary>The file is a list's own.</summary>
    public static string BackupIsAList => Text(
        "This file is one list, not a backup: import it from the lists page.",
        "Ce fichier est une liste, pas une sauvegarde : importez-le depuis la page des listes.");

    /// <summary>The backup's version is not known here.</summary>
    public static string BackupTooNew => Text(
        "This backup was written by a newer version of the application.",
        "Cette sauvegarde a été écrite par une version plus récente de l’application.");

    /// <summary>The file is something else.</summary>
    public static string NotABackup => Text(
        "This file is not an Enigma.Tasks backup.",
        "Ce fichier n’est pas une sauvegarde d’Enigma.Tasks.");

    /// <summary>The file is larger than any backup.</summary>
    public static string BackupTooLarge(int megabytes) => Text(
        $"This file is too large to be a backup (more than {megabytes} MB).",
        $"Ce fichier est trop volumineux pour être une sauvegarde (plus de {megabytes} Mo).");

    /// <summary>What is wrong with one of a backup's lists.</summary>
    public static string ListOfBackup(int number, string reason) => Text(
        $"List {number} of the backup: {reason}",
        $"Liste {number} de la sauvegarde : {reason}");

    /// <summary>What is wrong with one of a backup's catalogs.</summary>
    public static string CatalogOfBackup(int number, string reason) => Text(
        $"Catalog {number} of the backup: {reason}",
        $"Catalogue {number} de la sauvegarde : {reason}");

    // --- Databases ----------------------------------------------------------------------------------

    /// <summary>Someone else saved the list first.</summary>
    public static string ChangedElsewhere(string name) => Text(
        $"Someone else changed \"{name}\" in the meantime, so your last change was not saved.",
        $"Quelqu’un d’autre a modifié « {name} » entre-temps ; votre dernière modification n’a pas été enregistrée.");

    /// <summary>Someone else changed the list too, and both changes are in it.</summary>
    public static string MergedElsewhere(string name) => Text(
        $"Someone else changed \"{name}\" in the meantime: both changes were kept.",
        $"Quelqu’un d’autre a modifié « {name} » entre-temps : les deux modifications ont été conservées.");

    /// <summary>A list cannot be shared, or taken back, while the server does not answer.</summary>
    public static string SharingNeedsServer(string reason) => Text(
        $"Sharing needs the remote database. {reason}",
        $"Le partage a besoin de la base de données distante. {reason}");

    /// <summary>Someone else deleted the list, or stopped sharing it.</summary>
    public static string GoneElsewhere(string name) => Text(
        $"\"{name}\" is not there any more: it was deleted, or is no longer shared with you.",
        $"« {name} » n’existe plus, ou n’est plus partagé avec vous.");

    /// <summary>An older database was moved out of the way.</summary>
    public static string DatabaseSetAside => Text(
        "This database was made by an earlier version of the application and is kept here. A new, empty one was started.",
        "Cette base de données vient d’une version antérieure de l’application et est conservée ici. Une nouvelle base, vide, a été créée.");

    /// <summary>The folder version 1 kept its lists in is not there.</summary>
    public static string FolderMissing => Text(
        "This folder cannot be found. Its lists will be imported once it is back.",
        "Ce dossier est introuvable. Ses listes seront importées quand il sera de nouveau là.");

    /// <summary>The file's tables are not known here.</summary>
    public static string DatabaseTooNew(string path, int found, int highest) => Text(
        $"The database \"{path}\" was written by a newer version of the application (schema {found}; this one reads up to {highest}).",
        $"La base de données « {path} » a été écrite par une version plus récente de l’application (schéma {found} ; celle-ci lit jusqu’au schéma {highest}).");

    /// <summary>An older database could not be moved out of the way.</summary>
    public static string DatabaseNotSetAside(string path, string reason) => Text(
        $"The database \"{path}\" was made by an earlier version and could not be set aside: {reason}",
        $"La base de données « {path} » vient d’une version antérieure et n’a pas pu être mise de côté : {reason}");

    /// <summary>The file is something else.</summary>
    public static string NotADatabase(string path) => Text(
        $"\"{path}\" is not a database this application can read.",
        $"« {path} » n’est pas une base de données que cette application peut lire.");

    /// <summary>The file is locked.</summary>
    public static string DatabaseBusy(string path) => Text(
        $"The database \"{path}\" is in use by another program.",
        $"La base de données « {path} » est utilisée par un autre programme.");

    /// <summary>Anything else SQLite answers.</summary>
    public static string DatabaseUnusable(string path, string reason) => Text(
        $"The database \"{path}\" could not be used: {reason}",
        $"La base de données « {path} » n’a pas pu être utilisée : {reason}");

    /// <summary>The remote database is used without a name.</summary>
    public static string NameNeeded => Text(
        "Enter your name in the settings: it tells your lists from other people's in the remote database.",
        "Saisissez votre nom dans les paramètres : il distingue vos listes de celles des autres dans la base de données distante.");

    /// <summary>The person who uses the database is not registered in it any more.</summary>
    public static string UserGone => Text(
        "Your name is not in the database any more. Refresh the lists and try again.",
        "Votre nom n’est plus dans la base de données. Actualisez les listes et réessayez.");

    /// <summary>The remote database is used without a connection, or without its password.</summary>
    public static string RemoteNotReady => Text(
        "The remote database is not set up, or its password has to be entered again: see the settings.",
        "La base de données distante n’est pas configurée, ou son mot de passe doit être saisi de nouveau : voyez les paramètres.");

    /// <summary>The remote database has none of this application's tables.</summary>
    public static string TablesMissing => Text(
        "This database has no Enigma.Tasks tables yet. Run database/postgresql/create-database.sql on it, then try again.",
        "Cette base de données n’a pas encore les tables d’Enigma.Tasks. Exécutez-y database/postgresql/create-database.sql, puis réessayez.");

    /// <summary>The remote database's tables are another version's.</summary>
    public static string TablesOfAnotherVersion(int found, int needed) => Text(
        $"This database was prepared for another version of Enigma.Tasks (schema {found}; this one needs {needed}). Create it again with database/postgresql/create-database.sql.",
        $"Cette base de données a été préparée pour une autre version d’Enigma.Tasks (schéma {found} ; celle-ci a besoin du schéma {needed}). Créez-la de nouveau avec database/postgresql/create-database.sql.");

    // --- The person's name --------------------------------------------------------------------------

    /// <summary>No name was typed.</summary>
    public static string NameMissing => Text("Enter your name.", "Saisissez votre nom.");

    /// <summary>The name is too long.</summary>
    public static string NameTooLong(int longest) => Text(
        $"A name can be {longest} characters at most.",
        $"Un nom peut contenir {longest} caractères au plus.");

    /// <summary>The name holds what cannot be seen.</summary>
    public static string NameNotPrintable => Text(
        "A name cannot contain line breaks or control characters.",
        "Un nom ne peut pas contenir de sauts de ligne ni de caractères de contrôle.");

    // --- The connection string ----------------------------------------------------------------------

    /// <summary>The text is something else.</summary>
    public static string ConnectionNotUnderstood => Text(
        "This is not a connection string this application understands.",
        "Ce n’est pas une chaîne de connexion que cette application comprend.");

    /// <summary>No server.</summary>
    public static string HostMissing => Text(
        "The connection string needs the server's host name: Host=…",
        "Il manque le nom du serveur dans la chaîne de connexion : Host=…");

    /// <summary>The port is out of bounds.</summary>
    public static string BadPort => Text(
        "The port must be a number between 1 and 65535.",
        "Le port doit être un nombre entre 1 et 65535.");

    /// <summary>No database.</summary>
    public static string DatabaseMissing => Text(
        "The connection string needs the database's name: Database=…",
        "Il manque le nom de la base de données dans la chaîne de connexion : Database=…");

    /// <summary>No user name.</summary>
    public static string UsernameMissing => Text(
        "The connection string needs the user name: Username=…",
        "Il manque le nom d’utilisateur dans la chaîne de connexion : Username=…");

    /// <summary>One of the other parameters is refused.</summary>
    public static string ParameterRefused(string name) => Text(
        $"The connection string: \"{name}\" is not a known parameter, or its value is not valid.",
        $"La chaîne de connexion : « {name} » n’est pas un paramètre connu, ou sa valeur n’est pas valable.");

    /// <summary>The other parameters are not names and values.</summary>
    public static string ParametersNotUnderstood => Text(
        "The connection string: the other parameters are not understood. Write them like this: Name=value;Name=value",
        "La chaîne de connexion : les autres paramètres ne sont pas compris. Écrivez-les ainsi : Nom=valeur;Nom=valeur");

    /// <summary>A parameter repeats one of the fields.</summary>
    public static string ParameterTwice => Text(
        "The connection's other parameters cannot name the host, the database, the user name or the password a second time.",
        "Les autres paramètres de la connexion ne peuvent pas indiquer une seconde fois le serveur, la base de données, le nom d’utilisateur ou le mot de passe.");

    /// <summary>A parameter is a secret.</summary>
    public static string SslPasswordRefused => Text(
        "SSL Password cannot be used: it would be saved in clear.",
        "SSL Password ne peut pas être utilisé : il serait enregistré en clair.");

    // --- Trying the connection ----------------------------------------------------------------------

    /// <summary>The connection works.</summary>
    public static string Connected(string version) => Text(
        $"Connected to PostgreSQL {version}.",
        $"Connecté à PostgreSQL {version}.");

    /// <summary>The server's certificate was refused, or it has none.</summary>
    public static string NotSecure => Text(
        "The connection could not be secured: the server's certificate was refused, or it has none.",
        "La connexion n’a pas pu être sécurisée : le certificat du serveur a été refusé, ou il n’en a pas.");

    /// <summary>No answer.</summary>
    public static string TimedOut => Text(
        "The server did not answer in time.",
        "Le serveur n’a pas répondu à temps.");

    /// <summary>No server there.</summary>
    public static string Unreachable => Text(
        "The server could not be reached. Check the host name, the port and the network.",
        "Le serveur est injoignable. Vérifiez son nom, le port et le réseau.");

    /// <summary>The user name or the password is wrong.</summary>
    public static string Rejected => Text(
        "The server refused this user name or password.",
        "Le serveur a refusé ce nom d’utilisateur ou ce mot de passe.");

    /// <summary>The server does not have that database.</summary>
    public static string DatabaseNotFound => Text(
        "The server has no database of that name.",
        "Le serveur n’a pas de base de données de ce nom.");

    /// <summary>Anything else the server says.</summary>
    public static string ServerAnswered(string message) => Text(
        $"The server answered: {message}",
        $"Le serveur a répondu : {message}");

    /// <summary>Any other failure.</summary>
    public static string ConnectionFailed => Text(
        "The connection failed. Check that the server accepts secure connections; the application's log says more.",
        "La connexion a échoué. Vérifiez que le serveur accepte les connexions sécurisées ; le journal de l’application en dit plus.");

    // --- The password -------------------------------------------------------------------------------

    /// <summary>The password is not known.</summary>
    public static string PasswordNeeded => Text(
        "Enter the password for this server.",
        "Saisissez le mot de passe de ce serveur.");

    /// <summary>The password was kept, and is lost.</summary>
    public static string PasswordUnreadable => Text(
        "The saved password could not be read back. Enter it again.",
        "Le mot de passe enregistré n’a pas pu être relu. Saisissez-le de nouveau.");

    /// <summary>The password could not be written.</summary>
    public static string PasswordNotSaved(string reason) => Text(
        $"The password could not be kept: {reason} It will be asked again after a restart.",
        $"Le mot de passe n’a pas pu être conservé : {reason} Il sera redemandé après un redémarrage.");

    /// <summary>The password was not kept the last time.</summary>
    public static string PasswordNotKept => Text(
        "The password is not kept. It will be asked again after a restart.",
        "Le mot de passe n’est pas conservé. Il sera redemandé après un redémarrage.");

    /// <summary>The system has no keyring.</summary>
    public static string NowhereSafe => Text(
        "This system has nowhere safe to keep the password. It will be asked again after a restart.",
        "Ce système n’a pas d’endroit sûr où conserver le mot de passe. Il sera redemandé après un redémarrage.");
}
