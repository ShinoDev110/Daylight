using Daylight.Core.Charts;
using Daylight.Core.Models;
using static Daylight.Core.Tests.TestData;

namespace Daylight.Core.Tests.Charts;

public class DateTicksTests
{
	[Fact]
	public void Short_ranges_show_every_day()
	{
		var ticks = DateTicks.Create(Range("2027-02-26", "2027-03-02"), 10);

		Assert.Equal(new[] { "2027-02-26", "2027-02-27", "2027-02-28", "2027-03-01", "2027-03-02" }.Select(Day), ticks.Select(t => t.Date));
		Assert.All(ticks, t => Assert.Equal(DateTickUnit.Day, t.Unit));
	}

	[Fact]
	public void Weekly_labels_fall_on_Mondays()
	{
		var ticks = DateTicks.Create(Range("2026-12-25", "2027-01-25"), 6);

		Assert.Equal(new[] { "2026-12-28", "2027-01-04", "2027-01-11", "2027-01-18", "2027-01-25" }.Select(Day), ticks.Select(t => t.Date));
	}

	/// <summary>The finest step whose labels still fit.</summary>
	[Theory]
	[InlineData("2027-01-01", "2027-01-06", 5, "2027-01-01", "2027-01-02")]
	[InlineData("2026-12-25", "2027-04-04", 8, "2027-01-04", "2027-01-18")]
	[InlineData("2026-12-25", "2028-12-25", 10, "2027-01-01", "2027-04-01")]
	[InlineData("2026-12-25", "2031-12-25", 4, "2028-01-01", "2030-01-01")]
	public void Steps_are_round(string start, string end, int maxTicks, string first, string second) =>
		Assert.Equal([Day(first), Day(second)], DateTicks.Create(Range(start, end), maxTicks).Take(2).Select(t => t.Date));

	[Fact]
	public void A_year_shows_months_and_names_the_year_in_January()
	{
		var ticks = DateTicks.Create(Range("2026-09-15", "2027-09-15"), 12);

		Assert.Equal(12, ticks.Count);
		Assert.Equal(Day("2026-10-01"), ticks[0].Date);
		Assert.Equal(Day("2027-01-01"), Assert.Single(ticks, t => t.ShowYear).Date);
	}

	[Fact]
	public void Months_without_a_January_name_the_year_first()
	{
		var ticks = DateTicks.Create(Range("2027-02-10", "2027-09-15"), 8);

		Assert.Equal(DateTickUnit.Month, ticks[0].Unit);
		Assert.Equal(ticks[0], Assert.Single(ticks, t => t.ShowYear));
	}

	[Fact]
	public void Decades_show_round_years()
	{
		var ticks = DateTicks.Create(Range("2020-01-01", "2050-12-31"), 7);

		Assert.Equal([2020, 2025, 2030, 2035, 2040, 2045, 2050], ticks.Select(t => t.Date.Year));
		Assert.All(ticks, t => Assert.Equal((1, 1, DateTickUnit.Year), (t.Date.Month, t.Date.Day, t.Unit)));
	}

	/// <summary>Many lengths and widths: labels stay in the range, in order, and don't crowd.</summary>
	[Theory]
	[MemberData(nameof(LengthsAndWidths))]
	public void Always_fit(int days, int maxTicks)
	{
		var range = new DateRange(Day("2020-01-01"), Day("2020-01-01").AddDays(days));

		var ticks = DateTicks.Create(range, maxTicks);

		Assert.All(ticks, t => Assert.True(range.Contains(t.Date)));
		Assert.Equal(ticks.OrderBy(t => t.Date).Distinct(), ticks);
		if (maxTicks >= 5)
			Assert.InRange(ticks.Count, 1, maxTicks + 1);
	}

	public static TheoryData<int, int> LengthsAndWidths()
	{
		var data = new TheoryData<int, int>();
		foreach (var days in new[] { 1, 2, 5, 30, 31, 90, 180, 365, 800, 1826, 11_322 })
		{
			foreach (var maxTicks in new[] { 0, 1, 5, 8, 12, 20 })
				data.Add(days, maxTicks);
		}

		return data;
	}
}
