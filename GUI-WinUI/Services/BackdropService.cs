using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System;
using System.Collections.Generic;

namespace FileEncryptorGUI.Services;

// 材质都归这儿管。窗口底走 DWM，卡片自己再贴一层 Mica。
// AcrylicBrush 是应用内模糊，透不出桌面；根节点要是还刷着它，DWM 那层就白设了。
internal static class BackdropService
{
    // 深浅跟着应用实际生效的那档，不是设置里写的那个
    public static bool IsDark => App.Settings.Current.Theme switch
    {
        AppTheme.Light => false,
        AppTheme.Dark => true,
        _ => ThemeService.IsSystemDark(),
    };

    public static void ApplyWindow(Window window, bool customImage)
    {
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(window);
        var mode = App.Settings.Current.BackgroundMode;
        if (customImage || mode == BackgroundMode.Flat)
        {
            // 自定义背景图自己铺满，系统的就别掺和了
            window.SystemBackdrop = null;
            DwmBackdrop.SetNone(hwnd);
            return;
        }
        if (mode == BackgroundMode.Mica)
        {
            window.SystemBackdrop = NewMica();
            DwmBackdrop.SetMica(hwnd);
            return;
        }
        window.SystemBackdrop = new DesktopAcrylicBackdrop();
        DwmBackdrop.SetAcrylic(hwnd);
    }

    static MicaBackdrop NewMica()
    {
        var mica = new MicaBackdrop();
        // 浅色档用 Base，不然浅色应用会糊成一片白
        if (!IsDark) mica.Kind = MicaKind.Base;
        return mica;
    }

