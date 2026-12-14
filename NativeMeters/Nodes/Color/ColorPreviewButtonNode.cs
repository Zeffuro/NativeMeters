using System;
using System.Numerics;
using KamiToolKit.Core.Enums;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;

namespace NativeMeters.Nodes.Color;

internal sealed class ColorPreviewButtonNode : ButtonBase
{
    private readonly ColorSquareNode square = new();
    private readonly float padding;

    public ColorPreviewButtonNode(float previewPadding = 6)
    {
        padding = previewPadding;
        square.SelectedColorPreviewBorderNode.Color = new Vector4(0, 0, 0, 1);
        square.AlphaLayerPreviewNode.WrapMode = WrapMode.Stretch;
        square.AttachNode(this);
        LoadTwoPartTimelines(this, square);
        InitializeComponentEvents();
    }

    public override Vector4 Color
    {
        get => square.Color;
        set => square.Color = value;
    }

    public override Vector2 Size
    {
        get => base.Size;
        set
        {
            base.Size = value;
            var side = Math.Max(4, value.Y - 2 * padding);
            square.Size = new Vector2(side + 2);
            square.SelectedColorPreviewBorderNode.Position = new Vector2(padding);
            square.SelectedColorPreviewBorderNode.Size = new Vector2(side);
            square.AlphaLayerPreviewNode.Position = square.SelectedColorPreviewNode.Position = new Vector2(padding + 2);
        }
    }
}
