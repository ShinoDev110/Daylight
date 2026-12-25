using Daylight.Controls;
using Daylight.Core.Localization;

namespace Daylight.Views.Popups;

/// <summary>Shows one popup at a time in the middle of the page, above a dimmed background.</summary>
public sealed class PopupHost : Grid
{
	/// <summary>Height of everything but the content: title, padding, margins and system bars.</summary>
	private const double SpaceAroundContent = 170;

	private readonly BoxView _shade = new() { Color = Color.FromArgb("#0E121C"), Opacity = 0 };
	private readonly Border _card;
	private readonly Label _title = new() { FontSize = 18, FontAttributes = FontAttributes.Bold, VerticalOptions = LayoutOptions.Center };
	private readonly IconButton _close = new() { Icon = Icon.Close, HorizontalOptions = LayoutOptions.End };
	private readonly ContentView _content = new();
	private Func<Texts, string>? _titleOf;

	public PopupHost()
	{
		IsVisible = false;
		var scroller = new ScrollView { Content = _content };
		SetRow((BindableObject)scroller, 1);
		_card = new Border
		{
			BackgroundColor = Theme.Panel,
			StrokeThickness = 0,
			StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 26 },
			Padding = new Thickness(18, 14, 18, 18),
			Margin = new Thickness(16),
			WidthRequest = 340,
			HorizontalOptions = LayoutOptions.Center,
			VerticalOptions = LayoutOptions.Center,
			Content = new Grid
			{
				RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto)],
				RowSpacing = 8,
				Children = { _title, _close, scroller },
			},
		};

		var tap = new TapGestureRecognizer();
		tap.Tapped += (_, _) => Close();
		_shade.GestureRecognizers.Add(tap);
		_close.Clicked += (_, _) => Close();

		// The shade covers the whole screen, but the card stays clear of the system bars.
		SafeAreaEdges = SafeAreaEdges.None;
		var safeArea = new Grid
		{
			SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.Container),
			InputTransparent = true,
			CascadeInputTransparent = false,
			Children = { _card },
		};
		safeArea.SizeChanged += (_, _) => scroller.MaximumHeightRequest = Math.Max(safeArea.Height - SpaceAroundContent, 100);

		Add(_shade);
		Add(safeArea);
#if WINDOWS
		// The Tab key stays inside the popup.
		HandlerChanged += (_, _) =>
		{
			if (Handler?.PlatformView is Microsoft.UI.Xaml.UIElement element)
				element.TabFocusNavigation = Microsoft.UI.Xaml.Input.KeyboardNavigationMode.Cycle;
		};
#endif
	}

	public bool IsOpen { get; private set; }

	/// <summary>Opens a popup.</summary>
	/// <param name="title">Gets the title from the texts, so it can follow a language change.</param>
	public void Show(Func<Texts, string> title, Texts texts, View content)
	{
		_titleOf = title;
		_content.Content = content;
		UpdateTexts(texts);

		IsOpen = true;
		IsVisible = true;
		this.AbortAnimation("popup");
		_card.Scale = 0.92;
		_card.Opacity = 0;
		new Animation
		{
			{ 0, 1, new Animation(v => _shade.Opacity = v, _shade.Opacity, 0.6) },
			{ 0, 0.7, new Animation(v => _card.Opacity = v) },
			{ 0, 1, new Animation(v => _card.Scale = v, 0.92, 1, Easing.CubicOut) },
		}.Commit(this, "popup", 16, 200);
		_close.FocusButton();
	}

	public void Close()
	{
		if (!IsOpen)
			return;

		IsOpen = false;
		new Animation
		{
			{ 0, 1, new Animation(v => _shade.Opacity = v, _shade.Opacity, 0) },
			{ 0, 1, new Animation(v => _card.Opacity = v, _card.Opacity, 0) },
			{ 0, 1, new Animation(v => _card.Scale = v, _card.Scale, 0.95) },
		}.Commit(this, "popup", 16, 130, finished: (_, _) =>
		{
			if (IsOpen)
				return;

			IsVisible = false;
			_content.Content = null;
		});
	}

	public void UpdateTexts(Texts texts)
	{
		_title.Text = _titleOf?.Invoke(texts) ?? "";
		_close.Description = texts.Close;
	}
}
