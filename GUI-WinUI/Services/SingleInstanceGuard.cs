using System;
using System.Threading;
using System.Threading.Tasks;

namespace FileEncryptorGUI.Services;

// 单实例守卫
internal static class SingleInstanceGuard
{
    private const string MutexName = "Local\\FileEncryptorGUI.SingleInstance";
    private const string ActivateEventName = "Local\\FileEncryptorGUI.Activate";

    private static Mutex? _mutex;

    public static bool TryAcquire()
    {
        _mutex = new Mutex(true, MutexName, out var createdNew);
        return createdNew;
    }

    public static void SignalExisting()
    {
        try
        {
            using var ev = EventWaitHandle.OpenExisting(ActivateEventName);
            ev.Set();
        }
        catch { }
        try { _mutex?.ReleaseMutex(); } catch { }
    }

    public static void Watch(Action onActivate)
    {
        Task.Run(() =>
        {
            try
            {
                using var ev = new EventWaitHandle(false, EventResetMode.AutoReset, ActivateEventName);
                while (ev.WaitOne())
                    onActivate();
            }
            catch { }
        });
    }
}
