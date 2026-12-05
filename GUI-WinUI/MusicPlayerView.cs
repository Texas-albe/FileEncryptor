using System;
using FileEncryptorGUI.Services;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace FileEncryptorGUI;

public sealed class MusicPlayerView : UserControl
{
    private readonly TextBlock _title = new()
    {
        Text = "",
        TextTrimming = TextTrimming.CharacterEllipsis,
        FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
    };

    private readonly TextBlock _empty = new() { Text = "", Opacity = 0.7 };

    private readonly Slider _seek = new()
    {
        MinWidth = 220,
        HorizontalAlignment = HorizontalAlignment.Stretch,
        IsThumbToolTipEnabled = false,
    };

    private readonly TextBlock _time = new()
    {
        Text = "0:00 / 0:00",
        FontSize = 12,
        Opacity = 0.7,
        VerticalAlignment = VerticalAlignment.Center,
        Margin = new Thickness(8, 0, 0, 0),
    };

    private readonly Button _playBtn = new() { MinWidth = 56, Padding = new Thickness(10, 4, 10, 4) };
    private readonly Button _nextBtn = new() { Padding = new Thickness(10, 4, 10, 4) };
    private readonly Button _modeBtn = new() { Padding = new Thickness(10, 4, 10, 4) };

    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private bool _dragging;
    private bool _wired;
    private bool _settingValue;
    private long _lastSeekTick;
    private long _seekSettleUntil;

    public MusicPlayerView()
    {
        var root = new StackPanel { Spacing = 8 };
        root.Children.Add(_title);
        root.Children.Add(_empty);

        var row = new Grid { ColumnSpacing = 8 };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _seek.SetValue(Grid.ColumnProperty, 0);
        _time.SetValue(Grid.ColumnProperty, 1);
        row.Children.Add(_seek);
        row.Children.Add(_time);
        root.Children.Add(row);

        var btns = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        btns.Children.Add(_playBtn);
        btns.Children.Add(_nextBtn);
        btns.Children.Add(_modeBtn);
        root.Children.Add(btns);

        Content = root;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        MusicPlayerHost.EnsureInitialized();
        if (!_wired)
        {
            _wired = true;
            MusicPlayerHost.Changed += OnHostChanged;
            _seek.ValueChanged += OnSeekValueChanged;
            _seek.PointerPressed += (_, _) => _dragging = true;
            _seek.PointerReleased += OnSeekReleased;
            _seek.PointerCanceled += (_, _) => _dragging = false;
            _seek.PointerCaptureLost += (_, _) => _dragging = false;
            _playBtn.Click += (_, _) => MusicPlayerHost.TogglePlayPause();
            _nextBtn.Click += (_, _) => MusicPlayerHost.PlayNext();
            _modeBtn.Click += (_, _) => MusicPlayerHost.CycleMode();
            _timer.Tick += (_, _) => RefreshProgress();
        }
        _timer.Start();
        OnHostChanged();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _timer.Stop();
    }

    private void OnSeekValueChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        // 代码回填别当拖动 妈的
        if (_settingValue || !MusicPlayerHost.HasTracks) return;
        _time.Text = Fmt(TimeSpan.FromSeconds(e.NewValue)) + " / " + Fmt(MusicPlayerHost.Duration);
        long now = Environment.TickCount64;
        if (now - _lastSeekTick < 150) return;
        _lastSeekTick = now;
        MusicPlayerHost.SeekTo(TimeSpan.FromSeconds(e.NewValue));
    }

    private void OnSeekReleased(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
    {
        // 松手稳一下 别让旧位置抢回去
        _seekSettleUntil = Environment.TickCount64 + 600;
        if (MusicPlayerHost.HasTracks)
        {
            MusicPlayerHost.SeekTo(TimeSpan.FromSeconds(_seek.Value));
        }
        _dragging = false;
        e.Handled = true;
    }

    private void OnHostChanged()
    {
        _ = DispatcherQueue.TryEnqueue(RefreshAll);
    }

    private void RefreshAll()
    {
        bool has = MusicPlayerHost.HasTracks && !MusicPlayerHost.Failed;
        _title.Text = has ? MusicPlayerHost.Title : "";
        _title.Visibility = has ? Visibility.Visible : Visibility.Collapsed;
        _empty.Text = MusicPlayerHost.Failed
            ? L10n.T("音乐资源缺失")
            : L10n.T("还没有放入音乐");
        _empty.Visibility = has ? Visibility.Collapsed : Visibility.Visible;
        _seek.Visibility = has ? Visibility.Visible : Visibility.Collapsed;
        _time.Visibility = has ? Visibility.Visible : Visibility.Collapsed;

        // 系统图标 码点自己猜容易翻车
        _nextBtn.Content = new SymbolIcon(Symbol.Next);
        ToolTipService.SetToolTip(_nextBtn, L10n.T("下一曲"));

        // 图标随状态切
        _playBtn.Content = new FontIcon
        {
            Glyph = MusicPlayerHost.IsPlaying ? "\uE769" : "\uE768",
            FontSize = 16,
        };
        ToolTipService.SetToolTip(_playBtn, L10n.T(MusicPlayerHost.IsPlaying ? "暂停" : "播放"));

        _modeBtn.Content = L10n.T(MusicPlayerHost.ModeLabel());
        RefreshProgress();
    }

    private void RefreshProgress()
    {
        if (MusicPlayerHost.Failed || !MusicPlayerHost.HasTracks) return;
        // 拖着或刚松手 别抢滑块
        if (_dragging || Environment.TickCount64 < _seekSettleUntil) return;
        var dur = MusicPlayerHost.Duration;
        var pos = MusicPlayerHost.Position;
        _time.Text = Fmt(pos) + " / " + Fmt(dur);
        if (dur.TotalSeconds > 0)
        {
            _settingValue = true;
            // 先改上限再改值 免得被旧上限夹住
            if (Math.Abs(_seek.Maximum - dur.TotalSeconds) > 1) _seek.Maximum = dur.TotalSeconds;
            double v = pos.TotalSeconds;
            if (Math.Abs(_seek.Value - v) > 0.8) _seek.Value = v;
            _settingValue = false;
        }
    }

    private static string Fmt(TimeSpan t)
    {
        int m = (int)t.TotalMinutes;
        return m >= 60
            ? string.Format("{0}:{1:00}:{2:00}", m / 60, m % 60, t.Seconds)
            : string.Format("{0}:{1:00}", m, t.Seconds);
    }
}
