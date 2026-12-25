using Daylight.Core.Data;
using Daylight.Core.Services;
using static Daylight.Core.Tests.TestData;

namespace Daylight.Core.Tests.Services;

public class TimeframesTests
{
	private static readonly SunDataSet Data = Days("2020-01-01", "2030-12-31");

	[Theory]
	[InlineData(TimeframePreset.OneMonth, "2026-12-25", "2026-12-25", "2027-01-25")]
	[InlineData(TimeframePreset.OneYear, "2026-12-25", "2026-12-25", "2027-12-25")]
	[InlineData(TimeframePreset.FiveYears, "2024-12-25", "2024-12-25", "2029-12-25")]
	// Months and years of different length
	[InlineData(TimeframePreset.OneMonth, "2027-01-31", "2027-01-31", "2027-02-28")]
	[InlineData(TimeframePreset.OneYear, "2028-02-29", "2028-02-29", "2029-02-28")]
	// Less data left than asked for
	[InlineData(TimeframePreset.OneYear, "2030-06-01", "2030-06-01", "2030-12-31")]
	[InlineData(TimeframePreset.OneYear, "2030-12-30", "2030-12-30", "2030-12-31")]
	// Nothing left: the last full stretch
	[InlineData(TimeframePreset.OneYear, "2030-12-31", "2029-12-31", "2030-12-31")]
	[InlineData(TimeframePreset.OneMonth, "2040-01-01", "2030-11-30", "2030-12-31")]
	// Before the data
	[InlineData(TimeframePreset.OneYear, "2010-05-05", "2020-01-01", "2021-01-01")]
	public void Starts_today_and_stays_in_the_data(TimeframePreset preset, string today, string start, string end) =>
		Assert.Equal(Range(start, end), Timeframes.FromToday(preset, Day(today), Data));

	[Fact]
	public void Custom_has_no_fixed_length() =>
		Assert.Throws<ArgumentOutOfRangeException>(() => Timeframes.FromToday(TimeframePreset.Custom, Day("2026-01-01"), Data));

	[Theory]
	[InlineData("2027-01-05", "2027-01-05", "2027-01-20")]
	[InlineData("2027-01-19", "2027-01-19", "2027-01-20")]
	// Reaching the end moves the end along, ten days as before
	[InlineData("2027-01-20", "2027-01-20", "2027-01-30")]
	[InlineData("2028-01-01", "2028-01-01", "2028-01-11")]
	// Close to the end of the data
	[InlineData("2030-12-28", "2030-12-28", "2030-12-31")]
	[InlineData("2030-12-31", "2030-12-30", "2030-12-31")]
	[InlineData("2000-01-01", "2020-01-01", "2027-01-20")]
	public void Moves_the_start(string start, string expectedStart, string expectedEnd) =>
		Assert.Equal(Range(expectedStart, expectedEnd), Timeframes.WithStart(Range("2027-01-10", "2027-01-20"), Day(start), Data));

	[Theory]
	[InlineData("2027-02-01", "2027-02-01")]
	[InlineData("2027-01-11", "2027-01-11")]
	[InlineData("2027-01-10", "2027-01-11")]
	[InlineData("2026-01-01", "2027-01-11")]
	[InlineData("2050-01-01", "2030-12-31")]
	public void Moves_the_end_but_not_before_the_start(string end, string expected) =>
		Assert.Equal(Range("2027-01-10", expected), Timeframes.WithEnd(Range("2027-01-10", "2027-01-20"), Day(end), Data));

	[Theory]
	[InlineData("2027-01-15", "2027-01-10", "2027-01-20")]
	[InlineData("2027-01-21", "2027-01-11", "2027-01-21")]
	[InlineData("2027-01-09", "2027-01-09", "2027-01-19")]
	public void Slides_just_far_enough(string date, string start, string end) =>
		Assert.Equal(Range(start, end), Timeframes.SlideTo(Range("2027-01-10", "2027-01-20"), Day(date), Data));

	[Theory]
	[InlineData("2027-01-20", "2027-01-10", "2027-01-20")]
	[InlineData("2028-06-15", "2028-06-10", "2028-06-20")]
	[InlineData("2020-01-02", "2020-01-01", "2020-01-11")]
	[InlineData("2030-12-31", "2030-12-21", "2030-12-31")]
	public void Centers_on_dates_outside(string date, string start, string end) =>
		Assert.Equal(Range(start, end), Timeframes.CenterOn(Range("2027-01-10", "2027-01-20"), Day(date), Data));
}
