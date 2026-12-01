using System.ComponentModel;
using System.Globalization;

namespace SkillFinder.I18n;

/// <summary>界面语言与文案表。索引器绑定可在语言切换时整体刷新。</summary>
public sealed class Loc : INotifyPropertyChanged
{
    public static Loc Instance { get; } = new();

    private static string _lang = "zh";

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>当前语言：zh / en。</summary>
    public static string Lang => _lang;

    public static bool IsChinese => _lang == "zh";

    /// <summary>供 XAML 绑定：{Binding [key], Source={x:Static i18n:Loc.Instance}}</summary>
    public string this[string key] => T(key);

    public static string T(string key)
    {
        var table = _lang == "en" ? En : Zh;
        if (table.TryGetValue(key, out var v)) return v;
        return Zh.TryGetValue(key, out var fallback) ? fallback : key;
    }

    public static string F(string key, params object[] args)
    {
        try { return string.Format(CultureInfo.CurrentCulture, T(key), args); }
        catch { return T(key); }
    }

    /// <summary>切换语言并通知所有绑定。</summary>
    public static void SetLang(string lang)
    {
        var next = lang == "en" ? "en" : "zh";
        if (next == _lang) return;
        _lang = next;
        CultureInfo.CurrentUICulture = new CultureInfo(next == "en" ? "en-US" : "zh-CN");
        Instance.PropertyChanged?.Invoke(Instance, new PropertyChangedEventArgs("Item[]"));
        LanguageChanged?.Invoke(null, EventArgs.Empty);
    }

    public static void Toggle()
        => SetLang(_lang == "zh" ? "en" : "zh");

    public static event EventHandler? LanguageChanged;

