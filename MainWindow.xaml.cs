using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using SkillFinder.I18n;

namespace SkillFinder;

public partial class MainWindow : Window
{
    private readonly List<AgentInfo> _agents = Catalog.CreateAgents();
    private readonly List<CommunityItem> _communities = Catalog.Communities();
    private List<SkillItem> _local = new();
    private List<SkillItem> _remote = new();
    private List<SkillItem> _homeRemote = new();

    private readonly DispatcherTimer _debounce = new() { Interval = TimeSpan.FromMilliseconds(420) };
    private readonly DispatcherTimer _homeDebounce = new() { Interval = TimeSpan.FromMilliseconds(450) };
    private readonly DispatcherTimer _toastTimer = new() { Interval = TimeSpan.FromSeconds(2.4) };
    private readonly HashSet<string> _pending = new();

    private string _source = "all";
    private string _nav = "home";
    private bool _ready;
    private bool _remoteBusy;
    private bool _homeBusy;
    private int _homeSearchToken;
    private string _lastRemoteQuery = "";

    // 太阳 / 月亮线条图标
    private const string SunGeometry =
        "M8,3.7 A4.3,4.3 0 1,0 8,12.3 A4.3,4.3 0 1,0 8,3.7 " +
        "M8,0.9 L8,2.7 M8,13.3 L8,15.1 M0.9,8 L2.7,8 M13.3,8 L15.1,8 " +
        "M3.0,3.0 L4.3,4.3 M11.7,11.7 L13.0,13.0 M13.0,3.0 L11.7,4.3 M4.3,11.7 L3.0,13.0";

    private const string MoonGeometry =
        "M10.9,1.9 A6.6,6.6 0 1,0 14.2,9.6 A5.2,5.2 0 0,1 10.9,1.9";

    public MainWindow()
    {
        InitializeComponent();

        CommunityList.ItemsSource = _communities;
        AgentList.ItemsSource = _agents;
        TranslateSwitch.IsChecked = AppSettings.AutoTranslate;

        _debounce.Tick += (_, _) => { _debounce.Stop(); _ = RunRemoteSearchAsync(); };
        _homeDebounce.Tick += (_, _) => { _homeDebounce.Stop(); _ = RunHomeSearchAsync(); };
        _toastTimer.Tick += (_, _) => { _toastTimer.Stop(); Toast.Visibility = Visibility.Collapsed; };

        Loc.LanguageChanged += OnLanguageChanged;

        Loaded += async (_, _) =>
        {
            _ready = true;
            ClampToWorkArea();
            UpdateChrome();
            await ScanAsync();
            ApplyNav(App.StartupView ?? "home");
            RefreshAll();
            _ = LoadLogosAsync();

            // 命令行关键词：直接带入首页搜索并触发检索
            if (!string.IsNullOrWhiteSpace(App.StartupQuery))
            {
                HomeSearch.Text = App.StartupQuery;
                ApplyNav("home");
                RefreshHome();
                _ = RunHomeSearchAsync();
            }
        };

        StateChanged += (_, _) =>
        {
            if (WindowState == WindowState.Minimized) HideToTray();
        };
    }

    /// <summary>高 DPI 小屏下把窗口约束在工作区内。</summary>
    private void ClampToWorkArea()
    {
        var wa = SystemParameters.WorkArea;
        if (Width > wa.Width) Width = Math.Max(MinWidth, wa.Width - 40);
        if (Height > wa.Height) Height = Math.Max(MinHeight, wa.Height - 40);
        Left = wa.Left + (wa.Width - Width) / 2;
        Top = wa.Top + (wa.Height - Height) / 2;
    }

    // ================= 语言 / 主题 =================

    private void UpdateChrome()
    {
        if (LangBtn is not null) LangBtn.Content = Loc.IsChinese ? "EN" : "中";
        if (ThemeIcon is not null)
            ThemeIcon.Data = Geometry.Parse(ThemeManager.IsDark ? SunGeometry : MoonGeometry);
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        if (!_ready) return;
        AppSettings.Lang = Loc.Lang;
        AppSettings.Save();

        UpdateChrome();
        ApplyNav(_nav);
        RefreshAll();
        AgentList.Items.Refresh();
        CommunityList.Items.Refresh();
    }

