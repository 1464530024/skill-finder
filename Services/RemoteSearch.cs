using System.Net.Http;
using System.Text.Json;

namespace SkillFinder;

/// <summary>在线技能检索：SkillHub（中文主源）、GitHub、Gitee。</summary>
public static class RemoteSearch
{
    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("SkillFinder/1.0");
        c.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        return c;
    }

    public static async Task<List<SkillItem>> SkillHubAsync(string query, int limit = 24)
    {
        var url = $"https://lightmake.site/api/v1/search?q={Uri.EscapeDataString(query)}&limit={limit}";
        using var doc = JsonDocument.Parse(await Http.GetStringAsync(url));
        var list = new List<SkillItem>();
        if (!doc.RootElement.TryGetProperty("results", out var arr)) return list;

        foreach (var r in arr.EnumerateArray())
        {
            var name = Str(r, "displayName");
            if (string.IsNullOrWhiteSpace(name)) name = Str(r, "name");
            if (string.IsNullOrWhiteSpace(name)) continue;

            var desc = Str(r, "description_zh");
            if (string.IsNullOrWhiteSpace(desc)) desc = Str(r, "description");
            var slug = Str(r, "slug");
            var ns = r.TryGetProperty("namespace", out var n) ? Str(n, "canonicalName").TrimStart('@') : "";
            var home = Str(r, "homepage");

            var pageUrl = !string.IsNullOrWhiteSpace(home) && home.StartsWith("http")
                ? home
                : !string.IsNullOrWhiteSpace(ns)
                    ? $"https://skillhub.cn/skills/{ns}"
                    : $"https://skillhub.cn/skills/{slug}";

            list.Add(new SkillItem
            {
                Name = name,
                Description = string.IsNullOrWhiteSpace(desc) ? "（该技能未提供简介）" : desc,
                Source = "SkillHub",
                Url = pageUrl,
                Meta = $"{(ns.Length > 0 ? "@" + ns : slug)} · 下载 {Int(r, "downloads")} · 安装 {Int(r, "installs")}",
                Score = (int)(Num(r, "score") * 100)
            });
        }
        return list;
    }

    public static async Task<List<SkillItem>> GitHubAsync(string query, int limit = 20)
    {
        var q = $"{query} skill in:name,description";
        var url = $"https://api.github.com/search/repositories?q={Uri.EscapeDataString(q)}&sort=stars&order=desc&per_page={limit}";
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Add("Accept", "application/vnd.github+json");

        using var res = await Http.SendAsync(req);
        res.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());

        var list = new List<SkillItem>();
        if (!doc.RootElement.TryGetProperty("items", out var items)) return list;

        foreach (var r in items.EnumerateArray())
        {
            var desc = Str(r, "description");
            list.Add(new SkillItem
            {
                Name = Str(r, "name"),
                Description = string.IsNullOrWhiteSpace(desc) ? "（无仓库简介）" : desc,
                Source = "GitHub",
                Url = Str(r, "html_url"),
                Meta = $"{Str(r, "full_name")} · ★ {Int(r, "stargazers_count")}",
                Score = Int(r, "stargazers_count")
            });
        }
        return list;
    }

    /// <summary>Gitee 开放搜索接口需要 access_token，这里返回空列表并交由界面引导网页检索。</summary>
    public static Task<List<SkillItem>> GiteeAsync(string query, int limit = 20)
        => Task.FromResult(new List<SkillItem>());

    public static string GiteeWebSearch(string query)
        => $"https://search.gitee.com/?skin=rec&type=repository&q={Uri.EscapeDataString(query)}";

    public static string GitHubWebSearch(string query)
        => $"https://github.com/search?q={Uri.EscapeDataString(query + " skill")}&type=repositories";

    public static string SkillHubWebSearch(string query)
        => $"https://skillhub.cn/search?q={Uri.EscapeDataString(query)}";

    private static string Str(JsonElement e, string name)
        => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

    private static int Int(JsonElement e, string name)
        => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i) ? i : 0;

    private static double Num(JsonElement e, string name)
        => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetDouble(out var d) ? d : 0;
}
