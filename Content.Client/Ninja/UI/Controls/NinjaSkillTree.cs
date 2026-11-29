using System.Numerics;
using Content.Client.Ninja.Systems;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Maths;
using Robust.Shared.Timing;

namespace Content.Client.Ninja.UI.Controls;

/// <summary>
/// Retro-CRT asymmetric constellation circuit web for Module [01] (SS14 x STOLAS aesthetic).
/// Renders 15 chamfered IC-chip nodes across 3 organic sectors linked by 45-degree PCB data buses,
/// cross-tier constellation filaments (visually encoding 1-per-tier lockout), animated signal pulses,
/// and a single floating tactical readout tag for the hovered or selected chip.
/// Zero hover tooltips; zero Draw/FrameUpdate heap allocations.
/// </summary>
public sealed class NinjaSkillTree : ContainerButton
{
    public const int TierCount = 5;
    public const int PathCount = 3;
    public const int TotalNodes = TierCount * PathCount;

    private const float AccentLerpSeconds = 0.18f;
    private const float SignalCycleSpeed = 0.55f;

    private static readonly string[] Numerals = { "I", "II", "III", "IV", "V" };
    private static readonly string[] CountLabels = { "0 / 5", "1 / 5", "2 / 5", "3 / 5", "4 / 5", "5 / 5" };

    // 15 unique verified VerbIcons textures (zero duplicates)
    private static readonly string[] NodeIcons =
    {
        // Tier I: SmokeScreen, Johyo, EnergyShurikens
        "bubbles", "anchor", "smite",
        // Tier II: Invisibility, HealingCocktail, AdrenalineBoost
        "human-head-mask", "drop", "zap",
        // Tier III: EnergyClones, EmergencyTeleport, EmpBurst
        "group", "eject", "signal",
        // Tier IV: Chameleon, ElectroCaltrops, EnergyNet
        "outfit", "spill", "buckle",
        // Tier V: SpiritForm, SecondChance, CreepingWidow
        "human-head-eyes", "rejuvenate", "burn",
    };

    private static readonly Vector2 HubNorm = new(0.48f, 0.50f);

    // Normalized constellation positions (tier * 3 + path), min pairwise spacing >= 60.7px at 980x620
    private static readonly Vector2[] NodeNormPos =
    {
        // Tier I
        new(0.36f, 0.36f), new(0.66f, 0.45f), new(0.31f, 0.59f),
        // Tier II
        new(0.52f, 0.27f), new(0.79f, 0.34f), new(0.17f, 0.46f),
        // Tier III
        new(0.32f, 0.20f), new(0.84f, 0.55f), new(0.18f, 0.72f),
        // Tier IV
        new(0.56f, 0.14f), new(0.68f, 0.68f), new(0.40f, 0.78f),
        // Tier V
        new(0.76f, 0.12f), new(0.84f, 0.80f), new(0.22f, 0.88f),
    };

    // Design-doc verified CRT schematic palette
    private static readonly Color BgColor = Color.FromHex("#040A08");
    private static readonly Color ShadowColor = Color.FromHex("#010403");
    private static readonly Color GridMinorColor = Color.FromHex("#0D241C");
    private static readonly Color GridMajorColor = Color.FromHex("#133429");
    private static readonly Color BorderDim = Color.FromHex("#22332C");
    private static readonly Color FilamentDim = Color.FromHex("#24463A");
    private static readonly Color BusIdleColor = Color.FromHex("#2D5748");
    private static readonly Color HubFill = Color.FromHex("#071611");
    private static readonly Color AvailFill = Color.FromHex("#0A1D16");
    private static readonly Color LockedFill = Color.FromHex("#060D0B");
    private static readonly Color LockedRim = Color.FromHex("#24352F");
    private static readonly Color FutureFill = Color.FromHex("#0B1613");
    private static readonly Color FutureRim = Color.FromHex("#3D5A4F");
    private static readonly Color FutureIcon = Color.FromHex("#7CA393");
    private static readonly Color AmberColor = Color.FromHex("#E89B2D");
    private static readonly Color TextPrimary = Color.FromHex("#D8F3E5");
    private static readonly Color TextDim = Color.FromHex("#79A38F");
    private static readonly Color CoreWhite = Color.FromHex("#E8FFF4");
    private static readonly Color TagBgColor = Color.FromHex("#030806");

    private static readonly Color[] PathAccents =
    {
        NinjaStancePalette.GhostAccent,
        NinjaStancePalette.SerpentAccent,
        NinjaStancePalette.SteelAccent,
    };

    private readonly string[] _shortNames = new string[TotalNodes];
    private readonly string[] _pillLabels = new string[TotalNodes];
    private readonly string[] _pathNames = { "GHOST", "SERPENT", "STEEL" };
    private readonly bool[] _implementedFlags = new bool[TotalNodes];
    private readonly byte[] _installedTierModules = new byte[TierCount];
    private readonly Texture?[] _nodeIcons = new Texture?[TotalNodes];
    private readonly Vector2[] _nodePos = new Vector2[TotalNodes];

