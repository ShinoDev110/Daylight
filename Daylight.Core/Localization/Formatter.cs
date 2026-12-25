using System.Globalization;
using Daylight.Core.Charts;
using Daylight.Core.Models;

namespace Daylight.Core.Localization;

/// <summary>Turns dates and values into text. Independent of the system's region, so every device shows the same.</summary>
public sealed class Formatter(Texts texts)
{
	private const string Minus = "\u2212";

	private bool IsGerman => texts.Language == Language.German;

	/// <summary>For example "Fri, 25 Dec 2026" or "Fr, 25.12.2026".</summary>
	public string Date(DateOnly date) => $"{texts.Weekdays[(int)date.DayOfWeek]}, {ShortDate(date)}";

	/// <summary>For example "25 Dec 2026" or "25.12.2026".</summary>
	public string ShortDate(DateOnly date) => IsGerman
		? date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture)
		: $"{date.Day} {texts.ShortMonths[date.Month - 1]} {date.Year}";

	/// <summary>For example "Today" or "In 79 days".</summary>
	public string RelativeDay(DateOnly date, DateOnly today) => (date.DayNumber - today.DayNumber) switch
	{
		0 => texts.Today,
		1 => texts.Tomorrow,
		-1 => texts.Yesterday,
		> 0 and var days => string.Format(CultureInfo.InvariantCulture, texts.DaysAhead, days),
		var days => string.Format(CultureInfo.InvariantCulture, texts.DaysAgo, -days),
	};

	/// <summary>Clock times as "08:12:13", day length as "8:27:22 h".</summary>
	public string Value(SunMetric metric, TimeSpan value) => metric == SunMetric.DayLength
		? value.ToString(@"h\:mm\:ss", CultureInfo.InvariantCulture) + " h"
		: value.ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture);

	/// <summary>For example "2.01 min earlier/day".</summary>
	public string Rate(SunMetric metric, double minutesPerDay)
	{
		var rounded = Math.Round(Math.Abs(minutesPerDay), 2, MidpointRounding.AwayFromZero);
		if (rounded == 0)
			return texts.NoChange;

		var number = rounded.ToString("0.00", CultureInfo.InvariantCulture);
		return $"{number} min {Direction(metric, minutesPerDay > 0)}{texts.PerDay}";
	}

	/// <summary>How much <paramref name="other"/> differs from <paramref name="reference"/>, for example "1 h 11 min earlier".</summary>
	public string Difference(SunMetric metric, TimeSpan reference, TimeSpan other)
	{
		var difference = other - reference;
		if (difference == TimeSpan.Zero)
			return texts.NoDifference;

		var size = difference.Duration();
		var minutes = (int)Math.Round(size.TotalMinutes, MidpointRounding.AwayFromZero);
		var amount = size switch
		{
			{ TotalHours: >= 1 } => $"{minutes / 60} h {minutes % 60} min",
			{ TotalMinutes: >= 1 } => $"{size.Minutes} min {size.Seconds} s",
			_ => $"{size.Seconds} s",
		};
		return $"{amount} {Direction(metric, difference > TimeSpan.Zero)}";
	}

	/// <summary>The label below the charts, for example "4 Jan", "Mar", "Jan 2027" or "2030".</summary>
	public string Tick(DateTick tick) => tick.Unit switch
	{
		DateTickUnit.Day when IsGerman => $"{tick.Date.Day}. {texts.ShortMonths[tick.Date.Month - 1]}",
		DateTickUnit.Day => $"{tick.Date.Day} {texts.ShortMonths[tick.Date.Month - 1]}",
		DateTickUnit.Month when tick.ShowYear => $"{texts.ShortMonths[tick.Date.Month - 1]} {tick.Date.Year}",
		DateTickUnit.Month => texts.ShortMonths[tick.Date.Month - 1],
		_ => tick.Date.Year.ToString(CultureInfo.InvariantCulture),
	};

	/// <summary>A whole number for the vertical scale, for example "+2" or "−2" if signed.</summary>
	public string Axis(double value, bool signed)
	{
		var number = Math.Abs(value).ToString("0", CultureInfo.InvariantCulture);
		return !signed || value == 0 ? number : (value > 0 ? "+" : Minus) + number;
	}

	private string Direction(SunMetric metric, bool increases) => metric == SunMetric.DayLength
		? increases ? texts.Longer : texts.Shorter
		: increases ? texts.Later : texts.Earlier;
}