    private static readonly Dictionary<string, string> Zh = new()
    {
        ["app.subtitle"] = "本地技能检索 · v1.0",
        ["nav.home"] = "首页",
        ["nav.local"] = "本地检索",
        ["home.title"] = "发现并使用本机的 Skill",
        ["home.sub"] = "输入关键词，同时检索本机技能与在线 skill 市场",
        ["home.ph"] = "搜索 skill，如 pdf / 图片 / git",
        ["home.search"] = "搜索",
        ["home.tip"] = "输入即自动搜索 · 回车立即检索",
        ["home.clear"] = "清空",
        ["home.group.local"] = "本地原装",
        ["home.group.localSub"] = "本机已安装的 skill",
        ["home.group.online"] = "在线搜索",
        ["home.group.onlineSub"] = "来自 SkillHub 与 GitHub 的检索结果",
        ["home.localEmpty"] = "本机没有匹配的已安装 skill",
        ["home.onlineIdle"] = "输入关键词后，自动检索在线 skill 市场",
        ["home.onlineShort"] = "再输入 {0} 个字符开始在线搜索",
        ["home.onlineEmpty"] = "在线市场未找到相关 skill",
        ["home.searching"] = "正在检索 SkillHub、GitHub…",
        ["home.noResult"] = "没有找到与「{0}」相关的 skill，换个关键词试试",
        ["home.stat"] = "本地 {0} · 在线 {1}",
        ["home.popular"] = "常用 skill",
        ["home.popularSub"] = "按使用频率排序，点击卡片直达项目网站",
        ["home.empty"] = "本机暂未检测到已安装的 skill，先去 Agent 安装技能吧",
        ["home.all"] = "查看全部",
        ["local.ph"] = "搜索本机已安装的 skill",
        ["local.empty.none"] = "本机还没有检测到已安装的 skill。请先在 Agent 中安装技能，然后点「重新扫描本机」。",
        ["local.empty.query"] = "没有匹配「{0}」的本地技能，换个关键词试试。",
        ["comm.ph"] = "在技能社区中检索（SkillHub / GitHub）",
        ["comm.popular"] = "热门技能社区",
        ["page.home.title"] = "首页",
        ["page.home.sub"] = "搜索本机技能，快速进入常用工具",
        ["page.local.title"] = "本地检索",
        ["page.local.sub"] = "仅在已安装的 skill 中模糊匹配，不检索远程市场",
        ["stat.local.result"] = "共 {0} 个本地技能",
        ["toast.noLocal"] = "本机没有匹配的技能",
        ["nav.section"] = "导航",
        ["nav.search"] = "技能检索",
        ["nav.community"] = "技能社区",
        ["nav.agents"] = "Agent 广场",
        ["search.ph"] = "搜索技能，如 pdf / 图片 / git",
        ["search.go"] = "立即检索在线源",
        ["stat.skills"] = "本机技能",
        ["stat.agents"] = "已装 Agent",
        ["btn.rescan"] = "重新扫描本机",
        ["btn.refresh"] = "刷新在线结果",
        ["chip.all"] = "全部",
        ["chip.local"] = "本地技能",
        ["card.copy"] = "复制给 AI 安装",
        ["card.openAgent"] = "跳转到Agent安装",
        ["card.source"] = "查看来源",
        ["agent.open"] = "打开程序",
        ["agent.download"] = "下载地址",
        ["agent.notInstalled"] = "未检测到本机安装",
        ["agent.installed"] = "已安装",
        ["agent.installedCount"] = "已安装 · {0} 个技能",
        ["region.cn"] = "国内",
        ["region.intl"] = "海外",
        ["empty.title"] = "没有匹配的技能",
        ["empty.none"] = "本机还没有检测到已安装的 skill，试试在线检索",
        ["empty.query"] = "没有匹配「{0}」的技能，换个关键词或切换到在线源",
        ["page.search.title"] = "技能检索",
        ["page.search.sub"] = "模糊搜索本机已安装技能，或从在线技能市场检索",
        ["page.community.title"] = "技能社区",
        ["page.community.sub"] = "国内外主流 skill 市场与仓库，点击卡片直达首页",
        ["page.agents.title"] = "Agent 广场",
        ["page.agents.sub"] = "已检测 {0} 个本机 Agent，其余可点击卡片前往下载",
        ["stat.result"] = "共 {0} 条 · 本地 {1} · 在线 {2}",
        ["stat.searching"] = "正在检索在线技能源…",
        ["toast.copied"] = "已复制：{0}",
        ["toast.clipboardBusy"] = "剪贴板被占用，请稍后重试",
        ["toast.scanned"] = "扫描完成，本机共 {0} 个技能",
        ["toast.noAgent"] = "未找到可跳转的 Agent，请到「Agent 广场」查看",
        ["toast.openSite"] = "正在打开 {0} 官网…",
        ["toast.launched"] = "已启动 {0}",
        ["toast.noExe"] = "{0} 未找到可执行文件，已打开其技能目录",
        ["toast.notFound"] = "{0} 未检测到本机安装",
        ["toast.launchFail"] = "启动失败：{0}",
        ["toast.onlineEmpty"] = "在线源暂无结果，可尝试「查看来源」跳转网页检索",
        ["toast.tray"] = "已最小化到系统托盘，双击图标可恢复窗口",
        ["toast.theme.dark"] = "已切换到深色主题",
        ["toast.theme.light"] = "已切换到浅色主题",
        ["toast.lang"] = "语言已切换为中文",
        ["toast.translateOn"] = "已开启简介自动翻译",
        ["toast.translateOff"] = "已关闭简介自动翻译",
        ["translate.label"] = "自动翻译简介",
        ["theme.tip"] = "切换浅色 / 深色主题",
        ["lang.tip"] = "切换界面语言（中 / 英）",
        ["win.min"] = "最小化到托盘",
        ["win.close"] = "关闭到托盘",
        ["tray.show"] = "显示主界面",
        ["tray.exit"] = "退出",
        ["tray.tip"] = "Skill Finder · 本地技能检索"
    };

