// =============================================================================
// Multi-Anchored VWAP — ATAS / ATAS X port of indicators/anchored-vwap
//
// Primary anchor: at a configurable time-of-day (default 06:00 ET) two VWAPs
// are anchored — one seeded from the anchor bar's HIGH, one from its LOW.
//
// RTH Open Line: horizontal line at the OPEN of the first bar at/after 09:30 ET.
// Past days span the session window (09:30–16:00); the current day extends to
// the right edge of the chart.
//
// Plus 5 extra VWAP slots, each Recurring (daily time-of-day) or One-shot.
// Every VWAP supports optional standard deviation bands.
//
// Line colors / widths / styles for the VWAPs and bands are edited in the
// indicator's "Drawing" section (each data series is configurable in ATAS).
// =============================================================================
namespace PHuynh.Indicators;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Drawing;
using System.Globalization;

using ATAS.Indicators;
using ATAS.Indicators.Drawing;

using OFT.Rendering.Context;
using OFT.Rendering.Settings;
using OFT.Rendering.Tools;

using Color = System.Drawing.Color;

[DisplayName("Multi-Anchored VWAP (MA-VWAP)")]
public class MultiAnchoredVwap : Indicator
{
	#region Nested types

	public enum AnchorMode
	{
		[Display(Name = "Recurring (time-of-day)")]
		Recurring,

		[Display(Name = "One-shot (date/time)")]
		OneShot
	}

	public enum PriceSource
	{
		Close,
		HL2,
		HLC3,
		OHLC4
	}

	public enum Zone
	{
		[Display(Name = "America/New_York")] NewYork,
		[Display(Name = "America/Chicago")] Chicago,
		[Display(Name = "America/Los_Angeles")] LosAngeles,
		[Display(Name = "Europe/London")] London,
		[Display(Name = "Europe/Berlin")] Berlin,
		[Display(Name = "Asia/Tokyo")] Tokyo,
		[Display(Name = "Asia/Hong_Kong")] HongKong,
		[Display(Name = "Australia/Sydney")] Sydney,
		[Display(Name = "UTC")] Utc
	}

	private class SlotConfig
	{
		public bool Enabled;
		public AnchorMode Mode;
		public TimeSpan Time;
		public Zone Zone = Zone.NewYork;
		public DateTime OneShot = new(2026, 1, 1, 9, 30, 0);
		public PriceSource Source = PriceSource.HLC3;
		public bool Bands = true;
		public decimal Mult = 1m;

		public ValueDataSeries Vwap, Upper, Lower;
		public readonly VwapState State = new();
	}

	// Running volume-weighted sums. OnCalculate is called repeatedly for the
	// live bar, so the live bar's contribution is kept separately ("pending")
	// and only committed once the next bar starts.
	private class VwapState
	{
		private double _sumV, _sumPV, _sumP2V;
		private double _pendV, _pendPV, _pendP2V;
		private int _bar = -1;

		public bool Started { get; private set; }

		public void Reset()
		{
			_sumV = _sumPV = _sumP2V = 0;
			_pendV = _pendPV = _pendP2V = 0;
			_bar = -1;
			Started = false;
		}

		public void Update(int bar, bool isAnchor, double price, double volume)
		{
			if (bar != _bar)
			{
				_sumV += _pendV;
				_sumPV += _pendPV;
				_sumP2V += _pendP2V;
				_pendV = _pendPV = _pendP2V = 0;
				_bar = bar;
			}

			if (isAnchor)
			{
				_sumV = _sumPV = _sumP2V = 0;
				Started = true;
			}

			_pendV = volume;
			_pendPV = price * volume;
			_pendP2V = price * price * volume;
		}

		public bool TryGet(double mult, out decimal vwap, out decimal upper, out decimal lower)
		{
			vwap = upper = lower = 0;
			var v = _sumV + _pendV;

			if (!Started || v <= 0)
				return false;

			var mean = (_sumPV + _pendPV) / v;
			var variance = Math.Max(0, (_sumP2V + _pendP2V) / v - mean * mean);
			var dev = Math.Sqrt(variance) * mult;

			vwap = (decimal)mean;
			upper = (decimal)(mean + dev);
			lower = (decimal)(mean - dev);
			return true;
		}
	}

	private class OpenSession
	{
		public int OpenBar;
		public int EndBar;
		public decimal Price;
		public DateTime LocalDate;
	}