    private void Lang_Click(object sender, RoutedEventArgs e)
    {
        Loc.Toggle();
        ShowToast(Loc.T("toast.lang"));
    }

    private void Theme_Click(object sender, RoutedEventArgs e)
    {
        ThemeManager.Toggle();
        UpdateChrome();
        ShowToast(ThemeManager.IsDark ? Loc.T("toast.theme.dark") : Loc.T("toast.theme.light"));
    }

    private void Translate_Changed(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        AppSettings.AutoTranslate = TranslateSwitch.IsChecked == true;
        AppSettings.Save();

        foreach (var s in _local.Concat(_remote)) s.RefreshDisplay();

        if (AppSettings.AutoTranslate && Loc.IsChinese)
        {
            _ = TranslateAsync(_local);
            ShowToast(Loc.T("toast.translateOn"));
        }
        else
        {
            ShowToast(Loc.T("toast.translateOff"));
        }
    }

    // ================= 扫描 =================

    private async Task ScanAsync()
    {
        StatSkills.Text = "…";
        var skills = await Task.Run(() => SkillScanner.ScanAll(_agents));

        // 同名技能可能被多个 Agent 共享，按名称去重后展示
        _local = skills
            .GroupBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        SkillScanner.DetectAgents(_agents, _local);

        StatSkills.Text = _local.Count.ToString();
        StatAgents.Text = _agents.Count(a => a.IsInstalled).ToString();
        AgentList.Items.Refresh();
    }

    private async void Rescan_Click(object sender, RoutedEventArgs e)
    {
        await ScanAsync();
        RefreshAll();
        ShowToast(Loc.F("toast.scanned", _local.Count));
    }

    // ================= Logo 加载 =================

    private async Task LoadLogosAsync()
    {
        var tasks = new List<Task>();
        foreach (var c in _communities) tasks.Add(LoadCommunityLogoAsync(c));
        foreach (var a in _agents) tasks.Add(LoadAgentLogoAsync(a));
        await Task.WhenAll(tasks);
    }

    private static async Task LoadCommunityLogoAsync(CommunityItem c)
    {
        var img = LogoProvider.Embedded(c.LogoKey)
                  ?? await LogoProvider.FromSiteAsync(c.Url, c.LogoUrl);
        if (img is not null) c.Logo = img;
    }

    private static async Task LoadAgentLogoAsync(AgentInfo a)
    {
        var img = LogoProvider.Embedded(a.LogoKey)
                  ?? LogoProvider.FromExe(a.ExePath)
                  ?? await LogoProvider.FromSiteAsync(a.DownloadUrl, a.LogoUrl);
        if (img is not null) a.Logo = img;
    }

    // ================= 各视图渲染 =================

    private void RefreshAll()
    {
        RefreshHome();
        RefreshLocal();
        RefreshCommunity();
    }

    private static readonly string[] CuratedOrder =
    {
        "pdf", "image", "图片", "docx", "word", "excel", "表格", "ppt", "slide",
        "git", "browser", "浏览器", "office", "finance", "map", "video", "视频", "translate"
    };

    private static int CuratedRank(SkillItem s)
    {
        var n = s.Name.ToLowerInvariant();
        for (var i = 0; i < CuratedOrder.Length; i++)
            if (n.Contains(CuratedOrder[i])) return i;
        return CuratedOrder.Length + 50;
    }

