using Daylight.Controls;
using Daylight.Core.ViewModels;

namespace Daylight.Views;

/// <summary>The checkboxes for all six graphs, grouped by chart.</summary>
public sealed class LegendView : VerticalStackLayout
{
	private readonly MainViewModel _model;
	private readonly Label _valuesHeading = CreateHeading();
	private readonly Label _ratesHeading = CreateHeading();

	public LegendView(MainViewModel model)
	{
		_model = model;
		Spacing = 2;

		Add(_valuesHeading);
		foreach (var toggle in model.ValueToggles)
			Add(new LegendRow(model, toggle));

		_ratesHeading.Margin = new Thickness(10, 18, 0, 6);
		Add(_ratesHeading);
		foreach (var toggle in model.RateToggles)
			Add(new LegendRow(model, toggle));

		UpdateTexts();
	}

	/// <summary>Call after the language changed; the rows update by themselves.</summary>
	public void UpdateTexts()
	{
		_valuesHeading.Text = _model.Texts.ValuesHeading;
		_ratesHeading.Text = _model.Texts.RatesHeading;
	}

	private static Label CreateHeading() => new()
	{
		FontSize = 12,
		TextColor = Theme.MutedText,
		Margin = new Thickness(10, 4, 0, 6),
	};
}

/// <summary>A checkbox in the colour of its graph.</summary>
public sealed class LegendRow : Tappable
{
	private readonly MainViewModel _model;
	private readonly SeriesToggle _toggle;
	private readonly Border _box;
	private readonly View _check;
	private readonly Label _label;

	public LegendRow(MainViewModel model, SeriesToggle toggle)
	{
		_model = model;
		_toggle = toggle;
		var color = Theme.Of(toggle.Series.Metric);
		_check = Icons.Create(Icon.Check, Theme.Background, 13, 2.6);
		_box = new Border
		{
			WidthRequest = 22,
			HeightRequest = 22,
			StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 7 },
			Stroke = color,
			StrokeThickness = 2,
			Content = _check,
			VerticalOptions = LayoutOptions.Center,
		};
		_label = new Label { VerticalOptions = LayoutOptions.Center, FontSize = 15 };

		HeightRequest = 44;
		Body = new HorizontalStackLayout { Spacing = 12, Padding = new Thickness(10, 0), Children = { _box, _label } };
		Clicked += (_, _) => toggle.IsVisible = !toggle.IsVisible;
		toggle.PropertyChanged += (_, _) => Update();
		Update();
	}

	private void Update()
	{
		_box.BackgroundColor = _toggle.IsVisible ? Theme.Of(_toggle.Series.Metric) : Colors.Transparent;
		_check.Opacity = _toggle.IsVisible ? 1 : 0;
		_label.Text = _toggle.Label;
		_label.TextColor = _toggle.IsVisible ? Theme.Text : Theme.MutedText;

		var texts = _model.Texts;
		var heading = _toggle.Series.IsRate ? texts.RatesHeading : texts.ValuesHeading;
		Description = $"{heading}: {_toggle.Label}, {(_toggle.IsVisible ? texts.Shown : texts.Hidden)}";
	}
}
