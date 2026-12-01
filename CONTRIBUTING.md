# Contributing

Thanks for your interest in Skill Finder.

## Development setup

- Windows 10/11
- .NET 8 SDK
- Visual Studio 2022 (optional but convenient) or any editor with C# support

```bash
git clone <repository-url>
cd SkillFinder
dotnet restore
dotnet build -c Release
```

Run directly with `dotnet run --project SkillFinder.csproj`, or publish a single-file build:

```bash
dotnet publish -c Release -o publish
```

## Code conventions

- C# 12, file-scoped namespaces.
- UI strings live in `I18n/Loc.cs` — never hardcode user-facing text in XAML or code-behind.
- Theme-dependent brushes must be semantic keys in `Theme/Dark.xaml` and `Theme/Light.xaml`, referenced with `DynamicResource`.
- Network calls must be best-effort: catch failures and degrade to an empty state.
- Keep `Local Search` strictly local; remote queries belong to the home page and Communities view.

## Adding a skill source

1. Add a method to `Services/RemoteSearch.cs` returning `List<SkillItem>`.
2. Map the source name to a badge color in `MainWindow.xaml` (`SkillCard` / `HomeCard` triggers).
3. Add the source to the home search task list in `RunHomeSearchAsync`.
4. Add i18n keys if the source needs a label.

## Adding an agent

Add an `AgentInfo` entry to `Catalog.CreateAgents()` with:

- `Id`, `Name`, `Vendor`
- bilingual descriptions (`DescZh` / `DescEn`)
- `DownloadUrl` (used by the "Agent install page" action)
- `ExeCandidates` and `SkillDirCandidates` for local detection
- `LogoKey` matching a PNG in `Assets/logos/`

## Adding a logo

Place a 128×128 PNG with transparent background in `Assets/logos/<key>.png` and set `LogoKey` on the item. Logos are included as WPF `Resource` items in the project file.

## Pull requests

- Keep changes focused; describe the user-visible behavior in the PR body.
- Verify both light and dark themes and both languages.
- Do not commit build output (`bin/`, `obj/`, `publish/`, `dist/`) — see `.gitignore`.
- Do not commit local configuration, scan results, or screenshots containing your own skill list.

## Privacy

The app discovers skills on the user's machine at runtime. Please do not include personal skill lists, local paths, or screenshots showing installed skills in issues or pull requests.

## License

By contributing you agree that your contributions will be licensed under the MIT License.
