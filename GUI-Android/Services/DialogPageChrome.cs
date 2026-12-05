// 浮层卡片外壳
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Devices;

namespace FileEncryptorMobile.Services;

public static class DialogPageChrome
{
    private const string RootTag = "fe_chrome_root";

    // 套卡片
    public static void ApplyCard(ContentPage page, bool modal, bool showClose = false)
    {
        var inner = page.Content;
        if (inner is null) return;
        // 重建内容时重新套壳
        if (inner is Grid g && g.StyleId == RootTag) return;
        page.BackgroundColor = Color.FromArgb("#99000000");
        page.Padding = 0;
        try { Shell.SetNavBarIsVisible(page, false); } catch { }

        View body = inner;
        if (showClose)
        {
            var head = new Grid
            {
                ColumnDefinitions = { new ColumnDefinition { Width = GridLength.Star }, new ColumnDefinition { Width = GridLength.Auto } },
                Padding = new Thickness(4, 0, 0, 8)
            };
            head.Children.Add(new Label { Text = page.Title ?? "", FontSize = 17 });
            var btn = new Button
            {
                Text = "\u2715", FontSize = 16, WidthRequest = 36, HeightRequest = 36,
                Padding = 0, HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.Center
            };
            btn.Clicked += async (_, _) => await Close(page, modal);
            head.Children.Add(btn);
            Grid.SetColumn(btn, 1);
            body = new VerticalStackLayout { Spacing = 8, Children = { head, inner } };
        }

        var border = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            MaximumWidthRequest = 560,
            Content = body,
            Padding = 16,
        };
        // 限高 内容自行滚动
        double screenH = DeviceDisplay.MainDisplayInfo.Height / DeviceDisplay.MainDisplayInfo.Density;
        border.MaximumHeightRequest = Math.Max(360, screenH - 110);
        var app = Application.Current;
        if (app is not null && app.Resources.TryGetValue("Card", out var obj) && obj is Style cs)
            border.Style = cs;

        var scrim = new Grid { BackgroundColor = Colors.Transparent };
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) => await Close(page, modal);
        scrim.GestureRecognizers.Add(tap);

        var root = new Grid { StyleId = RootTag };
        root.Children.Add(scrim);
        root.Children.Add(border);
        page.Content = root;
    }

    // 只压暗背景 页面自带卡片时用
    public static void ApplyScrimOnly(ContentPage page)
    {
        page.BackgroundColor = Color.FromArgb("#99000000");
        try { Shell.SetNavBarIsVisible(page, false); } catch { }
    }

    // 关闭浮层
    public static async Task Close(ContentPage page, bool modal)
    {
        try
        {
            if (modal) await page.Navigation.PopModalAsync();
            else await page.Navigation.PopAsync();
        }
        catch { }
    }
}
