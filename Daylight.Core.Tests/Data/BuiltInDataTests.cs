using Daylight.Core.Models;
using static Daylight.Core.Tests.TestData;

namespace Daylight.Core.Tests.Data;

/// <summary>Checks the real sun data that ships with the app.</summary>
public class BuiltInDataTests
{
	private static readonly TimeZoneInfo Zurich = TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich");

	private static readonly DayRecord[] AllDays = Real.Slice(new DateRange(Real.First, Real.Last)).ToArray();

	[Fact]
	public void Covers_2020_to_2050()
	{
		Assert.Equal(Day("2020-01-01"), Real.First);
		Assert.Equal(Day("2050-12-31"), Real.Last);
		Assert.Equal(11_323, AllDays.Length);
	}

	[Fact]
	public void Reads_every_column_of_a_day()
	{
		var expected = new DayRecord(
			Day("2027-03-28"), new TimeSpan(7, 13, 43), new TimeSpan(19, 49, 3), 2, TimeSpan.FromSeconds(45_320), -2.008, 1.409, 3.418);

		Assert.Equal(expected, Real[Day("2027-03-28")]);
	}

	/// <summary>Rounded times as published in almanacs, so a wrong place or time zone would show.</summary>
	[Theory]
	[InlineData("2025-03-20", "06:28", "18:38")]
	[InlineData("2025-06-21", "05:29", "21:26")]
	[InlineData("2025-12-21", "08:10", "16:37")]
	public void Agrees_with_published_times(string date, string sunrise, string sunset)
	{
		var day = Real[Day(date)];

		Assert.Equal(TimeSpan.Parse(sunrise).TotalMinutes, day.Sunrise.TotalMinutes, 1.0);
		Assert.Equal(TimeSpan.Parse(sunset).TotalMinutes, day.Sunset.TotalMinutes, 1.0);
	}

	[Fact]
	public void Day_length_is_the_time_between_sunrise_and_sunset() => Assert.Empty(AllDays
		.Where(d => Math.Abs((d.Sunset - d.Sunrise - d.DayLength).TotalSeconds) > 1)
		.Select(d => d.Date));

	[Fact]
	public void Uses_the_clock_time_of_Zurich_every_day() => Assert.Empty(AllDays
		.Where(d => d.UtcOffsetHours != Zurich.GetUtcOffset(d.Date.ToDateTime(new TimeOnly(12, 0))).TotalHours)
		.Select(d => d.Date));

	/// <summary>A rate is the slope through the days before and after, without the jump of a clock change.</summary>
	[Fact]
	public void Rates_match_the_change_of_the_values()
	{
		var rates = Enumerable.Range(1, AllDays.Length - 2)
			.SelectMany(i => Enum.GetValues<SunMetric>().Select(m => (AllDays[i].Date, Metric: m, Slope: Slope(i, m), Rate: AllDays[i].Rate(m))));

		Assert.DoesNotContain(rates, r => Math.Abs(r.Slope - r.Rate) > 0.05);

		static double Slope(int i, SunMetric metric)
		{
			var (before, after) = (AllDays[i - 1], AllDays[i + 1]);
			var clockChange = metric == SunMetric.DayLength ? 0 : (after.UtcOffsetHours - before.UtcOffsetHours) * 60;
			return ((after.Value(metric) - before.Value(metric)).TotalMinutes - clockChange) / 2;
		}
	}

	[Fact]
	public void Fits_the_scales_of_the_charts() => Assert.Empty(AllDays
		.Where(d => SunSeries.All.Any(s => s.IsRate ? Math.Abs(d.Plot(s)) > 4 : d.Plot(s) is < 0 or > 24))
		.Select(d => d.Date));
}
