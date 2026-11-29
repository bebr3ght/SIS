using System.Numerics;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Shared.Maths;
using Robust.Shared.Timing;

namespace Content.Client.Ninja.UI.Controls;

/// <summary>
/// Procedural CRT vector simulation screen for Module [03] (Intrusion Codex).
/// Renders 6 distinct, zero-alloc live tactical animations for PRT-01 .. PRT-06,
/// strictly clamped inside control bounds with hover reticle highlight only (zero hover popups).
/// </summary>
public sealed class NinjaProtocolVisualizer : Control
{
    public const int ProtocolCount = 6;
    private const float AccentLerpSeconds = 0.20f;
    private const float HoverLerpRate = 10f;
    private const float SwitchDecayRate = 3.6f;

    // Base CRT & semantic palette (static readonly — zero Draw() allocations)
    private static readonly Color ScreenBg = Color.FromHex("#020605");
    private static readonly Color ShadowInset = Color.FromHex("#010302");
    private static readonly Color DropShadow = Color.FromHex("#010403");
    private static readonly Color GridMinor = Color.FromHex("#0A251B");
    private static readonly Color GridMajor = Color.FromHex("#113B2B");
    private static readonly Color BracketDim = Color.FromHex("#1F4737");
    private static readonly Color FillDark = Color.FromHex("#04150F");
    private static readonly Color FillMid = Color.FromHex("#08241A");
    private static readonly Color WireDim = Color.FromHex("#245240");
    private static readonly Color TextDim = Color.FromHex("#79A38F");
    private static readonly Color CoreWhite = Color.FromHex("#E8FFF4");

    private static readonly Color Emerald = Color.FromHex("#4ADE80");
    private static readonly Color Cyan = Color.FromHex("#22D3EE");
    private static readonly Color Violet = Color.FromHex("#A78BFA");
    private static readonly Color Amber = Color.FromHex("#FBBF24");
    private static readonly Color Crimson = Color.FromHex("#F87171");

    private static readonly Color[] ProtocolAccents =
    [
        Emerald, // PRT-01 Phase Cloak
        Emerald, // PRT-02 Glove Energy Drain
        Violet,  // PRT-03 Quantum Katana Recall
        Cyan,    // PRT-04 Airlock & Comms Intrusion
        Amber,   // PRT-05 EMP Strike
        Crimson, // PRT-06 Spider Charge
    ];

    private static readonly string[] ProtocolLeftTags =
    [
        "СХЕМА // PRT-01 ФАЗ-ПЛАЩ",
        "СХЕМА // PRT-02 ВАМПИРИЗМ",
        "СХЕМА // PRT-03 ЯКОРЬ КАТАНЫ",
        "СХЕМА // PRT-04 ВЗЛОМ СИСТЕМ",
        "СХЕМА // PRT-05 ЭМИ-РАЗРЯД",
        "СХЕМА // PRT-06 ПАУЧИЙ ЗАРЯД",
    ];

    private static readonly string[] ProtocolRightTags =
    [
        "3.6 Вт | Откат 5с",
        "АПК / СМЭС | Цикл 1с",
        "3.6 Дж/тайл | Откат 1с",
        "Без траты | Шлюз 0.8с",
        "300 Дж | 6 тайлов",
        "Установка 5с | Таймер 5-60с",
    ];

    private const string Prt1StealthTag = "ВИДИМОСТЬ: 10% | ТЕПЛО: СКРЫТО";
    private const string Prt1BreakTag = "ВИДИМОСТЬ: 100% | ОТКАТ: 5с";
    private const string Prt2LeftTag = "АПК / СМЭС";
    private const string Prt2RightTag = "ЯЧЕЙКА";
    private const string Prt3LeftTag = "ЯКОРЬ";
    private const string Prt3RightTag = "НОСИТЕЛЬ";
    private const string Prt4TermTag = "СВЯЗЬ / НИО / СБ";
    private const string Prt4OpenTag = "БОЛТЫ: СНЯТЫ";
    private const string Prt4LockTag = "БОЛТЫ: ЗАМКНУТО";
    private const string Prt5RangeTag = "6 ТАЙЛОВ";
    private const string Prt6RangeTag = "ЗОНА ВЗРЫВА";

    // Pre-allocated polygon & polyline vertex buffers (zero Draw() heap allocations)
    private readonly Vector2[] _polyBuf = new Vector2[16];
    private readonly Vector2[] _outlineBuf = new Vector2[17];
    private readonly Vector2[] _shadowBuf = new Vector2[17];
    private readonly Vector2[] _arcBuf = new Vector2[14];
    private readonly Vector2[] _rayUpperBuf = new Vector2[16];
    private readonly Vector2[] _rayLowerBuf = new Vector2[16];
    private readonly Vector2[] _blastBuf = new Vector2[25];
    private readonly Vector2[] _targetPos = new Vector2[5];
    private readonly Vector2[] _ghostKatana = new Vector2[6];
    private readonly Vector2[] _ringBuf = new Vector2[33];

    private int _protocol;
    private float _animTime;
    private float _globalTime;
    private float _switchPulse;
    private float _hoverWeight;
    private bool _mouseInside;

    private Color _accentStart = Emerald;
    private Color _accentCurrent = Emerald;
    private Color _accentTarget = Emerald;
    private float _accentElapsed = AccentLerpSeconds;

    public int ActiveProtocol => _protocol;

    public NinjaProtocolVisualizer()
    {
        HorizontalExpand = true;
        VerticalExpand = true;
        RectClipContent = true;
        MouseFilter = MouseFilterMode.Pass;
        DefaultCursorShape = CursorShape.Arrow;
        AddStyleClass("NinjaUiProtocolVisualizer");

        OnMouseEntered += _ => _mouseInside = true;
        OnMouseExited += _ => _mouseInside = false;
    }

