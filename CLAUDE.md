# Project rules for Claude

## What this is

DesktopSearch2 is a small Windows Forms desktop application that searches files and folders on the
current user's desktop. One single project, no libraries, no tests:

- `src/DesktopSearch2.sln`, project `src/DesktopSearch2/DesktopSearch2.csproj`
- `MainView.cs` holds the whole UI and search logic (search runs on a `BackgroundWorker`)
- `Config.cs` / `Config.xml` store the `ItemView` setting (`List`, `LargeIcon`, `SmallIcon`, `Tile`)
- `ShortcutResolver.cs` reads the target of a `.lnk` file through the shell link COM interfaces
- `languages/de-DE.xml` and `languages/en-US.xml` hold the UI strings
- `Setup/` contains the Inno Setup script and the publish helper

## Build and run

```powershell
dotnet build src/DesktopSearch2.sln
dotnet run --project src/DesktopSearch2/DesktopSearch2.csproj
```

- Target framework is `net10.0-windows`, WinForms, `win-x64`, so the project **only builds on
  Windows**, not in a Linux container.
- Do not reintroduce a `<COMReference>` (for example to `IWshRuntimeLibrary`). It needs the
  `ResolveComReference` MSBuild task, which exists only in the .NET Framework version of MSBuild,
  so `dotnet build` and `dotnet publish` fail with `MSB4803`. COM interfaces are declared by hand
  instead, see `ShortcutResolver.cs`.
- `TreatWarningsAsErrors` is enabled. Every warning breaks the build, including the analyzer rules
  configured in `src/.editorconfig` at severity `warning` (for example `IDE0005` for unused usings).
  Do not silence them with pragmas, fix the code.
- `NuGetAudit` runs in `all` mode, so vulnerable transitive packages also fail the build.
- **There are no tests in this repository.** Never claim a test run happened. Verification means a
  clean build and, where it matters, starting the application.

## Code conventions

Follow the surrounding code, it is consistent throughout:

- File header comment block with `<copyright file="..." company="Hämmer Electronics">` and a
  `<summary>`, then the file-scoped namespace.
- XML doc comments on every type and member, no exceptions.
- `Nullable` and `ImplicitUsings` are enabled. New `using` directives belong in `GlobalUsings.cs`,
  not at the top of a file (the editorconfig wants usings inside the namespace and flags misplaced
  ones).
- Fields, properties, methods and events are always accessed with `this.` qualification.

## Localization

Every user facing string goes through the language manager, never hardcode text in the UI:

- Add the key to **both** `languages/de-DE.xml` and `languages/en-US.xml`.
- Both files are copied to the output directory, so a new file needs a `None Update` entry in the
  `.csproj`.
- German values use real umlauts and ß (`Zurück`, not `Zurueck`).

## Releasing

- Version numbers come from GitVersion.MsBuild, do not edit assembly versions by hand.
- Add an entry at the top of `Changelog.md` in the existing format:
  `* **Version 2.0.7.0 (2026-01-31)** : Short description.`
- Setup files are built with `Setup/build-setup-files.bat` (wipes `bin`/`obj`, runs
  `dotnet publish -c Release`, removes the `*.pdb` files), the installer itself is
  `Setup/DesktopSearch2-Setup.iss`.

## Writing style

- Commit messages are written **in English only**: short, precise subject line, explanatory body
  when needed.
- Code comments and comments in project files such as `.csproj` are **always English**, regardless
  of the language used in the conversation.
- **No em dashes or en dashes** (`—`, `–`), neither in prose, commit messages, code comments nor
  documentation. Use a regular hyphen, comma, colon, parentheses or a separate sentence.
- German texts (documentation, chat replies, language files) always use real umlauts and ß, never
  ASCII transliterations such as `ae`, `oe`, `ue` or `ss`. Identifiers, file names and configuration
  keys stay unchanged where umlauts are technically undesirable.
