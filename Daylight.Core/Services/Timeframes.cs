using Daylight.Core.Data;
using Daylight.Core.Models;

namespace Daylight.Core.Services;

/// <summary>The choices of the timeframe selector.</summary>
public enum TimeframePreset
{
	OneMonth,
	OneYear,
	FiveYears,
	Custom,
}

/// <summary>Works out which days to show, always staying within the data.</summary>
public static class Timeframes
{
	/// <summary>From today into the future, or the last stretch of data if today is too late for that.</summary>
	public static DateRange FromToday(TimeframePreset preset, DateOnly today, SunDataSet data)
	{
		var start = data.Clamp(today);
		var end = preset switch
		{
			TimeframePreset.OneMonth => start.AddMonths(1),
			TimeframePreset.OneYear => start.AddYears(1),
			TimeframePreset.FiveYears => start.AddYears(5),
			_ => throw new ArgumentOutOfRangeException(nameof(preset), preset, "Only fixed timeframes start from today."),
		};

		if (end <= data.Last)
			return new DateRange(start, end);

		// Less data left than asked for: show what there is, or the last full stretch if nothing is left.
		return start < data.Last
			? new DateRange(start, data.Last)
			: Fit(data.Last.DayNumber - (end.DayNumber - start.DayNumber), end.DayNumber - start.DayNumber, data);
	}

	/// <summary>Moves the start. If it passes the end, the end moves along and the length stays.</summary>
	public static DateRange WithStart(DateRange range, DateOnly start, SunDataSet data)
	{
		start = data.Clamp(start);
		if (start == data.Last)
			start = start.AddDays(-1);

		return start < range.End
			? new DateRange(start, range.End)
			: new DateRange(start, data.Clamp(start.AddDays(range.Span)));
	}

	/// <summary>Moves the end, which can't go before the day after the start.</summary>
	public static DateRange WithEnd(DateRange range, DateOnly end, SunDataSet data)
	{
		end = data.Clamp(end);
		return new DateRange(range.Start, end > range.Start ? end : range.Start.AddDays(1));
	}

	/// <summary>Slides the timeframe just far enough to include the date.</summary>
	public static DateRange SlideTo(DateRange range, DateOnly date, SunDataSet data)
	{
		if (range.Contains(date))
			return range;

		var start = date < range.Start ? date.DayNumber : date.DayNumber - range.Span;
		return Fit(start, range.Span, data);
	}

	/// <summary>Moves the timeframe so that a date outside of it ends up in the middle.</summary>
	public static DateRange CenterOn(DateRange range, DateOnly date, SunDataSet data) =>
		range.Contains(date) ? range : Fit(date.DayNumber - range.Span / 2, range.Span, data);

	/// <summary>A timeframe of the given length, pushed back inside the data if it sticks out.</summary>
	private static DateRange Fit(int startDay, int span, SunDataSet data)
	{
		var first = data.First.DayNumber;
		var last = data.Last.DayNumber;
		span = Math.Min(span, last - first);
		startDay = Math.Clamp(startDay, first, last - span);
		return new DateRange(DateOnly.FromDayNumber(startDay), DateOnly.FromDayNumber(startDay + span));
	}
}
