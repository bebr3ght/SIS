using System.Numerics;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Shared.Maths;
using Robust.Shared.Timing;

namespace Content.Client.Ninja.UI.Controls;

/// <summary>
/// 40-point rolling energy trace over a 10-second window (0.25 s cadence) for Module [02].
/// Renders a CRT plot cavity with percentage/time grids, semantic charge coloring,
/// shaded area fill, live level marker, and zero-alloc <see cref="Draw"/>/<see cref="FrameUpdate"/>.
/// </summary>
public sealed class NinjaPowerGraph : Control
{
    public const int Capacity = 40;
    public const float SampleInterval = 0.25f;

    private static readonly Color PlotBg = Color.FromHex("#020605");
    private static readonly Color ShadowInset = Color.FromHex("#010302");
    private static readonly Color BorderColor = Color.FromHex("#1B3B2E");
    private static readonly Color GridColor = Color.FromHex("#0D2B20");
    private static readonly Color GridMajorColor = Color.FromHex("#143D2E");
    private static readonly Color AxisTextColor = Color.FromHex("#537867");
    private static readonly Color OkColor = Color.FromHex("#4ADE80");
    private static readonly Color WarnColor = Color.FromHex("#FBBF24");
    private static readonly Color CritColor = Color.FromHex("#F87171");
    private static readonly Color NoCellColor = Color.FromHex("#537867");
    private static readonly Color CoreWhite = Color.FromHex("#E8FFF4");

    private const string AxisMidLabel = "50%";
    private const string AxisZeroLabel = "0%";
    private const string AxisLeftTime = "-10s";
    private const string AxisRightTime = "LIVE";

    private readonly float[] _samples = new float[Capacity];
    private readonly Vector2[] _lineBuf = new Vector2[Capacity];
    private readonly Vector2[] _fillBuf = new Vector2[Capacity * 2];
    private readonly char[] _topLabelBuf = new char[20];
    private readonly char[] _curLabelBuf = new char[28];

    private string _noCellText = string.Empty;
    private int _topLabelLen;
    private int _curLabelLen;

    private int _head;
    private bool _seeded;
    private float _sampleTimer;
    private float _time;

    private bool _hasBattery;
    private float _liveFraction;
    private float _chargeRate;

    private bool _hasFormattedOnce;
    private bool _lastHasBattery;
    private int _lastMaxJ = int.MinValue;
    private int _lastPct = int.MinValue;
    private int _lastRateTenths = int.MinValue;

    public NinjaPowerGraph()
    {
        MinHeight = 88;
        HorizontalExpand = true;
        VerticalExpand = true;
        RectClipContent = true;
        MouseFilter = MouseFilterMode.Ignore;
        AddStyleClass("NinjaUiPowerGraph");

        _noCellText = Loc.GetString("ninja-ui-schem-no-cell");
        FormatLabels(hasBattery: false, maxJ: 0, pctInt: 0, rateTenths: 0);
    }

    public void SetTelemetry(bool hasBattery, float currentCharge, float maxCharge, float chargeRate)
    {
        var fraction = hasBattery && maxCharge > 0.001f && float.IsFinite(currentCharge) && float.IsFinite(maxCharge)
            ? Math.Clamp(currentCharge / maxCharge, 0f, 1f)
            : 0f;

        if (!hasBattery)
        {
            _hasBattery = false;
            _liveFraction = 0f;
            _chargeRate = 0f;
            _seeded = false;
            _head = 0;
            _sampleTimer = 0f;
            Array.Clear(_samples, 0, Capacity);
        }
        else
        {
            _hasBattery = true;
            _liveFraction = fraction;
            _chargeRate = float.IsFinite(chargeRate) ? chargeRate : 0f;

            if (!_seeded)
            {
                Array.Fill(_samples, fraction);
                _seeded = true;
                _head = 0;
                _sampleTimer = 0f;
            }
        }

        var maxJ = hasBattery ? (int) MathF.Round(MathF.Max(0f, maxCharge)) : 0;
        var pctInt = hasBattery ? (int) MathF.Round(fraction * 100f) : 0;
        var rateTenths = hasBattery ? (int) MathF.Round(_chargeRate * 10f) : 0;

        if (!_hasFormattedOnce ||
            hasBattery != _lastHasBattery ||
            maxJ != _lastMaxJ ||
            pctInt != _lastPct ||
            rateTenths != _lastRateTenths)
        {
            FormatLabels(hasBattery, maxJ, pctInt, rateTenths);
        }
    }

