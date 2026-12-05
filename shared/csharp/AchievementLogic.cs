// 成就规则引擎：Android 与 WinUI 两端共用
// 这里全是纯逻辑 —— 判断达成、算可见、裁定义树、解析 pack.json 里的 JSON。
// 不碰文件系统、不碰 MAUI/WinUI，所以两端能用同一份。
// 各端的服务类只留三件跟平台有关的事：
//   1. 定义从哪读（WinUI 读输出目录，Android 读应用包里的资源）
//   2. 状态文件放哪
//   3. 解锁了怎么通知界面
// 抽的是无状态静态方法，不是共享基类。平台差异留在各自的服务类里明写，
// 不用虚函数把差异藏进继承树 —— 那样读起来更绕，也更容易在改的时候漏一边。
// 状态文件读写放在 AdvStateStore 里，因为它两端完全一样（都是普通文件 + 临时文件改名）。

using System.Text.Json;

namespace FileEncryptor.Achievements;

/// <summary>触发事件的名字。两端各写各的字面量迟早会对不上，集中在这里。</summary>
public static class AdvEvents
{
    public const string Encrypt = "fileencryptor:encrypt";
    public const string Decrypt = "fileencryptor:decrypt";
    public const string DecryptFailed = "fileencryptor:decrypt_failed";
    public const string Mount = "fileencryptor:mount";
    public const string SnapshotCreated = "fileencryptor:snapshot_created";
    public const string ShareCreated = "fileencryptor:share_created";
    public const string PqcEnabled = "fileencryptor:pqc_enabled";
    public const string MusicPlay = "fileencryptor:music_play";
    public const string MusicComplete = "fileencryptor:music_complete";
    public const string Tick = "fileencryptor:tick";
}

public static class AdvLogic
{
    /// <summary>
    /// 条件是不是全满足了。requirements 是"组间 AND、组内 OR"；
    /// 没配 requirements 就按"所有 criteria 都得满足"算。
    /// </summary>
    public static bool IsDone(AdvDef d, AdvState st)
    {
        if (d.Criteria.Count == 0) return false;
        if (d.Requirements != null)
        {
            foreach (var grp in d.Requirements)
            {
                if (grp.Count == 0) return false;
                var any = false;
                foreach (var name in grp)
                    if (st.Criteria.ContainsKey(name)) { any = true; break; }
                if (!any) return false;
            }
            return true;
        }
        foreach (var name in d.Criteria.Keys)
            if (!st.Criteria.ContainsKey(name)) return false;
        return true;
    }

    /// <summary>
    /// 要不要在面板里显示。父节点自己藏了，子节点跟着藏 —— 免得露出半截树。
    /// cache 是同一轮计算里父子关系的记忆，别每次都重算。
    /// </summary>
    public static bool Visible(AdvDef d,
        IReadOnlyDictionary<string, AdvDef> index,
        Func<string, AdvState?> stateOf,
        Dictionary<string, bool> cache)
    {
        if (cache.TryGetValue(d.Id, out var v)) return v;
        bool vis;
        if (stateOf(d.Id)?.Done == true) vis = true;
        else if (d.Display == null || d.Display.Hidden) vis = false;
        else if (d.Parent == null) vis = true;
        else
        {
            index.TryGetValue(d.Parent, out var pd);
            vis = pd != null && Visible(pd, index, stateOf, cache);
        }
        cache[d.Id] = vis;
        return vis;
    }

    /// <summary>
    /// 砍掉父节点已经不存在的定义。父没了子还留着就成了孤儿，
    /// 孤儿会占一个进度分母，看着像没做完的活。
    /// </summary>
    public static (List<AdvDef> Defs, Dictionary<string, AdvDef> Index) PruneTree(List<AdvDef> defs)
    {
        var index = defs.ToDictionary(x => x.Id, x => x);
        var alive = index.Keys.ToHashSet();
        bool changed = true;
        while (changed)
        {
            changed = false;
            foreach (var id in alive.ToList())
            {
                var p = index[id].Parent;
                if (p != null && !alive.Contains(p))
                {
                    alive.Remove(id);
                    changed = true;
                }
            }
        }
        if (alive.Count != index.Count)
            defs = defs.Where(x => alive.Contains(x.Id)).ToList();
        return (defs, defs.ToDictionary(x => x.Id, x => x));
    }

    /// <summary>
    /// 把一次事件记到这条成就的进度里。返回"这次事件有没有让某个条件满足"。
    /// 已经满足过的条件不再重复计数。
    /// </summary>
    public static bool Apply(AdvDef d, AdvState st, string ev, long n, string now)
    {
        var touched = false;
        foreach (var (name, c) in d.Criteria)
        {
            if (c.Trigger != ev) continue;
            if (st.Criteria.ContainsKey(name)) continue;
            if (c.Min == null && c.Max == null)
            {
                // 没写次数条件，触发一次就算满足
                st.Criteria[name] = now;
                touched = true;
                continue;
            }
            if (n <= 0) continue;
            st.Progress.TryGetValue(name, out var p);
            p += n;
            if (c.Max != null && p > c.Max) p = c.Max.Value;
            st.Progress[name] = p;
            if (p >= (c.Min ?? 0) && (c.Max == null || p <= c.Max))
            {
                st.Criteria[name] = now;
                touched = true;
            }
        }
        return touched;
    }

