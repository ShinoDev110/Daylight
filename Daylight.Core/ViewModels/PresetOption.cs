using CommunityToolkit.Mvvm.ComponentModel;
using Daylight.Core.Services;

namespace Daylight.Core.ViewModels;

/// <summary>One button of the timeframe selector.</summary>
public sealed partial class PresetOption(TimeframePreset preset) : ObservableObject
{
	public TimeframePreset Preset { get; } = preset;

	[ObservableProperty]
	public partial string Label { get; set; } = "";

	[ObservableProperty]
	public partial bool IsSelected { get; set; }
}
