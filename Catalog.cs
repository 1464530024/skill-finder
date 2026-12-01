using System.IO;

namespace SkillFinder;

/// <summary>内置的 Agent 与技能社区目录（中英文案）。</summary>
public static class Catalog
{
    private static string Home => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    private static string LocalApp => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

    /// <summary>Agent 目录：Exe 候选路径 + skills 目录，用于本机探测。</summary>
    public static List<AgentInfo> CreateAgents() => new()
    {
        new AgentInfo
        {
            Id = "workbuddy", Name = "WorkBuddy AI", Vendor = "腾讯 / Tencent", LogoKey = "workbuddy",
            DescZh = "内置专家与技能市场的 AI 工作台，支持资料库、云服务与小程序开发。",
            DescEn = "AI workspace with built-in experts and a skill marketplace, plus library, cloud and mini-program tooling.",
            DownloadUrl = "https://www.workbuddy.cn", Accent = "#7C5CFF",
            ExeCandidates = new[]
            {
                Path.Combine(LocalApp, "Programs", "WorkBuddy", "WorkBuddy.exe"),
                Path.Combine(LocalApp, "Programs", "workbuddy", "WorkBuddy.exe"),
                @"C:\Program Files\WorkBuddy\WorkBuddy.exe"
            },
            SkillDirCandidates = new[]
            {
                Path.Combine(Home, ".workbuddy-ai", "skills"),
                Path.Combine(Home, ".workbuddy", "skills")
            }
        },
        new AgentInfo
        {
            Id = "claude", Name = "Claude Code", Vendor = "Anthropic", LogoKey = "claude",
            DescZh = "Anthropic 官方终端编码 Agent，原生支持 SKILL.md 技能体系。",
            DescEn = "Anthropic's official terminal coding agent with first-class SKILL.md support.",
            DownloadUrl = "https://claude.com/product/claude-code", LogoUrl = "https://favicon.im/claude.com?larger=true", Accent = "#D97757",
            ExeCandidates = new[]
            {
                Path.Combine(Home, "AppData", "Roaming", "npm", "claude.cmd"),
                Path.Combine(Home, ".local", "bin", "claude.exe"),
                Path.Combine(LocalApp, "Programs", "claude", "claude.exe")
            },
            SkillDirCandidates = new[]
            {
                Path.Combine(Home, ".claude", "skills"),
                Path.Combine(Home, ".claude", "plugins")
            }
        },
        new AgentInfo
        {
            Id = "cursor", Name = "Cursor", Vendor = "Anysphere", LogoKey = "cursor",
            DescZh = "AI 优先的代码编辑器，支持规则与技能扩展。",
            DescEn = "AI-first code editor with rules and skill extensions.",
            DownloadUrl = "https://cursor.com/downloads", Accent = "#22D3EE",
            ExeCandidates = new[]
            {
                Path.Combine(LocalApp, "Programs", "cursor", "Cursor.exe"),
                Path.Combine(LocalApp, "Programs", "Cursor", "Cursor.exe")
            },
            SkillDirCandidates = new[] { Path.Combine(Home, ".cursor", "skills") }
        },
        new AgentInfo
        {
            Id = "codebuddy", Name = "CodeBuddy", Vendor = "腾讯 / Tencent", LogoKey = "codebuddy",
            DescZh = "腾讯云 AI 编程助手，支持技能插件与 MCP 扩展。",
            DescEn = "Tencent Cloud AI coding assistant with skill plugins and MCP extensions.",
            DownloadUrl = "https://www.codebuddy.ai", Accent = "#3B82F6",
            ExeCandidates = new[]
            {
                Path.Combine(LocalApp, "Programs", "CodeBuddy", "CodeBuddy.exe"),
                Path.Combine(LocalApp, "Programs", "codebuddy", "CodeBuddy.exe")
            },
            SkillDirCandidates = new[] { Path.Combine(Home, ".codebuddy", "skills") }
        },
        new AgentInfo
        {
            Id = "codex", Name = "Codex CLI", Vendor = "OpenAI", LogoKey = "codex",
            DescZh = "OpenAI 官方命令行编码 Agent，支持本地技能目录。",
            DescEn = "OpenAI's official command-line coding agent with local skill directories.",
            DownloadUrl = "https://github.com/openai/codex", LogoUrl = "https://favicon.im/openai.com?larger=true", Accent = "#10A37F",
            ExeCandidates = new[]
            {
                Path.Combine(Home, "AppData", "Roaming", "npm", "codex.cmd"),
                Path.Combine(Home, ".local", "bin", "codex.exe")
            },
            SkillDirCandidates = new[]
            {
                Path.Combine(Home, ".codex", "skills"),
                Path.Combine(Home, ".agents", "skills")
            }
        },
        new AgentInfo
        {
            Id = "windsurf", Name = "Windsurf", Vendor = "Codeium", LogoKey = "windsurf",
            DescZh = "Cascade 智能体驱动的 IDE，支持工作流与规则。",
            DescEn = "Cascade agent-driven IDE with workflows and rules.",
            DownloadUrl = "https://windsurf.com/download", Accent = "#34D399",
            ExeCandidates = new[]
            {
                Path.Combine(LocalApp, "Programs", "Windsurf", "Windsurf.exe")
            },
            SkillDirCandidates = new[] { Path.Combine(Home, ".windsurf", "skills") }
        },
        new AgentInfo
        {
            Id = "trae", Name = "Trae", Vendor = "字节跳动 / ByteDance", LogoKey = "trae",
            DescZh = "字节跳动 AI IDE，内置智能体与自定义技能。",
            DescEn = "ByteDance's AI IDE with built-in agents and custom skills.",
            DownloadUrl = "https://www.trae.ai/download", Accent = "#F472B6",
            ExeCandidates = new[]
            {
                Path.Combine(LocalApp, "Programs", "Trae", "Trae.exe"),
                Path.Combine(LocalApp, "Programs", "Trae CN", "Trae.exe")
            },
            SkillDirCandidates = new[] { Path.Combine(Home, ".trae", "skills") }
        },
        new AgentInfo
        {
            Id = "qoder", Name = "Qoder", Vendor = "阿里巴巴 / Alibaba", LogoKey = "qoder",
            DescZh = "面向真实工程的智能体编程平台。",
            DescEn = "Agentic coding platform built for real-world engineering.",
            DownloadUrl = "https://qoder.com", Accent = "#A78BFA",
            ExeCandidates = new[]
            {
                Path.Combine(LocalApp, "Programs", "Qoder", "Qoder.exe")
            },
            SkillDirCandidates = new[] { Path.Combine(Home, ".qoder", "skills") }
        },
        new AgentInfo
        {
            Id = "lingma", Name = "通义灵码", Vendor = "阿里云 / Alibaba Cloud", LogoKey = "lingma",
            DescZh = "阿里云智能编码助手，支持 IDE 插件形态。",
            DescEn = "Alibaba Cloud AI coding assistant, available as an IDE plugin.",
            DownloadUrl = "https://lingma.aliyun.com", Accent = "#60A5FA",
            SkillDirCandidates = new[] { Path.Combine(Home, ".lingma", "skills") }
        },
        new AgentInfo
        {
            Id = "cline", Name = "Cline", Vendor = "Cline Bot", LogoKey = "cline",
            DescZh = "VS Code 内的自主编码 Agent，支持 MCP 工具链。",
            DescEn = "Autonomous coding agent inside VS Code with MCP tooling.",
            DownloadUrl = "https://cline.bot", Accent = "#FBBF24",
            SkillDirCandidates = new[] { Path.Combine(Home, ".cline", "skills") }
        }
    };

