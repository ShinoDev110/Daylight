using System.Globalization;
using Daylight.Core.Models;

namespace Daylight.Core.Data;

/// <summary>All days we have data for, without gaps.</summary>
public sealed class SunDataSet
{
	private const string ResourceName = "zurich_sun.csv";

	private const string Header =
		"date,sunrise,sunset,utc_offset_h,day_length_s,sunrise_rate_min_per_day,sunset_rate_min_per_day,day_length_rate_min_per_day";

	private readonly DayRecord[] _days;

	/// <summary>Checks that the days follow each other, because days are looked up by their position.</summary>
	public SunDataSet(IEnumerable<DayRecord> days)
	{
		_days = [.. days];
		if (_days.Length < 2)
			throw new InvalidDataException("The sun data needs at least two days.");

		for (var i = 1; i < _days.Length; i++)
		{
			if (_days[i].Date.DayNumber != _days[i - 1].Date.DayNumber + 1)
				throw new InvalidDataException($"The sun data has a gap or is out of order after {_days[i - 1].Date:O}.");
		}
	}

	public DateOnly First => _days[0].Date;

	public DateOnly Last => _days[^1].Date;

	public DayRecord this[DateOnly date] => Contains(date)
		? _days[date.DayNumber - First.DayNumber]
		: throw new ArgumentOutOfRangeException(nameof(date), date, $"There is only data from {First:O} to {Last:O}.");

	public bool Contains(DateOnly date) => date >= First && date <= Last;

	/// <summary>The date itself, or the closest one we have data for.</summary>
	public DateOnly Clamp(DateOnly date) => date < First ? First : date > Last ? Last : date;

	/// <summary>All days of a timeframe, without copying them.</summary>
	public ReadOnlySpan<DayRecord> Slice(DateRange range)
	{
		if (!Contains(range.Start) || !Contains(range.End))
			throw new ArgumentOutOfRangeException(nameof(range), range, $"There is only data from {First:O} to {Last:O}.");

		return _days.AsSpan(range.Start.DayNumber - First.DayNumber, range.DayCount);
	}

	/// <summary>Loads the data that is built into this library.</summary>
	public static SunDataSet LoadBuiltIn()
	{
		using var stream = typeof(SunDataSet).Assembly.GetManifestResourceStream(ResourceName)
			?? throw new InvalidOperationException($"{ResourceName} is missing from the app.");
		using var reader = new StreamReader(stream);
		return Parse(reader);
	}

	/// <summary>Reads the CSV format written by tools/generate_sun_data.py.</summary>
	public static SunDataSet Parse(TextReader reader)
	{
		if (reader.ReadLine() != Header)
			throw new InvalidDataException("The sun data has unexpected columns.");

		var days = new List<DayRecord>(12_000);
		while (reader.ReadLine() is { } line)
		{
			if (line.Length == 0)
				continue;

			try
			{
				days.Add(ParseLine(line));
			}
			catch (Exception e) when (e is FormatException or OverflowException or IndexOutOfRangeException)
			{
				throw new InvalidDataException($"The sun data has an unreadable line: {line}", e);
			}
		}

		return new SunDataSet(days);
	}

	private static DayRecord ParseLine(string line)
	{
		var c = line.Split(',');
		var culture = CultureInfo.InvariantCulture;
		return new DayRecord(
			DateOnly.ParseExact(c[0], "yyyy-MM-dd", culture),
			TimeSpan.ParseExact(c[1], @"hh\:mm\:ss", culture),
			TimeSpan.ParseExact(c[2], @"hh\:mm\:ss", culture),
			int.Parse(c[3], culture),
			TimeSpan.FromSeconds(int.Parse(c[4], culture)),
			double.Parse(c[5], culture),
			double.Parse(c[6], culture),
			double.Parse(c[7], culture));
	}
}
