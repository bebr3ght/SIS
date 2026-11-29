using System.Numerics;
using Content.Client.Ninja.Systems;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Shared.Maths;
using Robust.Shared.Timing;

namespace Content.Client.Ninja.UI.Controls;

/// <summary>
/// Procedural vector exo-suit schematic (SUIT SCHEMATIC) for Module [02].
/// Renders a layered cyber-ninja chassis (helmet/neurolink, chest reactor &amp; phase cloak,
/// hacking gauntlets, dorsal katana mount) with #010403 drop shadows, subtle coordinate grid,
/// corner L-brackets, vertical scan contour, 4 live-colored leader-line status plaques, and
/// hover visual highlight ONLY (no hover popup, zero Draw/FrameUpdate heap allocations).
/// </summary>
public sealed class NinjaSuitSchematic : Control
{
    public const int NodeCount = 4;
    private const float ColorLerpRate = 10f;
    private const float HoverLerpRate = 12f;

    private static readonly Color BgGridMinor = Color.FromHex("#0A251B");
    private static readonly Color BgGridMajor = Color.FromHex("#113B2B");
    private static readonly Color BracketColor = Color.FromHex("#1F4737");
    private static readonly Color ShadowColor = Color.FromHex("#010403");
    private static readonly Color ArmorFill = Color.FromHex("#04150F");
    private static readonly Color ArmorPlate = Color.FromHex("#08241A");
    private static readonly Color ArmorWire = Color.FromHex("#245240");
    private static readonly Color CloakBaseFill = Color.FromHex("#051912");
    private static readonly Color BadgeBg = Color.FromHex("#040C09");
    private static readonly Color TitleTextColor = Color.FromHex("#D8F3E5");
    private static readonly Color CoreWhite = Color.FromHex("#E8FFF4");

    private static readonly Color OkColor = Color.FromHex("#4ADE80");
    private static readonly Color WarnColor = Color.FromHex("#FBBF24");
    private static readonly Color CritColor = Color.FromHex("#F87171");
    private static readonly Color NoneColor = Color.FromHex("#6B7280");

    // Pre-allocated polygon vertex buffers (zero Draw() allocations)
    private readonly Vector2[] _helmetBuf = new Vector2[6];
    private readonly Vector2[] _visorBuf = new Vector2[4];
    private readonly Vector2[] _torsoBuf = new Vector2[6];
    private readonly Vector2[] _waistBuf = new Vector2[4];
    private readonly Vector2[] _pauldronLeftBuf = new Vector2[4];
    private readonly Vector2[] _pauldronRightBuf = new Vector2[4];
    private readonly Vector2[] _cloakLeftBuf = new Vector2[4];
    private readonly Vector2[] _cloakRightBuf = new Vector2[4];
    private readonly Vector2[] _reactorBuf = new Vector2[6];
    private readonly Vector2[] _upperArmLeftBuf = new Vector2[4];
    private readonly Vector2[] _forearmLeftBuf = new Vector2[4];
    private readonly Vector2[] _upperArmRightBuf = new Vector2[4];
    private readonly Vector2[] _forearmRightBuf = new Vector2[4];
    private readonly Vector2[] _thighLeftBuf = new Vector2[4];
    private readonly Vector2[] _shinLeftBuf = new Vector2[4];
    private readonly Vector2[] _thighRightBuf = new Vector2[4];
    private readonly Vector2[] _shinRightBuf = new Vector2[4];
    private readonly Vector2[] _scabbardBuf = new Vector2[4];
    private readonly Vector2[] _bladeHiltBuf = new Vector2[4];
    private readonly Vector2[] _tsubaBuf = new Vector2[4];
    private readonly Vector2[] _shadowBuf = new Vector2[8];
    private readonly Vector2[] _outlineBuf = new Vector2[9];

    // Pre-allocated per-node layout & state arrays
    private readonly Vector2[] _partAnchors = new Vector2[NodeCount];
    private readonly UIBox2[] _partHitBoxes = new UIBox2[NodeCount];
    private readonly UIBox2[] _badgeRects = new UIBox2[NodeCount];
    private readonly Vector2[] _badgeAttach = new Vector2[NodeCount];
    private readonly Vector2[] _elbows = new Vector2[NodeCount];
    private readonly Color[] _nodeColors = new Color[NodeCount];
    private readonly Color[] _nodeTargetColors = new Color[NodeCount];
    private readonly float[] _hoverWeights = new float[NodeCount];
    private readonly string[] _nodeTitles = new string[NodeCount];
    private readonly char[][] _statusBufs = new char[NodeCount][];
    private readonly int[] _statusLens = new int[NodeCount];

    // Cached localized strings (zero Draw/SetTelemetry allocations)
    private string _suitOkText = string.Empty;
    private string _lockPrefix = string.Empty;
    private string _lockSuffix = string.Empty;
    private string _noCellText = string.Empty;
    private string _cloakOnText = string.Empty;
    private string _cloakOffText = string.Empty;
    private string _glovesLinkText = string.Empty;
    private string _glovesOffText = string.Empty;
    private string _glovesNoneText = string.Empty;
    private string _katanaBoundText = string.Empty;
    private string _katanaOutText = string.Empty;
    private string _katanaNoneText = string.Empty;

    // Live ECS state & quantized change detection
    private bool _hasInitial;
    private bool _suitValid;
    private bool _suitDisabled;
    private int _disableTenths = -1;
    private bool _hasBattery;
    private float _chargePercent;
    private int _pctInt = -1;
    private bool _cloakActive;
    private GlovesLinkState _glovesState = (GlovesLinkState) 255;
    private KatanaLinkState _katanaState = (KatanaLinkState) 255;

    // Layout & hover state
    private Vector2 _figCenter;
    private float _figH;
    private float _figU;
    private UIBox2 _suitBounds;
    private Vector2 _mousePos;
    private bool _mouseInside;
    private bool _needsHoverUpdate;
    private int _hoveredNode = -1;
    private float _time;

    public int HoveredNode => _hoveredNode;
    public UIBox2 GetBadgeRect(int index) => _badgeRects[index];
    public Vector2 GetPartAnchor(int index) => _partAnchors[index];

