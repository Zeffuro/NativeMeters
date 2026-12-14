using System;
using System.Collections.Generic;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Layout;
using KamiToolKit.Core.Primitives;

namespace NativeMeters.Nodes.Configuration;

internal sealed class LayoutVisibilityScope : IDisposable
{
    private const DrawFlags FullyClipped = (DrawFlags)0x40000;
    private List<NodeBase>? clippedRows;

    public LayoutVisibilityScope(NodeBase root) => Include(root);

    internal static bool IsShown(NodeBase node)
        => node.IsVisible || ((node.DrawFlags & FullyClipped) != 0 && (node.NodeFlags & NodeFlags.Visible) != 0);

    public static void SetVisible(NodeBase node, bool visible)
    {
        using var scope = (node.DrawFlags & FullyClipped) != 0 ? new LayoutVisibilityScope(node) : null;
        node.IsVisible = visible;
    }

    private void Include(NodeBase node)
    {
        if ((node.DrawFlags & FullyClipped) != 0)
        {
            (clippedRows ??= []).Add(node);
            node.DrawFlags &= ~FullyClipped;
        }

        if (node is ILayoutListNode layout)
        {
            foreach (var child in layout.Nodes)
                Include(child);
        }
    }

    public void Dispose()
    {
        if (clippedRows == null) return;

        foreach (var row in clippedRows)
            row.DrawFlags |= FullyClipped;
    }
}
