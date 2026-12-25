using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Daylight.Core.Data;
using Daylight.Core.Localization;
using Daylight.Core.Models;
using Daylight.Core.Services;

namespace Daylight.Core.ViewModels;

/// <summary>Everything the main page shows, without any UI types.</summary>
public sealed partial class MainViewModel : ObservableObject
{
	private const string LanguageKey = "language";
	private const string HiddenSeriesKey = "hidden_series";
	private const string SidebarKey = "sidebar_open";

	private static readonly TimeZoneInfo Zurich = TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich");

	private readonly ISettingsStore _settings;
	private readonly TimeProvider _time;
	private readonly bool _isTouch;

	/// <param name="systemLanguage">Used until the user picks a language.</param>
	/// <param name="isTouch">True on phones, where hints talk about dragging instead of a mouse.</param>
	public MainViewModel(SunDataSet data, ISettingsStore settings, TimeProvider time, Language systemLanguage, bool isTouch)
	{
		Data = data;
		_settings = settings;
		_time = time;
		_isTouch = isTouch;

		Today = CurrentDate();
		Range = Timeframes.FromToday(TimeframePreset.OneYear, Today, data);
		Texts = Texts.For(Enum.TryParse<Language>(settings.Read(LanguageKey), out var saved) && Enum.IsDefined(saved) ? saved : systemLanguage);
		Format = new Formatter(Texts);
		IsSidebarOpen = settings.Read(SidebarKey) != bool.FalseString;

		var hidden = (settings.Read(HiddenSeriesKey) ?? "").Split(',');
		Toggles = [.. SunSeries.All.Select(s => new SeriesToggle(s, !hidden.Contains(KeyOf(s))))];
		foreach (var toggle in Toggles)
			toggle.PropertyChanged += (_, e) => OnToggleChanged(e.PropertyName);

		SelectOption(TimeframePreset.OneYear);
		UpdateLabels();
		UpdateDay();
	}

	/// <summary>The lines, axes or timeframe changed.</summary>
	public event EventHandler? ChartChanged;

	/// <summary>Only the marked dates changed.</summary>
	public event EventHandler? MarkersChanged;

	public SunDataSet Data { get; }

	/// <summary>The checkboxes for all six graphs.</summary>
	public IReadOnlyList<SeriesToggle> Toggles { get; }

	/// <summary>The checkboxes of the upper chart.</summary>
	public IEnumerable<SeriesToggle> ValueToggles => Toggles.Where(t => !t.Series.IsRate);

	/// <summary>The checkboxes of the lower chart.</summary>
	public IEnumerable<SeriesToggle> RateToggles => Toggles.Where(t => t.Series.IsRate);

	public IReadOnlyList<PresetOption> Presets { get; } = [.. Enum.GetValues<TimeframePreset>().Select(p => new PresetOption(p))];

	public MetricViewModel Sunrise { get; } = new(SunMetric.Sunrise);

	public MetricViewModel Sunset { get; } = new(SunMetric.Sunset);

	public MetricViewModel DayLength { get; } = new(SunMetric.DayLength);

	/// <summary>The current date in Zurich, wherever the device is.</summary>
	public DateOnly Today { get; private set; }

	/// <summary>The timeframe on display.</summary>
	public DateRange Range { get; private set; }

	/// <summary>The date that stays marked until it is released, or null.</summary>
	public DateOnly? PinnedDate { get; private set; }

	/// <summary>The date under the mouse or finger, or null.</summary>
	public DateOnly? HoverDate { get; private set; }

	/// <summary>The day whose values are shown large.</summary>
	public DateOnly ShownDate => PinnedDate ?? HoverDate ?? (Range.Contains(Today) ? Today : Range.Start);

	/// <summary>The day compared with the pinned one, or null.</summary>
	public DateOnly? OtherDate => PinnedDate is not null && HoverDate != PinnedDate ? HoverDate : null;

	/// <summary>All texts in the current language.</summary>
	[ObservableProperty]
	public partial Texts Texts { get; private set; }

	public Formatter Format { get; private set; }

	/// <summary>Whether the legend is open on the desktop. Remembered between starts.</summary>
	[ObservableProperty]
	public partial bool IsSidebarOpen { get; set; }

