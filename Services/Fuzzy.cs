namespace SkillFinder;

/// <summary>模糊匹配打分：名称 > 前缀 > 子串 > 描述，支持错拼容错与多关键词。</summary>
public static class Fuzzy
{
    public static List<SkillItem> Rank(IEnumerable<SkillItem> items, string query)
    {
        var q = (query ?? "").Trim();
        if (q.Length == 0)
        {
            foreach (var i in items) i.Score = 0;
            return items.ToList();
        }

        var terms = q.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var scored = new List<SkillItem>();

        foreach (var item in items)
        {
            var total = 0;
            var allHit = true;

            foreach (var term in terms)
            {
                var s = ScoreOne(item, term);
                if (s == 0) { allHit = false; break; }
                total += s;
            }

            if (!allHit) continue;
            // 全部关键词命中名称的加分，让精确结果排前面
            if (terms.All(t => item.Name.Contains(t, StringComparison.OrdinalIgnoreCase))) total += 25;
            item.Score = total;
            scored.Add(item);
        }

        return scored.OrderByDescending(s => s.Score)
                     .ThenBy(s => s.Name.Length)
                     .ToList();
    }

    private static int ScoreOne(SkillItem item, string term)
    {
        var name = item.Name;
        var desc = item.Description;

        if (name.Equals(term, StringComparison.OrdinalIgnoreCase)) return 120;
        if (name.StartsWith(term, StringComparison.OrdinalIgnoreCase)) return 100;
        if (name.Contains(term, StringComparison.OrdinalIgnoreCase)) return 85;

        var sub = Subsequence(name, term);
        if (sub > 0) return 55 + (int)Math.Round(sub * 10);

        if (desc.Contains(term, StringComparison.OrdinalIgnoreCase)) return 45;

        // 错拼容错：编辑距离 <= 2 视为命中
        var dist = Levenshtein(name.ToLowerInvariant(), term.ToLowerInvariant());
        if (dist <= 2) return 70 - dist * 10;

        if (item.Meta.Contains(term, StringComparison.OrdinalIgnoreCase)) return 30;
        return 0;
    }

    /// <summary>子序列匹配（如 "pdfx" 命中 "pdf-extract"），返回 0~1 覆盖率。</summary>
    private static double Subsequence(string text, string pattern)
    {
        int ti = 0, hit = 0;
        foreach (var ch in pattern.ToLowerInvariant())
        {
            while (ti < text.Length && char.ToLowerInvariant(text[ti]) != ch) ti++;
            if (ti >= text.Length) return 0;
            hit++; ti++;
        }
        return (double)hit / Math.Max(1, text.Length);
    }

    private static int Levenshtein(string a, string b)
    {
        if (a.Length == 0) return b.Length;
        if (b.Length == 0) return a.Length;
        if (Math.Abs(a.Length - b.Length) > 2) return 99;

        var prev = new int[b.Length + 1];
        var cur = new int[b.Length + 1];
        for (int j = 0; j <= b.Length; j++) prev[j] = j;

        for (int i = 1; i <= a.Length; i++)
        {
            cur[0] = i;
            for (int j = 1; j <= b.Length; j++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                cur[j] = Math.Min(Math.Min(cur[j - 1] + 1, prev[j] + 1), prev[j - 1] + cost);
            }
            (prev, cur) = (cur, prev);
        }
        return prev[b.Length];
    }
}
