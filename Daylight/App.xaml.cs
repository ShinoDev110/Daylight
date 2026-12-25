using Daylight.Views;

namespace Daylight;

/// <summary>Creates the window and keeps the date up to date while it is open.</summary>
public partial class App : Application
{
	private readonly IServiceProvider _services;

	public App(IServiceProvider services)
	{
		InitializeComponent();
		_services = services;
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		// Android can close the window and open a new one while the app keeps running, so each gets its own page.
		var page = _services.GetRequiredService<MainPage>();
		var window = new Window(page)
		{
			Title = "Daylight",
			MinimumWidth = 420,
			MinimumHeight = 620,
		};

		// The day can change while the app is open.
		var timer = Dispatcher.CreateTimer();
		timer.Interval = TimeSpan.FromMinutes(1);
		timer.Tick += (_, _) => page.RefreshToday();
		window.Activated += (_, _) =>
		{
			page.RefreshToday();
			timer.Start();
		};
		window.Stopped += (_, _) => timer.Stop();
		window.Destroying += (_, _) => timer.Stop();
#if WINDOWS
		PlaceOnScreen(window);
		window.TitleBar = new TitleBar
		{
			BackgroundColor = Theme.Background,
			ForegroundColor = Theme.MutedText,
			HeightRequest = 36,
		};
#endif
		return window;
	}

#if WINDOWS
	/// <summary>Opens in the middle of the screen, never larger than it.</summary>
	private static void PlaceOnScreen(Window window)
	{
		const double taskbar = 60;
		var screen = DeviceDisplay.MainDisplayInfo;
		var (width, height) = (screen.Width / screen.Density, screen.Height / screen.Density - taskbar);
		if (!(width > 0 && height > 0))
			(width, height) = (1240, 860);

		window.Width = Math.Min(1240, width);
		window.Height = Math.Min(860, height);
		window.X = (width - window.Width) / 2;
		window.Y = (height - window.Height) / 2;
	}
#endif
}
