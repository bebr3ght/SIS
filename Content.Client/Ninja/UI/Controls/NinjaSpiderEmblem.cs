using System.Numerics;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Shared.Maths;

namespace Content.Client.Ninja.UI.Controls;

/// <summary>
/// Boot-only 148×148 vector Spider Clan emblem featuring 3 concentric cyber-rings:
/// outer azimuth degree scale, middle dashed ring, and counter-rotating inner rotor.
/// Zero heap allocations in <see cref="DrawEmblem"/> and <see cref="Draw"/>.
/// </summary>
public sealed class NinjaSpiderEmblem : Control
{
    public const float EmblemSide = 148f;

    private static readonly Color DefaultTint = Color.FromHex("#4ADE80");
    private static readonly Color BodyFillColor = Color.FromHex("#03140E");
    private static readonly Color EyeCoreColor = Color.FromHex("#E8FFF4");
    private static readonly Color EyeGlowColor = Color.FromHex("#BBF7D0");

    private readonly Vector2[] _quadBuf = new Vector2[4];
    private readonly Vector2[] _abdomenBuf = new Vector2[6];
    private readonly Vector2[] _abdomenBevelBuf = new Vector2[6];
    private readonly Vector2[] _abdomenOutlineBuf = new Vector2[7];
    private readonly Vector2[] _hourglassBuf = new Vector2[6];
    private readonly Vector2[] _headBuf = new Vector2[8];
    private readonly Vector2[] _headOutlineBuf = new Vector2[9];
    private readonly Vector2[] _fangBuf = new Vector2[3];

    public Color Tint { get; set; } = DefaultTint;
    public float Scale { get; set; } = 1f;
    public float Rotation { get; set; }
    public float EmblemAlpha { get; set; } = 1f;

    public NinjaSpiderEmblem()
    {
        MinSize = new Vector2(EmblemSide, EmblemSide);
        SetSize = new Vector2(EmblemSide, EmblemSide);
        MouseFilter = MouseFilterMode.Ignore;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var box = PixelSize;
        if (box.X <= 0f || box.Y <= 0f)
            return;

        DrawEmblem(handle, box * 0.5f, MathF.Min(box.X, box.Y));
    }

    /// <summary>
    /// Renders the emblem centered at <paramref name="center"/> fitted inside <paramref name="boxSide"/>.
    /// </summary>
    public void DrawEmblem(DrawingHandleScreen handle, Vector2 center, float boxSide)
    {
        if (EmblemAlpha <= 0.001f || boxSide <= 2f)
            return;

        var radius = boxSide * 0.38f * Scale;
        if (radius <= 0f)
            return;

        var color = Tint.WithAlpha(EmblemAlpha);
        var dim = color.WithAlpha(color.A * 0.45f);

        DrawRings(handle, center, radius, color, dim);
        DrawLegs(handle, center, radius, color, dim);
        DrawBody(handle, center, radius, color);
        DrawEyes(handle, center, radius);
    }

