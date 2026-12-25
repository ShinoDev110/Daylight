using System.Globalization;
using System.Text;
using Microsoft.Maui.Controls.Shapes;
using Path = Microsoft.Maui.Controls.Shapes.Path;

namespace Daylight.Controls;

/// <summary>The icons of the app.</summary>
public enum Icon
{
	None,
	Settings,
	Menu,
	Close,
	Left,
	Right,
	Down,
	Calendar,
	Check,
}

/// <summary>Line icons on a 24 by 24 grid.</summary>
public static class Icons
{
	private static readonly string Gear = CreateGear();

	public static Path Create(Icon icon, Color color, double size = 20, double thickness = 1.8) => new()
	{
		Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString(DataOf(icon))!,
		Stroke = color,
		StrokeThickness = thickness,
		StrokeLineCap = PenLineCap.Round,
		StrokeLineJoin = PenLineJoin.Round,
		Aspect = Stretch.Uniform,
		WidthRequest = size,
		HeightRequest = size,
		HorizontalOptions = LayoutOptions.Center,
		VerticalOptions = LayoutOptions.Center,
		InputTransparent = true,
	};

	/// <summary>The lines of an icon as SVG path data.</summary>
	private static string DataOf(Icon icon) => icon switch
	{
		Icon.Settings => Gear,
		Icon.Menu => "M3 6 L21 6 M3 12 L21 12 M3 18 L21 18",
		Icon.Close => "M5 5 L19 19 M19 5 L5 19",
		Icon.Left => "M15 4 L7 12 L15 20",
		Icon.Right => "M9 4 L17 12 L9 20",
		Icon.Down => "M4 8 L12 16 L20 8",
		Icon.Calendar => "M3 5 L21 5 L21 21 L3 21 Z M3 10 L21 10 M8 2 L8 7 M16 2 L16 7",
		Icon.Check => "M4 12.5 L10 18.5 L20 6.5",
		_ => "",
	};

	/// <summary>Calculates the teeth of the gear around a round hole.</summary>
	private static string CreateGear()
	{
		const int teeth = 8;
		var path = new StringBuilder();
		for (var i = 0; i < teeth; i++)
		{
			foreach (var (offset, radius) in new[] { (-0.30, 7.6), (-0.17, 10.4), (0.17, 10.4), (0.30, 7.6) })
			{
				var angle = (i + offset) * 2 * Math.PI / teeth;
				path.Append(path.Length == 0 ? 'M' : 'L').Append(CultureInfo.InvariantCulture,
					$"{12 + radius * Math.Sin(angle):0.##} {12 - radius * Math.Cos(angle):0.##} ");
			}
		}

		return path.Append("Z M15.2 12 A3.2 3.2 0 1 1 8.8 12 A3.2 3.2 0 1 1 15.2 12 Z").ToString();
	}
}