    public void SetProtocol(int index, bool immediate = false)
    {
        var clamped = Math.Clamp(index, 0, ProtocolCount - 1);
        _protocol = clamped;
        _animTime = 0f;

        _accentStart = _accentCurrent;
        _accentTarget = ProtocolAccents[clamped];

        if (immediate)
        {
            _accentCurrent = _accentTarget;
            _accentElapsed = AccentLerpSeconds;
            _switchPulse = 0f;
        }
        else
        {
            _accentElapsed = 0f;
            _switchPulse = 1f;
        }
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        var dt = (float) args.DeltaSeconds;
        if (dt <= 0f)
            return;

        _animTime += dt;
        _globalTime += dt;

        if (_accentElapsed < AccentLerpSeconds)
        {
            _accentElapsed = MathF.Min(AccentLerpSeconds, _accentElapsed + dt);
            var t = _accentElapsed / AccentLerpSeconds;
            var smooth = t * t * (3f - 2f * t);
            _accentCurrent = Color.InterpolateBetween(_accentStart, _accentTarget, smooth);
        }

        var hoverTarget = _mouseInside ? 1f : 0f;
        var hoverStep = MathF.Min(1f, dt * HoverLerpRate);
        _hoverWeight += (hoverTarget - _hoverWeight) * hoverStep;

        if (_switchPulse > 0f)
            _switchPulse = MathF.Max(0f, _switchPulse - dt * SwitchDecayRate);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var size = PixelSize;
        if (size.X < 64f || size.Y < 48f)
            return;

        var s = UIScale;
        var font = GetDrawFont();
        var outer = UIBox2.FromDimensions(Vector2.Zero, size);

        // Layer 0: Dark phosphor CRT backing + inset shadow + coordinate grid
        handle.DrawRect(outer, ScreenBg);
        handle.DrawRect(new UIBox2(0f, 0f, size.X, 4f * s), ShadowInset.WithAlpha(0.88f));
        handle.DrawRect(new UIBox2(0f, 0f, 4f * s, size.Y), ShadowInset.WithAlpha(0.78f));

        var gridStep = 24f * s;
        var gxIdx = 0;
        for (var x = gridStep; x < size.X; x += gridStep)
        {
            var col = (gxIdx & 1) == 1 ? GridMajor.WithAlpha(0.60f) : GridMinor.WithAlpha(0.55f);
            handle.DrawLine(new Vector2(x, 0f), new Vector2(x, size.Y), col);
            gxIdx++;
        }

        var gyIdx = 0;
        for (var y = gridStep; y < size.Y; y += gridStep)
        {
            var col = (gyIdx & 1) == 1 ? GridMajor.WithAlpha(0.60f) : GridMinor.WithAlpha(0.55f);
            handle.DrawLine(new Vector2(0f, y), new Vector2(size.X, y), col);
            gyIdx++;
        }

        var pad = MathF.Min(10f * s, MathF.Min(size.X, size.Y) * 0.08f);
        var safeL = pad;
        var safeT = pad;
        var safeR = MathF.Max(safeL + 32f, size.X - pad);
        var safeB = MathF.Max(safeT + 32f, size.Y - pad);

        var arenaTop = safeT + 16f * s;
        var arenaBot = MathF.Max(arenaTop + 24f, safeB - 14f * s);
        var arenaW = MathF.Max(24f, safeR - safeL);
        var arenaH = MathF.Max(24f, arenaBot - arenaTop);

        var cx = (safeL + safeR) * 0.5f;
        var cy = (arenaTop + arenaBot) * 0.5f;
        var unit = MathF.Min(arenaW * 0.34f, arenaH * 0.43f);

        // Subtle center calibration cross
        handle.DrawLine(
            new Vector2(cx - unit * 0.16f, cy),
            new Vector2(cx + unit * 0.16f, cy),
            GridMajor.WithAlpha(0.75f));
        handle.DrawLine(
            new Vector2(cx, cy - unit * 0.16f),
            new Vector2(cx, cy + unit * 0.16f),
            GridMajor.WithAlpha(0.75f));

        // Top HUD tags (pre-cached static strings — zero Draw() allocs)
        var hudScale = 0.78f * s;
        var leftTag = ProtocolLeftTags[_protocol];
        var rightTag = ProtocolRightTags[_protocol];
        var leftDim = handle.GetDimensions(font, leftTag, hudScale);
        var rightDim = handle.GetDimensions(font, rightTag, hudScale);
        var maxHudW = arenaW * 0.54f;
        var sL = leftDim.X > maxHudW ? hudScale * (maxHudW / leftDim.X) : hudScale;
        var sR = rightDim.X > arenaW * 0.42f ? hudScale * (arenaW * 0.42f / rightDim.X) : hudScale;

        handle.DrawString(font, new Vector2(safeL + 2f * s, safeT + 1f * s), leftTag, sL, _accentCurrent.WithAlpha(0.92f));
        var fittedRightW = rightDim.X * (sR / hudScale);
        handle.DrawString(font, new Vector2(safeR - fittedRightW - 2f * s, safeT + 1f * s), rightTag, sR, TextDim);

        // Dispatch protocol simulation scene
        var cycleFrac = 0f;
        switch (_protocol)
        {
            case 0:
                cycleFrac = DrawPrt1PhaseCloak(handle, font, s, cx, cy, unit, safeL, arenaTop, safeR, arenaBot);
                break;
            case 1:
                cycleFrac = DrawPrt2GloveSiphon(handle, font, s, cx, cy, unit, safeL, arenaTop, safeR, arenaBot);
                break;
            case 2:
                cycleFrac = DrawPrt3KatanaRecall(handle, font, s, cx, cy, unit, safeL, arenaTop, safeR, arenaBot);
                break;
            case 3:
                cycleFrac = DrawPrt4CyberIntrusion(handle, font, s, cx, cy, unit, safeL, arenaTop, safeR, arenaBot);
                break;
            case 4:
                cycleFrac = DrawPrt5EmpDischarge(handle, font, s, cx, cy, unit, safeL, arenaTop, safeR, arenaBot);
                break;
            default:
                cycleFrac = DrawPrt6SpiderCharge(handle, font, s, cx, cy, unit, safeL, arenaTop, safeR, arenaBot);
                break;
        }

        // Bottom cycle trace bar
        var barY = safeB - 4f * s;
        var barW = MathF.Max(20f, safeR - safeL);
        handle.DrawRect(new UIBox2(safeL, barY, safeR, barY + 2.5f * s), FillMid);
        handle.DrawRect(new UIBox2(safeL, barY, safeL + barW * Math.Clamp(cycleFrac, 0f, 1f), barY + 2.5f * s),
            _accentCurrent.WithAlpha(0.85f));

        // Hover visual-only reticle expansion + inner glow border (zero hover popups)
        DrawCornerBrackets(handle, s, size, safeL, safeT, safeR, safeB);

        // Protocol-switch scanline pulse
        if (_switchPulse > 0.01f)
        {
            var scanY = (1f - _switchPulse) * size.Y;
            handle.DrawRect(new UIBox2(0f, scanY - 6f * s, size.X, scanY + 6f * s),
                _accentCurrent.WithAlpha(0.16f * _switchPulse));
            handle.DrawLine(new Vector2(0f, scanY), new Vector2(size.X, scanY),
                CoreWhite.WithAlpha(0.75f * _switchPulse));
        }
    }