    /// <summary>
    /// 首页：输入即搜索。本地组即时模糊匹配；在线组按关键词检索 SkillHub / GitHub。
    /// 无关键词时本地组显示常用 skill，在线组显示空闲提示。
    /// </summary>
    private void RefreshHome()
    {
        var query = HomeSearch.Text.Trim();

        HomePlaceholder.Visibility = query.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        HomeClearBtn.Visibility = query.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        HomeTip.Visibility = _homeBusy ? Visibility.Collapsed : Visibility.Visible;
        HomeBusyText.Visibility = _homeBusy ? Visibility.Visible : Visibility.Collapsed;
        HomeProgress.Visibility = _homeBusy ? Visibility.Visible : Visibility.Collapsed;

        // 分组 1：本地原装（无关键词时按使用频率展示常用 skill）
        var local = query.Length == 0
            ? _local
                .OrderByDescending(s => AppSettings.UsageOf(s.Name))
                .ThenBy(CuratedRank)
                .ThenBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
                .Take(8)
                .ToList()
            : Fuzzy.Rank(_local, query).Take(12).ToList();

        // 分组 2：在线搜索
        var online = new List<SkillItem>();
        var showOnlineHint = false;
        var showOnlineEmpty = false;

        if (query.Length == 0)
        {
            HomeOnlineHint.Text = Loc.T("home.onlineIdle");
            showOnlineHint = true;
        }
        else if (query.Length == 1)
        {
            HomeOnlineHint.Text = Loc.F("home.onlineShort", 2 - query.Length);
            showOnlineHint = true;
        }
        else if (!_homeBusy)
        {
            online = Fuzzy.Rank(_homeRemote, query).Take(12).ToList();
            showOnlineEmpty = online.Count == 0;
        }
        // 检索中保留空列表，避免展示与当前关键词不匹配旧结果

        // 两类均为空且有有效关键词 → 全局无结果提示
        var noResult = query.Length >= 2 && !_homeBusy && local.Count == 0 && online.Count == 0;

        HomeLocalList.ItemsSource = local;
        HomeLocalCount.Text = local.Count > 0 ? $"({local.Count})" : "";
        HomeLocalEmpty.Visibility = local.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        HomeLocalEmpty.Text = _local.Count == 0 ? Loc.T("home.empty") : Loc.T("home.localEmpty");

        HomeOnlineList.ItemsSource = online;
        HomeOnlineCount.Text = online.Count > 0 ? $"({online.Count})" : "";
        HomeOnlineHint.Visibility = showOnlineHint ? Visibility.Visible : Visibility.Collapsed;
        HomeOnlineEmpty.Visibility = showOnlineEmpty ? Visibility.Visible : Visibility.Collapsed;
        HomeOnlineEmpty.Text = Loc.T("home.onlineEmpty");

        HomeNoResult.Visibility = noResult ? Visibility.Visible : Visibility.Collapsed;
        HomeNoResultText.Text = Loc.F("home.noResult", query);

        _ = TranslateAsync(local.Concat(online));
    }

    /// <summary>本地检索：仅匹配本机已安装的 skill。</summary>
    private void RefreshLocal()
    {
        var query = LocalSearch.Text.Trim();
        LocalPlaceholder.Visibility = query.Length == 0 ? Visibility.Visible : Visibility.Collapsed;

        var list = Fuzzy.Rank(_local, query);
        LocalList.ItemsSource = list;
        ResultStat.Text = Loc.F("stat.local.result", list.Count);

        LocalEmpty.Visibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        LocalEmptyText.Text = _local.Count == 0
            ? Loc.T("local.empty.none")
            : Loc.F("local.empty.query", query);

        _ = TranslateAsync(list);
    }

    /// <summary>技能社区：无关键词显示社区卡片，有关键词显示在线检索结果。</summary>
    private void RefreshCommunity()
    {
        var query = CommSearch.Text.Trim();
        CommPlaceholder.Visibility = query.Length == 0 ? Visibility.Visible : Visibility.Collapsed;

        var searching = query.Length >= 2;
        CommCardsScroll.Visibility = searching ? Visibility.Collapsed : Visibility.Visible;
        CommChips.Visibility = searching ? Visibility.Visible : Visibility.Collapsed;
        CommResultsScroll.Visibility = searching ? Visibility.Visible : Visibility.Collapsed;

        if (!searching)
        {
            CommEmpty.Visibility = Visibility.Collapsed;
            ResultStat.Text = string.Empty;
            return;
        }

        var list = Fuzzy.Rank(_remote, query);
        CommResults.ItemsSource = list;
        ResultStat.Text = Loc.F("stat.result", list.Count, 0, list.Count);

        CommEmpty.Visibility = list.Count == 0 && !_remoteBusy ? Visibility.Visible : Visibility.Collapsed;
        CommEmptyText.Text = Loc.T("toast.onlineEmpty");

        _ = TranslateAsync(list);
    }

    // ================= 简介自动翻译 =================

