namespace Daylight.Core.Models;

/// <summary>What is measured. Each metric has one colour, shared by both charts.</summary>
public enum SunMetric
{
	Sunrise,
	Sunset,
	DayLength,
}

/// <summary>One line in a chart: a metric, either as its value or as its change per day.</summary>
public readonly record struct SunSeries(SunMetric Metric, bool IsRate)
{
	/// <summary>All six lines, in the order of the legend.</summary>
	public static IReadOnlyList<SunSeries> All { get; } =
	[
		new(SunMetric.Sunrise, false),
		new(SunMetric.Sunset, false),
		new(SunMetric.DayLength, false),
		new(SunMetric.Sunrise, true),
		new(SunMetric.Sunset, true),
		new(SunMetric.DayLength, true),
	];

	/// <summary>True for clock times, which jump by an hour when the clocks change.</summary>
	public bool IsClockTime => !IsRate && Metric != SunMetric.DayLength;
}