    /// <summary>
    /// PRT-01: Phase Cloak — stealth diamond-hex silhouette inside phase containment field,
    /// bent optical sensor rays, vertical shimmer sweep, hit/melee reveal flash (100%), and 5s lockout bar.
    /// </summary>
    private float DrawPrt1PhaseCloak(
        DrawingHandleScreen handle,
        Font font,
        float s,
        float cx,
        float cy,
        float unit,
        float l,
        float t,
        float r,
        float b)
    {
        const float cycle = 3.8f;
        var phase = (_animTime % cycle) / cycle;
        var isStealth = phase < 0.63f;
        var isHitFlash = phase >= 0.63f && phase < 0.74f;
        var fieldR = unit * 0.64f;

        // Operative diamond-hex hood/cloak silhouette
        _polyBuf[0] = ClampPt(new Vector2(cx, cy - unit * 0.44f), l, t, r, b);
        _polyBuf[1] = ClampPt(new Vector2(cx + unit * 0.28f, cy - unit * 0.14f), l, t, r, b);
        _polyBuf[2] = ClampPt(new Vector2(cx + unit * 0.34f, cy + unit * 0.34f), l, t, r, b);
        _polyBuf[3] = ClampPt(new Vector2(cx, cy + unit * 0.46f), l, t, r, b);
        _polyBuf[4] = ClampPt(new Vector2(cx - unit * 0.34f, cy + unit * 0.34f), l, t, r, b);
        _polyBuf[5] = ClampPt(new Vector2(cx - unit * 0.28f, cy - unit * 0.14f), l, t, r, b);

        var bodyAlpha = isStealth
            ? 0.22f + 0.06f * MathF.Sin(_globalTime * 5f)
            : isHitFlash
                ? 0.96f
                : 0.78f;
        var bodyColor = isStealth
            ? Color.InterpolateBetween(FillMid, Emerald, 0.45f)
            : isHitFlash
                ? Crimson
                : Color.InterpolateBetween(Amber, Crimson, 0.55f);

        DrawShadowedPoly(handle, 6, bodyColor.WithAlpha(bodyAlpha),
            (isStealth ? Emerald : Crimson).WithAlpha(isStealth ? 0.55f : 0.95f), 2.5f * s);

        // Visor slit
        var slitY = cy - unit * 0.16f;
        handle.DrawLine(
            ClampPt(new Vector2(cx - unit * 0.13f, slitY), l, t, r, b),
            ClampPt(new Vector2(cx + unit * 0.13f, slitY), l, t, r, b),
            (isStealth ? CoreWhite : Crimson).WithAlpha(isStealth ? 0.50f : 0.95f));

        // Optical sensor rays bending around phase field during stealth, colliding during reveal
        var rayLeft = ClampX(cx - unit * 1.45f, l, r);
        var rayRight = ClampX(cx + unit * 1.45f, l, r);
        var rayCol = isStealth ? Cyan.WithAlpha(0.75f) : Crimson.WithAlpha(0.75f);

        for (var i = 0; i < 16; i++)
        {
            var nx = i / 15f;
            var x = rayLeft + (rayRight - rayLeft) * nx;
            var dx = (x - cx) / MathF.Max(1f, fieldR * 1.15f);
            var gauss = MathF.Exp(-dx * dx * 2.2f);
            var deflect = isStealth ? gauss * unit * 0.46f : gauss * unit * 0.06f;
            var ripple = isStealth ? MathF.Sin(_globalTime * 7f - nx * 9f) * 2.2f * s : 0f;

            _rayUpperBuf[i] = ClampPt(new Vector2(x, cy - unit * 0.22f - deflect + ripple), l, t, r, b);
            _rayLowerBuf[i] = ClampPt(new Vector2(x, cy + unit * 0.22f + deflect - ripple), l, t, r, b);
        }

        handle.DrawPrimitives(DrawPrimitiveTopology.LineStrip, _rayUpperBuf, rayCol);
        handle.DrawPrimitives(DrawPrimitiveTopology.LineStrip, _rayLowerBuf, rayCol);

        // Sensor emitter triangles at left and right
        handle.DrawCircle(new Vector2(rayLeft, cy - unit * 0.22f), 2.8f * s, Cyan);
        handle.DrawCircle(new Vector2(rayLeft, cy + unit * 0.22f), 2.8f * s, Cyan);
        handle.DrawCircle(new Vector2(rayRight, cy - unit * 0.22f), 2.8f * s, WireDim);
        handle.DrawCircle(new Vector2(rayRight, cy + unit * 0.22f), 2.8f * s, WireDim);

        if (isStealth)
        {
            // Phase containment circle + vertical shimmer sweep
            DrawRing(handle, new Vector2(cx, cy), fieldR, 28, Emerald.WithAlpha(0.60f), l, t, r, b);
            var sweepY = cy - fieldR + ((_animTime * 1.6f) % 1f) * (fieldR * 2f);
            var halfW = MathF.Sqrt(MathF.Max(0f, fieldR * fieldR - (sweepY - cy) * (sweepY - cy)));
            handle.DrawLine(
                ClampPt(new Vector2(cx - halfW, sweepY), l, t, r, b),
                ClampPt(new Vector2(cx + halfW, sweepY), l, t, r, b),
                CoreWhite.WithAlpha(0.65f));
        }
        else
        {
            // Shattered phase ring + hit/melee impact spark + 5s lockout recovery bar
            var expand = isHitFlash ? (phase - 0.63f) / 0.11f : 1f;
            var shatterR = fieldR * (1f + 0.18f * expand);
            for (var k = 0; k < 8; k++)
            {
                var a0 = k * (MathF.Tau / 8f) + expand * 0.35f;
                var a1 = a0 + 0.42f;
                var p0 = ClampPt(new Vector2(cx + MathF.Cos(a0) * shatterR, cy + MathF.Sin(a0) * shatterR), l, t, r, b);
                var p1 = ClampPt(new Vector2(cx + MathF.Cos(a1) * shatterR, cy + MathF.Sin(a1) * shatterR), l, t, r, b);
                handle.DrawLine(p0, p1, Crimson.WithAlpha(0.85f));
            }

            if (isHitFlash)
            {
                var sparkR = unit * 0.35f * (1f - expand * 0.4f);
                for (var j = 0; j < 6; j++)
                {
                    var ang = j * (MathF.Tau / 6f) + 0.3f;
                    handle.DrawLine(
                        new Vector2(cx, cy),
                        ClampPt(new Vector2(cx + MathF.Cos(ang) * sparkR, cy + MathF.Sin(ang) * sparkR), l, t, r, b),
                        CoreWhite);
                }
            }

            // 5s lockout progress bar under silhouette
            var lockFrac = isHitFlash ? 0f : (phase - 0.74f) / 0.26f;
            var lbW = unit * 1.1f;
            var lbY = MathF.Min(b - 14f * s, cy + unit * 0.64f);
            handle.DrawRect(new UIBox2(cx - lbW * 0.5f, lbY, cx + lbW * 0.5f, lbY + 4f * s), FillMid);
            handle.DrawRect(new UIBox2(cx - lbW * 0.5f, lbY, cx - lbW * 0.5f + lbW * lockFrac, lbY + 4f * s), Amber);
        }

        // State subtitle at bottom-left of arena
        var stateStr = isStealth ? Prt1StealthTag : Prt1BreakTag;
        var stateCol = isStealth ? Emerald : Crimson;
        handle.DrawString(font, new Vector2(l + 4f * s, b - 14f * s), stateStr, 0.72f * s, stateCol.WithAlpha(0.9f));

        return phase;
    }

