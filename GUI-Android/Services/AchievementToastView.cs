using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using FileEncryptor.Achievements;

namespace FileEncryptorMobile.Services;

// 成就解锁的提示卡
public sealed class AchievementToastView : ContentView
{
    private const int CardW = 288;
    private const int HoldMs = 2400;
    private readonly CancellationTokenSource _cts = new();

    public event Action<AchievementToastView>? Expired;

    public AchievementToastView(AdvDef def, string lang)
    {
        var disp = def.Display;
        WidthRequest = CardW;
        InputTransparent = true;

        var iconId = disp?.Icon ?? "";
        var iconSource = AchievementAssets.Icon(iconId);
        // MC 金：成就面板跟提示卡通用，提到资源里去
        var gold = Color.FromArgb("#E0C878");
        View icon = iconSource is null
            ? new Label { Text = "\u25C6", FontSize = 24, TextColor = gold,
                HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center }
            : new Image
            {
                Source = iconSource,
                // 图标是 32x32 的预放大件，固定原尺寸摆进去，别让布局再缩一次。
                // 缩了像素颗粒就乱了，MC 方块得一块一块的。
                WidthRequest = 32, HeightRequest = 32,
                Aspect = Aspect.AspectFit
            };
        var iconBox = new Border
        {
            WidthRequest = 44, HeightRequest = 44,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 8 },
            BackgroundColor = Color.FromArgb("#12FFFFFF"), Padding = 4, Content = icon
        };

        var badge = new Label { Text = "成就已达成!", FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = gold };
        var title = new Label
        {
            Text = disp?.Title.Of(lang) ?? def.Id,
            FontSize = 14, TextColor = Colors.White, LineBreakMode = LineBreakMode.TailTruncation
        };
        var texts = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center };
        texts.Children.Add(badge);
        texts.Children.Add(title);

        var row = new HorizontalStackLayout { Spacing = 10, Padding = new Thickness(14, 10, 12, 10) };
        row.Children.Add(iconBox);
        row.Children.Add(texts);

        Content = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            BackgroundColor = Color.FromArgb("#E8141418"),
            // 描边跟着节日走：国庆周是红，平时是品牌紫蓝
            Stroke = NationalDayTheme.AccentBar,
            StrokeThickness = 1,
            Content = row
        };

        TranslationX = CardW + 34;
        Opacity = 0;
    }

    public void Play()
    {
        AchievementAssets.PlayUnlock();
        _ = Run();
    }

    private async Task Run()
    {
        await this.FadeTo(1, 200);
        await this.TranslateTo(0, 0, 360, Easing.CubicOut);
        await this.TranslateTo(-14, 0, 103);
        await this.TranslateTo(4, 0, 72);
        await this.TranslateTo(0, 0, 115);
        try { await Task.Delay(HoldMs, _cts.Token); }
        catch (TaskCanceledException) { return; }
        await this.TranslateTo(CardW + 44, 0, 420, Easing.CubicIn);
        await this.FadeTo(0, 300);
        Expired?.Invoke(this);
    }

    public void Cancel() => _cts.Cancel();
}
