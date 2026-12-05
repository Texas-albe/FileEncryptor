using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using FileEncryptor.Achievements;
using FileEncryptorMobile.Services;

namespace FileEncryptorMobile;

public sealed class AchievementPage : ContentPage
{
    private const double Node = 48;
    private const double ColGap = 30;
    private const double RowGap = 10;

    // MC 配色 连线完成绿 未完成灰
    private static readonly Color LineDone = Color.FromArgb("#7A9C50");
    private static readonly Color LineIdle = Color.FromArgb("#3A3A44");

    public AchievementPage()
    {
        Title = L10n.T("成就");
        BackgroundColor = Color.FromArgb("#141418");
        Build();
    }

    // 全量重建 重置后用
    private void Build()
    {
        var lang = L10n.Lang == 2 ? "ru" : (L10n.Lang == 1 ? "en" : "zh");
        var entries = AchievementService.Entries();
        var byParent = new Dictionary<string, List<AchievementEntry>>();
        string? rootId = null;
        foreach (var e in entries)
        {
            if (!e.Visible) continue;
            var p = e.Def.Parent;
            if (p is null) { rootId = e.Def.Id; continue; }
            if (!byParent.TryGetValue(p, out var children))
                byParent[p] = children = new List<AchievementEntry>();
            children.Add(e);
        }

        var treeRoot = new VerticalStackLayout { Spacing = 0 };

        if (rootId is not null)
        {
            var nodeMap = entries.ToDictionary(x => x.Def.Id, x => x);
            double rows = 0;
            var ys = new Dictionary<string, double>();
            double Place(string id, double row)
            {
                var own = nodeMap[id];
                var kids = byParent.TryGetValue(id, out var k) ? k : new List<AchievementEntry>();
                double y;
                if (kids.Count == 0)
                {
                    y = row;
                    rows = Math.Max(rows, row + 1);
                }
                else
                {
                    double first = 0, last = 0;
                    bool seeded = false;
                    foreach (var c in kids)
                    {
                        Place(c.Def.Id, row);
                        if (!seeded) { first = ys[c.Def.Id]; seeded = true; }
                        last = ys[c.Def.Id];
                        row += RowSpan(c.Def.Id, byParent);
                    }
                    y = (first + last) / 2;
                }
                ys[id] = y;
                return y;
            }
            double RowSpan(string id, Dictionary<string, List<AchievementEntry>> map)
            {
                if (!map.TryGetValue(id, out var k) || k.Count == 0) return 1;
                double n = 0;
                foreach (var c in k) n += RowSpan(c.Def.Id, map);
                return n;
            }

            Place(rootId, 0);

            // 深度定列
            var depth = new Dictionary<string, int>();
            int Depth(string id)
            {
                if (depth.TryGetValue(id, out var d)) return d;
                var p = nodeMap[id].Def.Parent;
                d = p is not null && nodeMap.ContainsKey(p) ? Depth(p) + 1 : 0;
                depth[id] = d;
                return d;
            }

            double cw = Node + ColGap, rh = Node + RowGap;
            int maxDepth = 0;
            foreach (var id in ys.Keys) maxDepth = Math.Max(maxDepth, Depth(id));
            double canvasW = (maxDepth + 1) * cw;
            double canvasH = Math.Max(rows * rh + RowGap, Node + 8);

            var canvas = new AbsoluteLayout { WidthRequest = canvasW, HeightRequest = canvasH };
            var state = new Dictionary<string, AchievementEntry>(nodeMap);

            foreach (var e in entries)
            {
                var p = e.Def.Parent;
                if (p is null || !ys.ContainsKey(p)) continue;
                bool lit = state[p].State.Done && e.State.Done;
                var color = lit ? LineDone : LineIdle;
                double px = depth[p] * cw + Node, py = ys[p] * rh + Node / 2;
                double cx = depth[e.Def.Id] * cw, cy = ys[e.Def.Id] * rh + Node / 2;
                double midX = px + (cx - px) / 2;
                AddLine(canvas, px, py, midX, py, color);
                if (Math.Abs(cy - py) > 0.5) AddLine(canvas, midX, py, midX, cy, color);
                AddLine(canvas, midX, cy, cx, cy, color);
            }

            // 节点
            foreach (var e in entries)
            {
                var x = depth[e.Def.Id] * cw;
                var y = ys[e.Def.Id] * rh;
                canvas.Children.Add(BuildNode(e, lang, x, y));
            }

            var scroll = new ScrollView
            {
                Orientation = ScrollOrientation.Both,
                Content = canvas
            };

            // MC 经验条样式进度带
            var pair = AchievementService.Progress();
            var band = new VerticalStackLayout
            {
                Spacing = 4,
                Padding = new Thickness(16, 12, 16, 6)
            };
            band.Children.Add(new Label
            {
                Text = L10n.F("已解锁 {0} / {1}", pair.Done, pair.Total),
                FontSize = 13,
                TextColor = Color.FromArgb("#E0C878"),
                HorizontalTextAlignment = TextAlignment.Center
            });
            var bar = new ProgressBar
            {
                Progress = pair.Total == 0 ? 0 : (double)pair.Done / pair.Total,
                ProgressColor = Color.FromArgb("#7EFC20"),
                BackgroundColor = Color.FromArgb("#262626"),
                HeightRequest = 6
            };
            band.Children.Add(bar);

            var reset = new Button
            {
                Text = L10n.T("重置成就"),
                FontSize = 13,
                TextColor = Color.FromArgb("#C87878"),
                BackgroundColor = Color.FromArgb("#20141414"),
                BorderColor = Color.FromArgb("#48303030"), BorderWidth = 1,
                CornerRadius = 8,
                HorizontalOptions = LayoutOptions.Center,
                Margin = new Thickness(0, 8, 0, 16)
            };
            reset.Clicked += async (_, _) =>
            {
                var ok = await DisplayAlert(
                    L10n.T("重置成就"), L10n.T("清空全部成就进度？此操作不可恢复。"),
                    L10n.T("重置"), L10n.T("取消"));
                if (!ok) return;
                AchievementService.Reset();
                Build();
            };

            var grid = new Grid
            {
                RowDefinitions =
                {
                    new RowDefinition { Height = GridLength.Auto },
                    new RowDefinition { Height = new GridLength(1, GridUnitType.Star) },
                    new RowDefinition { Height = GridLength.Auto }
                }
            };
            Grid.SetRow(band, 0);
            Grid.SetRow(scroll, 1);
            Grid.SetRow(reset, 2);
            grid.Children.Add(band);
            grid.Children.Add(scroll);
            grid.Children.Add(reset);
            Content = grid;
            DialogPageChrome.ApplyCard(this, modal: false, showClose: true);
            return;
        }

        Content = new Label
        {
            Text = L10n.T("还没有可显示的成就"),
            TextColor = Color.FromArgb("#888888"), FontSize = 13,
            Margin = new Thickness(16, 20)
        };
        DialogPageChrome.ApplyCard(this, modal: false, showClose: true);
    }

