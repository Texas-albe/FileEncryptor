using System.Collections.Generic;
using FileEncryptor.Achievements;

namespace FileEncryptorMobile.Services;

public static class AchievementToastManager
{
    private static readonly List<AchievementToastView> _items = new();
    private static VerticalStackLayout? _stack;
    private static Page? _hostPage;

    public static void Show(AdvDef def, string lang)
    {
        if (def.Display != null && !def.Display.ShowToast) return;
        var stack = GetStack();
        if (stack == null) return;

        MainApplication.LogRun("toast new", def.Id);
        var view = new AchievementToastView(def, lang);
        view.Expired += OnExpired;
        _items.Insert(0, view);
        stack.Insert(0, view);
        view.Play();
        MainApplication.LogRun("toast played", def.Id);
    }

    public static void Clear()
    {
        foreach (var v in _items.ToList()) v.Cancel();
        _items.Clear();
        if (_stack?.Parent != null) _stack.Clear();
        _stack = null;
        _hostPage = null;
    }

    private static void OnExpired(AchievementToastView v)
    {
        v.Expired -= OnExpired;
        _items.Remove(v);
        if (v.Parent is VerticalStackLayout stack && stack.Contains(v)) stack.Remove(v);
    }

    private static VerticalStackLayout? GetStack()
    {
        try
        {
            MainApplication.LogRun("toast host lookup");
            var page = (Shell.Current?.CurrentPage
                        ?? Application.Current?.Windows.FirstOrDefault()?.Page) as ContentPage;
            if (page is null) return null;
            if (_stack is not null && _hostPage == page && _stack.Parent is not null) return _stack;
            Clear();
            _hostPage = page;
            var root = page.Content as Grid;
            if (root is null || root.ClassId != "fe_overlay_root")
            {
                var old = page.Content;
                root = new Grid { ClassId = "fe_overlay_root" };
                if (old is not null) root.Children.Add(old);
                page.Content = root;
            }
            _stack = new VerticalStackLayout
            {
                ClassId = "fe_ach_toast_stack",
                Spacing = 8,
                Margin = new Thickness(0, 16, 16, 0),
                HorizontalOptions = LayoutOptions.End,
                VerticalOptions = LayoutOptions.Start,
                InputTransparent = true
            };
            root.Children.Add(_stack);
            return _stack;
        }
        catch (Exception ex)
        {
            MainApplication.LogCaught("achievement-toast", ex);
            return null;
        }
    }
}
