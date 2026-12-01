# Architecture & Technical Details

## Overview

Skill Finder is a single-process WPF application. It scans local skill directories, queries online skill hubs, and presents both in a unified, responsive UI. All network calls are best-effort: failures degrade to empty states rather than blocking the UI.

```
┌─────────────────────────────────────────────────────────────┐
│                       MainWindow (WPF)                       │
│  Home / Local Search / Communities / Agents                  │
└───────────────┬─────────────────────────────────┬───────────┘
                │                                 │
      ┌─────────▼──────────┐            ┌─────────▼──────────┐
      │ Local sub-system   │            │ Online sub-system  │
      │ SkillScanner       │            │ RemoteSearch       │
      │ Fuzzy              │            │ Translator         │
      └─────────┬──────────┘            └─────────┬──────────┘
                │                                 │
      ┌─────────▼──────────┐            ┌─────────▼──────────┐
      │ ~/.xxx/skills      │            │ SkillHub / GitHub  │
      │ SKILL.md           │            │ MyMemory API       │
      └────────────────────┘            └────────────────────┘
```

## Project layout

| Path | Responsibility |
| --- | --- |
| `App.xaml` / `App.xaml.cs` | Application lifecycle, tray icon, single-instance mutex, uninstall entry point |
| `MainWindow.xaml` / `.cs` | Views, search orchestration, grouping, loading/empty states, actions |
| `Models.cs` | `SkillItem`, `AgentInfo`, `CommunityItem` view models |
| `Catalog.cs` | Built-in agent directory and curated community list (bilingual) |
| `Controls/ResponsiveGrid.cs` | Custom `Panel` that computes column count from available width |
| `Converters.cs` | Brush / visibility converters |
| `I18n/Loc.cs` | Bilingual string table with indexer binding and change notification |
| `Services/SkillScanner.cs` | Local skill discovery and YAML frontmatter parsing |
| `Services/Fuzzy.cs` | Subsequence + typo-tolerant scoring |
| `Services/RemoteSearch.cs` | SkillHub API, GitHub search API, web-search fallbacks |
| `Services/Translator.cs` | EN → ZH translation with cache and concurrency limit |
| `Services/LogoProvider.cs` | Embedded logos, executable icons, site favicon discovery |
| `Services/AppSettings.cs` | Theme, language, auto-translate, usage counts |
| `Services/ThemeManager.cs` | Runtime theme dictionary swap |
| `Theme/Dark.xaml` / `Light.xaml` | Semantic brushes used via `DynamicResource` |
| `Assets/logos/` | 21 embedded 128 px brand logos |
| `Installer/` | .NET Framework 4.8 setup wizard embedding the app |

## Local skill scanning

`SkillScanner` walks known agent skill roots and parses `SKILL.md`. The frontmatter parser reads the YAML block between `---` delimiters and supports:

- scalar values (`name: pdf`)
- folded/literal block scalars (`description: |`, `description: >`) with continuation lines

Each discovered skill becomes a `SkillItem` with `Source = "本地"`, `LocalPath` and the owning agent name. Duplicate names across agents are collapsed in `MainWindow` before display.

## Fuzzy matching

`Fuzzy.Rank` scores candidates by:

1. exact prefix / substring match
2. ordered-subsequence match with gap penalty
3. description match
4. Levenshtein-style typo tolerance (edit distance ≤ 2)

Results are sorted by score descending, then by name. An empty query returns all items.

## Online search

`RemoteSearch` calls:

- **SkillHub**: `https://lightmake.site/api/v1/search?q=…&limit=…`
- **GitHub**: `https://api.github.com/search/repositories?q=…+skill&sort=stars`

Gitee's search API requires a token, so the UI falls back to opening its web search.

The home page runs both sources concurrently and uses a monotonically increasing token to discard stale responses. Failures are swallowed into empty lists, so the UI always settles into a defined state.

## Home search flow

1. `HomeSearch_TextChanged`: update placeholder/clear button, render local results immediately, restart the 450 ms debounce.
2. `RunHomeSearchAsync`: increment token → set busy → render loading state → await both sources → if token still current, replace results, clear busy, render, translate.
3. Enter or Search button: stop the debounce and trigger immediately.
4. Clear button: cancel pending work, clear results, refocus the input.

`RefreshHome` decides visibility for: group counts, per-group empty states, the loading bar and the global no-result banner.

## Theming

All theme-dependent brushes are semantic keys (`BgBrush`, `CardBrush`, `TextBrush`, `AccentBrush`, …) in `Theme/Dark.xaml` and `Theme/Light.xaml`. UI styles reference them via `DynamicResource`. `ThemeManager.Apply` replaces `Application.Current.Resources.MergedDictionaries[0]`, which repaints the whole app without recreating views.

## Internationalization

`Loc` exposes `this[string key]` and implements `INotifyPropertyChanged`. Bindings use:

```xaml
{Binding [home.group.local], Source={x:Static i18n:Loc.Instance}}
```

`SetLang` raises `PropertyChanged("Item[]")`, refreshing every bound string at once, and raises `LanguageChanged` so code-generated strings and translated descriptions are re-rendered.

## Auto-translation

`Translator.ToChineseAsync`:

1. skips text containing CJK characters or too short to be meaningful
2. checks an in-memory `ConcurrentDictionary` and a disk cache
3. calls MyMemory (`langpair=en|zh-CN`) through a `SemaphoreSlim(3)` gate
4. rejects quota warnings and non-Chinese responses
5. persists up to 4000 cached entries to `%LOCALAPPDATA%\SkillFinder\translate-cache.json`

## Responsive grid

`ResponsiveGrid` overrides `MeasureOverride` / `ArrangeOverride`. Column count is `floor((width + gap) / (minWidth + gap))`, minimum 1; the remaining width is divided evenly so cards fill the container without a blank right column. Item height is fixed per view (home cards 152, community cards 158, agent cards 180).

## Logo pipeline

Priority for each card:

1. embedded PNG in `Assets/logos/` (offline, consistent quality)
2. icon extracted from the installed executable (`Icon.ExtractAssociatedIcon`)
3. favicon.im high-resolution endpoint
4. `apple-touch-icon` / `og:image` parsed from the official site HTML
5. `/favicon.ico`

SVG-only sites were pre-rasterized at development time into the embedded PNG set. If everything fails, a colored initial tile is shown.

## Installer & uninstall

`Installer/Setup.csproj` targets .NET Framework 4.8 and embeds the self-contained app as a resource. The wizard asks for the UI language (default Chinese), writes it to `HKCU\Software\SkillFinder\Language`, copies the app to `%LOCALAPPDATA%\Programs\SkillFinder`, creates shortcuts and registers an uninstall entry under `HKCU\...\Uninstall\SkillFinder`.

Uninstall is handled by the app itself with `--uninstall`. Because a running executable cannot delete itself, it writes a temporary batch script that waits for exit, deletes the binary and removes the install directory.

## Design decisions

- **WPF over Electron**: far smaller binary and native Windows integration.
- **Self-contained publish**: works on machines without the .NET runtime.
- **Best-effort network**: no blocking modal errors; empty states explain what happened.
- **Semantic theme keys + DynamicResource**: instant theme switching without view recreation.
- **Embedded logos**: avoids broken images and network dependency in offline scenarios.
- **Local-only "Local Search"**: satisfies the requirement that this specific view never touches remote sources.