    // Pre-allocated geometry buffers (zero Draw() heap allocations)
    private readonly Vector2[] _chamferFillBuf = new Vector2[8];
    private readonly Vector2[] _chamferOutlineBuf = new Vector2[9];
    private readonly Vector2[] _quadBuf = new Vector2[4];

    private Vector2 _hubCenter;
    private float _hubHalf = 26f;
    private float _chipHalf = 18f;
    private Vector2 _lastLayoutSize;
    private float _lastLayoutScale = -1f;

    private int _selectedTier;
    private NinjaStance _selectedPath = NinjaStance.Ghost;
    private int _hoverNode = -1;
    private bool _hoverHub;
    private bool _mouseInside;
    private bool _needsHoverUpdate;
    private Vector2 _mousePixel;

    private float _time;
    private Color _accentStart = NinjaStancePalette.GhostAccent;
    private Color _accentCurrent = NinjaStancePalette.GhostAccent;
    private Color _accentTarget = NinjaStancePalette.GhostAccent;
    private float _accentElapsed = AccentLerpSeconds;

    /// <summary>
    /// Fired when user clicks a module chip or cycles active doctrine on the central hub.
    /// Args: (tier [0..4], path, moduleId [1..15], pathChanged).
    /// </summary>
    public event Action<int, NinjaStance, byte, bool>? OnNodeSelected;

    public int SelectedTier => _selectedTier;
    public NinjaStance SelectedPath => _selectedPath;
    public int SelectedNodeIndex => _selectedTier * PathCount + (int) _selectedPath;

    public NinjaSkillTree()
    {
        DefaultCursorShape = CursorShape.Arrow;
        AddStyleClass("NinjaUiSkillTree");
        RectClipContent = true;

        OnPressed += OnPressedInternal;
        OnMouseEntered += _ =>
        {
            _mouseInside = true;
            _needsHoverUpdate = true;
        };
        OnMouseExited += _ =>
        {
            _mouseInside = false;
            _hoverNode = -1;
            _hoverHub = false;
            _needsHoverUpdate = false;
        };
    }

    public void Configure(string[] shortNames, string[] pathNames, bool[] implementedFlags)
    {
        for (var i = 0; i < TotalNodes; i++)
        {
            var shortName = i < shortNames.Length ? shortNames[i] : string.Empty;
            _shortNames[i] = shortName;
            _implementedFlags[i] = i < implementedFlags.Length && implementedFlags[i];

            var tier = i / PathCount;
            _pillLabels[i] = string.IsNullOrEmpty(shortName)
                ? Numerals[tier]
                : $"{Numerals[tier]} // {shortName}";
        }

        for (var p = 0; p < PathCount; p++)
        {
            if (p < pathNames.Length && !string.IsNullOrEmpty(pathNames[p]))
                _pathNames[p] = pathNames[p];
        }

        LoadIcons();
    }

    public void SetModulesState(byte[] tierModules)
    {
        for (var t = 0; t < TierCount; t++)
            _installedTierModules[t] = t < tierModules.Length ? tierModules[t] : (byte) 0;
    }

    public void SelectNode(int tier, NinjaStance path, bool notify = true)
    {
        var clampedTier = Math.Clamp(tier, 0, TierCount - 1);
        var pathChanged = _selectedPath != path;

        _selectedTier = clampedTier;
        _selectedPath = path;

        if (pathChanged)
        {
            _accentStart = _accentCurrent;
            _accentTarget = PathAccents[(int) path];
            _accentElapsed = 0f;
        }

        if (notify)
        {
            var moduleId = (byte) (clampedTier * PathCount + (int) path + 1);
            OnNodeSelected?.Invoke(clampedTier, path, moduleId, pathChanged);
        }
    }

    public void CyclePath()
    {
        var next = (NinjaStance) (((int) _selectedPath + 1) % PathCount);
        SelectNode(_selectedTier, next, notify: true);
    }

    /// <summary>Headless-safe hub center position for layout tests without Draw().</summary>
    public Vector2 GetHubCenter()
    {
        EnsureLayout(GetEffectiveLayoutSize());
        return _hubCenter;
    }

    /// <summary>Headless-safe chip position (0..14) for layout tests without Draw().</summary>
    public Vector2 GetNodePosition(int index)
    {
        if (index < 0 || index >= TotalNodes)
            return Vector2.Zero;

        EnsureLayout(GetEffectiveLayoutSize());
        return _nodePos[index];
    }

    private Vector2 GetEffectiveLayoutSize()
    {
        var size = PixelSize;
        if (size.X >= 120f && size.Y >= 120f)
            return size;

        var fallback = Size * MathF.Max(0.5f, UIScale);
        return fallback.X >= 120f && fallback.Y >= 120f
            ? fallback
            : new Vector2(520f, 520f);
    }

