using CommunityToolkit.Mvvm.ComponentModel;
using Daylight.Core.Localization;
using Daylight.Core.Models;

namespace Daylight.Core.ViewModels;

/// <summary>The value and rate of one metric, for the shown day and the day it is compared with.</summary>
public sealed partial class MetricViewModel(SunMetric metric) : ObservableObject
{
	public SunMetric Metric { get; } = metric;

	[ObservableProperty]
	public partial string Title { get; private set; } = "";

	[ObservableProperty]
	public partial string Value { get; private set; } = "";

	[ObservableProperty]
	public partial string Rate { get; private set; } = "";

	/// <summary>The value on the compared day; empty without a comparison.</summary>
	[ObservableProperty]
	public partial string OtherValue { get; private set; } = "";

	/// <summary>The rate on the compared day; empty without a comparison.</summary>
	[ObservableProperty]
	public partial string OtherRate { get; private set; } = "";

	/// <summary>How much the compared day differs, for example "31 min 56 s later".</summary>
	[ObservableProperty]
	public partial string Difference { get; private set; } = "";

	internal void Update(Texts texts, Formatter format, DayRecord day, DayRecord? other)
	{
		Title = Name(texts, Metric);
		Value = format.Value(Metric, day.Value(Metric));
		Rate = format.Rate(Metric, day.Rate(Metric));
		OtherValue = other is null ? "" : format.Value(Metric, other.Value(Metric));
		OtherRate = other is null ? "" : format.Rate(Metric, other.Rate(Metric));
		Difference = other is null ? "" : format.Difference(Metric, day.Value(Metric), other.Value(Metric));
	}

	private static string Name(Texts texts, SunMetric metric) => metric switch
	{
		SunMetric.Sunrise => texts.Sunrise,
		SunMetric.Sunset => texts.Sunset,
		_ => texts.DayLength,
	};
}
