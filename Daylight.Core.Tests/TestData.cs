using System.Globalization;
using Daylight.Core.Data;
using Daylight.Core.Models;
using Daylight.Core.Services;

namespace Daylight.Core.Tests;

internal static class TestData
{
	/// <summary>The real data; it never changes, so all tests can share it.</summary>
	public static SunDataSet Real { get; } = SunDataSet.LoadBuiltIn();

	/// <summary>Reads "2027-03-28".</summary>
	public static DateOnly Day(string date) => DateOnly.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture);

	public static DateRange Range(string start, string end) => new(Day(start), Day(end));

	public static DayRecord Record(DateOnly date) => new(date, TimeSpan.FromHours(6), TimeSpan.FromHours(18), 1, TimeSpan.FromHours(12), 0, 0, 0);

	/// <summary>Runs a test as if the system had another region.</summary>
	public static void InCulture(string culture, Action test)
	{
		var before = CultureInfo.CurrentCulture;
		CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
		try
		{
			test();
		}
		finally
		{
			CultureInfo.CurrentCulture = before;
		}
	}

	/// <summary>Consecutive days without interesting values.</summary>
	public static SunDataSet Days(string first, string last)
	{
		var range = Range(first, last);
		return new SunDataSet(Enumerable.Range(range.Start.DayNumber, range.DayCount).Select(n => Record(DateOnly.FromDayNumber(n))));
	}
}

/// <summary>A clock that only moves when told to, on a device far away from Zurich.</summary>
internal sealed class FakeTime(DateTimeOffset now) : TimeProvider
{
	public DateTimeOffset Now { get; set; } = now;

	public override TimeZoneInfo LocalTimeZone { get; } = TimeZoneInfo.CreateCustomTimeZone("Far", TimeSpan.FromHours(14), "Far", "Far");

	public override DateTimeOffset GetUtcNow() => Now.ToUniversalTime();
}

internal sealed class FakeSettings : ISettingsStore
{
	public Dictionary<string, string> Values { get; } = [];

	public string? Read(string key) => Values.GetValueOrDefault(key);

	public void Write(string key, string value) => Values[key] = value;
}
