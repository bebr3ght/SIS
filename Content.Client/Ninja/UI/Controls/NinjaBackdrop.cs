using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Client.Ninja.UI.Controls;

/// <summary>
/// Animated CRT backdrop for the STOLAS // SPIDER OS MK-IV workspace.
/// Uses an instanced <c>NinjaConsole</c> shader with smooth ~0.25s accent interpolation,
/// pulse decay for stance-change sync micro-shifts, and dirty-gated uniform updates
/// so <see cref="Draw"/> performs zero allocations and zero parameter boxing at rest.
/// </summary>
public sealed class NinjaBackdrop : Control
{
    private static readonly ProtoId<ShaderPrototype> ShaderId = "NinjaConsole";
    private static readonly Color DefaultFill = Color.FromHex("#04100C");
    private static readonly Color DefaultAccent = Color.FromHex("#4ADE80");

    private const float AccentLerpSeconds = 0.18f;
    private const float PulseDecayRate = 4.5f;

    private readonly IPrototypeManager _proto;

    private ShaderInstance? _shader;
    private Color _fill = DefaultFill;
    private Color _accentStart = DefaultAccent;
    private Color _accentCurrent = DefaultAccent;
    private Color _accentTarget = DefaultAccent;
    private float _accentElapsed = AccentLerpSeconds;
    private float _intensity = 1f;
    private float _pulse;
    private bool _dirty = true;

    /// <summary>Base fill color of the CRT glass.</summary>
    public Color Fill
    {
        get => _fill;
        set
        {
            if (_fill == value)
                return;

            _fill = value;
            _dirty = true;
        }
    }

    /// <summary>Target accent color used by the corner glow, sweep, and sync lines.</summary>
    public Color Accent
    {
        get => _accentTarget;
        set => SetAccent(value, triggerPulse: false);
    }

    /// <summary>Overall strength of the CRT shader effect.</summary>
    public float Intensity
    {
        get => _intensity;
        set
        {
            var clamped = float.IsFinite(value) ? Math.Clamp(value, 0f, 2f) : 1f;
            if (MathF.Abs(_intensity - clamped) <= 0.0001f)
                return;

            _intensity = clamped;
            _dirty = true;
        }
    }

    public NinjaBackdrop()
    {
        _proto = IoCManager.Resolve<IPrototypeManager>();
        MouseFilter = MouseFilterMode.Ignore;
    }

    /// <summary>
    /// Smoothly transitions the shader accent over ~0.25s and optionally fires a sync pulse.
    /// </summary>
    public void SetAccent(Color target, bool triggerPulse = true, bool immediate = false)
    {
        if (immediate)
        {
            _accentStart = target;
            _accentCurrent = target;
            _accentTarget = target;
            _accentElapsed = AccentLerpSeconds;
            _dirty = true;
        }
        else if (_accentTarget != target)
        {
            _accentStart = _accentCurrent;
            _accentTarget = target;
            _accentElapsed = 0f;
            _dirty = true;
        }

        if (triggerPulse)
            TriggerPulse();
    }

    /// <summary>
    /// Fires a subtle momentary sync pulse.
    /// </summary>
    public void TriggerPulse(float strength = 0.25f)
    {
        var clamped = float.IsFinite(strength) ? Math.Clamp(strength, 0f, 0.45f) : 0.25f;
        if (clamped > _pulse)
        {
            _pulse = clamped;
            _dirty = true;
        }
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        var dt = (float) args.DeltaSeconds;
        if (dt <= 0f)
            return;

        if (_accentElapsed < AccentLerpSeconds)
        {
            _accentElapsed = MathF.Min(_accentElapsed + dt, AccentLerpSeconds);
            var rawT = _accentElapsed / AccentLerpSeconds;
            var smoothT = rawT * rawT * (3f - 2f * rawT);
            _accentCurrent = Color.InterpolateBetween(_accentStart, _accentTarget, smoothT);
            _dirty = true;
        }

        if (_pulse > 0f)
        {
            _pulse = MathF.Max(0f, _pulse - dt * PulseDecayRate);
            _dirty = true;
        }

        if (_dirty && _shader != null)
        {
            Push();
            _dirty = false;
        }
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        var box = PixelSizeBox;
        if (box.Width <= 0 || box.Height <= 0)
            return;

        _shader ??= CreateShader();
        if (_shader == null)
        {
            handle.DrawRect(box, _fill);
            return;
        }

        handle.UseShader(_shader);
        handle.DrawRect(box, Color.White);
        handle.UseShader(null);
    }

    private void Push()
    {
        if (_shader == null)
            return;

        _shader.SetParameter("base_color", _fill);
        _shader.SetParameter("accent", _accentCurrent);
        _shader.SetParameter("intensity", _intensity);
        _shader.SetParameter("pulse", _pulse * _pulse);
    }

    private ShaderInstance? CreateShader()
    {
        if (!_proto.TryIndex(ShaderId, out var prototype))
            return null;

        var instance = prototype.InstanceUnique();
        instance.SetParameter("base_color", _fill);
        instance.SetParameter("accent", _accentCurrent);
        instance.SetParameter("intensity", _intensity);
        instance.SetParameter("pulse", _pulse * _pulse);
        _dirty = false;
        return instance;
    }
}
