using Microsoft.Extensions.DependencyInjection;

using Microsoft.Maui.Storage;

using FileEncryptorMobile.Services;

namespace FileEncryptorMobile;

public partial class App : Application

{

	public App()

	{

		MainApplication.LogRun("boot ctor");
		MainApplication.LogI(MainApplication.TagCore, "startup: App ctor begin");

		InitializeComponent();

		SettingsPage.ApplyTheme(Preferences.Default.Get("app_theme", "system"));

		L10n.Init();

		try

		{

			// 先挂回调再 Load —— Load 里会触发 tick，挂在后面就收不到了
			AchievementService.Unlocked += def =>

			{

				var lang = L10n.Lang == 2 ? "ru" : (L10n.Lang == 1 ? "en" : "zh");

				AchievementToastManager.Show(def, lang);

			};

			AchievementService.Load();
			MainApplication.LogRun("boot ach loaded");

		}

		catch (Exception ex)

		{

			MainApplication.LogCaught("achievement", ex);

		}

		MainApplication.LogI(MainApplication.TagCore, "startup: App ctor end");

	}

	protected override Window CreateWindow(IActivationState? activationState)

	{

		MainApplication.LogRun("boot window");
		MainApplication.LogI(MainApplication.TagCore, "startup: CreateWindow begin");

		var window = new Window(new AppShell());

		MainApplication.LogI(MainApplication.TagCore, "startup: CreateWindow end (AppShell ready)");

		return window;

	}

}
