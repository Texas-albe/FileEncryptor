using System.IO;
using System.Text.Json;

namespace FileEncryptorGUI.Services;

public enum BackgroundMode
{
    // 旧值：当年叫「元素级 Acrylic」，实际早就统一走系统亚克力，留着只为兼容老配置
    FullAcrylic = 0,
    // 系统 Acrylic（DWM DWMSBT_TRANSIENTWINDOW）：透出桌面壁纸
    SystemAcrylic = 1,
    // 不用任何模糊，纯染色底
    Flat = 2,
    // 系统 Mica（DWMSBT_MAINWINDOW）：比 Acrylic 稳，不透桌面壁纸，看着更实
    // 放在末尾，老用户存的设置值（0/1/2）不受影响
    Mica = 3
}

public enum AppTheme
{
    Light = 0,
    Dark = 1,
    System = 2
}

// 已挂载的加密盘记录：用于「已挂载加密盘」列表与双击解锁
public class MountedVault
{
    public string VaultDir { get; set; } = "";
    public string MountPoint { get; set; } = "";
}

public class AppSettings
{
    public bool FirstLaunchDone { get; set; }
    public BackgroundMode BackgroundMode { get; set; } = BackgroundMode.FullAcrylic;
    // 老配置字段，只为读旧值换算用，不再写回
    [System.Text.Json.Serialization.JsonIgnore]
    public int MaterialTransparency { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public int TransparencyUnit { get; set; }
    // 材质浓度 0-90：0 = 不加盖色调层，材质原样透出；90 = 盖到九成
    // 方向和老配置里的「透明度」相反，换算在 Load 里做
    public int MaterialTint { get; set; } = 0;
    public AppTheme Theme { get; set; } = AppTheme.Dark;
    public string? CustomBackgroundPath { get; set; }
    public string? LastOutputDir { get; set; }
    public string? LastCliPath { get; set; }
    // 加密盘：上次用的盘目录与盘符，菜单里默认就是它，翻菜单不用重新选
    public string? LastVaultDir { get; set; }
    public string? LastMountPoint { get; set; }
    // 已挂载加密盘列表（盘符/目录 + 盘存储目录），供程序内列表与双击解锁
    public List<MountedVault> MountedVaults { get; set; } = new();
    public int WindowWidth { get; set; } = 1100;
    public int WindowHeight { get; set; } = 720;
    // 界面语言："zh" | "en"
    public string? Language { get; set; } = "";
    public bool HistoryStorePaths { get; set; } = false;
}

public class SettingsService
{
    private static readonly string ConfigDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "FileEncryptor", "GUI");
    private static readonly string ConfigPath = Path.Combine(ConfigDir, "settings.json");

    public AppSettings Current { get; private set; } = new();

    public SettingsService()
    {
        Load();
    }

    public void Load()
    {
        try
        {
            if (!File.Exists(ConfigPath))
            {
                RuntimeLog.Write("cfg missing");
                return;
            }
            var json = File.ReadAllText(ConfigPath);
            var s = JsonSerializer.Deserialize<AppSettings>(json);
            if (s == null) return;
            // 老配置存的是「透明度」（0 或 1000 为不加盖），跟现在的「浓度」方向相反，换算过来。
            // 旧字段已标 JsonIgnore，得直接从原始 JSON 里取
            using (var doc = System.Text.Json.JsonDocument.Parse(json))
            {
                var root = doc.RootElement;
                bool hasNew = root.TryGetProperty("MaterialTint", out _);
                bool hasOld = root.TryGetProperty("MaterialTransparency", out var oldEl);
                if (hasOld && !hasNew)
                {
                    int raw = oldEl.ValueKind == System.Text.Json.JsonValueKind.Number
                        ? oldEl.GetInt32()
                        : 0;
                    // 带 TransparencyUnit 的那版存的是 0-1000，没带的是 0-100
                    int transparency = root.TryGetProperty("TransparencyUnit", out _)
                        ? raw / 10
                        : raw;
                    s.MaterialTint = Math.Clamp(100 - transparency, 0, 90);
                }
            }
            Current = s;
            RuntimeLog.Write("cfg loaded", "tint=" + s.MaterialTint);
        }
        catch (Exception ex)
        {
            RuntimeLog.Write("cfg bad", ex.GetType().Name);
        }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(ConfigDir);
            var json = JsonSerializer.Serialize(Current, new JsonSerializerOptions { WriteIndented = true });
            var tmp = ConfigPath + ".tmp";
            File.WriteAllText(tmp, json);
            File.Move(tmp, ConfigPath, overwrite: true);
            RuntimeLog.Write("cfg saved");
        }
        catch (Exception ex)
        {
            RuntimeLog.Write("cfg save fail", ex.GetType().Name);
        }
    }
}
