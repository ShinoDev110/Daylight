using Daylight.Core.Localization;
using Daylight.Core.Models;
using Daylight.Core.Services;
using Daylight.Core.ViewModels;
using static Daylight.Core.Tests.TestData;

namespace Daylight.Core.Tests.ViewModels;

public class MainViewModelTests
{
	private readonly FakeSettings _settings = new();
	private readonly FakeTime _time = new(NoonOn("2026-12-25"));

	private static DateTimeOffset NoonOn(string date) => new(Day(date).ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);

	private MainViewModel Create(Language language = Language.English, bool isTouch = false) =>
		new(Real, _settings, _time, language, isTouch);

	private static void Select(MainViewModel model, TimeframePreset preset) =>
		model.SelectPresetCommand.Execute(model.Presets.Single(p => p.Preset == preset));

	private static TimeframePreset Selected(MainViewModel model) => Assert.Single(model.Presets, p => p.IsSelected).Preset;

	public class Start : MainViewModelTests
	{
		[Fact]
		public void Shows_today_and_the_year_ahead()
		{
			var model = Create();

			Assert.Equal(Range("2026-12-25", "2027-12-25"), model.Range);
			Assert.Equal(TimeframePreset.OneYear, Selected(model));
			Assert.False(model.IsCustomRange);
			Assert.Equal("Fri, 25 Dec 2026", model.ShownDateText);
			Assert.Equal("Today", model.ShownDateNote);
			Assert.Equal(("08:12:13", "0.34 min later/day"), (model.Sunrise.Value, model.Sunrise.Rate));
			Assert.Equal(("16:39:36", "0.66 min later/day"), (model.Sunset.Value, model.Sunset.Rate));
			Assert.Equal(("8:27:22 h", "0.32 min longer/day"), (model.DayLength.Value, model.DayLength.Rate));
			Assert.False(model.IsPinned);
			Assert.False(model.CanRelease);
			Assert.Equal(Season.Winter, model.Season);
		}

		[Fact]
		public void Shows_all_graphs_and_the_sidebar()
		{
			var model = Create();

			Assert.All(model.Toggles, t => Assert.True(t.IsVisible));
			Assert.Equal((3, 3), (model.ValueToggles.Count(), model.RateToggles.Count()));
			Assert.True(model.IsSidebarOpen);
		}

		/// <summary>The day changes at midnight in Zurich, not at midnight UTC or of the device.</summary>
		[Theory]
		[InlineData("2026-12-24T22:59:00Z", "2026-12-24")]
		[InlineData("2026-12-24T23:00:00Z", "2026-12-25")]
		[InlineData("2026-06-24T21:59:00Z", "2026-06-24")]
		[InlineData("2026-06-24T22:00:00Z", "2026-06-25")]
		public void Uses_the_date_in_Zurich(string now, string expected)
		{
			_time.Now = DateTimeOffset.Parse(now, System.Globalization.CultureInfo.InvariantCulture);

			Assert.Equal(Day(expected), Create().Today);
		}

		[Fact]
		public void Works_after_the_data_has_ended()
		{
			_time.Now = NoonOn("2055-06-01");

			var model = Create();

			Assert.Equal(Range("2049-12-31", "2050-12-31"), model.Range);
			Assert.Equal(model.Range.Start, model.ShownDate);
		}

		[Fact]
		public void Uses_the_language_of_the_system_until_one_is_picked()
		{
			Assert.Equal(Language.German, Create(Language.German).Language);

			_settings.Values["language"] = "English";
			Assert.Equal(Language.English, Create(Language.German).Language);
		}

		[Theory]
		[InlineData("Klingon")]
		[InlineData("7")]
		[InlineData("")]
		public void Ignores_a_broken_saved_language(string saved)
		{
			_settings.Values["language"] = saved;

			Assert.Equal(Language.German, Create(Language.German).Language);
		}
	}

	public class Remembering : MainViewModelTests
	{
		[Fact]
		public void Keeps_language_graphs_and_sidebar()
		{
			var before = Create();
			before.Language = Language.German;
			before.IsSidebarOpen = false;
			before.Toggles[1].IsVisible = false;
			before.Toggles[5].IsVisible = false;

			var after = Create();

			Assert.Equal(Language.German, after.Language);
			Assert.False(after.IsSidebarOpen);
			Assert.Equal([true, false, true, true, true, false], after.Toggles.Select(t => t.IsVisible));
		}

