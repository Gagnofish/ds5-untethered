// SPDX-License-Identifier: GPL-3.0-or-later
using Avalonia;
using Kopru.App.Services;
using Kopru.Core.Bluetooth;
using Kopru.Core.Diagnostics;
using Kopru.Core.Instance;

namespace Kopru.App;

internal static class Program
{
	// The running copy's guard (null in tests, which never go through Main). App listens on it for later starts.
	public static SingleInstance? Instance { get; private set; }

	[System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
	private static extern int MessageBoxW(nint owner, string text, string caption, uint type);

	[STAThread]
	public static void Main(string[] args)
	{
		// The running copy is handing over to the installer (in-app update): the installer starts the new version itself.
		if (SingleInstance.IsUpdating())
		{
			AppLog.Write("start: an update is being installed; exits");
			return;
		}
		// One copy per user session, from any folder: two copies would fight over the controller.
		using SingleInstance instance = SingleInstance.Acquire();
		bool minimized = args.Contains(RunKeyStartupRegistration.MinimizedArgument, StringComparer.OrdinalIgnoreCase);
		switch (InstancePolicy.Decide(instance.IsFirst, minimized))
		{
			case InstanceDecision.ExitQuietly:
				AppLog.Write("start: already running; autostart copy exits");
				return;
			case InstanceDecision.ShowOtherAndExit:
				bool answered = instance.AskFirstToShow(SingleInstance.DefaultAnswerTimeout);
				if (OperatingSystem.IsWindows())
				{
					string message = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh"
						? "已有一个 DS5 Untethered 正在运行。请从系统托盘退出当前版本，再启动测试版。"
						: "DS5 Untethered is already running. Exit the current copy from the system tray before starting the preview.";
					MessageBoxW(0, message, "DS5 Untethered · Feedback Preview", 0x40);
				}
				AppLog.Write(answered ? "start: already running; showed its window and exits" : "start: already running but it did not answer; exits");
				return;
		}
		Instance = instance;
		// Before any report pacing starts: never EcoQoS, timer resolution kept while the window is hidden during games.
		PowerThrottling.OptOutAndLog();
		BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
	}

	// Popups (drop-downs, tooltips, menus) open inside the window, in the main window's scaled layer, so they grow with the
	// content (see UiScale); as separate windows they would keep the unscaled size.
	public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UsePlatformDetect().WithUiFonts().LogToTrace()
		.With(new Win32PlatformOptions { OverlayPopups = true });
}