    private void LoadIcons()
    {
        for (var i = 0; i < TotalNodes && i < NodeIcons.Length; i++)
            _nodeIcons[i] ??= NinjaTipIcon.LoadIcon(NodeIcons[i]);
    }

    protected override void MouseMove(GUIMouseMoveEventArgs args)
    {
        base.MouseMove(args);
        _mousePixel = args.RelativePixelPosition;
        _needsHoverUpdate = true;
    }

    protected override void Resized()
    {
        base.Resized();
        _lastLayoutScale = -1f;
        _needsHoverUpdate = true;
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        var dt = (float) args.DeltaSeconds;
        if (dt <= 0f)
            return;

        _time += dt;

        if (_accentElapsed < AccentLerpSeconds)
        {
            _accentElapsed = MathF.Min(AccentLerpSeconds, _accentElapsed + dt);
            var t = _accentElapsed / AccentLerpSeconds;
            var smooth = t * t * (3f - 2f * t);
            _accentCurrent = Color.InterpolateBetween(_accentStart, _accentTarget, smooth);
        }

        if (_needsHoverUpdate)
        {
            UpdateHover();
            _needsHoverUpdate = false;
        }
    }

    private void OnPressedInternal(BaseButton.ButtonEventArgs args)
    {
        var pos = args.Event.RelativePixelPosition;
        EnsureLayout(GetEffectiveLayoutSize());

        var hitNode = HitNode(pos);
        if (hitNode >= 0)
        {
            var tier = hitNode / PathCount;
            var path = (NinjaStance) (hitNode % PathCount);
            SelectNode(tier, path, notify: true);
            return;
        }

        if ((pos - _hubCenter).Length() <= _hubHalf * 1.15f)
            CyclePath();
    }

    private void UpdateHover()
    {
        if (!_mouseInside)
        {
            _hoverNode = -1;
            _hoverHub = false;
            DefaultCursorShape = CursorShape.Arrow;
            return;
        }

        EnsureLayout(GetEffectiveLayoutSize());
        _hoverNode = HitNode(_mousePixel);
        _hoverHub = _hoverNode < 0 && (_mousePixel - _hubCenter).Length() <= _hubHalf * 1.15f;
        DefaultCursorShape = _hoverNode >= 0 || _hoverHub ? CursorShape.Pointer : CursorShape.Arrow;
    }

    private int HitNode(Vector2 pixel)
    {
        var s = MathF.Max(0.5f, UIScale);
        var hitHalf = MathF.Min(_chipHalf * 1.28f, 26f * s);
        var hitRSq = hitHalf * hitHalf;

        for (var i = 0; i < TotalNodes; i++)
        {
            if ((_nodePos[i] - pixel).LengthSquared() <= hitRSq)
                return i;
        }

        return -1;
    }

    private void EnsureLayout(Vector2 size)
    {
        var s = MathF.Max(0.5f, UIScale);
        if (size == _lastLayoutSize && MathF.Abs(s - _lastLayoutScale) <= 0.001f)
            return;

        _lastLayoutSize = size;
        _lastLayoutScale = s;

        var padX = 24f * s;
        var padY = 26f * s;
        var availW = MathF.Max(160f, size.X - padX * 2f);
        var availH = MathF.Max(160f, size.Y - padY * 2f);
        var minDim = MathF.Min(availW, availH);

        _hubHalf = Math.Clamp(minDim * 0.068f, 22f * s, 30f * s);
        _chipHalf = Math.Clamp(minDim * 0.048f, 14f * s, 21f * s);

        _hubCenter = new Vector2(padX + availW * HubNorm.X, padY + availH * HubNorm.Y);

        for (var i = 0; i < TotalNodes; i++)
        {
            var n = NodeNormPos[i];
            _nodePos[i] = new Vector2(padX + availW * n.X, padY + availH * n.Y);
        }
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var size = PixelSize;
        if (size.X < 100f || size.Y < 80f)
            return;

        EnsureLayout(size);

        var s = UIScale;
        var font = GetDrawFont();
        var shadowOff = new Vector2(2.5f * s, 3.0f * s);

        // 1. Recessed CRT blueprint backdrop with dual-pitch grid and calibration crosshairs
        DrawBlueprintBackdrop(handle, size, s);

        // 2. Cross-tier constellation web filaments & outer chassis anchor leads
        DrawConstellationWeb(handle, size, s);

        // 3. 45-degree dog-leg PCB data buses with solder vias and animated signal pulses
        DrawPcbDataBuses(handle, s);

        // 4. Perimeter sector tags (top-left, bottom-left, bottom-right)
        DrawSectorLabels(handle, font, size, s);

        // 5. Central chamfered chassis hub
        DrawHub(handle, font, s, shadowOff);

        // 6. 15 chamfered IC-chip module nodes (4 states, pins, unique icons, corner rank tags)
        DrawModuleChips(handle, font, s, shadowOff);

        // 7. Single floating tactical readout tag next to hovered (or active selected) chip
        DrawFloatingReadoutTag(handle, font, size, s);
    }