	#endregion

	#region Fields

	private readonly SlotConfig[] _slots =
	{
		new() { Mode = AnchorMode.Recurring, Time = new TimeSpan(9, 30, 0) },
		new() { Mode = AnchorMode.Recurring, Time = new TimeSpan(16, 0, 0) },
		new() { Mode = AnchorMode.Recurring, Time = new TimeSpan(0, 0, 0) },
		new() { Mode = AnchorMode.OneShot, Time = new TimeSpan(9, 30, 0) },
		new() { Mode = AnchorMode.OneShot, Time = new TimeSpan(9, 30, 0) }
	};

	private readonly ValueDataSeries _pHigh = new("PrimaryHigh", "Primary High VWAP") { Color = Rgb(0xEF, 0x53, 0x50).Convert(), Width = 2, VisualType = VisualMode.Line, ShowZeroValue = false };
	private readonly ValueDataSeries _pLow = new("PrimaryLow", "Primary Low VWAP") { Color = Rgb(0x26, 0xA6, 0x9A).Convert(), Width = 2, VisualType = VisualMode.Line, ShowZeroValue = false };
	private readonly ValueDataSeries _pHighUp = new("PrimaryHighUp", "Primary High +Band") { Color = Rgb(0xEF, 0x53, 0x50, 110).Convert(), VisualType = VisualMode.Line, ShowZeroValue = false };
	private readonly ValueDataSeries _pHighDn = new("PrimaryHighDn", "Primary High -Band") { Color = Rgb(0xEF, 0x53, 0x50, 110).Convert(), VisualType = VisualMode.Line, ShowZeroValue = false };
	private readonly ValueDataSeries _pLowUp = new("PrimaryLowUp", "Primary Low +Band") { Color = Rgb(0x26, 0xA6, 0x9A, 110).Convert(), VisualType = VisualMode.Line, ShowZeroValue = false };
	private readonly ValueDataSeries _pLowDn = new("PrimaryLowDn", "Primary Low -Band") { Color = Rgb(0x26, 0xA6, 0x9A, 110).Convert(), VisualType = VisualMode.Line, ShowZeroValue = false };

	private readonly VwapState _pHighState = new();
	private readonly VwapState _pLowState = new();

	private readonly List<OpenSession> _openSessions = new();
	private readonly RenderFont _axisFont = new("Arial", 9);
	private readonly RenderStringFormat _format = new()
	{
		Alignment = StringAlignment.Near,
		LineAlignment = StringAlignment.Center,
		Trimming = StringTrimming.EllipsisCharacter
	};

	private bool _pShow = true;
	private TimeSpan _pTime = new(6, 0, 0);
	private Zone _pZone = Zone.NewYork;
	private PriceSource _pSource = PriceSource.HLC3;
	private bool _pBands = true;
	private decimal _pMult = 1m;

	private bool _oShow = true;
	private TimeSpan _oStart = new(9, 30, 0);
	private TimeSpan _oEnd = new(16, 0, 0);
	private Zone _oZone = Zone.NewYork;

	#endregion

	#region Properties

	#region Primary

	[Display(Name = "Show primary VWAPs", GroupName = "Primary Anchor (High/Low Pair)", Order = 10)]
	public bool PrimaryShow { get => _pShow; set { _pShow = value; RecalculateValues(); } }

	[Display(Name = "Anchor time (HH:MM)", GroupName = "Primary Anchor (High/Low Pair)", Order = 11)]
	public TimeSpan PrimaryTime { get => _pTime; set { _pTime = value; RecalculateValues(); } }

	[Display(Name = "Timezone", GroupName = "Primary Anchor (High/Low Pair)", Order = 12)]
	public Zone PrimaryZone { get => _pZone; set { _pZone = value; RecalculateValues(); } }

	[Display(Name = "Source (after anchor bar)", GroupName = "Primary Anchor (High/Low Pair)", Order = 13)]
	public PriceSource PrimarySource { get => _pSource; set { _pSource = value; RecalculateValues(); } }

	[Display(Name = "Show std-dev bands", GroupName = "Primary Anchor (High/Low Pair)", Order = 14)]
	public bool PrimaryBands { get => _pBands; set { _pBands = value; RecalculateValues(); } }

