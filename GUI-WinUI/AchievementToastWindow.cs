using Microsoft.UI;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using System;
using System.IO;
using System.Numerics;
using FileEncryptor.Achievements;
using FileEncryptorGUI.Services;

namespace FileEncryptorGUI;

// 塞主窗口里 别单开
public sealed class AchievementToastWindow : UserControl
{
    private const int CardW = 312;
    private const int CardH = 76;
    private const int TopInset = 48;
    private const int HoldMs = 2400;

    private readonly int _slot;
    private readonly DispatcherTimer _timer;
    private readonly DispatcherTimer _hardTimer;
    private readonly Visual _rootVisual;
    private bool _out;
    private bool _hoverPaused;
    private bool _expired;

    public event Action<AchievementToastWindow>? Expired;

    public static void Dia(string s)
    {
        try
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "FileEncryptor", "GUI");
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, "toast_diag.log"),
                DateTime.Now.ToString("HH:mm:ss") + " " + s + "\n");
        }
        catch { }
    }

    public AchievementToastWindow(AdvDef def, string lang, int slot)
    {
        _slot = slot;
        var disp = def.Display;
        var title = disp?.Title.Of(lang) ?? def.Id;

        var iconId = disp?.Icon ?? "";
        var iconBox = new Grid { Width = 44, Height = 44, CornerRadius = new CornerRadius(8),
            Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(18, 255, 255, 255)) };
        var icon = AchievementAssets.Icon(iconId);
        if (icon is not null)
            iconBox.Children.Add(new Image { Source = icon, Width = 36, Height = 36, Stretch = Stretch.Uniform });
        else
            iconBox.Children.Add(new FontIcon { Glyph = "\uE734", FontSize = 22,
                Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 224, 200, 120)) });

        var badge = new TextBlock { Text = "成就已达成!", FontSize = 12,
            FontWeight = Microsoft.UI.Text.FontWeights.Bold,
            Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 224, 200, 120)) };
        var titleText = new TextBlock { Text = title, FontSize = 14, TextWrapping = TextWrapping.Wrap,
            Foreground = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 255, 255, 255)) };
        var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 2 };
        texts.Children.Add(badge);
        texts.Children.Add(titleText);

        var cols = new Grid { ColumnSpacing = 10 };
        cols.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        cols.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(iconBox, 0);
        Grid.SetColumn(texts, 1);
        cols.Children.Add(iconBox);
        cols.Children.Add(texts);

        var border = new Border { CornerRadius = new CornerRadius(16),
            Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(232, 16, 16, 20)),
            BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(255, 110, 147, 222)),
            BorderThickness = new Thickness(1), Padding = new Thickness(14, 12, 14, 12) };
        border.Child = cols;

        var root = new Grid { Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(0, 0, 0, 0)) };
        root.Children.Add(border);
        Content = root;

        Width = CardW;
        HorizontalAlignment = HorizontalAlignment.Right;
        VerticalAlignment = VerticalAlignment.Top;
        _rootVisual = ElementCompositionPreview.GetElementVisual(root);
        SetSlot(slot);
        Dia("created slot=" + slot);

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(HoldMs) };
        _timer.Tick += (_, _) => { _timer.Stop(); AnimateOut(); };
        _hardTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
        _hardTimer.Tick += (_, _) => { _hardTimer.Stop(); AnimateOut(); };
        root.PointerEntered += (_, _) => { _hoverPaused = true; _timer.Stop(); };
        root.PointerExited += (_, _) => { _hoverPaused = false; if (!_out) _timer.Start(); };
    }

    private void FireExpired()
    {
        if (_expired) return;
        _expired = true;
        Expired?.Invoke(this);
    }

    public void SetSlot(int slot)
    {
        if (!_out) Margin = new Thickness(0, TopInset + slot * (CardH + 8), 16, 0);
    }

    public void Play()
    {
        Dia("play");
        AchievementAssets.PlayUnlock();
        // 进树再动 别拿 detached visual
        if (IsLoaded) AnimateIn();
        else Loaded += (_, _) => AnimateIn();
    }

    private void AnimateIn()
    {
        var compositor = _rootVisual.Compositor;
        var anim = compositor.CreateVector3KeyFrameAnimation();
        anim.Target = "Offset";
        // 屏内滑入
        anim.InsertKeyFrame(0f, new Vector3(36, -6, 0));
        anim.InsertKeyFrame(0.55f, Vector3.Zero);
        anim.InsertKeyFrame(0.71f, new Vector3(-14, 0, 0));
        anim.InsertKeyFrame(0.82f, new Vector3(4, 0, 0));
        anim.InsertKeyFrame(0.92f, Vector3.Zero);
        anim.InsertKeyFrame(1f, Vector3.Zero);
        anim.Duration = TimeSpan.FromMilliseconds(650);

        var opacity = compositor.CreateScalarKeyFrameAnimation();
        opacity.Target = "Opacity";
        opacity.InsertKeyFrame(0f, 0.55f);
        opacity.InsertKeyFrame(0.2f, 1f);
        opacity.Duration = TimeSpan.FromMilliseconds(200);

        var batch = compositor.CreateScopedBatch(CompositionBatchTypes.Animation);
        batch.Completed += (_, _) => Dia("anim done");
        _rootVisual.StartAnimation("Offset", anim);
        _rootVisual.StartAnimation("Opacity", opacity);
        batch.End();
        // 没接上就兜底
        var guard = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        guard.Tick += (_, _) =>
        {
            guard.Stop();
            if (!_out && _rootVisual.Opacity < 0.2f) _rootVisual.Opacity = 1;
            Dia("guard op=" + _rootVisual.Opacity);
        };
        guard.Start();
        if (!_hoverPaused) _timer.Start();
        _hardTimer.Start();
    }

    private void AnimateOut()
    {
        if (_out) return;
        _out = true;
        _timer.Stop();
        _hardTimer.Stop();
        var compositor = _rootVisual.Compositor;
        var anim = compositor.CreateVector3KeyFrameAnimation();
        anim.Target = "Offset";
        anim.InsertKeyFrame(0f, Vector3.Zero);
        anim.InsertKeyFrame(0.1f, Vector3.Zero);
        anim.InsertKeyFrame(1f, new Vector3(CardW + 44, 0, 0));
        // 立刻收
        anim.Duration = TimeSpan.FromMilliseconds(420);

        var opacity = compositor.CreateScalarKeyFrameAnimation();
        opacity.Target = "Opacity";
        opacity.InsertKeyFrame(0f, 1f);
        opacity.InsertKeyFrame(1f, 0f);
        opacity.Duration = TimeSpan.FromMilliseconds(420);

        var batch = compositor.CreateScopedBatch(CompositionBatchTypes.Animation);
        batch.Completed += (_, _) => FireExpired();
        _rootVisual.StartAnimation("Offset", anim);
        _rootVisual.StartAnimation("Opacity", opacity);
        batch.End();
        var closeTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
        closeTimer.Tick += (_, _) => { closeTimer.Stop(); FireExpired(); };
        closeTimer.Start();
    }

    public void Close()
    {
        if (Parent is Panel p) p.Children.Remove(this);
    }

    public void CloseNow()
    {
        _timer.Stop();
        Close();
    }
}
