# 👁️ FreezingEyes

**Smart in-game tooltip capture tool for Windows.**

FreezingEyes automatically detects, crops, and freezes item descriptions, tooltips, and other temporary UI panels displayed in games.

The application uses **OpenCV-based image analysis** to detect newly appearing interface elements and display them in a separate, movable window.

FreezingEyes was designed especially for people who use **eye trackers or other alternative input methods**, where keeping the cursor over an item while simultaneously reading its description may be difficult or inconvenient.

---

## 🎯 Why FreezingEyes?

Many games display important information only while the mouse cursor remains over an item, link, skill, equipment slot, or another UI element.

For traditional mouse users this usually isn't a problem.

For players using an **eye tracker**, however, moving their gaze away from the object may also move the cursor — causing the tooltip to disappear before it can be read.

FreezingEyes solves this problem by:

1. Detecting the temporary tooltip.
2. Capturing it from the screen.
3. Cropping the relevant area.
4. Displaying it in a separate window.
5. Keeping the captured information visible even after the original tooltip disappears.

This allows the user to freely move their gaze or cursor while continuing to read the captured information.

---

## ✨ Features

- 👁️ Designed with **eye tracker users** in mind
- 🔍 Automatic tooltip detection
- 🧠 OpenCV-based image analysis
- 🖼️ Automatic cropping of detected UI elements
- ❄️ Freeze temporary tooltips on screen
- 🪟 Movable capture windows
- 🔎 Zoom captured images in and out
- 💾 Manual screenshot saving
- 📁 Optional automatic screenshot saving
- 🖱️ Global mouse input detection
- ⚙️ Configurable activation methods
- ⏱️ Configurable capture delay
- 🛑 Configurable cooldown between captures
- 🔄 Baseline frame comparison
- 🎨 Detection of text-heavy and colored-text panels
- 🧩 Multiple detection modes
- 🧹 Automatic cleanup of captured images and application resources

---

## 🧠 OpenCV Detection

The recommended detection mode in FreezingEyes uses **OpenCV**.

Instead of simply taking a fixed screenshot around the cursor, FreezingEyes analyzes the screen and attempts to determine which UI element is actually a tooltip.

The detector can analyze characteristics such as:

- newly appearing screen regions,
- differences between previous and current frames,
- text-heavy areas,
- colored text,
- panel structure,
- alignment of text,
- dark tooltip backgrounds,
- position of detected UI elements.

### Baseline comparison

One of the important parts of the detection system is **baseline frame comparison**.

FreezingEyes keeps previous screen frames and compares them with the current image.

This helps distinguish between:

**Static interface elements**

Examples:

- chat windows,
- inventory backgrounds,
- HUD elements,
- permanent menus.

and:

**Newly appearing elements**

Examples:

- item descriptions,
- equipment statistics,
- bonus information,
- links opened from chat,
- temporary information panels.

This significantly reduces the chance of capturing a permanent UI element instead of the tooltip that just appeared.

---

## 🖱️ Activation Methods

FreezingEyes supports several ways to trigger a capture:

- **Hold mouse button**
- **Double click**
- **Triple click**
- **Quadruple click**

The activation mouse button can also be configured.

Supported buttons include:

- Left mouse button
- Right mouse button
- Middle mouse button

This makes it possible to configure FreezingEyes depending on the game and the user's input method.

---

## 🖼️ Capture Window

After a tooltip is detected, FreezingEyes creates a separate window containing the captured image.

The capture window can be:

- moved around the screen,
- zoomed in,
- zoomed out,
- minimized,
- saved as an image,
- closed when no longer needed.

The original tooltip no longer needs to remain visible.

---

## 💾 Automatic Saving

FreezingEyes can optionally save every successful capture automatically.

You can select a destination folder in the application settings.

Captured images are stored as screenshots and can be reviewed later.

Automatic saving can be disabled if you only want to use temporary overlay windows.

---

## ⚙️ Configuration

The application provides several configurable options:

