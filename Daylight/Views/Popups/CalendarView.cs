using System.Globalization;
using Daylight.Controls;
using Daylight.Core.Localization;
using Daylight.Core.Services;

namespace Daylight.Views.Popups;

/// <summary>Picks a date by year, month and day. Dates that aren't allowed can't be tapped.</summary>
public sealed class CalendarView : VerticalStackLayout
{
	private const double BodyHeight = 270;

	private readonly CalendarModel _calendar;
	private readonly Texts _texts;
	private readonly Label _selected = new() { FontSize = 22, FontAttributes = FontAttributes.Bold };
	private readonly Label _month = new() { FontSize = 15, FontAttributes = FontAttributes.Bold };
	private readonly Label _year = new() { FontSize = 15, FontAttributes = FontAttributes.Bold };
	private readonly Tappable _monthPicker;
	private readonly Tappable _yearPicker;
	private readonly IconButton _back;
	private readonly IconButton _forward;
	private readonly ContentView _body = new() { HeightRequest = BodyHeight };
	private Mode _mode = Mode.Days;

	public CalendarView(CalendarModel calendar, Texts texts, Action cancelled, Action<DateOnly> accepted)
	{
		_calendar = calendar;
		_texts = texts;
		Spacing = 10;

		_back = new IconButton { Icon = Icon.Left, WidthRequest = 40, HeightRequest = 40, Description = texts.PreviousMonth };
		_forward = new IconButton { Icon = Icon.Right, WidthRequest = 40, HeightRequest = 40, Description = texts.NextMonth };
		_back.Clicked += (_, _) => Page(-1);
		_forward.Clicked += (_, _) => Page(1);

		_monthPicker = CreatePicker(_month);
		_monthPicker.Clicked += (_, _) => Switch(Mode.Months);
		_yearPicker = CreatePicker(_year);
		_yearPicker.Clicked += (_, _) => Switch(Mode.Years);

		var cancel = CreateAction(texts.Cancel, Theme.Raised, Theme.Text);
		cancel.Clicked += (_, _) => cancelled();
		var ok = CreateAction(texts.Ok, Theme.Accent, Theme.OnAccent);
		ok.Clicked += (_, _) => accepted(_calendar.Selected);

		Add(_selected);
		Add(CreateRow([GridLength.Auto, GridLength.Star, GridLength.Star, GridLength.Auto], [_back, _monthPicker, _yearPicker, _forward]));
		Add(_body);
		Add(CreateRow([GridLength.Star, GridLength.Star], [cancel, ok]));
		Update();
	}

	/// <summary>What the grid shows: the days, or all months or years to pick from.</summary>
	private enum Mode
	{
		Days,
		Months,
		Years,
	}

	private void Page(int months)
	{
		_calendar.Page(months);
		_mode = Mode.Days;
		Update();
	}

	/// <summary>Opens the months or years, or goes back to the days if they are already open.</summary>
	private void Switch(Mode mode)
	{
		_mode = _mode == mode ? Mode.Days : mode;
		Update();
	}

	private void Update()
	{
		_selected.Text = new Formatter(_texts).Date(_calendar.Selected);
		_month.Text = _monthPicker.Description = _texts.Months[_calendar.Month - 1];
		_year.Text = _yearPicker.Description = _calendar.Year.ToString(CultureInfo.InvariantCulture);
		_back.IsActive = _calendar.CanGoBack;
		_forward.IsActive = _calendar.CanGoForward;
		_body.Content = _mode switch
		{
			Mode.Months => CreateMonths(),
			Mode.Years => CreateYears(),
			_ => CreateDays(),
		};
	}