    /// <summary>
    /// 成就 id → 定义文件的相对路径。fileencryptor:story/root → story/root.json
    /// 各端自己决定往哪拼（Windows 拼盘符，Android 拼包内路径）。
    /// </summary>
    public static string? ToRelPath(string id)
    {
        var colon = id.IndexOf(':');
        if (colon < 0 || colon == id.Length - 1) return null;
        return id[(colon + 1)..] + ".json";
    }

    /// <summary>pack.json 里 "achievements" 数组列出的成就 id。</summary>
    public static List<string> ParsePackIds(JsonElement root)
    {
        var ids = new List<string>();
        if (!root.TryGetProperty("achievements", out var arr)) return ids;
        if (arr.ValueKind != JsonValueKind.Array) return ids;
        foreach (var item in arr.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String) continue;
            var id = item.GetString();
            if (string.IsNullOrEmpty(id)) continue;
            ids.Add(id!);
        }
        return ids;
    }

    /// <summary>解析一条成就的定义文件。</summary>
    public static AdvDef? ParseOne(string id, JsonElement o)
    {
        var d = new AdvDef { Id = id };
        if (o.TryGetProperty("parent", out var pv) && pv.ValueKind == JsonValueKind.String)
            d.Parent = pv.GetString();
        if (o.TryGetProperty("display", out var dv) && dv.ValueKind == JsonValueKind.Object)
            d.Display = ParseDisplay(dv);
        if (o.TryGetProperty("criteria", out var cv) && cv.ValueKind == JsonValueKind.Object)
        {
            foreach (var cp in cv.EnumerateObject())
            {
                var co = cp.Value;
                var c = new CriterionDef();
                if (co.TryGetProperty("trigger", out var tv) && tv.ValueKind == JsonValueKind.String)
                    c.Trigger = tv.GetString() ?? "";
                if (co.TryGetProperty("conditions", out var conds) &&
                    conds.ValueKind == JsonValueKind.Object &&
                    conds.TryGetProperty("count", out var cnt))
                {
                    if (cnt.ValueKind == JsonValueKind.Number)
                    {
                        c.Min = c.Max = cnt.GetInt64();
                    }
                    else if (cnt.ValueKind == JsonValueKind.Object)
                    {
                        if (cnt.TryGetProperty("min", out var mn) && mn.ValueKind == JsonValueKind.Number)
                            c.Min = mn.GetInt64();
                        if (cnt.TryGetProperty("max", out var mx) && mx.ValueKind == JsonValueKind.Number)
                            c.Max = mx.GetInt64();
                    }
                }
                d.Criteria[cp.Name] = c;
            }
        }
        if (o.TryGetProperty("requirements", out var rv) && rv.ValueKind == JsonValueKind.Array)
        {
            var reqs = new List<List<string>>();
            foreach (var grp in rv.EnumerateArray())
            {
                var g = new List<string>();
                if (grp.ValueKind == JsonValueKind.Array)
                    foreach (var item in grp.EnumerateArray())
                        if (item.ValueKind == JsonValueKind.String)
                            g.Add(item.GetString() ?? "");
                reqs.Add(g);
            }
            d.Requirements = reqs;
        }
        if (o.TryGetProperty("rewards", out var rw) && rw.ValueKind == JsonValueKind.Object &&
            rw.TryGetProperty("experience", out var ex) && ex.ValueKind == JsonValueKind.Number)
            d.Experience = ex.GetInt32();
        return d;
    }

    public static AdvDisplay ParseDisplay(JsonElement dv)
    {
        var disp = new AdvDisplay();
        if (dv.TryGetProperty("icon", out var iv) && iv.ValueKind == JsonValueKind.String)
            disp.Icon = iv.GetString() ?? "";
        if (dv.TryGetProperty("title", out var ti)) disp.Title = ParseText(ti);
        if (dv.TryGetProperty("description", out var de)) disp.Description = ParseText(de);
        if (dv.TryGetProperty("frame", out var fr) && fr.ValueKind == JsonValueKind.String)
        {
            var f = fr.GetString();
            if (f == "task" || f == "goal" || f == "challenge") disp.Frame = f;
        }
        if (dv.TryGetProperty("background", out var bg) && bg.ValueKind == JsonValueKind.String)
            disp.Background = bg.GetString();
        if (dv.TryGetProperty("show_toast", out var st2) && st2.ValueKind is JsonValueKind.True or JsonValueKind.False)
            disp.ShowToast = st2.GetBoolean();
        if (dv.TryGetProperty("hidden", out var hd) && hd.ValueKind is JsonValueKind.True or JsonValueKind.False)
            disp.Hidden = hd.GetBoolean();
        return disp;
    }

    public static AdvText ParseText(JsonElement e)
    {
        var t = new AdvText();
        if (e.ValueKind == JsonValueKind.String)
        {
            t.Text = e.GetString() ?? "";
            return t;
        }
        if (e.ValueKind == JsonValueKind.Object)
        {
            if (e.TryGetProperty("text", out var x) && x.ValueKind == JsonValueKind.String)
                t.Text = x.GetString() ?? "";
            if (e.TryGetProperty("text_en", out var en) && en.ValueKind == JsonValueKind.String)
                t.TextEn = en.GetString();
            if (e.TryGetProperty("text_ru", out var ru) && ru.ValueKind == JsonValueKind.String)
                t.TextRu = ru.GetString();
        }
        return t;
    }

    /// <summary>满足条件的时刻。统一在这里取，免得各端自己格式化出两种格式。</summary>
    public static string NowStamp() => DateTime.Now.ToString("o");
}
