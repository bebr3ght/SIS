using System.Numerics;
using Content.Client.Ninja.Systems;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Shared.Maths;
using Robust.Shared.Timing;

namespace Content.Client.Ninja.UI.Controls;

/// <summary>
/// Left-rail real telemetry monitor for STOLAS // SPIDER OS:
/// 1) Top well: real 40-point battery charge trace (<see cref="NinjaPowerGraph"/> data contract, zero fake waves).
/// 2) Bottom well: real timestamped operational event log (cloak toggles, module installs, low charge, lockouts).
/// Zero heap allocations in <see cref="Draw"/> and <see cref="FrameUpdate"/>.
/// </summary>
public sealed class NinjaHackerFeed : Control
{
    private const float AccentLerpSeconds = 0.18f;
    private const float SampleInterval = 0.25f;
    private const int GraphCapacity = 40;
    private const int LogRingCapacity = 16;
    private const int LogLineChars = 56;
    private const int ScratchChars = 64;

    private static readonly Color WellBg = Color.FromHex("#040907");
    private static readonly Color PlotBg = Color.FromHex("#020605");
    private static readonly Color BorderColor = Color.FromHex("#22332C");
    private static readonly Color GridColor = Color.FromHex("#0D261D");
    private static readonly Color HeaderColor = Color.FromHex("#E89B2D");
    private static readonly Color DimLogColor = Color.FromHex("#5B8271");
    private static readonly Color MidLogColor = Color.FromHex("#87B09E");
    private static readonly Color TextBright = Color.FromHex("#D8F3E5");
    private static readonly Color OkColor = Color.FromHex("#4ADE80");
    private static readonly Color WarnColor = Color.FromHex("#FBBF24");
    private static readonly Color CritColor = Color.FromHex("#F87171");

    private readonly float[] _chargeSamples = new float[GraphCapacity];
    private readonly Vector2[] _lineBuf = new Vector2[GraphCapacity];
    private readonly Vector2[] _fillBuf = new Vector2[GraphCapacity * 2];
    private readonly char[] _rateBuf = new char[24];
    private int _rateLen;

    private readonly char[][] _ringChars = new char[LogRingCapacity][];
    private readonly int[] _ringLens = new int[LogRingCapacity];
    private readonly bool[] _ringWarn = new bool[LogRingCapacity];
    private readonly char[] _drawScratch = new char[ScratchChars];

    private string _headerText = string.Empty;
    private string _noCellText = string.Empty;

    private Color _accentStart = NinjaStancePalette.GhostAccent;
    private Color _accentCurrent = NinjaStancePalette.GhostAccent;
    private Color _accentTarget = NinjaStancePalette.GhostAccent;
    private float _accentElapsed = AccentLerpSeconds;

    private bool _hasBattery;
    private bool _seeded;
    private float _liveFraction;
    private int _head;
    private int _lastPctInt = -1;
    private int _lastRateTenths = int.MinValue;
    private float _sampleTimer;
    private float _sessionTime;

    private int _logWriteIdx;
    private int _logCount;
    private int _scrollOffset;

    public Color Accent
    {
        get => _accentTarget;
        set => SetStance(NinjaStance.Ghost, value, immediate: false);
    }

    public NinjaHackerFeed()
    {
        MinHeight = 170;
        RectClipContent = true;
        MouseFilter = MouseFilterMode.Pass;
        AddStyleClass("NinjaUiHackerFeed");

        for (var i = 0; i < LogRingCapacity; i++)
            _ringChars[i] = new char[LogLineChars];

        _headerText = Loc.GetString("ninja-ui-feed-header");
        _noCellText = Loc.GetString("ninja-ui-schem-no-cell");
        FormatRate(false, 0, 0);
        LogEvent(Loc.GetString("ninja-ui-log-connected"));
    }

    public void SetStance(NinjaStance stance, Color accent, bool immediate = false)
    {
        if (immediate)
        {
            _accentStart = accent;
            _accentCurrent = accent;
            _accentTarget = accent;
            _accentElapsed = AccentLerpSeconds;
        }
        else if (_accentTarget != accent)
        {
            _accentStart = _accentCurrent;
            _accentTarget = accent;
            _accentElapsed = 0f;
        }
    }

    /// <summary>Updates the rail graph from live suit battery telemetry.</summary>
    public void SetChargeTelemetry(bool hasBattery, float currentCharge, float maxCharge, float chargeRate)
    {
        var fraction = hasBattery && maxCharge > 0.001f && float.IsFinite(currentCharge) && float.IsFinite(maxCharge)
            ? Math.Clamp(currentCharge / maxCharge, 0f, 1f)
            : 0f;

        if (!hasBattery)
        {
            _hasBattery = false;
            _liveFraction = 0f;
            _seeded = false;
            _head = 0;
            _sampleTimer = 0f;
            Array.Clear(_chargeSamples, 0, GraphCapacity);
        }
        else
        {
            _hasBattery = true;
            _liveFraction = fraction;

            if (!_seeded)
            {
                Array.Fill(_chargeSamples, fraction);
                _seeded = true;
                _head = 0;
                _sampleTimer = 0f;
            }
        }

        var pctInt = hasBattery ? (int) MathF.Round(fraction * 100f) : 0;
        var rateTenths = hasBattery && float.IsFinite(chargeRate) ? (int) MathF.Round(chargeRate * 10f) : 0;
        if (pctInt != _lastPctInt || rateTenths != _lastRateTenths || !hasBattery)
            FormatRate(hasBattery, pctInt, rateTenths);
    }

