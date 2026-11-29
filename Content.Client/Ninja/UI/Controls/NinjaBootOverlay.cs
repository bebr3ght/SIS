using System.Numerics;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Shared.Input;
using Robust.Shared.Maths;
using Robust.Shared.Timing;

namespace Content.Client.Ninja.UI.Controls;

/// <summary>
/// Full-window opaque (#020705) 3-phase STOLAS // SPIDER-OS MK-IV BIOS boot overlay:
/// <list type="bullet">
/// <item>0.0–0.6s: CRT horizontal line-to-frame expansion + 148×148 3-ring Spider Emblem reveal</item>
/// <item>0.6–2.2s: Cascading localized BIOS lines with cycling [0xXXXX] hex codes, blinking _, and 16-segment capacitor fill</item>
/// <item>2.2–2.6s: SYNCHRONIZATION COMPLETE + Degauss Flash alpha fadeout over the active UI</item>
/// </list>
/// Zero heap allocations in <see cref="Draw"/> and <see cref="FrameUpdate"/>.
/// </summary>
public sealed class NinjaBootOverlay : Control
{
    private const float Phase1End = 0.60f;
    private const float Phase2End = 2.20f;
    private const float TotalDuration = 2.60f;
    private const int CapacitorSegments = 16;
    private const int BootLineCount = 7;
    private const int BootLineBufChars = 84;

    private static readonly Color BackdropColor = Color.FromHex("#020705");
    private static readonly Color FrameBorderColor = Color.FromHex("#1A3D2F");
    private static readonly Color LogBgColor = Color.FromHex("#010503");
    private static readonly Color AccentGreen = Color.FromHex("#4ADE80");
    private static readonly Color VotvAmber = Color.FromHex("#E89B2D");
    private static readonly Color RibbonOrange = Color.FromHex("#E05A1A");
    private static readonly Color RibbonAmber = Color.FromHex("#ECA426");
    private static readonly Color RibbonGreen = Color.FromHex("#4ADE80");
    private static readonly Color LineColor = Color.FromHex("#7DE8A8");
    private static readonly Color LineDimColor = Color.FromHex("#3F885F");
    private static readonly Color DegaussColor = Color.FromHex("#BBF7D0");
    private static readonly Color CoreWhite = Color.FromHex("#E8FFF4");
    private static readonly Color TroughBg = Color.FromHex("#030907");
    private static readonly Color UnlitFill = Color.FromHex("#0A1A14");
    private static readonly Color UnlitTop = Color.FromHex("#122B21");
    private static readonly Color SkipHintColor = Color.FromHex("#537867");

    private const string HexChars = "0123456789ABCDEF";

    private static readonly string[] BootLocKeys =
    [
        "ninja-ui-boot-1",
        "ninja-ui-boot-2",
        "ninja-ui-boot-3",
        "ninja-ui-boot-4",
        "ninja-ui-boot-5",
        "ninja-ui-boot-6",
        "ninja-ui-boot-7",
    ];

    private readonly NinjaSpiderEmblem _emblem = new();
    private readonly char[][] _lineBufs = new char[BootLineCount][];
    private readonly int[] _lineBaseLens = new int[BootLineCount];
    private readonly char[] _lineScratch = new char[BootLineBufChars + 2];
    private readonly char[] _pctScratch = new char[64];

    private string _titleText = string.Empty;
    private string _doneText = string.Empty;
    private string _skipText = string.Empty;
    private string _pctPrefix = string.Empty;
    private string _pctSuffix = string.Empty;

    private bool _running;
    private float _elapsed;
    private float _hexTimer;
    private int _lastHexLine = -1;
    private uint _rngState = 0x91E10DA5u;

    public event Action? OnBootCompleted;

    public bool IsRunning => _running;

    public NinjaBootOverlay()
    {
        HorizontalExpand = true;
        VerticalExpand = true;
        RectClipContent = true;
        Visible = false;
        MouseFilter = MouseFilterMode.Ignore;
        AddStyleClass("NinjaUiBootOverlay");

        for (var i = 0; i < BootLineCount; i++)
            _lineBufs[i] = new char[BootLineBufChars];

        CacheLocalizedText();
    }

    public void StartBoot()
    {
        _elapsed = 0f;
        _hexTimer = 0f;
        _lastHexLine = -1;
        _running = true;
        Visible = true;
        MouseFilter = MouseFilterMode.Stop;

        for (var i = 0; i < BootLineCount; i++)
            RollLineHex(i);
    }

