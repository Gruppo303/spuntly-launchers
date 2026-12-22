# Spuntly for your launcher

Write a note without leaving the keyboard, and find it again, from the two launchers
many Windows users already live in:

- **Flow Launcher**: type `sp buy milk tomorrow`, press Enter, the note is in Spuntly.
- **PowerToys Command Palette**: type anything, pick «Save in Spuntly», done. Or open «Spuntly» to search your notes.

[Spuntly](https://spuntly.com/?ref=github-launchers) is a free Windows app for quick notes,
desktop sticky notes and reminders. These integrations need Spuntly on the same PC.

## Install

- **PowerToys Command Palette:** install [*Spuntly for Command Palette* from the Microsoft Store](https://apps.microsoft.com/detail/9PP29J7P5DH3?cid=github) (or `winget install 9PP29J7P5DH3`).
- **Flow Launcher:** type `pm install Spuntly` once the plugin is in the Flow Launcher plugin store, or unzip the release's `Flow.Launcher.Plugin.Spuntly.zip` into `%APPDATA%\FlowLauncher\Plugins`.

Both need [Spuntly](https://spuntly.com/?ref=github), the free notes app for Windows.

## What they do

| | Flow Launcher | Command Palette |
|---|---|---|
| New note from what you type | `sp <text>` | «Save in Spuntly: …» under any query, or the «Spuntly» page |
| Search your notes | `sp <words>` | the «Spuntly» page |
| Open a note | Enter on it | Enter on it |
| Open in the main window, copy the text | context menu (Shift+Enter) | more commands |
| Quick capture, show or hide sticky notes, open Spuntly | `sp` | top-level commands |

Words appear in Italian, English, German, Spanish, French or Portuguese, following Windows.

## Searching your notes (optional)

New notes work as soon as Spuntly is installed. To also **search**:

1. In Spuntly: **Settings › Integrations › Turn on access for other programs**.
2. Copy the **Access token** (and the **Port**, if you changed it from 47321).
3. Paste them in the plugin settings: Flow Launcher › Settings › Plugins › Spuntly, or
   Command Palette › Spuntly › Settings.

The plugin only talks to Spuntly on this PC. Details in [PRIVACY.md](PRIVACY.md).

## How it works

- New notes, quick capture and the rest use the `spuntly://` links Spuntly registers in Windows.
- Search uses Spuntly's local API (`GET /v1/notes?q=…` on `127.0.0.1`, with a bearer token).
- `src/Spuntly.Launchers.Core` is shared by both: links, the local API client and what to show for a query.
- `src/Flow.Launcher.Plugin.Spuntly`: C# plugin, loaded by Flow Launcher (.NET 9).
- `src/Spuntly.CommandPalette`: Command Palette extension (packaged COM server, .NET 10, MSIX).

## Build and test

```
dotnet test tests/Spuntly.Launchers.Tests
dotnet build src/Flow.Launcher.Plugin.Spuntly -c Release
dotnet publish src/Spuntly.CommandPalette -c Release -r win-x64 -o pub-x64
```

Everything builds on Linux too. `.github/workflows/build.yml` also runs both integrations on
Windows: the Flow Launcher plugin with the real `Flow.Launcher.Plugin.dll`, and the Command
Palette extension installed as a package and started through COM, as Command Palette does.

## Licence

MIT. Spuntly itself is a separate program with its own terms.
