using System.Numerics;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Shared.Maths;
using Robust.Shared.Timing;

namespace Content.Client.Ninja.UI.Controls;

/// <summary>
/// 16-segment retro-industrial LED reactor gauge with automatic color degradation
/// (&gt;50% emerald, 20-50% amber, &lt;20% crimson with pulse) and a running voltage
/// stability mini-indicator. Zero heap allocations in <see cref="Draw"/>.
/// </summary>
public sealed class NinjaChargeGauge : Control
{
    private const int SegmentCount = 16;
    private const int VoltPointCount = 24;

    private static readonly Color TroughBg = Color.FromHex("#030907");
    private static readonly Color TroughBorder = Color.FromHex("#193028");
    private static readonly Color UnlitFill = Color.FromHex("#0A1A14");
    private static readonly Color UnlitTop = Color.FromHex("#122B21");
    private static readonly Color EmeraldColor = Color.FromHex("#4ADE80");
    private static readonly Color AmberColor = Color.FromHex("#FBBF24");
    private static readonly Color CrimsonColor = Color.FromHex("#F87171");
    private static readonly Color VoltageTrackBg = Color.FromHex("#020605");
    private static readonly Color VoltageCore = Color.FromHex("#E8FFF4");

    private readonly Vector2[] _voltBuf = new Vector2[VoltPointCount];

    private float _fraction = 1f;
    private float _chargeRate;
    private float _time;

    /// <summary>Normalized charge level from 0 to 1.</summary>
    public float Fraction
    {
        get => _fraction;
        set => _fraction = float.IsFinite(value) ? Math.Clamp(value, 0f, 1f) : 0f;
    }

    /// <summary>Live battery charge/discharge rate (W) affecting voltage ripple.</summary>
    public float ChargeRate
    {
        get => _chargeRate;
        set => _chargeRate = float.IsFinite(value) ? value : 0f;
    }

    /// <summary>Optional color override (e.g. boot capacitor bar). Null uses semantic degradation.</summary>
    public Color? OverrideColor { get; set; }

    /// <summary>Whether to render the lower voltage stability sub-track.</summary>
    public bool ShowVoltageIndicator { get; set; } = false;

    public NinjaChargeGauge()
    {
        MinHeight = 16;
        MouseFilter = MouseFilterMode.Ignore;
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);
        _time += (float) args.DeltaSeconds;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var size = PixelSize;
        if (size.X <= 6f || size.Y <= 6f)
            return;

        var s = UIScale;
        var pad = 2.5f * s;
        var gap = 2.5f * s;
        var voltTrackH = ShowVoltageIndicator ? 5.5f * s : 0f;
        var voltGap = ShowVoltageIndicator ? 2.5f * s : 0f;

        var barAreaH = MathF.Max(4f, size.Y - pad * 2f - voltTrackH - voltGap);
        var barOuter = UIBox2.FromDimensions(Vector2.Zero, new Vector2(size.X, pad * 2f + barAreaH));

        var pctInt = (int) MathF.Round(_fraction * 100f);
        var isCritical = OverrideColor == null && pctInt < 20;
        var pulse = isCritical ? 0.55f + 0.45f * MathF.Sin(_time * 8.5f) : 1f;

        var baseColor = OverrideColor ?? (pctInt > 50
            ? EmeraldColor
            : pctInt >= 20
                ? AmberColor
                : CrimsonColor);

        var litColor = isCritical
            ? baseColor.WithAlpha(0.50f + 0.50f * pulse)
            : baseColor;

        var borderCol = isCritical
            ? Color.InterpolateBetween(TroughBorder, CrimsonColor, 0.42f * pulse)
            : TroughBorder;

        // Upper 16-segment LED trough
        handle.DrawRect(barOuter, TroughBg);
        handle.DrawRect(barOuter, borderCol, filled: false);

        var innerW = MathF.Max(1f, size.X - pad * 2f);
        var segW = MathF.Max(1.5f, (innerW - gap * (SegmentCount - 1)) / SegmentCount);
        var litCount = (int) MathF.Round(_fraction * SegmentCount);
        var specH = MathF.Max(1f, 1.4f * s);

        for (var i = 0; i < SegmentCount; i++)
        {
            var x = pad + i * (segW + gap);
            var segRect = UIBox2.FromDimensions(new Vector2(x, pad), new Vector2(segW, barAreaH));

            if (i < litCount)
            {
                handle.DrawRect(segRect, litColor);
                handle.DrawRect(
                    UIBox2.FromDimensions(new Vector2(x, pad), new Vector2(segW, specH)),
                    Color.White.WithAlpha(0.28f));
                handle.DrawRect(
                    UIBox2.FromDimensions(new Vector2(x, pad + barAreaH - specH), new Vector2(segW, specH)),
                    Color.Black.WithAlpha(0.30f));
            }
            else
            {
                handle.DrawRect(segRect, UnlitFill);
                handle.DrawRect(
                    UIBox2.FromDimensions(new Vector2(x, pad), new Vector2(segW, 1f * s)),
                    UnlitTop);
            }
        }

        if (!ShowVoltageIndicator)
            return;

        // Lower running voltage stability mini-indicator
        var trackTop = barOuter.Bottom + voltGap;
        var trackRect = UIBox2.FromDimensions(new Vector2(0f, trackTop), new Vector2(size.X, voltTrackH));
        handle.DrawRect(trackRect, VoltageTrackBg);
        handle.DrawRect(trackRect, borderCol.WithAlpha(0.65f), filled: false);

        var midY = trackTop + voltTrackH * 0.5f;
        var loadFactor = Math.Clamp(MathF.Abs(_chargeRate) / 40f, 0f, 1f);
        var lowChargeInstab = _fraction < 0.25f ? (0.25f - _fraction) * 2.8f : 0f;
        var instab = Math.Clamp(0.18f + loadFactor * 0.50f + lowChargeInstab, 0.12f, 0.92f);
        var amp = (voltTrackH * 0.36f) * instab;

        var left = 2f * s;
        var spanW = MathF.Max(4f, size.X - 4f * s);
        for (var i = 0; i < VoltPointCount; i++)
        {
            var nx = i / (float) (VoltPointCount - 1);
            var wave = MathF.Sin(nx * 14f - _time * 9.2f) * 0.65f
                       + MathF.Cos(nx * 29f + _time * 13.7f) * 0.35f;
            _voltBuf[i] = new Vector2(left + nx * spanW, midY + wave * amp);
        }

        handle.DrawPrimitives(DrawPrimitiveTopology.LineStrip, _voltBuf, baseColor.WithAlpha(0.75f));

        // Running voltage stability scanner pip
        var scanPhase = (_time * 0.85f) % 1f;
        var pipX = left + scanPhase * spanW;
        var pipIdx = Math.Clamp((int) (scanPhase * (VoltPointCount - 1)), 0, VoltPointCount - 1);
        var pipPos = new Vector2(pipX, _voltBuf[pipIdx].Y);
        handle.DrawCircle(pipPos, 2.4f * s, baseColor.WithAlpha(0.35f));
        handle.DrawCircle(pipPos, 1.1f * s, VoltageCore);
    }
}
