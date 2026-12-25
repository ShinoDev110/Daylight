namespace Daylight.Core.Localization;

/// <summary>The languages of the app.</summary>
public enum Language
{
	English,
	German,
}

/// <summary>Every text in the app. All members are required, so a missing translation doesn't compile.</summary>
public sealed record Texts
{
	public required Language Language { get; init; }

	public required string Place { get; init; }
	public required string OneMonth { get; init; }
	public required string OneYear { get; init; }
	public required string FiveYears { get; init; }
	public required string Custom { get; init; }
	public required string From { get; init; }
	public required string To { get; init; }

	public required string Sunrise { get; init; }
	public required string Sunset { get; init; }
	public required string DayLength { get; init; }
	public required string SunriseInLegend { get; init; }
	public required string SunsetInLegend { get; init; }
	public required string ValuesHeading { get; init; }
	public required string RatesHeading { get; init; }
	public required string ValuesUnit { get; init; }
	public required string RatesUnit { get; init; }

	public required string Today { get; init; }
	public required string Tomorrow { get; init; }
	public required string Yesterday { get; init; }
	public required string DaysAhead { get; init; }
	public required string DaysAgo { get; init; }
	public required string Comparison { get; init; }
	public required string CompareHintMouse { get; init; }
	public required string CompareHintTouch { get; init; }
	public required string EmptyHint { get; init; }

	public required string Earlier { get; init; }
	public required string Later { get; init; }
	public required string Longer { get; init; }
	public required string Shorter { get; init; }
	public required string NoChange { get; init; }
	public required string NoDifference { get; init; }
	public required string PerDay { get; init; }

	public required string Legend { get; init; }
	public required string Shown { get; init; }
	public required string Hidden { get; init; }
	public required string Settings { get; init; }
	public required string LanguageName { get; init; }
	public required string StartDate { get; init; }
	public required string EndDate { get; init; }
	public required string ShowDate { get; init; }
	public required string PreviousDay { get; init; }
	public required string NextDay { get; init; }
	public required string PreviousMonth { get; init; }
	public required string NextMonth { get; init; }
	public required string Unpin { get; init; }
	public required string Chart { get; init; }
	public required string Ok { get; init; }
	public required string Cancel { get; init; }
	public required string Close { get; init; }

	/// <summary>Starts with Sunday, like <see cref="DayOfWeek"/>.</summary>
	public required string[] Weekdays { get; init; }
	public required string[] Months { get; init; }
	public required string[] ShortMonths { get; init; }

	public static Texts For(Language language) => language == Language.German ? German : English;

	public static Texts English { get; } = new()
	{
		Language = Language.English,
		Place = "Zurich",
		OneMonth = "1 month",
		OneYear = "1 year",
		FiveYears = "5 years",
		Custom = "Custom",
		From = "From",
		To = "To",
		Sunrise = "Sunrise",
		Sunset = "Sunset",
		DayLength = "Day length",
		SunriseInLegend = "Sunrise",
		SunsetInLegend = "Sunset",
		ValuesHeading = "Times and day length",
		RatesHeading = "Change per day",
		ValuesUnit = "hours",
		RatesUnit = "minutes",
		Today = "Today",
		Tomorrow = "Tomorrow",
		Yesterday = "Yesterday",
		DaysAhead = "In {0} days",
		DaysAgo = "{0} days ago",
		Comparison = "Comparison: {0}",
		CompareHintMouse = "Move over the chart to compare",
		CompareHintTouch = "Drag on the chart to compare",
		EmptyHint = "Tick a line in the legend (\u2630)",
		Earlier = "earlier",
		Later = "later",
		Longer = "longer",
		Shorter = "shorter",
		NoChange = "No change",
		NoDifference = "Same",
		PerDay = "/day",
		Legend = "Legend",
		Shown = "shown",
		Hidden = "hidden",
		Settings = "Settings",
		LanguageName = "Language",
		StartDate = "Start date",
		EndDate = "End date",
		ShowDate = "Choose date",
		PreviousDay = "Previous day",
		NextDay = "Next day",
		PreviousMonth = "Previous month",
		NextMonth = "Next month",
		Unpin = "Release the pinned date",
		Chart = "Chart of sunrise, sunset and day length",
		Ok = "OK",
		Cancel = "Cancel",
		Close = "Close",
		Weekdays = ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"],
		Months =
		[
			"January", "February", "March", "April", "May", "June",
			"July", "August", "September", "October", "November", "December",
		],
		ShortMonths = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"],
	};

	public static Texts German { get; } = new()
	{
		Language = Language.German,
		Place = "Zürich",
		OneMonth = "1 Monat",
		OneYear = "1 Jahr",
		FiveYears = "5 Jahre",
		Custom = "Zeitraum",
		From = "Von",
		To = "Bis",
		Sunrise = "Aufgang",
		Sunset = "Untergang",
		DayLength = "Tageslänge",
		SunriseInLegend = "Sonnenaufgang",
		SunsetInLegend = "Sonnenuntergang",
		ValuesHeading = "Zeiten und Tageslänge",
		RatesHeading = "Änderung pro Tag",
		ValuesUnit = "Stunden",
		RatesUnit = "Minuten",
		Today = "Heute",
		Tomorrow = "Morgen",
		Yesterday = "Gestern",
		DaysAhead = "In {0} Tagen",
		DaysAgo = "Vor {0} Tagen",
		Comparison = "Vergleich: {0}",
		CompareHintMouse = "Zum Vergleichen übers Diagramm fahren",
		CompareHintTouch = "Zum Vergleichen im Diagramm ziehen",
		EmptyHint = "Wähle in der Legende (\u2630) eine Linie aus",
		Earlier = "früher",
		Later = "später",
		Longer = "länger",
		Shorter = "kürzer",
		NoChange = "Unverändert",
		NoDifference = "Gleich",
		PerDay = "/Tag",
		Legend = "Legende",
		Shown = "sichtbar",
		Hidden = "ausgeblendet",
		Settings = "Einstellungen",
		LanguageName = "Sprache",
		StartDate = "Startdatum",
		EndDate = "Enddatum",
		ShowDate = "Datum wählen",
		PreviousDay = "Vorheriger Tag",
		NextDay = "Nächster Tag",
		PreviousMonth = "Vorheriger Monat",
		NextMonth = "Nächster Monat",
		Unpin = "Fixiertes Datum lösen",
		Chart = "Diagramm mit Sonnenaufgang, Sonnenuntergang und Tageslänge",
		Ok = "OK",
		Cancel = "Abbrechen",
		Close = "Schliessen",
		Weekdays = ["So", "Mo", "Di", "Mi", "Do", "Fr", "Sa"],
		Months =
		[
			"Januar", "Februar", "März", "April", "Mai", "Juni",
			"Juli", "August", "September", "Oktober", "November", "Dezember",
		],
		ShortMonths = ["Jan", "Feb", "Mär", "Apr", "Mai", "Jun", "Jul", "Aug", "Sep", "Okt", "Nov", "Dez"],
	};
}