    private async Task TranslateAsync(IEnumerable<SkillItem> items)
    {
        if (!AppSettings.AutoTranslate || !Loc.IsChinese) return;

        var targets = items
            .Where(s => !s.HasTranslation && Translator.IsEnglish(s.Description))
            .ToList();
        if (targets.Count == 0) return;

        var tasks = new List<Task>();
        foreach (var item in targets)
        {
            if (!_pending.Add(item.Description)) continue;
            tasks.Add(Task.Run(async () =>
            {
                try
                {
                    var zh = await Translator.ToChineseAsync(item.Description);
                    if (zh is not null) item.SetTranslation(zh);
                }
                finally { _pending.Remove(item.Description); }
            }));
        }
        await Task.WhenAll(tasks);
    }

    // ================= 在线检索（技能社区） =================

    private async Task RunRemoteSearchAsync()
    {
        var query = CommSearch.Text.Trim();
        if (!_ready || _remoteBusy) return;

        if (query.Length < 2)
        {
            if (_remote.Count > 0)
            {
                _remote.Clear();
                RefreshCommunity();
            }
            return;
        }
        if (query == _lastRemoteQuery) return;

        _remoteBusy = true;
        _lastRemoteQuery = query;
        ResultStat.Text = Loc.T("stat.searching");

        var tasks = new List<Task<List<SkillItem>>>();
        if (_source is "all" or "SkillHub")
            tasks.Add(RemoteSearch.SkillHubAsync(query).ContinueWith(t => t.IsFaulted ? new() : t.Result));
        if (_source is "all" or "GitHub")
            tasks.Add(RemoteSearch.GitHubAsync(query).ContinueWith(t => t.IsFaulted ? new() : t.Result));

        try
        {
            var results = await Task.WhenAll(tasks);
            _remote = results.SelectMany(r => r).ToList();
        }
        catch
        {
            _remote = new();
        }
        finally
        {
            _remoteBusy = false;
        }

        if (CommSearch.Text.Trim() == query) RefreshCommunity();
    }

    // ================= 首页在线检索 =================

    /// <summary>首页在线检索：SkillHub + GitHub，带竞态保护（过期结果直接丢弃）。</summary>
    private async Task RunHomeSearchAsync()
    {
        var query = HomeSearch.Text.Trim();
        if (!_ready) return;

        var token = ++_homeSearchToken;

        if (query.Length < 2)
        {
            _homeBusy = false;
            _homeRemote.Clear();
            RefreshHome();
            return;
        }

        _homeBusy = true;
        RefreshHome(); // 立即显示加载状态

        List<SkillItem> results;
        try
        {
            var tasks = new List<Task<List<SkillItem>>>
            {
                RemoteSearch.SkillHubAsync(query).ContinueWith(
                    t => t.IsFaulted ? new List<SkillItem>() : t.Result),
                RemoteSearch.GitHubAsync(query).ContinueWith(
                    t => t.IsFaulted ? new List<SkillItem>() : t.Result)
            };
            var arrays = await Task.WhenAll(tasks);
            results = arrays.SelectMany(r => r).ToList();
        }
        catch
        {
            results = new List<SkillItem>();
        }

        // 关键词已变化时丢弃过期结果，避免覆盖新搜索
        if (token != _homeSearchToken) return;

        _homeRemote = results;
        _homeBusy = false;
        RefreshHome();
        await TranslateAsync(_homeRemote);
    }

    // ================= 搜索交互 =================

    private void HomeSearch_TextChanged(object sender, TextChangedEventArgs e)
    {
        var query = HomeSearch.Text.Trim();
        HomePlaceholder.Visibility = query.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        HomeClearBtn.Visibility = query.Length == 0 ? Visibility.Collapsed : Visibility.Visible;

        // 本地结果即时过滤；在线结果防抖触发
        RefreshHome();
        _homeDebounce.Stop();
        _homeDebounce.Start();
    }

