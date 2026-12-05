// 直接调 DWM 设窗口背景材质。托管那套 Window.SystemBackdrop 在这版 SDK 上走 composition，
// 设完 DWM 侧读回来还是 NONE，等于没生效，只能硬设属性
using System;
using System.Runtime.InteropServices;

namespace FileEncryptorGUI.Services;

internal static class DwmBackdrop
{
    // DWMWA_SYSTEMBACKDROP_TYPE = 38；DWMSBT_NONE = 1 关材质，MAINWINDOW = 2 是 Mica，TRANSIENTWINDOW = 3 是 Acrylic
    private const int AttrSystemBackdropType = 38;

    private const int BackdropNone = 1;
    private const int BackdropMica = 2;
    private const int BackdropAcrylic = 3;

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(
        IntPtr hwnd, int attr, ref int value, int size);

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmGetWindowAttribute(
        IntPtr hwnd, int attr, out int value, int size);

    public static int Query(IntPtr hwnd)
    {
        int v = 0;
        int hr = DwmGetWindowAttribute(hwnd, AttrSystemBackdropType, out v, sizeof(int));
        return hr == 0 ? v : -1;
    }

    private static int Set(IntPtr hwnd, int kind)
    {
        int v = kind;
        return DwmSetWindowAttribute(hwnd, AttrSystemBackdropType, ref v, sizeof(int));
    }

    // 返回 DWM 的 HRESULT，0 表示成功
    public static int SetMica(IntPtr hwnd) => Set(hwnd, BackdropMica);

    public static int SetAcrylic(IntPtr hwnd) => Set(hwnd, BackdropAcrylic);

    public static int SetNone(IntPtr hwnd) => Set(hwnd, BackdropNone);
}
