using System;
using System.IO;
using System.Collections.Generic;
using FileEncryptor.Achievements;

namespace FileEncryptorGUI.Services;

public sealed class AchievementToastManager
{
    private static readonly AchievementToastManager _instance = new();
    public static AchievementToastManager Instance => _instance;

    private readonly List<AchievementToastWindow> _items = new();
    private static Microsoft.UI.Dispatching.DispatcherQueue? _ui;

    private AchievementToastManager() { }

    // 存 UI 队列
    public static void Init() => _ui = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();

    public void Show(AdvDef def, string lang)
    {
        if (def.Display != null && !def.Display.ShowToast) return;
        AchievementToastWindow.Dia("show " + def.Id);
        var dq = _ui ?? MainWindow.Instance?.DispatcherQueue;
        if (dq == null)
        {
            AchievementToastWindow.Dia("FAIL no ui queue");
            RuntimeLog.Write("toast no ui", def.Id);
            return;
        }
        // 后台弹窗排队
        if (!dq.TryEnqueue(() => ShowCore(def, lang)))
        {
            AchievementToastWindow.Dia("FAIL enqueue");
            RuntimeLog.Write("toast enqueue fail", def.Id);
        }
    }

    private void ShowCore(AdvDef def, string lang)
    {
        try
        {
            var host = MainWindow.Instance;
            if (host == null)
            {
                AchievementToastWindow.Dia("FAIL no host");
                RuntimeLog.Write("toast no host", def.Id);
                return;
            }
            var win = new AchievementToastWindow(def, lang, 0);
            RuntimeLog.Write("toast new", def.Id);
            win.Expired += OnExpired;
            host.AddAchievementToast(win);
            _items.Insert(0, win);
            Reflow();
            win.Play();
            RuntimeLog.Write("toast played", def.Id);
        }
        catch (Exception ex)
        {
            AchievementToastWindow.Dia("FAIL " + ex.GetType().Name + " " + ex.Message);
            RuntimeLog.Write("toast fail", def.Id);
        }
    }

    public void Clear()
    {
        foreach (var w in _items) w.CloseNow();
        _items.Clear();
    }

    private void Reflow()
    {
        for (int i = 0; i < _items.Count; i++) _items[i].SetSlot(i);
    }

    private void OnExpired(AchievementToastWindow win)
    {
        win.Expired -= OnExpired;
        _items.Remove(win);
        win.Close();
        Reflow();
    }
}