    /// <summary>常见国内外 skill 社区。</summary>
    public static List<CommunityItem> Communities() => new()
    {
        new() { Name = "SkillHub", LogoKey = "skillhub", Region = "cn", Url = "https://skillhub.cn", Accent = "#7C5CFF",
            DescZh = "中文 Agent 技能市场，支持 skillhub install 一键安装，兼容主流 Agent。",
            DescEn = "Chinese Agent skill marketplace with one-command installs for major agents." },
        new() { Name = "魔搭 ModelScope", LogoKey = "modelscope", Region = "cn", Url = "https://modelscope.cn", Accent = "#22D3EE",
            DescZh = "阿里达摩院开源模型与技能社区，中文生态资源丰富。",
            DescEn = "Alibaba DAMO open model and skill community with rich Chinese resources." },
        new() { Name = "Gitee", LogoKey = "gitee", Region = "cn", Url = "https://gitee.com", Accent = "#EF4444",
            DescZh = "国内代码托管平台，可检索开源技能仓库与提示词工程集合。",
            DescEn = "China's code hosting platform — searchable open-source skill and prompt repos." },
        new() { Name = "AtomGit", LogoKey = "atomgit", Region = "cn", Url = "https://atomgit.com", Accent = "#34D399",
            DescZh = "开放原子开源基金会代码托管平台，聚合国产开源项目。",
            DescEn = "OpenAtom Foundation code hosting platform aggregating domestic open-source projects." },

        new() { Name = "skills.sh", LogoKey = "skillssh", Region = "intl", Url = "https://skills.sh", Accent = "#F59E0B",
            DescZh = "Vercel 生态的 Agent 技能索引，npx skills 命令直接安装。",
            DescEn = "Vercel's Agent skill index, installable with the npx skills command." },
        new() { Name = "ClawHub", LogoKey = "clawhub", Region = "intl", Url = "https://clawhub.ai", Accent = "#F472B6",
            DescZh = "OpenClaw 技能注册中心，社区技能数量大、更新频繁。",
            DescEn = "OpenClaw skill registry with a large, fast-moving community catalog." },
        new() { Name = "Smithery", LogoKey = "smithery", Region = "intl", Url = "https://smithery.ai", Accent = "#60A5FA",
            DescZh = "MCP Server 与工具市场，可检索可直接接入的 Agent 能力。",
            DescEn = "MCP server and tool marketplace for pluggable agent capabilities." },
        new() { Name = "Anthropic Skills", LogoKey = "anthropic", Region = "intl", Url = "https://github.com/anthropics/skills", LogoUrl = "https://favicon.im/claude.com?larger=true", Accent = "#D97757",
            DescZh = "官方 SKILL.md 规范与示例仓库，技能格式的事实标准。",
            DescEn = "Official SKILL.md spec and example repo — the de facto skill format." },
        new() { Name = "Awesome Skills", LogoKey = "composio", Region = "intl", Url = "https://github.com/ComposioHQ/awesome-claude-skills", LogoUrl = "https://favicon.im/github.com?larger=true", Accent = "#A78BFA",
            DescZh = "社区精选技能清单，覆盖办公、研发、数据等场景。",
            DescEn = "Curated community list of skills for office, dev and data work." },
        new() { Name = "GitHub Topics", LogoKey = "github", Region = "intl", Url = "https://github.com/topics/claude-skills", LogoUrl = "https://favicon.im/github.com?larger=true", Accent = "#E8ECF5",
            DescZh = "以 claude-skills 标签聚合的开源技能仓库入口。",
            DescEn = "Entry point for open-source skill repos tagged claude-skills." }
    };
}
