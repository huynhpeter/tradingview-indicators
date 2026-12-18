# Multi-Anchored VWAP — ATAS / ATAS X port

C# port of the TradingView [`anchored-vwap`](../../indicators/anchored-vwap/) indicator for the ATAS platform. It does the same things:

- **Primary High/Low VWAP pair**, anchored daily at a set time (default **06:00 ET**). One VWAP starts from the anchor bar's high, the other from its low.
- **RTH Open Line**: a blue horizontal line at the **09:30 ET opening price**. On past days the line runs only from 09:30 to 16:00. On the current day it extends to the right edge of the chart.
- **5 extra VWAP slots**. Each one is either *Recurring* (re-anchors at a time of day) or *One-shot* (anchors once at a date and time).
- Optional standard deviation bands on every VWAP.
- Timezones handle daylight saving time (America/New_York and the others).

## Installation

ATAS loads custom indicators as compiled .NET DLLs. You can't paste source code into ATAS the way you paste into TradingView's Pine Editor. This folder includes a project file, [`MultiAnchoredVwap.csproj`](./MultiAnchoredVwap.csproj), that builds against your installed ATAS X.

### ATAS X on macOS

1. Install the **.NET 10 SDK** (one time):
   ```
   brew install --cask dotnet-sdk
   ```
   You can also use the macOS installer from <https://dotnet.microsoft.com/download/dotnet/10.0>.
2. Build and install it:
   ```
   cd atas/anchored-vwap
   dotnet build -c Release -p:Deploy=true
   ```
   This builds `MultiAnchoredVwap.dll` and copies it to `~/Library/Application Support/ATAS/Indicators`. ATAS X watches that folder and loads the new DLL about a second later, without a restart.
3. In ATAS X, open a chart, click **Indicators**, search for **Multi-Anchored VWAP (MA-VWAP)**, and add it.

Alternative to `-p:Deploy=true`: run `dotnet build -c Release`, then in the **Indicators** window click **Add custom indicator** (bottom-left) and select `bin/Release/net10.0/MultiAnchoredVwap.dll`.

If the build can't find the ATAS DLLs, the app isn't at the default location. Add `-p:AtasDir="/path/to/ATAS X.app/Contents/MonoBundle"` to the build command.

### Windows

Same steps, but pass the folder that contains `ATAS.Indicators.dll`:
```
dotnet build -c Release -p:AtasDir="C:\Program Files\ATAS X" -p:Deploy=true
```
On Windows the DLL is copied to `%AppData%\ATAS X\Indicators`.

### Updating

After changing `MultiAnchoredVwap.cs`, run the same build command again. ATAS X reloads the changed DLL automatically.

### If it doesn't show up

Check the ATAS X log (`~/Library/Application Support/ATAS/Logs`) for a `Rejected assembly` warning, which names the type that blocked loading. This indicator uses no WPF types, so it shouldn't be rejected.

