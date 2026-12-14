using System.Numerics;
using KamiToolKit.UI.Nodes.Components;
using NativeMeters.Nodes.Color;

namespace AetherBags.Nodes.Color;

public class ColorPreviewButtonNode : ButtonBase
{
    private readonly ColorPreviewNode _colorPreview;

    public ColorPreviewButtonNode(float previewPadding = 6)
    {
        _colorPreview = new ColorPreviewNode(previewPadding)
        {
            IsVisible = true,
            Position = Vector2.Zero,
            Size = base.Size,
        };

        _colorPreview.AttachNode(this);

        LoadTimelines();

        InitializeComponentEvents();
    }

    public override bool IsVisible
    {
        get => base.IsVisible;
        set
        {
            base.IsVisible = value;
            _colorPreview.IsVisible = value;
        }
    }

    public override Vector4 Color
    {
        get => _colorPreview.Color;
        set => _colorPreview.Color = value;
    }

    public override Vector2 Size
    {
        get => base.Size;
        set
        {
            base.Size = value;
            _colorPreview.Size = new Vector2(value.Y);
        }
    }

    private void LoadTimelines()
        => LoadTwoPartTimelines(this, _colorPreview);
}
