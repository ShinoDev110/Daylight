using System.ComponentModel;
using Daylight.Controls;
using Daylight.Core.Services;
using Daylight.Core.ViewModels;
using Daylight.Views.Popups;

namespace Daylight.Views;

/// <summary>The only page. Arranges everything for the space there is and opens the popups; the logic is in <see cref="MainViewModel"/>.</summary>
public partial class MainPage : ContentPage
{
	private const double SidebarSpace = 242;
	private const double SpaceForOneRow = 760;
	private const double SpaceForCustomRange = 860;
	private const double HeightForSmallCards = 350;

	private readonly MainViewModel _model;
	private readonly bool _isDesktop = DeviceInfo.Platform == DevicePlatform.WinUI;
	private readonly LegendView _sidebarLegend;
	private readonly LegendView _popupLegend;
	private LanguageSwitch? _languages;
	private Arrangement? _arrangement;
	private DetailsLayout? _detailsLayout;
	private double _sidebarOpenness;

	public MainPage(MainViewModel model)
	{
		_model = model;
		InitializeComponent();
		BindingContext = model;

		CreateSegments();
		ReleaseButton.Body = Icons.Create(Icon.Close, Theme.Text, 9);
		DateRow.Add(Icons.Create(Icon.Calendar, Theme.MutedText, 16, 1.6));
		Chart.Attach(model);
		Backdrop.Show(model.Season);
		Sidebar.Content = _sidebarLegend = new LegendView(model);
		_popupLegend = new LegendView(model);

		model.PropertyChanged += OnModelChanged;
		PageGrid.SizeChanged += (_, _) => Arrange();
#if WINDOWS
		Loaded += (_, _) => WinUI.DesktopKeys.Attach(this);
#endif
	}

	/// <summary>The three ways to place everything, depending on the space.</summary>
	private enum Arrangement
	{
		Wide,
		Narrow,
		Short,
	}

	/// <summary>Only a desktop window with enough room has the legend at the side; otherwise it is a popup.</summary>
	private bool HasSidebar => _isDesktop && _arrangement is not (null or Arrangement.Narrow);

	/// <summary>The ways to place the date and the three cards.</summary>
	private enum DetailsLayout
	{
		OneRow,
		TwoRows,
		Stacked,
	}

	private MetricCard[] Cards => [SunriseCard, SunsetCard, DayLengthCard];

	public void RefreshToday() => _model.RefreshToday();

	/// <summary>Closes an open popup; false if there was none.</summary>
	public bool ClosePopup()
	{
		var wasOpen = Popups.IsOpen;
		Popups.Close();
		return wasOpen;
	}

	/// <summary>Moves the marked date by a day, or the language slider while the settings are open.</summary>
	public void Step(bool isForward)
	{
		if (Popups.IsOpen)
		{
			if (_languages is { IsLoaded: true })
				_languages.Pick(isForward ? Core.Localization.Language.German : Core.Localization.Language.English);
			return;
		}

		var command = isForward ? _model.StepForwardCommand : _model.StepBackCommand;
		if (command.CanExecute(null))
			command.Execute(null);
	}

	protected override bool OnBackButtonPressed() => ClosePopup() || base.OnBackButtonPressed();

