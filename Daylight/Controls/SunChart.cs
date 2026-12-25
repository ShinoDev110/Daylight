using Daylight.Core.Charts;
using Daylight.Core.Models;
using Daylight.Core.ViewModels;

namespace Daylight.Controls;

/// <summary>
/// Both charts with their shared date labels and marker lines.
/// The lines and the markers are separate layers, so moving the mouse only redraws the markers.
/// </summary>
public sealed class SunChart : Grid
{
	/// <summary>Room for one date label.</summary>
	private const float TickSpacing = 62;
	/// <summary>Moving further than this while pressed is a drag, not a tap.</summary>
	private const float TapDistance = 8;
	/// <summary>How close to the pinned line a tap has to be to release it.</summary>
	private const float TouchReach = 22;
	private const float MouseReach = 7;

	private readonly GraphicsView _lines = new() { InputTransparent = true };
	private readonly GraphicsView _markers = new();
	private readonly bool _isTouch = DeviceInfo.Platform == DevicePlatform.Android;

	private MainViewModel? _model;
	private ChartLayout? _layout;
	private PointF _pressPoint;
	private bool _isTap;

	public SunChart()
	{
		Add(_lines);
		Add(_markers);

		_markers.StartHoverInteraction += (_, e) => HoverAt(e.Touches[0]);
		_markers.MoveHoverInteraction += (_, e) => HoverAt(e.Touches[0]);
		_markers.EndHoverInteraction += (_, _) => _model?.Hover(null);
		// A second finger also starts an interaction, but isn't a tap.
		_markers.StartInteraction += (_, e) => (_pressPoint, _isTap) = (e.Touches[0], e.Touches.Length == 1);
		_markers.DragInteraction += (_, e) => DragTo(e.Touches[0]);
		_markers.EndInteraction += (_, e) => Release(e.IsInsideBounds);
	}

	/// <summary>Connects the charts to the data they show. Call once.</summary>
	public void Attach(MainViewModel model)
	{
		_model = model;
		var lines = new LinesDrawable(model, GetLayout);
		_lines.Drawable = lines;
		_markers.Drawable = new MarkersDrawable(model, GetLayout, lines.OpacityOf);

		model.ChartChanged += (_, _) =>
		{
			_layout = null;
			FadeLines(lines);
			Redraw();
		};
		model.MarkersChanged += (_, _) => _markers.Invalidate();
	}

	/// <summary>Fades graphs in or out if some were just shown or hidden.</summary>
	private void FadeLines(LinesDrawable lines)
	{
		if (!lines.StartFade())
			return;

		new Animation(p =>
		{
			lines.Fade((float)p);
			Redraw();
		}).Commit(this, "fade", 16, 220, Easing.CubicOut);
	}

	private void Redraw()
	{
		_lines.Invalidate();
		_markers.Invalidate();
	}

	/// <summary>The layout for the current size, shared by both layers and only calculated when something changed.</summary>
	private ChartLayout GetLayout(float width, float height)
	{
		if (_layout is null || _layout.Width != width || _layout.Height != height)
		{
			_layout = ChartLayout.Create(
				width,
				height,
				_model!.Range.DayCount,
				_model.ValueToggles.Any(t => t.IsVisible),
				_model.RateToggles.Any(t => t.IsVisible));
		}

		return _layout;
	}

	/// <summary>The date at a position, or null while there is no chart.</summary>
	private DateOnly? DateAt(PointF point) => _model is null || _layout is null || _layout.IsEmpty
		? null
		: _model.Range.Start.AddDays(_layout.IndexAt(point.X));

	private void HoverAt(PointF point)
	{
		if (!_isTouch)
			_model?.Hover(DateAt(point));
	}

	/// <summary>Moves the line with the finger, once it has moved too far for a tap.</summary>
	private void DragTo(PointF point)
	{
		if (_isTap && point.Distance(_pressPoint) < TapDistance)
			return;

		_isTap = false;
		_model?.Hover(DateAt(point));
	}

	/// <summary>A tap pins the day, or releases the pinned day if it was close to its line.</summary>
	private void Release(bool isInside)
	{
		if (!_isTap || !isInside || _model is null || DateAt(_pressPoint) is not { } date)
			return;

		if (_model.PinnedDate is { } pinned
			&& (date == pinned || Math.Abs(XOf(pinned) - _pressPoint.X) <= (_isTouch ? TouchReach : MouseReach)))
			_model.Release();
		else
			_model.Pin(date);
	}