		[Fact]
		public void Shows_a_graph_again_after_ticking_it()
		{
			var before = Create();
			before.Toggles[0].IsVisible = false;
			before.Toggles[0].IsVisible = true;

			Assert.All(Create().Toggles, t => Assert.True(t.IsVisible));
		}

		[Fact]
		public void Forgets_timeframe_and_pinned_day()
		{
			var before = Create();
			Select(before, TimeframePreset.FiveYears);
			before.Pin(Day("2028-01-01"));

			var after = Create();

			Assert.Equal(Range("2026-12-25", "2027-12-25"), after.Range);
			Assert.Null(after.PinnedDate);
		}
	}

	public class Marking : MainViewModelTests
	{
		[Fact]
		public void Hovering_shows_that_day_but_leaves_the_season()
		{
			var model = Create();

			model.Hover(Day("2027-07-01"));

			Assert.Equal("Thu, 1 Jul 2027", model.ShownDateText);
			Assert.Equal("In 188 days", model.ShownDateNote);
			Assert.Equal(Season.Winter, model.Season);
			Assert.Null(model.OtherDate);

			model.Hover(null);
			Assert.Equal(model.Today, model.ShownDate);
		}

		[Fact]
		public void Pinning_keeps_the_day_and_sets_the_season()
		{
			var model = Create();
			model.Hover(Day("2027-07-01"));

			model.Pin(Day("2027-07-01"));
			model.Hover(null);

			Assert.True(model.IsPinned);
			Assert.Equal(Day("2027-07-01"), model.ShownDate);
			Assert.Equal(Season.Summer, model.Season);
			Assert.Equal("Move over the chart to compare", model.ShownDateNote);
			Assert.Equal(("", "", ""), (model.Sunrise.OtherValue, model.Sunrise.OtherRate, model.Sunrise.Difference));
		}

		[Fact]
		public void Hovering_beside_a_pinned_day_compares_both()
		{
			var model = Create();
			model.Pin(Day("2027-03-28"));

			model.Hover(Day("2027-10-31"));

			Assert.Equal(Day("2027-03-28"), model.ShownDate);
			Assert.Equal(Day("2027-10-31"), model.OtherDate);
			Assert.Equal("Comparison: Sun, 31 Oct 2027", model.ShownDateNote);
			Assert.Equal("07:13:43", model.Sunrise.Value);
			Assert.Equal(("07:07:31", "6 min 12 s earlier", "1.50 min later/day"),
				(model.Sunrise.OtherValue, model.Sunrise.Difference, model.Sunrise.OtherRate));
			Assert.Equal(("17:10:39", "2 h 38 min earlier"), (model.Sunset.OtherValue, model.Sunset.Difference));
			Assert.Equal(("10:03:08 h", "2 h 32 min shorter"), (model.DayLength.OtherValue, model.DayLength.Difference));
			Assert.Equal(Season.Spring, model.Season);
		}

		[Fact]
		public void Hovering_the_pinned_day_compares_nothing()
		{
			var model = Create();
			model.Pin(Day("2027-07-01"));

			model.Hover(Day("2027-07-01"));

			Assert.Null(model.OtherDate);
		}

		[Fact]
		public void Releasing_with_a_mouse_goes_back_to_the_day_below_it()
		{
			var model = Create();
			model.Pin(Day("2027-07-01"));
			model.Hover(Day("2027-07-02"));

			model.Release();

			Assert.False(model.IsPinned);
			Assert.Equal(Day("2027-07-02"), model.ShownDate);
			Assert.Equal(Season.Winter, model.Season);
		}

		[Fact]
		public void Releasing_by_touch_goes_back_to_today()
		{
			var model = Create(isTouch: true);
			model.Pin(Day("2027-07-01"));
			Assert.Equal("Drag on the chart to compare", model.ShownDateNote);
			model.Hover(Day("2027-07-02"));

			model.Release();

			Assert.Equal(model.Today, model.ShownDate);
			Assert.False(model.CanRelease);
		}

