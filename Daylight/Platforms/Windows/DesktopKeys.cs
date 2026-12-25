using Daylight.Views;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace Daylight.WinUI;

/// <summary>Arrow keys move the marked date by a day, and Escape closes popups.</summary>
internal static class DesktopKeys
{
	/// <summary>Listens on the whole window, so the keys work wherever the focus is.</summary>
	public static void Attach(MainPage page)
	{
		if (page.Window?.Handler?.PlatformView is not Microsoft.UI.Xaml.Window { Content: { } content })
			return;

		content.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler((_, e) =>
		{
			switch (e.Key)
			{
				case VirtualKey.Left:
				case VirtualKey.Right:
					page.Step(isForward: e.Key == VirtualKey.Right);
					break;
				case VirtualKey.Escape:
					page.ClosePopup();
					break;
			}
		}), handledEventsToo: true);
	}
}
