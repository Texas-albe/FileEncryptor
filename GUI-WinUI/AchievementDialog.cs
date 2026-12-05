using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using FileEncryptor.Achievements;
using FileEncryptorGUI.Services;
using System.Collections.Generic;

namespace FileEncryptorGUI;

public sealed class AchievementDialog : ContentDialog
{
    private const double Node = 48;
    private const double ColGap = 30;
    private const double RowGap = 10;

    private TextBlock _detailTitle = null!;
    private TextBlock _detailDesc = null!;
    private TextBlock _detailStatus = null!;

    public AchievementDialog()
    {
        Title = "成就";
        PrimaryButtonText = "关闭";
        this.SetValue(RequestedThemeProperty, App.Settings.Current.Theme switch
        {
            Services.AppTheme.Light => ElementTheme.Light,
            Services.AppTheme.Dark => ElementTheme.Dark,
            _ => ElementTheme.Default
        });
        BuildContent();
    }

    // 全量重建 重置后用
    private void BuildContent()
    {
        var lang = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        var entries = AchievementService.Instance.Entries();
        var byParent = new Dictionary<string, List<AchievementEntry>>();
        var nodeMap = new Dictionary<string, AchievementEntry>();
        string? rootId = null;
        foreach (var e in entries)
        {
            if (!e.Visible) continue;
            nodeMap[e.Def.Id] = e;
            var p = e.Def.Parent;
            if (p is null) { rootId = e.Def.Id; continue; }
            if (!byParent.TryGetValue(p, out var children))
                byParent[p] = children = new List<AchievementEntry>();
            children.Add(e);
        }

        var root = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = new GridLength(1, GridUnitType.Star) },
                new RowDefinition { Height = GridLength.Auto }
            },
            Width = 520
        };

        // MC 经验条样式进度带
        var pair = AchievementService.Instance.Progress();
        var band = new StackPanel { Spacing = 4, Margin = new Thickness(0, 0, 0, 8) };
        band.Children.Add(new TextBlock
        {
            Text = string.Format("已解锁 {0} / {1}", pair.Done, pair.Total),
            FontSize = 12,
            Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 224, 200, 120)),
            HorizontalAlignment = HorizontalAlignment.Center
        });
        band.Children.Add(new ProgressBar
        {
            Maximum = pair.Total,
            Value = pair.Done,
            Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 126, 252, 32)),
            Background = new SolidColorBrush(ColorHelper.FromArgb(255, 38, 38, 38)),
            Height = 6,
            CornerRadius = new CornerRadius(3)
        });
        Grid.SetRow(band, 0);
        root.Children.Add(band);

        // 中部：画布 + 底部详情区
        var mid = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition { Height = new GridLength(1, GridUnitType.Star) },
                new RowDefinition { Height = GridLength.Auto }
            },
            MinHeight = 300
        };

        if (rootId is not null)
        {
            var canvas = BuildCanvas(entries, nodeMap, byParent, rootId, lang);
            var scroll = new ScrollViewer
            {
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollMode = ScrollMode.Enabled,
                VerticalScrollMode = ScrollMode.Enabled,
                Content = canvas
            };
            Grid.SetRow(scroll, 0);
            mid.Children.Add(scroll);
        }
        else
        {
            var empty = new TextBlock
            {
                Text = "还没有可显示的成就",
                Margin = new Thickness(0, 20, 0, 20)
            };
            Grid.SetRow(empty, 0);
            mid.Children.Add(empty);
        }

        _detailTitle = new TextBlock { FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.Bold };
        _detailDesc = new TextBlock { FontSize = 12, TextWrapping = TextWrapping.Wrap, Opacity = 0.8 };
        _detailStatus = new TextBlock { FontSize = 11, Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 224, 200, 120)) };
        var detail = new StackPanel { Spacing = 3, Margin = new Thickness(4, 8, 4, 0) };
        detail.Children.Add(_detailTitle);
        detail.Children.Add(_detailDesc);
        detail.Children.Add(_detailStatus);
        ShowDetail("点击图标查看详情", "", "");
        Grid.SetRow(detail, 1);
        mid.Children.Add(detail);

        Grid.SetRow(mid, 2);
        root.Children.Add(mid);

        var resetBtn = new Button
        {
            Content = "重置成就",
            FontSize = 12,
            Padding = new Thickness(12, 5, 12, 5),
            CornerRadius = new CornerRadius(6),
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 10, 0, 0)
        };
        var armTimer = DispatcherQueue.CreateTimer();
        armTimer.Interval = TimeSpan.FromSeconds(3);
        armTimer.Tick += (_, _) =>
        {
            resetBtn.Content = "重置成就";
            resetBtn.Background = null;
            armTimer.Stop();
        };
        resetBtn.Click += (_, _) =>
        {
            if (resetBtn.Content as string != "确认重置？")
            {
                resetBtn.Content = "确认重置？";
                resetBtn.Background = new SolidColorBrush(ColorHelper.FromArgb(80, 200, 80, 80));
                armTimer.Start();
                return;
            }
            armTimer.Stop();
            AchievementService.Instance.Reset();
            BuildContent();
        };
        Grid.SetRow(resetBtn, 3);
        root.Children.Add(resetBtn);

        Content = root;
    }

    private UIElement BuildCanvas(List<AchievementEntry> entries,
        Dictionary<string, AchievementEntry> nodeMap,
        Dictionary<string, List<AchievementEntry>> byParent,
        string rootId, string lang)
    {
        var ys = new Dictionary<string, double>();
        double rows = 0;

        double RowSpan(string id)
        {
            if (!byParent.TryGetValue(id, out var k) || k.Count == 0) return 1;
            double n = 0;
            foreach (var c in k) n += RowSpan(c.Def.Id);
            return n;
        }
        void Place(string id, double row)
        {
            var kids = byParent.TryGetValue(id, out var k) ? k : new List<AchievementEntry>();
            double y;
            if (kids.Count == 0)
            {
                y = row;
                rows = System.Math.Max(rows, row + 1);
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
                    row += RowSpan(c.Def.Id);
                }
                y = (first + last) / 2;
            }
            ys[id] = y;
        }
        Place(rootId, 0);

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
        foreach (var id in ys.Keys) maxDepth = System.Math.Max(maxDepth, Depth(id));
        double canvasW = (maxDepth + 1) * cw;
        double canvasH = System.Math.Max(rows * rh + RowGap, Node + 8);

        var canvas = new Canvas { Width = canvasW, Height = canvasH };

        var doneBrush = new SolidColorBrush(ColorHelper.FromArgb(255, 122, 156, 80));
        var idleBrush = new SolidColorBrush(ColorHelper.FromArgb(255, 58, 58, 68));

        // 连线
        foreach (var e in entries)
        {
            if (!e.Visible) continue;
            var p = e.Def.Parent;
            if (p is null || !ys.ContainsKey(p)) continue;
            var lit = nodeMap[p].State.Done && e.State.Done;
            var brush = lit ? doneBrush : idleBrush;
            double px = depth[p] * cw + Node, py = ys[p] * rh + Node / 2;
            double cx = depth[e.Def.Id] * cw, cy = ys[e.Def.Id] * rh + Node / 2;
            double midX = px + (cx - px) / 2;
            AddLine(canvas, brush, px, py, midX, py);
            if (System.Math.Abs(cy - py) > 0.5) AddLine(canvas, brush, midX, py, midX, cy);
            AddLine(canvas, brush, midX, cy, cx, cy);
        }

        // 节点
        foreach (var e in entries)
        {
            if (!e.Visible) continue;
            var x = depth[e.Def.Id] * cw;
            var y = ys[e.Def.Id] * rh;
            var node = BuildNode(e, lang);
            Canvas.SetLeft(node, x);
            Canvas.SetTop(node, y);
            canvas.Children.Add(node);
        }
        return canvas;
    }

    private static void AddLine(Canvas canvas, Brush brush, double x1, double y1, double x2, double y2)
    {
        var x = System.Math.Min(x1, x2);
        var y = System.Math.Min(y1, y2);
        var w = System.Math.Max(System.Math.Abs(x2 - x1), 2);
        var h = System.Math.Max(System.Math.Abs(y2 - y1), 2);
        var rect = new Microsoft.UI.Xaml.Shapes.Rectangle
        {
            Width = w, Height = h, Fill = brush
        };
        Canvas.SetLeft(rect, x);
        Canvas.SetTop(rect, y - 1);
        canvas.Children.Add(rect);
    }

    private UIElement BuildNode(AchievementEntry e, string lang)
    {
        var d = e.Def;
        var done = e.State.Done;
        var iconId = d.Display?.Icon ?? "";
        var realIcon = AchievementAssets.Icon(iconId);
        var iconBox = new Grid { Width = Node, Height = Node };
        if (realIcon is not null)
        {
            // 图标是 32x32 的预放大件，直接按原尺寸摆进去，别再缩。
            // 缩了像素颗粒就乱了，MC 方块得一块一块的。
            iconBox.Children.Add(new Image
            {
                Source = realIcon, Width = 32, Height = 32,
                Stretch = Stretch.Uniform,
                Opacity = done ? 1.0 : 0.35
            });
        }
        else
        {
            var glyph = iconId switch
            {
                "lock" or "unlock" => "\uE72E",
                "drive" => "\uE7C9",
                "vault" => "\uE1F6",
                _ => "\uE734"
            };
            iconBox.Children.Add(new FontIcon
            {
                Glyph = glyph, FontSize = 20,
                Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 104, 168, 200))
            });
        }

        var borderColor = done
            ? (d.Display?.Frame) switch
            {
                "goal" => ColorHelper.FromArgb(255, 224, 200, 120),
                "challenge" => ColorHelper.FromArgb(255, 208, 128, 224),
                _ => ColorHelper.FromArgb(255, 200, 200, 200)
            }
            : ColorHelper.FromArgb(255, 58, 58, 68);
        var bg = done ? ColorHelper.FromArgb(42, 224, 200, 120) : ColorHelper.FromArgb(220, 18, 20, 24);

        var box = new Border
        {
            Width = Node, Height = Node,
            CornerRadius = new CornerRadius(4),
            BorderBrush = new SolidColorBrush(borderColor),
            BorderThickness = new Thickness(2),
            Background = new SolidColorBrush(bg),
            Child = iconBox
        };
        box.PointerReleased += (_, _) =>
        {
            ShowDetail(d.Display?.Title.Of(lang) ?? d.Id,
                d.Display?.Description.Of(lang) ?? "",
                done ? "已完成" : "未完成");
        };
        return box;
    }

    private void ShowDetail(string title, string desc, string status)
    {
        _detailTitle.Text = title;
        _detailDesc.Text = desc;
        _detailStatus.Text = status;
    }
}