    public NinjaSuitSchematic()
    {
        HorizontalExpand = true;
        VerticalExpand = true;
        RectClipContent = true;
        MouseFilter = MouseFilterMode.Pass;
        DefaultCursorShape = CursorShape.Arrow;
        AddStyleClass("NinjaUiSuitSchematic");

        for (var i = 0; i < NodeCount; i++)
        {
            _statusBufs[i] = new char[36];
            _nodeColors[i] = NoneColor;
            _nodeTargetColors[i] = NoneColor;
        }

        CacheLocalizedStrings();
        ApplyMissingDefaults();

        OnMouseEntered += _ =>
        {
            _mouseInside = true;
            _needsHoverUpdate = true;
        };
        OnMouseExited += _ =>
        {
            _mouseInside = false;
            _hoveredNode = -1;
            _needsHoverUpdate = false;
        };
    }

    public void SetTelemetry(
        bool suitValid,
        bool suitDisabled,
        float disableRemainingSeconds,
        bool hasBattery,
        float chargePercent,
        bool cloakActive,
        GlovesLinkState glovesState,
        KatanaLinkState katanaState)
    {
        var pctClamped = float.IsFinite(chargePercent) ? Math.Clamp(chargePercent, 0f, 100f) : 0f;
        var pctInt = hasBattery ? (int) MathF.Round(pctClamped) : -1;
        var disableTenths = suitDisabled
            ? Math.Max(0, (int) MathF.Ceiling(MathF.Max(0f, disableRemainingSeconds) * 10f))
            : -1;

        var initial = !_hasInitial;
        _hasInitial = true;

        var suitChanged = initial || suitValid != _suitValid || suitDisabled != _suitDisabled || disableTenths != _disableTenths;
        var reactorChanged = initial || suitValid != _suitValid || suitDisabled != _suitDisabled ||
                             hasBattery != _hasBattery || pctInt != _pctInt || cloakActive != _cloakActive;
        var glovesChanged = initial || suitValid != _suitValid || suitDisabled != _suitDisabled || glovesState != _glovesState;
        var katanaChanged = initial || suitValid != _suitValid || suitDisabled != _suitDisabled || katanaState != _katanaState;

        _suitValid = suitValid;
        _suitDisabled = suitDisabled;
        _disableTenths = disableTenths;
        _hasBattery = hasBattery;
        _chargePercent = pctClamped;
        _pctInt = pctInt;
        _cloakActive = cloakActive;
        _glovesState = glovesState;
        _katanaState = katanaState;

        if (suitChanged)
        {
            _nodeTargetColors[0] = !suitValid ? NoneColor : suitDisabled ? CritColor : OkColor;
            if (initial)
                _nodeColors[0] = _nodeTargetColors[0];
            FormatVisorStatus(suitValid, suitDisabled, disableTenths);
        }

        if (reactorChanged)
        {
            _nodeTargetColors[1] = !suitValid || !hasBattery
                ? NoneColor
                : suitDisabled || pctInt < 20
                    ? CritColor
                    : cloakActive
                        ? OkColor
                        : WarnColor;
            if (initial)
                _nodeColors[1] = _nodeTargetColors[1];
            FormatReactorStatus(suitValid, hasBattery, cloakActive, pctInt);
        }

        if (glovesChanged)
        {
            _nodeTargetColors[2] = !suitValid
                ? NoneColor
                : suitDisabled
                    ? CritColor
                    : glovesState switch
                    {
                        GlovesLinkState.Link => OkColor,
                        GlovesLinkState.Off => WarnColor,
                        _ => NoneColor,
                    };
            if (initial)
                _nodeColors[2] = _nodeTargetColors[2];
            WriteCachedStatus(2, !suitValid
                ? _glovesNoneText
                : glovesState switch
                {
                    GlovesLinkState.Link => _glovesLinkText,
                    GlovesLinkState.Off => _glovesOffText,
                    _ => _glovesNoneText,
                });
        }

        if (katanaChanged)
        {
            _nodeTargetColors[3] = !suitValid
                ? NoneColor
                : suitDisabled
                    ? CritColor
                    : katanaState switch
                    {
                        KatanaLinkState.Bound => OkColor,
                        KatanaLinkState.OutOfPvs => WarnColor,
                        _ => NoneColor,
                    };
            if (initial)
                _nodeColors[3] = _nodeTargetColors[3];
            WriteCachedStatus(3, !suitValid
                ? _katanaNoneText
                : katanaState switch
                {
                    KatanaLinkState.Bound => _katanaBoundText,
                    KatanaLinkState.OutOfPvs => _katanaOutText,
                    _ => _katanaNoneText,
                });
        }
    }

    public void UpdateHover()
    {
        if (!_mouseInside)
        {
            _hoveredNode = -1;
            return;
        }

        var size = PixelSize;
        if (size.X < 40f || size.Y < 40f)
        {
            _hoveredNode = -1;
            return;
        }

        var s = UIScale;
        ComputeLayout(size, s);

        var hit = -1;
        for (var i = 0; i < NodeCount; i++)
        {
            if (_badgeRects[i].Contains(_mousePos) || _partHitBoxes[i].Contains(_mousePos))
            {
                hit = i;
                break;
            }
        }

        if (hit < 0)
        {
            var maxDistSq = MathF.Pow(18f * s, 2f);
            for (var i = 0; i < NodeCount; i++)
            {
                var dSq = Vector2.DistanceSquared(_mousePos, _partAnchors[i]);
                if (dSq <= maxDistSq)
                {
                    hit = i;
                    break;
                }
            }
        }

        _hoveredNode = hit;
    }

    protected override void MouseMove(GUIMouseMoveEventArgs args)
    {
        base.MouseMove(args);
        _mousePos = args.RelativePixelPosition;
        _mouseInside = true;
        _needsHoverUpdate = true;
        UpdateHover();
    }

