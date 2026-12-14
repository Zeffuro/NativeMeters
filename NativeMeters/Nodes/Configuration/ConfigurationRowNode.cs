using System;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Layout;

namespace NativeMeters.Nodes.Configuration;

internal class ConfigurationRowNode : HorizontalListNode
{
    private float maximumWidth;
    internal LabelTextNode Label { get; private set; } = null!;

    public static NodeBuilder<ConfigurationRowNode> Create(string label, float maximumWidth = 360,
        float labelWidth = ConfigurationLayout.StandardLabelWidth, float height = ConfigurationLayout.ControlHeight)
        => Create<ConfigurationRowNode>(label, maximumWidth, labelWidth, height);

    public static NodeBuilder<ConfigurationRowNode> Create(LabelTextNode label, float maximumWidth)
        => Create<ConfigurationRowNode>(label, maximumWidth);

    protected static NodeBuilder<T> Create<T>(string label, float maximumWidth, float labelWidth,
        float height = ConfigurationLayout.ControlHeight) where T : ConfigurationRowNode, new()
        => Create<T>(new LabelTextNode
        {
            Size = new Vector2(labelWidth, height),
            TextFlags = TextFlags.Ellipsis,
            String = label,
        }, maximumWidth);

    private static NodeBuilder<T> Create<T>(LabelTextNode label, float maximumWidth)
        where T : ConfigurationRowNode, new()
    {
        var builder = new NodeBuilder<T>();
        var row = builder.Build();
        row.Label = label;
        row.Height = label.Height;
        row.maximumWidth = maximumWidth;
        builder.AddNode(label).Spacer(8);
        return builder;
    }

    protected override void OnUpdateSizes()
    {
        base.OnUpdateSizes();
        if (Width <= 0 || Nodes.Count < 3) return;

        var available = Width - Label.Width - Nodes[1].Width;
        for (var index = 3; index < Nodes.Count; index++)
        {
            if (Nodes[index].IsVisible) available -= Nodes[index].Width;
        }
        ConfigurationLayout.SetWidth(Nodes[2], Math.Clamp(available, 0, maximumWidth));
    }
}
