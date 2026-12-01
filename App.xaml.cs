using System.Diagnostics;
using System.IO;
using System.Windows;
using Microsoft.Win32;
using SkillFinder.I18n;
using WinForms = System.Windows.Forms;
using Drawing = System.Drawing;

namespace SkillFinder;

public partial class App : Application
{
    private static Mutex? _mutex;
    private static WinForms.ContextMenuStrip? _trayMenu;

    /// <summary>托盘图标实例，供主窗口调用气泡提示。</summary>
    public static WinForms.NotifyIcon? TrayIcon { get; private set; }

    /// <summary>true 表示用户从托盘菜单选择了退出。</summary>
    public static bool Exiting { get; set; }

    /// <summary>启动参数指定的初始视图（search / community / agents），用于快捷方式直达。</summary>
    public static string? StartupView { get; private set; }

    /// <summary>启动参数指定的首页搜索关键词（--query=xxx），用于快捷方式直达搜索结果。</summary>
    public static string? StartupQuery { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        if (e.Args.Any(a => a.TrimStart('-', '/').Equals("uninstall", StringComparison.OrdinalIgnoreCase)))
        {
            RunUninstall(e.Args.Any(a => a.TrimStart('-', '/').Equals("silent", StringComparison.OrdinalIgnoreCase)));
            Shutdown();
            return;
        }

        _mutex = new Mutex(true, @"Global\SkillFinder.SingleInstance", out var isNew);
        if (!isNew)
        {
            Shutdown();
            return;
        }

        foreach (var arg in e.Args)
        {
            if (arg.StartsWith("--view=", StringComparison.OrdinalIgnoreCase))
                StartupView = arg["--view=".Length..].ToLowerInvariant();
            else if (arg.StartsWith("--query=", StringComparison.OrdinalIgnoreCase))
                StartupQuery = arg["--query=".Length..].Trim();
        }

        AppSettings.Load();
        Loc.SetLang(AppSettings.Lang);
        Loc.LanguageChanged += (_, _) => UpdateTrayText();

        // 关窗不退出，生命周期交由托盘控制
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        ThemeManager.Apply(AppSettings.Dark, persist: false);

        base.OnStartup(e);
        CreateTray();
    }

    /// <summary>从「应用和功能」或命令行 --uninstall 触发卸载。</summary>
    private static void RunUninstall(bool silent)
    {
        var zh = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "en";
        var ask = zh
            ? "确定要卸载 Skill Finder 吗？\n将删除程序文件、快捷方式和本地配置。"
            : "Remove Skill Finder?\nProgram files, shortcuts and local settings will be deleted.";

        if (!silent && MessageBox.Show(ask, "Skill Finder", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        try
        {
            foreach (var link in ShortcutPaths()) TryDeleteFile(link);

            TryDeleteKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\SkillFinder");
            TryDeleteKey(@"Software\SkillFinder");

            foreach (var dir in new[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SkillFinder"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SkillFinder")
            })
            {
                try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch { }
            }

            ScheduleSelfDelete();
        }
        catch (Exception ex)
        {
            MessageBox.Show((zh ? "卸载过程中出现问题：" : "Uninstall failed: ") + ex.Message,
                "Skill Finder", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private static IEnumerable<string> ShortcutPaths()
    {
        yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Skill Finder.lnk");
        yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Skill Finder.lnk");
    }

    private static void TryDeleteFile(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { }
    }

    private static void TryDeleteKey(string path)
    {
        try { Registry.CurrentUser.DeleteSubKeyTree(path, false); } catch { }
    }

    /// <summary>自身被占用无法自删，交由批处理在退出后清理安装目录。</summary>
    private static void ScheduleSelfDelete()
    {
        var exe = Environment.ProcessPath ?? "";
        var dir = Path.GetDirectoryName(exe) ?? "";
        if (exe.Length == 0 || dir.Length == 0) return;

        var bat = Path.Combine(Path.GetTempPath(), "sf_uninst.bat");
        var script =
            "@echo off\r\n" +
            "for /L %%i in (1,1,30) do (\r\n" +
            "  ping -n 2 127.0.0.1 >nul\r\n" +
            "  del /f /q \"" + exe + "\" >nul 2>&1\r\n" +
            "  if not exist \"" + exe + "\" goto done\r\n" +
            ")\r\n" +
            ":done\r\n" +
            "cd /d \"%TEMP%\" >nul 2>&1\r\n" +
            "for /L %%j in (1,1,10) do (\r\n" +
            "  rmdir /s /q \"" + dir + "\" >nul 2>&1\r\n" +
            "  if not exist \"" + dir + "\" goto cleared\r\n" +
            "  ping -n 2 127.0.0.1 >nul\r\n" +
            ")\r\n" +
            ":cleared\r\n" +
            "del /f /q \"%~f0\" >nul 2>&1\r\n";

        File.WriteAllText(bat, script);
        Process.Start(new ProcessStartInfo("cmd.exe", "/c \"" + bat + "\"")
        {
            WindowStyle = ProcessWindowStyle.Hidden,
            CreateNoWindow = true,
            UseShellExecute = false
        });
    }

    private void CreateTray()
    {
        Drawing.Icon icon;
        try
        {
            icon = Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!) ?? Drawing.SystemIcons.Application;
        }
        catch { icon = Drawing.SystemIcons.Application; }

        _trayMenu = new WinForms.ContextMenuStrip();
        _trayMenu.Items.Add(Loc.T("tray.show"), null, (_, _) => ShowMain());
        _trayMenu.Items.Add(new WinForms.ToolStripSeparator());
        _trayMenu.Items.Add(Loc.T("tray.exit"), null, (_, _) => ExitApp());

        TrayIcon = new WinForms.NotifyIcon
        {
            Icon = icon,
            Text = Loc.T("tray.tip"),
            Visible = true,
            ContextMenuStrip = _trayMenu
        };
        TrayIcon.DoubleClick += (_, _) => ShowMain();
    }

    private static void UpdateTrayText()
    {
        if (_trayMenu is null || TrayIcon is null) return;
        if (_trayMenu.Items.Count >= 3)
        {
            _trayMenu.Items[0].Text = Loc.T("tray.show");
            _trayMenu.Items[2].Text = Loc.T("tray.exit");
        }
        TrayIcon.Text = Loc.T("tray.tip");
    }

    public static void ShowMain()
    {
        if (Current.MainWindow is MainWindow w)
        {
            w.Show();
            w.WindowState = WindowState.Normal;
            w.Activate();
        }
    }

    public static void ExitApp()
    {
        Exiting = true;
        Translator.SaveCache();
        AppSettings.Save();
        if (TrayIcon is not null)
        {
            TrayIcon.Visible = false;
            TrayIcon.Dispose();
        }
        Current.Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Translator.SaveCache();
        TrayIcon?.Dispose();
        _mutex?.Dispose();
        base.OnExit(e);
    }
}