	[Display(Name = "Std-dev multiplier", GroupName = "Primary Anchor (High/Low Pair)", Order = 15)]
	[Range(0, 10)]
	public decimal PrimaryMult { get => _pMult; set { _pMult = value; RecalculateValues(); } }

	#endregion

	#region RTH Open Line

	[Display(Name = "Show open line", GroupName = "RTH Open Line", Order = 20)]
	public bool OpenShow { get => _oShow; set { _oShow = value; RecalculateValues(); } }

	[Display(Name = "Open time (HH:MM)", GroupName = "RTH Open Line", Order = 21)]
	public TimeSpan OpenStart { get => _oStart; set { _oStart = value; RecalculateValues(); } }

	[Display(Name = "Past-day line ends at (HH:MM)", GroupName = "RTH Open Line", Order = 22)]
	public TimeSpan OpenEnd { get => _oEnd; set { _oEnd = value; RecalculateValues(); } }

	[Display(Name = "Timezone", GroupName = "RTH Open Line", Order = 23)]
	public Zone OpenZone { get => _oZone; set { _oZone = value; RecalculateValues(); } }

	[Display(Name = "Line", GroupName = "RTH Open Line", Order = 24)]
	public PenSettings OpenPen { get; set; } = new() { Color = Rgb(0x29, 0x62, 0xFF).Convert(), Width = 2 };

	[Display(Name = "Show price label (current day)", GroupName = "RTH Open Line", Order = 25)]
	public bool OpenLabel { get; set; } = true;

	#endregion

	#region Extra VWAP 1

	[Display(Name = "Enabled", GroupName = "Extra VWAP 1", Order = 300)]
	public bool E1Enabled { get => _slots[0].Enabled; set { _slots[0].Enabled = value; RecalculateValues(); } }

	[Display(Name = "Mode", GroupName = "Extra VWAP 1", Order = 301)]
	public AnchorMode E1Mode { get => _slots[0].Mode; set { _slots[0].Mode = value; RecalculateValues(); } }

	[Display(Name = "Recurring time (HH:MM)", GroupName = "Extra VWAP 1", Order = 302)]
	public TimeSpan E1Time { get => _slots[0].Time; set { _slots[0].Time = value; RecalculateValues(); } }

	[Display(Name = "Timezone", GroupName = "Extra VWAP 1", Order = 303)]
	public Zone E1Zone { get => _slots[0].Zone; set { _slots[0].Zone = value; RecalculateValues(); } }

	[Display(Name = "One-shot date/time (in timezone above)", GroupName = "Extra VWAP 1", Order = 304)]
	public DateTime E1OneShot { get => _slots[0].OneShot; set { _slots[0].OneShot = value; RecalculateValues(); } }

	[Display(Name = "Source", GroupName = "Extra VWAP 1", Order = 305)]
	public PriceSource E1Source { get => _slots[0].Source; set { _slots[0].Source = value; RecalculateValues(); } }

	[Display(Name = "Show std-dev bands", GroupName = "Extra VWAP 1", Order = 306)]
	public bool E1Bands { get => _slots[0].Bands; set { _slots[0].Bands = value; RecalculateValues(); } }

	[Display(Name = "Std-dev multiplier", GroupName = "Extra VWAP 1", Order = 307)]
	[Range(0, 10)]
	public decimal E1Mult { get => _slots[0].Mult; set { _slots[0].Mult = value; RecalculateValues(); } }

	#endregion

	#region Extra VWAP 2

	[Display(Name = "Enabled", GroupName = "Extra VWAP 2", Order = 400)]
	public bool E2Enabled { get => _slots[1].Enabled; set { _slots[1].Enabled = value; RecalculateValues(); } }

	[Display(Name = "Mode", GroupName = "Extra VWAP 2", Order = 401)]
	public AnchorMode E2Mode { get => _slots[1].Mode; set { _slots[1].Mode = value; RecalculateValues(); } }

	[Display(Name = "Recurring time (HH:MM)", GroupName = "Extra VWAP 2", Order = 402)]
	public TimeSpan E2Time { get => _slots[1].Time; set { _slots[1].Time = value; RecalculateValues(); } }

	[Display(Name = "Timezone", GroupName = "Extra VWAP 2", Order = 403)]
	public Zone E2Zone { get => _slots[1].Zone; set { _slots[1].Zone = value; RecalculateValues(); } }