    private void DrawRings(DrawingHandleScreen handle, Vector2 center, float radius, Color color, Color dim)
    {
        var rotRad = MathHelper.DegreesToRadians(Rotation);

        // Ring 1: Outer azimuth degree scale (continuous track + 36 fine 10° ticks + 12 major 30° ticks)
        handle.DrawCircle(center, radius * 1.05f, color.WithAlpha(color.A * 0.28f), filled: false);

        const int fineTicks = 36;
        var fineCol = color.WithAlpha(color.A * 0.45f);
        for (var i = 0; i < fineTicks; i++)
        {
            var angle = i / (float) fineTicks * MathHelper.TwoPi + rotRad;
            var dir = new Vector2(MathF.Sin(angle), -MathF.Cos(angle));
            var isMajor = i % 3 == 0;
            var outerR = isMajor ? radius * 1.18f : radius * 1.11f;
            handle.DrawLine(center + dir * (radius * 1.05f), center + dir * outerR, isMajor ? color : fineCol);
        }

        // Ring 2: Middle dashed telemetry ring (clockwise)
        const int midSegments = 32;
        const float midFill = 0.58f;
        var midRot = rotRad * 0.75f;
        var midRadius = radius * 0.90f;
        for (var i = 0; i < midSegments; i++)
        {
            var a0 = i / (float) midSegments * MathHelper.TwoPi + midRot;
            var a1 = (i + midFill) / midSegments * MathHelper.TwoPi + midRot;
            var p0 = center + new Vector2(MathF.Sin(a0), -MathF.Cos(a0)) * midRadius;
            var p1 = center + new Vector2(MathF.Sin(a1), -MathF.Cos(a1)) * midRadius;
            handle.DrawLine(p0, p1, dim);
        }

        // Ring 3: Counter-rotating inner rotor (20 dashed segments + 6 inward rotor vanes)
        const int innerSegments = 20;
        const float innerFill = 0.48f;
        var innerColor = color.WithAlpha(color.A * 0.55f);
        var innerRot = -rotRad * 1.6f;
        var innerRadius = radius * 0.72f;
        for (var i = 0; i < innerSegments; i++)
        {
            var a0 = i / (float) innerSegments * MathHelper.TwoPi + innerRot;
            var a1 = (i + innerFill) / innerSegments * MathHelper.TwoPi + innerRot;
            var p0 = center + new Vector2(MathF.Sin(a0), -MathF.Cos(a0)) * innerRadius;
            var p1 = center + new Vector2(MathF.Sin(a1), -MathF.Cos(a1)) * innerRadius;
            handle.DrawLine(p0, p1, innerColor);
        }

        const int rotorVanes = 6;
        for (var i = 0; i < rotorVanes; i++)
        {
            var angle = i / (float) rotorVanes * MathHelper.TwoPi + innerRot;
            var dir = new Vector2(MathF.Sin(angle), -MathF.Cos(angle));
            handle.DrawLine(center + dir * innerRadius, center + dir * (radius * 0.63f), color.WithAlpha(color.A * 0.70f));
        }
    }

    private void DrawLegs(DrawingHandleScreen handle, Vector2 center, float radius, Color color, Color dim)
    {
        for (var side = -1; side <= 1; side += 2)
        {
            for (var i = 0; i < 4; i++)
            {
                var (hip, knee, ankle, foot) = GetLegJoints(center, radius, side, i);
                var legColor = i == 1 || i == 2 ? color : dim;
                var segFill = legColor.WithAlpha(legColor.A * 0.35f);
                var segEdge = legColor.WithAlpha(legColor.A * 0.92f);

                DrawTaperedSegment(handle, hip, knee, radius * 0.036f, radius * 0.026f, segFill, segEdge);
                DrawTaperedSegment(handle, knee, ankle, radius * 0.026f, radius * 0.018f, segFill, segEdge);
                DrawTaperedSegment(handle, ankle, foot, radius * 0.018f, radius * 0.006f, segFill, segEdge);

                handle.DrawCircle(knee, radius * 0.036f, color.WithAlpha(color.A * 0.30f));
                handle.DrawCircle(knee, radius * 0.018f, EyeCoreColor.WithAlpha(EmblemAlpha * 0.85f));
                handle.DrawCircle(ankle, radius * 0.026f, color.WithAlpha(color.A * 0.25f));
                handle.DrawCircle(ankle, radius * 0.013f, EyeCoreColor.WithAlpha(EmblemAlpha * 0.75f));
            }
        }
    }

