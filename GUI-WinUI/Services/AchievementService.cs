using System.IO;
using System.Text.Json;

using FileEncryptor.Achievements;

namespace FileEncryptorGUI.Services;

/// <summary>
/// 成就服务（WinUI 端）。
/// <para>
/// 规则本身（怎么算达成、怎么算可见、怎么解析定义）都在 shared/csharp 里，
/// 这里只管平台相关的事：定义从输出目录读、状态文件放 AppData、解锁了发 toast。
/// </para>
/// </summary>
public class AchievementService
{
    private static readonly AchievementService _instance = new();
    public static AchievementService Instance => _instance;

    private static readonly string StatePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "FileEncryptor", "GUI", "achievements.state.json");
    private static readonly string PackPath = Path.Combine(AppContext.BaseDirectory, "pack.json");
    private static readonly string DefRoot = Path.Combine(AppContext.BaseDirectory, "achievements");

    private readonly object _lock = new();
    private List<AdvDef> _defs = new();
    private Dictionary<string, AdvDef> _index = new();
    private Dictionary<string, AdvState> _state = new();

    // 解锁回调 toast
    public event Action<AdvDef>? Unlocked;

    public void Load()
    {
        lock (_lock)
        {
            (_defs, _index) = AdvLogic.PruneTree(ReadDefs());
            _state = AdvStateStore.Read(StatePath);
        }
        RuntimeLog.Write("ach load", "defs=" + _defs.Count);
        // pack.json 里写着这个事件是"应用启动后触发一次，无条件达成"。
        // 之前两端都没发，根成就于是永远解锁不了。
        Observe(AdvEvents.Tick);
    }

    public List<AdvDef> Observe(string ev, long n = 1)
    {
        var gained = new List<AdvDef>();
        if (string.IsNullOrEmpty(ev)) return gained;
        var now = AdvLogic.NowStamp();
        lock (_lock)
        {
            foreach (var d in _defs)
            {
                var st = StateOf(d.Id);
                if (st.Done) continue;
                if (!AdvLogic.Apply(d, st, ev, n, now)) continue;
                if (!AdvLogic.IsDone(d, st)) continue;
                st.Done = true;
                gained.Add(d);
            }
            if (gained.Count > 0) Save();
        }
        foreach (var d in gained)
        {
            RuntimeLog.Write("ach unlock", d.Id);
            Unlocked?.Invoke(d);
        }
        return gained;
    }

    // 列表面板用 仅可见项
    public List<AchievementEntry> Entries()
    {
        lock (_lock)
        {
            var cache = new Dictionary<string, bool>();
            var list = new List<AchievementEntry>();
            foreach (var d in _defs)
            {
                if (!AdvLogic.Visible(d, _index, FindState, cache)) continue;
                list.Add(new AchievementEntry
                {
                    Def = d, State = StateOf(d.Id), Visible = true
                });
            }
            return list;
        }
    }

    // 完成度概览
    public (int Done, int Total) Progress()
    {
        lock (_lock)
        {
            var n = 0;
            foreach (var d in _defs)
                if (StateOf(d.Id).Done) n++;
            return (n, _defs.Count);
        }
    }

    public void Reset()
    {
        lock (_lock)
        {
            _state = new Dictionary<string, AdvState>();
            try
            {
                if (File.Exists(StatePath)) File.Delete(StatePath);
            }
            catch { }
        }
    }

    // 取状态，没有就建一个空的
    private AdvState StateOf(string id)
    {
        if (!_state.TryGetValue(id, out var st))
        {
            st = new AdvState();
            _state[id] = st;
        }
        return st;
    }

    // 只看不建：算可见性的时候不该顺手往状态里塞东西
    private AdvState? FindState(string id) => _state.GetValueOrDefault(id);

    private List<AdvDef> ReadDefs()
    {
        var list = new List<AdvDef>();
        try
        {
            using var pack = JsonDocument.Parse(File.ReadAllText(PackPath));
            foreach (var id in AdvLogic.ParsePackIds(pack.RootElement))
            {
                var rel = AdvLogic.ToRelPath(id);
                if (rel == null) continue;
                var path = Path.Combine(DefRoot, rel.Replace('/', Path.DirectorySeparatorChar));
                try
                {
                    using var doc = JsonDocument.Parse(File.ReadAllText(path));
                    var d = AdvLogic.ParseOne(id, doc.RootElement);
                    if (d != null && d.Criteria.Count > 0) list.Add(d);
                }
                catch { }
            }
        }
        catch { }
        return list;
    }

    private void Save() => AdvStateStore.Write(StatePath, _state);
}
