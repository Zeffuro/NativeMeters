using System;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Layout;

namespace NativeMeters.Nodes.Configuration;

internal sealed class ConfigurationRowNode : HorizontalListNode
{
    private float maximumWidth;

    public static NodeBuilder<ConfigurationRowNode> Create(string label, float maximumWidth = 360,
        float labelWidth = ConfigurationLayout.StandardLabelWidth, float height = ConfigurationLayout.ControlHeight)
        => Create(new LabelTextNode
        {
            Size = new Vector2(labelWidth, height),
            TextFlags = TextFlags.Ellipsis,
            String = label,
        }, maximumWidth);

    public static NodeBuilder<ConfigurationRowNode> Create(LabelTextNode label, float maximumWidth)
    {
        var builder = new NodeBuilder<ConfigurationRowNode>();
        var row = builder.Build();
        row.Height = label.Height;
        row.maximumWidth = maximumWidth;
        builder.AddNode(label).Spacer(8);
        return builder;
    }

    protected override void OnUpdateSizes()
    {
        base.OnUpdateSizes();
        if (Width <= 0 || Nodes.Count < 3) return;

        var available = Width - Nodes[0].Width - Nodes[1].Width;
        for (var index = 3; index < Nodes.Count; index++)
        {
            if (Nodes[index].IsVisible) available -= Nodes[index].Width;
        }
        ConfigurationLayout.SetWidth(Nodes[2], Math.Clamp(available, 0, maximumWidth));
    }
}