> References: [ATAS X indicator developer docs](https://docs.atas.net/en/md_DataFeedsCore_2Docs_2en_20200__ATASX__Indicator.html), [ATAS sample indicators](https://github.com/AtasPlatform/Indicators).

## Configuration

| Group | Setting | Default | Notes |
|---|---|---|---|
| Primary | Show primary VWAPs | on | |
| Primary | Anchor time (HH:MM) | `06:00` | |
| Primary | Timezone | America/New_York | |
| Primary | Source (after anchor bar) | HLC3 | The anchor bar itself uses high (or low) |
| Primary | Show std-dev bands / multiplier | on / `1.0` | |
| RTH Open Line | Show open line | on | |
| RTH Open Line | Open time (HH:MM) | `09:30` | The line uses the **open** of the first bar at or after this time |
| RTH Open Line | Past-day line ends at (HH:MM) | `16:00` | Today's line always extends to the right edge |
| RTH Open Line | Timezone | America/New_York | |
| RTH Open Line | Line | blue, width 2 | Color, width and dash style |
| RTH Open Line | Show price label (current day) | on | Price tag on the price axis |
| Extra 1–5 | Enabled | off | |
| Extra 1–5 | Mode | Recurring (1–3) / One-shot (4–5) | |
| Extra 1–5 | Recurring time | 09:30 / 16:00 / 00:00 / 09:30 / 09:30 | |
| Extra 1–5 | Timezone | America/New_York | |
| Extra 1–5 | One-shot date/time | 2026-01-01 09:30 | Entered in the slot's timezone |
| Extra 1–5 | Source / bands / multiplier | HLC3 / on / `1.0` | |

You set VWAP and band colors, widths and line styles in each data series' own settings, under the indicator's **Drawing** section.

## Differences from the TradingView version

- The VWAP anchors fire on the **first bar at or after** the anchor time, provided that bar starts within one bar-length of it. Pine fires on the first bar inside a 1-minute session window. On normal intraday charts the result is the same. The ATAS version also anchors on time frames coarser than 1 minute, where the anchor time falls inside a bar.
- On non-time charts (tick, range, volume, renko), "first bar at/after the time" is still correct. The open line then uses the open of the first bar that **starts** at or after 09:30.
- Use a chart period of 30 minutes or less for the open line. On a 1-hour chart there is no bar that opens at 09:30.

## Compile status

Not compiled yet: the .NET SDK wasn't installed on the machine where this was written. Every ATAS API member the file uses (`SetPointOfEndLine`, `PenSettings`, `GetXByBar`, `RenderStringFormat`, and so on) was checked against the DLLs inside the installed `ATAS X.app`. If the build reports an error, paste it back and it can be fixed quickly.

---

## Bookmap-style settings for the ATAS X Heatmap

These are for the dedicated **Heatmap** chart in ATAS X with a dxFeed feed, tuned for ES.

### Step 0: Connector (required)
In **Connections → dxFeed → Connector settings**:

| Setting | Value |
|---|---|
| Use limited order book | **off** (full depth). If ATAS lags, turn it on with Levels count **100–200**. Don't use 0 |
| Days back | 99 (fine) |

Reconnect dxFeed afterwards and reopen the heatmap. Without full depth the heatmap only shows about 10 levels on each side, which looks like noise and isn't useful.

### Display
| Setting | Value |
|---|---|
| Show Heatmap | on |
| Show Best Prices | on |
| Best Price Bid / Ask Color | default |
| Bubbles | on |
| Stop bubbles | **on** |
| Palette | default (navy → blue → white → yellow → red) |
| Brightness | 1 |
| Bubble Scaling | **Linear** |
| Bubble Fill | DominantSide |
| Bubble Calculation | Volume |
| Bubble / Stop bubble colors | default |
| Bubble Max Radius | **20** |
| Bubble Aggregation Window | **5** (merges prints into fewer, larger dots like Bookmap) |
| 3D Mode | off |
| Show Tooltip | on |

### Auto Shift
| Setting | Value |
|---|---|
| Auto Shift | on |
| Trigger Margin (%) | **5** |
| Target Margin (%) | **10** |
| Rearm Margin (%) | **15** |

These margins appear to be measured from the **right edge** of the chart. With 25/35/45, the live edge sat about 40% from the right and the rest of the screen was empty projection. Bookmap keeps the live edge near the right side. ATAS requires **Trigger < Target < Rearm**, so enter Trigger first, then Target, then Rearm.

### Cutoff
| Setting | Value |
|---|---|
| Upper Percentile | 99 (ignored while Upper Exact is on) |
| Lower Percentile | 85 (ignored while Lower Exact is on) |
| Upper Exact Enabled / Value | **on / 250** (ES RTH) |
| Lower Exact Enabled / Value | **on / 40** (ES RTH) |
| Include Zeros | off |
| Breakpoint Percent | 90 |
| Scale Mode | Linear |
| Color Stabilization Preset | the most stable or slowest option (Balanced if there isn't one) |
| Deadband / Snap / Rise / Fall / Lookup values | default (controlled by the preset) |

**Why fixed contrast:** with percentiles, ordinary 20–60 lot ES levels still render medium blue, which fills the screen with stripes. Bookmap's background is near black. With Lower Exact at 40, normal levels go dark and only real size lights up: about 100 shows yellow, and 250 or more shows red or white. To retune, read the sizes in the depth labels on the right. Set Lower Exact to about the typical level size and Upper Exact to about the biggest walls. Overnight and for other instruments, use smaller values.

### Smoothing
| Setting | Value |
|---|---|
| Smoothing mode | **Off** (or Manual with sigma 0). Bookmap doesn't blur levels |

### Depth Indicator
| Setting | Value |
|---|---|
| Show Depth Indicator | on |
| Width Percent | **12** |
| Bar Width Percent | 10 |
| Opacity | 1 |
| Bid / Ask Color | default |
| Show Labels | on |
| Backdrop Steepness / Color | default |

### Volume Histogram
| Setting | Value |
|---|---|
| Show Volume Histogram | on |
| Show Labels | **off** |
| Histogram Calculation | **Volume** |
| Height Percent | **10** |
| Opacity | 0.85 |
| Buy / Sell Color | default |

### Level Splitter, Time Grid, Data delays
All defaults.

### Other / Trading
| Setting | Value |
|---|---|
| Mouse wheel behavior | Zoom XY (or a time-only zoom option, plus zooming on the price axis) |
| One-Click Mode | off (avoids accidental orders) |
| Rest of Trading | your preference |

### Zoom
- Price axis: about **25–35 ES points** on screen (8–12 px per tick). At 100+ points, each tick is about 3 px and the levels blur into stripes.
- Time axis: about **10–15 minutes** of history across the screen. At 35 minutes or more, pulls and refreshes of walls are hard to see.
- The heatmap only has depth from the moment the chart was opened. The empty area on the left is expected, so open the chart before the session you trade.

### Tuning
- Too much yellow, orange or red → raise **Lower Percentile** (or the Lower Exact value).
- Walls you can see in the DOM don't stand out → lower **Upper Percentile** (or the Upper Exact value).
- Too many bubbles → raise the Aggregation Window. Bubbles too sparse → lower it.
- Save the result as a template per instrument.
