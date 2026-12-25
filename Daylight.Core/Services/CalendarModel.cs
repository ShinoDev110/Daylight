namespace Daylight.Core.Services;

/// <summary>One cell of the calendar.</summary>
/// <param name="IsInMonth">False for the days of the neighbouring months that fill up the weeks.</param>
/// <param name="IsAllowed">False for days that can't be picked.</param>
public readonly record struct CalendarDay(DateOnly Date, bool IsInMonth, bool IsAllowed, bool IsSelected);

/// <summary>State of the calendar popup: a selected day that never leaves the allowed dates.</summary>
public sealed class CalendarModel
{
	public CalendarModel(DateOnly selected, DateOnly min, DateOnly max)
	{
		if (max < min)
			throw new ArgumentException("The last allowed date is before the first one.", nameof(max));

		Min = min;
		Max = max;
		Selected = Clamp(selected);
		Year = Selected.Year;
		Month = Selected.Month;
	}

	public DateOnly Min { get; }

	public DateOnly Max { get; }

	public DateOnly Selected { get; private set; }

	/// <summary>The year on display, which can differ from the selected one while paging through months.</summary>
	public int Year { get; private set; }

	/// <summary>The month on display, from 1 to 12.</summary>
	public int Month { get; private set; }

	public bool CanGoBack => MonthIndex(Year, Month) > MonthIndex(Min.Year, Min.Month);

	public bool CanGoForward => MonthIndex(Year, Month) < MonthIndex(Max.Year, Max.Month);

	public bool IsAllowed(DateOnly date) => date >= Min && date <= Max;

	public bool IsMonthAllowed(int month) =>
		MonthIndex(Year, month) >= MonthIndex(Min.Year, Min.Month) && MonthIndex(Year, month) <= MonthIndex(Max.Year, Max.Month);

	/// <summary>Selects a day and shows its month. Ignores days that aren't allowed.</summary>
	public void Select(DateOnly date)
	{
		if (!IsAllowed(date))
			return;

		Selected = date;
		Year = date.Year;
		Month = date.Month;
	}

	/// <summary>Picks a year and keeps the month on display and the day as close as possible.</summary>
	public void SelectYear(int year) => SelectClosest(year, Month);

	/// <summary>Picks a month of the year on display and keeps the day as close as possible.</summary>
	public void SelectMonth(int month) => SelectClosest(Year, month);

	/// <summary>Shows another month without changing the selected day.</summary>
	public void Page(int months)
	{
		var index = Math.Clamp(
			MonthIndex(Year, Month) + months,
			MonthIndex(Min.Year, Min.Month),
			MonthIndex(Max.Year, Max.Month));
		(Year, Month) = (index / 12, index % 12 + 1);
	}

	/// <summary>Six weeks starting on a Monday, so the popup always has the same height.</summary>
	public IReadOnlyList<CalendarDay> Days()
	{
		var first = new DateOnly(Year, Month, 1);
		var monday = first.DayNumber - ((int)first.DayOfWeek + 6) % 7;
		return
		[
			.. Enumerable.Range(monday, 42).Select(n =>
			{
				var date = DateOnly.FromDayNumber(n);
				return new CalendarDay(date, date.Month == Month, IsAllowed(date), date == Selected);
			}),
		];
	}

	private void SelectClosest(int year, int month)
	{
		year = Math.Clamp(year, Min.Year, Max.Year);
		var day = Math.Min(Selected.Day, DateTime.DaysInMonth(year, month));
		Select(Clamp(new DateOnly(year, month, day)));
	}

	private DateOnly Clamp(DateOnly date) => date < Min ? Min : date > Max ? Max : date;

	/// <summary>Numbers all months in a row, so they can be compared and added across years.</summary>
	private static int MonthIndex(int year, int month) => year * 12 + month - 1;
}
