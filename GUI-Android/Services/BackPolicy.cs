// 返回键统一策略
// 规则
// 进度浮层          → 关闭
// 鸣谢模态页        → 关闭
// 被 push 的页      → 关掉自己
// 加密库子目录      → 返回上一层
// 加密库根          → 锁定加密库
// 主页              → 交回系统
using FileEncryptorMobile.Services;

namespace FileEncryptorMobile;

public static class BackPolicy
{
    public static bool Handle()
    {
        var shell = Shell.Current;
        if (shell is null) return false;
        var page = shell.CurrentPage;

        if (ProgressPage.IsShowing) { ProgressPage.Hide(); return true; }
        if (CryptoPage.HandleBack()) return true;
        if (shell.Navigation.ModalStack.LastOrDefault() is TutorialPage)
        { _ = shell.Navigation.PopModalAsync(); return true; }
        if (page is CreditsPage) { _ = page.Navigation.PopModalAsync(); return true; }

        var vvTop = page as VideoViewerPage ??
                    (page.Navigation.NavigationStack.Count > 1
                        ? page.Navigation.NavigationStack[^1] as VideoViewerPage
                        : null);
        if (vvTop is not null)
        {
            _ = vvTop.ExitWithUiAsync();
            return true;
        }

        // 导航栈顶确
        // 用 NavigationStack.Count>
        // 关闭走 ExitWithUiAsync：页面
        var ivTop = page as ImageViewerPage ??
                    (page.Navigation.NavigationStack.Count > 1
                        ? page.Navigation.NavigationStack[^1] as ImageViewerPage
                        : null);
        if (ivTop is not null)
        {
            if (ivTop.IsZoomed()) { ivTop.ResetZoomForBack(); return true; }
            _ = ivTop.ExitWithUiAsync();
            return true;
        }

        // 文本编辑器：有未保存的修改先问一句，别把改动丢了
        var edTop = page as TextEditorPage ??
                    (page.Navigation.NavigationStack.Count > 1
                        ? page.Navigation.NavigationStack[^1] as TextEditorPage
                        : null);
        if (edTop is not null)
        {
            _ = edTop.LeaveAsync();
            return true;
        }

        // 文本/Hex 预览页，压栈时取栈顶那个
        var pvTop = page as PreviewPage ??
                    (page.Navigation.NavigationStack.Count > 1
                        ? page.Navigation.NavigationStack[^1] as PreviewPage
                        : null);

        if (pvTop is not null)
        {
            _ = pvTop.Navigation.PopAsync();
            return true;
        }

        if (page is not null && page.Navigation.NavigationStack.Count > 1)
        {
            _ = page.Navigation.PopAsync();
            return true;
        }

        // 加密库
        if (page is VaultPage vault)
        {
            if (vault.HandleBackInVault()) return true;
            // 已在库根
            if (vault.IsBrowsing) { vault.LockVault(); return true; }
        }

        if (!IsHomeVisible(shell))
        {
            GoHome(shell);
            return true;
        }

        // 已在主页
        return false;
    }

    // 切 Tab
    public static void GoTab(Shell shell, string route)
    {
        if (shell is null) return;
        try { _ = shell.GoToAsync($"//{route}", true); return; }   // animate=true
        catch { /* 路由不可用：走枚举 */ }
        foreach (var si in shell.Items)
            foreach (var sc in si.Items)
                if (sc.Route == route || sc.CurrentItem?.Route == route)
                {
                    shell.CurrentItem = si;
                    si.CurrentItem = sc;
                    return;
                }
    }

    public static void GoHome(Shell shell) => GoTab(shell, nameof(HomePage));

    public static bool IsHomeVisible(Shell shell)
    {
        var section = shell.CurrentItem?.CurrentItem;
        if (section is not null)
        {
            if (string.Equals(section.CurrentItem?.Route, nameof(HomePage), StringComparison.Ordinal))
                return true;
        }
        return shell.CurrentPage is HomePage;
    }
}
