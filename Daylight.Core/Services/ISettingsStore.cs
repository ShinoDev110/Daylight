namespace Daylight.Core.Services;

/// <summary>Remembers small settings between starts.</summary>
public interface ISettingsStore
{
	/// <summary>The saved value, or null if there is none yet.</summary>
	string? Read(string key);

	void Write(string key, string value);
}
