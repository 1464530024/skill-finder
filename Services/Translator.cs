using System.Collections.Concurrent;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SkillFinder;

/// <summary>英文简介自动翻译（英 → 中），带内存与磁盘缓存、并发限流。</summary>
public static class Translator
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(10) };

    private static readonly ConcurrentDictionary<string, string> Cache = new();
    private static readonly SemaphoreSlim Gate = new(3, 3);

    private static readonly string CacheFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SkillFinder", "translate-cache.json");

    private static readonly Regex Cjk = new(@"[\u4e00-\u9fff]", RegexOptions.Compiled);
    private static readonly Regex Latin = new(@"[A-Za-z]", RegexOptions.Compiled);

    private static bool _loaded;
    private static int _dirty;

    static Translator()
    {
        Http.DefaultRequestHeaders.UserAgent.ParseAdd("SkillFinder/1.0");
        LoadCache();
    }

    /// <summary>判断文本是否主要为英文（无中文且拉丁字母占比高）。</summary>
    public static bool IsEnglish(string? text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length < 8) return false;
        if (Cjk.IsMatch(text)) return false;
        var latin = Latin.Matches(text).Count;
        return latin >= text.Length * 0.4;
    }

    /// <summary>翻译为中文；失败返回 null（界面保留原文）。</summary>
    public static async Task<string?> ToChineseAsync(string text)
    {
        if (!IsEnglish(text)) return null;
        if (Cache.TryGetValue(text, out var hit)) return hit;

        await Gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (Cache.TryGetValue(text, out hit)) return hit;

            var q = text.Length > 480 ? text[..480] : text;
            var url = "https://api.mymemory.translated.net/get?q=" +
                      Uri.EscapeDataString(q) + "&langpair=en%7Czh-CN";

            using var doc = JsonDocument.Parse(await Http.GetStringAsync(url).ConfigureAwait(false));
            var root = doc.RootElement;
            if (!root.TryGetProperty("responseData", out var data)) return null;
            if (!data.TryGetProperty("translatedText", out var t)) return null;

            var result = t.GetString()?.Trim();
            if (string.IsNullOrWhiteSpace(result)) return null;
            if (result.Contains("MYMEMORY WARNING", StringComparison.OrdinalIgnoreCase)) return null;
            if (!Cjk.IsMatch(result)) return null;

            Cache[text] = result;
            if (Interlocked.Increment(ref _dirty) >= 8) SaveCache();
            return result;
        }
        catch { return null; }
        finally { Gate.Release(); }
    }

    private static void LoadCache()
    {
        if (_loaded) return;
        _loaded = true;
        try
        {
            if (!File.Exists(CacheFile)) return;
            var map = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(CacheFile));
            if (map is null) return;
            foreach (var kv in map) Cache[kv.Key] = kv.Value;
        }
        catch { /* 缓存损坏时忽略 */ }
    }

    public static void SaveCache()
    {
        Interlocked.Exchange(ref _dirty, 0);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CacheFile)!);
            var snapshot = Cache.Take(4000).ToDictionary(k => k.Key, v => v.Value);
            File.WriteAllText(CacheFile, JsonSerializer.Serialize(snapshot), Encoding.UTF8);
        }
        catch { /* 忽略写入失败 */ }
    }
}
