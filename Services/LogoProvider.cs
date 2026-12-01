using System.IO;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Drawing = System.Drawing;

namespace SkillFinder;

/// <summary>
/// 卡片 Logo 解析：已安装程序取可执行文件图标；否则依次尝试
/// 高清图标服务 → 官网 apple-touch-icon / og:image → favicon，全部失败由界面回退首字母块。
/// </summary>
public static class LogoProvider
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(9) };

    private static readonly string CacheDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SkillFinder", "logos");

    private static readonly Regex LinkTag = new(@"<link\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex MetaTag = new(@"<meta\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex Attr = new(@"(\w[\w-]*)\s*=\s*[""']([^""']*)[""']", RegexOptions.Compiled);

    static LogoProvider()
    {
        Http.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/122 Safari/537.36");
        Http.DefaultRequestHeaders.Accept.ParseAdd("text/html,image/*,*/*");
    }

    /// <summary>读取内嵌的品牌 Logo（打包在程序内，离线可用、清晰度稳定）。</summary>
    public static ImageSource? Embedded(string? key)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;
        try
        {
            var uri = new Uri($"pack://application:,,,/Assets/logos/{key}.png", UriKind.Absolute);
            var bmp = new BitmapImage(uri);
            bmp.Freeze();
            return bmp;
        }
        catch { return null; }
    }

    /// <summary>从可执行文件提取品牌图标（本机已安装的 Agent 优先使用）。</summary>
    public static ImageSource? FromExe(string? exePath)
    {
        if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath)) return null;
        try
        {
            using var ico = Drawing.Icon.ExtractAssociatedIcon(exePath);
            if (ico is null) return null;
            var src = Imaging.CreateBitmapSourceFromHIcon(
                ico.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            src.Freeze();
            return src;
        }
        catch { return null; }
    }

    /// <summary>抓取站点 Logo（优先显式指定地址），带本地磁盘缓存。</summary>
    public static async Task<ImageSource?> FromSiteAsync(string siteUrl, string? explicitLogo = null)
    {
        if (!Uri.TryCreate(siteUrl, UriKind.Absolute, out var uri)) return null;
        var key = SafeKey(uri.Host);
        var cacheFile = Path.Combine(CacheDir, key + ".img");

        // 1. 本地缓存
        try
        {
            if (File.Exists(cacheFile))
            {
                var cached = Decode(await File.ReadAllBytesAsync(cacheFile));
                if (cached is not null) return cached;
                File.Delete(cacheFile);
            }
        }
        catch { /* 缓存不可用时继续联网获取 */ }

        // 2. 候选地址：显式地址 > 高清服务 > 官网声明 > 常见路径
        var candidates = new List<string>();
        if (!string.IsNullOrWhiteSpace(explicitLogo)) candidates.Add(explicitLogo);
        candidates.Add($"https://favicon.im/{uri.Host}?larger=true");

        try { candidates.AddRange(await DiscoverFromHtmlAsync(uri)); } catch { }

        candidates.Add($"{uri.Scheme}://{uri.Host}/apple-touch-icon.png");
        candidates.Add($"{uri.Scheme}://{uri.Host}/favicon.ico");

        foreach (var url in candidates.Distinct())
        {
            if (url.EndsWith(".svg", StringComparison.OrdinalIgnoreCase)) continue; // WPF 不支持 SVG
            var bytes = await TryDownloadAsync(url);
            if (bytes is null) continue;

            var img = Decode(bytes);
            if (img is null) continue;

            try
            {
                Directory.CreateDirectory(CacheDir);
                await File.WriteAllBytesAsync(cacheFile, bytes);
            }
            catch { }
            return img;
        }

        return null;
    }

    /// <summary>从官网 HTML 中解析 apple-touch-icon / og:image 等高分辨率图标。</summary>
    private static async Task<List<string>> DiscoverFromHtmlAsync(Uri site)
    {
        var found = new List<string>();
        var html = await TryGetStringAsync($"{site.Scheme}://{site.Host}/");
        if (string.IsNullOrEmpty(html)) return found;

        // apple-touch-icon 优先级最高
        foreach (Match m in LinkTag.Matches(html))
        {
            var attrs = ParseAttrs(m.Value);
            if (!attrs.TryGetValue("rel", out var rel)) continue;
            if (!attrs.TryGetValue("href", out var href) || href.Length == 0) continue;

            var r = rel.ToLowerInvariant();
            if (r.Contains("apple-touch-icon"))
                found.Insert(0, Absolute(site, href));
            else if (r.Contains("icon"))
                found.Add(Absolute(site, href));
        }

        foreach (Match m in MetaTag.Matches(html))
        {
            var attrs = ParseAttrs(m.Value);
            if (attrs.TryGetValue("property", out var p) && p.Equals("og:image", StringComparison.OrdinalIgnoreCase)
                && attrs.TryGetValue("content", out var c) && c.Length > 0)
                found.Add(Absolute(site, c));
        }

        return found.Where(u => u.StartsWith("http")).ToList();
    }

    private static Dictionary<string, string> ParseAttrs(string tag)
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match m in Attr.Matches(tag))
            d[m.Groups[1].Value] = m.Groups[2].Value.Trim();
        return d;
    }

    private static string Absolute(Uri site, string href)
    {
        if (href.StartsWith("//", StringComparison.Ordinal)) return site.Scheme + ":" + href;
        if (href.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return href;
        try { return new Uri(site, href).ToString(); } catch { return href; }
    }

    private static async Task<byte[]?> TryDownloadAsync(string url)
    {
        try
        {
            using var res = await Http.GetAsync(url);
            if (!res.IsSuccessStatusCode) return null;

            var bytes = await res.Content.ReadAsByteArrayAsync();
            if (bytes.Length < 64) return null;

            // 部分站点对未知 UA 返回 HTML 页面，需排除
            var head = System.Text.Encoding.ASCII.GetString(bytes, 0, Math.Min(64, bytes.Length));
            if (head.Contains("<!DOCTYPE", StringComparison.OrdinalIgnoreCase) ||
                head.Contains("<html", StringComparison.OrdinalIgnoreCase)) return null;

            return bytes;
        }
        catch { return null; }
    }

    private static async Task<string?> TryGetStringAsync(string url)
    {
        try
        {
            using var res = await Http.GetAsync(url);
            if (!res.IsSuccessStatusCode) return null;
            var text = await res.Content.ReadAsStringAsync();
            return text.Length > 400_000 ? text[..400_000] : text;
        }
        catch { return null; }
    }

    /// <summary>解码图片；ICO 取最大帧，大图按 128px 采样以保证清晰度。</summary>
    private static ImageSource? Decode(byte[] bytes)
    {
        try
        {
            using var ms = new MemoryStream(bytes);
            var decoder = BitmapDecoder.Create(ms, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad);

            var frame = decoder.Frames
                .OrderByDescending(f => (long)f.PixelWidth * f.PixelHeight)
                .FirstOrDefault();
            if (frame is null || frame.PixelWidth < 8) return null;

            // 统一采样到 128px 左右，避免小图标放大发虚
            BitmapSource result = frame;
            if (frame.PixelWidth > 160)
            {
                var scale = 128.0 / frame.PixelWidth;
                result = new TransformedBitmap(frame, new ScaleTransform(scale, scale));
            }

            result.Freeze();
            return result;
        }
        catch { return null; }
    }

    private static string SafeKey(string host)
        => string.Concat(host.Select(c => char.IsLetterOrDigit(c) ? c : '_'));
}