    protected override void Resized()
    {
        base.Resized();
        if (_mouseInside)
            _needsHoverUpdate = true;
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        var dt = (float) args.DeltaSeconds;
        if (dt <= 0f)
            return;

        _time += dt;

        if (_needsHoverUpdate)
        {
            _needsHoverUpdate = false;
            UpdateHover();
        }

        var colT = MathF.Min(1f, dt * ColorLerpRate);
        var hovT = MathF.Min(1f, dt * HoverLerpRate);

        for (var i = 0; i < NodeCount; i++)
        {
            _nodeColors[i] = Color.InterpolateBetween(_nodeColors[i], _nodeTargetColors[i], colT);
            var targetHov = i == _hoveredNode ? 1f : 0f;
            _hoverWeights[i] += (targetHov - _hoverWeights[i]) * hovT;
        }
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var size = PixelSize;
        if (size.X < 80f || size.Y < 80f)
            return;

        var s = UIScale;
        var font = GetDrawFont();
        var shadowOff = new Vector2(3f * s, 4f * s);

        ComputeLayout(size, s);
        BuildSuitGeometry(s);

        // 1. Subtle coordinate grid & corner L-brackets
        DrawBackgroundGrid(handle, size, s);

        // 2. Central cyber-ninja exo-suit silhouette + +(3,4)*s #010403 drop shadows
        DrawExoSuit(handle, s, shadowOff);

        // 3. Targeting Leader Lines, 2-line plaques, and hover visual highlight only
        DrawCallouts(handle, font, s, shadowOff);
    }

    public void ComputeLayout(Vector2 size, float s)
    {
        var edgePad = 8f * s;
        var availW = MathF.Max(100f, size.X - edgePad * 2f);
        var availH = MathF.Max(100f, size.Y - edgePad * 2f);

        var cx = size.X * 0.50f;
        var cy = size.Y * 0.51f;
        var figH = Math.Clamp(MathF.Min(availH * 0.88f, availW * 0.54f), 110f * s, 276f * s);
        var u = figH * 0.42f;

        _figCenter = new Vector2(cx, cy);
        _figH = figH;
        _figU = u;
        _suitBounds = new UIBox2(cx - u * 0.66f, cy - figH * 0.50f, cx + u * 0.66f, cy + figH * 0.50f);

        // 4 anatomy anchors on suit silhouette
        _partAnchors[0] = new Vector2(cx - u * 0.13f, cy - figH * 0.36f); // Helmet / Neurolink
        _partAnchors[1] = new Vector2(cx + u * 0.11f, cy - figH * 0.12f); // Chest Reactor & Phase Cloak
        _partAnchors[2] = new Vector2(cx - u * 0.44f, cy + figH * 0.08f); // Left Hacking Gauntlet
        _partAnchors[3] = new Vector2(cx + u * 0.28f, cy - figH * 0.31f); // Dorsal Katana Mount (hilt/scabbard)

        var hitHalf = 18f * s;
        for (var i = 0; i < NodeCount; i++)
        {
            var a = _partAnchors[i];
            _partHitBoxes[i] = new UIBox2(a.X - hitHalf, a.Y - hitHalf, a.X + hitHalf, a.Y + hitHalf);
        }

        // Compute flank width strictly outside suit arms/cloak so plaques never overlap figure
        var suitLeftEdge = cx - u * 0.56f;
        var suitRightEdge = cx + u * 0.56f;
        var leftSpace = MathF.Max(68f * s, suitLeftEdge - edgePad - 10f * s);
        var rightSpace = MathF.Max(68f * s, size.X - edgePad - suitRightEdge - 10f * s);
        var flankW = MathF.Min(leftSpace, rightSpace);

        var badgeW = Math.Clamp(flankW, 82f * s, 152f * s);
        var badgeH = Math.Clamp(figH * 0.165f, 28f * s, 38f * s);
        var minVertGap = 10f * s;

        // Top-left (0) & Bottom-left (2)
        var topYLeft = Math.Clamp(cy - figH * 0.40f, edgePad, cy - badgeH - minVertGap * 0.5f);
        var botYLeft = Math.Clamp(cy + figH * 0.12f, topYLeft + badgeH + minVertGap, size.Y - edgePad - badgeH);
        _badgeRects[0] = ClampRectToBounds(new Vector2(edgePad, topYLeft), badgeW, badgeH, size, edgePad);
        _badgeRects[2] = ClampRectToBounds(new Vector2(edgePad, botYLeft), badgeW, badgeH, size, edgePad);

        // Top-right (1) & Bottom-right (3)
        var rightX = size.X - edgePad - badgeW;
        var topYRight = Math.Clamp(cy - figH * 0.36f, edgePad, cy - badgeH - minVertGap * 0.5f);
        var botYRight = Math.Clamp(cy + figH * 0.12f, topYRight + badgeH + minVertGap, size.Y - edgePad - badgeH);
        _badgeRects[1] = ClampRectToBounds(new Vector2(rightX, topYRight), badgeW, badgeH, size, edgePad);
        _badgeRects[3] = ClampRectToBounds(new Vector2(rightX, botYRight), badgeW, badgeH, size, edgePad);

        // Compute leader line attachment points & 45° elbows
        for (var i = 0; i < NodeCount; i++)
        {
            var r = _badgeRects[i];
            var isLeft = i == 0 || i == 2;
            var attach = new Vector2(isLeft ? r.Right : r.Left, r.Center.Y);
            _badgeAttach[i] = attach;

            var anchor = _partAnchors[i];
            var dx = attach.X - anchor.X;
            var dy = attach.Y - anchor.Y;
            var diag = MathF.Min(MathF.Abs(dx) * 0.50f, MathF.Abs(dy));
            _elbows[i] = new Vector2(anchor.X + MathF.Sign(dx) * diag, attach.Y);
        }
    }

