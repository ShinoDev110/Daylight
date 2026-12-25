# Daylight

Shows when the sun rises and sets in Zurich, how long the day is, and how fast that changes. For Windows 11 and Android, completely offline.

## What it can do

- Two charts: sunrise, sunset and day length on top, their change per day below
- Any timeframe from 2020 to 2050
- Tap or click a day to pin it, then compare it with any other day
- Show or hide each graph
- English and German
- A background that follows the season

## Build

Needs the .NET 10 SDK or newer with the MAUI workload.

```
dotnet build Daylight.Release -c Release
```

This puts `Daylight.exe` and `Daylight.apk` into `bin`. Use `Release-Windows` or `Release-Android` to build just one of them.

The tests run with `dotnet test Daylight.Core.Tests`.