    /// <summary>
    /// PRT-02: Glove Energy Drain — APC/Substation node -> twin gauntlet clamps -> 360 J Suit Cell,
    /// deterministic jagged HV arc, 8 streaming energy orbs, and 1.0s radial DoAfter progress ring.
    /// </summary>
    private float DrawPrt2GloveSiphon(
        DrawingHandleScreen handle,
        Font font,
        float s,
        float cx,
        float cy,
        float unit,
        float l,
        float t,
        float r,
        float b)
    {
        const float cycle = 2.0f;
        var phase = (_animTime % cycle) / cycle;
        var pulse1s = (_animTime % 1.0f);

        var leftX = ClampX(cx - unit * 0.92f, l + 24f * s, r - 24f * s);
        var rightX = ClampX(cx + unit * 0.92f, l + 24f * s, r - 24f * s);
        var boxW = unit * 0.48f;
        var boxH = unit * 0.74f;

        // Left APC / Substation node
        var apcRect = new UIBox2(leftX - boxW * 0.5f, cy - boxH * 0.5f, leftX + boxW * 0.5f, cy + boxH * 0.5f);
        handle.DrawRect(UIBox2.FromDimensions(apcRect.TopLeft + new Vector2(3f * s, 4f * s), apcRect.Size), DropShadow);
        handle.DrawRect(apcRect, FillDark);
        handle.DrawRect(apcRect, Cyan.WithAlpha(0.85f), filled: false);

        // APC 5-segment draining bar
        var apcLevel = 5 - (int) (phase * 3.5f);
        for (var seg = 0; seg < 5; seg++)
        {
            var sy = apcRect.Bottom - (seg + 1) * (boxH * 0.15f) - 4f * s;
            var segRect = new UIBox2(apcRect.Left + 5f * s, sy, apcRect.Right - 5f * s, sy + boxH * 0.10f);
            handle.DrawRect(segRect, seg < apcLevel ? Cyan.WithAlpha(0.85f) : FillMid);
        }

        // Right Suit 360J Power Cell capsule
        var cellRect = new UIBox2(rightX - boxW * 0.5f, cy - boxH * 0.5f, rightX + boxW * 0.5f, cy + boxH * 0.5f);
        handle.DrawRect(UIBox2.FromDimensions(cellRect.TopLeft + new Vector2(3f * s, 4f * s), cellRect.Size), DropShadow);
        handle.DrawRect(cellRect, FillDark);
        handle.DrawRect(cellRect, Emerald.WithAlpha(0.90f), filled: false);

        var cellFill = Math.Clamp(0.25f + phase * 0.75f, 0f, 1f);
        var activeSegs = (int) MathF.Ceiling(cellFill * 6f);
        for (var seg = 0; seg < 6; seg++)
        {
            var sy = cellRect.Bottom - (seg + 1) * (boxH * 0.13f) - 3f * s;
            var segRect = new UIBox2(cellRect.Left + 5f * s, sy, cellRect.Right - 5f * s, sy + boxH * 0.09f);
            handle.DrawRect(segRect, seg < activeSegs ? Emerald : FillMid);
        }

        // Center twin gauntlet contact clamps
        var clampR = unit * 0.20f;
        handle.DrawCircle(new Vector2(cx, cy), clampR, FillMid);
        DrawRing(handle, new Vector2(cx, cy), clampR, 20, Emerald.WithAlpha(0.60f), l, t, r, b);

        // 1.0s radial DoAfter progress arc around center contact
        DrawArc(handle, new Vector2(cx, cy), clampR + 6f * s, -MathF.PI * 0.5f, -MathF.PI * 0.5f + MathF.Tau * pulse1s,
            24, CoreWhite.WithAlpha(0.90f), l, t, r, b);

        // Deterministic jagged HV arc between APC & Suit Cell
        var startX = apcRect.Right + 2f * s;
        var endX = cellRect.Left - 2f * s;
        for (var i = 0; i < 14; i++)
        {
            var nx = i / 13f;
            var x = startX + (endX - startX) * nx;
            var env = MathF.Sin(nx * MathF.PI);
            var jitter = (MathF.Sin(i * 7.3f + _globalTime * 36f) + MathF.Cos(i * 4.1f - _globalTime * 27f)) *
                         unit * 0.08f * env;
            _arcBuf[i] = ClampPt(new Vector2(x, cy + jitter), l, t, r, b);
        }

        handle.DrawPrimitives(DrawPrimitiveTopology.LineStrip, _arcBuf, Cyan.WithAlpha(0.85f));

        // 8 streaming energy packets left-to-right
        for (var k = 0; k < 8; k++)
        {
            var p = (_globalTime * 1.15f + k / 8f) % 1f;
            var px = startX + (endX - startX) * p;
            var py = cy + MathF.Sin(p * MathF.Tau * 2f + _globalTime * 8f) * 3.5f * s;
            var pktCol = Color.InterpolateBetween(Cyan, Emerald, p);
            handle.DrawCircle(ClampPt(new Vector2(px, py), l, t, r, b), 3.4f * s, pktCol.WithAlpha(0.35f));
            handle.DrawCircle(ClampPt(new Vector2(px, py), l, t, r, b), 1.8f * s, CoreWhite);
        }

        // Labels under left and right nodes
        var lblScale = 0.70f * s;
        var ld = handle.GetDimensions(font, Prt2LeftTag, lblScale);
        var rd = handle.GetDimensions(font, Prt2RightTag, lblScale);
        var ly = MathF.Min(b - 12f * s, apcRect.Bottom + 5f * s);
        handle.DrawString(font, new Vector2(leftX - ld.X * 0.5f, ly), Prt2LeftTag, lblScale, Cyan);
        handle.DrawString(font, new Vector2(rightX - rd.X * 0.5f, ly), Prt2RightTag, lblScale, Emerald);

        return phase;
    }

    /// <summary>
    /// PRT-03: Quantum Katana Recall — remote spatial anchor + Energy Katana polygon -> hand receptor
    /// across 6 tile-distance ticks (3.6 J/t) + 3 Dash charge pips, ghost warp streaks & arrival shockwave.
    /// </summary>
    private float DrawPrt3KatanaRecall(
        DrawingHandleScreen handle,
        Font font,
        float s,
        float cx,
        float cy,
        float unit,
        float l,
        float t,
        float r,
        float b)
    {
        const float cycle = 2.8f;
        var phase = (_animTime % cycle) / cycle;

        var leftX = ClampX(cx - unit * 1.02f, l + 24f * s, r - 24f * s);
        var rightX = ClampX(cx + unit * 1.02f, l + 24f * s, r - 24f * s);

        // 6 tile-distance ruler ticks along corridor
        handle.DrawLine(new Vector2(leftX, cy), new Vector2(rightX, cy), WireDim.WithAlpha(0.65f));
        for (var i = 0; i <= 6; i++)
        {
            var tx = leftX + (rightX - leftX) * (i / 6f);
            handle.DrawLine(new Vector2(tx, cy - 5f * s), new Vector2(tx, cy + 5f * s), Violet.WithAlpha(0.50f));
        }

        // Left remote anchor reticle
        var anchorR = unit * 0.28f;
        var anchorRot = _globalTime * 1.8f;
        DrawRing(handle, new Vector2(leftX, cy), anchorR, 24,
            phase < 0.36f ? Cyan.WithAlpha(0.85f) : WireDim.WithAlpha(0.45f), l, t, r, b);
        for (var k = 0; k < 4; k++)
        {
            var ang = anchorRot + k * (MathF.PI * 0.5f);
            var p0 = new Vector2(leftX + MathF.Cos(ang) * (anchorR * 0.65f), cy + MathF.Sin(ang) * (anchorR * 0.65f));
            var p1 = new Vector2(leftX + MathF.Cos(ang) * (anchorR * 1.15f), cy + MathF.Sin(ang) * (anchorR * 1.15f));
            handle.DrawLine(ClampPt(p0, l, t, r, b), ClampPt(p1, l, t, r, b), Cyan.WithAlpha(0.80f));
        }

        // Right operative hand receptor
        _polyBuf[0] = ClampPt(new Vector2(rightX - unit * 0.14f, cy - unit * 0.18f), l, t, r, b);
        _polyBuf[1] = ClampPt(new Vector2(rightX + unit * 0.16f, cy - unit * 0.12f), l, t, r, b);
        _polyBuf[2] = ClampPt(new Vector2(rightX + unit * 0.18f, cy + unit * 0.14f), l, t, r, b);
        _polyBuf[3] = ClampPt(new Vector2(rightX - unit * 0.14f, cy + unit * 0.18f), l, t, r, b);
        DrawShadowedPoly(handle, 4, FillMid, Violet.WithAlpha(0.85f), 2.5f * s);

        // 3 hexagonal Dash charge pips above receptor
        for (var d = 0; d < 3; d++)
        {
            var px = rightX - 14f * s + d * 14f * s;
            var py = MathF.Max(t + 10f * s, cy - unit * 0.42f);
            var active = phase >= 0.55f || d < 2;
            DrawHexPip(handle, new Vector2(px, py), 4.5f * s, active ? Cyan : WireDim, l, t, r, b);
        }

        if (phase < 0.36f)
        {
            // Tether lock scan from anchor to hand
            var lockFrac = phase / 0.36f;
            var tx = leftX + (rightX - leftX) * lockFrac;
            handle.DrawLine(new Vector2(leftX, cy), new Vector2(tx, cy), Violet);
            handle.DrawCircle(new Vector2(tx, cy), 3.2f * s, CoreWhite);
            DrawKatanaGlyph(handle, leftX, cy, unit * 0.36f, Violet, 1f, l, t, r, b);
        }
        else if (phase < 0.55f)
        {
            // Warp translocation: 4 fading ghost katana afterimages
            var warpFrac = (phase - 0.36f) / 0.19f;
            handle.DrawLine(new Vector2(leftX, cy), new Vector2(rightX, cy), CoreWhite.WithAlpha(0.65f));
            for (var g = 0; g < 4; g++)
            {
                var gf = Math.Clamp(warpFrac - g * 0.14f, 0f, 1f);
                var gx = leftX + (rightX - leftX) * gf;
                var alpha = 0.22f + 0.72f * (1f - g / 4f);
                var col = Color.InterpolateBetween(Cyan, Violet, g / 3f);
                DrawKatanaGlyph(handle, gx, cy, unit * 0.36f, col, alpha, l, t, r, b);
            }
        }
        else
        {
            // Arrival shockwave at hand receptor
            var arriveFrac = (phase - 0.55f) / 0.45f;
            var waveR = unit * (0.15f + 0.52f * arriveFrac);
            DrawRing(handle, new Vector2(rightX, cy), waveR, 28,
                Violet.WithAlpha((1f - arriveFrac) * 0.88f), l, t, r, b);
            DrawKatanaGlyph(handle, rightX, cy, unit * 0.38f, CoreWhite, 0.95f, l, t, r, b);
        }

        var lblScale = 0.70f * s;
        var ld = handle.GetDimensions(font, Prt3LeftTag, lblScale);
        var rd = handle.GetDimensions(font, Prt3RightTag, lblScale);
        var ly = MathF.Min(b - 12f * s, cy + unit * 0.46f);
        handle.DrawString(font, new Vector2(leftX - ld.X * 0.5f, ly), Prt3LeftTag, lblScale, Cyan);
        handle.DrawString(font, new Vector2(rightX - rd.X * 0.5f, ly), Prt3RightTag, lblScale, Violet);

        return phase;
    }

