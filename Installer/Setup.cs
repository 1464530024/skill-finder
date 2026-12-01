// Skill Finder 安装器（.NET Framework 4.0 编译，无需额外运行时）
// 编译：csc /target:winexe /resource:SkillFinder.exe,app.bin /win32icon:app.ico Installer\Setup.cs
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

internal static class Program
{
    private static readonly string InstallDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        @"Programs\SkillFinder");

    private const string AppExe = "SkillFinder.exe";
    private const string UninstExe = "uninstall.exe";
    private const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\SkillFinder";

    /// <summary>供安装向导展示的安装路径。</summary>
    public static string InstallPathForDisplay
    {
        get { return InstallDir; }
    }

    [STAThread]
    private static void Main(string[] args)
    {
        // 统一参数形式：/uninstall、-uninstall、--uninstall 均可
        for (var i = 0; i < args.Length; i++)
            args[i] = args[i].TrimStart('/', '-').ToLowerInvariant();

        if (args.Length > 0 && args[0] == "uninstall")
        {
            Uninstall(args.Length > 1 && args[1] == "silent");
            return;
        }

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        if (args.Length > 0 && args[0] == "silent")
        {
            Install("zh", false);
            return;
        }

        using (var form = new SetupForm())
        {
            if (form.ShowDialog() == DialogResult.OK)
                Install(form.Language, true);
        }
    }

    // ================= 安装 =================

    private static readonly string LogPath = Path.Combine(Path.GetTempPath(), "skillfinder-setup.log");

    private static void Log(string msg)
    {
        try { File.AppendAllText(LogPath, DateTime.Now.ToString("HH:mm:ss") + "  " + msg + "\r\n"); } catch { }
    }

    private static void Install(string lang, bool interactive)
    {
        try
        {
            Log("install start, lang=" + lang + ", dir=" + InstallDir);
            Directory.CreateDirectory(InstallDir);

            // 1. 释放主程序
            var target = Path.Combine(InstallDir, AppExe);
            using (var res = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.bin"))
            {
                if (res == null) throw new InvalidOperationException("安装包内缺少主程序资源");
                using (var fs = new FileStream(target, FileMode.Create, FileAccess.Write))
                    res.CopyTo(fs);
            }

            // 3. 快捷方式
            CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Skill Finder.lnk"), target);
            CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Skill Finder.lnk"), target);

            // 4. 语言偏好 + 卸载信息
            using (var k = Registry.CurrentUser.CreateSubKey(@"Software\SkillFinder"))
                if (k != null) k.SetValue("Language", lang);

            using (var k = Registry.CurrentUser.CreateSubKey(UninstallKey))
            {
                if (k != null)
                {
                    k.SetValue("DisplayName", "Skill Finder");
                    k.SetValue("DisplayVersion", "1.0.0");
                    k.SetValue("Publisher", "SkillFinder");
                    k.SetValue("DisplayIcon", target);
                    k.SetValue("InstallLocation", InstallDir);
                    k.SetValue("UninstallString", "\"" + target + "\" --uninstall");
                    k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                }
            }

            Log("install done");
            if (interactive)
            {
                var msg = lang == "en"
                    ? "Skill Finder has been installed.\n\nLaunch it now?"
                    : "Skill Finder 安装完成。\n\n是否立即启动？";
                var r = MessageBox.Show(msg, "Skill Finder", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                if (r == DialogResult.Yes) Process.Start(target);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show("安装失败 / Installation failed:\n" + ex.Message, "Skill Finder",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ================= 卸载 =================

    private static void Uninstall(bool silent)
    {
        var en = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en";
        if (!silent)
        {
            var ask = en ? "Remove Skill Finder and all shortcuts?" : "确定要卸载 Skill Finder 及其快捷方式吗？";
            if (MessageBox.Show(ask, "Skill Finder", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
        }

        try
        {
            SafeDelete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Skill Finder.lnk"));
            SafeDelete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Skill Finder.lnk"));

            Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false);
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\SkillFinder", false);

            try { if (Directory.Exists(InstallDir)) Directory.Delete(InstallDir, true); } catch { }

            if (!silent)
                MessageBox.Show(en ? "Skill Finder has been removed." : "Skill Finder 已卸载。",
                    "Skill Finder", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("卸载失败 / Uninstall failed:\n" + ex.Message, "Skill Finder",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ================= 工具 =================

    private static void SafeDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { }
    }

    private static void CreateShortcut(string linkPath, string targetPath)
    {
        try
        {
            var shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return;
            var shell = Activator.CreateInstance(shellType);
            var lnk = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { linkPath });
            var lnkType = lnk.GetType();
            lnkType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, lnk, new object[] { targetPath });
            lnkType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, lnk, new object[] { InstallDir });
            lnkType.InvokeMember("Description", BindingFlags.SetProperty, null, lnk, new object[] { "Skill Finder" });
            lnkType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, lnk, new object[] { targetPath + ",0" });
            lnkType.InvokeMember("Save", BindingFlags.InvokeMethod, null, lnk, null);
        }
        catch { }
    }
}

/// <summary>安装向导：语言选择（默认中文）。</summary>
internal sealed class SetupForm : Form
{
    private readonly RadioButton _zh;
    private readonly RadioButton _en;

    public string Language { get; private set; }

    public SetupForm()
    {
        Language = "zh";

        Text = "Skill Finder · 安装 / Setup";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(470, 332);
        BackColor = Color.FromArgb(248, 249, 252);
        Font = new Font("Microsoft YaHei UI", 9f);

        var title = new Label
        {
            Text = "Skill Finder",
            Font = new Font("Microsoft YaHei UI", 17f, FontStyle.Bold),
            ForeColor = Color.FromArgb(22, 24, 29),
            AutoSize = true,
            Location = new Point(28, 24)
        };

        var subtitle = new Label
        {
            Text = "本地 Skill 检索与 Agent 助手\nLocal skill finder for AI agents",
            ForeColor = Color.FromArgb(110, 118, 135),
            AutoSize = true,
            Location = new Point(31, 64)
        };

        var langLabel = new Label
        {
            Text = "安装语言 / Setup language",
            ForeColor = Color.FromArgb(70, 78, 95),
            AutoSize = true,
            Location = new Point(31, 118)
        };

        _zh = new RadioButton
        {
            Text = "中文（默认 / default）",
            Checked = true,
            AutoSize = true,
            Location = new Point(33, 144)
        };
        _en = new RadioButton
        {
            Text = "English",
            AutoSize = true,
            Location = new Point(33, 168)
        };

        var pathLabel = new Label
        {
            Text = "安装位置 / Install to: " + Program.InstallPathForDisplay,
            ForeColor = Color.FromArgb(140, 148, 163),
            AutoSize = false,
            Size = new Size(410, 46),
            Location = new Point(31, 196)
        };

        var install = new Button
        {
            Text = "安装 / Install",
            DialogResult = DialogResult.OK,
            Size = new Size(120, 34),
            Location = new Point(220, 274),
            BackColor = Color.FromArgb(124, 92, 255),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        install.FlatAppearance.BorderSize = 0;

        var cancel = new Button
        {
            Text = "取消 / Cancel",
            DialogResult = DialogResult.Cancel,
            Size = new Size(100, 34),
            Location = new Point(350, 274),
            FlatStyle = FlatStyle.Flat
        };

        _zh.CheckedChanged += (s, e) => { if (_zh.Checked) Language = "zh"; };
        _en.CheckedChanged += (s, e) => { if (_en.Checked) Language = "en"; };

        Controls.AddRange(new Control[] { title, subtitle, langLabel, _zh, _en, pathLabel, install, cancel });
        AcceptButton = install;
        CancelButton = cancel;
    }
}
