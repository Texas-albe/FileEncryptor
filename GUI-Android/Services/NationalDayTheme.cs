using System.Globalization;

namespace FileEncryptorMobile.Services;

// 国庆节配色。
// 桌面端（Qt / WinUI）国庆周整身换红，移动端不这么干：
// 手机屏幕小，一大片红铺上去晃眼，还费电。
// 所以这边只在"强调元素"上用红 —— 成就卡、提示条、强调按钮。
// 大面积还是走中性色，跟平常一模一样。
// 为什么不用 AppThemeBinding 做整套切换：
// 那玩意儿编译期就把 StaticResource 解析掉了，运行时换资源字典它不认。
// 真想整套换色，得把所有样式的引用改成 DynamicResource 再手动刷一遍，
// 动静太大不值当。强调元素本来就是代码建的，直接取这里的颜色最省事。
public static class NationalDayTheme
{
    // 中国国旗红
    public static Color ChinaRed => Color.FromArgb("#DE2910");

    // 是不是国庆窗口。10月1日到10月7日算。
    public static bool IsActive(DateTime? when = null)
    {
        var d = when ?? DateTime.Today;
        return d.Month == 10 && d.Day >= 1 && d.Day <= 7;
    }

    // 祖国年龄
    public static int MotherlandAge(DateTime? when = null)
        => (when ?? DateTime.Today).Year - 1949;

    // 强调色。节日是红，平时是品牌紫蓝。
    public static Color Accent => IsActive() ? ChinaRed : Color.FromArgb("#6E93DE");

    // 强调色上的文字色。节日红够深，白字扛得住。
    public static Color OnAccent => Colors.White;

    // 成就提示卡那条色条。平时跟品牌色一致，节日变红。
    public static Color AccentBar => IsActive() ? ChinaRed : Color.FromArgb("#6E93DE");

    // 节日祝福语
    public static string BirthdayMessage(DateTime? when = null)
        => string.Format(L10n.T("祝祖国{0}岁生日快乐！永远繁荣昌盛！"), MotherlandAge(when));

    // 跨零点换日：判定结果会变，得让界面重新取一遍颜色。
    // 返回 true 表示需要刷新。
    public static bool ShouldRefresh(DateTime lastCheck)
    {
        var now = DateTime.Now;
        if (now.Date != lastCheck.Date) return true;
        return IsActive(lastCheck) != IsActive(now);
    }
}