	/// <summary>Creates the timeframe buttons.</summary>
	private void CreateSegments()
	{
		for (var i = 0; i < _model.Presets.Count; i++)
		{
			var option = _model.Presets[i];
			var label = new Label { FontSize = 13, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
			var segment = new Tappable
			{
				Corner = 11,
				Body = new Grid { Padding = new Thickness(4, 0), Children = { label } },
				Command = _model.SelectPresetCommand,
				CommandParameter = option,
			};

			void Update()
			{
				label.Text = segment.Description = option.Label;
				label.TextColor = option.IsSelected ? Theme.Text : Theme.MutedText;
				label.FontAttributes = option.IsSelected ? FontAttributes.Bold : FontAttributes.None;
				segment.Fill = option.IsSelected ? Theme.Hover : Colors.Transparent;
			}

			option.PropertyChanged += (_, _) => Update();
			Update();
			Segments.Add(segment, i);
		}
	}

	private void OnModelChanged(object? sender, PropertyChangedEventArgs e)
	{
		switch (e.PropertyName)
		{
			case nameof(MainViewModel.Season):
				Backdrop.Show(_model.Season);
				break;
			case nameof(MainViewModel.IsPinned):
				foreach (var card in Cards)
					card.ShowsOther = _model.IsPinned;
				break;
			case nameof(MainViewModel.IsSidebarOpen):
				AnimateSidebar();
				break;
			case nameof(MainViewModel.IsCustomRange):
				PlaceCustomRange();
				break;
			case nameof(MainViewModel.Language):
				_sidebarLegend.UpdateTexts();
				_popupLegend.UpdateTexts();
				Popups.UpdateTexts(_model.Texts);
				break;
		}
	}

	/// <summary>Shows or hides the sidebar at once, without the animation.</summary>
	private void ShowSidebar()
	{
		this.AbortAnimation("sidebar");
		Sidebar.IsVisible = HasSidebar && _model.IsSidebarOpen;
		SlideSidebar(Sidebar.IsVisible ? 1 : 0);
	}

	/// <summary>Moves the sidebar in from the right (1) or out (0) while the main area makes room.</summary>
	private void SlideSidebar(double openness)
	{
		_sidebarOpenness = openness;
		MainArea.Margin = new Thickness(0, 0, SidebarSpace * openness, 0);
		Sidebar.TranslationX = SidebarSpace * (1 - openness);
		Sidebar.Opacity = openness;
	}

	/// <summary>Slides the sidebar to its new state.</summary>
	private void AnimateSidebar()
	{
		var isOpen = _model.IsSidebarOpen;
		var openness = _sidebarOpenness;
		ArrangeDetails();

		// Stopping a running animation jumps to its end, so continue from where it was.
		this.AbortAnimation("sidebar");
		SlideSidebar(openness);
		Sidebar.IsVisible = true;
		new Animation(SlideSidebar, openness, isOpen ? 1 : 0, Easing.CubicInOut)
			.Commit(this, "sidebar", 16, 240, finished: (_, _) => ShowSidebar());
	}

	private void OnLegendClicked(object? sender, EventArgs e)
	{
		if (HasSidebar)
			_model.IsSidebarOpen = !_model.IsSidebarOpen;
		else
			Popups.Show(t => t.Legend, _model.Texts, _popupLegend);
	}

	private void OnSettingsClicked(object? sender, EventArgs e)
	{
		var name = new Label { FontSize = 14, TextColor = Theme.MutedText };
		name.SetBinding(Label.TextProperty, static (MainViewModel m) => m.Texts.LanguageName, source: _model);

		_languages = new LanguageSwitch { Language = _model.Language, HorizontalOptions = LayoutOptions.Fill, WidthRequest = -1 };
		_languages.LanguagePicked += (_, language) => _model.Language = language;
		SemanticProperties.SetDescription(_languages, "English, Deutsch");
		Popups.Show(t => t.Settings, _model.Texts, new VerticalStackLayout { Spacing = 10, Children = { name, _languages } });
	}

	private void OnDateClicked(object? sender, EventArgs e) =>
		PickDate(t => t.ShowDate, new CalendarModel(_model.ShownDate, _model.Data.First, _model.Data.Last), _model.ShowDate);

	private void OnStartClicked(object? sender, EventArgs e) =>
		PickDate(t => t.StartDate, new CalendarModel(_model.Range.Start, _model.Data.First, _model.Data.Last.AddDays(-1)), _model.SetRangeStart);

	private void OnEndClicked(object? sender, EventArgs e) =>
		PickDate(t => t.EndDate, new CalendarModel(_model.Range.End, _model.Range.Start.AddDays(1), _model.Data.Last), _model.SetRangeEnd);

	/// <summary>Opens the calendar and passes on the date if it is confirmed.</summary>
	private void PickDate(Func<Core.Localization.Texts, string> title, CalendarModel calendar, Action<DateOnly> accepted) =>
		Popups.Show(title, _model.Texts, new CalendarView(calendar, _model.Texts, Popups.Close, date =>
		{
			Popups.Close();
			accepted(date);
		}));

	/// <summary>Chooses the arrangement for the current size. Runs on every resize.</summary>
	private void Arrange()
	{
		if (PageGrid.Width <= 0)
			return;

		var arrangement = PageGrid is { Height: < 520, Width: >= 560 } ? Arrangement.Short
			: PageGrid.Width < 760 ? Arrangement.Narrow
			: Arrangement.Wide;
		PlaceCustomRange(arrangement);
		if (arrangement == _arrangement)
		{
			ArrangeDetails();
			return;
		}

		_arrangement = arrangement;
		var isNarrow = arrangement == Arrangement.Narrow;
		var isShort = arrangement == Arrangement.Short;

		// The timeframe moves below the title if they don't fit side by side.
		Grid.SetRow(Timeframe, isNarrow ? 1 : 0);
		Grid.SetColumn(Timeframe, isNarrow ? 0 : 2);
		Grid.SetColumnSpan(Timeframe, isNarrow ? 4 : 1);
		Timeframe.HorizontalOptions = isNarrow ? LayoutOptions.Fill : LayoutOptions.Center;
		Segments.WidthRequest = isNarrow ? -1 : 330;
		Header.RowSpacing = isNarrow ? 10 : 0;

		PageGrid.Padding = isShort ? new Thickness(16, 2, 16, 6) : isNarrow ? new Thickness(12, 10, 12, 12) : new Thickness(16, 10, 16, 16);
		PageGrid.RowSpacing = isShort ? 6 : 12;

		// The details sit above the charts, or beside them on a phone held sideways.
		Grid.SetColumnSpan(DetailsScroller, isShort ? 1 : 2);
		Grid.SetRowSpan(DetailsScroller, isShort ? 2 : 1);
		DetailsScroller.WidthRequest = isShort ? 260 : -1;
		Grid.SetRow(Chart, isShort ? 0 : 1);
		Grid.SetRowSpan(Chart, isShort ? 2 : 1);
		Grid.SetColumn(Chart, isShort ? 1 : 0);
		Grid.SetColumnSpan(Chart, isShort ? 1 : 2);

		ShowSidebar();
		ArrangeDetails();
	}

	private void PlaceCustomRange() => PlaceCustomRange(_arrangement);

	/// <summary>The two dates sit beside the timeframe buttons, or below them if there is no room.</summary>
	private void PlaceCustomRange(Arrangement? arrangement)
	{
		var isBelow = arrangement == Arrangement.Narrow || PageGrid.Width < SpaceForCustomRange;
		Grid.SetRow(CustomRange, isBelow ? 1 : 0);
		Grid.SetColumn(CustomRange, isBelow ? 0 : 1);
		Timeframe.ColumnDefinitions = isBelow
			? [new ColumnDefinition(arrangement == Arrangement.Narrow ? GridLength.Star : GridLength.Auto)]
			: [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Auto)];
	}

