using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Nodes;

namespace NativeMeters.Extensions;

internal static class ComponentNodeExtensions
{
    public static void DisableCollisionNode(this ComponentNode node)
        => node.CollisionNode.NodeFlags = 0;
}
