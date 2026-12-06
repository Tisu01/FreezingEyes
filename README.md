# 👁️ FreezingEyes

**FreezingEyes** is a lightweight Windows accessibility tool that allows users to capture, freeze, and keep screen regions visible after they would normally disappear.

The application was designed primarily for users of eye trackers and alternative input devices, but it can be useful for anyone who needs to preserve temporary on-screen information.

---

# 🎯 Why FreezingEyes?

Many games and applications display important information only while the cursor remains over an item, tooltip, menu entry, or interface element.

For users of eye tracking systems, moving their gaze away may also move the mouse cursor, causing the information to disappear before it can be fully read.

FreezingEyes solves this problem by allowing the user to:

- Capture any screen region
- Freeze the captured image in a separate overlay window
- Continue reading after the original UI element disappears
- Reopen previous captures from history

---

# ✨ Features

- ✅ Screen Region Capture
- ✅ Overlay Windows
- ✅ Persistent Capture History
- ✅ Thumbnail Gallery
- ✅ Individual Capture Deletion
- ✅ Multi-Monitor Support
- ✅ Configurable Mouse Trigger Button
- ✅ Configurable Click Count Trigger
- ✅ Configurable Time Window
- ✅ Configurable Cooldown
- ✅ Automatic 30-Second Selection Timeout
- ✅ Dashboard View
- ✅ Settings Persistence
- ✅ Local Capture Storage
- ✅ Reopen Previous Captures

---

# 🖱️ Activation

FreezingEyes can be activated using a configurable mouse trigger.

### Supported Buttons

- Left Mouse Button
- Middle Mouse Button
- Right Mouse Button

### Supported Click Counts

- Double Click
- Triple Click
- Quadruple Click
- Custom Click Count

The activation method can be configured in the Settings menu.

---

# 📂 Capture History

Captured regions are automatically stored on disk and remain available between application launches.

History provides:

- Thumbnail previews
- Persistent storage
- Reopening previous captures
- Individual capture deletion
- Quick preview gallery

---

# 🖥️ Multi-Monitor Support

FreezingEyes fully supports multi-monitor setups, including configurations where secondary displays are positioned to the left of the primary monitor.

Screen selection works across the entire virtual desktop.

---

# ⚙️ Configuration

FreezingEyes provides several configurable options:

| Setting | Description |
|----------|-------------|
| Trigger Button | Mouse button used to activate capture |
| Click Count | Number of clicks required |
| Time Window | Maximum delay between clicks |
| Cooldown | Minimum time between captures |
| History | Enable or disable capture history |

Settings are automatically saved and restored between sessions.

---

# ⏱️ Selection Timeout

To prevent accidental freezes from remaining active forever, the capture overlay automatically closes after 30 seconds if no selection is made.

The user may also cancel manually using:

- **Escape**
- Closing the overlay window

---

# 🖼️ Overlay Windows

Captured regions are displayed in separate overlay windows.

This allows the user to:

- Move the capture anywhere on screen
- Continue reading after the original element disappears
- Keep multiple captures open simultaneously

---

# 💾 Storage

All captures are stored locally on the user's computer.

Images are saved inside the application's capture directory and automatically reappear in History after restarting the application.

No cloud services or online processing are required.

---

# ♿ Accessibility

The primary goal of FreezingEyes is to make temporary on-screen information easier to access.

The application may be useful for users of:

- Eye trackers
- Head tracking systems
- Alternative pointing devices
- Accessibility controllers
- Limited-mobility input setups
- Other assistive technologies

---

# 🖥️ Requirements

### Runtime

- Windows
- .NET 10 Runtime

### Development

- Windows
- .NET 10 SDK
- Windows Forms

---

# 🛠️ Building From Source

Clone the repository:

```bash
git clone https://github.com/Tisu01/FreezingEyes.git
```

Open the project:

```bash
cd FreezingEyes
```

Restore packages:

```bash
dotnet restore
```

Build:

```bash
dotnet build FreezeEyes.csproj
```

Publish Release:

```bash
dotnet publish FreezeEyes.csproj -c Release -r win-x64 --self-contained true
```

---

# 🚧 Project Status

**Version 1.0.0**

Core functionality is complete and fully usable.

Future versions may introduce:

- Additional trigger methods
- System tray support
- Startup integration
- Further accessibility improvements

---

# 🔒 Privacy

FreezingEyes performs all operations locally.

The application:

- Does not require an account
- Does not upload screenshots
- Does not use cloud processing
- Does not collect user data

All captures remain on the user's computer.

---

# 📜 License

FreezingEyes is licensed under the GNU General Public License v3.0 (GPL-3.0).

See the LICENSE file for the complete license text.

---

# 👨‍💻 Author

**Artur Świerczyński**

FreezingEyes was created as an accessibility-focused utility designed to make temporary screen information easier to access and read.

---

# ⭐ Support the Project

If FreezingEyes is useful to you, consider giving the repository a Star ⭐.

It helps the project reach more users who may benefit from it.
