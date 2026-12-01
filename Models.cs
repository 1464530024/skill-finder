using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using SkillFinder.I18n;

namespace SkillFinder;

/// <summary>统一的 skill 条目（本地扫描结果与在线检索结果共用）。</summary>
public sealed class SkillItem : INotifyPropertyChanged
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";

    private string? _translated;

    /// <summary>实际展示的简介：中文界面且开启自动翻译时优先展示译文。</summary>
    public string DisplayDescription =>
        Loc.IsChinese && AppSettings.AutoTranslate && _translated is not null
            ? _translated
            : Description;

    public bool HasTranslation => _translated is not null;

    public void SetTranslation(string text)
    {
        _translated = text;
        Raise(nameof(DisplayDescription));
    }

    /// <summary>语言或翻译开关变化后刷新展示文本。</summary>
    public void RefreshDisplay() => Raise(nameof(DisplayDescription));

    public string Url { get; set; } = "";
    public string Source { get; set; } = "";      // 本地 / SkillHub / GitHub / Gitee
    public string AgentName { get; set; } = "";   // 本地技能归属的 Agent
    public string LocalPath { get; set; } = "";   // 本地技能目录
    public string Meta { get; set; } = "";        // 附加信息（下载量 / stars / 作者）
    public int Score { get; set; }
    public bool IsLocal => Source == "本地";

    /// <summary>「复制给 AI 安装」使用的提示词。</summary>
    public string InstallPrompt => $"请根据 {InstallUrl} 项目网址，安装 @{Name}";

    public string InstallUrl =>
        string.IsNullOrWhiteSpace(Url) ? SourceHome : Url;

    public string SourceHome => Source switch
    {
        "SkillHub" => "https://skillhub.cn",
        "GitHub" => "https://github.com/topics/claude-skills",
        "Gitee" => "https://gitee.com",
        _ => "https://skillhub.cn"
    };

    public string Initial => string.IsNullOrEmpty(Name) ? "?" : Name[..1].ToUpperInvariant();

    public string Badge => IsLocal ? (string.IsNullOrEmpty(AgentName) ? "Local" : AgentName) : Source;

    private bool _busy;
    public bool Busy
    {
        get => _busy;
        set { _busy = value; Raise(); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void Raise([CallerMemberName] string? n = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
}

/// <summary>Agent 定义（内置目录 + 本机检测状态）。</summary>
public sealed class AgentInfo : INotifyPropertyChanged
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Vendor { get; set; } = "";
    public string DescZh { get; set; } = "";
    public string DescEn { get; set; } = "";
    public string DownloadUrl { get; set; } = "";
    public string LogoUrl { get; set; } = "";

    /// <summary>内嵌 logo 资源键（Assets/logos/{key}.png）。</summary>
    public string LogoKey { get; set; } = "";
    public string Accent { get; set; } = "#7C5CFF";

    /// <summary>探测用的可执行文件候选路径。</summary>
    public string[] ExeCandidates { get; set; } = Array.Empty<string>();

    /// <summary>探测用的 skills 目录候选。</summary>
    public string[] SkillDirCandidates { get; set; } = Array.Empty<string>();

    /// <summary>用于跳转的可执行文件完整路径，未安装则为空。</summary>
    public string ExePath { get; set; } = "";

    /// <summary>本机存在的 skills 目录。</summary>
    public List<string> SkillDirs { get; set; } = new();

    public int SkillCount { get; set; }

    public bool IsInstalled => !string.IsNullOrEmpty(ExePath) || SkillDirs.Count > 0;

    public string Description => Loc.IsChinese || DescEn.Length == 0 ? DescZh : DescEn;

    public string StatusText => IsInstalled
        ? (SkillCount > 0 ? Loc.F("agent.installedCount", SkillCount) : Loc.T("agent.installed"))
        : Loc.T("agent.notInstalled");

    public string Initial => string.IsNullOrEmpty(Name) ? "?" : Name[..1].ToUpperInvariant();

    private ImageSource? _logo;

    /// <summary>卡片 Logo，为空时界面回退到首字母占位块。</summary>
    public ImageSource? Logo
    {
        get => _logo;
        set
        {
            _logo = value;
            Raise(nameof(Logo));
            Raise(nameof(HasLogo));
        }
    }

    public bool HasLogo => _logo is not null;

    public event PropertyChangedEventHandler? PropertyChanged;
    public void Raise(string? n = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
}

/// <summary>技能社区卡片数据。</summary>
public sealed class CommunityItem : INotifyPropertyChanged
{
    public string Name { get; set; } = "";
    public string Region { get; set; } = "cn";   // cn / intl
    public string DescZh { get; set; } = "";
    public string DescEn { get; set; } = "";
    public string Url { get; set; } = "";
    public string LogoUrl { get; set; } = "";

    /// <summary>内嵌 logo 资源键（Assets/logos/{key}.png）。</summary>
    public string LogoKey { get; set; } = "";
    public string Accent { get; set; } = "#7C5CFF";

    public string Description => Loc.IsChinese || DescEn.Length == 0 ? DescZh : DescEn;

    public string RegionText => Loc.T(Region == "intl" ? "region.intl" : "region.cn");

    public string Initial => string.IsNullOrEmpty(Name) ? "?" : Name[..1].ToUpperInvariant();

    private ImageSource? _logo;

    public ImageSource? Logo
    {
        get => _logo;
        set
        {
            _logo = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Logo)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasLogo)));
        }
    }

    public bool HasLogo => _logo is not null;

    public event PropertyChangedEventHandler? PropertyChanged;
}