	private float XOf(DateOnly date) => _layout!.XOf(date.DayNumber - _model!.Range.Start.DayNumber);

	/// <summary>The panels, scales and lines.</summary>
	private sealed class LinesDrawable(MainViewModel model, Func<float, float, ChartLayout> getLayout) : IDrawable
	{
		/// <summary>Distance between two points of a line; closer ones wouldn't be visible.</summary>
		private const float PointSpacing = 1.5f;

		private readonly Dictionary<SunSeries, (float From, float To)> _fades =
			model.Toggles.ToDictionary(t => t.Series, t => (Target(t), Target(t)));

		private readonly Dictionary<SunSeries, PathF> _paths = [];
		private float _progress = 1;
		private ChartLayout? _pathLayout;

		/// <summary>How visible a graph is right now, from 0 to 1.</summary>
		public float OpacityOf(SunSeries series)
		{
			var (from, to) = _fades[series];
			return from + (to - from) * _progress;
		}

		/// <summary>Starts fading the lines that were just shown or hidden; false if there are none.</summary>
		public bool StartFade()
		{
			if (model.Toggles.All(t => _fades[t.Series].To == Target(t)))
				return false;

			foreach (var toggle in model.Toggles)
				_fades[toggle.Series] = (OpacityOf(toggle.Series), Target(toggle));
			_progress = 0;
			return true;
		}

		public void Fade(float progress) => _progress = progress;

		public void Draw(ICanvas canvas, RectF bounds)
		{
			var layout = getLayout(bounds.Width, bounds.Height);
			if (layout.IsEmpty)
			{
				canvas.FontSize = 15;
				canvas.FontColor = Theme.TextOnGlow;
				canvas.DrawString(model.Texts.EmptyHint, bounds, HorizontalAlignment.Center, VerticalAlignment.Center);
				return;
			}

			if (_pathLayout != layout)
			{
				_paths.Clear();
				_pathLayout = layout;
			}

			var texts = model.Texts;
			DrawPanel(canvas, layout, layout.Values, texts.ValuesHeading, texts.ValuesUnit, isRate: false);
			DrawPanel(canvas, layout, layout.Rates, texts.RatesHeading, texts.RatesUnit, isRate: true);
			DrawDateLines(canvas, layout);
			DrawToday(canvas, layout);
			foreach (var toggle in model.Toggles)
				DrawSeries(canvas, layout, toggle.Series);
		}

		private static float Target(SeriesToggle toggle) => toggle.IsVisible ? 1 : 0;

		private void DrawPanel(ICanvas canvas, ChartLayout layout, ChartPanel? panel, string heading, string unit, bool isRate)
		{
			if (panel is null)
				return;

			canvas.FillColor = Theme.ChartPanel;
			canvas.FillRoundedRectangle(0, panel.PanelTop, layout.Width, panel.PanelBottom - panel.PanelTop, 18);

			canvas.Font = Microsoft.Maui.Graphics.Font.DefaultBold;
			canvas.FontSize = 13;
			canvas.FontColor = Theme.Text;
			canvas.DrawString(heading, 16, panel.PanelTop + 21, HorizontalAlignment.Left);
			canvas.Font = Microsoft.Maui.Graphics.Font.Default;
			canvas.FontSize = 11;
			canvas.FontColor = Theme.MutedText;
			canvas.DrawString(unit, layout.PlotRight, panel.PanelTop + 21, HorizontalAlignment.Right);

			foreach (var value in panel.GridValues())
			{
				var y = panel.ToY(value);
				var isZeroLine = isRate && value == 0;
				canvas.StrokeColor = isZeroLine ? Theme.ZeroLine : Theme.GridLine;
				canvas.StrokeSize = isZeroLine ? 1.5f : 1;
				canvas.DrawLine(layout.PlotLeft, y, layout.PlotRight, y);
				canvas.DrawString(model.Format.Axis(value, signed: isRate), layout.PlotLeft - 10, y + 4, HorizontalAlignment.Right);
			}
		}

		/// <summary>Draws one graph: a wide, faint line as a glow with the actual line on top.</summary>
		private void DrawSeries(ICanvas canvas, ChartLayout layout, SunSeries series)
		{
			var opacity = OpacityOf(series);
			var panel = series.IsRate ? layout.Rates : layout.Values;
			if (panel is null || opacity <= 0)
				return;

			if (!_paths.TryGetValue(series, out var path))
				_paths[series] = path = CreatePath(layout, panel, series);

			var color = Theme.Of(series.Metric);
			canvas.StrokeLineJoin = LineJoin.Round;
			canvas.StrokeLineCap = LineCap.Round;
			canvas.StrokeColor = color.WithAlpha(0.14f * opacity);
			canvas.StrokeSize = 8;
			canvas.DrawPath(path);
			canvas.StrokeColor = color.WithAlpha(opacity);
			canvas.StrokeSize = 2.4f;
			canvas.DrawPath(path);
		}