    /// <summary>Appends a real operational event with session timestamp [MM:SS].</summary>
    public void LogEvent(string message, bool isAlert = false)
    {
        if (string.IsNullOrEmpty(message))
            return;

        var totalSec = Math.Max(0, (int) _sessionTime);
        var min = (totalSec / 60) % 100;
        var sec = totalSec % 60;

        var dst = _ringChars[_logWriteIdx];
        var pos = 0;
        dst[pos++] = (char) ('0' + min / 10);
        dst[pos++] = (char) ('0' + min % 10);
        dst[pos++] = ':';
        dst[pos++] = (char) ('0' + sec / 10);
        dst[pos++] = (char) ('0' + sec % 10);
        dst[pos++] = ' ';

        var maxMsg = dst.Length - pos;
        var copyLen = Math.Min(message.Length, maxMsg);
        for (var i = 0; i < copyLen; i++)
            dst[pos++] = message[i];

        _ringLens[_logWriteIdx] = pos;
        _ringWarn[_logWriteIdx] = isAlert;
        _logWriteIdx = (_logWriteIdx + 1) % LogRingCapacity;
        if (_logCount < LogRingCapacity)
            _logCount++;

        _scrollOffset = 0;
    }

    protected override void MouseWheel(GUIMouseWheelEventArgs args)
    {
        base.MouseWheel(args);

        var maxScroll = Math.Max(0, _logCount - 3);
        if (args.Delta.Y > 0)
            _scrollOffset = Math.Min(_scrollOffset + 1, maxScroll);
        else if (args.Delta.Y < 0)
            _scrollOffset = Math.Max(_scrollOffset - 1, 0);

        args.Handle();
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        var dt = (float) args.DeltaSeconds;
        if (dt <= 0f)
            return;

        _sessionTime += dt;

        if (_accentElapsed < AccentLerpSeconds)
        {
            _accentElapsed = MathF.Min(_accentElapsed + dt, AccentLerpSeconds);
            var rawT = _accentElapsed / AccentLerpSeconds;
            var smoothT = rawT * rawT * (3f - 2f * rawT);
            _accentCurrent = Color.InterpolateBetween(_accentStart, _accentTarget, smoothT);
        }

        if (_seeded && _hasBattery)
        {
            _sampleTimer += dt;
            while (_sampleTimer >= SampleInterval)
            {
                _sampleTimer -= SampleInterval;
                _chargeSamples[_head] = _liveFraction;
                _head = (_head + 1) % GraphCapacity;
            }
        }
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var size = PixelSize;
        if (size.X < 40f || size.Y < 80f)
            return;

        var s = UIScale;
        var font = GetDrawFont();
        var outer = UIBox2.FromDimensions(Vector2.Zero, size);

        handle.DrawRect(outer, WellBg);
        handle.DrawRect(outer, BorderColor, filled: false);

        var pad = 8f * s;
        var innerW = MathF.Max(20f, size.X - pad * 2f);

        // Header: 10pt amber label + live rate right-aligned
        var hdrScale = 0.85f * s;
        var hdrDim = handle.GetDimensions(font, _headerText, hdrScale);
        var sHdr = hdrDim.X > innerW * 0.65f ? hdrScale * (innerW * 0.65f / hdrDim.X) : hdrScale;
        handle.DrawString(font, new Vector2(pad, 6f * s), _headerText, sHdr, HeaderColor);

        var rateSpan = new ReadOnlySpan<char>(_rateBuf, 0, _rateLen);
        var rateDim = handle.GetDimensions(font, rateSpan, hdrScale);
        var traceCol = !_hasBattery
            ? DimLogColor
            : _lastPctInt > 50
                ? OkColor
                : _lastPctInt >= 20
                    ? WarnColor
                    : CritColor;
        handle.DrawString(font, new Vector2(size.X - pad - rateDim.X, 6f * s), rateSpan, hdrScale, traceCol);

        // Top well: real battery level history plot (40 samples)
        var scopeTop = 22f * s;
        var scopeH = Math.Clamp((size.Y - 40f * s) * 0.34f, 34f * s, 58f * s);
        var scopeRect = new UIBox2(pad, scopeTop, size.X - pad, scopeTop + scopeH);
        var scopeW = MathF.Max(4f, scopeRect.Width);

        handle.DrawRect(scopeRect, PlotBg);
        handle.DrawRect(scopeRect, BorderColor, filled: false);

        var midY = scopeRect.Top + scopeH * 0.5f;
        handle.DrawLine(new Vector2(scopeRect.Left, midY), new Vector2(scopeRect.Right, midY), GridColor);

        for (var i = 0; i < GraphCapacity; i++)
        {
            var nx = i / (float) (GraphCapacity - 1);
            var x = scopeRect.Left + 2f * s + nx * MathF.Max(2f, scopeW - 4f * s);
            var sample = !_hasBattery || !_seeded
                ? 0f
                : i == GraphCapacity - 1
                    ? _liveFraction
                    : _chargeSamples[(_head + i) % GraphCapacity];

            var y = scopeRect.Bottom - 2f * s - Math.Clamp(sample, 0f, 1f) * MathF.Max(2f, scopeH - 4f * s);
            var pt = new Vector2(x, y);
            _lineBuf[i] = pt;
            _fillBuf[i * 2] = pt;
            _fillBuf[i * 2 + 1] = new Vector2(x, scopeRect.Bottom - 1f * s);
        }

        if (_hasBattery)
        {
            handle.DrawPrimitives(DrawPrimitiveTopology.TriangleStrip, _fillBuf, traceCol.WithAlpha(0.14f));
            handle.DrawPrimitives(DrawPrimitiveTopology.LineStrip, _lineBuf, traceCol.WithAlpha(0.92f));
        }
        else
        {
            handle.DrawPrimitives(DrawPrimitiveTopology.LineStrip, _lineBuf, DimLogColor.WithAlpha(0.45f));
        }

        // Bottom well: real timestamped operational event log (newest at bottom)
        var logTop = scopeRect.Bottom + 6f * s;
        var logBot = size.Y - pad;
        if (logBot - logTop < 20f * s)
            return;

        var logRect = new UIBox2(pad, logTop, size.X - pad, logBot);
        handle.DrawRect(logRect, PlotBg);
        handle.DrawRect(logRect, BorderColor.WithAlpha(0.75f), filled: false);

        var logPadX = 6f * s;
        var logPadY = 5f * s;
        var textScale = 0.80f * s;
        var lineH = handle.GetDimensions(font, "A", textScale).Y + 3f * s;
        var availH = MathF.Max(0f, logRect.Height - logPadY * 2f);
        var maxVisible = Math.Clamp((int) (availH / MathF.Max(1f, lineH)), 1, 7);
        var visibleCount = Math.Min(maxVisible, _logCount);
        var textMaxW = MathF.Max(20f, logRect.Width - logPadX * 2f);

        for (var i = 0; i < visibleCount; i++)
        {
            var ageIdx = visibleCount - 1 - i + _scrollOffset;
            if (ageIdx >= _logCount)
                continue;

            var ringIdx = (_logWriteIdx - 1 - ageIdx + LogRingCapacity * 4) % LogRingCapacity;
            var len = _ringLens[ringIdx];
            var src = _ringChars[ringIdx];

            var outLen = 0;
            for (var c = 0; c < len && outLen < _drawScratch.Length; c++)
                _drawScratch[outLen++] = src[c];

            while (outLen > 8 &&
                   handle.GetDimensions(font, new ReadOnlySpan<char>(_drawScratch, 0, outLen), textScale).X > textMaxW)
            {
                outLen--;
            }

            var isLatest = ageIdx == 0;
            var color = _ringWarn[ringIdx]
                ? CritColor
                : isLatest
                    ? _accentCurrent
                    : ageIdx == 1
                        ? TextBright
                        : ageIdx <= 3
                            ? MidLogColor
                            : DimLogColor;

            handle.DrawString(
                font,
                new Vector2(logRect.Left + logPadX, logRect.Top + logPadY + i * lineH),
                new ReadOnlySpan<char>(_drawScratch, 0, outLen),
                textScale,
                color);
        }
    }

