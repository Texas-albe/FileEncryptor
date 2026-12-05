namespace FileEncryptorGUI.Services;

// CLI 退出码翻译成人话
// 0 成功 / 1 一般失败 / 2 参数用法错 / 3 口令密钥不对 / 4 读写失败 / 5 部分成功 / 6 用户中止
// 跟 CLI 的 --help 里那张表一一对应
public static class ExitCodeText
{
    public static string Describe(int code)
    {
        return code switch
        {
            0 => L10n.T("成功。"),
            2 => L10n.F("参数或用法有误（退出码 {0}）。", code),
            3 => L10n.F("口令或密钥不对（退出码 {0}），密文也可能被改过。", code),
            4 => L10n.F("文件读写失败（退出码 {0}），查一下路径、权限和磁盘空间。", code),
            5 => L10n.F("部分成功（退出码 {0}），有一部分文件没处理成。", code),
            6 => L10n.F("操作被中止（退出码 {0}）。", code),
            _ => L10n.F("失败（退出码 {0}）。", code),
        };
    }

    // 部分成功不算彻底失败
    public static bool IsPartial(int code) => code == 5;
}
