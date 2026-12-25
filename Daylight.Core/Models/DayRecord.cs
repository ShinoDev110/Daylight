namespace Daylight.Core.Models;

/// <summary>The sun data of one day in Zurich.</summary>
/// <param name="Sunrise">Clock time, including summer time.</param>
/// <param name="Sunset">Clock time, including summer time.</param>
/// <param name="UtcOffsetHours">1 in winter time, 2 in summer time.</param>
/// <param name="SunriseRate">Minutes per day; negative means earlier.</param>
/// <param name="SunsetRate">Minutes per day; negative means earlier.</param>
/// <param name="DayLengthRate">Minutes per day; negative means shorter.</param>
public sealed record DayRecord(
	DateOnly Date,
	TimeSpan Sunrise,
	TimeSpan Sunset,
	int UtcOffsetHours,
	TimeSpan DayLength,
	double SunriseRate,
	double SunsetRate,
	double DayLengthRate)
{
	/// <summary>The clock time or length of a metric on this day.</summary>
	public TimeSpan Value(SunMetric metric) => metric switch
	{
		SunMetric.Sunrise => Sunrise,
		SunMetric.Sunset => Sunset,
		_ => DayLength,
	};

	/// <summary>The change of a metric in minutes per day.</summary>
	public double Rate(SunMetric metric) => metric switch
	{
		SunMetric.Sunrise => SunriseRate,
		SunMetric.Sunset => SunsetRate,
		_ => DayLengthRate,
	};

	/// <summary>The number to plot: hours for values, minutes per day for rates.</summary>
	public double Plot(SunSeries series) =>
		series.IsRate ? Rate(series.Metric) : Value(series.Metric).TotalHours;
}