    public void TickSampling(float dt)
    {
        if (!_seeded || !_hasBattery || dt <= 0f)
            return;

        _sampleTimer += dt;
        while (_sampleTimer >= SampleInterval)
        {
            _sampleTimer -= SampleInterval;
            _samples[_head] = _liveFraction;
            _head = (_head + 1) % Capacity;
        }
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        var dt = (float) args.DeltaSeconds;
        if (dt <= 0f)
            return;

        _time += dt;
        TickSampling(dt);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var size = PixelSize;
        if (size.X < 64f || size.Y < 40f)
            return;

        var s = UIScale;
        var font = GetDrawFont();
        var outer = UIBox2.FromDimensions(Vector2.Zero, size);

        // Recessed CRT plot cavity + top/left inset shadow
        handle.DrawRect(outer, PlotBg);
        handle.DrawRect(new UIBox2(0f, 0f, size.X, 3.5f * s), ShadowInset.WithAlpha(0.85f));
        handle.DrawRect(new UIBox2(0f, 0f, 3.5f * s, size.Y), ShadowInset.WithAlpha(0.75f));
        handle.DrawRect(outer, BorderColor, filled: false);

        var padLeft = 36f * s;
        var padRight = 6f * s;
        var padTop = 14f * s;
        var padBottom = 14f * s;

        var plotLeft = MathF.Min(padLeft, size.X * 0.30f);
        var plotRight = MathF.Max(plotLeft + 16f, size.X - padRight);
        var plotTop = padTop;
        var plotBottom = MathF.Max(plotTop + 16f, size.Y - padBottom);
        var plotRect = new UIBox2(plotLeft, plotTop, plotRight, plotBottom);
        var plotW = plotRect.Width;
        var plotH = plotRect.Height;

        // Horizontal coordinate grid (25%, 50%, 75%, 100%, 0%)
        handle.DrawRect(plotRect, GridColor.WithAlpha(0.65f), filled: false);
        for (var g = 1; g < 4; g++)
        {
            var gy = plotBottom - plotH * (g * 0.25f);
            var col = g == 2 ? GridMajorColor.WithAlpha(0.85f) : GridColor.WithAlpha(0.65f);
            handle.DrawLine(new Vector2(plotLeft, gy), new Vector2(plotRight, gy), col);
        }

        // Vertical time ticks (-7.5s, -5.0s, -2.5s)
        for (var g = 1; g < 4; g++)
        {
            var gx = plotLeft + plotW * (g * 0.25f);
            handle.DrawLine(new Vector2(gx, plotTop), new Vector2(gx, plotBottom), GridColor.WithAlpha(0.55f));
        }

        // Semantic trace color (unified rounded integer-percentage thresholds)
        var traceCol = !_hasBattery
            ? NoCellColor
            : _lastPct > 50
                ? OkColor
                : _lastPct >= 20
                    ? WarnColor
                    : CritColor;

        // Build 40-point rolling LineStrip & 80-vertex TriangleStrip fill
        for (var i = 0; i < Capacity; i++)
        {
            var nx = i / (float) (Capacity - 1);
            var x = plotLeft + nx * plotW;

            float sample;
            if (!_hasBattery || !_seeded)
                sample = 0f;
            else if (i == Capacity - 1)
                sample = _liveFraction;
            else
                sample = _samples[(_head + i) % Capacity];

            var y = plotBottom - Math.Clamp(sample, 0f, 1f) * plotH;
            var pt = new Vector2(x, y);
            _lineBuf[i] = pt;
            _fillBuf[i * 2] = pt;
            _fillBuf[i * 2 + 1] = new Vector2(x, plotBottom);
        }

        if (_hasBattery)
        {
            handle.DrawPrimitives(DrawPrimitiveTopology.TriangleStrip, _fillBuf, traceCol.WithAlpha(0.16f));
            handle.DrawPrimitives(DrawPrimitiveTopology.LineStrip, _lineBuf, traceCol.WithAlpha(0.95f));

            // Faint live level baseline + glowing live terminal dot
            var livePt = _lineBuf[Capacity - 1];
            handle.DrawLine(new Vector2(plotLeft, livePt.Y), new Vector2(plotRight, livePt.Y), traceCol.WithAlpha(0.18f));

            var pulse = 0.65f + 0.35f * MathF.Sin(_time * 5.2f);
            handle.DrawCircle(livePt, 4.0f * s, traceCol.WithAlpha(0.28f * pulse));
            handle.DrawCircle(livePt, 1.9f * s, CoreWhite);
        }
        else
        {
            handle.DrawPrimitives(DrawPrimitiveTopology.LineStrip, _lineBuf, NoCellColor.WithAlpha(0.55f));
        }

        // Y-axis & X-axis scale labels + top-right live readout (zero-alloc ReadOnlySpan<char>)
        var labelScale = 0.76f * s;
        var topSpan = new ReadOnlySpan<char>(_topLabelBuf, 0, _topLabelLen);
        var curSpan = new ReadOnlySpan<char>(_curLabelBuf, 0, _curLabelLen);

        var topDim = handle.GetDimensions(font, topSpan, labelScale);
        var midDim = handle.GetDimensions(font, AxisMidLabel, labelScale);
        var zeroDim = handle.GetDimensions(font, AxisZeroLabel, labelScale);

        handle.DrawString(
            font,
            new Vector2(MathF.Max(2f * s, plotLeft - topDim.X - 4f * s), plotTop - topDim.Y * 0.35f),
            topSpan,
            labelScale,
            AxisTextColor);

        handle.DrawString(
            font,
            new Vector2(MathF.Max(2f * s, plotLeft - midDim.X - 4f * s), plotTop + plotH * 0.5f - midDim.Y * 0.5f),
            AxisMidLabel,
            labelScale,
            AxisTextColor);

        handle.DrawString(
            font,
            new Vector2(MathF.Max(2f * s, plotLeft - zeroDim.X - 4f * s), plotBottom - zeroDim.Y * 0.75f),
            AxisZeroLabel,
            labelScale,
            AxisTextColor);

        // X-axis time scale
        var timeY = plotBottom + 2f * s;
        handle.DrawString(font, new Vector2(plotLeft, timeY), AxisLeftTime, labelScale, AxisTextColor);

        var rightDim = handle.GetDimensions(font, AxisRightTime, labelScale);
        handle.DrawString(
            font,
            new Vector2(plotRight - rightDim.X, timeY),
            AxisRightTime,
            labelScale,
            _hasBattery ? traceCol.WithAlpha(0.80f) : AxisTextColor);

        // Top-right live readout (e.g. "92% -3.6W")
        var curDim = handle.GetDimensions(font, curSpan, labelScale);
        handle.DrawString(
            font,
            new Vector2(plotRight - curDim.X, 2.5f * s),
            curSpan,
            labelScale,
            _hasBattery ? traceCol : AxisTextColor);
    }