    private void HomeSearch_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        _homeDebounce.Stop();
        _ = RunHomeSearchAsync();
    }

    private void HomeSearch_Click(object sender, RoutedEventArgs e)
    {
        _homeDebounce.Stop();
        _ = RunHomeSearchAsync();
    }

    private void HomeClear_Click(object sender, RoutedEventArgs e)
    {
        HomeSearch.Text = "";
        _homeDebounce.Stop();
        _homeSearchToken++;
        _homeRemote.Clear();
        _homeBusy = false;
        RefreshHome();
        HomeSearch.Focus();
    }

    private void GoLocal_Click(object sender, RoutedEventArgs e) => GoLocalWithQuery("");

    private void GoLocalWithQuery(string query)
    {
        LocalSearch.Text = query ?? "";
        ApplyNav("local");
        LocalSearch.Focus();
        LocalSearch.CaretIndex = LocalSearch.Text.Length;
    }

    private void LocalSearch_TextChanged(object sender, TextChangedEventArgs e) => RefreshLocal();

    private void ClearLocal_Click(object sender, RoutedEventArgs e)
    {
        LocalSearch.Text = "";
        RefreshLocal();
    }

    private void CommSearch_TextChanged(object sender, TextChangedEventArgs e)
    {
        RefreshCommunity();
        _debounce.Stop();
        _debounce.Start();
    }

    private void CommSearch_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            _debounce.Stop();
            _lastRemoteQuery = "";
            _ = RunRemoteSearchAsync();
        }
    }

    private void ClearComm_Click(object sender, RoutedEventArgs e)
    {
        CommSearch.Text = "";
        _remote.Clear();
        _lastRemoteQuery = "";
        RefreshCommunity();
    }

    private void Chip_Checked(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        _source = (sender as RadioButton)?.Tag as string ?? "all";
        _lastRemoteQuery = "";
        _ = RunRemoteSearchAsync();
    }

    // ================= 卡片动作 =================

    private void CopyInstall_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not SkillItem item) return;
        try
        {
            Clipboard.SetText(item.InstallPrompt);
            AppSettings.Touch(item.Name);
            RefreshHome();
            ShowToast(Loc.F("toast.copied", item.InstallPrompt));
        }
        catch
        {
            ShowToast(Loc.T("toast.clipboardBusy"));
        }
    }

    private void Popular_Click(object sender, MouseButtonEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not SkillItem item) return;
        AppSettings.Touch(item.Name);
        OpenSkillTarget(item);
        RefreshHome();
    }

    private void OpenUrl_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not SkillItem item) return;
        AppSettings.Touch(item.Name);
        OpenSkillTarget(item);
    }

    /// <summary>有项目地址则打开网站，本地技能则打开技能目录。</summary>
    private void OpenSkillTarget(SkillItem item)
    {
        if (item.IsLocal)
        {
            if (Directory.Exists(item.LocalPath))
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"\"{item.LocalPath}\"") { UseShellExecute = true });
                ShowToast($"{item.Name} · {item.LocalPath}");
            }
            return;
        }

        var url = item.Source switch
        {
            "Gitee" => RemoteSearch.GiteeWebSearch(item.Name),
            "GitHub" when string.IsNullOrWhiteSpace(item.Url) => RemoteSearch.GitHubWebSearch(item.Name),
            _ => item.Url
        };
        Open(url);
    }

    /// <summary>跳转到该技能所属 Agent 的软件页面（多个候选时由用户指定）。</summary>
    private void OpenAgent_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not SkillItem item) return;
        AppSettings.Touch(item.Name);

        var owner = _agents.FirstOrDefault(a => a.Name == item.AgentName && a.DownloadUrl.Length > 0);
        var installed = _agents.Where(a => a.IsInstalled && a.DownloadUrl.Length > 0).ToList();

        if (owner is not null)
        {
            OpenAgentSite(owner);
            return;
        }
        if (installed.Count == 1)
        {
            OpenAgentSite(installed[0]);
            return;
        }

        var candidates = installed.Count > 0
            ? installed
            : _agents.Where(a => a.DownloadUrl.Length > 0).ToList();
        if (candidates.Count == 0)
        {
            ShowToast(Loc.T("toast.noAgent"));
            ApplyNav("agents");
            return;
        }

        var menu = new ContextMenu { PlacementTarget = sender as UIElement, Placement = PlacementMode.Top };
        foreach (var a in candidates)
        {
            var mi = new MenuItem { Header = $"{a.Name}  ·  {a.StatusText}" };
            mi.Click += (_, _) => OpenAgentSite(a);
            menu.Items.Add(mi);
        }
        menu.IsOpen = true;
    }

    private void OpenAgentSite(AgentInfo agent)
    {
        if (string.IsNullOrWhiteSpace(agent.DownloadUrl))
        {
            ShowToast(Loc.T("toast.noAgent"));
            return;
        }
        Open(agent.DownloadUrl);
        ShowToast(Loc.F("toast.openSite", agent.Name));
    }

    private void Launch(AgentInfo agent)
    {
        try
        {
            if (!string.IsNullOrEmpty(agent.ExePath) && File.Exists(agent.ExePath))
            {
                Process.Start(new ProcessStartInfo(agent.ExePath) { UseShellExecute = true });
                ShowToast(Loc.F("toast.launched", agent.Name));
                return;
            }
            var dir = agent.SkillDirs.FirstOrDefault();
            if (dir is not null)
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"\"{dir}\"") { UseShellExecute = true });
                ShowToast(Loc.F("toast.noExe", agent.Name));
                return;
            }
            ShowToast(Loc.F("toast.notFound", agent.Name));
        }
        catch (Exception ex)
        {
            ShowToast(Loc.F("toast.launchFail", ex.Message));
        }
    }

    private void Community_Click(object sender, MouseButtonEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is CommunityItem c) Open(c.Url);
    }

    private void AgentOpen_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is AgentInfo a) Launch(a);
    }

    private void AgentDownload_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is AgentInfo a) Open(a.DownloadUrl);
    }

    private static void Open(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return;
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
    }

    // ================= 视图切换 =================

    private bool _applying;

    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (!_ready || _applying) return;
        ApplyNav((sender as RadioButton)?.Tag as string ?? "home");
    }

    private void ApplyNav(string tag)
    {
        _nav = tag;

        if (!_applying)
        {
            _applying = true;
            NavHome.IsChecked = tag == "home";
            NavLocal.IsChecked = tag == "local";
            NavCommunity.IsChecked = tag == "community";
            NavAgents.IsChecked = tag == "agents";
            _applying = false;
        }

        ViewHome.Visibility = tag == "home" ? Visibility.Visible : Visibility.Collapsed;
        ViewLocal.Visibility = tag == "local" ? Visibility.Visible : Visibility.Collapsed;
        ViewCommunity.Visibility = tag == "community" ? Visibility.Visible : Visibility.Collapsed;
        ViewAgents.Visibility = tag == "agents" ? Visibility.Visible : Visibility.Collapsed;

        // 首页自带大标题，不显示页头
        PageHeader.Visibility = tag == "home" ? Visibility.Collapsed : Visibility.Visible;
        ResultStat.Visibility = tag == "agents" ? Visibility.Collapsed : Visibility.Visible;

        switch (tag)
        {
            case "local":
                PageTitle.Text = Loc.T("page.local.title");
                PageSub.Text = Loc.T("page.local.sub");
                break;
            case "community":
                PageTitle.Text = Loc.T("page.community.title");
                PageSub.Text = Loc.T("page.community.sub");
                break;
            case "agents":
                PageTitle.Text = Loc.T("page.agents.title");
                PageSub.Text = Loc.F("page.agents.sub", _agents.Count(a => a.IsInstalled));
                break;
            default:
                PageTitle.Text = Loc.T("page.home.title");
                PageSub.Text = Loc.T("page.home.sub");
                break;
        }
    }

    // ================= 窗口 / 托盘 =================

    private void TitleBar_Drag(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            return;
        }
        try { DragMove(); } catch { }
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => HideToTray();

    private void Close_Click(object sender, RoutedEventArgs e) => HideToTray();

    private void HideToTray()
    {
        Hide();
        try
        {
            App.TrayIcon?.ShowBalloonTip(1800, "Skill Finder", Loc.T("toast.tray"),
                System.Windows.Forms.ToolTipIcon.Info);
        }
        catch { }
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (!App.Exiting)
        {
            e.Cancel = true;
            HideToTray();
            return;
        }
        Translator.SaveCache();
        AppSettings.Save();
        base.OnClosing(e);
    }

    // ================= Toast =================

    private void ShowToast(string text)
    {
        ToastText.Text = text;
        Toast.Visibility = Visibility.Visible;
        _toastTimer.Stop();
        _toastTimer.Start();
    }
}