    private void DrawBlueprintBackdrop(DrawingHandleScreen handle, Vector2 size, float s)
    {
        handle.DrawRect(UIBox2.FromDimensions(Vector2.Zero, size), BgColor);

        var minorStep = 24f * s;
        var majorStep = 96f * s;
        var minorCol = GridMinorColor.WithAlpha(0.12f);
        var majorCol = GridMajorColor.WithAlpha(0.24f);

        for (var x = minorStep; x < size.X; x += minorStep)
            handle.DrawLine(new Vector2(x, 0f), new Vector2(x, size.Y), minorCol);
        for (var y = minorStep; y < size.Y; y += minorStep)
            handle.DrawLine(new Vector2(0f, y), new Vector2(size.X, y), minorCol);

        for (var x = majorStep; x < size.X; x += majorStep)
            handle.DrawLine(new Vector2(x, 0f), new Vector2(x, size.Y), majorCol);
        for (var y = majorStep; y < size.Y; y += majorStep)
            handle.DrawLine(new Vector2(0f, y), new Vector2(size.X, y), majorCol);

        // Tiny calibration '+' crosshairs at major intersections
        var arm = 3f * s;
        var crossCol = GridMajorColor.WithAlpha(0.50f);
        for (var x = majorStep; x < size.X; x += majorStep)
        {
            for (var y = majorStep; y < size.Y; y += majorStep)
            {
                handle.DrawLine(new Vector2(x - arm, y), new Vector2(x + arm, y), crossCol);
                handle.DrawLine(new Vector2(x, y - arm), new Vector2(x, y + arm), crossCol);
            }
        }

        // Frame corner brackets
        var inset = 6f * s;
        var len = 12f * s;
        var col = BorderDim.WithAlpha(0.90f);

        handle.DrawLine(new Vector2(inset, inset), new Vector2(inset + len, inset), col);
        handle.DrawLine(new Vector2(inset, inset), new Vector2(inset, inset + len), col);
        handle.DrawLine(new Vector2(size.X - inset, inset), new Vector2(size.X - inset - len, inset), col);
        handle.DrawLine(new Vector2(size.X - inset, inset), new Vector2(size.X - inset, inset + len), col);
        handle.DrawLine(new Vector2(inset, size.Y - inset), new Vector2(inset + len, size.Y - inset), col);
        handle.DrawLine(new Vector2(inset, size.Y - inset), new Vector2(inset, size.Y - inset - len), col);
        handle.DrawLine(new Vector2(size.X - inset, size.Y - inset), new Vector2(size.X - inset - len, size.Y - inset), col);
        handle.DrawLine(new Vector2(size.X - inset, size.Y - inset), new Vector2(size.X - inset, size.Y - inset - len), col);
    }

    private void DrawConstellationWeb(DrawingHandleScreen handle, Vector2 size, float s)
    {
        var anchorCol = FilamentDim.WithAlpha(0.45f);

        // Subtle outer chassis anchor leads from perimeter chips into the frame
        DrawChassisAnchor(handle, _nodePos[2 * PathCount + 0], new Vector2(0f, 0f), anchorCol);                   // Ghost III -> top-left
        DrawChassisAnchor(handle, _nodePos[4 * PathCount + 0], new Vector2(size.X, 0f), anchorCol);              // Ghost V -> top-right
        DrawChassisAnchor(handle, _nodePos[1 * PathCount + 1], new Vector2(size.X, size.Y * 0.22f), anchorCol);  // Serpent II -> upper-right
        DrawChassisAnchor(handle, _nodePos[4 * PathCount + 1], new Vector2(size.X, size.Y), anchorCol);          // Serpent V -> bottom-right
        DrawChassisAnchor(handle, _nodePos[1 * PathCount + 2], new Vector2(0f, size.Y * 0.44f), anchorCol);      // Steel II -> mid-left
        DrawChassisAnchor(handle, _nodePos[4 * PathCount + 2], new Vector2(0f, size.Y), anchorCol);              // Steel V -> bottom-left

        // Cross-tier web loops (Ghost[t] <-> Serpent[t] <-> Steel[t]) visually encoding 1-per-tier exclusivity
        for (var t = 0; t < TierCount; t++)
        {
            var g = _nodePos[t * PathCount + 0];
            var se = _nodePos[t * PathCount + 1];
            var st = _nodePos[t * PathCount + 2];

            var installedMod = _installedTierModules[t];
            var isTierSelected = t == _selectedTier;

            var col = installedMod != 0
                ? PathAccents[(installedMod - 1) % PathCount].WithAlpha(0.36f)
                : isTierSelected
                    ? _accentCurrent.WithAlpha(0.50f)
                    : FilamentDim.WithAlpha(0.72f);

            DrawDoglegThin(handle, g, se, col, s);
            DrawDoglegThin(handle, se, st, col, s);
            DrawDoglegThin(handle, st, g, col, s);
        }
    }

