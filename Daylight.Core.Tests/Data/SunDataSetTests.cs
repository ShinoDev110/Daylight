using Daylight.Core.Data;
using static Daylight.Core.Tests.TestData;

namespace Daylight.Core.Tests.Data;

public class SunDataSetTests
{
	private const string Header =
		"date,sunrise,sunset,utc_offset_h,day_length_s,sunrise_rate_min_per_day,sunset_rate_min_per_day,day_length_rate_min_per_day";

	private const string First = "2027-01-01,08:13:30,16:45:10,1,30700,0.02,0.93,0.91";
	private const string Second = "2027-01-02,08:13:31,16:46:07,1,30756,-0.02,0.97,0.99";

	[Fact]
	public void Parses_days_and_ignores_empty_lines()
	{
		var data = Parse(Header, First, "", Second, "");

		Assert.Equal(Day("2027-01-01"), data.First);
		Assert.Equal(Day("2027-01-02"), data.Last);
		Assert.Equal(-0.02, data[Day("2027-01-02")].SunriseRate);
	}

	[Theory]
	[InlineData("date,sunrise", First, Second)]
	[InlineData("", First, Second)]
	[InlineData(Header, First)]
	[InlineData(Header, First, "2027-01-03,08:13:31,16:46:07,1,30756,-0.02,0.97,0.99")]
	[InlineData(Header, Second, First)]
	[InlineData(Header, First, First)]
	[InlineData(Header, First, Second, "2027-01-03,08:13:31")]
	[InlineData(Header, First, Second, "2027-01-03,25:13:31,16:46:07,1,30756,-0.02,0.97,0.99")]
	[InlineData(Header, First, Second, "03.01.2027,08:13:31,16:46:07,1,30756,-0.02,0.97,0.99")]
	[InlineData(Header, First, Second, "2027-01-03,08:13:31,16:46:07,1,30756,-0.02,much,0.99")]
	public void Refuses_broken_data(params string[] lines) =>
		Assert.Throws<InvalidDataException>(() => Parse(lines));

	/// <summary>German (Germany) would read 0.93 as 93.</summary>
	[Fact]
	public void Ignores_the_region_of_the_system() => InCulture("de-DE", () =>
		Assert.Equal(0.93, Parse(Header, First, Second)[Day("2027-01-01")].SunsetRate));

	[Fact]
	public void Slices_include_both_ends()
	{
		var days = Days("2027-01-01", "2027-01-31").Slice(Range("2027-01-10", "2027-01-12"));

		Assert.Equal(3, days.Length);
		Assert.Equal(Day("2027-01-10"), days[0].Date);
		Assert.Equal(Day("2027-01-12"), days[^1].Date);
	}

	[Fact]
	public void Has_no_days_outside()
	{
		var data = Days("2027-01-01", "2027-01-31");

		Assert.False(data.Contains(Day("2026-12-31")));
		Assert.False(data.Contains(Day("2027-02-01")));
		Assert.Throws<ArgumentOutOfRangeException>(() => data[Day("2027-02-01")]);
		Assert.Throws<ArgumentOutOfRangeException>(() => data.Slice(Range("2026-12-31", "2027-01-05")).Length);
		Assert.Throws<ArgumentOutOfRangeException>(() => data.Slice(Range("2027-01-05", "2027-02-01")).Length);
	}

	[Theory]
	[InlineData("2020-05-05", "2027-01-01")]
	[InlineData("2027-01-15", "2027-01-15")]
	[InlineData("2030-05-05", "2027-01-31")]
	public void Clamps_to_the_closest_day(string date, string expected) =>
		Assert.Equal(Day(expected), Days("2027-01-01", "2027-01-31").Clamp(Day(date)));

	private static SunDataSet Parse(params string[] lines) => SunDataSet.Parse(new StringReader(string.Join('\n', lines)));
}