    private void BuildSuitGeometry(float s)
    {
        var cx = _figCenter.X;
        var cy = _figCenter.Y;
        var h = _figH;
        var u = _figU;

        // Dorsal katana scabbard & hilt (top-right behind shoulder -> lower-left hip)
        var scTop = new Vector2(cx + u * 0.23f, cy - h * 0.29f);
        var scBot = new Vector2(cx - u * 0.25f, cy + h * 0.22f);
        SetBeamQuad(_scabbardBuf, scTop, scBot, 3.2f * s);

        var hiltTip = new Vector2(cx + u * 0.35f, cy - h * 0.41f);
        SetBeamQuad(_bladeHiltBuf, scTop, hiltTip, 2.3f * s);

        var hiltDir = Vector2.Normalize(hiltTip - scTop);
        var hiltPerp = new Vector2(-hiltDir.Y, hiltDir.X);
        var tsubaC = scTop + hiltDir * (2.5f * s);
        SetBeamQuad(_tsubaBuf, tsubaC - hiltPerp * (5.5f * s), tsubaC + hiltPerp * (5.5f * s), 1.6f * s);

        // Phase cloak mantle drapes (left & right swept stealth wings)
        _cloakLeftBuf[0] = new Vector2(cx - u * 0.24f, cy - h * 0.23f);
        _cloakLeftBuf[1] = new Vector2(cx - u * 0.08f, cy - h * 0.21f);
        _cloakLeftBuf[2] = new Vector2(cx - u * 0.16f, cy + h * 0.24f);
        _cloakLeftBuf[3] = new Vector2(cx - u * 0.44f, cy + h * 0.19f);

        _cloakRightBuf[0] = new Vector2(cx + u * 0.08f, cy - h * 0.21f);
        _cloakRightBuf[1] = new Vector2(cx + u * 0.24f, cy - h * 0.23f);
        _cloakRightBuf[2] = new Vector2(cx + u * 0.44f, cy + h * 0.19f);
        _cloakRightBuf[3] = new Vector2(cx + u * 0.16f, cy + h * 0.24f);

        // Legs / armored greaves
        _thighLeftBuf[0] = new Vector2(cx - u * 0.19f, cy + h * 0.06f);
        _thighLeftBuf[1] = new Vector2(cx - u * 0.04f, cy + h * 0.06f);
        _thighLeftBuf[2] = new Vector2(cx - u * 0.07f, cy + h * 0.26f);
        _thighLeftBuf[3] = new Vector2(cx - u * 0.23f, cy + h * 0.25f);

        _shinLeftBuf[0] = new Vector2(cx - u * 0.22f, cy + h * 0.26f);
        _shinLeftBuf[1] = new Vector2(cx - u * 0.08f, cy + h * 0.26f);
        _shinLeftBuf[2] = new Vector2(cx - u * 0.10f, cy + h * 0.46f);
        _shinLeftBuf[3] = new Vector2(cx - u * 0.24f, cy + h * 0.46f);

        _thighRightBuf[0] = new Vector2(cx + u * 0.04f, cy + h * 0.06f);
        _thighRightBuf[1] = new Vector2(cx + u * 0.19f, cy + h * 0.06f);
        _thighRightBuf[2] = new Vector2(cx + u * 0.23f, cy + h * 0.25f);
        _thighRightBuf[3] = new Vector2(cx + u * 0.07f, cy + h * 0.26f);

        _shinRightBuf[0] = new Vector2(cx + u * 0.08f, cy + h * 0.26f);
        _shinRightBuf[1] = new Vector2(cx + u * 0.22f, cy + h * 0.26f);
        _shinRightBuf[2] = new Vector2(cx + u * 0.24f, cy + h * 0.46f);
        _shinRightBuf[3] = new Vector2(cx + u * 0.10f, cy + h * 0.46f);

        // Torso carapace (convex hexagon) + lower abdomen plate
        _torsoBuf[0] = new Vector2(cx - u * 0.12f, cy - h * 0.25f);
        _torsoBuf[1] = new Vector2(cx + u * 0.12f, cy - h * 0.25f);
        _torsoBuf[2] = new Vector2(cx + u * 0.27f, cy - h * 0.16f);
        _torsoBuf[3] = new Vector2(cx + u * 0.18f, cy - h * 0.02f);
        _torsoBuf[4] = new Vector2(cx - u * 0.18f, cy - h * 0.02f);
        _torsoBuf[5] = new Vector2(cx - u * 0.27f, cy - h * 0.16f);

        _waistBuf[0] = new Vector2(cx - u * 0.16f, cy - h * 0.01f);
        _waistBuf[1] = new Vector2(cx + u * 0.16f, cy - h * 0.01f);
        _waistBuf[2] = new Vector2(cx + u * 0.19f, cy + h * 0.07f);
        _waistBuf[3] = new Vector2(cx - u * 0.19f, cy + h * 0.07f);

        // Pauldrons
        _pauldronLeftBuf[0] = new Vector2(cx - u * 0.34f, cy - h * 0.21f);
        _pauldronLeftBuf[1] = new Vector2(cx - u * 0.21f, cy - h * 0.24f);
        _pauldronLeftBuf[2] = new Vector2(cx - u * 0.24f, cy - h * 0.13f);
        _pauldronLeftBuf[3] = new Vector2(cx - u * 0.37f, cy - h * 0.14f);

        _pauldronRightBuf[0] = new Vector2(cx + u * 0.21f, cy - h * 0.24f);
        _pauldronRightBuf[1] = new Vector2(cx + u * 0.34f, cy - h * 0.21f);
        _pauldronRightBuf[2] = new Vector2(cx + u * 0.37f, cy - h * 0.14f);
        _pauldronRightBuf[3] = new Vector2(cx + u * 0.24f, cy - h * 0.13f);

        // Chest hexagonal reactor core
        var rx = cx;
        var ry = cy - h * 0.13f;
        var rr = u * 0.125f;
        for (var i = 0; i < 6; i++)
        {
            var ang = -MathF.PI * 0.5f + i * (MathF.PI / 3f);
            _reactorBuf[i] = new Vector2(rx + MathF.Cos(ang) * rr, ry + MathF.Sin(ang) * rr);
        }

        // Arms & hacking gauntlets
        _upperArmLeftBuf[0] = new Vector2(cx - u * 0.35f, cy - h * 0.14f);
        _upperArmLeftBuf[1] = new Vector2(cx - u * 0.25f, cy - h * 0.13f);
        _upperArmLeftBuf[2] = new Vector2(cx - u * 0.32f, cy - h * 0.01f);
        _upperArmLeftBuf[3] = new Vector2(cx - u * 0.42f, cy - h * 0.02f);

        _forearmLeftBuf[0] = new Vector2(cx - u * 0.43f, cy - h * 0.01f);
        _forearmLeftBuf[1] = new Vector2(cx - u * 0.32f, cy + h * 0.00f);
        _forearmLeftBuf[2] = new Vector2(cx - u * 0.40f, cy + h * 0.14f);
        _forearmLeftBuf[3] = new Vector2(cx - u * 0.50f, cy + h * 0.12f);

        _upperArmRightBuf[0] = new Vector2(cx + u * 0.25f, cy - h * 0.13f);
        _upperArmRightBuf[1] = new Vector2(cx + u * 0.35f, cy - h * 0.14f);
        _upperArmRightBuf[2] = new Vector2(cx + u * 0.42f, cy - h * 0.02f);
        _upperArmRightBuf[3] = new Vector2(cx + u * 0.32f, cy - h * 0.01f);

        _forearmRightBuf[0] = new Vector2(cx + u * 0.32f, cy + h * 0.00f);
        _forearmRightBuf[1] = new Vector2(cx + u * 0.43f, cy - h * 0.01f);
        _forearmRightBuf[2] = new Vector2(cx + u * 0.50f, cy + h * 0.12f);
        _forearmRightBuf[3] = new Vector2(cx + u * 0.40f, cy + h * 0.14f);

        // Helmet & slanted T-visor
        _helmetBuf[0] = new Vector2(cx - u * 0.10f, cy - h * 0.45f);
        _helmetBuf[1] = new Vector2(cx + u * 0.10f, cy - h * 0.45f);
        _helmetBuf[2] = new Vector2(cx + u * 0.16f, cy - h * 0.36f);
        _helmetBuf[3] = new Vector2(cx + u * 0.11f, cy - h * 0.27f);
        _helmetBuf[4] = new Vector2(cx - u * 0.11f, cy - h * 0.27f);
        _helmetBuf[5] = new Vector2(cx - u * 0.16f, cy - h * 0.36f);

        _visorBuf[0] = new Vector2(cx - u * 0.125f, cy - h * 0.375f);
        _visorBuf[1] = new Vector2(cx + u * 0.125f, cy - h * 0.375f);
        _visorBuf[2] = new Vector2(cx + u * 0.090f, cy - h * 0.338f);
        _visorBuf[3] = new Vector2(cx - u * 0.090f, cy - h * 0.338f);
    }