    public static void ApplyCards(DependencyObject root)
    {
        var styles = CardStyles();
        if (styles.Count == 0) return;
        // 先把子节点抄下来，边改树边遍历会踩到已经换掉的元素
        var kids = new List<DependencyObject>();
        int n = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < n; i++) kids.Add(VisualTreeHelper.GetChild(root, i));
        foreach (var kid in kids)
        {
            if (kid is Border b && styles.Contains(b.Style)) Attach(b);
            ApplyCards(kid);
        }
    }

    // 只刷新卡片上的色调层，不动材质对象。
    // 拖滑块时每格都调这个：重建 SystemBackdropElement 的合成对象会明显卡顿
    public static void ApplyTints(DependencyObject root)
    {
        var styles = CardStyles();
        if (styles.Count == 0) return;
        int n = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < n; i++)
        {
            var kid = VisualTreeHelper.GetChild(root, i);
            if (kid is Border b && styles.Contains(b.Style)
                && b.Child is Grid host && host.Tag is HostInfo
                && host.Children.Count > 1 && host.Children[1] is Border tb)
            {
                tb.Background = TintBrush();
            }
            ApplyTints(kid);
        }
    }

    static HashSet<Style> CardStyles()
    {
        var set = new HashSet<Style>();
        var res = Application.Current?.Resources;
        if (res == null) return set;
        foreach (var key in new[] { "AppCardBorderStyle", "AppInsetBorderStyle" })
            if (res[key] is Style s) set.Add(s);
        return set;
    }

    static void Attach(Border card)
    {
        if (App.Settings.Current.BackgroundMode == BackgroundMode.Flat)
        {
            Unwrap(card);
            return;
        }
        var material = NewMica();
        var radius = card.CornerRadius;
        if (card.Child is Grid host && host.Tag is HostInfo info)
        {
            // 接过一次了，刷新材质和染色就行。
            // 内缩按绝对值重写，累加的话主题重刷一次多缩一截，左卡就比右卡低一截
            if (host.Children.Count > 0 && host.Children[0] is SystemBackdropElement sbe)
            {
                sbe.SystemBackdrop = material;
                sbe.CornerRadius = new CornerRadius(radius.TopLeft, radius.TopRight, radius.BottomRight, radius.BottomLeft);
            }
            if (host.Children.Count > 1 && host.Children[1] is Border tb)
            {
                tb.Background = TintBrush();
                tb.CornerRadius = new CornerRadius(radius.TopLeft, radius.TopRight, radius.BottomRight, radius.BottomLeft);
            }
            RestoreInset(host, info);
            card.Padding = new Thickness(0);
            return;
        }
        var content = card.Child as FrameworkElement;
        if (content == null) return;

        var pad = card.Padding;
        var info2 = new HostInfo
        {
            Pad = pad,
            BasePadding = (content as Grid)?.Padding ?? new Thickness(0),
            BaseMargin = content.Margin,
        };
        var host2 = new Grid { Tag = info2 };
        var sbe2 = new SystemBackdropElement
        {
            SystemBackdrop = material,
            CornerRadius = new CornerRadius(radius.TopLeft, radius.TopRight, radius.BottomRight, radius.BottomLeft),
        };
        var tint = new Border
        {
            Background = TintBrush(),
            CornerRadius = new CornerRadius(radius.TopLeft, radius.TopRight, radius.BottomRight, radius.BottomLeft),
        };
        // 内边距挪给内容，材质层才能铺满整卡。走 Grid.Padding 不走 Margin，
        // 材质层是 host 的兄弟节点，不受影响
        host2.Children.Add(sbe2);
        host2.Children.Add(tint);
        host2.Children.Add(content);
        card.Padding = new Thickness(0);
        card.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0));
        card.Child = host2;
        RestoreInset(host2, info2);
    }

    // 内容相对卡片边缘的内缩，两边卡片得一样
    static void RestoreInset(Grid host, HostInfo info)
    {
        if (host.Children.Count < 3) return;
        if (host.Children[2] is not FrameworkElement content) return;
        if (content is Grid cg)
            cg.Padding = new Thickness(
                info.BasePadding.Left + info.Pad.Left,
                info.BasePadding.Top + info.Pad.Top,
                info.BasePadding.Right + info.Pad.Right,
                info.BasePadding.Bottom + info.Pad.Bottom);
        else
            content.Margin = new Thickness(
                info.BaseMargin.Left + info.Pad.Left,
                info.BaseMargin.Top + info.Pad.Top,
                info.BaseMargin.Right + info.Pad.Right,
                info.BaseMargin.Bottom + info.Pad.Bottom);
    }

    // Flat 模式把材质拆掉，卡片回到系统卡片底
    static void Unwrap(Border card)
    {
        if (card.Child is not Grid host) return;
        if (host.Tag is not HostInfo info) return;
        if (host.Children.Count < 3) return;
        if (host.Children[2] is not FrameworkElement content) return;
        if (content is Grid cg) cg.Padding = info.BasePadding;
        else content.Margin = info.BaseMargin;
        card.Padding = info.Pad;
        card.Child = content;
        card.ClearValue(Border.BackgroundProperty);
    }

    // 卡片上盖的色调层。卡片是 Mica，本来不透，这层是文字可读性底线
    // 跟着浓度一起走：浓度越高盖得越厚，文字压得住，模糊也看不出来
    static Brush TintBrush()
    {
        double t = Tint / 90.0;
        var c = IsDark
            ? Windows.UI.Color.FromArgb(0, 0x1E, 0x1C, 0x1C)
            : Windows.UI.Color.FromArgb(0, 0xFF, 0xFF, 0xFF);
        // 浓度 0 只留这层底线，90 盖满整张卡
        double baseAlpha = IsDark ? 0.30 : 0.35;
        double a = baseAlpha + t * (1 - baseAlpha);
        byte alpha = (byte)Math.Clamp(a * 255, 0, 255);
        return new SolidColorBrush(Windows.UI.Color.FromArgb(alpha, c.R, c.G, c.B));
    }

    // 材质浓度 0-90。0 = 一层不盖，材质原样透出；90 = 盖到九成
    // 系统材质（DWM 亚克力 / 云母）的模糊半径由 Windows 定死，没有口子调，
    // 能改的只有盖在它上面的这层色调：盖厚了糊的壁纸就看不见了
    public static int Tint
    {
        get => Math.Clamp(App.Settings.Current.MaterialTint, 0, 90);
        set => App.Settings.Current.MaterialTint = Math.Clamp(value, 0, 90);
    }

    // 窗口底上盖的色调层。材质本身糊，这层盖上去只是压暗压亮
    // Solid 档没有材质，这层就是纯色底本身：0 不加盖、桌面原样透出，90 盖到九成
    public static Brush WindowTintBrush()
    {
        double t = Tint / 90.0;
        var c = IsDark
            ? Windows.UI.Color.FromArgb(255, 0x1A, 0x18, 0x18)
            : Windows.UI.Color.FromArgb(255, 0xF7, 0xF5, 0xF4);
        // 线性：浓度每加一档，多盖一点。滑块推起来一格一格地走
        double a = t;
        byte alpha = (byte)Math.Clamp(a * 255, 0, 255);
        return new SolidColorBrush(Windows.UI.Color.FromArgb(alpha, c.R, c.G, c.B));
    }

    // 选中标签块。标题栏那行本身就是材质，全透明就分不出哪块是标签，往亮里提一层
    public static Brush SelectedTabBrush()
    {
        var c = IsDark
            ? Windows.UI.Color.FromArgb(0x26, 0xFF, 0xFF, 0xFF)
            : Windows.UI.Color.FromArgb(0x14, 0x00, 0x00, 0x00);
        return new SolidColorBrush(c);
    }

    class HostInfo
    {
        public Thickness Pad;
        public Thickness BasePadding;
        public Thickness BaseMargin;
    }
}
