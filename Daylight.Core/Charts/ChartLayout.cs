namespace Daylight.Core.Charts;

/// <summary>One chart: its panel, the area inside for the lines, and its vertical scale.</summary>
public sealed record ChartPanel(
	float PanelTop,
	float PanelBottom,
	float PlotTop,
	float PlotBottom,
	double Min,
	double Max,
	double GridStep)
{
	public float ToY(double value) => (float)(PlotBottom - (value - Min) / (Max - Min) * (PlotBottom - PlotTop));

	public IEnumerable<double> GridValues()
	{
		for (var value = Min; value <= Max; value += GridStep)
			yield return value;
	}
}

/// <summary>
/// Places both charts and the date labels. Both charts share one horizontal scale, so a date is always at the same x.
/// </summary>
public sealed class ChartLayout
{
	public const float GutterLeft = 48;
	public const float GutterRight = 18;
	public const float CaptionHeight = 38;
	public const float PanelPadding = 14;
	public const float DateBandHeight = 30;

	private const float MinGridSpacing = 24;

	private ChartLayout(float width, float height, int dayCount)
	{
		Width = width;
		Height = height;
		LastIndex = dayCount - 1;
		PlotLeft = GutterLeft;
		PlotRight = Math.Max(width - GutterRight, GutterLeft + 1);
	}

	public float Width { get; }

	public float Height { get; }

	/// <summary>Index of the last day; the first one has index 0.</summary>
	public int LastIndex { get; }

	public float PlotLeft { get; }

	public float PlotRight { get; }

	/// <summary>The upper chart, or null if it is hidden.</summary>
	public ChartPanel? Values { get; private init; }

	/// <summary>The lower chart, or null if it is hidden.</summary>
	public ChartPanel? Rates { get; private init; }

	/// <summary>Top of the strip with the date labels: between two charts, or below a single one.</summary>
	public float DateBandTop { get; private init; }

	public bool IsEmpty => Values is null && Rates is null;

	public static ChartLayout Create(float width, float height, int dayCount, bool showValues, bool showRates)
	{
		if (dayCount < 2)
			throw new ArgumentOutOfRangeException(nameof(dayCount), dayCount, "A chart needs at least two days.");

		var panels = Math.Max(height - DateBandHeight, 0);
		var valuesHeight = showRates ? MathF.Round(panels * 0.56f) : panels;
		var ratesTop = showValues ? valuesHeight + DateBandHeight : 0;
		var ratesHeight = showValues ? panels - valuesHeight : panels;

		return new ChartLayout(width, height, dayCount)
		{
			Values = showValues ? CreatePanel(0, valuesHeight, 0, 24, [2, 4, 6, 12]) : null,
			Rates = showRates ? CreatePanel(ratesTop, ratesHeight, -4, 4, [1, 2, 4]) : null,
			DateBandTop = showValues ? valuesHeight : panels,
		};
	}

	public float XOf(double dayIndex) => (float)(PlotLeft + dayIndex / LastIndex * (PlotRight - PlotLeft));

	/// <summary>The day closest to a horizontal position; positions outside give the first or last day.</summary>
	public int IndexAt(float x) =>
		(int)Math.Clamp(Math.Round((x - PlotLeft) / (double)(PlotRight - PlotLeft) * LastIndex), 0, LastIndex);

	private static ChartPanel CreatePanel(float top, float height, double min, double max, double[] steps)
	{
		var plotTop = top + CaptionHeight;
		var plotBottom = Math.Max(top + height - PanelPadding, plotTop + 1);
		var step = steps.FirstOrDefault(s => (plotBottom - plotTop) * s / (max - min) >= MinGridSpacing, steps[^1]);
		return new ChartPanel(top, top + height, plotTop, plotBottom, min, max, step);
	}
}