	[Display(Name = "One-shot date/time (in timezone above)", GroupName = "Extra VWAP 2", Order = 404)]
	public DateTime E2OneShot { get => _slots[1].OneShot; set { _slots[1].OneShot = value; RecalculateValues(); } }

	[Display(Name = "Source", GroupName = "Extra VWAP 2", Order = 405)]
	public PriceSource E2Source { get => _slots[1].Source; set { _slots[1].Source = value; RecalculateValues(); } }

	[Display(Name = "Show std-dev bands", GroupName = "Extra VWAP 2", Order = 406)]
	public bool E2Bands { get => _slots[1].Bands; set { _slots[1].Bands = value; RecalculateValues(); } }

	[Display(Name = "Std-dev multiplier", GroupName = "Extra VWAP 2", Order = 407)]
	[Range(0, 10)]
	public decimal E2Mult { get => _slots[1].Mult; set { _slots[1].Mult = value; RecalculateValues(); } }

	#endregion

	#region Extra VWAP 3

	[Display(Name = "Enabled", GroupName = "Extra VWAP 3", Order = 500)]
	public bool E3Enabled { get => _slots[2].Enabled; set { _slots[2].Enabled = value; RecalculateValues(); } }

	[Display(Name = "Mode", GroupName = "Extra VWAP 3", Order = 501)]
	public AnchorMode E3Mode { get => _slots[2].Mode; set { _slots[2].Mode = value; RecalculateValues(); } }

	[Display(Name = "Recurring time (HH:MM)", GroupName = "Extra VWAP 3", Order = 502)]
	public TimeSpan E3Time { get => _slots[2].Time; set { _slots[2].Time = value; RecalculateValues(); } }

	[Display(Name = "Timezone", GroupName = "Extra VWAP 3", Order = 503)]
	public Zone E3Zone { get => _slots[2].Zone; set { _slots[2].Zone = value; RecalculateValues(); } }

	[Display(Name = "One-shot date/time (in timezone above)", GroupName = "Extra VWAP 3", Order = 504)]
	public DateTime E3OneShot { get => _slots[2].OneShot; set { _slots[2].OneShot = value; RecalculateValues(); } }

	[Display(Name = "Source", GroupName = "Extra VWAP 3", Order = 505)]
	public PriceSource E3Source { get => _slots[2].Source; set { _slots[2].Source = value; RecalculateValues(); } }

	[Display(Name = "Show std-dev bands", GroupName = "Extra VWAP 3", Order = 506)]
	public bool E3Bands { get => _slots[2].Bands; set { _slots[2].Bands = value; RecalculateValues(); } }

	[Display(Name = "Std-dev multiplier", GroupName = "Extra VWAP 3", Order = 507)]
	[Range(0, 10)]
	public decimal E3Mult { get => _slots[2].Mult; set { _slots[2].Mult = value; RecalculateValues(); } }

	#endregion

	#region Extra VWAP 4

	[Display(Name = "Enabled", GroupName = "Extra VWAP 4", Order = 600)]
	public bool E4Enabled { get => _slots[3].Enabled; set { _slots[3].Enabled = value; RecalculateValues(); } }

	[Display(Name = "Mode", GroupName = "Extra VWAP 4", Order = 601)]
	public AnchorMode E4Mode { get => _slots[3].Mode; set { _slots[3].Mode = value; RecalculateValues(); } }

	[Display(Name = "Recurring time (HH:MM)", GroupName = "Extra VWAP 4", Order = 602)]
	public TimeSpan E4Time { get => _slots[3].Time; set { _slots[3].Time = value; RecalculateValues(); } }

	[Display(Name = "Timezone", GroupName = "Extra VWAP 4", Order = 603)]
	public Zone E4Zone { get => _slots[3].Zone; set { _slots[3].Zone = value; RecalculateValues(); } }

	[Display(Name = "One-shot date/time (in timezone above)", GroupName = "Extra VWAP 4", Order = 604)]
	public DateTime E4OneShot { get => _slots[3].OneShot; set { _slots[3].OneShot = value; RecalculateValues(); } }

	[Display(Name = "Source", GroupName = "Extra VWAP 4", Order = 605)]
	public PriceSource E4Source { get => _slots[3].Source; set { _slots[3].Source = value; RecalculateValues(); } }

	[Display(Name = "Show std-dev bands", GroupName = "Extra VWAP 4", Order = 606)]
	public bool E4Bands { get => _slots[3].Bands; set { _slots[3].Bands = value; RecalculateValues(); } }