    /// <summary>
    /// PRT-04: Airlock &amp; Comms Intrusion — split-leaf station airlock + COMMS/R&amp;D/SEC terminal node,
    /// cyan packet stream -> 0.8s emag spark burst -> leaves slide open &amp; terminal upload completes.
    /// </summary>
    private float DrawPrt4CyberIntrusion(
        DrawingHandleScreen handle,
        Font font,
        float s,
        float cx,
        float cy,
        float unit,
        float l,
        float t,
        float r,
        float b)
    {
        const float cycle = 3.2f;
        var phase = (_animTime % cycle) / cycle;

        var doorCx = cx - unit * 0.28f;
        var frameW = unit * 0.96f;
        var frameH = unit * 1.12f;
        var frameRect = new UIBox2(doorCx - frameW * 0.5f, cy - frameH * 0.5f, doorCx + frameW * 0.5f, cy + frameH * 0.5f);

        // Airlock outer frame shadow + frame
        handle.DrawRect(UIBox2.FromDimensions(frameRect.TopLeft + new Vector2(3f * s, 4f * s), frameRect.Size), DropShadow);
        handle.DrawRect(frameRect, ScreenBg);
        handle.DrawRect(frameRect, WireDim, filled: false);

        var openFrac = phase < 0.48f ? 0f : phase < 0.72f ? (phase - 0.48f) / 0.24f : 1f;
        var emagBurst = phase >= 0.34f && phase < 0.48f;
        var isBreached = phase >= 0.48f;

        // Sliding airlock leaves (clamped inside frameRect)
        var slide = openFrac * (frameW * 0.34f);
        var leftLeafR = MathF.Max(frameRect.Left + 4f * s, doorCx - slide);
        var rightLeafL = MathF.Min(frameRect.Right - 4f * s, doorCx + slide);

        var leftLeaf = new UIBox2(frameRect.Left + 3f * s, frameRect.Top + 4f * s, leftLeafR, frameRect.Bottom - 4f * s);
        var rightLeaf = new UIBox2(rightLeafL, frameRect.Top + 4f * s, frameRect.Right - 3f * s, frameRect.Bottom - 4f * s);

        handle.DrawRect(leftLeaf, FillMid);
        handle.DrawRect(leftLeaf, isBreached ? Cyan.WithAlpha(0.75f) : WireDim, filled: false);
        handle.DrawRect(rightLeaf, FillMid);
        handle.DrawRect(rightLeaf, isBreached ? Cyan.WithAlpha(0.75f) : WireDim, filled: false);

        // Bolt indicator bars top & bottom of frame
        var boltCol = isBreached ? Emerald : Crimson;
        handle.DrawRect(new UIBox2(doorCx - 12f * s, frameRect.Top + 2f * s, doorCx + 12f * s, frameRect.Top + 5f * s), boltCol);

        // Upper-right COMMS / R&D / SEC terminal node + orthogonal data bus
        var termX = ClampX(cx + unit * 0.88f, l + 24f * s, r - 24f * s);
        var termY = cy - unit * 0.24f;
        var termW = unit * 0.66f;
        var termH = unit * 0.46f;
        var termRect = new UIBox2(termX - termW * 0.5f, termY - termH * 0.5f, termX + termW * 0.5f, termY + termH * 0.5f);

        var busStart = new Vector2(doorCx, cy + unit * 0.26f);
        var busElbow = new Vector2(termX, busStart.Y);
        var busEnd = new Vector2(termX, termRect.Bottom);
        handle.DrawLine(busStart, busElbow, Cyan.WithAlpha(0.50f));
        handle.DrawLine(busElbow, busEnd, Cyan.WithAlpha(0.50f));

        handle.DrawRect(UIBox2.FromDimensions(termRect.TopLeft + new Vector2(3f * s, 4f * s), termRect.Size), DropShadow);
        handle.DrawRect(termRect, FillDark);
        handle.DrawRect(termRect, isBreached ? Cyan : Amber.WithAlpha(0.80f), filled: false);

        var uploadFrac = Math.Clamp(phase / 0.72f, 0f, 1f);
        var barL = termRect.Left + 5f * s;
        var barR = termRect.Right - 5f * s;
        handle.DrawRect(new UIBox2(barL, termRect.Bottom - 8f * s, barR, termRect.Bottom - 4f * s), FillMid);
        handle.DrawRect(new UIBox2(barL, termRect.Bottom - 8f * s, barL + (barR - barL) * uploadFrac, termRect.Bottom - 4f * s),
            isBreached ? Emerald : Cyan);

        var termLblScale = 0.62f * s;
        var td = handle.GetDimensions(font, Prt4TermTag, termLblScale);
        var tScale = td.X > termW - 6f * s ? termLblScale * ((termW - 6f * s) / td.X) : termLblScale;
        handle.DrawString(font, new Vector2(termRect.Left + 4f * s, termRect.Top + 5f * s), Prt4TermTag, tScale, TextDim);

        // 5 cryptographic packets streaming into reader & terminal bus
        for (var k = 0; k < 5; k++)
        {
            var p = (_globalTime * 1.1f + k / 5f) % 1f;
            var pt = p < 0.5f
                ? Vector2.Lerp(busStart, busElbow, p * 2f)
                : Vector2.Lerp(busElbow, busEnd, (p - 0.5f) * 2f);
            handle.DrawCircle(pt, 2.2f * s, Cyan);
        }

        // Emag radial spark burst at door access reader
        var readerPos = new Vector2(doorCx, cy);
        handle.DrawCircle(readerPos, 4f * s, isBreached ? Cyan : emagBurst ? Amber : Crimson);
        if (emagBurst)
        {
            var bf = (phase - 0.34f) / 0.14f;
            var sr = unit * 0.34f * bf;
            for (var k = 0; k < 8; k++)
            {
                var ang = k * (MathF.Tau / 8f) + _globalTime * 3f;
                handle.DrawLine(
                    readerPos,
                    ClampPt(new Vector2(readerPos.X + MathF.Cos(ang) * sr, readerPos.Y + MathF.Sin(ang) * sr), l, t, r, b),
                    k % 2 == 0 ? CoreWhite : Cyan);
            }
        }

        var boltStr = isBreached ? Prt4OpenTag : Prt4LockTag;
        handle.DrawString(font, new Vector2(frameRect.Left, MathF.Min(b - 12f * s, frameRect.Bottom + 4f * s)),
            boltStr, 0.68f * s, boltCol);

        return phase;
    }

