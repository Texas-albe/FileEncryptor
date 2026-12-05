// 外壳
// 返回键策略集
// 进度浮层          → 关闭
// 鸣谢模态页        → 关闭
// 加密库子目录      → 返回上一层
// 加密库根          → 锁定加密库
// 主页              → 交回系统
// 冷启动 / 系统恢复
using FileEncryptorMobile.Services;

using Microsoft.Maui.Storage;

namespace FileEncryptorMobile;

public partial class AppShell : Shell

{

	// 重建 Shell 后要去的路由。空串 = 回主页。
	// 重建 Shell 会清空导航栈，外层再 GoToAsync 的话和 OnShellLoaded 里的
	// GoHome 抢先后，结果是主题一换就跳回主页。这里由 Shell 自己消费。
	public string PendingRoute { get; set; } = "";

	public AppShell()

	{

		InitializeComponent();

		// 回前台
		FileEncryptorMobile.MainActivity.Resumed += () => BatchRuns.ShowProgress();

		Navigated += (s, e) => ProgressPage.Hide();

		// （Activity
		Loaded += OnShellLoaded;

	}

	private void OnShellLoaded(object? sender, EventArgs e)

	{

		Loaded -= OnShellLoaded;

		Dispatcher.Dispatch(() =>

		{

			// 重建后要回指定页：先跳过去，再做首页那些初始化
			if (!string.IsNullOrEmpty(PendingRoute))

			{

				string route = PendingRoute;

				PendingRoute = "";

				try { _ = GoToAsync($"//{route}", true); }

				catch { BackPolicy.GoHome(this); }

				ShowTutorialIfFirstRun();

				return;

			}

			if (Services.ShareInbox.HasPending)

			{ _ = GoToAsync($"//{nameof(CryptoPage)}", true); return; }

			BackPolicy.GoHome(this);

			ShowTutorialIfFirstRun();

		});

	}

	private async void ShowTutorialIfFirstRun()

	{

		try

		{

			if (Preferences.Default.Get("tutorial_done_v1", false)) return;

			await Task.Delay(400);

			if (Navigation.ModalStack.Count > 0) return;

			Preferences.Default.Set("tutorial_done_v1", true);
			await Navigation.PushModalAsync(new TutorialPage());

		}

		catch (Exception ex)

		{

			MainApplication.LogCaught("tutorial", ex);

		}

	}

	protected override bool OnBackButtonPressed() => BackPolicy.Handle();

}
