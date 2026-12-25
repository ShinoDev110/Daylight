using Daylight.Core.Services;
using static Daylight.Core.Tests.TestData;

namespace Daylight.Core.Tests.Services;

public class SeasonsTests
{
	/// <summary>Published dates of the equinoxes and solstices, in Zurich time.</summary>
	[Theory]
	[InlineData(2024, "03-20", "06-20", "09-22", "12-21")]
	[InlineData(2025, "03-20", "06-21", "09-22", "12-21")]
	[InlineData(2026, "03-20", "06-21", "09-23", "12-21")]
	[InlineData(2027, "03-20", "06-21", "09-23", "12-22")]
	// Years in which one of them is still on the day before in UTC
	[InlineData(2030, "03-20", "06-21", "09-23", "12-21")]
	[InlineData(2044, "03-20", "06-20", "09-22", "12-21")]
	[InlineData(2045, "03-20", "06-21", "09-22", "12-21")]
	[InlineData(2047, "03-20", "06-21", "09-23", "12-22")]
	public void Start_on_the_published_days(int year, string spring, string summer, string autumn, string winter)
	{
		Assert.Equal(Day($"{year}-{spring}"), Seasons.FirstDay(Season.Spring, year));
		Assert.Equal(Day($"{year}-{summer}"), Seasons.FirstDay(Season.Summer, year));
		Assert.Equal(Day($"{year}-{autumn}"), Seasons.FirstDay(Season.Autumn, year));
		Assert.Equal(Day($"{year}-{winter}"), Seasons.FirstDay(Season.Winter, year));
	}

	[Theory]
	[InlineData("2027-01-01", Season.Winter)]
	[InlineData("2027-03-19", Season.Winter)]
	[InlineData("2027-03-20", Season.Spring)]
	[InlineData("2027-06-20", Season.Spring)]
	[InlineData("2027-06-21", Season.Summer)]
	[InlineData("2027-09-22", Season.Summer)]
	[InlineData("2027-09-23", Season.Autumn)]
	[InlineData("2027-12-21", Season.Autumn)]
	[InlineData("2027-12-22", Season.Winter)]
	[InlineData("2027-12-31", Season.Winter)]
	public void Change_on_their_first_day(string date, Season expected) => Assert.Equal(expected, Seasons.Of(Day(date)));
}