	[Display(Name = "Std-dev multiplier", GroupName = "Extra VWAP 4", Order = 607)]
	[Range(0, 10)]
	public decimal E4Mult { get => _slots[3].Mult; set { _slots[3].Mult = value; RecalculateValues(); } }

	#endregion

	#region Extra VWAP 5

	[Display(Name = "Enabled", GroupName = "Extra VWAP 5", Order = 700)]
	public bool E5Enabled { get => _slots[4].Enabled; set { _slots[4].Enabled = value; RecalculateValues(); } }

	[Display(Name = "Mode", GroupName = "Extra VWAP 5", Order = 701)]
	public AnchorMode E5Mode { get => _slots[4].Mode; set { _slots[4].Mode = value; RecalculateValues(); } }

	[Display(Name = "Recurring time (HH:MM)", GroupName = "Extra VWAP 5", Order = 702)]
	public TimeSpan E5Time { get => _slots[4].Time; set { _slots[4].Time = value; RecalculateValues(); } }

	[Display(Name = "Timezone", GroupName = "Extra VWAP 5", Order = 703)]
	public Zone E5Zone { get => _slots[4].Zone; set { _slots[4].Zone = value; RecalculateValues(); } }

	[Display(Name = "One-shot date/time (in timezone above)", GroupName = "Extra VWAP 5", Order = 704)]
	public DateTime E5OneShot { get => _slots[4].OneShot; set { _slots[4].OneShot = value; RecalculateValues(); } }

	[Display(Name = "Source", GroupName = "Extra VWAP 5", Order = 705)]
	public PriceSource E5Source { get => _slots[4].Source; set { _slots[4].Source = value; RecalculateValues(); } }

	[Display(Name = "Show std-dev bands", GroupName = "Extra VWAP 5", Order = 706)]
	public bool E5Bands { get => _slots[4].Bands; set { _slots[4].Bands = value; RecalculateValues(); } }

	[Display(Name = "Std-dev multiplier", GroupName = "Extra VWAP 5", Order = 707)]
	[Range(0, 10)]
	public decimal E5Mult { get => _slots[4].Mult; set { _slots[4].Mult = value; RecalculateValues(); } }

	#endregion
	#endregion

	#region ctor

	public MultiAnchoredVwap()
		: base(true)
	{
		DenyToChangePanel = true;
		EnableCustomDrawing = true;
		SubscribeToDrawingEvents(DrawingLayouts.Historical);

		DataSeries[0] = _pHigh;
		DataSeries.Add(_pLow);
		DataSeries.Add(_pHighUp);
		DataSeries.Add(_pHighDn);
		DataSeries.Add(_pLowUp);
		DataSeries.Add(_pLowDn);

		var slotColors = new[]
		{
			(0x29, 0x62, 0xFF), (0xFF, 0x98, 0x00), (0xAB, 0x47, 0xBC), (0xFD, 0xD8, 0x35), (0x78, 0x90, 0x9C)
		};

		for (var i = 0; i < _slots.Length; i++)
		{
			var (r, g, b) = slotColors[i];
			var s = _slots[i];
			s.Vwap = new ValueDataSeries($"Extra{i + 1}", $"Extra {i + 1} VWAP") { Color = Rgb(r, g, b).Convert(), Width = 2, VisualType = VisualMode.Line, ShowZeroValue = false };
			s.Upper = new ValueDataSeries($"Extra{i + 1}Up", $"Extra {i + 1} +Band") { Color = Rgb(r, g, b, 110).Convert(), VisualType = VisualMode.Line, ShowZeroValue = false };
			s.Lower = new ValueDataSeries($"Extra{i + 1}Dn", $"Extra {i + 1} -Band") { Color = Rgb(r, g, b, 110).Convert(), VisualType = VisualMode.Line, ShowZeroValue = false };
			DataSeries.Add(s.Vwap);
			DataSeries.Add(s.Upper);
			DataSeries.Add(s.Lower);
		}
	}

	#endregion

	#region Calculation

	protected override void OnRecalculate()
	{
		_pHighState.Reset();
		_pLowState.Reset();

		foreach (var s in _slots)
			s.State.Reset();

		_openSessions.Clear();
	}

