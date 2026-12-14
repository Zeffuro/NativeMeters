using System;
using KamiToolKit.Controls.ConfigurationNodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using NativeMeters.Configuration;
using NativeMeters.Localization;

namespace NativeMeters.Nodes.Configuration.Meter;

public class MeterConfigurationNode : EntryConfigurationNode<MeterSettings>
{
    private readonly MeterDefinitionConfigurationNode activeNode;

    internal ScrollingNode<VerticalListNode> EditorScroll => activeNode.EditorScroll;

    internal MeterConfigurationNode(MeterImportConfirmationAddon importConfirmation,
        Action<MeterSettings>? onLabelChanged = null)
    {
        SelectAnItemTextNode.String = Loc.Get("MeterSelectOrCreate");

        activeNode = new MeterDefinitionConfigurationNode(importConfirmation, onLabelChanged);
        activeNode.AttachNode(ConfigurationContentNode);
    }

    protected override void PopulateEntryData(MeterSettings entry)
    {
        ConfigurationLayout.SetSize(activeNode, Size);
        activeNode.SetMeter(entry);
    }

    protected override void OnSizeChanged()
    {
        base.OnSizeChanged();
        ConfigurationLayout.SetSize(activeNode, Size);
    }
}