    public void FinishBoot()
    {
        if (!_running)
            return;

        _running = false;
        Visible = false;
        MouseFilter = MouseFilterMode.Ignore;
        OnBootCompleted?.Invoke();
    }

    protected override void KeyBindDown(GUIBoundKeyEventArgs args)
    {
        base.KeyBindDown(args);

        if (!_running)
            return;

        if (args.Function == EngineKeyFunctions.UIClick ||
            args.Function == EngineKeyFunctions.UIRightClick ||
            args.Function == EngineKeyFunctions.TextSubmit)
        {
            FinishBoot();
            args.Handle();
        }
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        if (!_running)
            return;

        var dt = (float) args.DeltaSeconds;
        if (dt <= 0f)
            return;

        _elapsed += dt;
        _hexTimer += dt;

        if (_elapsed >= TotalDuration)
        {
            FinishBoot();
            return;
        }

        // Cycle [0xXXXX] hex prefix on the currently active BIOS line at ~20 Hz
        if (_elapsed >= Phase1End && _elapsed < Phase2End && _hexTimer >= 0.05f)
        {
            _hexTimer -= 0.05f;
            var phase2T = (_elapsed - Phase1End) / (Phase2End - Phase1End);
            var activeIdx = Math.Clamp((int) (phase2T * BootLineCount), 0, BootLineCount - 1);
            RollLineHex(activeIdx);
            if (_lastHexLine >= 0 && _lastHexLine != activeIdx)
                LockLineHex(_lastHexLine);
            _lastHexLine = activeIdx;
        }
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        if (!_running)
            return;

        var size = PixelSize;
        if (size.X <= 16f || size.Y <= 16f)
            return;

        var s = UIScale;
        var font = GetDrawFont();
        var center = size * 0.5f;

        // Global overlay alpha stays 1.0 until 2.2s, then fades out smoothly during Degauss Flash (2.2-2.6s)
        var fadeT = _elapsed <= Phase2End
            ? 0f
            : Math.Clamp((_elapsed - Phase2End) / (TotalDuration - Phase2End), 0f, 1f);
        var overlayAlpha = 1f - fadeT * fadeT;

        // 1. Opaque #020705 CRT boot backdrop (reveals open UI smoothly during fadeout)
        handle.DrawRect(UIBox2.FromDimensions(Vector2.Zero, size), BackdropColor.WithAlpha(overlayAlpha));

        // 2. Phase 1 (0.0-0.6s): CRT point -> horizontal line -> expanding BIOS frame
        var frameW = MathF.Min(size.X - 60f * s, 580f * s);
        var frameH = MathF.Min(size.Y - 48f * s, 500f * s);

        float curW;
        float curH;
        float contentAlpha;

        if (_elapsed < 0.25f)
        {
            var hT = Math.Clamp(_elapsed / 0.25f, 0f, 1f);
            var smoothH = hT * hT * (3f - 2f * hT);
            curW = 8f * s + (frameW - 8f * s) * smoothH;
            curH = 2.5f * s;
            contentAlpha = 0f;
        }
        else if (_elapsed < Phase1End)
        {
            var vT = Math.Clamp((_elapsed - 0.25f) / (Phase1End - 0.25f), 0f, 1f);
            var smoothV = vT * vT * (3f - 2f * vT);
            curW = frameW;
            curH = 2.5f * s + (frameH - 2.5f * s) * smoothV;
            contentAlpha = Math.Clamp((_elapsed - 0.30f) / (Phase1End - 0.30f), 0f, 1f);
        }
        else
        {
            curW = frameW;
            curH = frameH;
            contentAlpha = 1f;
        }

        var frameRect = UIBox2.FromDimensions(
            new Vector2(center.X - curW * 0.5f, center.Y - curH * 0.5f),
            new Vector2(curW, curH));

        if (_elapsed < 0.25f)
        {
            // Bright CRT horizontal calibration beam
            handle.DrawRect(frameRect, AccentGreen.WithAlpha(0.85f * overlayAlpha));
            handle.DrawCircle(new Vector2(frameRect.Left, center.Y), 3f * s, CoreWhite.WithAlpha(overlayAlpha));
            handle.DrawCircle(new Vector2(frameRect.Right, center.Y), 3f * s, CoreWhite.WithAlpha(overlayAlpha));
            return;
        }

        handle.DrawRect(frameRect, BackdropColor.WithAlpha(0.95f * overlayAlpha));
        handle.DrawRect(frameRect, FrameBorderColor.WithAlpha(overlayAlpha), filled: false);

        // Corner calibration brackets
        var brk = 12f * s;
        var brkCol = AccentGreen.WithAlpha(0.70f * overlayAlpha);
        handle.DrawLine(new Vector2(frameRect.Left, frameRect.Top), new Vector2(frameRect.Left + brk, frameRect.Top), brkCol);
        handle.DrawLine(new Vector2(frameRect.Left, frameRect.Top), new Vector2(frameRect.Left, frameRect.Top + brk), brkCol);
        handle.DrawLine(new Vector2(frameRect.Right, frameRect.Top), new Vector2(frameRect.Right - brk, frameRect.Top), brkCol);
        handle.DrawLine(new Vector2(frameRect.Right, frameRect.Top), new Vector2(frameRect.Right, frameRect.Top + brk), brkCol);
        handle.DrawLine(new Vector2(frameRect.Left, frameRect.Bottom), new Vector2(frameRect.Left + brk, frameRect.Bottom), brkCol);
        handle.DrawLine(new Vector2(frameRect.Left, frameRect.Bottom), new Vector2(frameRect.Left, frameRect.Bottom - brk), brkCol);
        handle.DrawLine(new Vector2(frameRect.Right, frameRect.Bottom), new Vector2(frameRect.Right - brk, frameRect.Bottom), brkCol);
        handle.DrawLine(new Vector2(frameRect.Right, frameRect.Bottom), new Vector2(frameRect.Right, frameRect.Bottom - brk), brkCol);

        var padX = frameRect.Left + 24f * s;
        var innerW = MathF.Max(40f, frameRect.Width - 48f * s);
        var uiAlpha = contentAlpha * overlayAlpha;

        // 3. 148×148 Spider Clan 3-ring cyber emblem
        var emblemSide = NinjaSpiderEmblem.EmblemSide * s;
        var emblemFade = Math.Clamp((_elapsed - 0.18f) / 0.42f, 0f, 1f);
        var emblemCenter = new Vector2(center.X, frameRect.Top + 20f * s + emblemSide * 0.5f);
        _emblem.Tint = AccentGreen;
        _emblem.EmblemAlpha = emblemFade * 0.90f * overlayAlpha;
        _emblem.Scale = 1f + MathF.Sin(_elapsed * 2.4f) * 0.03f;
        _emblem.Rotation = _elapsed * 18f;
        _emblem.DrawEmblem(handle, emblemCenter, emblemSide);

        if (uiAlpha <= 0.01f)
            return;

        // 4. Title + VotV 3-Stripe Ribbon
        var titleScale = 1.25f * s;
        var titleDim = handle.GetDimensions(font, _titleText, titleScale);
        var titleY = frameRect.Top + 24f * s + emblemSide + 6f * s;
        handle.DrawString(
            font,
            new Vector2(center.X - titleDim.X * 0.5f, titleY),
            _titleText,
            titleScale,
            VotvAmber.WithAlpha(uiAlpha));

        var ribbonY = titleY + titleDim.Y + 6f * s;
        var ribbonH = 3f * s;
        handle.DrawRect(UIBox2.FromDimensions(new Vector2(padX, ribbonY), new Vector2(innerW, ribbonH)), RibbonOrange.WithAlpha(uiAlpha));
        handle.DrawRect(UIBox2.FromDimensions(new Vector2(padX, ribbonY + ribbonH + 2f * s), new Vector2(innerW, ribbonH)), RibbonAmber.WithAlpha(uiAlpha));
        handle.DrawRect(UIBox2.FromDimensions(new Vector2(padX, ribbonY + (ribbonH + 2f * s) * 2f), new Vector2(innerW, ribbonH)), RibbonGreen.WithAlpha(uiAlpha));

        // 5. Phase 2 (0.6-2.2s): Cascading BIOS lines inside recessed log cavity
        var logTop = ribbonY + ribbonH * 3f + 12f * s;
        var logH = 148f * s;
        var logRect = UIBox2.FromDimensions(new Vector2(padX, logTop), new Vector2(innerW, logH));
        handle.DrawRect(logRect, LogBgColor.WithAlpha(0.95f * uiAlpha));
        handle.DrawRect(logRect, FrameBorderColor.WithAlpha(uiAlpha), filled: false);

        var lineScale = 0.92f * s;
        var lineH = handle.GetDimensions(font, "A", lineScale).Y + 4.5f * s;
        var visibleLines = 0;
        if (_elapsed >= Phase1End)
        {
            var phase2T = Math.Clamp((_elapsed - Phase1End) / (Phase2End - Phase1End), 0f, 1f);
            visibleLines = Math.Clamp((int) (phase2T * BootLineCount) + 1, 1, BootLineCount);
        }

        var blink = ((int) (_elapsed * 4f) % 2) == 0;
        for (var i = 0; i < visibleLines; i++)
        {
            var isLatest = i == visibleLines - 1 && _elapsed < Phase2End;
            var baseLen = _lineBaseLens[i];
            var src = _lineBufs[i];
            for (var c = 0; c < baseLen; c++)
                _lineScratch[c] = src[c];

            var totalLen = baseLen;
            if (isLatest && blink)
            {
                _lineScratch[totalLen] = '_';
                totalLen++;
            }

            var lineCol = isLatest
                ? AccentGreen.WithAlpha(uiAlpha)
                : i == visibleLines - 1
                    ? LineColor.WithAlpha(uiAlpha)
                    : LineDimColor.WithAlpha(uiAlpha);

            handle.DrawString(
                font,
                new Vector2(logRect.Left + 10f * s, logRect.Top + 8f * s + i * lineH),
                new ReadOnlySpan<char>(_lineScratch, 0, totalLen),
                lineScale,
                lineCol);
        }

        // 6. Synchronous 16-segment capacitor charge bar
        var gaugeTop = logRect.Bottom + 10f * s;
        var gaugeH = 16f * s;
        var gaugeRect = UIBox2.FromDimensions(new Vector2(padX, gaugeTop), new Vector2(innerW, gaugeH));
        handle.DrawRect(gaugeRect, TroughBg.WithAlpha(uiAlpha));
        handle.DrawRect(gaugeRect, FrameBorderColor.WithAlpha(uiAlpha), filled: false);

        var capProgress = _elapsed <= Phase1End
            ? 0f
            : Math.Clamp((_elapsed - Phase1End) / (Phase2End - Phase1End), 0f, 1f);
        var litSegs = (int) MathF.Round(capProgress * CapacitorSegments);

        var pad = 2.5f * s;
        var gap = 2.5f * s;
        var segW = MathF.Max(2f, (innerW - pad * 2f - gap * (CapacitorSegments - 1)) / CapacitorSegments);
        var segH = gaugeH - pad * 2f;
        for (var i = 0; i < CapacitorSegments; i++)
        {
            var sx = padX + pad + i * (segW + gap);
            var segBox = UIBox2.FromDimensions(new Vector2(sx, gaugeTop + pad), new Vector2(segW, segH));
            if (i < litSegs)
            {
                handle.DrawRect(segBox, AccentGreen.WithAlpha(uiAlpha));
                handle.DrawRect(
                    UIBox2.FromDimensions(new Vector2(sx, gaugeTop + pad), new Vector2(segW, 1.4f * s)),
                    CoreWhite.WithAlpha(0.32f * uiAlpha));
            }
            else
            {
                handle.DrawRect(segBox, UnlitFill.WithAlpha(uiAlpha));
                handle.DrawRect(
                    UIBox2.FromDimensions(new Vector2(sx, gaugeTop + pad), new Vector2(segW, 1f * s)),
                    UnlitTop.WithAlpha(uiAlpha));
            }
        }

        // 7. Status line (progress -> SYNCHRONIZATION COMPLETE) + bypass hint
        var statusY = gaugeRect.Bottom + 7f * s;
        var statusScale = 0.96f * s;
        if (_elapsed < Phase2End)
        {
            var pct = Math.Clamp((int) (capProgress * 100f), 0, 100);
            var len = FormatPercentStatus(pct);
            var statusSpan = new ReadOnlySpan<char>(_pctScratch, 0, len);
            var dim = handle.GetDimensions(font, statusSpan, statusScale);
            handle.DrawString(
                font,
                new Vector2(center.X - dim.X * 0.5f, statusY),
                statusSpan,
                statusScale,
                LineColor.WithAlpha(uiAlpha));
        }
        else
        {
            var dim = handle.GetDimensions(font, _doneText, statusScale);
            handle.DrawString(
                font,
                new Vector2(center.X - dim.X * 0.5f, statusY),
                _doneText,
                statusScale,
                AccentGreen.WithAlpha(overlayAlpha));
        }

        var skipScale = 0.85f * s;
        var skipDim = handle.GetDimensions(font, _skipText, skipScale);
        handle.DrawString(
            font,
            new Vector2(center.X - skipDim.X * 0.5f, frameRect.Bottom - skipDim.Y - 10f * s),
            _skipText,
            skipScale,
            SkipHintColor.WithAlpha(uiAlpha));

        // 8. Phase 3 (2.2-2.6s): Topmost Degauss Flash over the fading overlay
        if (_elapsed > Phase2End)
        {
            var flashDecay = 1f - fadeT;
            var washAlpha = 0.36f * flashDecay * flashDecay;
            handle.DrawRect(UIBox2.FromDimensions(Vector2.Zero, size), DegaussColor.WithAlpha(washAlpha));

            // Collapsing center horizontal discharge beam
            var beamH = MathF.Max(1f, (1f - fadeT) * 6f * s);
            handle.DrawRect(
                UIBox2.FromDimensions(new Vector2(0f, center.Y - beamH * 0.5f), new Vector2(size.X, beamH)),
                CoreWhite.WithAlpha(0.65f * flashDecay));

            // Expanding symmetric degauss shimmer bands
            var offset = fadeT * size.Y * 0.45f;
            var bandAlpha = 0.28f * flashDecay;
            handle.DrawRect(
                UIBox2.FromDimensions(new Vector2(0f, center.Y - offset), new Vector2(size.X, 2f * s)),
                AccentGreen.WithAlpha(bandAlpha));
            handle.DrawRect(
                UIBox2.FromDimensions(new Vector2(0f, center.Y + offset), new Vector2(size.X, 2f * s)),
                AccentGreen.WithAlpha(bandAlpha));
        }
    }