	protected override void OnCalculate(int bar, decimal value)
	{
		if (bar == 0)
			DataSeries.ForEach(x => x.Clear());

		var candle = GetCandle(bar);
		var prev = bar > 0 ? GetCandle(bar - 1) : null;
		var volume = (double)candle.Volume;

		// --- Primary High/Low pair ---
		var pAnchor = IsRecurringAnchor(candle, prev, _pTime, _pZone);

		if (pAnchor && bar > 0)
			EndLines(bar, _pHigh, _pLow, _pHighUp, _pHighDn, _pLowUp, _pLowDn);

		var src = Source(candle, _pSource);
		_pHighState.Update(bar, pAnchor, (double)(pAnchor ? candle.High : src), volume);
		_pLowState.Update(bar, pAnchor, (double)(pAnchor ? candle.Low : src), volume);

		if (_pShow && _pHighState.TryGet((double)_pMult, out var hv, out var hu, out var hd))
		{
			_pHigh[bar] = hv;

			if (_pBands)
			{
				_pHighUp[bar] = hu;
				_pHighDn[bar] = hd;
			}
		}

		if (_pShow && _pLowState.TryGet((double)_pMult, out var lv, out var lu, out var ld))
		{
			_pLow[bar] = lv;

			if (_pBands)
			{
				_pLowUp[bar] = lu;
				_pLowDn[bar] = ld;
			}
		}

		// --- Extra slots ---
		foreach (var s in _slots)
		{
			var anchor = s.Mode == AnchorMode.Recurring
				? IsRecurringAnchor(candle, prev, s.Time, s.Zone)
				: IsOneShotAnchor(candle, prev, s.OneShot, s.Zone);

			if (anchor && bar > 0)
				EndLines(bar, s.Vwap, s.Upper, s.Lower);

			s.State.Update(bar, anchor, (double)Source(candle, s.Source), volume);

			if (s.Enabled && s.State.TryGet((double)s.Mult, out var v, out var u, out var d))
			{
				s.Vwap[bar] = v;

				if (s.Bands)
				{
					s.Upper[bar] = u;
					s.Lower[bar] = d;
				}
			}
		}

		// --- RTH open line ---
		if (_oShow)
			UpdateOpenLine(bar, candle, prev);
	}

	private void UpdateOpenLine(int bar, IndicatorCandle candle, IndicatorCandle prev)
	{
		if (IsRecurringAnchor(candle, prev, _oStart, _oZone))
		{
			var last = _openSessions.Count > 0 ? _openSessions[^1] : null;

			// OnCalculate runs many times for the live bar — only add once.
			if (last is null || last.OpenBar != bar)
			{
				_openSessions.Add(new OpenSession
				{
					OpenBar = bar,
					EndBar = bar,
					Price = candle.Open,
					LocalDate = ToLocal(candle.Time, _oZone).Date
				});
			}

			return;
		}

		if (_openSessions.Count == 0)
			return;

		var cur = _openSessions[^1];
		var local = ToLocal(candle.Time, _oZone);

		// Extend through the session window on the same local day.
		if (local.Date == cur.LocalDate && local.TimeOfDay < _oEnd)
			cur.EndBar = bar;
	}

	#endregion

	#region Rendering

	protected override void OnRender(RenderContext context, DrawingLayouts layout)
	{
		if (!_oShow || ChartInfo is null || _openSessions.Count == 0)
			return;

		var pen = OpenPen.RenderObject;
		var first = FirstVisibleBarNumber;
		var lastVisible = LastVisibleBarNumber;
		var lastIdx = _openSessions.Count - 1;

		for (var i = 0; i <= lastIdx; i++)
		{
			var s = _openSessions[i];
			var isCurrent = i == lastIdx;

			if (s.OpenBar > lastVisible)
				break;

			if (!isCurrent && s.EndBar < first)
				continue;

			var x1 = ChartInfo.GetXByBar(s.OpenBar);
			var x2 = isCurrent ? Container.Region.Right : ChartInfo.GetXByBar(s.EndBar + 1);
			var y = ChartInfo.GetYByPrice(s.Price, false);
			context.DrawLine(pen, x1, y, x2, y);
		}

		if (OpenLabel)
		{
			var bounds = context.ClipBounds;
			context.ResetClip();
			DrawPriceLabel(context, _openSessions[lastIdx].Price, pen);
			context.SetClip(bounds);
		}
	}

