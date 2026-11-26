<div align="center">

<img src="assets/DSniang1.png" width="128" alt="Antigravity Whale Widget" />

# Antigravity Whale Widget (`whale-widget`)

**A faithful port of [`dsh-whale-widget`](https://github.com/MeteorNOX/DeepSeek-Balance-Whale-Widget) & [`codex-maid-widget`](https://github.com/Feeesack/codex-maid-widget) for Google Antigravity 2.0.**  
Corner-peeking whale-maid mascot · Classic comic thought bubble · Paired `Ya1/Ya2` & `D1/D2` press/release sounds · Real-time Gemini/Claude quota card.

English · [简体中文](README.zh-CN.md)

[![License: MIT](https://img.shields.io/badge/Code%20License-MIT-203170?style=flat-square)](LICENSE)
[![Zero Dependencies](https://img.shields.io/badge/dependencies-0%20npm%20packages-10b981?style=flat-square)](#installation)
[![Zero Token Overhead](https://img.shields.io/badge/context%20tokens-0-f59e0b?style=flat-square)](#features)

</div>

---

## ✨ Features

- **🌐 Full Bilingual UI (`English` & `简体中文`)**: Auto-detects OS language on first run with a 1-click live language switcher across the bubble, settings menu, system tray, and sidecar panel.
- **🪶 True Background System-Tray Companion**: Runs silently in the Windows System Tray (`WS_EX_TOOLWINDOW` + `WS_EX_NOACTIVATE` — zero `Alt+Tab` / `Win+Tab` window clutter, never steals keyboard focus, ~35 MB RAM).
- **🐋 Authentic Corner-Peeking Mascot + Custom Role Import**: Ships with the classic `dsh-whale-widget` **Whale Maid (`DSniang1.png`)** and **Gemini Star-Maid (`gemini-maid.png`)** anchored flush to your Antigravity window or screen corner (`59.45%` ratio), plus one-click custom `PNG/GIF/WEBP` role import.
- **💭 Pixel-Accurate `1026×700` Comic Thought Bubble**: Staggered 3-stage pop animation (`b2 → b1 → bshape → text`), displaying live **5h & Weekly Remaining Quota %**, progress bar, live `HH:mm:ss` reset countdown, `< ›` multi-pool switcher, classic random lines on click, and coral-red per-turn cost alerts.
- **🔊 Original Paired Press/Release Audio Engine**: Plays the real `Ya1.mp3 / Ya2.mp3` (DSH Rubber Duck) and `D1.mp3 / D2.mp3` paired press/release sounds with 85ms tail-overlap timing, plus `minecraft-exp-orb.wav`, `task-end-a.wav`, and `cost-default.wav` on turn completion.
- **☰ Classic `#203170` Hamburger Menu + Aux Pane Control**: Hover to reveal the classic 3-bar `☰` settings popup (`1–20` corner-anchored size slider, quarter-screen magnetic snap, left-edge auto horizontal mirror flip with counter-flipped readable text).

---

## 🚀 Installation

```powershell
# Windows PowerShell
git clone https://github.com/MiemieYang02/antigravity-whale-widget.git "$env:USERPROFILE\.gemini\config\plugins\whale-widget"
```

Open **Antigravity 2.0 → Customizations → Installed** and ensure **`whale-widget`** is enabled. (Recommended companion: [`yuhuan-dev/antigravity-usage-monitor`](https://github.com/yuhuan-dev/antigravity-usage-monitor) for official multi-pool quota data.)

---

## 📄 License & Provenance

Code is licensed under [MIT](LICENSE). Upstream design & bundled media provenance are documented in [PROVENANCE.md](PROVENANCE.md) (crediting [MeteorNOX/DeepSeek-Balance-Whale-Widget](https://github.com/MeteorNOX/DeepSeek-Balance-Whale-Widget)).
