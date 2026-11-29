// AI GENERATED - Gemini 4 Neon
using System.Numerics;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Maths;

namespace Content.Client.Ninja.UI.Controls;

/// <summary>
/// A single tip, presented as a real interface icon. Clicking pins it into the detail panel.
/// </summary>
public sealed class NinjaTipIcon : ContainerButton
{
    public const string PinnedClass = "pinned";

    private static readonly Color IdleIconTint = new(0.72f, 0.80f, 0.77f, 1f);

    private readonly Texture? _icon;
    private bool _pinned;

    public NinjaTipIcon(string iconName, Color tint, string title, string body)
    {
        MinWidth = 48;
        MinHeight = 48;
        DefaultCursorShape = CursorShape.Pointer;

        Tint = tint;

        _icon = LoadIcon(iconName);

        AddStyleClass("NinjaUiTipIcon");
        OnPressed += _ => OnPinned?.Invoke(this);
    }

    /// <summary>Accent colour used for hover and pinned states.</summary>
    public Color Tint { get; }

    /// <summary>Raised when this tip is clicked.</summary>
    public event Action<NinjaTipIcon>? OnPinned;

    /// <summary>
    /// Loads a VerbIcons SVG by name, returning null if the art is missing so the control
    /// degrades to a dot instead of throwing.
    /// </summary>
    public static Texture? LoadIcon(string name)
    {
        var cache = IoCManager.Resolve<Robust.Client.ResourceManagement.IResourceCache>();
        var path = new Robust.Shared.Utility.ResPath($"/Textures/Interface/VerbIcons/{name}.svg.192dpi.png");

        // GetResource, not TryGetResource: the latter only returns resources that already
        // happen to be cached, so icons nobody else loaded would silently fail.
        try
        {
            return cache.GetResource<Robust.Client.ResourceManagement.TextureResource>(path).Texture;
        }
        catch (Exception)
        {
            // Missing art must not take the whole window down.
            return null;
        }
    }

    /// <summary>Whether this tip is the one shown in the detail panel.</summary>
    public bool Pinned
    {
        get => _pinned;
        set
        {
            _pinned = value;

            if (value)
                AddStyleClass(PinnedClass);
            else
                RemoveStyleClass(PinnedClass);
        }
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var center = PixelSize / 2f;

        if (_icon != null)
        {
            var s = 24f * UIScale;
            var rect = UIBox2.FromDimensions(center - new Vector2(s / 2f, s / 2f), new Vector2(s, s));
            handle.DrawTextureRect(
                _icon,
                rect,
                _pinned || DrawMode != DrawModeEnum.Normal ? Color.White : IdleIconTint);
        }
        else
        {
            handle.DrawCircle(center, 4f * UIScale, Tint.WithAlpha(0.8f));
        }

        // Pinned tips get a soft halo so the current selection is obvious.
        if (_pinned)
            handle.DrawCircle(center, 19f * UIScale, Tint.WithAlpha(0.18f), filled: false);
    }
}
