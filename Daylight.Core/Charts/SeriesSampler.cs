using Daylight.Core.Models;

namespace Daylight.Core.Charts;

/// <summary>A point of a line: a day index (halves lie between two days) and the value there.</summary>
public readonly record struct SamplePoint(double Index, double Value);

/// <summary>Turns days into line points, with fewer points than days when there is no room to show them all.</summary>
public static class SeriesSampler
{
	/// <summary>Points for one line, about <paramref name="maxPoints"/> at most. The last day and clock changes are always included.</summary>
	public static List<SamplePoint> Sample(ReadOnlySpan<DayRecord> days, SunSeries series, int maxPoints)
	{
		var step = Math.Max(1, (int)Math.Ceiling(days.Length / (double)Math.Max(maxPoints, 2)));
		var points = new List<SamplePoint>(days.Length / step + 8);

		for (var i = 0; i < days.Length; i++)
		{
			// A clock change is drawn as a vertical step halfway between the two days.
			if (series.IsClockTime && i > 0 && days[i].UtcOffsetHours != days[i - 1].UtcOffsetHours)
			{
				points.Add(new SamplePoint(i - 0.5, days[i - 1].Plot(series)));
				points.Add(new SamplePoint(i - 0.5, days[i].Plot(series)));
			}

			if (i % step == 0 || i == days.Length - 1)
				points.Add(new SamplePoint(i, days[i].Plot(series)));
		}

		return points;
	}
}
