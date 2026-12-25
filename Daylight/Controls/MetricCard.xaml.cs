using Daylight.Core.ViewModels;

namespace Daylight.Controls;

/// <summary>How much room a card has, from a phone held sideways to a wide window.</summary>
public enum MetricCardSize
{
	Tiny,
	Small,
	Medium,
	Large,
}

/// <summary>Shows one metric for the shown day and, while a date is pinned, for the day it is compared with.</summary>
public partial class MetricCard : ContentView
{
	// Width of the longest texts, "3.01 min shorter/day" and "15:19:22 h" in bold, per unit of font size.
	private const double NoteWidth = 9.6;
	private const double ValueWidth = 4.9;

	private MetricCardSize _size = MetricCardSize.Large;

	public MetricCard()
	{
		InitializeComponent();
		SizeChanged += (_, _) => Arrange();
		Arrange();
	}

	/// <summary>How much the system enlarges texts.</summary>
	private static double TextScale =>
#if ANDROID
		Android.App.Application.Context.Resources?.Configuration?.FontScale ?? 1;
#elif WINDOWS
		new Windows.UI.ViewManagement.UISettings().TextScaleFactor;
#endif

	/// <summary>Keeps room for the compared day, so the page doesn't jump while comparing.</summary>
	public bool ShowsOther
	{
		get => Other.IsVisible;
		set => Other.IsVisible = value;
	}

	public MetricCardSize Size
	{
		get => _size;
		set
		{
			if (_size == value)
				return;

			_size = value;
			Arrange();
		}
	}

	protected override void OnBindingContextChanged()
	{
		base.OnBindingContextChanged();
		if (BindingContext is not MetricViewModel metric)
			return;

		var color = Theme.Of(metric.Metric);
		Dot.Fill = new SolidColorBrush(color);
		DifferenceLabel.TextColor = color;
	}

	/// <summary>Puts the compared day beside the shown one if there is room, or below it.</summary>
	private void Arrange()
	{
		var (padding, valueFont, otherFont, noteFont, roomForTwo) = _size switch
		{
			MetricCardSize.Tiny => (new Thickness(12, 2), 15.0, 14.0, 10.0, 240),
			MetricCardSize.Small => (new Thickness(12, 4), 17.0, 15.0, 11.0, 240),
			MetricCardSize.Medium => (new Thickness(9, 10), 19.0, 15.0, 11.0, 240),
			_ => (new Thickness(18, 12), 26.0, 20.0, 12.0, 300),
		};

		var isBeside = Width >= roomForTwo;
		if (Width > 0)
		{
			// Everything has to fit on small phones too, also when the system enlarges all texts.
			var room = Math.Max(isBeside ? (Width - padding.HorizontalThickness - 12) / 2 : Width - padding.HorizontalThickness, 40) / TextScale;
			valueFont = Math.Min(valueFont, room / ValueWidth);
			otherFont = Math.Min(otherFont, room / ValueWidth);
			noteFont = Math.Min(noteFont, room / NoteWidth);
		}

		Grid.SetRow(Other, isBeside ? 0 : 1);
		Grid.SetColumn(Other, isBeside ? 1 : 0);
		Grid.SetColumnSpan(Main, isBeside ? 1 : 2);
		Grid.SetColumnSpan(Other, isBeside ? 1 : 2);

		Card.Padding = padding;
		Main.Spacing = Other.Spacing = _size == MetricCardSize.Tiny ? 0 : 1;
		ValueLabel.FontSize = valueFont;
		OtherValueLabel.FontSize = otherFont;
		RateLabel.FontSize = OtherRateLabel.FontSize = DifferenceLabel.FontSize = noteFont;
	}
}
