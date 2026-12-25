using Daylight.Core.Models;
using static Daylight.Core.Tests.TestData;

namespace Daylight.Core.Tests.Models;

public class DateRangeTests
{
	[Fact]
	public void Counts_both_ends()
	{
		var range = Range("2028-02-28", "2028-03-01");

		Assert.Equal(2, range.Span);
		Assert.Equal(3, range.DayCount);
	}

	[Theory]
	[InlineData("2027-01-01", false)]
	[InlineData("2027-01-02", true)]
	[InlineData("2027-01-05", true)]
	[InlineData("2027-01-06", false)]
	public void Contains_its_first_and_last_day(string date, bool expected) =>
		Assert.Equal(expected, Range("2027-01-02", "2027-01-05").Contains(Day(date)));

	[Theory]
	[InlineData("2027-01-02", "2027-01-02")]
	[InlineData("2027-01-02", "2027-01-01")]
	public void Needs_the_end_after_the_start(string start, string end) =>
		Assert.Throws<ArgumentException>(() => new DateRange(Day(start), Day(end)));
}
