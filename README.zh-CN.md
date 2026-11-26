<div align="center">

<img src="assets/DSniang1.png" width="128" alt="Antigravity Whale Widget" />

# Antigravity 小鲸鱼额度挂件 (`whale-widget`)

**原汁原味移植自 [`dsh-whale-widget`](https://github.com/MeteorNOX/DeepSeek-Balance-Whale-Widget) 与 [`codex-maid-widget`](https://github.com/Feeesack/codex-maid-widget) 的 Google Antigravity 2.0 桌面挂件插件。**  
右下角贴边探头小鲸鱼 · 原版 `1026×700` 漫画思考泡泡 · 原版小黄鸭 `Ya1/Ya2` 成对按压松手音效 · 实时 Gemini / Claude 额度大字看板。

[English](README.md) · 简体中文

[![License: MIT](https://img.shields.io/badge/Code%20License-MIT-203170?style=flat-square)](LICENSE)
[![Zero Dependencies](https://img.shields.io/badge/dependencies-0%20npm%20packages-10b981?style=flat-square)](#安装方法)
[![Zero Token Overhead](https://img.shields.io/badge/context%20tokens-0-f59e0b?style=flat-square)](#核心特性)

</div>

---

## ✨ 核心特性

- **🌐 中英双语自由切换 (`简体中文` / `English`)**：首次启动自动识别系统语言，菜单与面板均支持一键无感实时切换中英文，方便国内外开发者开箱即用。
- **🪶 纯后台系统托盘驻留（不占 `Alt+Tab`）**：与 Codex 女仆挂件一致，采用原生后台工具层与系统托盘图标（`Antigravity 小鲸鱼 · 额度与陪伴`），**绝不污染 `Alt+Tab` / `Win+Tab` 窗口视图，点击不抢输入框焦点**，内存仅约 35MB。
- **🐋 原版贴角探头立绘 + 一键导入角色**：内置 `dsh-whale-widget` 经典 **小鲸鱼 (`DSniang1.png`)** 与 **Gemini 星瞳娘 (`gemini-maid.png`)**，支持绑定 **仅限 Antigravity 窗口内** 或 **全屏桌面**，以及 `1–15` 档磁吸距离自定义！
- **💭 逐像素复刻 `1026×700` 漫画思考泡泡**：完整还原小圆圈 `b2 → b1 → 大椭圆` 三段渐次弹出动画；默认展示 **✨ Gemini 额度大字剩余百分比 + 进度条 + 5h/周额度 + `HH:mm:ss` 重置倒计时 + 多额度池切换**，再次点击切换经典随机台词（`好模型... ↓`、`压力一只蓝色大肥鱼` 等），回合结束自动弹出红字消耗泡泡！
- **🔊 原版成对按压/松手音效**：完整集成原版 **小黄鸭 (`Ya1.mp3 / Ya2.mp3`)** 与 **默认音效组 (`D1.mp3 / D2.mp3`)**（带 85ms 尾音衔接重叠手感）以及 **Minecraft 经验球 (`minecraft-exp-orb.wav`)** 回合完成提示音！
- **☰ 原版 `#203170` 汉堡菜单与四分之区磁吸翻转**：悬停显示右上角 `☰` 设置菜单（`1–20` 固定底角无抖动缩放、四分之区贴边磁吸、贴左自动整体镜像且文字保持正向可读）。

---

## 🚀 安装方法

```powershell
# Windows PowerShell
git clone https://github.com/MiemieYang02/antigravity-whale-widget.git "$env:USERPROFILE\.gemini\config\plugins\whale-widget"
```

打开 **Antigravity 2.0 → 左侧 Customizations → Installed** 确认 **`whale-widget`** 已开启即可！（推荐搭配 [`yuhuan-dev/antigravity-usage-monitor`](https://github.com/yuhuan-dev/antigravity-usage-monitor) 自动同步官方多模型池精确配额。）

---

## 📄 开源协议与素材说明

代码基于 [MIT License](LICENSE) 开源；上游致谢与随包美术/音效素材来源说明详见 [PROVENANCE.md](PROVENANCE.md)（致谢 [MeteorNOX/DeepSeek-Balance-Whale-Widget](https://github.com/MeteorNOX/DeepSeek-Balance-Whale-Widget)）。
