using System.Windows.Input;
using Microsoft.Maui.Controls.Shapes;

namespace Daylight.Controls;

/// <summary>
/// Makes any content behave like a button, with the same look on every device.
/// An invisible real button on top handles clicks, the keyboard and screen readers.
/// </summary>
[ContentProperty(nameof(Body))]
public class Tappable : ContentView
{
	public static readonly BindableProperty FillProperty = BindableProperty.Create(
		nameof(Fill), typeof(Color), typeof(Tappable), Colors.Transparent, propertyChanged: (b, _, _) => ((Tappable)b).UpdateFill());

	public static readonly BindableProperty CornerProperty = BindableProperty.Create(
		nameof(Corner), typeof(double), typeof(Tappable), 12.0,
		propertyChanged: (b, _, v) => ((Tappable)b)._shape.CornerRadius = (double)v);

	public static readonly BindableProperty CommandProperty = BindableProperty.Create(
		nameof(Command), typeof(ICommand), typeof(Tappable), propertyChanged: (b, _, v) => ((Tappable)b)._button.Command = (ICommand?)v);

	public static readonly BindableProperty CommandParameterProperty = BindableProperty.Create(
		nameof(CommandParameter), typeof(object), typeof(Tappable), propertyChanged: (b, _, v) => ((Tappable)b)._button.CommandParameter = v);

	public static readonly BindableProperty DescriptionProperty = BindableProperty.Create(
		nameof(Description), typeof(string), typeof(Tappable), "",
		propertyChanged: (b, _, v) => SemanticProperties.SetDescription(((Tappable)b)._button, (string)v));

	private readonly RoundRectangle _shape = new() { CornerRadius = 12 };
	private readonly Border _surface;
	private readonly Button _button;
	private readonly Grid _grid;
	private View? _body;
	private bool _isHovered;

	public Tappable()
	{
		_surface = new Border { StrokeThickness = 0, StrokeShape = _shape, BackgroundColor = Colors.Transparent };
		_button = new Button
		{
			BackgroundColor = Colors.Transparent,
			BorderWidth = 0,
			Padding = 0,
			MinimumHeightRequest = 0,
			MinimumWidthRequest = 0,
			HorizontalOptions = LayoutOptions.Fill,
			VerticalOptions = LayoutOptions.Fill,
		};
		_button.Pressed += (_, _) => _ = _grid!.ScaleToAsync(0.95, 70, Easing.CubicOut);
		_button.Released += (_, _) => _ = _grid!.ScaleToAsync(1, 260, Easing.SpringOut);
		_button.Clicked += (_, _) => Clicked?.Invoke(this, EventArgs.Empty);
		_button.PropertyChanged += (_, e) =>
		{
			// A command that can't run disables the button, which should show.
			if (e.PropertyName == nameof(IsEnabled))
				_grid!.Opacity = _button.IsEnabled ? 1 : 0.35;
		};

		var pointer = new PointerGestureRecognizer();
		pointer.PointerEntered += (_, _) => SetHovered(true);
		pointer.PointerExited += (_, _) => SetHovered(false);
		GestureRecognizers.Add(pointer);

		_grid = [_surface, _button];
		Content = _grid;
	}

	public event EventHandler? Clicked;

	public Color Fill
	{
		get => (Color)GetValue(FillProperty);
		set => SetValue(FillProperty, value);
	}

	public double Corner
	{
		get => (double)GetValue(CornerProperty);
		set => SetValue(CornerProperty, value);
	}

	public ICommand? Command
	{
		get => (ICommand?)GetValue(CommandProperty);
		set => SetValue(CommandProperty, value);
	}

	public object? CommandParameter
	{
		get => GetValue(CommandParameterProperty);
		set => SetValue(CommandParameterProperty, value);
	}

	/// <summary>Read out by screen readers.</summary>
	public string Description
	{
		get => (string)GetValue(DescriptionProperty);
		set => SetValue(DescriptionProperty, value);
	}

	/// <summary>False stops clicks and dims the content.</summary>
	public bool IsActive
	{
		get => _button.IsEnabled;
		set => _button.IsEnabled = value;
	}

	/// <summary>What the button shows. It gets no clicks itself.</summary>
	public View? Body
	{
		get => _body;
		set
		{
			if (_body is not null)
				_grid.Remove(_body);
			_body = value;
			if (value is null)
				return;

			value.InputTransparent = true;
			_grid.Insert(1, value);
		}
	}

	/// <summary>Moves the keyboard here.</summary>
	public void FocusButton() => _button.Focus();

	private void SetHovered(bool isHovered)
	{
		_isHovered = isHovered && _button.IsEnabled;
		UpdateFill();
	}

	/// <summary>Brightens the background a little under the mouse.</summary>
	private void UpdateFill() => _surface.BackgroundColor = _isHovered
		? Fill.Alpha == 0 ? Theme.Hover.WithAlpha(0.45f) : Mix(Fill, Theme.Text, 0.12f)
		: Fill;

	private static Color Mix(Color a, Color b, float amount) => new(
		a.Red + (b.Red - a.Red) * amount,
		a.Green + (b.Green - a.Green) * amount,
		a.Blue + (b.Blue - a.Blue) * amount,
		a.Alpha);
}

/// <summary>A square button with just an icon.</summary>
public sealed class IconButton : Tappable
{
	public static readonly BindableProperty IconProperty = BindableProperty.Create(
		nameof(Icon), typeof(Icon), typeof(IconButton), Icon.None,
		propertyChanged: (b, _, v) => ((IconButton)b).Body = Icons.Create((Icon)v, Theme.Text, 18));

	public IconButton()
	{
		WidthRequest = 44;
		HeightRequest = 44;
	}

	public Icon Icon
	{
		get => (Icon)GetValue(IconProperty);
		set => SetValue(IconProperty, value);
	}
}
