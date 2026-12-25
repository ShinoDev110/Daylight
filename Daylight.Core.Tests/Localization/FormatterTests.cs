using Daylight.Core.Charts;
using Daylight.Core.Localization;
using Daylight.Core.Models;
using static Daylight.Core.Tests.TestData;

namespace Daylight.Core.Tests.Localization;

public class FormatterTests
{
	private static readonly Formatter English = new(Texts.English);
	private static readonly Formatter German = new(Texts.German);

	[Fact]
	public void Writes_dates()
	{
		Assert.Equal("Sun, 7 Mar 2027", English.Date(Day("2027-03-07")));
		Assert.Equal("So, 07.03.2027", German.Date(Day("2027-03-07")));
	}

	[Theory]
	[InlineData("2027-01-10", "Today", "Heute")]
	[InlineData("2027-01-11", "Tomorrow", "Morgen")]
	[InlineData("2027-01-09", "Yesterday", "Gestern")]
	[InlineData("2027-01-12", "In 2 days", "In 2 Tagen")]
	[InlineData("2026-01-10", "365 days ago", "Vor 365 Tagen")]
	public void Names_the_distance_to_today(string date, string english, string german)
	{
		Assert.Equal(english, English.RelativeDay(Day(date), Day("2027-01-10")));
		Assert.Equal(german, German.RelativeDay(Day(date), Day("2027-01-10")));
	}

	[Fact]
	public void Writes_times_and_lengths()
	{
		Assert.Equal("08:02:03", English.Value(SunMetric.Sunrise, new TimeSpan(8, 2, 3)));
		Assert.Equal("21:25:00", English.Value(SunMetric.Sunset, new TimeSpan(21, 25, 0)));
		Assert.Equal("8:27:02 h", English.Value(SunMetric.DayLength, new TimeSpan(8, 27, 2)));
	}

	[Theory]
	[InlineData(SunMetric.Sunrise, 1.5, "1.50 min later/day", "1.50 min später/Tag")]
	[InlineData(SunMetric.Sunrise, -2.008, "2.01 min earlier/day", "2.01 min früher/Tag")]
	[InlineData(SunMetric.Sunset, 0.005, "0.01 min later/day", "0.01 min später/Tag")]
	[InlineData(SunMetric.DayLength, 3.418, "3.42 min longer/day", "3.42 min länger/Tag")]
	[InlineData(SunMetric.DayLength, -3.1, "3.10 min shorter/day", "3.10 min kürzer/Tag")]
	[InlineData(SunMetric.DayLength, 0.004, "No change", "Unverändert")]
	[InlineData(SunMetric.Sunrise, -0.004, "No change", "Unverändert")]
	public void Writes_rates_with_a_direction(SunMetric metric, double rate, string english, string german)
	{
		Assert.Equal(english, English.Rate(metric, rate));
		Assert.Equal(german, German.Rate(metric, rate));
	}

	[Theory]
	[InlineData(SunMetric.Sunrise, "06:00:00", "06:00:00", "Same")]
	[InlineData(SunMetric.Sunrise, "06:00:00", "06:00:42", "42 s later")]
	[InlineData(SunMetric.Sunset, "18:05:00", "18:00:00", "5 min 0 s earlier")]
	[InlineData(SunMetric.Sunset, "18:00:00", "18:59:59", "59 min 59 s later")]
	[InlineData(SunMetric.DayLength, "08:00:00", "09:00:00", "1 h 0 min longer")]
	// Rounded to whole minutes from an hour on
	[InlineData(SunMetric.DayLength, "14:17:16", "13:15:25", "1 h 2 min shorter")]
	[InlineData(SunMetric.Sunrise, "05:00:00", "06:59:40", "2 h 0 min later")]
	public void Compares_with_a_reference(SunMetric metric, string reference, string other, string expected) =>
		Assert.Equal(expected, English.Difference(metric, TimeSpan.Parse(reference), TimeSpan.Parse(other)));

	[Fact]
	public void Writes_axis_labels()
	{
		Assert.Equal(["0", "+2", "\u22122"], new[] { 0.0, 2, -2 }.Select(v => English.Axis(v, signed: true)));
		Assert.Equal("12", English.Axis(12, signed: false));
	}

	[Theory]
	[InlineData(DateTickUnit.Day, false, "7 Mar", "7. Mär")]
	[InlineData(DateTickUnit.Month, false, "Mar", "Mär")]
	[InlineData(DateTickUnit.Month, true, "Mar 2027", "Mär 2027")]
	[InlineData(DateTickUnit.Year, true, "2027", "2027")]
	public void Writes_date_labels(DateTickUnit unit, bool showYear, string english, string german)
	{
		var tick = new DateTick(Day("2027-03-07"), unit, showYear);

		Assert.Equal(english, English.Tick(tick));
		Assert.Equal(german, German.Tick(tick));
	}

	/// <summary>Arabic (Saudi Arabia) uses another calendar, and German (Germany) a decimal comma.</summary>
	[Theory]
	[InlineData("ar-SA")]
	[InlineData("de-DE")]
	public void Ignores_the_region_of_the_system(string culture) => InCulture(culture, () =>
	{
		Assert.Equal("So, 07.03.2027", German.Date(Day("2027-03-07")));
		Assert.Equal("7 Mar 2027", English.ShortDate(Day("2027-03-07")));
		Assert.Equal("1.50 min later/day", English.Rate(SunMetric.Sunrise, 1.5));
		Assert.Equal("In 2 days", English.RelativeDay(Day("2027-01-12"), Day("2027-01-10")));
	});
}
