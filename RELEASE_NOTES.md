# Release Notes

## v1.0.0 — Initial public release

First public release of Skill Finder, a native Windows desktop app for finding and using AI agent skills.

### Highlights

- **Unified home search**: type once to search installed skills and online skill markets. Local results filter instantly; online results are fetched from SkillHub and GitHub with debounce and race protection.
- **Grouped results**: [Installed locally] and [Online results] sections, each with count, description and dedicated empty state; a prominent no-result banner when both are empty.
- **Local Search page**: fuzzy matching over installed skills only (typo tolerant), with explicit hints when no local skills exist or nothing matches.
- **Communities page**: curated Chinese and international skill communities with brand logos and inline online search.
- **Agents page**: automatic detection of installed agents, real program icons, status badges and one-click jump to install pages.
- **Copy install prompt**: one click copies a ready-to-paste instruction for your AI assistant.
- **Bilingual UI**: Chinese / English, with automatic translation of English descriptions (toggleable).
- **Light / dark theme** with sun/moon line icon.
- **System tray** support and adaptive, full-width responsive layout.
- **Setup wizard** with language selection, shortcuts and clean uninstall.

### Installation

- `SkillFinder-Setup.exe` — installer (choose Chinese or English during setup).
- `SkillFinder.exe` — portable single-file build, no installation required.

Windows 10/11, x64. Both binaries are self-contained and include the .NET 8 runtime.

### Notes

- SkillHub and GitHub are queried over the network; if unavailable, the app shows an empty online group while local search keeps working.
- Gitee search requires an API token, so the app opens Gitee's web search instead.
- Translation uses the free MyMemory endpoint; results are cached locally and can be disabled.
- Brand logos belong to their respective owners.

### Full documentation

See [README.md](README.md) and [Architecture](docs/ARCHITECTURE.md).