    private static void DrawChassisAnchor(DrawingHandleScreen handle, Vector2 from, Vector2 target, Color col)
    {
        var dir = target - from;
        var len = dir.Length();
        if (len < 1f)
            return;

        // Extend gently toward the bezel corner/edge
        handle.DrawLine(from, from + dir * 0.85f, col);
    }

    private static void DrawDoglegThin(DrawingHandleScreen handle, Vector2 p0, Vector2 p1, Color col, float s)
    {
        var elbow = ComputeElbow(p0, p1);
        handle.DrawLine(p0, elbow, col);
        handle.DrawLine(elbow, p1, col);

        if ((elbow - p0).LengthSquared() > 16f && (p1 - elbow).LengthSquared() > 16f)
        {
            var r = 1.3f * s;
            handle.DrawRect(UIBox2.FromDimensions(elbow - new Vector2(r, r), new Vector2(r * 2f, r * 2f)), col);
        }
    }

    private void DrawPcbDataBuses(DrawingHandleScreen handle, float s)
    {
        for (var p = 0; p < PathCount; p++)
        {
            var path = (NinjaStance) p;
            var accent = PathAccents[p];
            var isPathFocused = _selectedPath == path;

            var prev = _hubCenter;
            for (var t = 0; t < TierCount; t++)
            {
                var next = _nodePos[t * PathCount + p];
                var modId = (byte) (t * PathCount + p + 1);
                var installedHere = _installedTierModules[t] == modId;
                var lockedOther = _installedTierModules[t] != 0 && !installedHere;

                if (installedHere)
                {
                    DrawDoglegBus(handle, prev, next, accent.WithAlpha(0.24f), 5.5f * s, s, drawVia: false);
                    DrawDoglegBus(handle, prev, next, accent.WithAlpha(0.95f), 2.2f * s, s, drawVia: true);
                    DrawBusSignalPulse(handle, prev, next, accent, t, p, s);
                }
                else if (lockedOther)
                {
                    DrawDoglegBus(handle, prev, next, LockedRim.WithAlpha(0.45f), 1.2f * s, s, drawVia: true);
                }
                else if (isPathFocused)
                {
                    DrawDoglegBus(handle, prev, next, accent.WithAlpha(0.16f), 4.0f * s, s, drawVia: false);
                    DrawDoglegBus(handle, prev, next, accent.WithAlpha(0.58f), 1.8f * s, s, drawVia: true);
                }
                else
                {
                    DrawDoglegBus(handle, prev, next, BusIdleColor.WithAlpha(0.82f), 1.4f * s, s, drawVia: true);
                }

                prev = next;
            }
        }
    }

    private void DrawDoglegBus(
        DrawingHandleScreen handle,
        Vector2 p0,
        Vector2 p1,
        Color col,
        float thickness,
        float s,
        bool drawVia)
    {
        var elbow = ComputeElbow(p0, p1);
        DrawThickSegment(handle, p0, elbow, thickness, col);
        DrawThickSegment(handle, elbow, p1, thickness, col);

        if (drawVia && (elbow - p0).LengthSquared() > 25f && (p1 - elbow).LengthSquared() > 25f)
        {
            var r = MathF.Max(1.6f * s, thickness * 0.85f);
            handle.DrawRect(UIBox2.FromDimensions(elbow - new Vector2(r, r), new Vector2(r * 2f, r * 2f)), col);
        }
    }

    private void DrawBusSignalPulse(
        DrawingHandleScreen handle,
        Vector2 p0,
        Vector2 p1,
        Color accent,
        int tier,
        int path,
        float s)
    {
        var elbow = ComputeElbow(p0, p1);
        var len1 = (elbow - p0).Length();
        var len2 = (p1 - elbow).Length();
        var total = len1 + len2;
        if (total < 4f)
            return;

        var u = (_time * SignalCycleSpeed + tier * 0.21f + path * 0.33f) % 1f;
        var dist = u * total;
        var pulsePos = dist <= len1
            ? Vector2.Lerp(p0, elbow, dist / MathF.Max(1f, len1))
            : Vector2.Lerp(elbow, p1, (dist - len1) / MathF.Max(1f, len2));

        var glowR = 4.5f * s;
        var coreR = 2.1f * s;
        handle.DrawRect(UIBox2.FromDimensions(pulsePos - new Vector2(glowR, glowR), new Vector2(glowR * 2f, glowR * 2f)), accent.WithAlpha(0.32f));
        handle.DrawRect(UIBox2.FromDimensions(pulsePos - new Vector2(coreR, coreR), new Vector2(coreR * 2f, coreR * 2f)), CoreWhite.WithAlpha(0.95f));
    }