    private static (Vector2 Hip, Vector2 Knee, Vector2 Ankle, Vector2 Foot) GetLegJoints(
        Vector2 center,
        float r,
        int side,
        int index)
    {
        return index switch
        {
            0 => (
                center + new Vector2(side * r * 0.13f, -r * 0.27f),
                center + new Vector2(side * r * 0.42f, -r * 0.50f),
                center + new Vector2(side * r * 0.70f, -r * 0.64f),
                center + new Vector2(side * r * 0.84f, -r * 0.86f)
            ),
            1 => (
                center + new Vector2(side * r * 0.15f, -r * 0.20f),
                center + new Vector2(side * r * 0.48f, -r * 0.28f),
                center + new Vector2(side * r * 0.80f, -r * 0.34f),
                center + new Vector2(side * r * 0.95f, -r * 0.52f)
            ),
            2 => (
                center + new Vector2(side * r * 0.15f, -r * 0.11f),
                center + new Vector2(side * r * 0.48f, -r * 0.02f),
                center + new Vector2(side * r * 0.82f, r * 0.08f),
                center + new Vector2(side * r * 0.93f, r * 0.34f)
            ),
            _ => (
                center + new Vector2(side * r * 0.12f, -r * 0.04f),
                center + new Vector2(side * r * 0.38f, r * 0.18f),
                center + new Vector2(side * r * 0.70f, r * 0.44f),
                center + new Vector2(side * r * 0.80f, r * 0.74f)
            ),
        };
    }

