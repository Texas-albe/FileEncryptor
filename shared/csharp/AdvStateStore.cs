// 成就状态文件读写：两端完全一样，所以放共享
// 就是普通的一个 JSON 文件：{"成就id": {"Criteria": {...}, "Done": true}}
// 写的时候先写 .tmp 再改名 —— 免得中途断电写坏半个文件。

using System.Text.Json;

namespace FileEncryptor.Achievements;

public static class AdvStateStore
{
    public static Dictionary<string, AdvState> Read(string path)
    {
        try
        {
            if (!File.Exists(path)) return new Dictionary<string, AdvState>();
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<Dictionary<string, AdvState>>(json)
                   ?? new Dictionary<string, AdvState>();
        }
        catch { return new Dictionary<string, AdvState>(); }
    }

    public static void Write(string path, Dictionary<string, AdvState> state)
    {
        try
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var json = JsonSerializer.Serialize(state,
                new JsonSerializerOptions { WriteIndented = true });
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, json);
            File.Move(tmp, path, overwrite: true);
        }
        catch { }
    }
}
