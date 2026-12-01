using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace SkillFinder;

/// <summary>扫描本机已安装的 skill（SKILL.md）与 Agent 可执行文件。</summary>
public static class SkillScanner
{
    private static readonly Regex Kv = new(@"^\s*([A-Za-z_][\w-]*)\s*:\s*(.*)$", RegexOptions.Compiled);

    /// <summary>探测本机 Agent：Exe 路径 + skills 目录 + 技能数量。</summary>
    public static List<AgentInfo> DetectAgents(List<AgentInfo> agents, IEnumerable<SkillItem> skills)
    {
        var counts = skills.Where(s => s.IsLocal && !string.IsNullOrEmpty(s.AgentName))
                           .GroupBy(s => s.AgentName)
                           .ToDictionary(g => g.Key, g => g.Count());

        foreach (var a in agents)
        {
            a.ExePath = a.ExeCandidates.FirstOrDefault(File.Exists) ?? "";
            a.SkillDirs = a.SkillDirCandidates.Where(Directory.Exists).ToList();
            a.SkillCount = counts.TryGetValue(a.Name, out var c) ? c : 0;
            a.Raise(nameof(AgentInfo.IsInstalled));
            a.Raise(nameof(AgentInfo.StatusText));
        }
        return agents;
    }

    /// <summary>扫描所有已知 Agent 的技能目录，返回去重后的技能列表。</summary>
    public static List<SkillItem> ScanAll(List<AgentInfo> agents)
    {
        var result = new List<SkillItem>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var agent in agents)
        {
            foreach (var dir in agent.SkillDirCandidates)
            {
                if (!Directory.Exists(dir)) continue;
                foreach (var md in SafeFind(dir, "SKILL.md", 4))
                {
                    var skillDir = Path.GetDirectoryName(md)!;
                    if (!seen.Add(skillDir)) continue;
                    var item = Parse(md, skillDir);
                    if (item is null) continue;
                    item.AgentName = agent.Name;
                    result.Add(item);
                }
            }
        }
        return result;
    }

    /// <summary>深度受限的安全文件查找，避免遍历超大目录。</summary>
    private static IEnumerable<string> SafeFind(string root, string fileName, int maxDepth)
    {
        var stack = new Stack<(string Dir, int Depth)>();
        stack.Push((root, 0));
        while (stack.Count > 0)
        {
            var (dir, depth) = stack.Pop();
            string[] files;
            try { files = Directory.GetFiles(dir, fileName); }
            catch { continue; }

            foreach (var f in files) yield return f;
            if (depth >= maxDepth) continue;

            string[] subs;
            try { subs = Directory.GetDirectories(dir); }
            catch { continue; }
            foreach (var s in subs)
            {
                var name = Path.GetFileName(s);
                if (name.StartsWith('.') && name != ".claude") continue;
                if (name is "node_modules" or "bin" or "obj") continue;
                stack.Push((s, depth + 1));
            }
        }
    }

    /// <summary>解析 SKILL.md 的 YAML frontmatter。</summary>
    private static SkillItem? Parse(string mdPath, string skillDir)
    {
        string text;
        try { text = File.ReadAllText(mdPath, Encoding.UTF8); }
        catch { return null; }

        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var lines = text.Split('\n');
        if (lines.Length > 0 && lines[0].Trim().Trim('\uFEFF') == "---")
        {
            for (int i = 1; i < lines.Length && i < 120; i++)
            {
                var line = lines[i].TrimEnd('\r');
                if (line.Trim() == "---") break;
                if (line.StartsWith(' ') || line.StartsWith('\t')) continue; // 独立续行，由块标量处理
                var m = Kv.Match(line);
                if (!m.Success) continue;

                var key = m.Groups[1].Value;
                var raw = m.Groups[2].Value.Trim();

                // YAML 块标量：description: | 或 >
                if (raw.StartsWith('|') || raw.StartsWith('>'))
                {
                    var fold = raw[0] == '>';
                    var buf = new List<string>();
                    while (i + 1 < lines.Length && i + 1 < 160)
                    {
                        var next = lines[i + 1].TrimEnd('\r');
                        if (next.Trim() == "---") break;
                        if (next.Length > 0 && !next.StartsWith(' ') && !next.StartsWith('\t')) break;
                        buf.Add(next.Trim());
                        i++;
                    }
                    var joined = string.Join(fold ? " " : "\n", buf.Where(b => b.Length > 0));
                    if (joined.Length > 0) map[key] = joined;
                    continue;
                }

                var value = raw.Trim('"', '\'');
                if (value.Length > 0) map[key] = value;
            }
        }

        var name = Pick(map, "name") ?? Path.GetFileName(skillDir);
        var desc = Pick(map, "description_zh") ?? Pick(map, "description") ?? Pick(map, "description_en") ?? "";
        if (desc.Length > 220) desc = desc[..220] + "…";

        return new SkillItem
        {
            Name = name,
            Description = desc.Length > 0 ? desc : "（该技能未提供简介）",
            Source = "本地",
            LocalPath = skillDir,
            Meta = Path.GetFileName(skillDir)
        };
    }

    private static string? Pick(Dictionary<string, string> map, string key)
        => map.TryGetValue(key, out var v) && v.Length > 0 ? v : null;
}