    private Font GetDrawFont()
    {
        if (TryGetStyleProperty<Font>("font", out var font))
            return font;

        return UserInterfaceManager.ThemeDefaults.DefaultFont;
    }

    private void CacheLocalizedText()
    {
        _titleText = Loc.GetString("ninja-ui-boot-title");
        _doneText = Loc.GetString("ninja-ui-boot-done");
        _skipText = Loc.GetString("ninja-ui-boot-skip");

        var pctSample = Loc.GetString("ninja-ui-boot-progress", ("pct", 999));
        var idx = pctSample.IndexOf("999", StringComparison.Ordinal);
        if (idx >= 0)
        {
            _pctPrefix = pctSample[..idx];
            _pctSuffix = pctSample[(idx + 3)..];
        }
        else
        {
            _pctPrefix = pctSample;
            _pctSuffix = "%";
        }

        for (var i = 0; i < BootLineCount; i++)
        {
            var loc = Loc.GetString(BootLocKeys[i]);
            var buf = _lineBufs[i];
            const string hexStub = "[0x0000] ";
            for (var h = 0; h < hexStub.Length; h++)
                buf[h] = hexStub[h];

            var copyLen = Math.Min(loc.Length, BootLineBufChars - hexStub.Length);
            for (var c = 0; c < copyLen; c++)
                buf[hexStub.Length + c] = loc[c];

            _lineBaseLens[i] = hexStub.Length + copyLen;
        }
    }