    private void DrawSectorLabels(DrawingHandleScreen handle, Font font, Vector2 size, float s)
    {
        var scale = 0.80f * s;
        var padX = 12f * s;
        var padY = 10f * s;

        for (var p = 0; p < PathCount; p++)
        {
            var title = _pathNames[p];
            var dim = handle.GetDimensions(font, title, scale);
            var accent = PathAccents[p];
            var col = (int) _selectedPath == p ? accent : accent.WithAlpha(0.75f);

            Vector2 pos;
            if (p == 0)
                pos = new Vector2(padX, padY);
            else if (p == 1)
                pos = new Vector2(size.X - padX - dim.X, size.Y - padY - dim.Y);
            else
                pos = new Vector2(padX, size.Y - padY - dim.Y);

            handle.DrawString(font, pos, title, scale, col);
        }
    }

    private void DrawHub(DrawingHandleScreen handle, Font font, float s, Vector2 shadowOff)
    {
        var accent = _accentCurrent;
        var count = 0;
        for (var t = 0; t < TierCount; t++)
        {
            if (_installedTierModules[t] != 0)
                count++;
        }

        var rim = _hoverHub ? CoreWhite : AmberColor;
        var ch = _hubHalf * 0.36f;

        DrawChipPins(handle, _hubCenter, _hubHalf, rim.WithAlpha(0.65f), s);
        FillChamferBox(handle, _hubCenter + shadowOff, _hubHalf * 1.03f, ch, ShadowColor.WithAlpha(0.86f));
        FillChamferBox(handle, _hubCenter, _hubHalf, ch, HubFill);
        OutlineChamferBox(handle, _hubCenter, _hubHalf, ch, rim.WithAlpha(0.95f));
        OutlineChamferBox(handle, _hubCenter, _hubHalf * 0.78f, ch * 0.78f, accent.WithAlpha(0.55f));

        var label = CountLabels[Math.Clamp(count, 0, TierCount)];
        var lblScale = 0.78f * s;
        var dim = handle.GetDimensions(font, label, lblScale);
        handle.DrawString(font, _hubCenter - dim * 0.5f, label, lblScale, AmberColor);
    }

