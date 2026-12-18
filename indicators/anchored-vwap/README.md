# Multi-Anchored VWAP

A flexible anchored VWAP indicator for TradingView. Plots a daily High/Low VWAP pair anchored to a configurable time-of-day, plus up to 5 additional fully-configurable VWAPs, each with optional standard deviation bands.

## Features

### Primary High/Low VWAP pair
- At a configurable time-of-day (default **06:00 ET**), two VWAPs are anchored:
  - One seeded from the anchor bar's **high**
  - One seeded from the anchor bar's **low**
- Both reset every day at the same time.
- Each gets its own color and optional standard deviation bands sharing the same multiplier.

### RTH Open Line (09:30 ET opening price)
- Blue horizontal line at the **open of the first bar of the session window** (default `0930-1600` ET).
- **Past days:** the line spans only that day's session window (09:30 → 16:00).
- **Current day:** the line extends to the far right edge of the chart, with an optional price label.
- When the next day's 09:30 bar prints, the previous line stops extending and a new one starts.
- Configurable color, width, style (solid/dashed/dotted).

### 5 extra anchored VWAPs
- Each slot independently toggleable.
- Two modes per slot:
  - **Recurring** — re-anchors daily at a chosen time-of-day (e.g. 09:30 ET RTH open, 16:00 ET RTH close, 00:00 ET daily reset).
  - **One-shot** — anchors once at a specific date/time and runs forward indefinitely. Use for earnings dates, FOMC announcements, swing highs/lows, breakout pivots, etc.
- Configurable source, color, line width, std-dev band toggle and multiplier per slot.

### Timezones supported
- America/New_York, America/Chicago, America/Los_Angeles
- Europe/London, Europe/Berlin
- Asia/Tokyo, Asia/Hong_Kong
- Australia/Sydney
- UTC

## Installation

1. Open TradingView, go to **Pine Editor**.
2. Paste the contents of [`anchored-vwap.pine`](./anchored-vwap.pine).
3. Click **Save**, then **Add to chart**.

## Configuration

All settings are exposed in the indicator's settings dialog, grouped by anchor:

| Group | Setting | Default | Notes |
|---|---|---|---|
| Primary | Show primary VWAPs | on | Master toggle for the high/low pair |
| Primary | Anchor time window | `0600-0601` | Pine session string. First bar entering this window resets both VWAPs |
| Primary | Timezone | `America/New_York` | |
| Primary | Source (after anchor bar) | `hlc3` | Used for every bar after the anchor bar — the anchor bar itself uses `high` / `low` respectively |
| Primary | Show std-dev bands | on | |
| Primary | Std-dev multiplier | `1.0` | |
| Primary | High-anchored color | red | |
| Primary | Low-anchored color | green | |
| RTH Open Line | Show open line | on | |
| RTH Open Line | Session window | `0930-1600` | Line starts at the OPEN of the first bar in the window; past days end at the window's last bar |
| RTH Open Line | Timezone | `America/New_York` | |
| RTH Open Line | Color / width / style | blue / 2 / Solid | |
| RTH Open Line | Show price label (current day) | on | |
| Extra 1–5 | Enabled | off | |
| Extra 1–5 | Mode | Recurring (slots 1–3) / One-shot (slots 4–5) | |
| Extra 1–5 | Recurring time window | varies | Used when mode = Recurring |
| Extra 1–5 | One-shot date/time | 2026-01-01 09:30 ET | Used when mode = One-shot |
| Extra 1–5 | Source / bands / multiplier / color / width | | |

### Anchor time window — how to set

The anchor uses Pine Script's session string format: `HHMM-HHMM`. The indicator anchors on the **first bar** that enters the window each day.

Recommendation: use a 1-minute window matching the bar interval, e.g. `0600-0601` for a 6:00 AM anchor. On chart intervals coarser than 1 minute, the first bar that overlaps the window will fire.

### Example configurations

- **US pre-market low / overnight context**: Primary 06:00 ET (default).
- **RTH open**: Extra slot, Recurring, `0930-0931`, `America/New_York`.
- **RTH close**: Extra slot, Recurring, `1600-1601`, `America/New_York`.
- **Daily session reset**: Extra slot, Recurring, `0000-0001`, `America/New_York` (or the exchange's local midnight).
- **London open**: Extra slot, Recurring, `0800-0801`, `Europe/London`.
- **Asia open**: Extra slot, Recurring, `0900-0901`, `Asia/Tokyo`.
- **Earnings reaction**: Extra slot, One-shot, set to the timestamp immediately after the earnings release.
- **FOMC announcement**: Extra slot, One-shot, set to 14:00 ET on the announcement day.
- **Swing high / low pivot**: Extra slot, One-shot, set to the bar of the pivot.

## Notes & caveats

- **VWAP needs volume.** On instruments without volume data (some indices, some FX feeds) the VWAP will be flat / unreliable. Use a feed that publishes volume.
- **Anchor bar contribution.** The primary pair seeds the VWAP with `high` (resp. `low`) on the anchor bar. From the next bar onward, both VWAPs use the configured source. This makes both lines originate exactly at the anchor bar's high and low.
- **Std-dev bands** are computed via Pine's built-in `ta.vwap()` band output — sample standard deviation of source values weighted by volume.
- **Repaint behavior.** Anchored VWAPs do not repaint historical values once an anchor has fired. The current (real-time) bar updates with each tick until close, as expected.
- **Open line history.** Drawn with Pine `line` objects (max 500), so roughly the last 500 days of open lines are kept. Use a chart interval ≤ 30m so a bar actually opens at 09:30.
- **One-shot mode.** If the configured one-shot timestamp is before the available history, the anchor will fire on the earliest available bar.

## Publishing to the TradingView community

When publishing this script:

- Use the suggested title **Multi-Anchored VWAP — High/Low Pair + 5 Slots**.
- Mark as **Open-source**.
- Recommended description (copy-paste-ready):

> Multi-Anchored VWAP plots a daily High/Low VWAP pair anchored to a configurable time-of-day (default 06:00 ET), a 09:30 ET RTH opening-price line (extends right on the current day), plus up to 5 additional VWAPs you can anchor either recurringly (time-of-day) or once (specific date/time). Each VWAP supports optional standard deviation bands. Useful for tracking institutional volume-weighted reference levels across sessions, events (earnings, FOMC), and pivots.
>
> Primary anchor: at the anchor bar each day, two VWAPs are seeded — one from the bar's high, one from its low — and both run forward until the next day's anchor.
>
> Extra slots: each can be set to "Recurring" (re-anchors daily at a chosen time-of-day) or "One-shot" (anchored once to a specific date/time). All standard timezones supported.

- Tag suggestions: `VWAP`, `Anchored`, `Volume`, `Sessions`, `Intraday`.
- License: include the file header / a LICENSE link.

## Source

[`anchored-vwap.pine`](./anchored-vwap.pine)

An ATAS / ATAS X C# port lives in [`atas/anchored-vwap/`](../../atas/anchored-vwap/).
