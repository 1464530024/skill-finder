# Skill Finder

<p align="center">
  <a href="#cn">中文</a> · <a href="#en">English</a>
</p>

[![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-blue.svg)](https://www.microsoft.com/windows)
[![.NET](https://img.shields.io/badge/.NET-8.0-7B5CFF.svg)](https://dotnet.microsoft.com/)
[![License](https://img.shields.io/badge/license-MIT-green.svg)](LICENSE)

<a id="cn"></a>

## 中文

一款轻量、原生的 Windows 桌面工具，用于发现和使用 AI Agent 的 Skill。基于 WPF + .NET 8，单文件自包含发布，无需 Electron 或额外运行时。

> 一次输入，同时检索本机已安装的 skill 与在线 skill 市场，结果按「本地原装」与「在线搜索」两组分类展示。

### 功能

**首页 · 统一搜索**
- **输入即搜索**：本地技能即时过滤；在线来源（SkillHub、GitHub）450ms 防抖检索。
- **回车 / 搜索按钮**：立即触发在线搜索；`✕` 清空输入与结果。
- **两组结果**，顺序固定：① 本地原装（绿色标记，本机已安装）② 在线搜索（紫色标记，来自 SkillHub / GitHub）。
- 每组有独立标题、说明、数量与空状态提示；两组均为空时显示醒目的无结果提示。
- 每张卡片展示名称、来源徽标、简介、作者 / 下载量等元信息，以及「复制给 AI 安装」「查看来源」操作。

**其他页面**

| 页面 | 说明 |
| --- | --- |
| 本地检索 | **仅检索本机已安装 skill**，支持模糊匹配与错拼容错；无本地技能或无结果时给出明确提示 |
| 技能社区 | 国内外主流 skill 社区卡片与品牌 Logo，支持站内在线检索 |
| Agent 广场 | 自动探测本机已安装 Agent，读取真实程序图标与状态，一键跳转官网安装页 |

**体验细节**
- **复制给 AI 安装**：复制 `请根据 <项目网址> 项目网址，安装 @<技能名>`
- **中英双语界面**：右上角切换，译文随语言同步更新
- **简介自动翻译**：英文简介自动译为中文（MyMemory + 本地缓存），可随时关闭
- **深浅主题**：标题栏太阳 / 月亮线条图标切换
- **系统托盘**：关闭即最小化到托盘，双击图标恢复
- **响应式布局**：卡片网格随窗口宽度自动铺满

### 安装与卸载

从 [Releases](../../releases/latest) 下载 `SkillFinder-Setup.exe` 并运行。安装向导可选择界面语言（默认中文，可选 English）。程序安装到 `%LOCALAPPDATA%\Programs\SkillFinder`，自动创建开始菜单 / 桌面快捷方式，并注册卸载项。

也可下载 `SkillFinder.exe` 免安装直接使用。

卸载：控制面板 → 应用和功能 → Skill Finder → 卸载，或运行：

```powershell
& "$env:LOCALAPPDATA\Programs\SkillFinder\SkillFinder.exe" --uninstall
```

### 命令行参数

| 参数 | 说明 |
| --- | --- |
| `--query=pdf` | 带关键词启动并立即搜索 |
| `--view=home\|local\|community\|agents` | 指定初始页面 |
| `--uninstall` | 卸载程序、快捷方式与本地配置 |

### 本机技能扫描目录

程序在运行时读取常见 Agent 技能目录中的 `SKILL.md`（如 `~/.workbuddy/skills`、`~/.codex/skills`、`~/.claude/skills`、`~/.cursor/skills` 等），解析 `name`、`description`（支持 `|` / `>` 块标量）、`version`、`author` 等 frontmatter 字段。

**本项目不包含任何特定机器上的技能列表** —— 所有本地技能都在用户自己的设备上运行时发现。

### 文档

- [架构与技术说明](docs/ARCHITECTURE.md)
- [贡献指南](CONTRIBUTING.md)
- [版本说明](RELEASE_NOTES.md)

### 从源码构建

环境：Windows 10/11、.NET 8 SDK。

```bash
dotnet publish -c Release -o publish
cd Installer && dotnet build -c Release
```

产物：`publish/SkillFinder.exe`、`Installer/bin/Release/net48/SkillFinder-Setup.exe`。

### 技术栈

WPF (.NET 8)、WinForms 托盘图标、`System.Text.Json` 配置与缓存、`HttpClient` 访问 SkillHub / GitHub / 翻译 API、自定义 `ResponsiveGrid` 面板。安装器使用 .NET Framework 4.8（Windows 10/11 自带）。

### 许可证

[MIT](LICENSE)。品牌 Logo 归各自所有者所有，仅用于标识对应产品与服务。

---

<a id="en"></a>

## English

A lightweight, native Windows desktop app for discovering and using AI agent skills. Built with WPF on .NET 8 and shipped as a single self-contained executable — no Electron, no extra runtime.

> Search installed skills on your machine **and** online skill markets in one place, with results grouped into **Installed locally** and **Online results**.

### Features

**Home · unified search**
- **Type to search**: local skills filter instantly; online sources (SkillHub, GitHub) are queried with a 450 ms debounce.
- **Enter / Search button**: triggers an immediate online search; `✕` clears the query and all results.
- **Two grouped result sections**, in order: ① Installed locally (green marker) ② Online results (violet marker, from SkillHub / GitHub).
- Each group has its own heading, description, count and empty-state message. When both are empty, a prominent no-result banner is shown.
- Each result card shows name, source badge, description, metadata (author / downloads / stars), and actions.

**Other views**

| View | Purpose |
| --- | --- |
| Local Search | Fuzzy search over **installed skills only**, with typo tolerance; clear hints when no local skills exist or nothing matches |
| Communities | Curated cards for Chinese and international skill communities with real logos; inline online search |
| Agents | Detects installed agents, shows their real program icons and status, one-click jump to official install pages |

**Quality-of-life**
- **Copy for AI**: copies `请根据 <project url> 项目网址，安装 @<skill name>` to the clipboard.
- **Bilingual UI**: Chinese / English toggle; translated descriptions update immediately on language switch.
- **Auto-translate**: English descriptions translated to Chinese via MyMemory with an on-disk cache; can be disabled.
- **Light / dark theme**: sun/moon line icon in the title bar.
- **System tray**: close minimizes to tray; double-click the tray icon to restore.
- **Adaptive layout**: responsive grid redistributes columns to fill the available width.

### Installation

Download `SkillFinder-Setup.exe` from the [latest release](../../releases/latest) and run it. The wizard lets you choose the UI language (Chinese by default, English optional). It installs to `%LOCALAPPDATA%\Programs\SkillFinder`, creates Start Menu / Desktop shortcuts and registers an uninstall entry.

You can also grab `SkillFinder.exe` for a portable, no-install experience.

Uninstall: Control Panel → Apps and Features → Skill Finder → Uninstall, or run:

```powershell
& "$env:LOCALAPPDATA\Programs\SkillFinder\SkillFinder.exe" --uninstall
```

### Command-line options

| Option | Description |
| --- | --- |
| `--query=pdf` | Start with a keyword and immediately search |
| `--view=home\|local\|community\|agents` | Open a specific page |
| `--uninstall` | Remove the app, shortcuts and local preferences |

### Supported local skill locations

At runtime the app reads `SKILL.md` from common agent skill directories (e.g. `~/.workbuddy/skills`, `~/.codex/skills`, `~/.claude/skills`, `~/.cursor/skills`) and parses frontmatter fields such as `name`, `description` (including `|` / `>` block scalars), `version` and `author`.

No list of skills from any particular machine is bundled with this project — all local skills are discovered at runtime on the user's own device.

### Documentation

- [Architecture & technical details](docs/ARCHITECTURE.md)
- [Contributing](CONTRIBUTING.md)
- [Release notes](RELEASE_NOTES.md)

### Build from source

Requirements: Windows 10/11, .NET 8 SDK.

```bash
dotnet publish -c Release -o publish
cd Installer && dotnet build -c Release
```

Outputs: `publish/SkillFinder.exe` and `Installer/bin/Release/net48/SkillFinder-Setup.exe`.

### Tech stack

WPF (.NET 8), WinForms NotifyIcon, `System.Text.Json` for settings and caches, `HttpClient` for SkillHub / GitHub / translation APIs, and a custom `ResponsiveGrid` panel. The installer targets .NET Framework 4.8, which ships with Windows 10/11.

### License

[MIT](LICENSE). Brand logos remain the property of their respective owners and are included for identification purposes only.
