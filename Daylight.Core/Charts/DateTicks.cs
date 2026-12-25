using Daylight.Core.Models;

namespace Daylight.Core.Charts;

/// <summary>What a date label names: a day, a month or a year.</summary>
public enum DateTickUnit
{
	Day,
	Month,
	Year,
}

/// <param name="ShowYear">True where a month label should also name the year.</param>
public readonly record struct DateTick(DateOnly Date, DateTickUnit Unit, bool ShowYear);

/// <summary>Chooses round dates for the labels below a chart.</summary>
public static class DateTicks
{
	private static readonly int[] DaySteps = [1, 2, 7, 14];
	private static readonly int[] MonthSteps = [1, 2, 3, 6];
	private static readonly int[] YearSteps = [1, 2, 5, 10];

	/// <summary>Picks the smallest step that needs about <paramref name="maxTicks"/> labels at most.</summary>
	public static IReadOnlyList<DateTick> Create(DateRange range, int maxTicks)
	{
		maxTicks = Math.Max(maxTicks, 1);

		foreach (var step in DaySteps)
		{
			if (range.Span / (double)step <= maxTicks)
				return Days(range, step);
		}

		foreach (var step in MonthSteps)
		{
			if (range.Span / (30.44 * step) <= maxTicks)
				return Months(range, step);
		}

		foreach (var step in YearSteps)
		{
			if (range.Span / (365.25 * step) <= maxTicks)
				return Years(range, step);
		}

		return Years(range, YearSteps[^1]);
	}

	private static List<DateTick> Days(DateRange range, int step)
	{
		// Day number 0 is a Monday, so weekly labels fall on Mondays.
		var ticks = new List<DateTick>();
		for (var n = RoundUp(range.Start.DayNumber, step); n <= range.End.DayNumber; n += step)
			ticks.Add(new DateTick(DateOnly.FromDayNumber(n), DateTickUnit.Day, false));
		return ticks;
	}

	private static List<DateTick> Months(DateRange range, int step)
	{
		var ticks = new List<DateTick>();
		var last = range.End.Year * 12 + range.End.Month - 1;
		for (var n = RoundUp(range.Start.Year * 12 + range.Start.Month - 1, step); n <= last; n += step)
		{
			var date = new DateOnly(n / 12, n % 12 + 1, 1);
			if (range.Contains(date))
				ticks.Add(new DateTick(date, DateTickUnit.Month, date.Month == 1));
		}

		// Without a January, the first label names the year instead.
		if (ticks.Count > 0 && !ticks.Exists(t => t.ShowYear))
			ticks[0] = ticks[0] with { ShowYear = true };
		return ticks;
	}

	private static List<DateTick> Years(DateRange range, int step)
	{
		var ticks = new List<DateTick>();
		for (var year = RoundUp(range.Start.Year, step); year <= range.End.Year; year += step)
		{
			var date = new DateOnly(year, 1, 1);
			if (range.Contains(date))
				ticks.Add(new DateTick(date, DateTickUnit.Year, true));
		}
		return ticks;
	}

	/// <summary>The next multiple of the step, so labels stay on the same dates when the timeframe moves.</summary>
	private static int RoundUp(int value, int step) => (value + step - 1) / step * step;
}
