// 成就数据模型：Android 与 WinUI 两端共用
// 这几个类只是 pack.json 的内存表示，没有平台依赖（不碰文件系统、不碰 MAUI/WinUI），
// 所以放在 shared/ 下由两个工程各自 <Compile Include> 引入，避免两端各抄一份后走样。
// 各端的成就服务（AchievementService.cs）负责平台相关的事：状态文件放哪、
// 定义从哪读、进度怎么算；这里只管数据长什么样。

using System.Text.Json.Serialization;

namespace FileEncryptor.Achievements;

/// <summary>三语文本：原文 + 英文 + 俄文，缺哪档退回原文。</summary>
public class AdvText
{
    public string Text { get; set; } = "";
    public string? TextEn { get; set; }
    public string? TextRu { get; set; }

    public string Of(string lang) => lang switch
    {
        "en" => TextEn ?? Text,
        "ru" => TextRu ?? Text,
        _ => Text
    };
}

/// <summary>单个达成条件：触发事件 + 次数区间。</summary>
public class CriterionDef
{
    public string Trigger { get; set; } = "";
    public long? Min { get; set; }
    public long? Max { get; set; }
}

/// <summary>展示信息：图标、标题、描述、外框样式。</summary>
public class AdvDisplay
{
    public string Icon { get; set; } = "";
    public AdvText Title { get; set; } = new();
    public AdvText Description { get; set; } = new();
    /// <summary>外框样式：task / goal / challenge。</summary>
    public string Frame { get; set; } = "task";
    /// <summary>背景图，仅根节点进度有效。</summary>
    public string? Background { get; set; }
    public bool ShowToast { get; set; } = true;
    public bool Hidden { get; set; }
}

/// <summary>一条成就的定义。</summary>
public class AdvDef
{
    public string Id { get; set; } = "";
    public string? Parent { get; set; }
    public AdvDisplay? Display { get; set; }
    public Dictionary<string, CriterionDef> Criteria { get; set; } = new();
    /// <summary>子列表之间是 AND，同一子列表内是 OR。</summary>
    public List<List<string>>? Requirements { get; set; }
    public int Experience { get; set; }
}

/// <summary>一条成就的当前进度与达成状态。</summary>
public class AdvState
{
    /// <summary>已满足的条件 → 满足时刻。</summary>
    public Dictionary<string, string> Criteria { get; set; } = new();
    /// <summary>计数型条件的累计次数；运行时算，不落盘。</summary>
    [JsonIgnore]
    public Dictionary<string, long> Progress { get; set; } = new();
    public bool Done { get; set; }
}

/// <summary>面板里的一项：定义 + 状态 + 是否可见。</summary>
public class AchievementEntry
{
    public AdvDef Def { get; init; } = new();
    public AdvState State { get; init; } = new();
    public bool Visible { get; init; }
}