	private void DrawPriceLabel(RenderContext context, decimal price, RenderPen pen)
	{
		var y = ChartInfo.GetYByPrice(price, false);

		if (y < 0 || y + 8 > Container.Region.Height)
			return;

		var text = price.ToString(CultureInfo.InvariantCulture);
		var size = context.MeasureString(text, _axisFont);
		var h = size.Height / 2;
		var x = Container.Region.Right;

		var points = new[]
		{
			new Point(x, y),
			new Point(x + h, y - h),
			new Point(x + size.Width + 2 * h, y - h),
			new Point(x + size.Width + 2 * h, y + h + 1),
			new Point(x + h, y + h + 1)
		};

		context.FillPolygon(pen.Color, points);
		context.DrawString(text, _axisFont, Color.White, new Rectangle(points[1], new Size(size.Width + h, 2 * h)), _format);
	}

	#endregion

	#region Helpers

	// Settings colors take ATAS's color type; build a System.Drawing.Color and
	// call .Convert() (ATAS.Indicators extension) at each use site.
	private static Color Rgb(int r, int g, int b, int a = 255) => Color.FromArgb(a, r, g, b);

	private static decimal Source(IndicatorCandle c, PriceSource s) => s switch
	{
		PriceSource.Close => c.Close,
		PriceSource.HL2 => (c.High + c.Low) / 2,
		PriceSource.OHLC4 => (c.Open + c.High + c.Low + c.Close) / 4,
		_ => (c.High + c.Low + c.Close) / 3
	};

	private static void EndLines(int bar, params ValueDataSeries[] series)
	{
		foreach (var s in series)
			s.SetPointOfEndLine(bar - 1);
	}

	// Candle.Time is UTC in ATAS. Convert to the requested zone (DST-aware).
	private static DateTime ToLocal(DateTime utc, Zone zone) =>
		TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Tz(zone));

	private static readonly Dictionary<Zone, TimeZoneInfo> _tzCache = new();

	private static TimeZoneInfo Tz(Zone zone)
	{
		if (_tzCache.TryGetValue(zone, out var tz))
			return tz;

		var (iana, windows) = zone switch
		{
			Zone.NewYork => ("America/New_York", "Eastern Standard Time"),
			Zone.Chicago => ("America/Chicago", "Central Standard Time"),
			Zone.LosAngeles => ("America/Los_Angeles", "Pacific Standard Time"),
			Zone.London => ("Europe/London", "GMT Standard Time"),
			Zone.Berlin => ("Europe/Berlin", "W. Europe Standard Time"),
			Zone.Tokyo => ("Asia/Tokyo", "Tokyo Standard Time"),
			Zone.HongKong => ("Asia/Hong_Kong", "China Standard Time"),
			Zone.Sydney => ("Australia/Sydney", "AUS Eastern Standard Time"),
			_ => ("UTC", "UTC")
		};

		try { tz = TimeZoneInfo.FindSystemTimeZoneById(windows); }
		catch { tz = TimeZoneInfo.FindSystemTimeZoneById(iana); }

		_tzCache[zone] = tz;
		return tz;
	}

	// Fires on the first bar whose start time is at/after today's anchor time,
	// provided the previous bar started before it. Requiring the bar to start
	// close to the anchor (within one bar length) prevents a false trigger on
	// e.g. Sunday's 18:00 futures open for a 06:00 anchor — mirroring the Pine
	// version, which only fires on a bar inside the session window.
	private static bool IsRecurringAnchor(IndicatorCandle candle, IndicatorCandle prev, TimeSpan anchorTime, Zone zone)
	{
		if (prev is null)
			return false;

		var cur = ToLocal(candle.Time, zone);
		var before = ToLocal(prev.Time, zone);
		var anchor = cur.Date + anchorTime;

		var barLength = candle.Time - prev.Time;
		var tolerance = barLength > TimeSpan.Zero && barLength < TimeSpan.FromHours(4) ? barLength : TimeSpan.FromMinutes(1);

		return before < anchor && cur >= anchor && cur < anchor + tolerance;
	}

	private static bool IsOneShotAnchor(IndicatorCandle candle, IndicatorCandle prev, DateTime localAnchor, Zone zone)
	{
		var anchorUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(localAnchor, DateTimeKind.Unspecified), Tz(zone));
		return candle.Time >= anchorUtc && (prev is null || prev.Time < anchorUtc);
	}

	#endregion
}
