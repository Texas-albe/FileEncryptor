// 页面出现
// Shell 的 GoToAsync
// 延后一帧
using System.Runtime.CompilerServices;

namespace FileEncryptorMobile.Services;

public static class UiFx
{
    private sealed class FxState
    {
        public int Gen;
        public bool Busy;
    }

    private static readonly ConditionalWeakTable<VisualElement, FxState> s_states = new();

    private static FxState StateOf(VisualElement v)
        => s_states.GetValue(v, static _ => new FxState());

    public static bool IsBusy(VisualElement v)
        => s_states.TryGetValue(v, out var st) && st.Busy;

    // 页面出现：淡入 + 上移。
    // 用一个 Animation 统一驱动 opacity 与 translation，而不是 FadeTo/TranslateTo
    // 并行 —— 后者各自起自己的计时器，同一元素上并发会互相抢帧，表现为卡顿或跳。
    public static async void AppearFade(ContentPage page, float dy = 22, uint ms = 340)
    {
        VisualElement? c = null;
        try
        {
            if (page.Content is not VisualElement ce) return;
            c = ce;
            c.CancelAnimations();
            // 从 0.35 起而不是 0：等 handler 的那几帧里全透明的页面看着像闪屏
            c.Opacity = 0.35;
            c.TranslationY = dy;
            // push 页 OnAppearing 早于
            // 期间内容不可见
            for (int i = 0; i < 5 && c.Handler is null; i++)
                await Task.Delay(16);
            if (c.Handler is null) { c.Opacity = 1; c.TranslationY = 0; return; }
            await RunTogether(c, ms, dy, 0.0, 1.0);
        }
        catch { }
        finally
        {
            // 动画
            try
            {
                if (c is not null)
                {
                    c.CancelAnimations();
                    c.Opacity = 1;
                    c.TranslationY = 0;
                }
            }
            catch { }
        }
    }

    // 区块淡入
    public static void FadeIn(VisualElement v, uint ms = 220)
    {
        var st = StateOf(v);
        int g = Interlocked.Increment(ref st.Gen);
        st.Busy = true;
        v.CancelAnimations();
        v.InputTransparent = false;
        v.IsVisible = true;
        v.TranslationY = 0;
        v.Opacity = 0;
        _ = FadeInAsync(v, ms, g, st);
    }

    private static async Task FadeInAsync(VisualElement v, uint ms, int g, FxState st)
    {
        try
        {
            if (v.Handler is null) return;
            await v.FadeTo(1, ms, Easing.CubicOut);
        }
        catch { }
        finally
        {
            if (Volatile.Read(ref st.Gen) == g)
            {
                st.Busy = false;
                // 复位
                v.Opacity = 1;
                v.TranslationY = 0;
            }
        }
    }

    // 浮层显示
    public static void Reveal(VisualElement v, uint ms = 270)
    {
        var st = StateOf(v);
        int g = Interlocked.Increment(ref st.Gen);
        st.Busy = true;
        v.CancelAnimations();
        v.InputTransparent = false;
        v.Opacity = 0;
        v.TranslationY = 14;
        v.IsVisible = true;
        _ = RevealAsync(v, ms, g, st);
    }

    private static async Task RevealAsync(VisualElement v, uint ms, int g, FxState st)
    {
        try
        {
            await Task.Delay(16);
            if (Volatile.Read(ref st.Gen) != g) return;
            if (v.Handler is null) return;
            await RunTogether(v, ms, 14, 0.0, 1.0);
        }
        catch { }
        finally
        {
            if (Volatile.Read(ref st.Gen) == g)
            {
                st.Busy = false;
                v.Opacity = 1;
                v.TranslationY = 0;
            }
        }
    }

    // 浮层隐藏
    public static void Hide(VisualElement v)
    {
        var st = StateOf(v);
        int g = Interlocked.Increment(ref st.Gen);
        st.Busy = true;
        v.CancelAnimations();
        v.InputTransparent = true;
        if (v.Handler is null)
        {
            st.Busy = false;
            v.IsVisible = false;
            v.Opacity = 1;
            v.TranslationY = 0;
            return;
        }
        _ = HideAsync(v, g, st);
    }

    private static async Task HideAsync(VisualElement v, int g, FxState st)
    {
        try
        {
            // 淡出时顺带往下挪一点，跟 Reveal 的进场是同一条轴，收放看着才对称
            await Task.WhenAll(
                v.FadeTo(0, 120, Easing.CubicIn),
                v.TranslateTo(0, 10, 120, Easing.CubicIn));
        }
        catch { }
        if (Volatile.Read(ref st.Gen) == g)
        {
            st.Busy = false;
            v.IsVisible = false;
            v.Opacity = 1;
            v.TranslationY = 0;
        }
    }

    // 淡入与位移走同一条时间轴。
    // 之前 FadeTo / TranslateTo 并行，各自独立计时器抢同一元素的动画通道，
    // 帧与帧之间对不齐，看着就是「一顿一顿」的。
    static Task RunTogether(VisualElement v, uint ms, float dy, double fromOpacity, double toOpacity)
    {
        var tcs = new TaskCompletionSource<bool>();
        var anim = new Animation();
        anim.Add(0.0, 1.0, new Animation(
            val => v.Opacity = fromOpacity + (toOpacity - fromOpacity) * val,
            start: 0, end: 1, easing: Easing.CubicOut));
        anim.Add(0.0, 1.0, new Animation(
            val => v.TranslationY = dy * (1 - val),
            start: 0, end: 1, easing: Easing.CubicOut));
        // 16ms 一帧：60fps。跟 Android 的 vsync 对齐，别让时间轴按系统定时器漂
        anim.Commit(v, "uifx", 16, ms, Easing.CubicOut, (a, c) => tcs.TrySetResult(c));
        return tcs.Task;
    }
}
