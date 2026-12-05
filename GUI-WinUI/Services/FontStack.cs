using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace FileEncryptorGUI.Services;

// 字体栈。WinUI 的 FontFamily 能吃逗号分隔的回退列表
// 不写死的话中文由系统挑，挑到哪个全看机器，三端观感对不上
internal static class FontStack
{
    public static readonly FontFamily Ui = new(
        "Segoe UI Variable Text, Segoe UI, Microsoft YaHei UI, Microsoft YaHei, Segoe UI Emoji");

    // 等宽：终端、日志、预览。中文必须落到 YaHei Mono，比例字体列会歪
    public static readonly FontFamily Mono = new(
        "Consolas, Cascadia Mono, Microsoft YaHei Mono, monospace");

    // 全树刷一遍。自己指定过字体的别动，终端那些等宽的得留着
    public static void ApplyToTree(DependencyObject root)
    {
        int n = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < n; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is FrameworkElement fe) ApplyOne(fe);
            ApplyToTree(child);
        }
    }

    static void ApplyOne(FrameworkElement fe)
    {
        switch (fe)
        {
            case TextBlock tb:
                if (tb.ReadLocalValue(TextBlock.FontFamilyProperty) == null) tb.FontFamily = Ui;
                break;
            case RichTextBlock rtb:
                if (rtb.ReadLocalValue(RichTextBlock.FontFamilyProperty) == null) rtb.FontFamily = Ui;
                break;
            case TextBox tbox:
                if (tbox.ReadLocalValue(TextBox.FontFamilyProperty) == null) tbox.FontFamily = Ui;
                break;
            case PasswordBox pbox:
                if (pbox.ReadLocalValue(PasswordBox.FontFamilyProperty) == null) pbox.FontFamily = Ui;
                break;
        }
    }
}
