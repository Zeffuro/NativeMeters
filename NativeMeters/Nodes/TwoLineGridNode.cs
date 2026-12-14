using System.Diagnostics.CodeAnalysis;
using KamiToolKit.UI.Nodes.Layout;

namespace NativeMeters.Nodes;

internal sealed class TwoLineGridNode : GridNode
{
    [SetsRequiredMembers]
    public TwoLineGridNode() => GridSize = new(1, 2);
}
