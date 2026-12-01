using System.IO;
using System.Text.Json;

namespace SkillFinder;

/// <summary>本地偏好设置：主题、界面语言、自动翻译开关。</summary>
public static class AppSettings
{
    private static readonly string Dir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SkillFinder");

    private static readonly string FilePath = Path.Combine(Dir, "settings.json");

    public static bool Dark { get; set; } = true;
    public static string Lang { get; set; } = "zh";
    public static bool AutoTranslate { get; set; } = true;

    /// <summary>技能使用次数，用于首页「常用 skill」排序。</summary>
    public static Dictionary<string, int> Usage { get; } = new(StringComparer.OrdinalIgnoreCase);

    public static void Touch(string skillName)
    {
        if (string.IsNullOrWhiteSpace(skillName)) return;
        Usage[skillName] = Usage.TryGetValue(skillName, out var n) ? n + 1 : 1;
        Save();
    }

    public static int UsageOf(string skillName)
        => Usage.TryGetValue(skillName, out var n) ? n : 0;

    /// <summary>是否已完成首次初始化（用于安装包写入的默认语言）。</summary>
    public static void Load()
    {
        try
        {
            if (!File.Exists(FilePath))
            {
                // 首次运行：采用安装程序写入的语言偏好
                var fromInstaller = InstallerDefaults.ReadLanguage();
                if (!string.IsNullOrEmpty(fromInstaller)) Lang = fromInstaller;
                return;
            }

            using var doc = JsonDocument.Parse(File.ReadAllText(FilePath));
            var root = doc.RootElement;

            if (root.TryGetProperty("dark", out var d) && d.ValueKind is JsonValueKind.True or JsonValueKind.False)
                Dark = d.GetBoolean();
            if (root.TryGetProperty("lang", out var l) && l.ValueKind == JsonValueKind.String)
            {
                var v = l.GetString();
                if (v is "zh" or "en") Lang = v;
            }
            if (root.TryGetProperty("autoTranslate", out var t) && t.ValueKind is JsonValueKind.True or JsonValueKind.False)
                AutoTranslate = t.GetBoolean();
            if (root.TryGetProperty("usage", out var u) && u.ValueKind == JsonValueKind.Object)
            {
                foreach (var kv in u.EnumerateObject())
                    if (kv.Value.TryGetInt32(out var n)) Usage[kv.Name] = n;
            }
        }
        catch { /* 配置损坏时回退默认值 */ }
    }

    public static void Save()
    {
        try
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(new
            {
                dark = Dark,
                lang = Lang,
                autoTranslate = AutoTranslate,
                usage = Usage
            }, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { /* 无写入权限时忽略 */ }
    }
}

/// <summary>读取安装程序写入的语言默认值（HKCU\Software\SkillFinder\Language）。</summary>
internal static class InstallerDefaults
{
    public static string? ReadLanguage()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\SkillFinder");
            var v = key?.GetValue("Language") as string;
            return v is "zh" or "en" ? v : null;
        }
        catch { return null; }
    }
}
