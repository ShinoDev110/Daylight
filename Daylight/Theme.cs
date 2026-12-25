using Daylight.Core.Models;
using Daylight.Core.Services;

namespace Daylight;

/// <summary>Every colour of the app.</summary>
public static class Theme
{
	// Surfaces, from the darkest at the back to the lightest in front
	public static readonly Color Background = Color.FromArgb("#1E2433");
	public static readonly Color Panel = Color.FromArgb("#283044");
	public static readonly Color Raised = Color.FromArgb("#38425A");
	public static readonly Color Hover = Color.FromArgb("#465270");
	public static readonly Color GridLine = Color.FromArgb("#3A4459");
	public static readonly Color ZeroLine = Color.FromArgb("#98A3BE");

	public static readonly Color Text = Color.FromArgb("#F1F3F9");
	public static readonly Color MutedText = Color.FromArgb("#AEB7CC");

	/// <summary>Muted text right on the background, where the glow makes it brighter behind.</summary>
	public static readonly Color TextOnGlow = Color.FromArgb("#CCD3E2");

	// Selected things, like the picked day in the calendar
	public static readonly Color Accent = Color.FromArgb("#FFD166");
	public static readonly Color OnAccent = Color.FromArgb("#2A2310");

	// One colour per metric, shared by both charts
	public static readonly Color Sunrise = Color.FromArgb("#FFBE4F");
	public static readonly Color Sunset = Color.FromArgb("#BD97FF");
	public static readonly Color DayLength = Color.FromArgb("#63CBFF");

	/// <summary>Panels let a little of the season glow through.</summary>
	public static readonly Color ChartPanel = Panel.WithAlpha(0.86f);

	/// <summary>The colour of a metric in the charts, cards and legend.</summary>
	public static Color Of(SunMetric metric) => metric switch
	{
		SunMetric.Sunrise => Sunrise,
		SunMetric.Sunset => Sunset,
		_ => DayLength,
	};

	/// <summary>The two colours of the background glow.</summary>
	public static (Color Main, Color Second) Of(Season season) => season switch
	{
		Season.Spring => (Color.FromArgb("#6EDB4A"), Color.FromArgb("#B6F06A")),
		Season.Summer => (Color.FromArgb("#FFB02E"), Color.FromArgb("#FF7A2E")),
		Season.Autumn => (Color.FromArgb("#A8693A"), Color.FromArgb("#2F6B4A")),
		_ => (Color.FromArgb("#8FD8FF"), Color.FromArgb("#5AA9F0")),
	};
}
