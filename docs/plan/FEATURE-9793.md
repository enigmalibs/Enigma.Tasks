# FEATURE-9793 — English and French

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** one per phase, see below
**Run:** feature/2026-12-25-phone-tabs-french

## Objective

Both applications speak English or French. English is the default, and *Settings* changes it at once.

## Context & constraints

- Every text of the interface is in `Resources/Strings.cs` (constants, read with `{x:Static}`), and on the desktop also
  in `Resources/Messages.cs` (methods that build sentences). Core has some fifty sentences of its own that both show as
  they are: refused files, the databases, the connection, the preferences.
- The desktop was in French until FEATURE-D52B: its wording is in git, at `3ea76a3^`.
- `ListValidationError.Code` is a contract and does not change. `Profiles.Local` is stored in the database and does not
  either.
- ViewModels are singletons: a text computed once and kept would stay in the language it was made in.
- French counts 0 as singular, puts a space before `? ! : ;` and inside `« »`, and that space must not break a line.

**Rules for every phase**: the solution builds with zero warnings and its suite passes; `README.md`'s test count is the
number the run prints.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Where the texts are | In code, English and French side by side in each member | A missing translation does not compile; `{x:Static}` and the methods with plurals stay; no satellite assembly for the installers, the MSI and the `.apk` | `.resx` and `ResourceManager`, whose missing keys only show at run time |
| The current language | `Localizer.Current` in Core, for the whole process, set by the application from the settings | Messages are also written on background threads, and `CultureInfo.CurrentUICulture` belongs to one flow | The thread's culture; a service injected into static validators and XAML |
| Default | English, whatever the system says | The request | The system's language |
| When it applies | At once: the current pages are built again | As the theme does | At the next start |
| Core's sentences and default names | Translated | They are read in both applications. A name already given stays as it is: it is the user's | The interface only |
| What stays in English | What .NET, PostgreSQL and Android say themselves; the documentation | Not this application's texts | — |
| Names of the languages | *English*, *Français*, in both | Whoever is lost in the wrong language can find their own | Translating them |
| Names of the applications | *Enigma tasks* on the phone in both; the desktop's window is *Lists* or *Listes* | The first is a name, the second is a word, and was "Listes" before | — |
| Numbers and dates | The system's format | Not a matter of language here | — |
| Tests that change the language | In the headless collection, which no longer runs beside the others | The language is one for the process | A language per flow, only for the tests |

## PHASE01 — Language setting and Core texts

**Branch:** `feature/feature-9793-phase01-core`
**Status:** DONE

1. `Localization/AppLanguage.cs` and `Localization/Localizer.cs`: the current language, the choice between two texts, and
   between singular and plural.
2. `AppSettings.Language`, English by default.
3. Every sentence of Core a user can read, in both languages, in `Resources/CoreText.cs`; `ListSchema`'s default names,
   the name of a copy, the suggested names of files.
4. Tests: both languages of each text have the same placeholders and are not empty; the French spaces; a refused file,
   a database message and a default name in French; settings without a language, and with one.

**Acceptance criteria**: no English sentence a user can read is left in Core outside `CoreText`; the English ones have not
changed.

## PHASE02 — Phone texts in French

**Branch:** `feature/feature-9793-phase02-phone-texts`
**Status:** DONE

1. `Strings`: constants become properties with both languages; what counts becomes a method.
2. What is computed once and kept is computed when read: `ListActionWording`, the cards' captions, the version, the file
   types, the dialog's buttons.
3. Tests: as for Core, over every member; the texts kept by the ViewModels follow the language.

**Acceptance criteria**: with the language set before the start, every page is in French.

## PHASE03 — Phone: choose the language

**Branch:** `feature/feature-9793-phase03-phone-setting`
**Status:** TODO

1. `App`: the language is applied before the first view, then on each change, which builds the tabs again and stays on
   Settings.
2. `SettingsPage`: a *Language* card after *Theme*.
3. The *Cut*, *Copy* and *Paste* that Avalonia shows over a text box, if a resource can change them.
4. Tests: the choice is saved; the page and the tabs change at once; each page rendered in French at 320 wide has its
   buttons inside the window.
5. `README.md`.

**Acceptance criteria**: on the emulator, *Français* changes everything at once, and is still there after a restart.

## PHASE04 — Desktop texts in French

**Branch:** `feature/feature-9793-phase04-desktop-texts`
**Status:** TODO

As PHASE02 for the desktop's `Strings` and `Messages`, with the wording it had before where the text is the same. The two
`StringFormat` written in the pages join them.

**Acceptance criteria**: with the language set before the start, every page is in French.

## PHASE05 — Desktop: choose the language

**Branch:** `feature/feature-9793-phase05-desktop-setting`
**Status:** TODO

1. `App`: the language is applied before the window, then on each change: the rail's names, the window's title and the
   current page.
2. `SettingsPageView`: a *Language* card with a list, after *Theme*.
3. Tests: as PHASE03. `README.md`.

**Acceptance criteria**: choosing *Français* changes the rail, the title and the page at once, and is kept.

## Out of scope

- Any other language. Following the system's.
- The launcher entries, the installers and their scripts, the README and the runbooks.
