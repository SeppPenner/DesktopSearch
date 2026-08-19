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
- `Folder.ico` is read at runtime from the base directory and must stay in the `.csproj` as a
  `None Update` with `CopyToOutputDirectory`. Without it `Icon.ExtractAssociatedIcon` throws and the
  search aborts as soon as a folder or a `.lnk` pointing to a directory matches.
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
- `GetWord` returns `null` for an unknown key and does not fall back to another language, so a key
  that is missing in one file shows up as an empty caption instead of an error.
- The files are UTF-8 without BOM, use tabs for indentation and CRLF. Change them with a script
  that preserves that, an editor may silently rewrite the whole file.
- Both files are copied to the output directory, so a new file needs a `None Update` entry in the
  `.csproj`.
- German values use real umlauts and ß (`Zurück`, not `Zurueck`).

## Git

- Never use `git commit --amend`, not even for commits that only exist locally. Write a follow up
  commit instead. Versions come from GitVersion, which reads tags on exact commits, so rewriting a
  commit silently changes what a tag points at.

## Releasing

- Version numbers come from GitVersion.MsBuild, do not edit assembly versions by hand.
- Add an entry at the top of `Changelog.md` in the existing format:
  `* **Version 2.0.7.0 (2026-01-31)** : Short description.`
- Set `MyAppVersion` in `Setup/DesktopSearch2-Setup.iss` to the new version. The file is UTF-8
  **with** BOM, because Inno Setup only reads a script as UTF-8 when a BOM is present and would
  otherwise fall back to the system code page and mangle `Hämmer Electronics`.
- Order matters: create the tag **first**, then build the setup files. GitVersion burns a
  prerelease version into the executable when the tag comes afterwards. Existing tags are
  lightweight (`git tag 2.0.8`), keep it that way.
- Setup files are built with `Setup/build-setup-files.bat` (wipes `bin`/`obj`, runs
  `dotnet publish -c Release -r win-x64 --self-contained true`, removes the `*.pdb` files), the
  installer itself is compiled from `Setup/DesktopSearch2-Setup.iss` with `ISCC.exe`.
- The publish is self contained, so the target machine does not need an installed .NET runtime.
  That is why the installer is around 35 MB instead of 2 MB.
- The installer belongs on the GitHub release of the version tag, never into a commit. `Setup/` is
  the `OutputDir` of the Inno Setup script, so the file lands there during the build and `.gitignore`
  covers it afterwards. Up to and including 2.0.8 it was committed, which is why the history carries
  one copy per release.

For step the upload there is no `gh` on this machine. The GitHub API does the job, with the token that
`git push` already uses, so nothing has to be stored anywhere:

```bash
c=$(printf "protocol=https\nhost=github.com\n\n" | git credential fill)
tok=$(printf "%s" "$c" | grep '^password=' | cut -d= -f2-)
id=$(curl -s -X POST -H "Authorization: Bearer $tok" \
  https://api.github.com/repos/SeppPenner/DesktopSearch/releases \
  -d '{"tag_name":"2.0.9","name":"2.0.9"}' | grep -m1 '"id"' | tr -dc 0-9)
curl -s -X POST -H "Authorization: Bearer $tok" -H "Content-Type: application/octet-stream" \
  --data-binary @Setup/DesktopSearch2-Setup.exe \
  "https://uploads.github.com/repos/SeppPenner/DesktopSearch/releases/$id/assets?name=DesktopSearch2-Setup.exe"
```

Never print that token, and never write it into a file.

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
