using System.Numerics;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Shared.Maths;
using Robust.Shared.Timing;

namespace Content.Client.Ninja.UI.Controls;

/// <summary>
/// 120 ms top-to-bottom horizontal CRT scanline wipe rendered over the right workspace
/// whenever switching between modules [01], [02], and [03]. Zero allocations in <see cref="Draw"/>.
/// </summary>
public sealed class NinjaScanWipe : Control
{
    private const float DurationSeconds = 0.12f;

    private static readonly Color DefaultAccent = Color.FromHex("#4ADE80");
    private static readonly Color CoreWhite = Color.FromHex("#E8FFF4");
    private static readonly Color ShadowMask = Color.FromHex("#020705");

    private Color _accent = DefaultAccent;
    private float _elapsed;
    private bool _active;

    public NinjaScanWipe()
    {
        MouseFilter = MouseFilterMode.Ignore;
        HorizontalExpand = true;
        VerticalExpand = true;
        RectClipContent = true;
        Visible = false;
    }

    public void Trigger(Color accent)
    {
        _accent = accent;
        _elapsed = 0f;
        _active = true;
        Visible = true;
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        if (!_active)
            return;

        _elapsed += (float) args.DeltaSeconds;
        if (_elapsed >= DurationSeconds)
        {
            _active = false;
            Visible = false;
        }
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        if (!_active)
            return;

        var size = PixelSize;
        if (size.X <= 4f || size.Y <= 4f)
            return;

        var s = UIScale;
        var rawT = Math.Clamp(_elapsed / DurationSeconds, 0f, 1f);
        var y = rawT * size.Y;
        var fade = 1f - rawT * 0.35f;

        // Subtle dark leading veil below the advancing scanline
        if (y < size.Y)
        {
            handle.DrawRect(
                new UIBox2(0f, y, size.X, size.Y),
                ShadowMask.WithAlpha(0.28f * (1f - rawT)));
        }

        // 3-band phosphor wake trailing above the scanline
        var wakeH1 = MathF.Min(y, 24f * s);
        var wakeH2 = MathF.Min(y, 12f * s);
        var wakeH3 = MathF.Min(y, 5f * s);

        if (wakeH1 > 0.5f)
            handle.DrawRect(new UIBox2(0f, y - wakeH1, size.X, y), _accent.WithAlpha(0.06f * fade));
        if (wakeH2 > 0.5f)
            handle.DrawRect(new UIBox2(0f, y - wakeH2, size.X, y), _accent.WithAlpha(0.14f * fade));
        if (wakeH3 > 0.5f)
            handle.DrawRect(new UIBox2(0f, y - wakeH3, size.X, y), _accent.WithAlpha(0.28f * fade));

        // Main horizontal CRT scanline + core filament + edge ticks
        var beamH = 2.5f * s;
        handle.DrawRect(
            UIBox2.FromDimensions(new Vector2(0f, y - beamH * 0.5f), new Vector2(size.X, beamH)),
            _accent.WithAlpha(0.88f * fade));
        handle.DrawRect(
            UIBox2.FromDimensions(new Vector2(0f, y - 0.6f * s), new Vector2(size.X, 1.2f * s)),
            CoreWhite.WithAlpha(0.92f * fade));

        var tickW = 10f * s;
        handle.DrawRect(UIBox2.FromDimensions(new Vector2(0f, y - 3f * s), new Vector2(tickW, 6f * s)), _accent.WithAlpha(0.75f * fade));
        handle.DrawRect(UIBox2.FromDimensions(new Vector2(size.X - tickW, y - 3f * s), new Vector2(tickW, 6f * s)), _accent.WithAlpha(0.75f * fade));
    }
}
