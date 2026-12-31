# Roadmap

Every tracked work item of this repository. Details live in the linked plan file;
completion records live in `docs/done/`.

| ID               | Title                                    | Status      | Plan                          |
|------------------|------------------------------------------|-------------|-------------------------------|
| FEATURE-5E3E     | Avalonia desktop app for lists           | DONE        | docs/plan/FEATURE-5E3E.md     |
| - PHASE01        | Solution bootstrap & shared config       | DONE        | (in FEATURE-5E3E.md)          |
| - PHASE02        | Core model, validation, JSON             | DONE        | (in FEATURE-5E3E.md)          |
| - PHASE03        | Markdown import/export                   | DONE        | (in FEATURE-5E3E.md)          |
| - PHASE04        | Workspace store & settings               | DONE        | (in FEATURE-5E3E.md)          |
| - PHASE05        | App shell: host, theme, navigation       | DONE        | (in FEATURE-5E3E.md)          |
| - PHASE06        | Lists page & file commands               | DONE        | (in FEATURE-5E3E.md)          |
| - PHASE07        | Checklist page & progress                | DONE        | (in FEATURE-5E3E.md)          |
| - PHASE08        | Edit mode & undo                         | DONE        | (in FEATURE-5E3E.md)          |
| - PHASE09        | Drag & drop reordering                   | DONE        | (in FEATURE-5E3E.md)          |
| - PHASE10        | Settings page & README                   | DONE        | (in FEATURE-5E3E.md)          |
| BUG-2D8B         | Import fails: settings event off-thread  | DONE        | docs/plan/BUG-2D8B.md         |
| FEATURE-D52B     | English interface                        | DONE        | docs/plan/FEATURE-D52B.md     |
| - PHASE01        | Core messages & default names            | DONE        | (in FEATURE-D52B.md)          |
| - PHASE02        | App strings, messages & README           | DONE        | (in FEATURE-D52B.md)          |
| FEATURE-79FE     | Larger icon buttons                      | DONE        | docs/plan/FEATURE-79FE.md     |
| FEATURE-41F1     | Import a file button                     | DONE        | docs/plan/FEATURE-41F1.md     |
| FEATURE-393D     | Release 1.0.0 & Linux installer          | DONE        | docs/plan/FEATURE-393D.md     |
| - PHASE01        | Version 1.0.0 & release notes            | DONE        | (in FEATURE-393D.md)          |
| - PHASE02        | Linux install & uninstall scripts        | DONE        | (in FEATURE-393D.md)          |
| - PHASE03        | Release runbook & README                 | DONE        | (in FEATURE-393D.md)          |
| FEATURE-2B3B     | Rename the app to Enigma.Tasks.Desktop   | DONE        | docs/plan/FEATURE-2B3B.md     |
| FEATURE-E6CB     | SQLite repository instead of files       | DONE        | docs/plan/FEATURE-E6CB.md     |
| - PHASE01        | SQLite list repository                   | DONE        | (in FEATURE-E6CB.md)          |
| - PHASE02        | One-time import of JSON files            | DONE        | (in FEATURE-E6CB.md)          |
| - PHASE03        | Desktop on the database                  | DONE        | (in FEATURE-E6CB.md)          |
| FEATURE-DFE6     | Android app in this repository           | DONE        | docs/plan/FEATURE-DFE6.md     |
| - PHASE01        | Catalog model & streams in Core          | DONE        | (in FEATURE-DFE6.md)          |
| - PHASE02        | Mobile UI library                        | DONE        | (in FEATURE-DFE6.md)          |
| - PHASE03        | Android head, scripts & docs             | DONE        | (in FEATURE-DFE6.md)          |
| FEATURE-AB43     | Catalogs on the desktop                  | DONE        | docs/plan/FEATURE-AB43.md     |
| - PHASE01        | Catalogs page & editor                   | DONE        | (in FEATURE-AB43.md)          |
| - PHASE02        | New list from a catalog                  | DONE        | (in FEATURE-AB43.md)          |
| - PHASE03        | Save as & add from a catalog             | DONE        | (in FEATURE-AB43.md)          |
| FEATURE-C091     | Remote database connection               | DONE        | docs/plan/FEATURE-C091.md     |
| - PHASE01        | Connection settings & string builder     | DONE        | (in FEATURE-C091.md)          |
| - PHASE02        | Secret store, service & connection test  | DONE        | (in FEATURE-C091.md)          |
| - PHASE03        | Desktop password stores                  | DONE        | (in FEATURE-C091.md)          |
| - PHASE04        | Desktop settings card                    | DONE        | (in FEATURE-C091.md)          |
| - PHASE05        | Phone remote database page               | DONE        | (in FEATURE-C091.md)          |
| - PHASE06        | Android Keystore & network permission    | DONE        | (in FEATURE-C091.md)          |
| FEATURE-7A44     | PostgreSQL database creation script      | DONE        | docs/plan/FEATURE-7A44.md     |
| CODE-REVIEW-875C | Password handling security               | DONE        | docs/plan/CODE-REVIEW-875C.md |
| - PHASE01        | [High] Bind the password to its server   | DONE        | (in CODE-REVIEW-875C.md)      |
| - PHASE02        | [High] Never weaken TLS silently         | DONE        | (in CODE-REVIEW-875C.md)      |
| - PHASE03        | [High] Run secret-tool by full path      | DONE        | (in CODE-REVIEW-875C.md)      |
| - PHASE04        | [High] Refuse SSL Password in settings   | DONE        | (in CODE-REVIEW-875C.md)      |
| - PHASE05        | [Medium] Mask the pasted string          | DONE        | (in CODE-REVIEW-875C.md)      |
| - PHASE06        | [Medium] A removal that can be retried   | DONE        | (in CODE-REVIEW-875C.md)      |
| - PHASE07        | [Low] Forget typed secrets on leaving    | DONE        | (in CODE-REVIEW-875C.md)      |
| - PHASE08        | [Low] Keep secrets out of phone backups  | DONE        | (in CODE-REVIEW-875C.md)      |
| - PHASE09        | [Low] Wipe clear-text buffers            | DONE        | (in CODE-REVIEW-875C.md)      |
| FEATURE-02E1     | Profiles, sharing and remote storage     | DONE        | docs/plan/FEATURE-02E1.md     |
| - PHASE01        | Schema 2: users, owners, sharing         | DONE        | (in FEATURE-02E1.md)          |
| - PHASE02        | One SQL repository for both engines      | DONE        | (in FEATURE-02E1.md)          |
| - PHASE03        | Sharing and versions in storage          | DONE        | (in FEATURE-02E1.md)          |
| - PHASE04        | PostgreSQL storage, database choice      | DONE        | (in FEATURE-02E1.md)          |
| - PHASE05        | Reload a list changed elsewhere          | DONE        | (in FEATURE-02E1.md)          |
| - PHASE06        | Refresh from the database                | DONE        | (in FEATURE-02E1.md)          |
| FEATURE-3FE9     | One Database section in settings         | DONE        | docs/plan/FEATURE-3FE9.md     |
| - PHASE01        | Connection string with %password%        | DONE        | (in FEATURE-3FE9.md)          |
| - PHASE02        | Desktop: connection string form          | DONE        | (in FEATURE-3FE9.md)          |
| - PHASE03        | Desktop: one Database section            | DONE        | (in FEATURE-3FE9.md)          |
| - PHASE04        | Phone: connection string form            | DONE        | (in FEATURE-3FE9.md)          |
| - PHASE05        | Phone: one Database section              | DONE        | (in FEATURE-3FE9.md)          |
| FEATURE-9720     | Back up and restore as JSON              | DONE        | docs/plan/FEATURE-9720.md     |
| - PHASE01        | Backup file: everything in one JSON      | DONE        | (in FEATURE-9720.md)          |
| - PHASE02        | Desktop: export and import a backup      | DONE        | (in FEATURE-9720.md)          |
| - PHASE03        | Phone: export and import a backup        | DONE        | (in FEATURE-9720.md)          |
| FEATURE-E350     | Share a list with another person         | DONE        | docs/plan/FEATURE-E350.md     |
| - PHASE01        | Desktop: share, stop sharing, leave      | DONE        | (in FEATURE-E350.md)          |
| - PHASE02        | Phone: share, stop sharing, leave        | DONE        | (in FEATURE-E350.md)          |
| FEATURE-EAB8     | Share a catalog with another person      | DONE        | docs/plan/FEATURE-EAB8.md     |
| - PHASE01        | Desktop: share, stop sharing, leave      | DONE        | (in FEATURE-EAB8.md)          |
| - PHASE02        | Phone: share, stop sharing, leave        | DONE        | (in FEATURE-EAB8.md)          |
| BUG-46AE         | Backup sources missing from git          | DONE        | docs/plan/BUG-46AE.md         |
| FEATURE-C694     | New application icon (final3)            | DONE        | docs/plan/FEATURE-C694.md     |
| - PHASE01        | Desktop and Linux installer icons        | DONE        | (in FEATURE-C694.md)          |
| - PHASE02        | Android launcher icon                    | DONE        | (in FEATURE-C694.md)          |
| FEATURE-B17A     | Packaging scripts for Windows and Linux  | DONE        | docs/plan/FEATURE-B17A.md     |
| - PHASE01        | Publish scripts                          | DONE        | (in FEATURE-B17A.md)          |
| - PHASE02        | Vendor the Enigma.Msi worker             | DONE        | (in FEATURE-B17A.md)          |
| - PHASE03        | The Windows MSI build script             | DONE        | (in FEATURE-B17A.md)          |
| FEATURE-2274     | Release 3.0.0                            | DONE        | docs/plan/FEATURE-2274.md     |
| BUG-C71C         | Phone: Settings cut off in portrait      | DONE        | docs/plan/BUG-C71C.md         |
| FEATURE-AB63     | Phone: tabs at the bottom                | DONE        | docs/plan/FEATURE-AB63.md     |
| - PHASE01        | Three tabs, each with its pages          | DONE        | (in FEATURE-AB63.md)          |
| - PHASE02        | Lighter menus, tap again to go back      | DONE        | (in FEATURE-AB63.md)          |
| FEATURE-8C8D     | Phone: add items in a popup              | DONE        | docs/plan/FEATURE-8C8D.md     |
| - PHASE01        | Keep typed text above the keyboard       | DONE        | (in FEATURE-8C8D.md)          |
| - PHASE02        | A button and a popup to add an item      | DONE        | (in FEATURE-8C8D.md)          |
| FEATURE-9793     | English and French                       | DONE        | docs/plan/FEATURE-9793.md     |
| - PHASE01        | Language setting and Core texts          | DONE        | (in FEATURE-9793.md)          |
| - PHASE02        | Phone texts in French                    | DONE        | (in FEATURE-9793.md)          |
| - PHASE03        | Phone: choose the language               | DONE        | (in FEATURE-9793.md)          |
| - PHASE04        | Desktop texts in French                  | DONE        | (in FEATURE-9793.md)          |
| - PHASE05        | Desktop: choose the language             | DONE        | (in FEATURE-9793.md)          |
| FEATURE-7207     | Release 3.1.0                            | DONE        | docs/plan/FEATURE-7207.md     |
| FEATURE-0230     | Phone: names start with a capital        | DONE        | docs/plan/FEATURE-0230.md     |
| FEATURE-716A     | Release 3.2.0                            | DONE        | docs/plan/FEATURE-716A.md     |
| FEATURE-DBFB     | Phone: reorder by drag and drop          | DONE        | docs/plan/FEATURE-DBFB.md     |
| - PHASE01        | Lists and catalogs in your own order     | DONE        | (in FEATURE-DBFB.md)          |
| - PHASE02        | Hold and drag lists and catalogs         | DONE        | (in FEATURE-DBFB.md)          |
| - PHASE03        | Hold and drag categories and items       | DONE        | (in FEATURE-DBFB.md)          |
| FEATURE-107E     | Release 3.3.0                            | DONE        | docs/plan/FEATURE-107E.md     |
| CODE-REVIEW-D60E | Solution review at 3.3.0                 | DONE        | docs/plan/CODE-REVIEW-D60E.md |
| - PHASE01        | [Critical] Exit without hanging          | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE02        | [High] Never wait for the InfoBar        | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE03        | [High] No task fails in silence          | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE04        | [Medium] Log what fails                  | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE05        | [Medium] Last-resort error handlers      | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE06        | [Medium] One rule for expected failures  | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE07        | [Medium] Shared registrations, DB switch | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE08        | [Medium] One active-list service         | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE09        | [Medium] One list editor                 | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE10        | [Medium] Phone: one overview ViewModel   | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE11        | [Medium] Phone: one page ViewModel       | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE12        | [Medium] Desktop: one overview ViewModel | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE13        | [Medium] Phone: one view per role        | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE14        | [Medium] Desktop: one overview view      | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE15        | [Medium] Split the checklist ViewModel   | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE16        | [Medium] Fewer services per constructor  | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE17        | [Medium] Drive time in the tests         | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE18        | [Medium] Tests wait for signals          | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE19        | [Medium] No unexplained null-forgiving ! | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE20        | [Low] Narrower interfaces                | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE21        | [Low] No process-wide platform hook      | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE22        | [Low] Register what services create      | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE23        | [Low] Name the colours                   | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE24        | [Low] Find the tab strip once            | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE25        | [Low] No raw system error texts          | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE26        | [Low] Dispose the save timers            | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE27        | [Low] Read the settings synchronously    | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE28        | [Low] Commands that can be cancelled     | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE29        | [Low] No vacuous Assert.All              | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE30        | [Low] Assert the exact exception         | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE31        | [Low] One headless test fixture          | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE32        | [Low] Create the secrets file private    | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE33        | [Low] Smaller files                      | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE34        | [Low] Update collections in place        | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE35        | [Low] Register a remote user once        | DONE        | (in CODE-REVIEW-D60E.md)      |
| - PHASE36        | [Low] Compare lists without JSON         | DONE        | (in CODE-REVIEW-D60E.md)      |
| FEATURE-8F13     | Offline mode for the remote database     | DONE        | docs/plan/FEATURE-8F13.md     |
| - PHASE01        | Merge two versions of a list             | DONE        | (in FEATURE-8F13.md)          |
| - PHASE02        | Keep a copy of the remote lists          | DONE        | (in FEATURE-8F13.md)          |
| - PHASE03        | Work from the copy when offline          | DONE        | (in FEATURE-8F13.md)          |
| - PHASE04        | Start from the copy, reconnect           | DONE        | (in FEATURE-8F13.md)          |
| - PHASE05        | Phone: show the offline mode             | DONE        | (in FEATURE-8F13.md)          |
| - PHASE06        | Desktop: show the offline mode           | DONE        | (in FEATURE-8F13.md)          |
| FEATURE-BF89     | Android packaging folder                 | DONE        | docs/plan/FEATURE-BF89.md     |
| FEATURE-1C78     | Release 3.4.0                            | DONE        | docs/plan/FEATURE-1C78.md     |
| FEATURE-7AA2     | Packages to their latest versions        | DONE        | docs/plan/FEATURE-7AA2.md     |
| - PHASE01        | Avalonia 12.2 and the Enigma controls    | DONE        | (in FEATURE-7AA2.md)          |
| - PHASE02        | .NET 11 packages, Npgsql and xUnit       | DONE        | (in FEATURE-7AA2.md)          |
| FEATURE-618A     | Release 3.5.0                            | DONE        | docs/plan/FEATURE-618A.md     |
| FEATURE-107C     | Desktop: small rail, lists in place      | IN PROGRESS | docs/plan/FEATURE-107C.md     |
| - PHASE01        | Lists open in place, like catalogs       | DONE        | (in FEATURE-107C.md)          |
| - PHASE02        | Small navigation rail                    | TODO        | (in FEATURE-107C.md)          |
| FEATURE-0F52     | Desktop: the name Enigma Tasks           | TODO        | docs/plan/FEATURE-0F52.md     |
| FEATURE-F5E1     | Release 3.6.0                            | TODO        | docs/plan/FEATURE-F5E1.md     |
