using System.Globalization;
using Daylight.Core.Data;
using Daylight.Core.Localization;
using Daylight.Core.Services;
using Daylight.Core.ViewModels;
using Daylight.Services;
using Daylight.Views;
using Microsoft.Extensions.Logging;

namespace Daylight;

/// <summary>Starts the app on both platforms and connects its parts.</summary>
public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder.UseMauiApp<App>();

		var systemLanguage = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName is "de" or "gsw" ? Language.German : Language.English;
		builder.Services.AddSingleton(SunDataSet.LoadBuiltIn());
		builder.Services.AddSingleton<ISettingsStore, PreferencesSettingsStore>();
		builder.Services.AddTransient(services => new MainViewModel(
			services.GetRequiredService<SunDataSet>(),
			services.GetRequiredService<ISettingsStore>(),
			TimeProvider.System,
			systemLanguage,
			isTouch: DeviceInfo.Platform == DevicePlatform.Android));
		builder.Services.AddTransient<MainPage>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
