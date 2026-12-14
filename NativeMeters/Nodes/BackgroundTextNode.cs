using System;
using System.Drawing;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Extensions;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Simplified;
using Lumina.Text.ReadOnly;

namespace NativeMeters.Nodes;

public class BackgroundTextNode : ResNode
{
    public readonly NineGridNode BackgroundNode;
    public readonly TextNode TextNode;
    public bool ConstrainBackground { get; init; }

    public BackgroundTextNode()
    {
        BackgroundNode = new SimpleNineGridNode {
            TexturePath = "ui/uld/ToolTipS.tex",
            TextureCoordinates = Vector2.Zero,
            TextureSize = new Vector2(32.0f, 24.0f),
            TopOffset = 10, BottomOffset = 10, LeftOffset = 15, RightOffset = 15,
            Position = Vector2.Zero,
            AddColor = KnownColor.Black.Vector3()
        };
        BackgroundNode.AttachNode(this);

        TextNode = new TextNode {
            TextFlags = TextFlags.Edge,
            FontType = FontType.TrumpGothic,
            FontSize = 18,
            AlignmentType = AlignmentType.Left,
            Position = Vector2.Zero,
        };
        TextNode.AttachNode(this);
    }

    public void UpdateLayout()
    {
        RecalculateBackgroundSize();
    }

    private void RecalculateBackgroundSize()
    {
        var textSize = TextNode.GetTextDrawSize(considerScale: false);

        float textWidth = textSize.X > 0 ? textSize.X : 10.0f;
        float textHeight = textSize.Y > 0 ? textSize.Y : 10.0f;

        // Background size based on actual text size plus padding
        var minimumSize = new Vector2(30, 20);
        var bgSize = Vector2.Max(minimumSize, new Vector2(textWidth, textHeight) + Padding * 2);
        if (ConstrainBackground)
        {
            bgSize = Vector2.Min(bgSize, Size);
            var nativeSize = Vector2.Max(bgSize, minimumSize);
            BackgroundNode.Size = nativeSize;
            BackgroundNode.Scale = bgSize / nativeSize;
        }
        else
        {
            BackgroundNode.Size = bgSize;
        }

        float bgX = TextNode.AlignmentType switch
        {
            AlignmentType.Center or AlignmentType.Top or AlignmentType.Bottom
                => (TextNode.Width - bgSize.X) / 2,

            AlignmentType.Right or AlignmentType.TopRight or AlignmentType.BottomRight
                => TextNode.Width - bgSize.X + Padding.X,

            _ => -Padding.X
        };

        float bgY = TextNode.AlignmentType switch
        {
            AlignmentType.Bottom or AlignmentType.BottomLeft or AlignmentType.BottomRight
                => TextNode.Height - bgSize.Y + Padding.Y,

            AlignmentType.Top or AlignmentType.TopLeft or AlignmentType.TopRight
                => -Padding.Y,

            _ => (TextNode.Height - bgSize.Y) / 2
        };

        var position = new Vector2(bgX, bgY);
        BackgroundNode.Position = ConstrainBackground
            ? Vector2.Clamp(position, Vector2.Zero, Size - bgSize)
            : position;
    }

    public ReadOnlySeString String
    {
        get => TextNode.String;
        set
        {
            if (TextNode.String == value) return;
            TextNode.String = value;
            UpdateLayout();
        }
    }

    public int FontSize
    {
        get => (int)TextNode.FontSize;
        set
        {
            if (FontSize == value) return;
            TextNode.FontSize = (uint)value;
            UpdateLayout();
        }
    }

    public FontType FontType
    {
        get => TextNode.FontType;
        set
        {
            if (FontType == value) return;
            TextNode.FontType = value;
            UpdateLayout();
        }
    }

    public bool ShowBackground
    {
        get => BackgroundNode.IsVisible;
        set => BackgroundNode.IsVisible = value;
    }

    public Vector4 BackgroundColor
    {
        get;
        set
        {
            field = value;
            BackgroundNode.Color = new Vector4(1, 1, 1, value.W);
            BackgroundNode.AddColor = new Vector3(value.X, value.Y, value.Z);
        }
    }

    public Vector4 TextColor
    {
        get => TextNode.TextColor;
        set => TextNode.TextColor = value;
    }

    public Vector4 TextOutlineColor
    {
        get => TextNode.TextOutlineColor;
        set => TextNode.TextOutlineColor = value;
    }

    public TextFlags TextFlags
    {
        get => TextNode.TextFlags;
        set
        {
            if (TextFlags == value) return;
            TextNode.TextFlags = value;
            UpdateLayout();
        }
    }

    public AlignmentType AlignmentType
    {
        get => TextNode.AlignmentType;
        set
        {
            if (AlignmentType == value) return;
            TextNode.AlignmentType = value;
            RecalculateBackgroundSize();
        }
    }

    public Vector2 Padding
    {
        get;
        set
        {
            if (field == value) return;
            field = value;
            RecalculateBackgroundSize();
        }
    } = new(6, 2);

    public override float Width
    {
        get => base.Width;
        set
        {
            if (base.Width != (ushort)value) base.Width = value;
        }
    }

    public override float Height
    {
        get => base.Height;
        set
        {
            if (base.Height != (ushort)value) base.Height = value;
        }
    }

    public override Vector2 Size
    {
        get => base.Size;
        set
        {
            var nativeSize = new Vector2((ushort)value.X, (ushort)value.Y);
            if (base.Size != nativeSize) base.Size = value;
        }
    }

    protected override void OnSizeChanged()
    {
        TextNode.Size = Size;
        RecalculateBackgroundSize();
    }
}
