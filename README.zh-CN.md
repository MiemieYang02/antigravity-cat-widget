<div align="center">

# Antigravity 小猫娘额度挂件 (`cat-widget`)

**专为 Google Antigravity 2.0 打造的角落探头小猫娘陪伴与实时配额看板插件。**  
右下角贴边探头猫娘 · `1026×700` 漫画思考泡泡 · 成对按压松手音效 · Gemini / Claude 实时额度大字看板 · 中英双语 · 纯后台系统托盘驻留。

[English](README.md) · **简体中文**

[![Code License: MIT](https://img.shields.io/badge/Code%20License-MIT-312e68?style=flat-square)](LICENSE)
[![Zero Dependencies](https://img.shields.io/badge/dependencies-0%20npm%20packages-10b981?style=flat-square)](#安装方式)
[![Zero Token Overhead](https://img.shields.io/badge/context%20tokens-0-f59e0b?style=flat-square)](#安全与零负担边界)
[![Platform](https://img.shields.io/badge/platform-Windows%20%7C%20Sidecar%20Web-6366f1?style=flat-square)](#安装方式)

</div>

![Antigravity 小猫娘额度挂件](assets/banner.jpg)

---

## ✨ 核心特性

### 📊 实时额度看板与回合提醒

- **✨ 多模型池大字配额泡泡**：实时展示 **5 小时滚动剩余百分比**、**周限额剩余百分比**、圆角进度条与 **`HH:mm:ss` 实时跳秒重置倒计时**；泡泡内自带 **`‹` `›` 切换按钮**，一键在 `Gemini` 与 `Claude & GPT` 等配额池之间切换。
- **💬 每轮对话完成提醒与消耗播报**：当后台 Agent 跑完一轮回复时，小猫娘会自动 Q 弹轻跳、播放完成提示音（内置 `Minecraft·经验球`、`提示音 A`、`消耗音`）并弹出珊瑚红字消耗泡泡（`上一轮对话消耗: $X.XX · 会话累计 $X.XX`）——低头刷手机也不怕错过任务收工！
- **👀 待审批授权提醒**：当 Agent 停下来等待你点击确认授权时，自动触发提示音与气泡提醒（`需要你点一下确认哦！`）。
- **🎲 多段趣味气泡交互**：左键戳小猫娘弹出实时额度卡 → 再点一下泡泡切换随机猫娘日常台词（`好模型... ↓`、`好猫娘... ↓`、`摸摸猫耳朵，代码零 Bug ✨`、`我去偷吃小鱼干啦 🐾` 等）→ 再次点击收起（也支持勾选「常驻不收起」）。

### 🐾 交互手感、窗口跟随与后台托盘驻留

- **🪶 纯后台系统托盘程序（不占窗口！）**：采用原生 Win32 `WS_EX_TOOLWINDOW` + `WS_EX_NOACTIVATE` 工具层与右下角系统托盘图标（`Antigravity 小猫娘 · 额度与陪伴`）——**绝不出现在 `Alt+Tab` / `Win+Tab` 窗口列表里**，边打字边戳猫娘也**绝不抢走聊天输入框光标焦点**！
- **🪟 双重活动边界自由选（`Antigravity 窗口` / `全屏桌面`）**：
  - **`Antigravity 窗口` 模式（默认）**：严格校验真实的 `Antigravity.exe` 主进程窗口（绝不误吸浏览器标签页），基于 DWM 真实可视边框跟随拖拽、缩放与多工作区窗口切换；最小化或被其他前台软件盖住该角落时自动礼貌隐身，切回即刻秒现！
  - **`全屏桌面` 模式**：一键切换为全屏幕边缘自由置顶的全局桌面宠物。
- **🧲 `1–15` 档磁吸距离自定义 + 贴左自动镜像翻转**：支持 `1–15` 档精细调节边缘磁吸范围（`1` 档约 `12px` 仅贴边吸附，中间随处停放；`15` 档约 `222px` 强力大磁铁）；吸附到左边缘时角色自动水平镜像转身面向内侧，而泡泡内的文字与数字自动反向保持正向清晰可读。
- **🧸 底部锚定玩偶按压回弹**：严格按 `59.45%` 贴角比例无缝贴合底边，按压时底边不动（`scaleY(0.88) scaleX(1.05)`），松手带过冲阻尼弹簧丝滑回弹。

### 🔊 成对音效、自定义立绘与中英双语

- **🔊 85ms 叠尾衔接成对按压音效**：内置 **小黄鸭 (`Ya1/Ya2`)** 与 **清脆音效组 (`D1/D2`)** 按压/松开成对音频，短按自动提前 85ms 叠尾衔接松手音，手感干脆跟手；支持独立开关、试听与音量滑块。
- **🎨 内置星瞳猫娘 + 一键导入本地立绘**：默认搭载紫发猫耳 **Gemini 星瞳猫娘**（`assets/gemini-maid.png`），菜单点 **`[导入]`** 即可换上你喜欢的任意本地透明 `PNG / GIF / WEBP / JPG` 立绘（托盘图标也会同步切换！）。
- **🌐 中 / 英双语实时热切换（`简体中文` ↔ `English`）**：首次启动自动检测操作系统语言，在右上角 `☰` 菜单或 Antigravity 右侧边栏面板中均可一键 0 秒无感切换中英文界面。

---

## 📸 实机效果预览

<div align="center">
<table>
  <tr>
    <td align="center" width="50%">
      <img src="assets/preview-zh.jpg" width="380" alt="简体中文额度气泡与悬停菜单预览" /><br />
      <sub><b>简体中文界面</b> · 实时额度大字泡泡 + 悬停呼出 <code>☰</code> 菜单</sub>
    </td>
    <td align="center" width="50%">
      <img src="assets/preview-en.jpg" width="380" alt="English Quota Bubble Preview" /><br />
      <sub><b>English UI</b> · Live 5h & Weekly Quota + Reset Countdown</sub>
    </td>
  </tr>
</table>
</div>

---

## 🚀 安装方式

### 方式 A：一句话让 Antigravity 自己装（最省心！）

直接在你的 **Antigravity 2.0** 对话框里发送下面这句话，让它自己动手安装：

```text
帮我把 GitHub 上的 MiemieYang02/antigravity-cat-widget 安装到全局插件目录 ~/.gemini/config/plugins/cat-widget 并确认启用
```

### 方式 B：Git 克隆安装（方便后续一键 `git pull` 升级）

```powershell
# Windows PowerShell
git clone https://github.com/MiemieYang02/antigravity-cat-widget.git "$env:USERPROFILE\.gemini\config\plugins\cat-widget"
```

### 方式 C：下载 ZIP 压缩包手动解压

1. 在本仓库页面点击 **Code → Download ZIP**，解压到 `%USERPROFILE%\.gemini\config\plugins\cat-widget`（确保 `plugin.json` 直接位于 `cat-widget\` 根目录下，不要多套一层文件夹）。
2. 打开 **Antigravity 2.0 → 左侧边栏 Customizations → Installed**，确认 **`Antigravity Cat Widget · 小猫娘额度挂件`** 处于开启状态即可自动上岗！

---

## 📊 配额数据源说明（推荐黄金搭档）

本挂件支持「开箱即用独立模式」与「完整官方多池配额模式」自动切换：

| 运行模式 | 触发条件 | 支持的数据能力 |
| :--- | :--- | :--- |
| **完整配额联动模式（强烈推荐）** | 同时安装并启用 [`yuhuan-dev/antigravity-usage-monitor`](https://github.com/yuhuan-dev/antigravity-usage-monitor) | 自动实时同步 `Gemini` / `Claude & GPT` 官方 5h 与周剩余百分比、精确重置倒计时、本会话美元估算、上下文占用率及每轮红字消耗播报 |
| **独立轻量模式** | 仅安装 `cat-widget` | 免配置直连本机 `ConversationService` 监测对话运行状态，完整支持按压 Q 弹、成对音效、随机台词互动与回合完成叮咚冒泡提醒 |

---

## 🎛️ 交互与菜单操作速查

| 操作位置 | 功能说明 |
| :--- | :--- |
| **左键点小猫娘** | 按压 Q 弹回弹 + 播放成对按压/松手音效 + 刷新并弹出实时额度思考泡泡 |
| **按住拖拽小猫娘** | 在选定区域内自由摆放；靠近边缘小于 `1–15` 档 **磁吸距离** 时自动贴边，贴左边框自动镜像转身 |
| **左键点已打开的泡泡** | 第 1 次点击切换随机猫娘台词 · 第 2 次点击收起泡泡（点泡泡底部 `‹` `›` 可切换模型额度池） |
| **悬停右上角 `☰` / 右键猫娘** | 打开设置弹窗（切换中英文、导入自定义立绘、`1–20` 固定底角缩放、音效试听、`1–15` 磁吸距离等） |
| **右下角系统托盘小图标** | 左键单击直接弹额度泡泡；右键呼出托盘菜单（弹泡泡 / 打开设置 / 回右下角 / 显示或隐藏） |
| **Antigravity 右侧辅助栏** | 在右侧边栏打开 **「小猫娘挂件」** 面板，在软件内也可直接戳猫娘试音效并同步调整全部参数 |

---

## 📂 目录结构

```text
cat-widget/
├── plugin.json              # Antigravity 2.0 原生插件清单
├── LICENSE                  # MIT 开源许可证（代码）
├── PROVENANCE.md            # 素材来源说明与社区致谢
├── README.md                # 英文文档 (English)
├── README.zh-CN.md          # 简体中文文档
├── assets/
│   ├── banner.jpg           # 仓库顶部横幅展示图
│   ├── preview-zh.jpg       # 实机运行截图（简体中文界面）
│   ├── preview-en.jpg       # 实机运行截图（英文界面）
│   ├── gemini-maid.png      # 内置 Gemini 星瞳猫娘立绘 & 插件/托盘头像
│   ├── Ya1.mp3 / Ya2.mp3    # 成对按压/松手音效（小黄鸭）
│   ├── D1.mp3 / D2.mp3      # 成对按压/松手音效（清脆组）
│   ├── minecraft-exp-orb.wav# 回合完成音（Minecraft·经验球）
│   ├── task-end-a.wav       # 回合完成音（预设 A）
│   ├── cost-default.wav     # 每轮消耗提示音
│   └── approve-default.wav  # 等待授权确认提示音
└── sidecars/
    └── cat/
        ├── sidecar.json     # Antigravity Sidecar 与右侧辅助栏面板声明
        ├── main.mjs         # 零依赖 Node.js Sidecar 后端与热编译守护服务
        ├── index.html       # Antigravity 右侧辅助栏可视化互动预览与配置面板
        └── CatFloat.cs      # Windows 原生 WPF 后台托盘与透明贴角挂件源码
```

---

## 🛡️ 安全与零负担边界

- **零上下文 Token 消耗**：不注册任何全局 Rule、Skill 或隐藏 Prompt，绝不占用你的模型上下文窗口或消耗一分钱额度。
- **不修改客户端 `app.asar`**：100% 遵循 Antigravity 2.0 官方原生 Plugin + Sidecar 扩展规范，客户端版本升级不失效、不报损坏。
- **仓库零黑盒 `.exe` 二进制**：Git 仓库仅包含可读可审计的纯文本源码；Windows 首次启动时自动调用系统自带 `.NET Framework` 编译器 (`csc.exe`) 在本地数据目录毫秒级编译运行。
- **纯本地零联网**：仅读取本机回环状态与本地缓存文件，不向任何外部服务器发送请求。

---

## 🔄 更新与卸载

- **更新插件**：
  ```powershell
  git -C "$env:USERPROFILE\.gemini\config\plugins\cat-widget" pull --ff-only
  ```
  *(后台守护服务检测到 `CatFloat.cs` 更新后会自动重新编译生效，你的个人配置与自定义立绘保存在 `sidecar_data` 下不会被覆盖。)*
- **停用或卸载**：在 **Antigravity 2.0 → Customizations → Installed → Antigravity Cat Widget** 页面一键关闭开关（后台托盘进程会自动同步退出）或卸载。

---

## ❓ 常见问题 (FAQ)

- **Q：勾选了「隐藏 ☰ 键」之后怎么重新打开设置菜单？**  
  **A：** 直接在小猫娘身上**点鼠标右键**、右键点击 **Windows 右下角托盘猫娘图标**，或者在 Antigravity 右侧辅助栏打开 **「小猫娘挂件」** 面板即可！
- **Q：切换「仅限 Antigravity 窗口内」后为什么切到全屏浏览器时猫娘不见了？**  
  **A：** 这是专门设计的礼貌避让机制——当 Antigravity 最小化或被其他前台窗口遮挡挂件角落时自动隐身不挡视线，切回 Antigravity 立即秒回；若希望全天候置顶，在 `☰` 菜单将 **磁吸区域** 切换为 **`全屏桌面`** 即可。

---

## 🙏 致谢与开源许可

- 本项目代码基于 **[MIT License](LICENSE)** 开源。
- 特别感谢 [`@padsama-oss`](https://github.com/padsama-oss)（[#2](https://github.com/MiemieYang02/antigravity-cat-widget/issues/2)）贡献双丸子头星卡小猫娘立绘、顶部横幅与双语预览图集基础设计！
- 漫画思考泡泡几何参数与声画交互体验致敬开源社区 [`MeteorNOX/DeepSeek-Balance-Whale-Widget`](https://github.com/MeteorNOX/DeepSeek-Balance-Whale-Widget) 与 [`Feeesack/codex-maid-widget`](https://github.com/Feeesack/codex-maid-widget)，随包媒体素材说明详见 **[PROVENANCE.md](PROVENANCE.md)**。
- *本项目为非官方开源社区插件，与 Google、Anthropic 或 Mojang 无隶属或官方背书关系。*