    private static void AddLine(AbsoluteLayout canvas, double x1, double y1, double x2, double y2, Color color)
    {
        var x = Math.Min(x1, x2);
        var y = Math.Min(y1, y2);
        var w = Math.Max(Math.Abs(x2 - x1), 2);
        var h = Math.Max(Math.Abs(y2 - y1), 2);
        var rect = new Rectangle { Fill = new SolidColorBrush(color) };
        AbsoluteLayout.SetLayoutBounds(rect, new Rect(x, y - 1, w, h));
        canvas.Children.Add(rect);
    }

    private View BuildNode(AchievementEntry e, string lang, double x, double y)
    {
        var d = e.Def;
        var done = e.State.Done;
        var iconId = d.Display?.Icon ?? "";
        var iconSource = Services.AchievementAssets.Icon(iconId);
        View icon = iconSource is null
            ? new Label
            {
                Text = "\u25C6", FontSize = 22, TextColor = Color.FromArgb("#E0C878"),
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center
            }
            : new Image
            {
                Source = iconSource,
                // 图标是 32x32 的预放大件，固定原尺寸摆进去，别让布局再缩一次。
                // 缩了像素颗粒就乱了，MC 方块得一块一块的。
                WidthRequest = 32, HeightRequest = 32,
                Aspect = Aspect.AspectFit,
                Opacity = done ? 1.0 : 0.35
            };

        // 边框按 frame task银 goal金 challenge紫 未完成暗
        var borderColor = done
            ? (d.Display?.Frame) switch
            {
                "goal" => "#E0C878",
                "challenge" => "#D080E0",
                _ => "#C8C8C8"
            }
            : "#3A3A44";
        var bg = done ? "#2AE0C878" : "#12141418";

        var box = new Border
        {
            WidthRequest = Node, HeightRequest = Node,
            StrokeShape = new RoundRectangle { CornerRadius = 4 },
            Stroke = Color.FromArgb(borderColor),
            StrokeThickness = 2,
            BackgroundColor = Color.FromArgb(bg),
            Padding = 5,
            Content = icon
        };
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) =>
        {
            var status = done ? L10n.T("已完成") : L10n.T("未完成");
            await DisplayAlert(
                d.Display?.Title.Of(lang) ?? d.Id,
                (d.Display?.Description.Of(lang) ?? "") + "\n\n" + status,
                L10n.T("关闭"));
        };
        box.GestureRecognizers.Add(tap);
        AbsoluteLayout.SetLayoutBounds(box, new Rect(x, y, Node, Node));
        return box;
    }
}