		/// <summary>A finger leaves the line behind, so there has to be a way to get rid of it.</summary>
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void Only_a_line_left_by_touch_can_be_released_without_pinning(bool isTouch)
		{
			var model = Create(isTouch: isTouch);

			model.Hover(Day("2027-07-01"));

			Assert.Equal(isTouch, model.CanRelease);
		}

		[Fact]
		public void Only_the_markers_are_redrawn()
		{
			var model = Create();
			var (chart, markers) = CountEvents(model);

			model.Hover(Day("2027-07-01"));
			model.Hover(Day("2027-07-01"));
			model.Pin(Day("2027-07-01"));

			Assert.Equal(0, chart());
			Assert.Equal(2, markers());
		}
	}

	public class Stepping : MainViewModelTests
	{
		[Fact]
		public void Pins_the_next_day()
		{
			var model = Create();
			var (chart, _) = CountEvents(model);

			model.StepForwardCommand.Execute(null);

			Assert.Equal(Day("2026-12-26"), model.PinnedDate);
			Assert.Equal(Range("2026-12-25", "2027-12-25"), model.Range);
			Assert.Equal(0, chart());
		}

		[Fact]
		public void Goes_beyond_the_timeframe()
		{
			var model = Create();
			Assert.True(model.StepBackCommand.CanExecute(null));

			model.Pin(model.Range.End);
			Assert.True(model.StepForwardCommand.CanExecute(null));
		}

		[Fact]
		public void Starts_no_comparison_by_itself()
		{
			var model = Create();
			model.Hover(Day("2027-07-01"));
			model.Pin(Day("2027-07-01"));

			model.StepForwardCommand.Execute(null);

			Assert.Null(model.OtherDate);
		}

		[Fact]
		public void Starts_from_the_day_under_the_mouse()
		{
			var model = Create();
			model.Hover(Day("2027-07-01"));

			model.StepForwardCommand.Execute(null);

			Assert.Equal(Day("2027-07-02"), model.PinnedDate);
		}

		/// <summary>The dates for a custom timeframe would otherwise appear and push the buttons away.</summary>
		[Fact]
		public void Slides_the_timeframe_and_keeps_its_length_selected()
		{
			var model = Create();

			model.StepBackCommand.Execute(null);

			Assert.Equal(Day("2026-12-24"), model.PinnedDate);
			Assert.Equal(Range("2026-12-24", "2027-12-24"), model.Range);
			Assert.Equal(TimeframePreset.OneYear, Selected(model));
			Assert.Equal("24 Dec 2026", model.RangeStartText);
		}

		[Fact]
		public void Keeps_the_comparison()
		{
			var model = Create();
			model.Pin(Day("2027-01-10"));
			model.Hover(Day("2027-06-21"));

			model.StepForwardCommand.Execute(null);

			Assert.Equal((Day("2027-01-11"), Day("2027-06-21")), (model.PinnedDate, model.OtherDate));
		}

		[Fact]
		public void Drops_a_comparison_that_slides_out_of_the_timeframe()
		{
			var model = Create();
			model.Pin(model.Range.Start);
			model.Hover(model.Range.End);

			model.StepBackCommand.Execute(null);

			Assert.Null(model.OtherDate);
			Assert.Null(model.HoverDate);
		}

		[Theory]
		[InlineData("2020-01-01", false, true)]
		[InlineData("2020-01-02", true, true)]
		[InlineData("2050-12-31", true, false)]
		public void Stops_at_the_ends_of_the_data(string date, bool canGoBack, bool canGoForward)
		{
			var model = Create();

			model.ShowDate(Day(date));

			Assert.Equal(canGoBack, model.StepBackCommand.CanExecute(null));
			Assert.Equal(canGoForward, model.StepForwardCommand.CanExecute(null));
		}

		[Fact]
		public void Tells_the_buttons_when_the_day_changes()
		{
			var model = Create();
			var (back, forward) = (0, 0);
			model.StepBackCommand.CanExecuteChanged += (_, _) => back++;
			model.StepForwardCommand.CanExecuteChanged += (_, _) => forward++;

			model.Pin(Day("2027-07-01"));

			Assert.Equal((1, 1), (back, forward));
		}
	}

	public class ChoosingDates : MainViewModelTests
	{
		[Fact]
		public void Showing_a_day_inside_keeps_the_timeframe()
		{
			var model = Create();

			model.ShowDate(Day("2027-05-05"));

			Assert.Equal(Day("2027-05-05"), model.PinnedDate);
			Assert.Equal(Range("2026-12-25", "2027-12-25"), model.Range);
		}

