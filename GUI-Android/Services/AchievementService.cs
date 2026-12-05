using System.IO;
using System.Text.Json;

using FileEncryptor.Achievements;

namespace FileEncryptorMobile.Services;

/// <summary>
/// 成就服务（Android 端）。
/// <para>
/// 规则本身（怎么算达成、怎么算可见、怎么解析定义）都在 shared/csharp 里，
/// 这里只管平台相关的事：定义从应用包里读、状态文件放 AppData、解锁了发 toast。
/// </para>
/// </summary>
public static class AchievementService
{
    private static readonly object Lock = new();
    // 惰性取目录 静态构造期别碰平台服务
    private static string StatePath
    {
        get
        {
            try { return Path.Combine(FileSystem.AppDataDirectory, "achievements.state.json"); }
            catch { return Path.Combine(Android.App.Application.Context.FilesDir?.AbsolutePath ?? "", "achievements.state.json"); }
        }
    }
    private const string PackAsset = "pack.json";
    private const string DefAssetRoot = "achievements/";

    private static List<AdvDef> _defs = new();
    private static Dictionary<string, AdvDef> _index = new();
    private static Dictionary<string, AdvState> _state = new();

    // 解锁回调 toast
    public static event Action<AdvDef>? Unlocked;

    public static void Load()
    {
        try
        {
            lock (Lock)
            {
                (_defs, _index) = AdvLogic.PruneTree(ReadDefs());
                _state = AdvStateStore.Read(StatePath);
            }
            MainApplication.LogRun("ach load", "defs=" + _defs.Count);
            // pack.json 里写着这个事件是"应用启动后触发一次，无条件达成"。
            // 之前两端都没发，根成就于是永远解锁不了。
            Observe(AdvEvents.Tick);
        }
        catch (Exception ex)
        {
            MainApplication.LogCaught("achievement-load", ex);
            _defs = new();
            _index = new();
            _state = new();
        }
    }

    public static List<AdvDef> Observe(string ev, long n = 1)
    {
        var gained = new List<AdvDef>();
        if (string.IsNullOrEmpty(ev)) return gained;
        var now = AdvLogic.NowStamp();
        lock (Lock)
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
            MainApplication.LogRun("ach unlock", d.Id);
            Unlocked?.Invoke(d);
        }
        return gained;
    }

    // 列表面板用 仅可见项
    public static List<AchievementEntry> Entries()
    {
        lock (Lock)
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
    public static (int Done, int Total) Progress()
    {
        lock (Lock)
        {
            var n = 0;
            foreach (var d in _defs)
                if (StateOf(d.Id).Done) n++;
            return (n, _defs.Count);
        }
    }

    public static void Reset()
    {
        lock (Lock)
        {
            _state = new Dictionary<string, AdvState>();
            try
            {
                if (File.Exists(StatePath)) File.Delete(StatePath);
            }
            catch (Exception ex) { MainApplication.LogCaught("ach-reset", ex); }
        }
    }

    // 取状态，没有就建一个空的
    private static AdvState StateOf(string id)
    {
        if (!_state.TryGetValue(id, out var st))
        {
            st = new AdvState();
            _state[id] = st;
        }
        return st;
    }

    // 只看不建：算可见性的时候不该顺手往状态里塞东西
    private static AdvState? FindState(string id) => _state.GetValueOrDefault(id);

    private static List<AdvDef> ReadDefs()
    {
        var list = new List<AdvDef>();
        try
        {
            if (!FileSystem.Current.AppPackageFileExistsAsync(PackAsset)
                    .GetAwaiter().GetResult())
                return list;
            using var packStream = FileSystem.Current.OpenAppPackageFileAsync(PackAsset)
                .GetAwaiter().GetResult();
            using var packReader = new StreamReader(packStream);
            using var pack = JsonDocument.Parse(packReader.ReadToEnd());
            foreach (var id in AdvLogic.ParsePackIds(pack.RootElement))
            {
                var rel = AdvLogic.ToRelPath(id);
                if (rel == null) continue;
                var asset = DefAssetRoot + rel;
                try
                {
                    if (!FileSystem.Current.AppPackageFileExistsAsync(asset)
                            .GetAwaiter().GetResult()) continue;
                    using var stream = FileSystem.Current.OpenAppPackageFileAsync(asset)
                        .GetAwaiter().GetResult();
                    using var reader = new StreamReader(stream);
                    using var doc = JsonDocument.Parse(reader.ReadToEnd());
                    var d = AdvLogic.ParseOne(id, doc.RootElement);
                    if (d != null && d.Criteria.Count > 0) list.Add(d);
                }
                catch { }
            }
        }
        catch { }
        return list;
    }

    private static void Save() => AdvStateStore.Write(StatePath, _state);
}
