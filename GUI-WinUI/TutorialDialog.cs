using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using FileEncryptorGUI.Services;
using System.Threading.Tasks;

namespace FileEncryptorGUI;

public sealed class TutorialDialog : ContentDialog
{
    private static readonly (string Title, string Body)[] Pages =
    {
        ("欢迎", "加解密都在本机完成，密钥不会离开设备。\n口令一旦遗失无法找回，请提前保存。\n本教程可在设置页的「新手教程...」再次打开。"),
        ("第一步：加文件", "将要处理的文件或目录加入列表。\n选择「加密」或「解密」，再点击「运行」。\n批量处理与预览在同一行。"),
        ("口令与密钥", "密钥可以由口令派生，也可以使用现成的密钥文件。\n勾选 PQC 即启用后量子混合封装。\n恢复因子请离线保存，遗失后文件将无法解密。"),
        ("加密库", "加密库可以挂载为虚拟磁盘。\n在标签栏「+」菜单的「加密盘管理」里初始化、挂载并解锁。\n删除的文件会先进回收站，不会直接抹掉。"),
        ("安全习惯", "离开前锁定加密库，空闲时也会自动锁定。\n「校验审计...」可以查看日志是否被改动。\n成就记录可在设置中随时查看。"),
    };

    private int _page;
    private readonly TextBlock _heading = new();
    private readonly TextBlock _body = new();
    private readonly TextBlock _counter = new();

    public TutorialDialog()
    {
        Title = L10n.T("新手教程");
        this.SetValue(RequestedThemeProperty, App.Settings.Current.Theme switch
        {
            Services.AppTheme.Light => ElementTheme.Light,
            Services.AppTheme.Dark => ElementTheme.Dark,
            _ => ElementTheme.Default
        });

        var root = new StackPanel { Spacing = 12, Width = 440 };
        _heading.FontSize = 20;
        _heading.FontWeight = Microsoft.UI.Text.FontWeights.SemiBold;
        _body.TextWrapping = TextWrapping.Wrap;
        _body.FontSize = 14;
        _body.LineHeight = 24;
        _counter.FontSize = 12;
        _counter.Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(
            ColorHelper.FromArgb(255, 150, 150, 150));
        root.Children.Add(_heading);
        root.Children.Add(_body);
        root.Children.Add(_counter);
        Content = root;

        PrimaryButtonClick += OnPrimary;
        SecondaryButtonClick += OnSecondary;
        Render();
    }

    private void Render()
    {
        var p = Pages[_page];
        _heading.Text = L10n.T(p.Title);
        _body.Text = L10n.T(p.Body);
        _counter.Text = L10n.F("第 {0} / {1} 页", _page + 1, Pages.Length);
        CloseButtonText = _page == Pages.Length - 1 ? null : L10n.T("跳过");
        PrimaryButtonText = _page == 0 ? null : L10n.T("上一页");
        SecondaryButtonText = _page == Pages.Length - 1
            ? L10n.T("开始使用") : L10n.T("下一页");
    }

    private void OnPrimary(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        if (_page == 0) return;
        args.Cancel = true;
        _page--;
        Render();
    }

    private void OnSecondary(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        if (_page >= Pages.Length - 1) return;
        args.Cancel = true;
        _page++;
        Render();
    }

    public static async Task ShowAsync(XamlRoot root)
    {
        var dlg = new TutorialDialog { XamlRoot = root };
        await dlg.ShowAsync();
    }
}