		[Fact]
		public void Showing_a_day_outside_moves_the_timeframe_around_it()
		{
			var model = Create();

			model.ShowDate(Day("2040-07-01"));

			Assert.Equal(Day("2040-07-01"), model.PinnedDate);
			Assert.Equal(365, model.Range.Span);
			Assert.InRange(Day("2040-07-01").DayNumber - model.Range.Start.DayNumber, 182, 183);
			Assert.Equal(TimeframePreset.OneYear, Selected(model));
		}

		/// <summary>Letting go for a moment would flash the colours of another season.</summary>
		[Fact]
		public void Showing_a_day_outside_never_lets_go_of_the_pin()
		{
			var model = Create();
			model.Pin(Day("2027-07-01"));
			var changes = new List<string?>();
			model.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

			model.ShowDate(Day("2030-07-01"));

			Assert.DoesNotContain(nameof(MainViewModel.IsPinned), changes);
			Assert.DoesNotContain(nameof(MainViewModel.Season), changes);
		}

		[Theory]
		[InlineData(TimeframePreset.OneMonth, "2027-01-25")]
		[InlineData(TimeframePreset.OneYear, "2027-12-25")]
		[InlineData(TimeframePreset.FiveYears, "2031-12-25")]
		public void Presets_start_today(TimeframePreset preset, string end)
		{
			var model = Create();
			model.ShowDate(Day("2040-07-01"));

			Select(model, preset);

			Assert.Equal(Range("2026-12-25", end), model.Range);
			Assert.Equal(preset, Selected(model));
		}

		[Theory]
		[InlineData("2027-01-10", true)]
		[InlineData("2027-07-01", false)]
		public void A_pin_survives_only_inside_the_new_timeframe(string pinned, bool survives)
		{
			var model = Create();
			model.Pin(Day(pinned));

			Select(model, TimeframePreset.OneMonth);

			Assert.Equal(survives, model.IsPinned);
		}

		[Fact]
		public void A_preset_hides_the_custom_dates()
		{
			var model = Create();
			Select(model, TimeframePreset.Custom);

			Select(model, TimeframePreset.OneMonth);

			Assert.False(model.IsCustomRange);
		}

		[Fact]
		public void A_new_timeframe_forgets_the_hovered_day()
		{
			var model = Create();
			model.Hover(Day("2027-07-01"));

			Select(model, TimeframePreset.OneMonth);

			Assert.Equal(model.Today, model.ShownDate);
		}

		[Fact]
		public void Changing_a_date_makes_the_timeframe_custom()
		{
			var (byStart, byEnd) = (Create(), Create());

			byStart.SetRangeStart(Day("2027-02-01"));
			byEnd.SetRangeEnd(Day("2027-02-01"));

			Assert.Equal((TimeframePreset.Custom, TimeframePreset.Custom), (Selected(byStart), Selected(byEnd)));
		}

		[Fact]
		public void Custom_offers_the_current_timeframe_for_editing()
		{
			var model = Create();

			Select(model, TimeframePreset.Custom);

			Assert.True(model.IsCustomRange);
			Assert.Equal(("25 Dec 2026", "25 Dec 2027"), (model.RangeStartText, model.RangeEndText));

			model.SetRangeStart(Day("2027-02-01"));
			model.SetRangeEnd(Day("2027-03-01"));
			Assert.Equal(Range("2027-02-01", "2027-03-01"), model.Range);
			Assert.Equal(("1 Feb 2027", "1 Mar 2027"), (model.RangeStartText, model.RangeEndText));
			Assert.Equal("Mon, 1 Feb 2027", model.ShownDateText);
		}
	}

	public class NewDay : MainViewModelTests
	{
		[Fact]
		public void Moves_the_timeframe_along()
		{
			var model = Create();
			_time.Now = NoonOn("2026-12-26");

			model.RefreshToday();

			Assert.Equal(Range("2026-12-26", "2027-12-26"), model.Range);
			Assert.Equal(("Sat, 26 Dec 2026", "Today"), (model.ShownDateText, model.ShownDateNote));
		}

