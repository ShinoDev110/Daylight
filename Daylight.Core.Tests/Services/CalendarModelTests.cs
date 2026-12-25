using Daylight.Core.Services;
using static Daylight.Core.Tests.TestData;

namespace Daylight.Core.Tests.Services;

public class CalendarModelTests
{
	private static CalendarModel Create(string selected, string min = "2020-01-01", string max = "2050-12-31") =>
		new(Day(selected), Day(min), Day(max));

	[Fact]
	public void Opens_at_the_selected_day()
	{
		var calendar = Create("2027-05-14");

		Assert.Equal(Day("2027-05-14"), calendar.Selected);
		Assert.Equal((2027, 5), (calendar.Year, calendar.Month));
	}

	[Theory]
	[InlineData("2019-05-01", "2020-01-01")]
	[InlineData("2051-05-01", "2050-12-31")]
	public void Starts_within_the_allowed_dates(string selected, string expected) =>
		Assert.Equal(Day(expected), Create(selected).Selected);

	[Theory]
	[InlineData("2020-01-01", true)]
	[InlineData("2050-12-31", true)]
	[InlineData("2019-12-31", false)]
	[InlineData("2051-01-01", false)]
	public void Selects_allowed_days_only(string date, bool isAllowed)
	{
		var calendar = Create("2027-05-14");

		calendar.Select(Day(date));

		Assert.Equal(Day(isAllowed ? date : "2027-05-14"), calendar.Selected);
		Assert.Equal((calendar.Selected.Year, calendar.Selected.Month), (calendar.Year, calendar.Month));
	}

	[Fact]
	public void Keeps_the_day_as_close_as_possible()
	{
		var calendar = Create("2028-01-31");

		calendar.SelectMonth(2);
		Assert.Equal(Day("2028-02-29"), calendar.Selected);

		calendar.SelectYear(2027);
		Assert.Equal(Day("2027-02-28"), calendar.Selected);
	}

	[Fact]
	public void Picking_a_year_stays_within_the_allowed_dates()
	{
		var calendar = Create("2027-05-14", "2026-08-10", "2028-03-05");

		calendar.SelectYear(2026);
		Assert.Equal(Day("2026-08-10"), calendar.Selected);

		calendar.SelectYear(2028);
		Assert.Equal(Day("2028-03-05"), calendar.Selected);
	}

	[Fact]
	public void Paging_shows_another_month_but_keeps_the_selection()
	{
		var calendar = Create("2027-12-14");

		calendar.Page(1);

		Assert.Equal((2028, 1), (calendar.Year, calendar.Month));
		Assert.Equal(Day("2027-12-14"), calendar.Selected);
		Assert.DoesNotContain(calendar.Days(), d => d.IsSelected);
		Assert.All(calendar.Days(), d => Assert.Equal(d.Date.Month == 1, d.IsInMonth));
	}

	[Fact]
	public void Picking_a_month_uses_the_year_on_display()
	{
		var calendar = Create("2027-12-14");

		calendar.Page(1);
		calendar.SelectMonth(6);

		Assert.Equal(Day("2028-06-14"), calendar.Selected);
	}

	[Fact]
	public void Paging_stops_at_both_ends()
	{
		var calendar = Create("2027-05-14", "2027-04-20", "2027-06-02");
		Assert.True(calendar.CanGoBack);
		Assert.True(calendar.CanGoForward);

		calendar.Page(-5);
		Assert.Equal((2027, 4), (calendar.Year, calendar.Month));
		Assert.False(calendar.CanGoBack);

		calendar.Page(12);
		Assert.Equal((2027, 6), (calendar.Year, calendar.Month));
		Assert.False(calendar.CanGoForward);
	}

	[Fact]
	public void Allows_months_that_have_at_least_one_allowed_day()
	{
		var calendar = Create("2027-05-14", "2027-04-30", "2027-06-01");

		Assert.Equal([4, 5, 6], Enumerable.Range(1, 12).Where(calendar.IsMonthAllowed));
	}

	/// <summary>A month starting on a Monday, on a Sunday, and a leap February.</summary>
	[Theory]
	[InlineData("2027-02-10", "2027-02-01", 28)]
	[InlineData("2027-08-10", "2027-07-26", 31)]
	[InlineData("2028-02-10", "2028-01-31", 29)]
	public void Shows_six_weeks_from_a_Monday(string selected, string first, int daysInMonth)
	{
		var days = Create(selected).Days();

		Assert.Equal(42, days.Count);
		Assert.Equal(Day(first), days[0].Date);
		Assert.Equal(DayOfWeek.Monday, days[0].Date.DayOfWeek);
		Assert.Equal(daysInMonth, days.Count(d => d.IsInMonth));
		Assert.Equal(Day(selected), Assert.Single(days, d => d.IsSelected).Date);
	}

	[Fact]
	public void Marks_days_outside_the_allowed_dates()
	{
		var days = Create("2050-12-14").Days();

		Assert.All(days, d => Assert.Equal(d.Date <= Day("2050-12-31"), d.IsAllowed));
		Assert.Contains(days, d => !d.IsAllowed);
	}

	[Fact]
	public void Needs_dates_in_order() => Assert.Throws<ArgumentException>(() => Create("2027-01-01", "2027-01-02", "2027-01-01"));
}