    /// <summary>
    /// PRT-05: EMP Strike — chest coil inside R=6t range ring + 5 orbiting electronic targets
    /// (Camera, APC, Headset/Radio, Battery Cell, Suit Sensor); charge arc -> double wavefront -> X disruption.
    /// </summary>
    private float DrawPrt5EmpDischarge(
        DrawingHandleScreen handle,
        Font font,
        float s,
        float cx,
        float cy,
        float unit,
        float l,
        float t,
        float r,
        float b)
    {
        const float cycle = 2.8f;
        var phase = (_animTime % cycle) / cycle;

        var rangeR = unit * 0.94f;
        var center = new Vector2(cx, cy);

        // Calibrated R=6t perimeter ring
        DrawRing(handle, center, rangeR, 32, Amber.WithAlpha(0.32f), l, t, r, b);
        handle.DrawString(font, ClampPt(new Vector2(cx + rangeR * 0.72f, cy - rangeR * 0.85f), l, t, r - 24f * s, b - 12f * s),
            Prt5RangeTag, 0.68f * s, TextDim);

        // Central chest coil hexagon + counter-rotating rings
        var coilR = unit * 0.21f;
        DrawHexPip(handle, center, coilR, Amber, l, t, r, b);
        handle.DrawCircle(center, coilR * 0.45f, phase < 0.25f ? CoreWhite : Amber);

        // Charge arc (0..0.25) and EMP double wavefront (0.25..0.64)
        var waveR = 0f;
        if (phase < 0.25f)
        {
            var cf = phase / 0.25f;
            DrawArc(handle, center, coilR + 6f * s, -MathF.PI * 0.5f, -MathF.PI * 0.5f + MathF.Tau * cf,
                24, CoreWhite, l, t, r, b);
        }
        else if (phase < 0.64f)
        {
            var wf = (phase - 0.25f) / 0.39f;
            waveR = rangeR * wf;
            var alpha = (1f - wf) * 0.95f;
            DrawRing(handle, center, waveR, 32, Amber.WithAlpha(alpha), l, t, r, b);
            if (wf > 0.16f)
                DrawRing(handle, center, rangeR * (wf - 0.16f), 32, CoreWhite.WithAlpha(alpha * 0.75f), l, t, r, b);

            // 6 radial jittered EMP field arcs
            for (var k = 0; k < 6; k++)
            {
                var ang = k * (MathF.Tau / 6f) + _globalTime * 1.4f;
                var dir = new Vector2(MathF.Cos(ang), MathF.Sin(ang));
                var perp = new Vector2(-dir.Y, dir.X);
                for (var j = 0; j < 8; j++)
                {
                    var rf = (j / 7f) * waveR;
                    var jit = MathF.Sin(j * 5.2f + k + _globalTime * 34f) * 4f * s * (1f - wf);
                    _arcBuf[j] = ClampPt(center + dir * rf + perp * jit, l, t, r, b);
                }

                handle.DrawPrimitives(DrawPrimitiveTopology.LineStrip, new ReadOnlySpan<Vector2>(_arcBuf, 0, 8),
                    Amber.WithAlpha(alpha * 0.70f));
            }
        }

        // 5 orbiting electronic target nodes (Camera, APC, Radio, Battery, Sensor)
        var orbitR = unit * 0.68f;
        for (var i = 0; i < 5; i++)
        {
            var ang = -MathF.PI * 0.5f + i * (MathF.Tau / 5f) + _globalTime * 0.18f;
            var pos = ClampPt(new Vector2(cx + MathF.Cos(ang) * orbitR, cy + MathF.Sin(ang) * orbitR),
                l + 10f * s, t + 10f * s, r - 10f * s, b - 10f * s);
            _targetPos[i] = pos;

            var hit = phase >= 0.25f && (phase >= 0.64f || waveR >= orbitR * 0.92f);
            var col = hit ? Crimson : Cyan;
            var nr = 7.5f * s;

            handle.DrawRect(new UIBox2(pos.X - nr, pos.Y - nr, pos.X + nr, pos.Y + nr), FillDark);
            handle.DrawRect(new UIBox2(pos.X - nr, pos.Y - nr, pos.X + nr, pos.Y + nr), col, filled: false);

            // Distinct mini-glyph per target type
            switch (i)
            {
                case 0: // Camera dome
                    handle.DrawCircle(pos, 3.2f * s, col, filled: false);
                    handle.DrawCircle(pos, 1.3f * s, col);
                    break;
                case 1: // APC box
                    handle.DrawLine(new Vector2(pos.X - 3f * s, pos.Y - 3f * s), new Vector2(pos.X + 3f * s, pos.Y + 3f * s), col);
                    handle.DrawLine(new Vector2(pos.X - 3f * s, pos.Y + 2f * s), new Vector2(pos.X + 3f * s, pos.Y + 2f * s), col);
                    break;
                case 2: // Headset / Radio
                    DrawArc(handle, pos, 4.2f * s, -MathF.PI * 0.8f, -MathF.PI * 0.2f, 8, col, l, t, r, b);
                    handle.DrawCircle(new Vector2(pos.X, pos.Y + 2f * s), 1.8f * s, col);
                    break;
                case 3: // Battery cell
                    handle.DrawRect(new UIBox2(pos.X - 2.5f * s, pos.Y - 4f * s, pos.X + 2.5f * s, pos.Y + 4f * s), col);
                    break;
                default: // Suit sensor cross
                    handle.DrawLine(new Vector2(pos.X - 4f * s, pos.Y), new Vector2(pos.X + 4f * s, pos.Y), col);
                    handle.DrawLine(new Vector2(pos.X, pos.Y - 4f * s), new Vector2(pos.X, pos.Y + 4f * s), col);
                    break;
            }

            if (hit)
            {
                handle.DrawLine(center, _targetPos[i], Crimson.WithAlpha(0.26f));
                handle.DrawLine(new Vector2(pos.X - nr - 2f * s, pos.Y - nr - 2f * s),
                    new Vector2(pos.X + nr + 2f * s, pos.Y + nr + 2f * s), Crimson);
                handle.DrawLine(new Vector2(pos.X + nr + 2f * s, pos.Y - nr - 2f * s),
                    new Vector2(pos.X - nr - 2f * s, pos.Y + nr + 2f * s), Crimson);
            }
            else
            {
                handle.DrawLine(center, _targetPos[i], Amber.WithAlpha(0.14f));
            }
        }

        return phase;
    }

