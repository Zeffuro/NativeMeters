using System;
using System.Collections.Generic;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Primitives;
using KamiToolKit.Core.Layout;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;

namespace NativeMeters.Nodes.Configuration;

public class IndentedListNode : VerticalListNode
{
    public float CheckboxHeight { get; set; } = 20;
    public float TabSize { get; set; } = 18;
    public int TabStep { get; set; }

    public IndentedListNode()
    {
        LayoutFill = LayoutFill.Disabled;
        FitContents = true;
    }

    public void AddTab(int tabs) => TabStep += tabs;
    public void SubtractTab(int tabs) => TabStep -= tabs;

    public void AddNode(int tabs, NodeBase node)
    {
        AddNode(tabs, [node]);
    }

    public void AddNode(int tabs, IEnumerable<NodeBase> nodes)
    {
        var previous = TabStep;
        TabStep += tabs;
        base.AddNode(nodes);
        TabStep = previous;
    }

    public override void AddNode(NodeBase? node)
    {
        if (node != null) AddNode(0, node);
    }

    public override void AddNode(IEnumerable<NodeBase> nodes) => AddNode(0, nodes);

    protected override void AddNodeInternal(NodeBase node)
    {
        if (node is ILayoutFiller filler) filler.LayoutFill = LayoutFill.Disabled;
        node.X = TabStep * TabSize;
        base.AddNodeInternal(node);
    }

    protected override void OnUpdateLayout() { }

    protected override void OnUpdateSizes()
    {
        var y = FirstItemSpacing;
        foreach (var node in Nodes)
        {
            if (!node.IsVisible) continue;
            if (node is CheckboxNode checkbox)
            {
                var width = CheckboxHeight + checkbox.Label.GetTextDrawSize(considerScale: false).X + 4;
                if (StretchWidth && Width > 0)
                    width = Math.Clamp(Width - node.X - ItemSpacing, CheckboxHeight, width);

                ConfigurationLayout.SetSize(checkbox, new(width, CheckboxHeight));
                ConfigurationLayout.SetWidth(checkbox.Label, width - CheckboxHeight);
            }
            else if (StretchWidth && Width > 0)
            {
                node.Width = Math.Max(0, Width - node.X - ItemSpacing);
            }
            node.Y = y;
            y += node.Height + ItemSpacing;
        }

        if (FitContents) Height = y + ItemSpacing;
    }
}
