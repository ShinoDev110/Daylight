namespace Daylight.Core.Services;

/// <summary>The four seasons, which colour the background.</summary>
public enum Season
{
	Winter,
	Spring,
	Summer,
	Autumn,
}

/// <summary>
/// Astronomical seasons in Zurich, from the equinoxes and solstices.
/// Uses the method from Jean Meeus, "Astronomical Algorithms", chapter 27, valid for the years 2000 to 3000.
/// </summary>
public static class Seasons
{
	// Julian day of the event in the year 2000, then the coefficients for later years.
	private static readonly double[][] MeanEvents =
	[
		[2451623.80984, 365242.37404, 0.05169, -0.00411, -0.00057], // March equinox
		[2451716.56767, 365241.62603, 0.00325, 0.00888, -0.00030], // June solstice
		[2451810.21715, 365242.01767, -0.11575, 0.00337, 0.00078], // September equinox
		[2451900.05952, 365242.74049, -0.06223, -0.00823, 0.00032], // December solstice
	];

	private static readonly (double A, double B, double C)[] PeriodicTerms =
	[
		(485, 324.96, 1934.136), (203, 337.23, 32964.467), (199, 342.08, 20.186), (182, 27.85, 445267.112),
		(156, 73.14, 45036.886), (136, 171.52, 22518.443), (77, 222.54, 65928.934), (74, 296.72, 3034.906),
		(70, 243.58, 9037.513), (58, 119.81, 33718.147), (52, 297.17, 150.678), (50, 21.02, 2281.226),
		(45, 247.54, 29929.562), (44, 325.15, 31555.956), (29, 60.93, 4443.417), (18, 155.12, 67555.328),
		(17, 288.79, 4562.452), (16, 198.04, 62894.029), (14, 199.76, 31436.921), (12, 95.39, 14577.848),
		(12, 287.11, 31931.756), (12, 320.81, 34777.259), (9, 227.73, 1222.114), (8, 15.45, 16859.074),
	];

	/// <summary>The season of a day. The day of an equinox or solstice already counts as the new season.</summary>
	public static Season Of(DateOnly date)
	{
		if (date < FirstDay(Season.Spring, date.Year))
			return Season.Winter;
		if (date < FirstDay(Season.Summer, date.Year))
			return Season.Spring;
		if (date < FirstDay(Season.Autumn, date.Year))
			return Season.Summer;
		return date < FirstDay(Season.Winter, date.Year) ? Season.Autumn : Season.Winter;
	}

	/// <summary>The day in Zurich on which a season starts in the given year. Winter means the one starting in December.</summary>
	public static DateOnly FirstDay(Season season, int year)
	{
		var (index, utcOffsetHours) = season switch
		{
			Season.Spring => (0, 1),
			Season.Summer => (1, 2),
			Season.Autumn => (2, 2),
			_ => (3, 1),
		};
		return DateOnly.FromDateTime(EventUtc(index, year).AddHours(utcOffsetHours));
	}

	/// <summary>The moment of an equinox or solstice, accurate to about a minute.</summary>
	/// <param name="index">Row in <see cref="MeanEvents"/>.</param>
	private static DateTime EventUtc(int index, int year)
	{
		var m = MeanEvents[index];
		var y = (year - 2000) / 1000.0;
		var mean = m[0] + y * (m[1] + y * (m[2] + y * (m[3] + y * m[4])));

		var t = (mean - 2451545.0) / 36525;
		var w = double.DegreesToRadians(35999.373 * t - 2.47);
		var lambda = 1 + 0.0334 * Math.Cos(w) + 0.0007 * Math.Cos(2 * w);
		var sum = PeriodicTerms.Sum(p => p.A * Math.Cos(double.DegreesToRadians(p.B + p.C * t)));
		var julianDay = mean + 0.00001 * sum / lambda;

		// The formula gives Terrestrial Time, which is a little over a minute ahead of UTC.
		return new DateTime(2000, 1, 1, 12, 0, 0, DateTimeKind.Utc).AddDays(julianDay - 2451545.0).AddSeconds(-70);
	}
}