		private PathF CreatePath(ChartLayout layout, ChartPanel panel, SunSeries series)
		{
			var maxPoints = (int)((layout.PlotRight - layout.PlotLeft) / PointSpacing);
			var path = new PathF();
			foreach (var point in SeriesSampler.Sample(model.Data.Slice(model.Range), series, maxPoints))
			{
				var (x, y) = (layout.XOf(point.Index), panel.ToY(point.Value));
				if (path.Count == 0)
					path.MoveTo(x, y);
				else
					path.LineTo(x, y);
			}

			return path;
		}

		private void DrawDateLines(ICanvas canvas, ChartLayout layout)
		{
			foreach (var tick in TicksOf(model, layout))
			{
				var x = layout.XOf(tick.Date.DayNumber - model.Range.Start.DayNumber);
				canvas.StrokeColor = Theme.GridLine;
				canvas.StrokeSize = 1;
				foreach (var panel in new[] { layout.Values, layout.Rates }.OfType<ChartPanel>())
					canvas.DrawLine(x, panel.PlotTop, x, panel.PlotBottom);
			}
		}

		/// <summary>The dotted line at the current day.</summary>
		private void DrawToday(ICanvas canvas, ChartLayout layout)
		{
			if (!model.Range.Contains(model.Today))
				return;

			var x = layout.XOf(model.Today.DayNumber - model.Range.Start.DayNumber);
			var panels = new[] { layout.Values, layout.Rates }.OfType<ChartPanel>().ToList();
			canvas.StrokeColor = Theme.MutedText;
			canvas.StrokeSize = 1.4f;
			canvas.StrokeDashPattern = [1.5f, 3];
			foreach (var panel in panels)
				canvas.DrawLine(x, panel.PlotTop, x, panel.PlotBottom);
			canvas.StrokeDashPattern = null;
		}
	}

	/// <summary>The date labels that fit below the charts.</summary>
	private static IReadOnlyList<DateTick> TicksOf(MainViewModel model, ChartLayout layout) =>
		DateTicks.Create(model.Range, (int)((layout.PlotRight - layout.PlotLeft) / TickSpacing));

