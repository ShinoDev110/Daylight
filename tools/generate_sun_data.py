"""Generate data/zurich_sun_2020-2050.csv (developer tool, not part of the app).

Setup:  pip install astral==3.2 tzdata
Run:    python tools/generate_sun_data.py

Columns
  date                      ISO date
  sunrise, sunset           Zurich clock time, including summer time
  utc_offset_h              1 = winter time, 2 = summer time
  day_length_s              seconds between sunrise and sunset
  *_rate_min_per_day        change per day, averaged over the day before and after,
                            ignoring clock changes; negative sunrise/sunset = earlier
"""
import csv
from datetime import date, timedelta
from pathlib import Path
from zoneinfo import ZoneInfo

from astral import Observer
from astral.sun import sunrise, sunset

START, END = date(2020, 1, 1), date(2050, 12, 31)
ZURICH = Observer(latitude=47.3769, longitude=8.5417, elevation=0)
TZ = ZoneInfo("Europe/Zurich")
DAY = timedelta(days=1)
OUT = Path(__file__).resolve().parent.parent / "data" / "zurich_sun_2020-2050.csv"


def clock(t):
    return (t + timedelta(microseconds=500_000)).strftime("%H:%M:%S")


def rate(before, after):
    """Minutes per day between two UTC times that are two days apart."""
    return ((after - before) - 2 * DAY).total_seconds() / 120


def main():
    # One extra day at each end, so the first and last rates are exact too.
    days = [START + i * DAY for i in range(-1, (END - START).days + 2)]
    utc = ZoneInfo("UTC")
    rise = [sunrise(ZURICH, d, tzinfo=TZ).astimezone(utc) for d in days]
    sett = [sunset(ZURICH, d, tzinfo=TZ).astimezone(utc) for d in days]

    OUT.parent.mkdir(exist_ok=True)
    with OUT.open("w", encoding="utf-8", newline="") as f:
        w = csv.writer(f, lineterminator="\n")
        w.writerow(["date", "sunrise", "sunset", "utc_offset_h", "day_length_s",
                    "sunrise_rate_min_per_day", "sunset_rate_min_per_day",
                    "day_length_rate_min_per_day"])
        for i in range(1, len(days) - 1):
            up, down = rise[i].astimezone(TZ), sett[i].astimezone(TZ)
            r_up, r_down = rate(rise[i - 1], rise[i + 1]), rate(sett[i - 1], sett[i + 1])
            w.writerow([days[i], clock(up), clock(down),
                        int(up.utcoffset().total_seconds() // 3600),
                        round((sett[i] - rise[i]).total_seconds()),
                        f"{r_up:.3f}", f"{r_down:.3f}", f"{r_down - r_up:.3f}"])


if __name__ == "__main__":
    main()
