# WinIsland — feature roadmap

The UI and feature inspiration comes from the user's screenshots and public feature descriptions in [exuupery/island releases](https://github.com/exuupery/island/releases). WinIsland uses its own implementation and design.

## Working in the current build
- [x] Always-on-top island shell, live clock, expand/collapse, drag-to-reposition
- [x] Main dashboard and navigation between modules
- [x] Local notes with autosave, multiple entries, create and delete
- [x] Opt-in local text clipboard history, search, restore and clear
- [x] Text tools: upper/lower/title case, remove line breaks, normalize spaces, JSON format/minify, Base64 encode/decode
- [x] Focus timer with 5/15/25/45 minute presets, pause and reset
- [x] RAM usage monitor
- [x] Shelf pets: add, select, hide/show, remove and save locally
- [x] Full island color customization: background, cards and accent HEX colors with presets and persistent settings
- [x] Optional glass-like translucent mode with separate folded/expanded opacity controls
- [x] Island scale control (80–140%)
- [x] Shelf character colors with Pacman and Claude Code mascot variants
- [x] Subtle animated shelf companions: Pac-Man mouth cycle and Claude Code breathing pulse
- [x] Quick links to Windows Wi-Fi, Bluetooth, theme, VPN, display, sound, notifications and power settings
- [x] AI chat interface shell (AI provider is not connected yet)

## Planned modules
- [ ] Shelf: secure local-network file/text transfer, temporary QR pairing and device confirmation
- [ ] Home: recently copied entries, shortcuts, volume/device controls, drag-and-drop app/file shortcuts
- [ ] Rich notes: formatting toolbar, note tabs, reminders and schedule/table support
- [ ] AI: provider selection, streaming responses, conversation history and protected key storage
- [ ] Control Center: live Wi-Fi/Bluetooth state, volume controls, brightness and per-app audio
- [ ] Media controls with track information and artwork
- [ ] CPU/GPU/network monitoring and Bluetooth battery cards
- [ ] Weather, notifications and command palette
- [x] Windows x64 self-contained publish and per-user Setup.exe installer pipeline
- [ ] Tray icon, autostart, hotkeys and multi-monitor placement
- [ ] True backdrop blur / Windows Mica or Acrylic material integration (current glass mode is translucent, not a live background blur)
- [ ] Character animations, additional poses and cursor/music reactions
- [ ] Theme editor with named theme profiles, widget builder and signed extension system
- [ ] Configurable hotkeys, auto-hide, through-click mode and multi-monitor placement
- [ ] Player controls, per-app volume, CPU/GPU/network metrics and device battery
- [ ] QR-based phone transfer and reminders
- [ ] Game mode and focus profiles

## Privacy and safety
- Clipboard history is opt-in and stored locally; it can be disabled and cleared.
- No clipboard content is uploaded to an AI service.
- QR pairing will use a temporary session and explicit device confirmation.
- AI features will disclose what information is sent to the selected provider.
- Command actions will use an allow-list rather than executing arbitrary input.