    private void DrawBackgroundGrid(DrawingHandleScreen handle, Vector2 size, float s)
    {
        var step = 24f * s;
        var cols = (int) (size.X / step);
        var rows = (int) (size.Y / step);

        for (var c = 1; c <= cols; c++)
        {
            var x = c * step;
            var col = (c % 4 == 0 ? BgGridMajor : BgGridMinor).WithAlpha(c % 4 == 0 ? 0.52f : 0.32f);
            handle.DrawLine(new Vector2(x, 0f), new Vector2(x, size.Y), col);
        }

        for (var r = 1; r <= rows; r++)
        {
            var y = r * step;
            var col = (r % 4 == 0 ? BgGridMajor : BgGridMinor).WithAlpha(r % 4 == 0 ? 0.52f : 0.32f);
            handle.DrawLine(new Vector2(0f, y), new Vector2(size.X, y), col);
        }

        // Center axis crosshair behind exo-suit
        var cx = _figCenter.X;
        var cy = _figCenter.Y;
        handle.DrawLine(new Vector2(cx, 6f * s), new Vector2(cx, size.Y - 6f * s), BgGridMajor.WithAlpha(0.38f));
        handle.DrawLine(new Vector2(6f * s, cy), new Vector2(size.X - 6f * s, cy), BgGridMajor.WithAlpha(0.28f));

        // Subtle telemetry rings behind chest reactor
        var ringCenter = new Vector2(cx, cy - _figH * 0.13f);
        handle.DrawCircle(ringCenter, _figU * 0.54f, BgGridMajor.WithAlpha(0.35f), filled: false);
        handle.DrawCircle(ringCenter, _figU * 0.78f, BgGridMinor.WithAlpha(0.35f), filled: false);

        // Corner L-brackets
        var inset = 4f * s;
        var len = 11f * s;
        var bCol = BracketColor.WithAlpha(0.85f);
        handle.DrawLine(new Vector2(inset, inset), new Vector2(inset + len, inset), bCol);
        handle.DrawLine(new Vector2(inset, inset), new Vector2(inset, inset + len), bCol);
        handle.DrawLine(new Vector2(size.X - inset, inset), new Vector2(size.X - inset - len, inset), bCol);
        handle.DrawLine(new Vector2(size.X - inset, inset), new Vector2(size.X - inset, inset + len), bCol);
        handle.DrawLine(new Vector2(inset, size.Y - inset), new Vector2(inset + len, size.Y - inset), bCol);
        handle.DrawLine(new Vector2(inset, size.Y - inset), new Vector2(inset, size.Y - inset - len), bCol);
        handle.DrawLine(new Vector2(size.X - inset, size.Y - inset), new Vector2(size.X - inset - len, size.Y - inset), bCol);
        handle.DrawLine(new Vector2(size.X - inset, size.Y - inset), new Vector2(size.X - inset, size.Y - inset - len), bCol);
    }