    private Font GetDrawFont()
    {
        if (TryGetStyleProperty<Font>("font", out var font))
            return font;

        return UserInterfaceManager.ThemeDefaults.DefaultFont;
    }

    private void FormatRate(bool hasBattery, int pctInt, int rateTenths)
    {
        _lastPctInt = pctInt;
        _lastRateTenths = rateTenths;

        if (!hasBattery)
        {
            var len = Math.Min(_noCellText.Length, _rateBuf.Length);
            for (var i = 0; i < len; i++)
                _rateBuf[i] = _noCellText[i];
            _rateLen = len;
            return;
        }

        var pos = 0;
        if (rateTenths < 0)
            _rateBuf[pos++] = '-';
        else if (rateTenths > 0)
            _rateBuf[pos++] = '+';

        var absTenths = Math.Abs(rateTenths);
        var whole = absTenths / 10;
        var frac = absTenths % 10;

        if (whole.TryFormat(_rateBuf.AsSpan(pos, _rateBuf.Length - pos), out var written))
            pos += written;

        if (frac > 0 && pos + 2 < _rateBuf.Length)
        {
            _rateBuf[pos++] = '.';
            _rateBuf[pos++] = (char) ('0' + frac);
        }

        if (pos + 3 < _rateBuf.Length)
        {
            _rateBuf[pos++] = ' ';
            _rateBuf[pos++] = 'В';
            _rateBuf[pos++] = 'т';
        }

        _rateLen = pos;
    }
}
