using Microsoft.Maui.Storage;

namespace FileEncryptorMobile.Services;

public static class AchievementAssets
{
    private const string IconPrefix = "achievements/assets/icons/";
    private const string SfxPath = "achievements/assets/sfx/pling.ogg";

    // 图标流 找不到返回 null 让调用方回退字形
    public static ImageSource? Icon(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        // 图标是 MC 像素画，源图 16x16。放大只能整数倍最近邻，
        // 插值会把像素颗粒抹平，看着像马赛克贴纸不像游戏里的方块物品。
        // 所以放大档是预先生成的，取的时候直接挑对应的那张，别在运行时缩放。
        foreach (var dir in new[] { "achievements/assets/icons@32/", IconPrefix })
        {
            try
            {
                var path = dir + id + ".png";
                if (!FileSystem.Current.AppPackageFileExistsAsync(path).GetAwaiter().GetResult())
                    continue;
                using var s = FileSystem.Current.OpenAppPackageFileAsync(path).GetAwaiter().GetResult();
                using var ms = new MemoryStream();
                s.CopyTo(ms);
                return ImageSource.FromStream(() => new MemoryStream(ms.ToArray()));
            }
            catch { /* 换下一档试试 */ }
        }
        return null;
    }

    public static void PlayUnlock()
    {
        try
        {
#if ANDROID
            var afd = Android.App.Application.Context.Assets?.OpenFd(SfxPath);
            if (afd is null) return;
            var mp = new Android.Media.MediaPlayer();
            mp.SetDataSource(afd.FileDescriptor, afd.StartOffset, afd.Length);
            afd.Dispose();
            mp.SetVolume(0.35f, 0.35f);
            mp.Prepare();
            mp.SetOnCompletionListener(new SfxDone(mp));
            mp.Start();
#endif
        }
        catch (Exception ex) { MainApplication.LogCaught("ach-sfx", ex); }
    }

#if ANDROID
    // 播完自己释放 别他妈漏
    private sealed class SfxDone : Java.Lang.Object, Android.Media.MediaPlayer.IOnCompletionListener
    {
        private readonly Android.Media.MediaPlayer _mp;
        public SfxDone(Android.Media.MediaPlayer mp) { _mp = mp; }
        public void OnCompletion(Android.Media.MediaPlayer? mp)
        {
            try { _mp.Release(); } catch { }
        }
    }
#endif
}