    private void RollLineHex(int lineIdx)
    {
        var r = NextRand();
        var buf = _lineBufs[lineIdx];
        buf[3] = HexChars[(int) ((r >> 12) & 0xF)];
        buf[4] = HexChars[(int) ((r >> 8) & 0xF)];
        buf[5] = HexChars[(int) ((r >> 4) & 0xF)];
        buf[6] = HexChars[(int) (r & 0xF)];
    }

    private void LockLineHex(int lineIdx)
    {
        // Deterministic clean lock code when line finishes cycling
        var buf = _lineBufs[lineIdx];
        var code = 0x4A00 + lineIdx * 0x113;
        buf[3] = HexChars[(code >> 12) & 0xF];
        buf[4] = HexChars[(code >> 8) & 0xF];
        buf[5] = HexChars[(code >> 4) & 0xF];
        buf[6] = HexChars[code & 0xF];
    }

    private int FormatPercentStatus(int pct)
    {
        var pos = 0;
        var pLen = Math.Min(_pctPrefix.Length, _pctScratch.Length - 8);
        for (var i = 0; i < pLen; i++)
            _pctScratch[pos++] = _pctPrefix[i];

        if (pct.TryFormat(_pctScratch.AsSpan(pos), out var written))
            pos += written;

        var sLen = Math.Min(_pctSuffix.Length, _pctScratch.Length - pos);
        for (var i = 0; i < sLen; i++)
            _pctScratch[pos++] = _pctSuffix[i];

        return pos;
    }

    private uint NextRand()
    {
        var x = _rngState;
        x ^= x << 13;
        x ^= x >> 17;
        x ^= x << 5;
        _rngState = x;
        return x;
    }
}