    private void DrawTaperedSegment(
        DrawingHandleScreen handle,
        Vector2 a,
        Vector2 b,
        float halfWidthA,
        float halfWidthB,
        Color fillColor,
        Color edgeColor)
    {
        var delta = b - a;
        var len = delta.Length();
        if (len <= 0.001f)
            return;

        var perp = new Vector2(-delta.Y, delta.X) / len;
        _quadBuf[0] = a + perp * halfWidthA;
        _quadBuf[1] = b + perp * halfWidthB;
        _quadBuf[2] = b - perp * halfWidthB;
        _quadBuf[3] = a - perp * halfWidthA;
        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleFan, _quadBuf, fillColor);
        handle.DrawLine(a, b, edgeColor);
    }

    private void DrawBody(DrawingHandleScreen handle, Vector2 center, float r, Color color)
    {
        var darkFill = BodyFillColor.WithAlpha(EmblemAlpha * 0.92f);
        var bevelFill = color.WithAlpha(color.A * 0.18f);
        var rimColor = color.WithAlpha(color.A * 0.95f);

        _abdomenBuf[0] = center + new Vector2(0f, r * 0.02f);
        _abdomenBuf[1] = center + new Vector2(r * 0.25f, r * 0.15f);
        _abdomenBuf[2] = center + new Vector2(r * 0.21f, r * 0.44f);
        _abdomenBuf[3] = center + new Vector2(0f, r * 0.64f);
        _abdomenBuf[4] = center + new Vector2(-r * 0.21f, r * 0.44f);
        _abdomenBuf[5] = center + new Vector2(-r * 0.25f, r * 0.15f);
        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleFan, _abdomenBuf, darkFill);

        _abdomenBevelBuf[0] = center + new Vector2(0f, r * 0.06f);
        _abdomenBevelBuf[1] = center + new Vector2(r * 0.19f, r * 0.17f);
        _abdomenBevelBuf[2] = center + new Vector2(r * 0.16f, r * 0.41f);
        _abdomenBevelBuf[3] = center + new Vector2(0f, r * 0.56f);
        _abdomenBevelBuf[4] = center + new Vector2(-r * 0.16f, r * 0.41f);
        _abdomenBevelBuf[5] = center + new Vector2(-r * 0.19f, r * 0.17f);
        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleFan, _abdomenBevelBuf, bevelFill);

        for (var i = 0; i < 6; i++)
            _abdomenOutlineBuf[i] = _abdomenBuf[i];
        _abdomenOutlineBuf[6] = _abdomenBuf[0];
        handle.DrawPrimitives(DrawPrimitiveTopology.LineStrip, _abdomenOutlineBuf, rimColor);

        _hourglassBuf[0] = center + new Vector2(-r * 0.095f, r * 0.17f);
        _hourglassBuf[1] = center + new Vector2(r * 0.095f, r * 0.17f);
        _hourglassBuf[2] = center + new Vector2(0f, r * 0.31f);
        _hourglassBuf[3] = center + new Vector2(0f, r * 0.31f);
        _hourglassBuf[4] = center + new Vector2(r * 0.085f, r * 0.46f);
        _hourglassBuf[5] = center + new Vector2(-r * 0.085f, r * 0.46f);
        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleList, _hourglassBuf, color.WithAlpha(color.A * 0.85f));

        _headBuf[0] = center + new Vector2(-r * 0.07f, -r * 0.37f);
        _headBuf[1] = center + new Vector2(r * 0.07f, -r * 0.37f);
        _headBuf[2] = center + new Vector2(r * 0.17f, -r * 0.26f);
        _headBuf[3] = center + new Vector2(r * 0.16f, -r * 0.10f);
        _headBuf[4] = center + new Vector2(r * 0.08f, r * 0.01f);
        _headBuf[5] = center + new Vector2(-r * 0.08f, r * 0.01f);
        _headBuf[6] = center + new Vector2(-r * 0.16f, -r * 0.10f);
        _headBuf[7] = center + new Vector2(-r * 0.17f, -r * 0.26f);
        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleFan, _headBuf, darkFill);
        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleFan, _headBuf, color.WithAlpha(color.A * 0.26f));

        for (var i = 0; i < 8; i++)
            _headOutlineBuf[i] = _headBuf[i];
        _headOutlineBuf[8] = _headBuf[0];
        handle.DrawPrimitives(DrawPrimitiveTopology.LineStrip, _headOutlineBuf, rimColor);

        handle.DrawLine(
            center + new Vector2(0f, -r * 0.33f),
            center + new Vector2(0f, -r * 0.01f),
            color.WithAlpha(color.A * 0.55f));

        for (var side = -1; side <= 1; side += 2)
        {
            _fangBuf[0] = center + new Vector2(side * r * 0.045f, -r * 0.36f);
            _fangBuf[1] = center + new Vector2(side * r * 0.125f, -r * 0.39f);
            _fangBuf[2] = center + new Vector2(side * r * 0.035f, -r * 0.52f);
            handle.DrawPrimitives(DrawPrimitiveTopology.TriangleFan, _fangBuf, color.WithAlpha(color.A * 0.45f));
            handle.DrawLine(_fangBuf[0], _fangBuf[2], rimColor);
            handle.DrawLine(_fangBuf[1], _fangBuf[2], rimColor);
        }
    }

    private void DrawEyes(DrawingHandleScreen handle, Vector2 center, float r)
    {
        var haloColor = EyeGlowColor.WithAlpha(EmblemAlpha * 0.28f);
        var coreColor = EyeCoreColor.WithAlpha(EmblemAlpha);

        for (var side = -1; side <= 1; side += 2)
        {
            var mainEye = center + new Vector2(side * r * 0.055f, -r * 0.29f);
            handle.DrawCircle(mainEye, r * 0.070f, haloColor);
            handle.DrawCircle(mainEye, r * 0.034f, coreColor);

            var lat1 = center + new Vector2(side * r * 0.115f, -r * 0.25f);
            handle.DrawCircle(lat1, r * 0.046f, haloColor);
            handle.DrawCircle(lat1, r * 0.022f, coreColor);

            var lat2 = center + new Vector2(side * r * 0.042f, -r * 0.21f);
            handle.DrawCircle(lat2, r * 0.042f, haloColor);
            handle.DrawCircle(lat2, r * 0.020f, coreColor);

            var lat3 = center + new Vector2(side * r * 0.105f, -r * 0.18f);
            handle.DrawCircle(lat3, r * 0.038f, haloColor);
            handle.DrawCircle(lat3, r * 0.018f, coreColor);
        }
    }
}