	/// <summary>The date labels, and the pinned and the moving line with dots on every graph.</summary>
	private sealed class MarkersDrawable(
		MainViewModel model,
		Func<float, float, ChartLayout> getLayout,
		Func<SunSeries, float> opacityOf) : IDrawable
	{
		private const float LabelHeight = 22;

		public void Draw(ICanvas canvas, RectF bounds)
		{
			var layout = getLayout(bounds.Width, bounds.Height);
			if (layout.IsEmpty)
				return;

			DrawTodayLabel(canvas, layout);
			canvas.FontSize = 12;
			canvas.Font = Microsoft.Maui.Graphics.Font.DefaultBold;

			RectF? pinnedLabel = null;
			RectF? hoverLabel = null;
			if (model.PinnedDate is { } pinned)
				pinnedLabel = DrawMarker(canvas, layout, pinned, 1, null);
			if (model.HoverDate is { } hover && hover != model.PinnedDate)
				hoverLabel = DrawMarker(canvas, layout, hover, model.PinnedDate is null ? 0.85f : 0.5f, pinnedLabel);

			canvas.Font = Microsoft.Maui.Graphics.Font.Default;
			foreach (var tick in TicksOf(model, layout))
				DrawTick(canvas, layout, tick, pinnedLabel, hoverLabel);
		}

		/// <summary>Names the dotted line, above the graphs and out of the way of the marked days.</summary>
		private void DrawTodayLabel(ICanvas canvas, ChartLayout layout)
		{
			if (!model.Range.Contains(model.Today) || (layout.Values ?? layout.Rates) is not { } panel)
				return;

			var x = XOf(layout, model.Today);
			var width = canvas.GetStringSize(model.Texts.Today, Microsoft.Maui.Graphics.Font.Default, 11).Width + 8;
			var label = new RectF(x + 3 + width > layout.PlotRight ? x - 3 - width : x + 3, panel.PlotTop + 2, width, 16);
			if (IsMarked(model.PinnedDate) || IsMarked(model.HoverDate))
				return;

			canvas.FillColor = Theme.Panel.WithAlpha(0.8f);
			canvas.FillRoundedRectangle(label, 5);
			canvas.Font = Microsoft.Maui.Graphics.Font.Default;
			canvas.FontSize = 11;
			canvas.FontColor = Theme.MutedText;
			canvas.DrawString(model.Texts.Today, label, HorizontalAlignment.Center, VerticalAlignment.Center);

			bool IsMarked(DateOnly? date) => date is { } d && XOf(layout, d) > label.Left - 6 && XOf(layout, d) < label.Right + 6;
		}

		private float XOf(ChartLayout layout, DateOnly date) => layout.XOf(date.DayNumber - model.Range.Start.DayNumber);

		/// <summary>Draws a date label unless a marker's label is in the way.</summary>
		private void DrawTick(ICanvas canvas, ChartLayout layout, DateTick tick, RectF? pinnedLabel, RectF? hoverLabel)
		{
			var text = model.Format.Tick(tick);
			var halfWidth = canvas.GetStringSize(text, Microsoft.Maui.Graphics.Font.Default, 12).Width / 2;
			var x = Math.Clamp(XOf(layout, tick.Date), halfWidth, layout.Width - halfWidth);
			if (IsCovered(pinnedLabel) || IsCovered(hoverLabel))
				return;

			canvas.FontColor = tick.ShowYear ? Theme.Text : Theme.TextOnGlow;
			canvas.DrawString(text, x, layout.DateBandTop + 19, HorizontalAlignment.Center);

			bool IsCovered(RectF? label) => label is { } l && x + halfWidth > l.Left - 2 && x - halfWidth < l.Right + 2;
		}

		/// <summary>Draws a marked day and returns the area of its label.</summary>
		private RectF DrawMarker(ICanvas canvas, ChartLayout layout, DateOnly date, float strength, RectF? otherLabel)
		{
			var x = XOf(layout, date);
			canvas.StrokeColor = Theme.Text.WithAlpha(strength * 0.9f);
			canvas.StrokeSize = 1.5f;
			foreach (var panel in new[] { layout.Values, layout.Rates }.OfType<ChartPanel>())
				canvas.DrawLine(x, panel.PlotTop, x, panel.PlotBottom);

			var day = model.Data[date];
			foreach (var toggle in model.Toggles)
			{
				var panel = toggle.Series.IsRate ? layout.Rates : layout.Values;
				var opacity = opacityOf(toggle.Series);
				if (panel is null || opacity <= 0)
					continue;

				var y = panel.ToY(day.Plot(toggle.Series));
				canvas.FillColor = Theme.Panel.WithAlpha(opacity);
				canvas.FillCircle(x, y, 6);
				canvas.FillColor = Theme.Of(toggle.Series.Metric).WithAlpha(opacity);
				canvas.FillCircle(x, y, 4);
			}

			return DrawLabel(canvas, layout, x, model.Format.ShortDate(date), strength, otherLabel);
		}

		/// <summary>Draws the date of a marked day, moved aside if the other label is in the way.</summary>
		private static RectF DrawLabel(ICanvas canvas, ChartLayout layout, float x, string text, float strength, RectF? otherLabel)
		{
			var width = canvas.GetStringSize(text, Microsoft.Maui.Graphics.Font.DefaultBold, 12).Width + 20;
			var left = Math.Clamp(x - width / 2, 0, layout.Width - width);

			// Two labels side by side instead of on top of each other.
			if (otherLabel is { } other && left < other.Right + 4 && left + width > other.Left - 4)
			{
				var fitsRight = other.Right + 4 + width <= layout.Width;
				var fitsLeft = other.Left - 4 - width >= 0;
				left = fitsRight && (x >= other.Center.X || !fitsLeft) ? other.Right + 4 : other.Left - 4 - width;
			}

			var label = new RectF(left, layout.DateBandTop + (ChartLayout.DateBandHeight - LabelHeight) / 2, width, LabelHeight);
			canvas.FillColor = strength >= 1 ? Theme.Text : Theme.Raised;
			canvas.FillRoundedRectangle(label, LabelHeight / 2);
			canvas.FontColor = strength >= 1 ? Theme.Background : Theme.Text;
			canvas.DrawString(text, label, HorizontalAlignment.Center, VerticalAlignment.Center);
			return label;
		}
	}
}