    /// <summary>
    /// PRT-06: Spider Charge — wall/window bulkhead grid inside R=10t perimeter, octagonal Spider Charge
    /// clamping onto seam (5s stick), accelerating 10s fuse countdown arc, and 12-point demolition blast (360).
    /// </summary>
    private float DrawPrt6SpiderCharge(
        DrawingHandleScreen handle,
        Font font,
        float s,
        float cx,
        float cy,
        float unit,
        float l,
        float t,
        float r,
        float b)
    {
        const float cycle = 3.4f;
        var phase = (_animTime % cycle) / cycle;
        var center = new Vector2(cx, cy);
        var zoneR = unit * 0.94f;

        // Structural bulkhead grid behind charge
        var wallW = unit * 1.40f;
        var wallH = unit * 1.05f;
        var wallRect = new UIBox2(cx - wallW * 0.5f, cy - wallH * 0.5f, cx + wallW * 0.5f, cy + wallH * 0.5f);
        handle.DrawRect(wallRect, FillDark.WithAlpha(0.70f));
        handle.DrawRect(wallRect, WireDim.WithAlpha(0.55f), filled: false);
        for (var gx = 1; gx < 4; gx++)
        {
            var x = wallRect.Left + wallW * (gx / 4f);
            handle.DrawLine(new Vector2(x, wallRect.Top), new Vector2(x, wallRect.Bottom), WireDim.WithAlpha(0.35f));
        }

        for (var gy = 1; gy < 3; gy++)
        {
            var y = wallRect.Top + wallH * (gy / 3f);
            handle.DrawLine(new Vector2(wallRect.Left, y), new Vector2(wallRect.Right, y), WireDim.WithAlpha(0.35f));
        }

        // R=10t target-zone dashed ring
        for (var k = 0; k < 16; k++)
        {
            var a0 = k * (MathF.Tau / 16f);
            var a1 = a0 + 0.22f;
            handle.DrawLine(
                ClampPt(new Vector2(cx + MathF.Cos(a0) * zoneR, cy + MathF.Sin(a0) * zoneR), l, t, r, b),
                ClampPt(new Vector2(cx + MathF.Cos(a1) * zoneR, cy + MathF.Sin(a1) * zoneR), l, t, r, b),
                Crimson.WithAlpha(0.36f));
        }

        handle.DrawString(font, ClampPt(new Vector2(cx + zoneR * 0.55f, cy - zoneR * 0.92f), l, t, r - 48f * s, b - 12f * s),
            Prt6RangeTag, 0.68f * s, TextDim);

        if (phase < 0.64f)
        {
            // Octagonal Spider Charge body + 4 clamping anchor claws
            var bodyR = unit * 0.22f;
            for (var i = 0; i < 8; i++)
            {
                var ang = i * (MathF.Tau / 8f) + MathF.PI / 8f;
                _polyBuf[i] = ClampPt(new Vector2(cx + MathF.Cos(ang) * bodyR, cy + MathF.Sin(ang) * bodyR), l, t, r, b);
            }

            DrawShadowedPoly(handle, 8, FillMid, Crimson, 2.5f * s);

            var clampFrac = phase < 0.20f ? phase / 0.20f : 1f;
            var clawDist = bodyR + unit * (0.18f - 0.08f * clampFrac);
            for (var c = 0; c < 4; c++)
            {
                var ang = MathF.PI * 0.25f + c * (MathF.PI * 0.5f);
                var p0 = new Vector2(cx + MathF.Cos(ang) * bodyR, cy + MathF.Sin(ang) * bodyR);
                var p1 = new Vector2(cx + MathF.Cos(ang) * clawDist, cy + MathF.Sin(ang) * clawDist);
                handle.DrawLine(ClampPt(p0, l, t, r, b), ClampPt(p1, l, t, r, b),
                    phase < 0.20f ? Amber : Crimson);
                handle.DrawCircle(ClampPt(p1, l, t, r, b), 2.2f * s, Amber);
            }

            // Fuse countdown arc & accelerating strobe
            if (phase >= 0.20f)
            {
                var fuseRem = 1f - (phase - 0.20f) / 0.44f;
                DrawArc(handle, center, bodyR + 7f * s, -MathF.PI * 0.5f,
                    -MathF.PI * 0.5f + MathF.Tau * fuseRem, 24, Amber, l, t, r, b);

                var strobe = 0.5f + 0.5f * MathF.Sin(_animTime * (12f + (1f - fuseRem) * 28f));
                handle.DrawCircle(center, 4.5f * s, Color.InterpolateBetween(Amber, Crimson, strobe));
                DrawRing(handle, center, bodyR + 12f * s + strobe * 10f * s, 20,
                    Crimson.WithAlpha(0.55f * strobe), l, t, r, b);
            }
        }
        else
        {
            // 12-point jagged demolition blast + radial fracture lines + vacuum shockwave
            var bf = (phase - 0.64f) / 0.36f;
            var blastGrow = bf < 0.35f ? bf / 0.35f : 1f;
            var fade = bf < 0.35f ? 1f : MathF.Max(0f, 1f - (bf - 0.35f) / 0.65f);
            var outerR = unit * (0.28f + 0.64f * blastGrow);
            var innerR = outerR * 0.46f;

            for (var i = 0; i < 24; i++)
            {
                var ang = i * (MathF.Tau / 24f);
                var rad = (i & 1) == 0 ? outerR : innerR;
                _blastBuf[i] = ClampPt(new Vector2(cx + MathF.Cos(ang) * rad, cy + MathF.Sin(ang) * rad), l, t, r, b);
            }
            _blastBuf[24] = _blastBuf[0];

            handle.DrawPrimitives(DrawPrimitiveTopology.LineStrip, _blastBuf,
                Color.InterpolateBetween(Amber, Crimson, bf).WithAlpha(fade));

            // Structural fracture rays + vacuum ring
            for (var f = 0; f < 6; f++)
            {
                var ang = f * (MathF.Tau / 6f) + 0.2f;
                handle.DrawLine(
                    center,
                    ClampPt(new Vector2(cx + MathF.Cos(ang) * zoneR * blastGrow, cy + MathF.Sin(ang) * zoneR * blastGrow), l, t, r, b),
                    CoreWhite.WithAlpha(fade * 0.70f));
            }

            DrawRing(handle, center, zoneR * MathF.Min(1f, bf * 1.35f), 28,
                CoreWhite.WithAlpha(fade * 0.80f), l, t, r, b);
        }

        return phase;
    }

