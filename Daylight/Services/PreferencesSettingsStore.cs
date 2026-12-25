using Daylight.Core.Services;

namespace Daylight.Services;

/// <summary>Keeps settings on the device.</summary>
public sealed class PreferencesSettingsStore : ISettingsStore
{
	public string? Read(string key) => Preferences.Default.Get<string?>(key, null);

	public void Write(string key, string value) => Preferences.Default.Set(key, value);
}
