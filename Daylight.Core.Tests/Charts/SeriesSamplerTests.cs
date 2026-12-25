using Daylight.Core.Charts;
using Daylight.Core.Models;
using static Daylight.Core.Tests.TestData;

namespace Daylight.Core.Tests.Charts;

public class SeriesSamplerTests
{
	private static readonly SunSeries Sunrise = new(SunMetric.Sunrise, false);

	/// <summary>The clocks change from 27 to 28 March 2027.</summary>
	private static readonly DateRange AroundClockChange = Range("2027-03-26", "2027-03-29");

	[Fact]
	public void Draws_a_clock_change_as_a_vertical_step()
	{
		var points = SeriesSampler.Sample(Real.Slice(AroundClockChange), Sunrise, 100);

		Assert.Equal([0, 1, 1.5, 1.5, 2, 3], points.Select(p => p.Index));
		Assert.Equal(points[1].Value, points[2].Value);
		Assert.Equal(points[4].Value, points[3].Value);
		Assert.Equal(1, points[3].Value - points[2].Value, 0.05);
	}

	[Theory]
	[InlineData(SunMetric.DayLength, false)]
	[InlineData(SunMetric.Sunrise, true)]
	[InlineData(SunMetric.Sunset, true)]
	public void Only_clock_times_have_a_step(SunMetric metric, bool isRate)
	{
		var points = SeriesSampler.Sample(Real.Slice(AroundClockChange), new SunSeries(metric, isRate), 100);

		Assert.Equal([0, 1, 2, 3], points.Select(p => p.Index));
	}

	[Fact]
	public void Long_ranges_have_fewer_points_but_keep_the_ends_and_steps()
	{
		var days = Real.Slice(new DateRange(Real.First, Real.Last));

		var points = SeriesSampler.Sample(days, Sunrise, 500);

		// 62 clock changes in 31 years, with two points each
		Assert.InRange(points.Count, 400, 500 + 62 * 2 + 1);
		Assert.Equal(62 * 2, points.Count(p => p.Index % 1 != 0));
		Assert.Equal((0, days.Length - 1), (points[0].Index, points[^1].Index));
		Assert.Equal(points.OrderBy(p => p.Index).Select(p => p.Index), points.Select(p => p.Index));
	}

	[Fact]
	public void Plots_hours_and_minutes_per_day()
	{
		var day = Real[Day("2027-03-28")];

		Assert.Equal(7 + 13 / 60.0 + 43 / 3600.0, day.Plot(Sunrise), 1e-9);
		Assert.Equal(3.418, day.Plot(new SunSeries(SunMetric.DayLength, true)));
	}
}