		[Fact]
		public void Moves_along_with_a_pin_that_stays_inside()
		{
			var model = Create();
			model.Pin(Day("2027-07-01"));
			_time.Now = NoonOn("2026-12-26");

			model.RefreshToday();

			Assert.Equal(Day("2027-07-01"), model.PinnedDate);
			Assert.Equal(Range("2026-12-26", "2027-12-26"), model.Range);
		}

		[Fact]
		public void Never_loses_the_pinned_day()
		{
			var model = Create();
			model.Pin(model.Today);
			_time.Now = NoonOn("2026-12-26");

			model.RefreshToday();

			Assert.Equal(Day("2026-12-25"), model.PinnedDate);
			Assert.Equal(Range("2026-12-25", "2027-12-25"), model.Range);
			Assert.Equal(Day("2026-12-26"), model.Today);
		}

		[Fact]
		public void Leaves_a_moved_or_custom_timeframe_alone()
		{
			var moved = Create();
			moved.ShowDate(Day("2040-07-01"));
			var custom = Create();
			Select(custom, TimeframePreset.Custom);
			var (movedRange, customRange) = (moved.Range, custom.Range);
			var (chart, _) = CountEvents(custom);
			_time.Now = NoonOn("2026-12-26");

			moved.RefreshToday();
			custom.RefreshToday();

			Assert.Equal(movedRange, moved.Range);
			Assert.Equal(customRange, custom.Range);
			Assert.Equal(("Sat, 26 Dec 2026", "Today"), (custom.ShownDateText, custom.ShownDateNote));
			Assert.Equal(1, chart());
		}

		[Fact]
		public void Redraws_only_when_the_day_changed()
		{
			var model = Create();
			var (chart, _) = CountEvents(model);

			model.RefreshToday();
			Assert.Equal(0, chart());

			_time.Now = NoonOn("2026-12-26");
			model.RefreshToday();
			Assert.Equal(1, chart());
		}
	}

	public class Switching : MainViewModelTests
	{
		[Fact]
		public void Changing_the_language_updates_every_text()
		{
			var model = Create();
			model.Pin(Day("2027-03-28"));
			model.Hover(Day("2027-10-31"));

			model.Language = Language.German;

			Assert.Equal("So, 28.03.2027", model.ShownDateText);
			Assert.Equal("Vergleich: So, 31.10.2027", model.ShownDateNote);
			Assert.Equal("25.12.2026", model.RangeStartText);
			Assert.Equal(("Aufgang", "2.01 min früher/Tag", "6 min 12 s früher"), (model.Sunrise.Title, model.Sunrise.Rate, model.Sunrise.Difference));
			Assert.Equal(("Untergang", "Tageslänge"), (model.Sunset.Title, model.DayLength.Title));
			Assert.Equal(["1 Monat", "1 Jahr", "5 Jahre", "Zeitraum"], model.Presets.Select(p => p.Label));
			Assert.Equal(["Sonnenaufgang", "Sonnenuntergang", "Tageslänge"], model.ValueToggles.Select(t => t.Label));
			Assert.Equal(["Sonnenaufgang", "Sonnenuntergang", "Tageslänge"], model.RateToggles.Select(t => t.Label));
		}

		[Fact]
		public void Changing_the_language_redraws_and_reports_it_once()
		{
			var model = Create();
			var (chart, _) = CountEvents(model);
			var reported = 0;
			model.PropertyChanged += (_, e) => reported += e.PropertyName == nameof(MainViewModel.Language) ? 1 : 0;

			model.Language = Language.English;
			Assert.Equal((0, 0), (chart(), reported));

			model.Language = Language.German;
			Assert.Equal((1, 1), (chart(), reported));
		}

		[Fact]
		public void Hiding_a_graph_redraws_but_keeps_its_value()
		{
			var model = Create();
			var (chart, _) = CountEvents(model);

			foreach (var toggle in model.Toggles)
				toggle.IsVisible = false;

			Assert.Equal(6, chart());
			Assert.Equal("08:12:13", model.Sunrise.Value);
		}
	}

	private static (Func<int> Chart, Func<int> Markers) CountEvents(MainViewModel model)
	{
		var (chart, markers) = (0, 0);
		model.ChartChanged += (_, _) => chart++;
		model.MarkersChanged += (_, _) => markers++;
		return (() => chart, () => markers);
	}
}
