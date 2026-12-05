using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using FileEncryptorGUI.Services;
using System;

namespace FileEncryptorGUI;

public sealed partial class SettingsTabView : UserControl
{
    // 同步期间屏蔽事件，免得回弹
    private bool _syncing;

    private MainWindow? Host => MainWindow.Instance;

    public SettingsTabView()
    {
        // 初始化期间滑块可能触发 ValueChanged，先挡住，免得把存好的浓度覆盖成默认值
        _syncing = true;
        InitializeComponent();
        BgImageEdit.Text = App.Settings.Current.CustomBackgroundPath ?? "";
        SyncTheme(App.Settings.Current.Theme);
        SyncBgMode(App.Settings.Current.BackgroundMode);
        SyncBgTint(App.Settings.Current.MaterialTint);
        SyncLang(L10n.Current);
        _syncing = false;
    }

    // 材质浓度：0 = 不加盖，材质原样；90 = 盖到九成
    public void SyncBgTint(int level)
    {
        _syncing = true;
        // 值一样就别回写。拖动中回写 Value 会让 Slider 重新锚到指针位置，滑块越拖越飞
        if (Math.Abs(BgTintSlider.Value - level) > 0.5)
            BgTintSlider.Value = Math.Clamp(level, 0, 90);
        BgTintValue.Text = TintText(level);
        _syncing = false;
    }

    // 材质名固定英文。界面翻译只认词条表里的中文键，
    // 这几个词不在表里，但换成代码赋值更保险，省得以后有人加词条把名字改了
    static readonly string[] MaterialNames = { "Acrylic", "Mica", "Solid" };

    static string TintText(int level) => level + "%";

    // 背景材质：Acrylic / Mica / Solid
    public void SyncBgMode(Services.BackgroundMode mode)
    {
        _syncing = true;
        // FullAcrylic 是旧值，早已统一走系统亚克力，这里一并算亚克力
        BgAcrylicRb.IsChecked = mode is Services.BackgroundMode.FullAcrylic or Services.BackgroundMode.SystemAcrylic;
        BgMicaRb.IsChecked = mode == Services.BackgroundMode.Mica;
        BgFlatRb.IsChecked = mode == Services.BackgroundMode.Flat;
        BgAcrylicRb.Content = MaterialNames[0];
        BgMicaRb.Content = MaterialNames[1];
        BgFlatRb.Content = MaterialNames[2];
        // Solid 档也有色调层可调（纯色底本身的浓淡），不禁用滑块
        _syncing = false;
    }

    public void SyncTheme(Services.AppTheme theme)
    {
        _syncing = true;
        ThemeLightRb.IsChecked = theme == Services.AppTheme.Light;
        ThemeDarkRb.IsChecked = theme == Services.AppTheme.Dark;
        ThemeSystemRb.IsChecked = theme == Services.AppTheme.System;
        _syncing = false;
    }

    public void SyncLang(string lang)
    {
        _syncing = true;
        LangZhRb.IsChecked = lang == L10n.Zh;
        LangEnRb.IsChecked = lang == L10n.En;
        LangRuRb.IsChecked = lang == L10n.Ru;
        _syncing = false;
    }

    private void OnThemeLight(object sender, RoutedEventArgs e) { if (!_syncing) Host?.OnThemeLight(sender, e); }
    private void OnThemeDark(object sender, RoutedEventArgs e) { if (!_syncing) Host?.OnThemeDark(sender, e); }
    private void OnThemeSystem(object sender, RoutedEventArgs e) { if (!_syncing) Host?.OnThemeSystem(sender, e); }
    private void OnLangZh(object sender, RoutedEventArgs e) { if (!_syncing) Host?.OnLangZh(sender, e); }
    private void OnLangEn(object sender, RoutedEventArgs e) { if (!_syncing) Host?.OnLangEn(sender, e); }
    private void OnLangRu(object sender, RoutedEventArgs e) { if (!_syncing) Host?.OnLangRu(sender, e); }

    private void OnBgAcrylic(object sender, RoutedEventArgs e) { if (!_syncing) Host?.ApplyBackgroundMode(Services.BackgroundMode.SystemAcrylic); }
    private void OnBgMica(object sender, RoutedEventArgs e) { if (!_syncing) Host?.ApplyBackgroundMode(Services.BackgroundMode.Mica); }
    private void OnBgFlat(object sender, RoutedEventArgs e) { if (!_syncing) Host?.ApplyBackgroundMode(Services.BackgroundMode.Flat); }

    private void OnBgTintChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        if (_syncing) return;
        int level = (int)Math.Round(e.NewValue);
        BgTintValue.Text = TintText(level);
        // 只往上报，绝不把值写回滑块。拖动过程中回写会让 Slider 重新锚到指针位置，
        // 滑块越拖越飞，最后顶死在上限
        Host?.ApplyMaterialTint(level, persist: false);
    }

    // 松手才落盘。拖动过程中每格都写一次文件会明显卡手
    private void OnBgTintReleased(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
    {
        if (_syncing) return;
        Host?.ApplyMaterialTint((int)Math.Round(BgTintSlider.Value), persist: true);
    }

    private async void OnBrowseBackground(object sender, RoutedEventArgs e)
    {
        var host = Host;
        if (host == null) return;
        var path = await host.PickBackgroundImageAsync();
        if (path != null) BgImageEdit.Text = path;
    }

    private void OnClearBackground(object sender, RoutedEventArgs e)
    {
        BgImageEdit.Text = "";
        Host?.ApplyCustomBackground(null);
    }

    private void OnApplyBackground(object sender, RoutedEventArgs e)
    {
        Host?.ApplyCustomBackground(BgImageEdit.Text);
    }

    private void OnRetryCliDetection(object sender, RoutedEventArgs e) => Host?.OnRetryCliDetection(sender, e);
    private void OnEditConfig(object sender, RoutedEventArgs e) => Host?.OnEditConfig(sender, e);
    private void OnOpenAchievementsPanel(object sender, RoutedEventArgs e) => Host?.OnOpenAchievements(sender, e);
    private void OnCheckForUpdate(object sender, RoutedEventArgs e) => Host?.OnCheckForUpdate(sender, e);
    private void OnCredits(object sender, RoutedEventArgs e) => Host?.OnCredits(sender, e);
    private void OnReadme(object sender, RoutedEventArgs e) => Host?.OnReadme(sender, e);
    private void OnAuditVerify(object sender, RoutedEventArgs e) => Host?.OnAuditVerify(sender, e);
    private void OnOpenTutorial(object sender, RoutedEventArgs e) => Host?.OnOpenTutorial(sender, e);
}