	/// <summary>Places the date and the three cards: in one row, in two rows, or all below each other.</summary>
	private void ArrangeDetails()
	{
		var space = PageGrid.Width - PageGrid.Padding.HorizontalThickness - (HasSidebar && _model.IsSidebarOpen ? SidebarSpace : 0);
		var layout = _arrangement == Arrangement.Short ? DetailsLayout.Stacked
			: space >= SpaceForOneRow ? DetailsLayout.OneRow
			: DetailsLayout.TwoRows;
		var isTiny = layout == DetailsLayout.Stacked && PageGrid.Height < HeightForSmallCards;
		DayPicker.RowDefinitions[0].Height = isTiny ? 30 : GridLength.Auto;
		foreach (var card in Cards)
		{
			card.Size = layout switch
			{
				DetailsLayout.OneRow => MetricCardSize.Large,
				DetailsLayout.TwoRows => MetricCardSize.Medium,
				_ => isTiny ? MetricCardSize.Tiny : MetricCardSize.Small,
			};
		}

		if (layout == _detailsLayout)
			return;

		_detailsLayout = layout;
		var isOneRow = layout == DetailsLayout.OneRow;
		var isStacked = layout == DetailsLayout.Stacked;

		DayPicker.RowDefinitions[1].Height = ReleaseButton.HeightRequest = isStacked ? 20 : 28;
		Details.RowSpacing = isStacked ? 4 : 8;
		Details.ColumnSpacing = isOneRow ? 10 : 6;
		Details.ColumnDefinitions.Clear();
		Details.RowDefinitions.Clear();
		if (isOneRow)
			Details.ColumnDefinitions.Add(new ColumnDefinition(270));
		for (var i = 0; i < (isStacked ? 1 : 3); i++)
			Details.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
		for (var i = 0; i < (isOneRow ? 1 : isStacked ? 4 : 2); i++)
			Details.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

		Grid.SetColumnSpan(DayPicker, layout == DetailsLayout.TwoRows ? 3 : 1);
		for (var i = 0; i < Cards.Length; i++)
		{
			Grid.SetColumn(Cards[i], isOneRow ? i + 1 : isStacked ? 0 : i);
			Grid.SetRow(Cards[i], isOneRow ? 0 : isStacked ? i + 1 : 1);
		}
	}
}
