# WinIsland

A native, customizable Dynamic Island-style desktop overlay for Windows 10/11.

WinIsland is an independent project. Its feature roadmap is informed by the public feature descriptions in [exuupery/island releases](https://github.com/exuupery/island/releases), but this repository uses its own implementation, UI, and code.

## Current status

- [x] WPF/.NET desktop application scaffold
- [x] Always-on-top transparent island window
- [x] Top-center default positioning with drag-to-reposition
- [x] Live clock
- [x] Expand/collapse interaction
- [x] Windows CI build workflow
- [x] Appearance settings: custom palette, optional translucent glass-like mode, folded/expanded opacity, island scale and shelf mascot colors
- [ ] Settings window and tray integration
- [ ] Media controls and per-app volume
- [ ] System monitoring and device battery
- [ ] Clipboard, notes, timers, reminders
- [ ] Weather and notifications
- [ ] QR-based local phone transfer

The current app includes local notes, opt-in clipboard history, text utilities, a focus timer, RAM monitoring, shelf pets, theme customization, and quick Windows settings links. The island can be dragged by its clock to reposition it. The current glass toggle controls transparency and tinted surfaces; true live backdrop blur is still planned. See [FEATURES.md](FEATURES.md) for the detailed checklist.

## Build

Requires the .NET 10 SDK and Windows.

```powershell
dotnet build src/WinIsland/WinIsland.csproj -c Release
dotnet run --project src/WinIsland/WinIsland.csproj
```

The GitHub Actions workflow builds both a self-contained Windows x64 app and a per-user Windows installer (`WinIsland-Setup.exe`) using Inno Setup. Download the `WinIsland-Windows-x64` artifact from a successful Actions run. The installer does not require administrator privileges and can optionally create a desktop shortcut.

## Privacy principles

- Local-first storage for personal data.
- No analytics by default.
- AI integrations, if added, will be opt-in and use keys supplied by the user.
- Phone transfer is planned as a local-network feature; no third-party relay by default.

## License

The project license will be selected before the first public binary release.
