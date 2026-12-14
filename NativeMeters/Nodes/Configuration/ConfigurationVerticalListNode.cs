using KamiToolKit.Core.Layout;
using KamiToolKit.UI.Nodes.Layout;

namespace NativeMeters.Nodes.Configuration;

internal sealed class ConfigurationVerticalListNode : VerticalListNode
{
    public override void UpdateLayout()
    {
        foreach (var node in Nodes)
        {
            if (!node.IsVisible) continue;
            if (StretchWidth) ConfigurationLayout.SetWidth(node, Width);
            if (node is ILayoutListNode layout) layout.UpdateLayout();
        }

        base.UpdateLayout();
    }
}
