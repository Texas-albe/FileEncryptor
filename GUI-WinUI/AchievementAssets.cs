using System;
using System.IO;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Media.Core;
using Windows.Media.Playback;

namespace FileEncryptorGUI;

internal static class AchievementAssets
{
    private static MediaPlayer? _sfx;

    public static BitmapImage? Icon(string? id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        // 图标是 MC 像素画，源图 16x16。放大只能整数倍最近邻，
        // 插值会把像素颗粒抹平，看着像马赛克贴纸不像游戏里的方块物品。
        // 所以放大档是预先生成的，取的时候直接挑对应的那张，别在运行时缩放。
        var dirs = new[] { "icons@32", "icons" };
        foreach (var dir in dirs)
        {
            try
            {
                var path = Path.Combine(AppContext.BaseDirectory, "achievements", "assets", dir, id + ".png");
                if (!File.Exists(path)) continue;
                var img = new BitmapImage();
                img.UriSource = new Uri(path, UriKind.Absolute);
                return img;
            }
            catch { /* 换下一档试试 */ }
        }
        return null;
    }

    public static void PlayUnlock()
    {
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "achievements", "assets", "sfx", "pling.wav");
            if (!File.Exists(path)) return;
            _sfx ??= new MediaPlayer();
            _sfx.Source = MediaSource.CreateFromUri(new Uri(path, UriKind.Absolute));
            _sfx.Volume = 0.35;
            _sfx.Play();
        }
        catch { /* 音效挂了不影响成就 */ }
    }
}
