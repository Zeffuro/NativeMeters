using System.Drawing;
using System.IO;
using System.Numerics;
using Dalamud.Interface;
using KamiToolKit.Core.Enums;
using KamiToolKit.UI.Nodes;
using NativeMeters.Services;

namespace NativeMeters.Nodes.Color;

public class ColorPreviewNode : ResNode
{
    private readonly ColorImageNode colorBackground;
    private readonly ImGuiImageNode alphaLayer;
    private readonly ColorImageNode colorForeground;

    private readonly float padding;

    public ColorPreviewNode(float padding)
    {
        this.padding = padding;
        base.Size = new Vector2(64, 64);

        colorBackground = new ColorImageNode
        {
            IsVisible = true,
            Color = KnownColor.Black.Vector(),
            FitTexture = true,
        };
        colorBackground.AttachNode(this);

        alphaLayer = new ImGuiImageNode
        {
            IsVisible = true,
            TexturePath = GetAlphaTexturePath(),
            WrapMode = WrapMode.Stretch,
        };
        alphaLayer.AttachNode(this);

        colorForeground = new ColorImageNode
        {
            IsVisible = true,
            Color = KnownColor.White.Vector(),
            FitTexture = true,
        };
        colorForeground.AttachNode(this);

        UpdateLayout();
    }

    public override Vector4 Color
    {
        get => colorForeground.Color;
        set => colorForeground.Color = value;
    }

    public override bool IsVisible
    {
        get => base.IsVisible;
        set
        {
            base.IsVisible = value;
            colorBackground.IsVisible = value;
            alphaLayer.IsVisible = value;
            colorForeground.IsVisible = value;
        }
    }

    public override Vector2 Size
    {
        get => base.Size;
        set
        {
            base.Size = value;
            UpdateLayout();
        }
    }

    public ColorImageNode BackgroundNode => colorBackground;
    public ColorImageNode ForegroundNode => colorForeground;

    private void UpdateLayout()
    {
        var inset = new Vector2(padding);
        var innerInset = inset + new Vector2(2);
        colorBackground.Position = inset;
        colorBackground.Size = Vector2.Max(Vector2.Zero, base.Size - inset * 2);
        alphaLayer.Position = colorForeground.Position = innerInset;
        alphaLayer.Size = colorForeground.Size = Vector2.Max(Vector2.Zero, base.Size - innerInset * 2);
    }

    private static string GetAlphaTexturePath()
    {
        var baseDir = Service.PluginInterface.AssemblyLocation.Directory!.FullName;
        return Path.Combine(baseDir, "Assets", "alpha_background.png");
    }
}