    private void DrawExoSuit(DrawingHandleScreen handle, float s, Vector2 shadowOff)
    {
        var visorCol = _nodeColors[0];
        var reactorCol = _nodeColors[1];
        var gloveCol = _nodeColors[2];
        var katanaCol = _nodeColors[3];

        // 1. Dorsal katana mount behind shoulders & torso
        var katanaOutline = Color.InterpolateBetween(ArmorWire, katanaCol, _katanaState != KatanaLinkState.None ? 0.85f : 0.35f);
        DrawPolygonWithShadow(handle, _scabbardBuf, 4, shadowOff, ArmorFill, katanaOutline);
        DrawPolygonWithShadow(handle, _bladeHiltBuf, 4, shadowOff, ArmorPlate, katanaCol.WithAlpha(0.88f));
        DrawPolygonWithShadow(handle, _tsubaBuf, 4, shadowOff, katanaCol.WithAlpha(0.55f), katanaCol);

        // 2. Phase cloak mantle drapes (animated phase shimmer when CloakActive)
        var cloakShimmer = _cloakActive ? 0.16f + 0.09f * MathF.Sin(_time * 4.2f) : 0.06f;
        var cloakFill = Color.InterpolateBetween(CloakBaseFill, reactorCol, cloakShimmer);
        var cloakRim = Color.InterpolateBetween(ArmorWire, reactorCol, _cloakActive ? 0.72f : 0.32f);
        DrawPolygonWithShadow(handle, _cloakLeftBuf, 4, shadowOff, cloakFill, cloakRim);
        DrawPolygonWithShadow(handle, _cloakRightBuf, 4, shadowOff, cloakFill, cloakRim);

        // 3. Legs & boots
        DrawPolygonWithShadow(handle, _thighLeftBuf, 4, shadowOff, ArmorFill, ArmorWire);
        DrawPolygonWithShadow(handle, _shinLeftBuf, 4, shadowOff, ArmorPlate, ArmorWire);
        DrawPolygonWithShadow(handle, _thighRightBuf, 4, shadowOff, ArmorFill, ArmorWire);
        DrawPolygonWithShadow(handle, _shinRightBuf, 4, shadowOff, ArmorPlate, ArmorWire);

        // 4. Torso carapace, waist & pauldrons
        DrawPolygonWithShadow(handle, _waistBuf, 4, shadowOff, ArmorFill, ArmorWire);
        DrawPolygonWithShadow(handle, _torsoBuf, 6, shadowOff, ArmorPlate, Color.InterpolateBetween(ArmorWire, reactorCol, 0.25f));
        DrawPolygonWithShadow(handle, _pauldronLeftBuf, 4, shadowOff, ArmorPlate, ArmorWire);
        DrawPolygonWithShadow(handle, _pauldronRightBuf, 4, shadowOff, ArmorPlate, ArmorWire);

        // Internal chest cyber-weave seam lines
        var cx = _figCenter.X;
        var cy = _figCenter.Y;
        var h = _figH;
        var u = _figU;
        var seamCol = ArmorWire.WithAlpha(0.75f);
        handle.DrawLine(new Vector2(cx - u * 0.22f, cy - h * 0.16f), new Vector2(cx - u * 0.11f, cy - h * 0.13f), seamCol);
        handle.DrawLine(new Vector2(cx + u * 0.22f, cy - h * 0.16f), new Vector2(cx + u * 0.11f, cy - h * 0.13f), seamCol);
        handle.DrawLine(new Vector2(cx, cy - h * 0.06f), new Vector2(cx, cy + h * 0.06f), seamCol);

        // 5. Chest hexagonal reactor core
        var reactorPulse = 0.65f + 0.35f * MathF.Sin(_time * (_cloakActive ? 5.0f : 2.5f));
        var reactorCenter = new Vector2(cx, cy - h * 0.13f);
        handle.DrawCircle(reactorCenter, u * 0.17f, reactorCol.WithAlpha(0.14f * reactorPulse));
        DrawPolygon(handle, _reactorBuf, 6, ArmorFill, reactorCol);
        handle.DrawCircle(reactorCenter, u * 0.055f, reactorCol.WithAlpha(0.85f * reactorPulse));
        if (_hasBattery && !_suitDisabled)
            handle.DrawCircle(reactorCenter, u * 0.025f, CoreWhite);

        // 6. Articulated arms & hacking gauntlets
        var gloveRim = Color.InterpolateBetween(ArmorWire, gloveCol, _glovesState != GlovesLinkState.None ? 0.85f : 0.35f);
        DrawPolygonWithShadow(handle, _upperArmLeftBuf, 4, shadowOff, ArmorFill, ArmorWire);
        DrawPolygonWithShadow(handle, _forearmLeftBuf, 4, shadowOff, ArmorPlate, gloveRim);
        DrawPolygonWithShadow(handle, _upperArmRightBuf, 4, shadowOff, ArmorFill, ArmorWire);
        DrawPolygonWithShadow(handle, _forearmRightBuf, 4, shadowOff, ArmorPlate, gloveRim);

        // Wrist/palm hacking emitters on both gauntlets
        var leftPalm = new Vector2(cx - u * 0.44f, cy + h * 0.08f);
        var rightPalm = new Vector2(cx + u * 0.44f, cy + h * 0.08f);
        handle.DrawCircle(leftPalm, 3.4f * s, gloveCol.WithAlpha(0.28f));
        handle.DrawCircle(leftPalm, 1.8f * s, gloveCol);
        handle.DrawCircle(rightPalm, 3.4f * s, gloveCol.WithAlpha(0.28f));
        handle.DrawCircle(rightPalm, 1.8f * s, gloveCol);

        // 7. Cybernetic helmet & T-visor slit
        DrawPolygonWithShadow(handle, _helmetBuf, 6, shadowOff, ArmorPlate, Color.InterpolateBetween(ArmorWire, visorCol, 0.45f));
        DrawPolygon(handle, _visorBuf, 4, visorCol.WithAlpha(_suitDisabled ? 0.55f : 0.85f), CoreWhite.WithAlpha(0.65f));
    }

    private void DrawScanContour(DrawingHandleScreen handle, float s)
    {
        var scanFrac = (_time * 0.28f) % 1f;
        var scanY = _suitBounds.Top + scanFrac * _suitBounds.Height;
        var left = _suitBounds.Left;
        var right = _suitBounds.Right;
        var w = MathF.Max(1f, right - left);

        var scanCol = _suitDisabled ? CritColor : OkColor;
        handle.DrawRect(UIBox2.FromDimensions(new Vector2(left, scanY - 12f * s), new Vector2(w, 12f * s)), scanCol.WithAlpha(0.04f));
        handle.DrawRect(UIBox2.FromDimensions(new Vector2(left, scanY - 4f * s), new Vector2(w, 4f * s)), scanCol.WithAlpha(0.09f));
        handle.DrawLine(new Vector2(left, scanY), new Vector2(right, scanY), scanCol.WithAlpha(0.45f));

        var pip = 4f * s;
        handle.DrawLine(new Vector2(left - pip, scanY), new Vector2(left, scanY), scanCol.WithAlpha(0.75f));
        handle.DrawLine(new Vector2(right, scanY), new Vector2(right + pip, scanY), scanCol.WithAlpha(0.75f));
    }