    private void DrawKatanaGlyph(
        DrawingHandleScreen handle,
        float cx,
        float cy,
        float len,
        Color color,
        float alpha,
        float l,
        float t,
        float r,
        float b)
    {
        var half = len * 0.5f;
        var pTip = ClampPt(new Vector2(cx + half, cy - half * 0.45f), l, t, r, b);
        var pSpine = ClampPt(new Vector2(cx - half * 0.32f, cy + half * 0.14f), l, t, r, b);
        var pEdge = ClampPt(new Vector2(cx - half * 0.25f, cy + half * 0.26f), l, t, r, b);
        var pTipBack = ClampPt(new Vector2(cx + half * 0.85f, cy - half * 0.48f), l, t, r, b);
        var pHilt = ClampPt(new Vector2(cx - half, cy + half * 0.48f), l, t, r, b);

        _ghostKatana[0] = pTipBack;
        _ghostKatana[1] = pTip;
        _ghostKatana[2] = pEdge;
        _ghostKatana[3] = pSpine;
        _ghostKatana[4] = pTipBack;

        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleFan, new ReadOnlySpan<Vector2>(_ghostKatana, 0, 4),
            color.WithAlpha(alpha * 0.45f));
        handle.DrawPrimitives(DrawPrimitiveTopology.LineStrip, new ReadOnlySpan<Vector2>(_ghostKatana, 0, 5),
            color.WithAlpha(alpha));
        handle.DrawLine(pSpine, pHilt, Amber.WithAlpha(alpha));
        handle.DrawLine(
            ClampPt(new Vector2(pSpine.X - 3f, pSpine.Y - 4f), l, t, r, b),
            ClampPt(new Vector2(pSpine.X + 3f, pSpine.Y + 4f), l, t, r, b),
            CoreWhite.WithAlpha(alpha));
    }

    private void DrawHexPip(DrawingHandleScreen handle, Vector2 center, float radius, Color color, float l, float t, float r, float b)
    {
        for (var i = 0; i < 6; i++)
        {
            var ang = i * (MathF.Tau / 6f);
            var pt = ClampPt(new Vector2(center.X + MathF.Cos(ang) * radius, center.Y + MathF.Sin(ang) * radius), l, t, r, b);
            _polyBuf[i] = pt;
            _outlineBuf[i] = pt;
        }
        _outlineBuf[6] = _outlineBuf[0];

        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleFan, new ReadOnlySpan<Vector2>(_polyBuf, 0, 6), color.WithAlpha(0.25f));
        handle.DrawPrimitives(DrawPrimitiveTopology.LineStrip, new ReadOnlySpan<Vector2>(_outlineBuf, 0, 7), color);
    }

    private void DrawShadowedPoly(DrawingHandleScreen handle, int count, Color fill, Color border, float shadowOff)
    {
        var off = new Vector2(shadowOff * 0.8f, shadowOff);
        for (var i = 0; i < count; i++)
        {
            _shadowBuf[i] = _polyBuf[i] + off;
            _outlineBuf[i] = _polyBuf[i];
        }
        _outlineBuf[count] = _polyBuf[0];

        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleFan, new ReadOnlySpan<Vector2>(_shadowBuf, 0, count), DropShadow.WithAlpha(0.9f));
        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleFan, new ReadOnlySpan<Vector2>(_polyBuf, 0, count), fill);
        handle.DrawPrimitives(DrawPrimitiveTopology.LineStrip, new ReadOnlySpan<Vector2>(_outlineBuf, 0, count + 1), border);
    }

    private void DrawRing(DrawingHandleScreen handle, Vector2 center, float radius, int segments, Color color, float l, float t, float r, float b)
    {
        var count = Math.Clamp(segments, 8, 32);
        for (var i = 0; i <= count; i++)
        {
            var ang = (i / (float) count) * MathF.Tau;
            _ringBuf[i] = ClampPt(new Vector2(center.X + MathF.Cos(ang) * radius, center.Y + MathF.Sin(ang) * radius), l, t, r, b);
        }

        handle.DrawPrimitives(DrawPrimitiveTopology.LineStrip, new ReadOnlySpan<Vector2>(_ringBuf, 0, count + 1), color);
    }

    private void DrawArc(
        DrawingHandleScreen handle,
        Vector2 center,
        float radius,
        float startRad,
        float endRad,
        int segments,
        Color color,
        float l,
        float t,
        float r,
        float b)
    {
        var count = Math.Clamp(segments, 4, 32);
        for (var i = 0; i <= count; i++)
        {
            var ang = startRad + (endRad - startRad) * (i / (float) count);
            _ringBuf[i] = ClampPt(new Vector2(center.X + MathF.Cos(ang) * radius, center.Y + MathF.Sin(ang) * radius), l, t, r, b);
        }

        handle.DrawPrimitives(DrawPrimitiveTopology.LineStrip, new ReadOnlySpan<Vector2>(_ringBuf, 0, count + 1), color);
    }

    private void DrawCornerBrackets(
        DrawingHandleScreen handle,
        float s,
        Vector2 size,
        float safeL,
        float safeT,
        float safeR,
        float safeB)
    {
        var expand = _hoverWeight * 2.5f * s;
        var bl = ClampX(safeL - expand, 2f * s, size.X - 4f * s);
        var bt = ClampX(safeT - expand, 2f * s, size.Y - 4f * s);
        var br = ClampX(safeR + expand, 4f * s, size.X - 2f * s);
        var bb = ClampX(safeB + expand, 4f * s, size.Y - 2f * s);
        var bLen = 10f * s;

        var bracketCol = Color.InterpolateBetween(BracketDim, _accentCurrent, 0.25f + 0.70f * _hoverWeight);
        var shOff = new Vector2(2f * s, 3f * s);

        // Shadow pass
        DrawBracketLines(handle, bl + shOff.X, bt + shOff.Y, br + shOff.X, bb + shOff.Y, bLen, DropShadow.WithAlpha(0.8f));
        // Highlight pass
        DrawBracketLines(handle, bl, bt, br, bb, bLen, bracketCol);

        if (_hoverWeight > 0.02f)
            handle.DrawRect(new UIBox2(bl, bt, br, bb), _accentCurrent.WithAlpha(0.24f * _hoverWeight), filled: false);
    }

    private static void DrawBracketLines(DrawingHandleScreen handle, float l, float t, float r, float b, float len, Color col)
    {
        handle.DrawLine(new Vector2(l, t), new Vector2(l + len, t), col);
        handle.DrawLine(new Vector2(l, t), new Vector2(l, t + len), col);
        handle.DrawLine(new Vector2(r, t), new Vector2(r - len, t), col);
        handle.DrawLine(new Vector2(r, t), new Vector2(r, t + len), col);
        handle.DrawLine(new Vector2(l, b), new Vector2(l + len, b), col);
        handle.DrawLine(new Vector2(l, b), new Vector2(l, b - len), col);
        handle.DrawLine(new Vector2(r, b), new Vector2(r - len, b), col);
        handle.DrawLine(new Vector2(r, b), new Vector2(r, b - len), col);
    }

    private Font GetDrawFont()
    {
        if (TryGetStyleProperty<Font>("font", out var font))
            return font;

        return UserInterfaceManager.ThemeDefaults.DefaultFont;
    }

    private static float ClampX(float x, float min, float max)
    {
        return Math.Clamp(x, min, max);
    }

    private static Vector2 ClampPt(Vector2 pt, float l, float t, float r, float b)
    {
        return new Vector2(Math.Clamp(pt.X, l, r), Math.Clamp(pt.Y, t, b));
    }
}
