using Microsoft.UI.Xaml;
using System;
using System.IO;

namespace FileEncryptorGUI;

public partial class App : Application
{
    public static Window? MainWindow { get; private set; }
    public static Services.SettingsService Settings { get; } = new();
    public static Services.ThemeService Theme { get; } = new();

    private static readonly string CrashLogDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FileEncryptor", "GUI");
    private static readonly string CrashLogPath = Path.Combine(CrashLogDir, "crash.log");

    private static string Describe(Exception ex)
    {
        var sb = new System.Text.StringBuilder();
        for (int d = 0; ex != null && d < 6; d++, ex = ex.InnerException)
        {
            sb.Append(d == 0 ? "" : "  <- Inner ");
            sb.Append(ex.GetType().FullName).Append(": ").AppendLine(ex.Message);
            sb.AppendLine(ex.StackTrace);
        }
        return sb.ToString();
    }

    private static void WriteCrashLog(string message)
    {
        try
        {
            Directory.CreateDirectory(CrashLogDir);
            File.WriteAllText(CrashLogPath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}\n{message}\n");
        }
        catch {  }
    }

    public App()
    {
        // 进程加固（顺序要紧：加载策略须早于任何非系统 DLL 加载）
        Services.ProcessHardening.HardenImageLoad();   // 禁远程/低 IL 镜像
        Services.ProcessHardening.Harden();            // 收紧进程对象 DACL
        Services.ProcessHardening.DisableCrashDump();  // 排除出 WER
        Services.RuntimeLog.Write("boot ctor");
        InitializeComponent();
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
        {
            // 仅记录异常类型与消息
            if (e.ExceptionObject is Exception ex)
                WriteCrashLog("UnhandledException: " + Describe(ex));
            else
                WriteCrashLog("UnhandledException: non-Exception payload");
        };
        UnhandledException += (s, e) =>
        {
            WriteCrashLog("XamlUnhandledException: " + (e.Exception != null
                ? Describe(e.Exception)
                : "null"));
            e.Handled = true;
        };
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
            Services.RuntimeLog.Write("boot launch");
            Services.AchievementToastManager.Init();
            if (!Services.SingleInstanceGuard.TryAcquire())
            {
                Services.RuntimeLog.Write("boot second instance");
                Services.SingleInstanceGuard.SignalExisting();
                Exit();
                return;
            }
            // 顺序要紧：改的是控件模板用的画刷，得在 MainWindow 构造前刷好
            Services.NationalDayTheme.ApplyThemeOverrides();
            // 先挂回调再 Load，Load 里就触发 tick 了，挂在后面收不到
            Services.AchievementService.Instance.Unlocked += def =>
            {
                var lang = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
                Services.AchievementToastManager.Instance.Show(def, lang);
            };
            Services.AchievementService.Instance.Load();
            Services.RuntimeLog.Write("boot ach loaded");
            MainWindow = new FileEncryptorGUI.MainWindow();
            MainWindow.Activate();
            Services.RuntimeLog.Write("boot window up");
            // SystemBackdrop 必须
            // 构造函数阶段 DWM 还没拿到窗口句柄，会被静默丢弃（表现为设了却完全不透明）
            // 文件关联
            if (MainWindow is FileEncryptorGUI.MainWindow mw)
            {
                mw.ApplyBackdrop();
                mw.AddFilesFromCommandLine(Environment.GetCommandLineArgs().Skip(1));
            }
            Services.SingleInstanceGuard.Watch(() => MainWindow?.DispatcherQueue?.TryEnqueue(() =>
                (MainWindow as FileEncryptorGUI.MainWindow)?.BringToFront()));
            // 主题取用户
            Theme.ApplyTheme(Settings.Current.Theme);
            Services.RuntimeLog.Write("boot theme", Settings.Current.Theme.ToString());

            // 调试检测
            if (Services.ProcessHardening.IsDebuggerAttached())
                _ = ShowDebuggerWarningAsync();
            else
                _ = ShowFirstRunTutorialAsync();
        }
        catch (Exception ex)
        {
            WriteCrashLog($"OnLaunched Exception: {ex.GetType().Name}: {ex.Message}");
            throw;
        }
    }

    private async System.Threading.Tasks.Task ShowFirstRunTutorialAsync()
    {
        try
        {
            if (Settings.Current.FirstLaunchDone) return;
            // 命令行带文件不算首启
            if (Environment.GetCommandLineArgs().Length > 1) return;
            // 等窗口真就绪再弹：XamlRoot 还没挂上时 ShowAsync 直接抛，
            // 异常被吞掉、标记却已写盘，教程就永远不会再出现了
            var root = await WaitForXamlRoot();
            if (root == null) return;
            // 先标后弹 杀进程也不再来一遍
            Settings.Current.FirstLaunchDone = true;
            Settings.Save();
            await TutorialDialog.ShowAsync(root);
        }
        catch { }
    }

    // 窗口加载可能要好几秒（WinUI 首次启动更慢），轮询等 XamlRoot 就位
    private async System.Threading.Tasks.Task<Microsoft.UI.Xaml.XamlRoot?> WaitForXamlRoot()
    {
        for (int i = 0; i < 80; i++)
        {
            await System.Threading.Tasks.Task.Delay(250);
            var root = MainWindow?.Content?.XamlRoot;
            if (root != null) return root;
        }
        return null;
    }

    private async System.Threading.Tasks.Task ShowDebuggerWarningAsync()
    {
        try
        {
            await System.Threading.Tasks.Task.Delay(800);   // 等主窗口稳定
            var dlg = new Microsoft.UI.Xaml.Controls.ContentDialog
            {
                Title = Services.L10n.T("检测到调试器"),
                Content = new Microsoft.UI.Xaml.Controls.TextBlock
                {
                    Text = Services.L10n.T("检测到有调试器附加到本程序。若非你本人操作，请立即退出并检查系统安全；程序功能不受影响。"),
                    TextWrapping = Microsoft.UI.Xaml.TextWrapping.Wrap,
                },
                CloseButtonText = Services.L10n.T("关闭"),
                XamlRoot = MainWindow?.Content?.XamlRoot,
            };
            await dlg.ShowAsync();
        }
        catch { }
    }
}