| Setting | Description |
|---|---|
| Activation button | Mouse button used to trigger detection |
| Activation method | Hold, double, triple, or quadruple click |
| Detection method | Selects the tooltip detection algorithm |
| Hold time | Time required to hold the activation button |
| Click delay | Maximum delay between consecutive clicks |
| Capture delay | Delay before tooltip detection begins |
| Cooldown | Minimum time between captures |
| Auto Save | Automatically saves successful captures |
| Save Folder | Directory used for automatic screenshots |

---

## 🧩 Detection Modes

FreezingEyes currently contains multiple detection methods.

### OpenCV

The recommended method.

Uses image processing and frame comparison to locate newly appearing tooltip-like UI elements.

### Legacy Bounding Box

The original heuristic detection method.

It remains available as an alternative for games where the OpenCV detector does not perform well.

### Legacy Exact Shape

Alternative legacy capture mode intended for more precise cropping.

Different games render their interfaces differently, so keeping multiple detection methods allows users to choose the one that works best for a particular game.

---

## 🖥️ Requirements

FreezingEyes is currently designed for **Windows**.

### Development requirements

- Windows
- .NET 10
- Windows Forms
- OpenCvSharp
- MouseKeyHook

A compatible OpenCV/OpenCvSharp Windows runtime is also required when building the application from source.

---

## 🛠️ Building From Source

Clone the repository:

```bash
git clone https://github.com/YOUR_USERNAME/FreezingEyes.git
```

Open the project directory:

```bash
cd FreezingEyes
```

Restore NuGet packages:

```bash
dotnet restore
```

Build the project:

```bash
dotnet build
```

Or open the project in **Visual Studio** and build it normally.

---

## 🚧 Project Status

FreezingEyes is currently under active development.

Tooltip detection can behave differently depending on:

- game UI design,
- tooltip transparency,
- background animations,
- text colors,
- resolution,
- UI scaling,
- other interface elements displayed near the tooltip.

The detection algorithm will continue to be improved based on testing in different games and UI environments.

---

## 🐛 Reporting Problems

If FreezingEyes detects the wrong UI element or fails to detect a tooltip, please open a GitHub Issue.

When reporting a detection problem, it is helpful to include:

- the game name,
- a screenshot showing the tooltip,
- the selected detection mode,
- screen resolution,
- UI scaling if applicable,
- a short description of what FreezingEyes detected incorrectly.

Screenshots are particularly useful for improving the detection algorithm.

---

## 🤝 Contributing

Contributions are welcome.

You can help by:

- reporting detection problems,
- testing FreezingEyes in different games,
- suggesting accessibility improvements,
- improving tooltip detection,
- optimizing OpenCV processing,
- improving the user interface,
- submitting pull requests.

Accessibility-related feedback from users of **eye trackers and alternative input devices** is especially valuable.

---

## ♿ Accessibility

The primary goal of FreezingEyes is to make temporary game UI information easier to access.

While the project was initially designed around eye tracker usage, it may also be useful for people using:

- alternative pointing devices,
- head tracking,
- accessibility controllers,
- limited-mobility input setups,
- other assistive technologies.

If you use an accessibility device and FreezingEyes could better support your setup, feel free to suggest improvements.

---

## 🔒 Privacy

FreezingEyes performs screen capture and image analysis locally on the user's computer.

The application is designed to analyze captured screen regions for tooltip detection.

FreezingEyes does not require an online account or cloud-based image processing for its core detection functionality.

---

## 📜 License

FreezingEyes is licensed under the **GNU General Public License v3.0 (GPL-3.0)**.

You are free to use, study, modify, and redistribute the software under the terms of the GPL-3.0 license.

Modified versions distributed to others must comply with the requirements of the GPL-3.0 license.

See the `LICENSE` file for the complete license text.

---

## 👨‍💻 Author

**Created by Artur Świerczyński**

FreezingEyes started as a project focused on making temporary in-game information easier to access for people using eye trackers and alternative input methods.

---

## ⭐ Support the Project

If FreezingEyes is useful to you, consider giving the repository a **Star ⭐**.

It helps the project reach more users who may benefit from it.