    private void DrawModuleChips(DrawingHandleScreen handle, Font font, float s, Vector2 shadowOff)
    {
        var pulse = 0.72f + 0.28f * MathF.Sin(_time * 3.4f);
        var rankScale = 0.60f * s;

        for (var t = 0; t < TierCount; t++)
        {
            var installedMod = _installedTierModules[t];
            var numeral = Numerals[t];

            for (var p = 0; p < PathCount; p++)
            {
                var idx = t * PathCount + p;
                var pos = _nodePos[idx];
                var modId = (byte) (idx + 1);
                var accent = PathAccents[p];
                var implemented = _implementedFlags[idx];

                var isInstalled = installedMod == modId;
                var isLockedByRow = installedMod != 0 && !isInstalled;
                var isSelected = t == _selectedTier && (int) _selectedPath == p;
                var isHover = idx == _hoverNode;

                var half = isSelected || isInstalled
                    ? _chipHalf * 1.08f
                    : isHover
                        ? _chipHalf * 1.04f
                        : _chipHalf;
                var ch = half * 0.34f;

                Color fill;
                Color rim;
                Color iconTint;

                if (isInstalled)
                {
                    fill = Color.InterpolateBetween(AvailFill, accent, 0.28f);
                    rim = accent;
                    iconTint = CoreWhite;
                }
                else if (isLockedByRow)
                {
                    fill = LockedFill;
                    rim = isSelected ? TextDim : LockedRim;
                    iconTint = TextDim.WithAlpha(0.28f);
                }
                else if (!implemented)
                {
                    fill = FutureFill;
                    rim = isSelected ? AmberColor.WithAlpha(0.92f) : isHover ? TextPrimary : FutureRim;
                    iconTint = isSelected || isHover ? TextPrimary : FutureIcon.WithAlpha(0.68f);
                }
                else
                {
                    fill = isSelected ? Color.InterpolateBetween(AvailFill, accent, 0.14f) : AvailFill;
                    rim = isSelected ? accent : isHover ? CoreWhite : accent.WithAlpha(0.88f);
                    iconTint = isSelected || isHover ? CoreWhite : accent.WithAlpha(0.96f);
                }

                // Soft outer aura when installed or actively highlighted
                if (isInstalled || isSelected || isHover)
                {
                    var auraCol = (isLockedByRow || !implemented ? AmberColor : accent).WithAlpha(isInstalled ? 0.18f : 0.12f);
                    FillChamferBox(handle, pos, half + 4.5f * s, ch * 1.2f, auraCol);
                }

                DrawChipPins(handle, pos, half, rim.WithAlpha(isLockedByRow ? 0.35f : 0.65f), s);
                FillChamferBox(handle, pos + shadowOff, half * 1.02f, ch, ShadowColor.WithAlpha(0.84f));
                FillChamferBox(handle, pos, half, ch, fill);
                OutlineChamferBox(handle, pos, half, ch, rim);

                if (isInstalled)
                    OutlineChamferBox(handle, pos, half + 3.2f * s, ch * 1.15f, accent.WithAlpha(0.80f));

                var icon = _nodeIcons[idx];
                if (icon != null)
                {
                    var iconS = half * 1.22f;
                    var rect = UIBox2.FromDimensions(pos - new Vector2(iconS * 0.5f, iconS * 0.5f), new Vector2(iconS, iconS));
                    handle.DrawTextureRect(icon, rect, iconTint);
                }

                // Diagonal lockout slash on disabled tier alternatives
                if (isLockedByRow)
                {
                    var slash = half * 0.60f;
                    handle.DrawLine(
                        new Vector2(pos.X - slash, pos.Y + slash),
                        new Vector2(pos.X + slash, pos.Y - slash),
                        LockedRim.WithAlpha(0.90f));
                }

                // Small micro rank badge overlapping top-left corner of chip
                var numDim = handle.GetDimensions(font, numeral, rankScale);
                var badgePadX = 3f * s;
                var badgeW = numDim.X + badgePadX * 2f;
                var badgeH = numDim.Y + 2f * s;
                var badgePos = new Vector2(pos.X - half - 2f * s, pos.Y - half - 3f * s);
                handle.DrawRect(UIBox2.FromDimensions(badgePos, new Vector2(badgeW, badgeH)), TagBgColor.WithAlpha(0.92f));
                handle.DrawString(
                    font,
                    badgePos + new Vector2(badgePadX, 1f * s),
                    numeral,
                    rankScale,
                    isInstalled ? accent : isSelected ? AmberColor : TextDim);

                // Targeting corner reticle on selected or hovered chip
                if (isSelected || isHover)
                {
                    var retCol = (isLockedByRow || !implemented ? AmberColor : accent).WithAlpha(isSelected ? 0.85f * pulse : 0.72f);
                    var span = half + 5.0f * s;
                    var tick = 4.0f * s;

                    handle.DrawLine(new Vector2(pos.X - span, pos.Y - span), new Vector2(pos.X - span + tick, pos.Y - span), retCol);
                    handle.DrawLine(new Vector2(pos.X - span, pos.Y - span), new Vector2(pos.X - span, pos.Y - span + tick), retCol);
                    handle.DrawLine(new Vector2(pos.X + span, pos.Y - span), new Vector2(pos.X + span - tick, pos.Y - span), retCol);
                    handle.DrawLine(new Vector2(pos.X + span, pos.Y - span), new Vector2(pos.X + span, pos.Y - span + tick), retCol);
                    handle.DrawLine(new Vector2(pos.X - span, pos.Y + span), new Vector2(pos.X - span + tick, pos.Y + span), retCol);
                    handle.DrawLine(new Vector2(pos.X - span, pos.Y + span), new Vector2(pos.X - span, pos.Y + span - tick), retCol);
                    handle.DrawLine(new Vector2(pos.X + span, pos.Y + span), new Vector2(pos.X + span - tick, pos.Y + span), retCol);
                    handle.DrawLine(new Vector2(pos.X + span, pos.Y + span), new Vector2(pos.X + span, pos.Y + span - tick), retCol);
                }
            }
        }
    }

    private void DrawFloatingReadoutTag(DrawingHandleScreen handle, Font font, Vector2 size, float s)
    {
        var idx = _hoverNode >= 0 ? _hoverNode : SelectedNodeIndex;
        if (idx < 0 || idx >= TotalNodes)
            return;

        var label = _pillLabels[idx];
        if (string.IsNullOrEmpty(label))
            return;

        var scale = 0.78f * s;
        var dim = handle.GetDimensions(font, label, scale);
        var padH = 8f * s;
        var padV = 3f * s;
        var tagW = dim.X + padH * 2f;
        var tagH = dim.Y + padV * 2f;

        var chipPos = _nodePos[idx];
        var gap = _chipHalf + 9f * s;

        var rawX = chipPos.X > size.X * 0.56f
            ? chipPos.X - gap - tagW
            : chipPos.X + gap;
        var rawY = chipPos.Y - tagH * 0.5f;

        var edgePad = 10f * s;
        var x = Math.Clamp(rawX, edgePad, MathF.Max(edgePad, size.X - edgePad - tagW));
        var y = Math.Clamp(rawY, edgePad, MathF.Max(edgePad, size.Y - 30f * s - tagH));

        var box = UIBox2.FromDimensions(new Vector2(x, y), new Vector2(tagW, tagH));
        var pathAccent = PathAccents[idx % PathCount];
        var borderCol = pathAccent.WithAlpha(0.85f);

        handle.DrawRect(UIBox2.FromDimensions(new Vector2(x + 2f * s, y + 2f * s), new Vector2(tagW, tagH)), ShadowColor.WithAlpha(0.85f));
        handle.DrawRect(box, TagBgColor.WithAlpha(0.95f));
        handle.DrawLine(box.TopLeft, box.TopRight, borderCol);
        handle.DrawLine(box.BottomLeft, box.BottomRight, borderCol);
        handle.DrawLine(box.TopLeft, box.BottomLeft, borderCol);
        handle.DrawLine(box.TopRight, box.BottomRight, borderCol);

        handle.DrawString(font, new Vector2(x + padH, y + padV), label, scale, TextPrimary);
    }