	/// <summary>True while the start and end dates can be edited.</summary>
	[ObservableProperty]
	public partial bool IsCustomRange { get; private set; }

	[ObservableProperty]
	public partial string RangeStartText { get; private set; } = "";

	[ObservableProperty]
	public partial string RangeEndText { get; private set; } = "";

	[ObservableProperty]
	public partial string ShownDateText { get; private set; } = "";

	/// <summary>The line below the date: the compared day, a hint, or how far away the day is.</summary>
	[ObservableProperty]
	public partial string ShownDateNote { get; private set; } = "";

	[ObservableProperty]
	public partial bool IsPinned { get; private set; }

	/// <summary>True if there is a marked day to let go of. A finger leaves its line behind, a mouse doesn't.</summary>
	[ObservableProperty]
	public partial bool CanRelease { get; private set; }

	/// <summary>Follows the pinned day, or today, but never the mouse.</summary>
	[ObservableProperty]
	public partial Season Season { get; private set; }

	/// <summary>Changing it updates every text and is remembered.</summary>
	public Language Language
	{
		get => Texts.Language;
		set
		{
			if (value == Texts.Language)
				return;

			Texts = Texts.For(value);
			Format = new Formatter(Texts);
			_settings.Write(LanguageKey, value.ToString());
			UpdateLabels();
			UpdateDay();
			OnPropertyChanged();
			ChartChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>Switches to a timeframe starting today, or offers the current one for editing.</summary>
	[RelayCommand]
	private void SelectPreset(PresetOption option)
	{
		SelectOption(option.Preset);
		if (option.Preset != TimeframePreset.Custom)
			SetRange(Timeframes.FromToday(option.Preset, Today, Data));
	}

	/// <summary>Changes the start of the timeframe and switches to the custom one.</summary>
	public void SetRangeStart(DateOnly start)
	{
		SelectOption(TimeframePreset.Custom);
		SetRange(Timeframes.WithStart(Range, start, Data));
	}

	/// <summary>Changes the end of the timeframe and switches to the custom one.</summary>
	public void SetRangeEnd(DateOnly end)
	{
		SelectOption(TimeframePreset.Custom);
		SetRange(Timeframes.WithEnd(Range, end, Data));
	}

	/// <summary>Marks the date under the mouse or finger; null when it leaves the charts.</summary>
	public void Hover(DateOnly? date)
	{
		if (HoverDate == date)
			return;

		HoverDate = date;
		UpdateDay();
	}

	/// <summary>Pins a day inside the timeframe.</summary>
	public void Pin(DateOnly date)
	{
		PinnedDate = Data.Clamp(date);
		HoverDate = null;
		UpdateDay();
	}

	/// <summary>Lets go of the pinned day, and on phones also of the line that was left behind.</summary>
	[RelayCommand]
	public void Release()
	{
		PinnedDate = null;
		if (_isTouch)
			HoverDate = null;
		UpdateDay();
	}

	/// <summary>Pins any day and moves the timeframe if the day is outside of it.</summary>
	public void ShowDate(DateOnly date)
	{
		date = Data.Clamp(date);
		PinIn(Timeframes.CenterOn(Range, date, Data), date);
	}

	[RelayCommand(CanExecute = nameof(CanStepBack))]
	private void StepBack() => Step(-1);

	[RelayCommand(CanExecute = nameof(CanStepForward))]
	private void StepForward() => Step(1);

	private bool CanStepBack => ShownDate > Data.First;

	private bool CanStepForward => ShownDate < Data.Last;

	/// <summary>Call regularly, as the day can change while the app is open.</summary>
	public void RefreshToday()
	{
		var (before, now) = (Today, CurrentDate());
		if (now == before)
			return;

		Today = now;
		var preset = Presets.First(p => p.IsSelected).Preset;
		if (preset != TimeframePreset.Custom && Range == Timeframes.FromToday(preset, before, Data))
		{
			// A timeframe that started today keeps doing so, unless that would lose the pinned day.
			var range = Timeframes.FromToday(preset, now, Data);
			if (PinnedDate is not { } pinned || range.Contains(pinned))
			{
				SetRange(range);
				return;
			}
		}

		UpdateDay();
		ChartChanged?.Invoke(this, EventArgs.Empty);
	}

	partial void OnIsSidebarOpenChanged(bool value) => _settings.Write(SidebarKey, value.ToString());

	/// <summary>Pins the day before or after the shown one and keeps the compared day if it is still visible.</summary>
	private void Step(int days)
	{
		var date = ShownDate.AddDays(days);
		var other = OtherDate;
		PinIn(Timeframes.SlideTo(Range, date, Data), date);
		if (other is { } compared && Range.Contains(compared))
			Hover(compared);
	}

	/// <summary>Pins a day in a timeframe of the same length, so the selected preset stays.</summary>
	private void PinIn(DateRange range, DateOnly date)
	{
		PinnedDate = date;
		if (range != Range)
			SetRange(range);
		Pin(date);
	}

	/// <summary>Shows another timeframe and drops marked days that are no longer in it.</summary>
	private void SetRange(DateRange range)
	{
		Range = range;
		HoverDate = null;
		if (PinnedDate is { } pinned && !range.Contains(pinned))
			PinnedDate = null;

		UpdateRangeTexts();
		UpdateDay();
		ChartChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>Highlights a timeframe button without changing the timeframe.</summary>
	private void SelectOption(TimeframePreset preset)
	{
		foreach (var option in Presets)
			option.IsSelected = option.Preset == preset;
		IsCustomRange = preset == TimeframePreset.Custom;
	}

	/// <summary>Remembers which graphs are hidden and redraws the charts.</summary>
	private void OnToggleChanged(string? property)
	{
		if (property != nameof(SeriesToggle.IsVisible))
			return;

		_settings.Write(HiddenSeriesKey, string.Join(',', Toggles.Where(t => !t.IsVisible).Select(t => KeyOf(t.Series))));
		ChartChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>Refreshes the texts that depend only on the language.</summary>
	private void UpdateLabels()
	{
		foreach (var toggle in Toggles)
		{
			toggle.Label = toggle.Series.Metric switch
			{
				SunMetric.Sunrise => Texts.SunriseInLegend,
				SunMetric.Sunset => Texts.SunsetInLegend,
				_ => Texts.DayLength,
			};
		}

		foreach (var option in Presets)
		{
			option.Label = option.Preset switch
			{
				TimeframePreset.OneMonth => Texts.OneMonth,
				TimeframePreset.OneYear => Texts.OneYear,
				TimeframePreset.FiveYears => Texts.FiveYears,
				_ => Texts.Custom,
			};
		}

		UpdateRangeTexts();
	}

	private void UpdateRangeTexts()
	{
		RangeStartText = Format.ShortDate(Range.Start);
		RangeEndText = Format.ShortDate(Range.End);
	}

	/// <summary>Refreshes everything that depends on the shown or compared day.</summary>
	private void UpdateDay()
	{
		var shown = Data[ShownDate];
		var other = OtherDate is { } date ? Data[date] : null;

		ShownDateText = Format.Date(shown.Date);
		ShownDateNote = other is not null ? string.Format(Texts.Comparison, Format.Date(other.Date))
			: PinnedDate is not null ? _isTouch ? Texts.CompareHintTouch : Texts.CompareHintMouse
			: Format.RelativeDay(shown.Date, Today);
		IsPinned = PinnedDate is not null;
		CanRelease = IsPinned || (_isTouch && HoverDate is not null);
		Season = Seasons.Of(PinnedDate ?? Today);

		foreach (var metric in new[] { Sunrise, Sunset, DayLength })
			metric.Update(Texts, Format, shown, other);

		StepBackCommand.NotifyCanExecuteChanged();
		StepForwardCommand.NotifyCanExecuteChanged();
		MarkersChanged?.Invoke(this, EventArgs.Empty);
	}

	private DateOnly CurrentDate() => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(_time.GetUtcNow(), Zurich).DateTime);

	/// <summary>The name of a graph in the settings, for example "SunriseRate". Renaming one resets that setting.</summary>
	private static string KeyOf(SunSeries series) => series.IsRate ? $"{series.Metric}Rate" : $"{series.Metric}";
}
