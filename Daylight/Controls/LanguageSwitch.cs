using Daylight.Core.Localization;

namespace Daylight.Controls;

/// <summary>A slider between English and German. The knob stretches while held and springs to the tapped side when released.</summary>
public sealed class LanguageSwitch : GraphicsView, IDrawable
{
	private const float Inset = 5;
	private const float Stretch = 26;
	/// <summary>Moving further than this while pressed is a drag, not a tap.</summary>
	private const float TapDistance = 6;

	/// <summary>The knob: 0 is at English, 1 at German.</summary>
	private float _position;
	/// <summary>0 is the normal knob, 1 is fully stretched.</summary>
	private float _stretch;
	private float _pressX;
	private float _pressPosition;
	private bool _isDragging;
	private bool _isTap;
	private Language _language;

	public LanguageSwitch()
	{
		Drawable = this;
		WidthRequest = 240;
		HeightRequest = 56;
		StartInteraction += (_, e) => Press(e.Touches[0].X, e.Touches.Length == 1);
		DragInteraction += (_, e) => Drag(e.Touches[0].X);
		EndInteraction += (_, e) => Release(e.IsInsideBounds);
		CancelInteraction += (_, _) => MoveTo(_language);
	}

	/// <summary>The user chose another language.</summary>
	public event EventHandler<Language>? LanguagePicked;

	public Language Language
	{
		get => _language;
		set
		{
			_language = value;
			_position = PositionOf(value);
			Invalidate();
		}
	}

	/// <summary>Moves the knob to a language and reports it if it is a new one.</summary>
	public void Pick(Language language)
	{
		MoveTo(language);
		if (language == _language)
			return;

		_language = language;
		LanguagePicked?.Invoke(this, language);
	}

	/// <summary>How far the knob moves between the two languages.</summary>
	private float TravelWidth => (float)Width / 2 - Inset;

	public void Draw(ICanvas canvas, RectF bounds)
	{
		var radius = bounds.Height / 2;
		canvas.FillColor = Theme.Background;
		canvas.FillRoundedRectangle(bounds, radius);

		// Stretching keeps the edge at the wall in place and reaches towards the middle.
		var travel = bounds.Width / 2 - Inset;
		var width = travel + _stretch * Stretch;
		var height = bounds.Height - 2 * Inset - _stretch * 4;
		// The spring overshoots a little; the knob may lean into the edge but not leave the track.
		var x = Math.Clamp(Inset + _position * (bounds.Width - 2 * Inset - width), 1, bounds.Width - width - 1);
		canvas.FillColor = Theme.Accent;
		canvas.FillRoundedRectangle(x, (bounds.Height - height) / 2, width, height, height / 2);

		DrawName(canvas, "English", bounds.Width * 0.25f, bounds.Height, 1 - _position);
		DrawName(canvas, "Deutsch", bounds.Width * 0.75f, bounds.Height, _position);
	}

	/// <summary>Writes a language, darker the more the knob is behind it.</summary>
	private static void DrawName(ICanvas canvas, string name, float centerX, float height, float selected)
	{
		selected = Math.Clamp(selected, 0, 1);
		canvas.FontSize = 15;
		canvas.Font = Microsoft.Maui.Graphics.Font.DefaultBold;
		canvas.FontColor = new Color(
			Theme.MutedText.Red + (Theme.OnAccent.Red - Theme.MutedText.Red) * selected,
			Theme.MutedText.Green + (Theme.OnAccent.Green - Theme.MutedText.Green) * selected,
			Theme.MutedText.Blue + (Theme.OnAccent.Blue - Theme.MutedText.Blue) * selected);
		canvas.DrawString(name, centerX - 60, 0, 120, height, HorizontalAlignment.Center, VerticalAlignment.Center);
	}

	private void Press(float x, bool isTap)
	{
		this.AbortAnimation("move");
		_pressX = x;
		_pressPosition = _position;
		_isDragging = false;
		_isTap = isTap;
		AnimateStretch(1, 140, Easing.CubicOut);
	}

	private void Drag(float x)
	{
		if (!_isDragging && Math.Abs(x - _pressX) < TapDistance)
			return;

		_isDragging = true;
		_position = Math.Clamp(_pressPosition + (x - _pressX) / TravelWidth, 0, 1);
		Invalidate();
	}

	/// <summary>A drag picks the closer side, a tap the side that was tapped.</summary>
	private void Release(bool isInside)
	{
		if (_isDragging)
			Pick(_position < 0.5f ? Language.English : Language.German);
		else if (_isTap && isInside)
			Pick(_pressX < Width / 2 ? Language.English : Language.German);
		else
			MoveTo(_language);
	}

	/// <summary>Lets the knob spring to a language without choosing it.</summary>
	private void MoveTo(Language language)
	{
		AnimateStretch(0, 520, Easing.SpringOut);
		new Animation(p => { _position = (float)p; Invalidate(); }, _position, PositionOf(language), Easing.SpringOut)
			.Commit(this, "move", 16, 520);
	}

	private void AnimateStretch(float target, uint milliseconds, Easing easing) =>
		new Animation(s => { _stretch = (float)s; Invalidate(); }, _stretch, target, easing).Commit(this, "stretch", 16, milliseconds);

	private static float PositionOf(Language language) => language == Language.German ? 1 : 0;
}