    private void DrawCallouts(DrawingHandleScreen handle, Font font, float s, Vector2 shadowOff)
    {
        var shCol = ShadowColor.WithAlpha(0.84f);
        var padX = 6f * s;
        var padY = 3.5f * s;
        var stripW = 2.5f * s;

        for (var i = 0; i < NodeCount; i++)
        {
            var anchor = _partAnchors[i];
            var elbow = _elbows[i];
            var attach = _badgeAttach[i];
            var rect = _badgeRects[i];
            var hov = _hoverWeights[i];
            var baseCol = _nodeColors[i];
            var lineCol = Color.InterpolateBetween(baseCol, CoreWhite, hov * 0.42f);

            // Leader line drop shadow (+(3,4)*s, #010403)
            handle.DrawLine(anchor + shadowOff, elbow + shadowOff, shCol);
            handle.DrawLine(elbow + shadowOff, attach + shadowOff, shCol);

            // Leader line & anchor reticle
            handle.DrawLine(anchor, elbow, lineCol.WithAlpha(0.78f + 0.22f * hov));
            handle.DrawLine(elbow, attach, lineCol.WithAlpha(0.78f + 0.22f * hov));
            handle.DrawCircle(anchor, 2.6f * s, lineCol);
            handle.DrawCircle(anchor, (5.2f + 2.5f * hov) * s, lineCol.WithAlpha(0.55f + 0.40f * hov), filled: false);

            // Plaque drop shadow (+(3,4)*s, #010403)
            var shadowRect = UIBox2.FromDimensions(rect.TopLeft + shadowOff, rect.Size);
            handle.DrawRect(shadowRect, shCol);

            // Plaque dark glass, colored border, inner accent strip & status LED
            handle.DrawRect(rect, BadgeBg.WithAlpha(0.92f + 0.05f * hov));
            handle.DrawRect(rect, lineCol.WithAlpha(0.68f + 0.32f * hov), filled: false);

            var isLeft = i == 0 || i == 2;
            var stripRect = isLeft
                ? UIBox2.FromDimensions(new Vector2(rect.Right - stripW, rect.Top), new Vector2(stripW, rect.Height))
                : UIBox2.FromDimensions(rect.TopLeft, new Vector2(stripW, rect.Height));
            handle.DrawRect(stripRect, lineCol);

            var ledX = isLeft ? rect.Left + padX + 2.5f * s : rect.Left + stripW + padX + 2.5f * s;
            var ledY = rect.Top + padY + 4.5f * s;
            handle.DrawCircle(new Vector2(ledX, ledY), 2.3f * s, lineCol);

            // Auto-fitted 2-line localized text using zero-alloc GetDimensions
            var textLeft = ledX + 5.5f * s;
            var maxTextW = MathF.Max(20f, (isLeft ? rect.Right - stripW : rect.Right) - padX * 0.8f - textLeft);

            var title = _nodeTitles[i];
            var baseScale = 0.78f * s;
            var titleDim = handle.GetDimensions(font, title, baseScale);
            var s1 = titleDim.X > maxTextW ? baseScale * (maxTextW / titleDim.X) : baseScale;
            var line1Y = rect.Top + padY;
            handle.DrawString(font, new Vector2(textLeft, line1Y), title, s1, TitleTextColor);

            var statusSpan = new ReadOnlySpan<char>(_statusBufs[i], 0, _statusLens[i]);
            var statusDim = handle.GetDimensions(font, statusSpan, baseScale);
            var s2 = statusDim.X > maxTextW ? baseScale * (maxTextW / statusDim.X) : baseScale;
            var line2Y = rect.Top + rect.Height * 0.52f;
            handle.DrawString(font, new Vector2(textLeft, line2Y), statusSpan, s2, lineCol);

            // Hover visual highlight ONLY: split 4-corner brackets around plaque + anchor glow
            if (hov > 0.02f)
            {
                handle.DrawCircle(anchor, (8.5f + 2.5f * hov) * s, lineCol.WithAlpha(0.32f * hov), filled: false);

                var pad = (3.5f - hov * 1.5f) * s;
                var bLen = 6f * s;
                var hCol = lineCol.WithAlpha(0.92f * hov);
                var l = rect.Left - pad;
                var r = rect.Right + pad;
                var t = rect.Top - pad;
                var b = rect.Bottom + pad;

                handle.DrawLine(new Vector2(l, t), new Vector2(l + bLen, t), hCol);
                handle.DrawLine(new Vector2(l, t), new Vector2(l, t + bLen), hCol);
                handle.DrawLine(new Vector2(r, t), new Vector2(r - bLen, t), hCol);
                handle.DrawLine(new Vector2(r, t), new Vector2(r, t + bLen), hCol);
                handle.DrawLine(new Vector2(l, b), new Vector2(l + bLen, b), hCol);
                handle.DrawLine(new Vector2(l, b), new Vector2(l, b - bLen), hCol);
                handle.DrawLine(new Vector2(r, b), new Vector2(r - bLen, b), hCol);
                handle.DrawLine(new Vector2(r, b), new Vector2(r, b - bLen), hCol);
            }
        }
    }

