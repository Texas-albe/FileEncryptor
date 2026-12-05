using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Windows.Media.Core;
using Windows.Media.Playback;
using FileEncryptor.Achievements;

namespace FileEncryptorGUI.Services;

public static class MusicPlayerHost
{
    private static readonly string[] AudioExts =
        { ".mp3", ".m4a", ".aac", ".flac", ".ogg", ".opus", ".wav" };

    private static readonly List<string> s_paths = new();
    private static readonly List<string> s_titles = new();
    private static MediaPlayer? s_player;
    private static bool s_started;
    private static int s_index;
    private static int _seekLock;
    // 拖过就这轮不算
    private static bool s_seekedThisTrack;

    public const int ModeSingle = 0;
    public const int ModeShuffle = 1;

    public static event Action? Changed;

    public static bool HasTracks => s_paths.Count > 0;
    public static bool Failed { get; private set; }

    public static int Mode { get; private set; } = ModeSingle;

    public static string Title =>
        s_paths.Count > 0 && s_index < s_titles.Count ? s_titles[s_index] : "";

    public static TimeSpan Position =>
        s_player?.PlaybackSession.Position ?? TimeSpan.Zero;

    public static TimeSpan Duration =>
        s_player?.PlaybackSession.NaturalDuration ?? TimeSpan.Zero;

    public static bool IsPlaying =>
        s_player?.PlaybackSession.PlaybackState == MediaPlaybackState.Playing;

    public static bool WantsPlayback =>
        s_player is not null &&
        s_player.PlaybackSession.PlaybackState is MediaPlaybackState.Playing
            or MediaPlaybackState.Buffering or MediaPlaybackState.Opening;

    public static void EnsureInitialized()
    {
        if (s_started) return;
        s_started = true;
        try
        {
            string dir = Path.Combine(AppContext.BaseDirectory, "Musics");
            if (Directory.Exists(dir))
            {
                foreach (var f in Directory.EnumerateFiles(dir)
                         .OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
                {
                    if (AudioExts.Contains(Path.GetExtension(f).ToLowerInvariant()))
                    {
                        s_paths.Add(f);
                        s_titles.Add(Path.GetFileNameWithoutExtension(f));
                    }
                }
            }
            if (s_paths.Count == 0) { Changed?.Invoke(); return; }

            s_player = new MediaPlayer();
            s_player.MediaEnded += OnMediaEnded;
            s_player.PlaybackSession.PlaybackStateChanged += OnStateChanged;
        }
        catch { Failed = true; }
        Changed?.Invoke();
    }

    private static void FirePlay()
    {
        try { AchievementService.Instance.Observe(AdvEvents.MusicPlay); }
        catch { }
    }

    private static void FireComplete()
    {
        try { AchievementService.Instance.Observe(AdvEvents.MusicComplete); }
        catch { }
    }

    private static void OnStateChanged(MediaPlaybackSession sender, object args)
    {
        if (sender.PlaybackState == MediaPlaybackState.Playing)
            FirePlay();
        Changed?.Invoke();
    }

    private static void OnMediaEnded(MediaPlayer sender, object args)
    {
        try
        {
            if (!s_seekedThisTrack) FireComplete();
            HandleTrackEnded(s_index);
        }
        catch { }
        Changed?.Invoke();
    }

    // 播完按模式接力
    private static void HandleTrackEnded(int endedIndex)
    {
        // 接力就是新一轮
        s_seekedThisTrack = false;
        var player = s_player;
        if (player is null || s_paths.Count == 0) return;
        switch (Mode)
        {
            case ModeSingle:
                player.PlaybackSession.Position = TimeSpan.Zero;
                player.Play();
                break;
            default:
                SetSource(PickRandom(endedIndex));
                player.Play();
                break;
        }
    }

    // 换源即换曲
    private static void SetSource(int idx)
    {
        s_seekedThisTrack = false;
        var player = s_player;
        if (player is null || s_paths.Count == 0) return;
        s_index = ((idx % s_paths.Count) + s_paths.Count) % s_paths.Count;
        try
        {
            player.Source = MediaSource.CreateFromUri(new Uri(s_paths[s_index]));
        }
        catch { }
        Changed?.Invoke();
    }

    private static int PickRandom(int exclude)
    {
        int count = s_paths.Count;
        if (count <= 1) return 0;
        int n;
        do { n = Random.Shared.Next(count); } while (n == exclude);
        return n;
    }

    public static void TogglePlayPause()
    {
        EnsureInitialized();
        var player = s_player;
        if (player is null || s_paths.Count == 0) return;
        try
        {
            if (WantsPlayback)
            {
                player.Pause();
            }
            else
            {
                var ss = player.PlaybackSession;
                if (ss.Position >= ss.NaturalDuration && ss.NaturalDuration > TimeSpan.Zero)
                {
                    // 播完重来
                    SetSource(s_index);
                }
                if (ss.Position == TimeSpan.Zero && ss.PlaybackState == MediaPlaybackState.None)
                {
                    // 首次开曲
                    SetSource(s_index);
                }
                player.Play();
                _ = CheckPlayAchievement();
            }
        }
        catch { }
        Changed?.Invoke();
    }

    private static async Task CheckPlayAchievement()
    {
        try
        {
            await Task.Delay(200);
            if (s_player?.PlaybackSession.PlaybackState == MediaPlaybackState.Playing)
                FirePlay();
        }
        catch { }
    }

    public static void PlayNext()
    {
        var player = s_player;
        if (player is null || s_paths.Count == 0) return;
        try
        {
            int next = Mode == ModeShuffle && s_paths.Count > 1
                ? PickRandom(s_index)
                : (s_index + 1) % s_paths.Count;
            SetSource(next);
            player.Play();
        }
        catch { }
        Changed?.Invoke();
    }

    public static void CycleMode()
    {
        Mode = Mode == ModeSingle ? ModeShuffle : ModeSingle;
        Changed?.Invoke();
    }

    public static void SeekTo(TimeSpan pos)
    {
        // 手动拖过 本轮不作数
        s_seekedThisTrack = true;
        // 拖动节流
        if (Interlocked.Exchange(ref _seekLock, 1) != 0) return;
        try
        {
            if (s_player?.PlaybackSession is { } ss && pos <= ss.NaturalDuration)
                ss.Position = pos;
        }
        catch { }
        Interlocked.Exchange(ref _seekLock, 0);
    }

    public static string ModeLabel()
    {
        return Mode == ModeSingle ? "单曲循环" : "随机播放";
    }
}
