using CommunityToolkit.Mvvm.ComponentModel;
using Daylight.Core.Models;

namespace Daylight.Core.ViewModels;

/// <summary>One checkbox of the legend.</summary>
public sealed partial class SeriesToggle(SunSeries series, bool isVisible) : ObservableObject
{
	public SunSeries Series { get; } = series;

	[ObservableProperty]
	public partial bool IsVisible { get; set; } = isVisible;

	[ObservableProperty]
	public partial string Label { get; set; } = "";
}
