using System.Reflection;
using Daylight.Core.Localization;

namespace Daylight.Core.Tests.Localization;

public class TextsTests
{
	public static TheoryData<Language> Languages => [.. Enum.GetValues<Language>()];

	[Theory]
	[MemberData(nameof(Languages))]
	public void Are_complete(Language language)
	{
		var texts = Texts.For(language);

		Assert.Equal(language, texts.Language);
		Assert.Equal((7, 12, 12), (texts.Weekdays.Length, texts.Months.Length, texts.ShortMonths.Length));
		Assert.All(AllOf(texts), t => Assert.False(string.IsNullOrWhiteSpace(t)));
	}

	[Theory]
	[MemberData(nameof(Languages))]
	public void Name_the_months_in_order(Language language)
	{
		var texts = Texts.For(language);

		Assert.All(texts.Months.Zip(texts.ShortMonths), m => Assert.StartsWith(m.Second, m.First));
	}

	[Fact]
	public void Name_the_weekdays_from_Sunday_on()
	{
		Assert.Equal(["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"], Texts.English.Weekdays);
		Assert.Equal(["So", "Mo", "Di", "Mi", "Do", "Fr", "Sa"], Texts.German.Weekdays);
	}

	/// <summary>Mostly read out by screen readers, so a mix-up would go unseen.</summary>
	[Theory]
	[MemberData(nameof(Languages))]
	public void Tell_opposites_apart(Language language)
	{
		var texts = Texts.For(language);

		Assert.Equal(6, new[] { texts.PreviousDay, texts.NextDay, texts.PreviousMonth, texts.NextMonth, texts.Shown, texts.Hidden }.Distinct().Count());
	}

	[Theory]
	[MemberData(nameof(Languages))]
	public void Have_a_place_for_the_value(Language language)
	{
		var texts = Texts.For(language);

		Assert.All([texts.DaysAhead, texts.DaysAgo, texts.Comparison], t => Assert.Contains("{0}", t));
	}

	[Fact]
	public void German_uses_Swiss_spelling() => Assert.All(AllOf(Texts.German), t => Assert.DoesNotContain("ß", t));

	private static IEnumerable<string> AllOf(Texts texts) => typeof(Texts)
		.GetProperties(BindingFlags.Public | BindingFlags.Instance)
		.SelectMany(p => p.GetValue(texts) switch
		{
			string text => [text],
			string[] list => list,
			_ => Array.Empty<string>(),
		});
}