	private Grid CreateDays()
	{
		var grid = CreateGrid(columns: 7, rows: 7);
		for (var i = 0; i < 7; i++)
		{
			grid.Add(new Label
			{
				Text = _texts.Weekdays[(i + 1) % 7],
				FontSize = 11,
				TextColor = Theme.MutedText,
				HorizontalOptions = LayoutOptions.Center,
				VerticalOptions = LayoutOptions.Center,
			}, i, 0);
		}

		var format = new Formatter(_texts);
		var days = _calendar.Days();
		for (var i = 0; i < days.Count; i++)
		{
			var day = days[i];
			var text = day.Date.Day.ToString(CultureInfo.InvariantCulture);
			var cell = CreateCell(text, day.IsSelected, day.IsAllowed, () => _calendar.Select(day.Date), isMuted: !day.IsInMonth);
			cell.Description = format.Date(day.Date);
			grid.Add(cell, i % 7, i / 7 + 1);
		}

		return grid;
	}

	private Grid CreateMonths()
	{
		var grid = CreateGrid(columns: 3, rows: 4);
		for (var month = 1; month <= 12; month++)
		{
			var picked = month;
			grid.Add(
				CreateCell(_texts.ShortMonths[month - 1], month == _calendar.Month, _calendar.IsMonthAllowed(month), () => _calendar.SelectMonth(picked)),
				(month - 1) % 3,
				(month - 1) / 3);
		}

		return grid;
	}

	private Grid CreateYears()
	{
		const int columns = 5;
		var years = _calendar.Max.Year - _calendar.Min.Year + 1;
		var grid = CreateGrid(columns, rows: Math.Max((years + columns - 1) / columns, 7));
		for (var i = 0; i < years; i++)
		{
			var year = _calendar.Min.Year + i;
			grid.Add(
				CreateCell(year.ToString(CultureInfo.InvariantCulture), year == _calendar.Year, true, () => _calendar.SelectYear(year)),
				i % columns,
				i / columns);
		}

		return grid;
	}

	/// <summary>A tappable cell. Picking a year or month leads back to the days.</summary>
	private Tappable CreateCell(string text, bool isSelected, bool isAllowed, Action pick, bool isMuted = false)
	{
		var cell = new Tappable
		{
			Corner = 11,
			Fill = isSelected ? Theme.Accent : Colors.Transparent,
			Description = text,
			Body = new Label
			{
				Text = text,
				FontAttributes = isSelected ? FontAttributes.Bold : FontAttributes.None,
				TextColor = isSelected ? Theme.OnAccent : isMuted ? Theme.MutedText : Theme.Text,
				HorizontalOptions = LayoutOptions.Center,
				VerticalOptions = LayoutOptions.Center,
			},
			IsActive = isAllowed,
		};
		cell.Clicked += (_, _) =>
		{
			pick();
			_mode = Mode.Days;
			Update();
		};
		return cell;
	}

	private static Tappable CreatePicker(Label label)
	{
		label.VerticalOptions = LayoutOptions.Center;
		return new Tappable
		{
			HeightRequest = 40,
			Fill = Theme.Raised,
			Body = new HorizontalStackLayout
			{
				Spacing = 8,
				HorizontalOptions = LayoutOptions.Center,
				Children = { label, Icons.Create(Icon.Down, Theme.MutedText, 10) },
			},
		};
	}

	private static Tappable CreateAction(string text, Color fill, Color textColor) => new()
	{
		HeightRequest = 46,
		Corner = 14,
		Fill = fill,
		Description = text,
		Body = new Label
		{
			Text = text,
			TextColor = textColor,
			FontSize = 15,
			FontAttributes = FontAttributes.Bold,
			HorizontalOptions = LayoutOptions.Center,
			VerticalOptions = LayoutOptions.Center,
		},
	};

	private static Grid CreateGrid(int columns, int rows)
	{
		var grid = new Grid { ColumnSpacing = 2, RowSpacing = 2 };
		for (var i = 0; i < columns; i++)
			grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
		for (var i = 0; i < rows; i++)
			grid.RowDefinitions.Add(new RowDefinition(GridLength.Star));
		return grid;
	}

	private static Grid CreateRow(GridLength[] widths, View[] views)
	{
		var grid = new Grid { ColumnSpacing = 8 };
		for (var i = 0; i < views.Length; i++)
		{
			grid.ColumnDefinitions.Add(new ColumnDefinition(widths[i]));
			grid.Add(views[i], i);
		}

		return grid;
	}
}
