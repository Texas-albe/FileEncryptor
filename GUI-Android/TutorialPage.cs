// 新手向导 五页 Modal
using FileEncryptorMobile.Services;

namespace FileEncryptorMobile;

public partial class TutorialPage : ContentPage
{
    private static readonly (string Title, string Body)[] Pages =
    {
        ("欢迎", "加解密都在本机完成，密钥不会离开设备。\n口令一旦遗失无法找回，请提前保存。\n本教程可从「设置 → 新手教程」再次打开。"),
        ("第一步：加文件", "将要处理的文件或目录加入列表。\n选择「加密」或「解密」，再点击「开始」。\n长按文件可批量处理或预览。"),
        ("口令与密钥", "密钥可以由口令派生，也可以使用现成的密钥文件。\n勾选 PQC 即启用后量子混合封装。\n恢复因子请离线保存，遗失后文件将无法解密。"),
        ("加密库", "加密库解锁后就是一个普通文件夹。\n在「加密库」页中初始化、解锁并放入文件。\n切到后台会自动锁定。"),
        ("安全习惯", "离开前锁定加密库，空闲时也会自动锁定。\n设置里可以开启应用锁、禁止截屏。\n成就记录可在设置中随时查看。"),
    };

    private int _index;

    public TutorialPage()
    {
        InitializeComponent();
        Render();
        DialogPageChrome.ApplyScrimOnly(this);
    }

    private void Render()
    {
        var p = Pages[_index];
        LblHeading.Text = L10n.T(p.Title);
        LblBody.Text = L10n.T(p.Body);
        LblCounter.Text = L10n.F("第 {0} / {1} 页", _index + 1, Pages.Length);
        BtnPrev.IsVisible = _index > 0;
        BtnSkip.IsVisible = _index < Pages.Length - 1;
        BtnNext.Text = L10n.T(_index == Pages.Length - 1
            ? "开始使用" : "下一页");
        RenderDots();
    }

    private void RenderDots()
    {
        PageDots.Clear();
        var res = Application.Current?.Resources;
        var dark = Application.Current?.RequestedTheme == AppTheme.Dark;
        for (int i = 0; i < Pages.Length; i++)
        {
            bool cur = i == _index;
            var dot = new BoxView { WidthRequest = 8, HeightRequest = 8, CornerRadius = 4 };
            dot.Color = cur
                ? (Color)(res?.TryGetValue(dark ? "PrimaryDark" : "Primary", out var pc) == true ? pc : Colors.SteelBlue)
                : (Color)(res?.TryGetValue(dark ? "StrokeDark" : "StrokeLight", out var sc) == true ? sc : Colors.Gray);
            PageDots.Add(dot);
        }
    }

    private void OnPrev(object? sender, EventArgs e)
    {
        if (_index == 0) return;
        _index--;
        Render();
    }

    private async void OnNext(object? sender, EventArgs e)
    {
        if (_index < Pages.Length - 1)
        {
            _index++;
            Render();
            return;
        }
        await CloseAsync();
    }

    private async void OnSkip(object? sender, EventArgs e) => await CloseAsync();

    private async Task CloseAsync()
    {
        Preferences.Default.Set("tutorial_done_v1", true);
        await Navigation.PopModalAsync();
    }
}
