using System;
using System.IO;

namespace FileEncryptorGUI.Services;

// 只记标签数字 别他妈记密码
public static class RuntimeLog
{
    private static readonly object s_lock = new();
    private static readonly string Dir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FileEncryptor", "GUI");
    private static readonly string LogPath = Path.Combine(Dir, "runtime.log");
    private const long MaxBytes = 1L << 20;

    public static void Write(string tag, string detail = "")
    {
        try
        {
            lock (s_lock)
            {
                Directory.CreateDirectory(Dir);
                if (File.Exists(LogPath) && new FileInfo(LogPath).Length > MaxBytes)
                    File.Move(LogPath, LogPath + ".1", true);
                File.AppendAllText(LogPath,
                    DateTime.Now.ToString("HH:mm:ss") + " " + tag +
                    (string.IsNullOrEmpty(detail) ? "" : " " + detail) + "\n");
            }
        }
        catch { }
    }
}
