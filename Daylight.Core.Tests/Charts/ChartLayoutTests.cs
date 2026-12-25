using Daylight.Core.Charts;

namespace Daylight.Core.Tests.Charts;

public class ChartLayoutTests
{
	private static ChartLayout Create(bool values = true, bool rates = true, int days = 366, float width = 1000, float height = 600) =>
		ChartLayout.Create(width, height, days, values, rates);

	[Fact]
	public void Puts_the_dates_between_both_charts()
	{
		var layout = Create();

		Assert.Equal(0, layout.Values!.PanelTop);
		Assert.Equal(layout.Values.PanelBottom, layout.DateBandTop);
		Assert.Equal(layout.DateBandTop + ChartLayout.DateBandHeight, layout.Rates!.PanelTop);
		Assert.Equal(600, layout.Rates.PanelBottom);
	}

	[Fact]
	public void Keeps_the_lines_clear_of_captions_and_edges()
	{
		var layout = Create();

		Assert.Equal((1000, 600), (layout.Width, layout.Height));
		Assert.Equal((ChartLayout.GutterLeft, 1000 - ChartLayout.GutterRight), (layout.PlotLeft, layout.PlotRight));
		foreach (var panel in new[] { layout.Values!, layout.Rates! })
		{
			Assert.Equal(panel.PanelTop + ChartLayout.CaptionHeight, panel.PlotTop);
			Assert.Equal(panel.PanelBottom - ChartLayout.PanelPadding, panel.PlotBottom);
		}
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void A_single_chart_fills_the_space_above_the_dates(bool isValues)
	{
		var layout = Create(values: isValues, rates: !isValues);

		var (shown, hidden) = isValues ? (layout.Values, layout.Rates) : (layout.Rates, layout.Values);
		Assert.Null(hidden);
		Assert.Equal((0, 570), (shown!.PanelTop, shown.PanelBottom));
		Assert.Equal(570, layout.DateBandTop);
		Assert.False(layout.IsEmpty);
	}

	[Fact]
	public void Is_empty_without_charts() => Assert.True(Create(values: false, rates: false).IsEmpty);

	[Fact]
	public void Scales_run_from_bottom_to_top()
	{
		var layout = Create();

		Assert.Equal(layout.Values!.PlotBottom, layout.Values.ToY(0));
		Assert.Equal(layout.Values.PlotTop, layout.Values.ToY(24));
		Assert.Equal((layout.Rates!.PlotTop + layout.Rates.PlotBottom) / 2, layout.Rates.ToY(0), 0.01);
		Assert.True(layout.Rates.ToY(1) < layout.Rates.ToY(-1));
	}

	[Theory]
	[InlineData(2)]
	[InlineData(32)]
	[InlineData(366)]
	public void Finds_the_day_at_every_position_it_is_drawn(int days)
	{
		var layout = Create(days: days);

		Assert.Equal(layout.PlotLeft, layout.XOf(0));
		Assert.Equal(layout.PlotRight, layout.XOf(days - 1));
		for (var i = 0; i < days; i++)
			Assert.Equal(i, layout.IndexAt(layout.XOf(i)));
	}

	[Fact]
	public void Finds_the_closest_day_between_two()
	{
		var layout = Create(days: 32);

		Assert.Equal(4, layout.IndexAt(layout.XOf(4.4)));
		Assert.Equal(5, layout.IndexAt(layout.XOf(4.6)));
	}

	[Fact]
	public void Positions_outside_give_the_first_or_last_day()
	{
		var layout = Create(days: 32);

		Assert.Equal(0, layout.IndexAt(-500));
		Assert.Equal(31, layout.IndexAt(5000));
	}

	[Theory]
	[InlineData(2000)]
	[InlineData(600)]
	[InlineData(300)]
	public void Grid_lines_keep_a_readable_distance_and_include_zero(float height)
	{
		var layout = Create(height: height);

		foreach (var panel in new[] { layout.Values!, layout.Rates! })
		{
			var lines = panel.GridValues().ToList();
			Assert.Contains(0, lines);
			Assert.Equal((panel.Min, panel.Max), (lines[0], lines[^1]));
			Assert.True(panel.ToY(lines[0]) - panel.ToY(lines[1]) >= 24);
		}
	}

	[Theory]
	[InlineData(2000, 2, 1)]
	[InlineData(600, 4, 1)]
	[InlineData(300, 6, 4)]
	public void Grid_gets_finer_with_more_room(float height, double values, double rates)
	{
		var layout = Create(height: height);

		Assert.Equal((values, rates), (layout.Values!.GridStep, layout.Rates!.GridStep));
	}

	[Fact]
	public void Survives_having_no_room()
	{
		var layout = Create(width: 0, height: 0);

		Assert.True(layout.PlotRight > layout.PlotLeft);
		Assert.True(layout.Values!.PlotBottom > layout.Values.PlotTop);
		Assert.InRange(layout.IndexAt(10), 0, 365);
	}

	[Fact]
	public void Needs_two_days() => Assert.Throws<ArgumentOutOfRangeException>(() => Create(days: 1));
}