    private void DrawChipPins(DrawingHandleScreen handle, Vector2 center, float half, Color col, float s)
    {
        var pinLen = 3.0f * s;
        var off = half * 0.38f;

        handle.DrawLine(new Vector2(center.X - half - pinLen, center.Y - off), new Vector2(center.X - half, center.Y - off), col);
        handle.DrawLine(new Vector2(center.X - half - pinLen, center.Y + off), new Vector2(center.X - half, center.Y + off), col);
        handle.DrawLine(new Vector2(center.X + half, center.Y - off), new Vector2(center.X + half + pinLen, center.Y - off), col);
        handle.DrawLine(new Vector2(center.X + half, center.Y + off), new Vector2(center.X + half + pinLen, center.Y + off), col);
        handle.DrawLine(new Vector2(center.X - off, center.Y - half - pinLen), new Vector2(center.X - off, center.Y - half), col);
        handle.DrawLine(new Vector2(center.X + off, center.Y - half - pinLen), new Vector2(center.X + off, center.Y - half), col);
        handle.DrawLine(new Vector2(center.X - off, center.Y + half), new Vector2(center.X - off, center.Y + half + pinLen), col);
        handle.DrawLine(new Vector2(center.X + off, center.Y + half), new Vector2(center.X + off, center.Y + half + pinLen), col);
    }

    private static Vector2 ComputeElbow(Vector2 p0, Vector2 p1)
    {
        var dx = p1.X - p0.X;
        var dy = p1.Y - p0.Y;
        var diag = MathF.Min(MathF.Abs(dx), MathF.Abs(dy));
        var sx = dx >= 0f ? 1f : -1f;
        var sy = dy >= 0f ? 1f : -1f;
        return new Vector2(p0.X + sx * diag, p0.Y + sy * diag);
    }

    private void DrawThickSegment(DrawingHandleScreen handle, Vector2 a, Vector2 b, float width, Color col)
    {
        var diff = b - a;
        var len = diff.Length();
        if (len < 0.5f)
            return;

        var perp = new Vector2(-diff.Y, diff.X) * (width * 0.5f / len);
        _quadBuf[0] = a - perp;
        _quadBuf[1] = b - perp;
        _quadBuf[2] = b + perp;
        _quadBuf[3] = a + perp;
        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleFan, _quadBuf, col);
    }

    private void FillChamferBox(DrawingHandleScreen handle, Vector2 center, float half, float chamfer, Color color)
    {
        PopulateChamferPoints(_chamferFillBuf, center, half, chamfer);
        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleFan, _chamferFillBuf, color);
    }

    private void OutlineChamferBox(DrawingHandleScreen handle, Vector2 center, float half, float chamfer, Color color)
    {
        PopulateChamferPoints(_chamferOutlineBuf, center, half, chamfer);
        _chamferOutlineBuf[8] = _chamferOutlineBuf[0];
        handle.DrawPrimitives(DrawPrimitiveTopology.LineStrip, _chamferOutlineBuf, color);
    }

    private static void PopulateChamferPoints(Vector2[] dst, Vector2 c, float h, float ch)
    {
        dst[0] = new Vector2(c.X - h + ch, c.Y - h);
        dst[1] = new Vector2(c.X + h - ch, c.Y - h);
        dst[2] = new Vector2(c.X + h, c.Y - h + ch);
        dst[3] = new Vector2(c.X + h, c.Y + h - ch);
        dst[4] = new Vector2(c.X + h - ch, c.Y + h);
        dst[5] = new Vector2(c.X - h + ch, c.Y + h);
        dst[6] = new Vector2(c.X - h, c.Y + h - ch);
        dst[7] = new Vector2(c.X - h, c.Y - h + ch);
    }

    private Font GetDrawFont()
    {
        if (TryGetStyleProperty<Font>("font", out var font))
            return font;

        return UserInterfaceManager.ThemeDefaults.DefaultFont;
    }
}
