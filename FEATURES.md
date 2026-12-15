# WinIsland — feature roadmap

This roadmap uses the public feature descriptions in the [Island releases](https://github.com/exuupery/island/releases) as a feature reference. It does not copy Island's source code, assets, branding, or implementation.

## Foundation
- [x] Transparent always-on-top pill
- [x] Top-center positioning
- [x] Live clock
- [x] Expand/collapse
- [ ] Smooth spring-like open/close animation
- [ ] Multi-monitor placement and per-monitor settings
- [ ] System tray icon, startup option, update checker
- [ ] Keyboard-accessible controls and reduced-motion option

## Features from the reference project
- [ ] Media session: play/pause, next/previous, track and artwork
- [ ] Lyrics panel with provider attribution
- [ ] Per-application volume controls
- [ ] Master volume and monitor brightness controls
- [ ] CPU, memory, GPU and network activity
- [ ] Bluetooth device battery cards and low-battery alerts
- [ ] Clipboard history with pinning, search and exclusions
- [ ] QR code for local phone-to-PC text and file transfer
- [ ] Weather for saved cities
- [ ] Timers with labels, reminders and recurring schedules
- [ ] Quick notes
- [ ] Windows and supported app notifications
- [ ] Command palette with safe, allow-listed built-in actions
- [ ] Hotkey editor
- [ ] Per-app show/hide rules and full-screen behavior
- [ ] Optional notch mode
- [ ] Seasonal themes and decorative effects
- [ ] Optional AI chat and text tools, with user-provided API keys

## Original additions for WinIsland
- [ ] Widget marketplace with signed, permission-declared extensions
- [ ] Custom widget builder using declarative layouts
- [ ] Focus sessions with app-specific notification quieting
- [ ] Game mode profile that minimizes overlay activity and avoids interrupting full-screen games
- [ ] Audio device profiles and quick output switching
- [ ] Workspace presets: study, gaming, music and presentation
- [ ] Modular dashboard with drag-and-drop widget layout
- [ ] Theme editor with saved palettes, blur strength and animation speed
- [ ] Local activity timeline for timers and reminders (opt-in)
- [ ] Export/import settings and widget layouts

## Implementation order

1. Stabilize the shell, tray, settings and startup behavior.
2. Add media controls, volume and system monitoring.
3. Add clipboard, notes, timers and reminders.
4. Add weather, notifications and quick commands.
5. Add local QR transfer and customization.
6. Add extension support, profiles and optional AI features.

## Safety and privacy requirements

- Never execute arbitrary text from the command palette as a shell command.
- Use explicit confirmation for actions that change system settings.
- Clipboard capture must be opt-in and support excluded applications.
- QR transfer must require a temporary pairing session and show the connected device.
- AI/network features must clearly disclose what data leaves the PC.
