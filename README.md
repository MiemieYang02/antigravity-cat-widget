<div align="center">

# Antigravity Cat Widget (`cat-widget`)

**A cute corner-peeking cat-maid mascot & real-time quota companion plugin for Google Antigravity 2.0.**  
Comic thought bubble · Paired press/release SFX · Real-time Gemini & Claude quota card · Bilingual (`EN` / `中文`) · System-tray resident.

**English** · [简体中文](README.zh-CN.md)

[![Code License: MIT](https://img.shields.io/badge/Code%20License-MIT-312e68?style=flat-square)](LICENSE)
[![Zero Dependencies](https://img.shields.io/badge/dependencies-0%20npm%20packages-10b981?style=flat-square)](#installation)
[![Zero Token Overhead](https://img.shields.io/badge/context%20tokens-0-f59e0b?style=flat-square)](#security--zero-overhead-boundaries)
[![Platform](https://img.shields.io/badge/platform-Windows%20%7C%20Sidecar%20Web-6366f1?style=flat-square)](#installation)

</div>

![Antigravity Cat Widget Banner](assets/banner.jpg)

---

## ✨ Features

### 📊 Quota Monitoring & Turn Alerts

- **✨ Real-Time Multi-Pool Quota Bubble**: Displays your remaining **5-hour rolling quota %**, **weekly quota %**, sleek progress bar, and a live ticking **`HH:mm:ss` reset countdown** across `Gemini` and `Claude & GPT` model pools (with `‹` `›` pool switcher buttons right inside the bubble).
- **💬 Per-Turn Cost & Completion Alerts**: Automatically bounces, plays a completion chime (`Minecraft XP Orb`, `Chime A`, or `Cost Chime`), and pops up a coral-red cost summary bubble (`Last Turn Cost: $X.XX · Session $X.XX`) when a background Antigravity turn finishes — so you never miss a finished task while looking at your phone.
- **👀 Approval Needed Prompt**: Gently alerts you with an audio cue and bubble prompt whenever an agent step pauses waiting for your confirmation.
- **🎲 Interactive Bubble Modes**: Click the cat maid to pop open the quota card -> click the bubble once to flip to playful random cat-maid lines (`Headpats = zero bugs ✨`, `Meow~ Plenty of quota left!`, etc.) -> click again to dismiss (or pin it `Always On`).

### 🐾 Interaction, Window Snapping & Background Tray

- **🪶 True Background System-Tray Companion**: Uses native Win32 `WS_EX_TOOLWINDOW` + `WS_EX_NOACTIVATE` — **never clutters `Alt+Tab` or `Win+Tab`**, never steals keyboard focus away from your chat input while typing, and lives quietly in the Windows System Tray (`Antigravity Cat · Quota & Companion`).
- **🪟 Window-Bound vs. Full-Screen Modes**:
  - **`Antigravity Window` Mode (Default)**: Strictly verifies your active `Antigravity.exe` window (via DWM visible frame bounds), rides along smoothly when you drag/resize or switch Antigravity workspaces, and politely hides when Antigravity is minimized or covered by another foreground app.
  - **`Full Screen` Mode**: Acts as a global desktop pet across your entire monitor work area.
- **🧲 Adjustable `1–15` Magnet Snap & Left-Edge Mirror Flip**: Fine-tune the magnetic snap threshold from `1` (~12px, free placement almost everywhere) to `15` (~222px, strong edge magnet). Docking to the left border smoothly mirror-flips the cat maid to face inward while counter-flipping the bubble text so every number stays readable.
- **🧸 Bottom-Anchored Squish Physics**: Pressing down squishes the mascot (`scaleY(0.88) scaleX(1.05)`) with her bottom edge anchored flush to the corner (`59.45%` ratio), rebounding with a spring curve on release.

### 🔊 Paired Audio, Custom Sprites & Bilingual UI

- **🔊 Paired Press & Release Sound Engine**: Built-in **Rubber Duck (`Ya1/Ya2`)** and **Crisp Pack (`D1/D2`)** with 85ms tail-overlap scheduling for snappy, tactile feedback, plus independent mute toggles and volume control.
- **🎨 Custom Local Sprite Import**: Ships with **Gemini Cat Maid** (`assets/gemini-maid.png`), and supports one-click `[Import]` of any transparent `PNG / GIF / WEBP / JPG` character from your computer.
- **🌐 Live Bilingual UI (`English` / `简体中文`)**: Auto-detects your OS language on first launch, with 0ms live switching in both the `☰` popup menu and the Antigravity right-side Auxiliary Pane.

---

## 📸 Live Preview

<div align="center">
<table>
  <tr>
    <td align="center" width="50%">
      <img src="assets/preview-en.jpg" width="380" alt="English Quota Bubble Preview" /><br />
      <sub><b>English UI</b> · Live 5h & Weekly Quota + Reset Countdown</sub>
    </td>
    <td align="center" width="50%">
      <img src="assets/preview-zh.jpg" width="380" alt="Chinese Quota Bubble & Hover Menu Preview" /><br />
      <sub><b>简体中文界面</b> · 实时额度气泡 + 悬停呼出 <code>☰</code> 菜单</sub>
    </td>
  </tr>
</table>
</div>

---

## 🚀 Installation

### Option A: One-Sentence Agent Install (Easiest!)

Just send this single sentence to your **Antigravity 2.0** chat and let the agent install it for you:

```text
Install the GitHub plugin MiemieYang02/antigravity-cat-widget into ~/.gemini/config/plugins/cat-widget and make sure it is enabled.
```

### Option B: Git Clone (Supports easy `git pull` updates)

```powershell
# Windows PowerShell
git clone https://github.com/MiemieYang02/antigravity-cat-widget.git "$env:USERPROFILE\.gemini\config\plugins\cat-widget"
```

### Option C: Download ZIP Archive

1. Download the repository ZIP from GitHub and extract it to `%USERPROFILE%\.gemini\config\plugins\cat-widget` (make sure `plugin.json` is directly inside `cat-widget\`, not nested an extra folder deep).
2. Open **Antigravity 2.0 → Left Sidebar → Customizations → Installed** and verify **`Antigravity Cat Widget`** is toggled **ON**.

---

## 📊 Telemetry Modes (Standalone vs. Paired)

`antigravity-cat-widget` works out of the box and automatically upgrades its quota telemetry when paired with [`yuhuan-dev/antigravity-usage-monitor`](https://github.com/yuhuan-dev/antigravity-usage-monitor):

| Mode | Condition | Available Metrics |
| :--- | :--- | :--- |
| **Full Quota Mode (Recommended)** | [`antigravity-usage-monitor`](https://github.com/yuhuan-dev/antigravity-usage-monitor) is installed & enabled | Official 5h & weekly remaining `%` across `Gemini` / `Claude & GPT` pools, exact reset timers, session USD cost estimate, context `%`, and turn-end cost bubbles |
| **Standalone Mode** | Only `cat-widget` is installed | Zero-config connection to local `ConversationService` — tracks live agent running/idle transitions, interactive squishy mascot, paired SFX, random lines, and turn-completion chimes |

---

## 🎛️ Controls & Settings Reference

| Action / Control | Behavior |
| :--- | :--- |
| **Left-Click Cat Maid** | Squish & bounce + paired press/release SFX + refresh & pop open quota bubble |
| **Drag Cat Maid** | Move freely; snaps to edges within your `1–15` **Snap Dist** and auto-flips on the left border |
| **Click Open Bubble** | 1st click: switch to random cat-maid lines · 2nd click: close bubble (`‹` `›` switches quota pools) |
| **Hover / Right-Click Cat Maid** | Hover reveals top-right `☰` button; clicking `☰` or right-clicking the mascot opens the settings popup |
| **System Tray Icon** | Left-click pops open quota bubble; right-click opens quick actions (`Show Quota`, `Settings`, `Reset Pos`, `Show/Hide`) |
| **Antigravity Aux Pane** | Open **小猫娘挂件** from the right-side Auxiliary Pane for an in-app interactive stage & synced controls |

---

## 📂 Directory Structure

```text
cat-widget/
├── plugin.json              # Antigravity 2.0 native plugin manifest
├── LICENSE                  # MIT License (code)
├── PROVENANCE.md            # Media provenance & upstream credits
├── README.md                # English documentation
├── README.zh-CN.md          # Chinese documentation
├── assets/
│   ├── banner.jpg           # Repository hero banner
│   ├── preview-en.jpg       # Live preview screenshot (English UI)
│   ├── preview-zh.jpg       # Live preview screenshot (Chinese UI)
│   ├── gemini-maid.png      # Built-in Gemini Cat Maid sprite & plugin/tray icon
│   ├── Ya1.mp3 / Ya2.mp3    # Paired press/release sound set (Rubber Duck)
│   ├── D1.mp3 / D2.mp3      # Paired press/release sound set (Crisp Pack)
│   ├── minecraft-exp-orb.wav# Turn completion sound (MC XP Orb)
│   ├── task-end-a.wav       # Turn completion sound (Preset A)
│   ├── cost-default.wav     # Per-turn cost bubble sound
│   └── approve-default.wav  # Waiting-for-approval alert sound
└── sidecars/
    └── cat/
        ├── sidecar.json     # Antigravity Sidecar & Aux Pane declaration
        ├── main.mjs         # Zero-dependency Node.js Sidecar backend & compiler supervisor
        ├── index.html       # Right-side Auxiliary Pane interactive preview & settings UI
        └── CatFloat.cs      # Native Windows WPF background tray & corner overlay source
```

---

## 🛡️ Security & Zero-Overhead Boundaries

- **0 Context Tokens**: Registers no LLM tools, no system rules, and no prompt injections — your model context window stays 100% untouched.
- **No `app.asar` Modification**: Runs strictly through Antigravity 2.0's documented Plugin & Sidecar interfaces; survives client updates cleanly.
- **No Prebuilt `.exe` Binaries in Git**: On Windows, `main.mjs` compiles `CatFloat.cs` locally in `<1s` on first launch using Windows' built-in `.NET Framework` compiler (`csc.exe`) into `~/.gemini/antigravity/sidecar_data/cat-widget/`. Every line of source is human-readable and auditable.
- **100% Local**: Reads only local loopback / local sidecar state; zero external network requests or telemetry.

---

## 🔄 Updating & Uninstalling

- **Update**:
  ```powershell
  git -C "$env:USERPROFILE\.gemini\config\plugins\cat-widget" pull --ff-only
  ```
  *(The Sidecar automatically detects updated `CatFloat.cs` timestamps and recompiles on next launch.)*
- **Disable or Uninstall**: Open **Antigravity 2.0 → Customizations → Installed → Antigravity Cat Widget**, where you can toggle it off live (which automatically exits the background tray companion) or uninstall it.

---

## ❓ FAQ

- **Q: I hid the `☰` button — how do I open settings again?**  
  **A:** Simply **right-click** directly on the cat maid, right-click the **Windows System Tray** cat icon, or open the **Sidecar panel** inside Antigravity 2.0!
- **Q: Where are my preferences and custom sprite settings saved?**  
  **A:** Stored separately in `%USERPROFILE%\.gemini\antigravity\sidecar_data\cat-widget\cat\data\settings.json`, so `git pull` updates never overwrite your settings.

---

## 🙏 Credits & License

- Code is released under the **[MIT License](LICENSE)**.
- Special thanks to [`@padsama-oss`](https://github.com/padsama-oss) ([#2](https://github.com/MiemieYang02/antigravity-cat-widget/issues/2)) for contributing the canonical heterochromia double-bun cat-head sprite, hero banner, and bilingual preview set!
- Media provenance and community inspirations (`MeteorNOX/DeepSeek-Balance-Whale-Widget` & `Feeesack/codex-maid-widget`) are documented in **[PROVENANCE.md](PROVENANCE.md)**.
- *Unofficial community project — unaffiliated with Google, Anthropic, or Mojang.*
