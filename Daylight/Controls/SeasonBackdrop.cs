using Daylight.Core.Services;

namespace Daylight.Controls;

/// <summary>The dark background with a soft glow in the colours of the season.</summary>
public sealed class SeasonBackdrop : GraphicsView, IDrawable
{
	private const uint FadeMilliseconds = 1200;

	private (Color Main, Color Second) _from;
	private (Color Main, Color Second) _to;
	private float _progress = 1;
	private Season? _season;

	public SeasonBackdrop()
	{
		Drawable = this;
		InputTransparent = true;
	}

	/// <summary>Fades to the colours of a season; the first one appears at once.</summary>
	public void Show(Season season)
	{
		if (_season == season)
			return;

		var isFirst = _season is null;
		_from = isFirst ? Theme.Of(season) : (Blend(_from.Main, _to.Main), Blend(_from.Second, _to.Second));
		_to = Theme.Of(season);
		_season = season;

		this.AbortAnimation(nameof(SeasonBackdrop));
		_progress = isFirst ? 1 : 0;
		if (isFirst)
			Invalidate();
		else
			new Animation(p => { _progress = (float)p; Invalidate(); }).Commit(this, nameof(SeasonBackdrop), 16, FadeMilliseconds, Easing.CubicInOut);
	}

	public void Draw(ICanvas canvas, RectF bounds)
	{
		canvas.FillColor = Theme.Background;
		canvas.FillRectangle(bounds);
		if (_season is null)
			return;

		Glow(canvas, bounds, Blend(_from.Main, _to.Main), 0.3f, new Point(0.12, 0));
		Glow(canvas, bounds, Blend(_from.Second, _to.Second), 0.24f, new Point(0.95, 1));

		if (OperatingSystem.IsWindows())
			FadeIntoTitleBar(canvas, bounds);
	}

	/// <summary>The title bar above is plain, so the glow starts softly instead of with a hard edge.</summary>
	private static void FadeIntoTitleBar(ICanvas canvas, RectF bounds)
	{
		var top = new RectF(0, 0, bounds.Width, 70);
		canvas.SetFillPaint(new LinearGradientPaint
		{
			StartPoint = new Point(0, 0),
			EndPoint = new Point(0, 1),
			GradientStops = [new PaintGradientStop(0, Theme.Background), new PaintGradientStop(1, Theme.Background.WithAlpha(0))],
		}, top);
		canvas.FillRectangle(top);
	}

	/// <summary>Draws a round glow that fades outwards. The center is relative, from 0 to 1.</summary>
	private static void Glow(ICanvas canvas, RectF bounds, Color color, float strength, Point center)
	{
		canvas.SetFillPaint(new RadialGradientPaint
		{
			Center = center,
			Radius = 0.85,
			GradientStops =
			[
				new PaintGradientStop(0, color.WithAlpha(strength)),
				new PaintGradientStop(0.5f, color.WithAlpha(strength * 0.35f)),
				new PaintGradientStop(1, color.WithAlpha(0)),
			],
		}, bounds);
		canvas.FillRectangle(bounds);
	}

	/// <summary>The colour at the current moment of the fade.</summary>
	private Color Blend(Color from, Color to) => new(
		from.Red + (to.Red - from.Red) * _progress,
		from.Green + (to.Green - from.Green) * _progress,
		from.Blue + (to.Blue - from.Blue) * _progress);
}
