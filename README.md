# WinIsland

A native, customizable Dynamic Island-style desktop overlay for Windows 10/11.

WinIsland is an independent project. Its feature roadmap is informed by the public feature descriptions in [exuupery/island releases](https://github.com/exuupery/island/releases), but this repository uses its own implementation, UI, and code.

## Current features

- [x] Always-on-top compact island with live clock and drag-to-reposition
- [x] Expandable workspace with sidebar navigation
- [x] Fluent System Icons and dark Fluent theme powered by [WPF UI](https://github.com/lepoco/wpfui)
- [x] Dashboard shortcuts and system RAM monitor
- [x] Opt-in local clipboard history with search and clear
- [x] Local notes
- [x] Text tools: case conversion, whitespace cleanup, JSON formatting, Base64
- [x] Focus timer
- [x] Shelf pets, including Pac-Man and Claude Code-inspired mascot
- [x] Custom theme colors, transparency controls and island scaling
- [x] Quick links to Windows settings
- [ ] True live backdrop blur (current glass mode changes transparency and tinted surfaces)
- [ ] Media controls and per-app volume
- [ ] QR-based local phone transfer
- [ ] AI provider integration (chat UI is currently a placeholder)

## Build

Requires the .NET 10 SDK and Windows.

```powershell
dotnet build src/WinIsland/WinIsland.csproj -c Release
dotnet run --project src/WinIsland/WinIsland.csproj
```

The GitHub Actions workflow builds a self-contained Windows x64 app and a per-user Windows installer (`WinIsland-Setup.exe`) using Inno Setup. Download the `WinIsland-Windows-x64` artifact from a successful Actions run. The installer does not require administrator privileges and can optionally create a desktop shortcut.

## Privacy

- Personal data is stored locally.
- Clipboard history is opt-in.
- No analytics by default.
- AI integrations, if added, will be opt-in and use keys supplied by the user.

## Third-party components

- [WPF UI](https://github.com/lepoco/wpfui) — MIT License. Used for Fluent theme resources and Fluent System Icons. Copyright belongs to its respective authors.

## License

The project license will be selected before the first public binary release.
