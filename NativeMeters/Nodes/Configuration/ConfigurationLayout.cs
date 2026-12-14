using System.Numerics;
using KamiToolKit.Core.Primitives;

namespace NativeMeters.Nodes.Configuration;

internal static class ConfigurationLayout
{
    public const float SectionSpacing = 10;
    public const float ControlHeight = 24;
    public const float TextInputHeight = 28;
    public const float ComponentLabelWidth = 120;
    public const float StandardLabelWidth = 160.0f;

    public static void SetSize(NodeBase node, Vector2 size)
    {
        var nativeSize = new Vector2((ushort)size.X, (ushort)size.Y);
        if (node.Size != nativeSize) node.Size = size;
    }

    public static void SetWidth(NodeBase node, float width)
    {
        if (node.Width != (ushort)width) node.Width = width;
    }
}