    private static readonly Dictionary<string, string> En = new()
    {
        ["app.subtitle"] = "Local skill finder · v1.0",
        ["nav.home"] = "Home",
        ["nav.local"] = "Local Search",
        ["home.title"] = "Find and use your local skills",
        ["home.sub"] = "Search installed skills and online skill markets at once",
        ["home.ph"] = "Search skills, e.g. pdf / image / git",
        ["home.search"] = "Search",
        ["home.tip"] = "Search as you type · Enter to search now",
        ["home.clear"] = "Clear",
        ["home.group.local"] = "Installed locally",
        ["home.group.localSub"] = "Skills already installed on this device",
        ["home.group.online"] = "Online results",
        ["home.group.onlineSub"] = "Results from SkillHub and GitHub",
        ["home.localEmpty"] = "No matching installed skill on this device",
        ["home.onlineIdle"] = "Type a keyword to search online skill markets",
        ["home.onlineShort"] = "Type {0} more characters to search online",
        ["home.onlineEmpty"] = "No matching skill found in online markets",
        ["home.searching"] = "Searching SkillHub, GitHub…",
        ["home.noResult"] = "No skill matches “{0}” — try another keyword",
        ["home.stat"] = "{0} local · {1} online",
        ["home.popular"] = "Frequently used",
        ["home.popularSub"] = "Ranked by usage — click a card to open its project site",
        ["home.empty"] = "No local skills detected yet — install some in your agent first",
        ["home.all"] = "View all",
        ["local.ph"] = "Search installed skills",
        ["local.empty.none"] = "No local skills detected. Install skills in your agent, then click “Rescan device”.",
        ["local.empty.query"] = "No local skill matches “{0}” — try another keyword.",
        ["comm.ph"] = "Search skill communities (SkillHub / GitHub)",
        ["comm.popular"] = "Popular communities",
        ["page.home.title"] = "Home",
        ["page.home.sub"] = "Search local skills and jump into everyday tools",
        ["page.local.title"] = "Local Search",
        ["page.local.sub"] = "Fuzzy match across installed skills only — no remote markets",
        ["stat.local.result"] = "{0} local skills",
        ["toast.noLocal"] = "No matching local skills",
        ["nav.section"] = "NAVIGATION",
        ["nav.search"] = "Skill Search",
        ["nav.community"] = "Communities",
        ["nav.agents"] = "Agents",
        ["search.ph"] = "Search skills, e.g. pdf / image / git",
        ["search.go"] = "Search online sources now",
        ["stat.skills"] = "Local skills",
        ["stat.agents"] = "Installed agents",
        ["btn.rescan"] = "Rescan device",
        ["btn.refresh"] = "Refresh online",
        ["chip.all"] = "All",
        ["chip.local"] = "Local",
        ["card.copy"] = "Copy for AI",
        ["card.openAgent"] = "Agent install page",
        ["card.source"] = "View source",
        ["agent.open"] = "Launch",
        ["agent.download"] = "Download",
        ["agent.notInstalled"] = "Not installed locally",
        ["agent.installed"] = "Installed",
        ["agent.installedCount"] = "Installed · {0} skills",
        ["region.cn"] = "China",
        ["region.intl"] = "Global",
        ["empty.title"] = "No matching skills",
        ["empty.none"] = "No local skills detected yet — try the online sources",
        ["empty.query"] = "Nothing matches “{0}” — try another keyword or an online source",
        ["page.search.title"] = "Skill Search",
        ["page.search.sub"] = "Fuzzy-search installed skills or query online skill markets",
        ["page.community.title"] = "Skill Communities",
        ["page.community.sub"] = "Popular skill registries worldwide — click a card to open",
        ["page.agents.title"] = "Agents",
        ["page.agents.sub"] = "{0} agents detected locally; click a card to download the rest",
        ["stat.result"] = "{0} results · {1} local · {2} online",
        ["stat.searching"] = "Searching online sources…",
        ["toast.copied"] = "Copied: {0}",
        ["toast.clipboardBusy"] = "Clipboard is busy, please retry",
        ["toast.scanned"] = "Scan complete — {0} skills found",
        ["toast.noAgent"] = "No agent available — see the Agents page",
        ["toast.openSite"] = "Opening the {0} website…",
        ["toast.launched"] = "Launched {0}",
        ["toast.noExe"] = "{0} executable not found — opened its skills folder",
        ["toast.notFound"] = "{0} is not installed",
        ["toast.launchFail"] = "Launch failed: {0}",
        ["toast.onlineEmpty"] = "No online results — try “View source” to search the web",
        ["toast.tray"] = "Minimized to tray — double-click the icon to restore",
        ["toast.theme.dark"] = "Switched to dark theme",
        ["toast.theme.light"] = "Switched to light theme",
        ["toast.lang"] = "Language switched to English",
        ["toast.translateOn"] = "Auto-translate enabled",
        ["toast.translateOff"] = "Auto-translate disabled",
        ["translate.label"] = "Auto-translate",
        ["theme.tip"] = "Toggle light / dark theme",
        ["lang.tip"] = "Switch interface language (ZH / EN)",
        ["win.min"] = "Minimize to tray",
        ["win.close"] = "Close to tray",
        ["tray.show"] = "Show window",
        ["tray.exit"] = "Exit",
        ["tray.tip"] = "Skill Finder · local skill finder"
    };
}