    private void DrawPolygonWithShadow(
        DrawingHandleScreen handle,
        Vector2[] pts,
        int count,
        Vector2 shadowOff,
        Color fillCol,
        Color outlineCol)
    {
        for (var i = 0; i < count; i++)
            _shadowBuf[i] = pts[i] + shadowOff;

        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleFan, new ReadOnlySpan<Vector2>(_shadowBuf, 0, count), ShadowColor.WithAlpha(0.82f));
        DrawPolygon(handle, pts, count, fillCol, outlineCol);
    }

    private void DrawPolygon(
        DrawingHandleScreen handle,
        Vector2[] pts,
        int count,
        Color fillCol,
        Color outlineCol)
    {
        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleFan, new ReadOnlySpan<Vector2>(pts, 0, count), fillCol);

        for (var i = 0; i < count; i++)
            _outlineBuf[i] = pts[i];
        _outlineBuf[count] = pts[0];

        handle.DrawPrimitives(DrawPrimitiveTopology.LineStrip, new ReadOnlySpan<Vector2>(_outlineBuf, 0, count + 1), outlineCol);
    }

    private static void SetBeamQuad(Vector2[] buf, Vector2 a, Vector2 b, float halfWidth)
    {
        var delta = b - a;
        var len = delta.Length();
        if (len <= 0.001f)
            return;

        var perp = new Vector2(-delta.Y, delta.X) / len * halfWidth;
        buf[0] = a + perp;
        buf[1] = b + perp;
        buf[2] = b - perp;
        buf[3] = a - perp;
    }

    private static UIBox2 ClampRectToBounds(Vector2 pos, float w, float h, Vector2 size, float edgePad)
    {
        var maxX = MathF.Max(edgePad, size.X - edgePad - w);
        var maxY = MathF.Max(edgePad, size.Y - edgePad - h);
        var cx = Math.Clamp(pos.X, edgePad, maxX);
        var cy = Math.Clamp(pos.Y, edgePad, maxY);
        return UIBox2.FromDimensions(new Vector2(cx, cy), new Vector2(w, h));
    }

    private Font GetDrawFont()
    {
        if (TryGetStyleProperty<Font>("font", out var font))
            return font;

        return UserInterfaceManager.ThemeDefaults.DefaultFont;
    }

    private void CacheLocalizedStrings()
    {
        _nodeTitles[0] = Loc.GetString("ninja-ui-schem-visor");
        _nodeTitles[1] = Loc.GetString("ninja-ui-schem-reactor");
        _nodeTitles[2] = Loc.GetString("ninja-ui-schem-gloves");
        _nodeTitles[3] = Loc.GetString("ninja-ui-schem-katana");

        _suitOkText = Loc.GetString("ninja-ui-link-suit-ok");
        var lockTemplate = Loc.GetString("ninja-ui-link-suit-disabled", ("sec", "\0"));
        var splitIdx = lockTemplate.IndexOf('\0');
        if (splitIdx >= 0)
        {
            _lockPrefix = lockTemplate[..splitIdx];
            _lockSuffix = lockTemplate[(splitIdx + 1)..];
        }
        else
        {
            _lockPrefix = lockTemplate;
            _lockSuffix = string.Empty;
        }

        _noCellText = Loc.GetString("ninja-ui-schem-no-cell");
        _cloakOnText = Loc.GetString("ninja-ui-tel-cloak-on");
        _cloakOffText = Loc.GetString("ninja-ui-tel-cloak-off");

        _glovesLinkText = Loc.GetString("ninja-ui-link-gloves-link");
        _glovesOffText = Loc.GetString("ninja-ui-link-gloves-off");
        _glovesNoneText = Loc.GetString("ninja-ui-link-gloves-none");

        _katanaBoundText = Loc.GetString("ninja-ui-link-katana-bound");
        _katanaOutText = Loc.GetString("ninja-ui-link-katana-out");
        _katanaNoneText = Loc.GetString("ninja-ui-link-katana-none");
    }

    private void ApplyMissingDefaults()
    {
        WriteCachedStatus(0, "---");
        WriteCachedStatus(1, _noCellText);
        WriteCachedStatus(2, _glovesNoneText);
        WriteCachedStatus(3, _katanaNoneText);
    }

    private void WriteCachedStatus(int nodeIdx, string src)
    {
        var dst = _statusBufs[nodeIdx];
        var len = Math.Min(src.Length, dst.Length);
        for (var i = 0; i < len; i++)
            dst[i] = src[i];
        _statusLens[nodeIdx] = len;
    }

    private void FormatVisorStatus(bool suitValid, bool suitDisabled, int disableTenths)
    {
        if (!suitValid)
        {
            WriteCachedStatus(0, "---");
            return;
        }

        if (!suitDisabled)
        {
            WriteCachedStatus(0, _suitOkText);
            return;
        }

        var dst = _statusBufs[0];
        var pos = 0;
        var pLen = Math.Min(_lockPrefix.Length, dst.Length - 8);
        for (var i = 0; i < pLen; i++)
            dst[pos++] = _lockPrefix[i];

        var whole = disableTenths / 10;
        var frac = disableTenths % 10;
        if (whole.TryFormat(dst.AsSpan(pos, dst.Length - pos), out var written))
            pos += written;

        if (pos + 2 < dst.Length)
        {
            dst[pos++] = '.';
            dst[pos++] = (char) ('0' + frac);
        }

        var sLen = Math.Min(_lockSuffix.Length, dst.Length - pos);
        for (var i = 0; i < sLen; i++)
            dst[pos++] = _lockSuffix[i];

        _statusLens[0] = pos;
    }

    private void FormatReactorStatus(bool suitValid, bool hasBattery, bool cloakActive, int pctInt)
    {
        if (!suitValid || !hasBattery)
        {
            WriteCachedStatus(1, _noCellText);
            return;
        }

        var dst = _statusBufs[1];
        var cloakText = cloakActive ? _cloakOnText : _cloakOffText;
        var pos = 0;
        var cLen = Math.Min(cloakText.Length, dst.Length - 8);
        for (var i = 0; i < cLen; i++)
            dst[pos++] = cloakText[i];

        if (pos + 3 < dst.Length)
        {
            dst[pos++] = ' ';
            dst[pos++] = '·';
            dst[pos++] = ' ';
        }

        if (pctInt.TryFormat(dst.AsSpan(pos, dst.Length - pos), out var written))
            pos += written;

        if (pos < dst.Length)
            dst[pos++] = '%';

        _statusLens[1] = pos;
    }
}