    private Font GetDrawFont()
    {
        if (TryGetStyleProperty<Font>("font", out var font))
            return font;

        return UserInterfaceManager.ThemeDefaults.DefaultFont;
    }

    private void FormatLabels(bool hasBattery, int maxJ, int pctInt, int rateTenths)
    {
        _hasFormattedOnce = true;
        _lastHasBattery = hasBattery;
        _lastMaxJ = maxJ;
        _lastPct = pctInt;
        _lastRateTenths = rateTenths;

        if (!hasBattery)
        {
            _topLabelBuf[0] = '-';
            _topLabelBuf[1] = '-';
            _topLabelBuf[2] = '-';
            _topLabelLen = 3;

            var len = Math.Min(_noCellText.Length, _curLabelBuf.Length);
            for (var i = 0; i < len; i++)
                _curLabelBuf[i] = _noCellText[i];
            _curLabelLen = len;
            return;
        }

        // Format top Y label: "{maxJ}J" (or "100%" if maxJ == 0)
        var tPos = 0;
        if (maxJ > 0 && maxJ.TryFormat(_topLabelBuf.AsSpan(0, _topLabelBuf.Length - 1), out var tWritten))
        {
            tPos += tWritten;
            _topLabelBuf[tPos++] = 'J';
        }
        else
        {
            _topLabelBuf[0] = '1';
            _topLabelBuf[1] = '0';
            _topLabelBuf[2] = '0';
            _topLabelBuf[3] = '%';
            tPos = 4;
        }
        _topLabelLen = tPos;

        // Format live readout: "{pct}% {+/-}{rate}.{tenths}W"
        var cPos = 0;
        if (pctInt.TryFormat(_curLabelBuf.AsSpan(cPos, _curLabelBuf.Length - cPos), out var pctWritten))
            cPos += pctWritten;

        if (cPos + 2 < _curLabelBuf.Length)
        {
            _curLabelBuf[cPos++] = '%';
            _curLabelBuf[cPos++] = ' ';
        }

        if (cPos + 1 < _curLabelBuf.Length)
        {
            if (rateTenths < 0)
                _curLabelBuf[cPos++] = '-';
            else if (rateTenths > 0)
                _curLabelBuf[cPos++] = '+';
        }

        var absTenths = Math.Abs(rateTenths);
        var whole = absTenths / 10;
        var frac = absTenths % 10;

        if (whole.TryFormat(_curLabelBuf.AsSpan(cPos, _curLabelBuf.Length - cPos), out var wWritten))
            cPos += wWritten;

        if (frac > 0 && cPos + 2 < _curLabelBuf.Length)
        {
            _curLabelBuf[cPos++] = '.';
            _curLabelBuf[cPos++] = (char) ('0' + frac);
        }

        if (cPos < _curLabelBuf.Length)
            _curLabelBuf[cPos++] = 'W';

        _curLabelLen = cPos;
    }
}
