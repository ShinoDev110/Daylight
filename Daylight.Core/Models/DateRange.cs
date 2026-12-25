namespace Daylight.Core.Models;

/// <summary>A timeframe including both its first and its last day.</summary>
public readonly record struct DateRange
{
	public DateRange(DateOnly start, DateOnly end)
	{
		if (end <= start)
			throw new ArgumentException($"The end ({end:O}) must be after the start ({start:O}).", nameof(end));

		Start = start;
		End = end;
	}

	public DateOnly Start { get; }

	public DateOnly End { get; }

	/// <summary>Days from the start to the end; one less than <see cref="DayCount"/>.</summary>
	public int Span => End.DayNumber - Start.DayNumber;

	/// <summary>Number of days, counting both the first and the last one.</summary>
	public int DayCount => Span + 1;

	public bool Contains(DateOnly date) => date >= Start && date <= End;
}
