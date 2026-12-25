namespace Daylight.Core.Services;

/// <summary>Remembers small settings between starts.</summary>
public interface ISettingsStore
{
	string? Read(string key);

	void Write(string key, string value);
}
