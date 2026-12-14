using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Nodes.Layout;
using NativeMeters.Configuration;

namespace NativeMeters.Nodes.Configuration.Meter.Sections;

public abstract class MeterConfigSection : CollapsingHeaderNode
{
    public override IEnumerable<NodeBase> NavigationChildren
        => IsCollapsed ? base.NavigationChildren.Take(1) : base.NavigationChildren;

    private const float HeaderHeight = 28.0f;
    protected const float ChildIndent = 8.0f;

    protected readonly Func<MeterSettings> GetMeterSettings;
    protected NodeBuilder<IndentedListNode> Content { get; } = new();
    private IndentedListNode ContentNode => Content.Build();
    private float? lastLayoutWidth;

    protected MeterSettings Settings => GetMeterSettings();
    protected float TabSize => ContentNode.TabSize;
    public bool IsInitialized { get; set; }

    protected MeterConfigSection(Func<MeterSettings> getSettings)
    {
        GetMeterSettings = getSettings;
        ContentNode.ItemSpacing = 2;
        base.AddNode(ContentNode);
        Collapse(false);
        StretchWidth = false;
    }

    public abstract void Refresh();

    protected override void OnSizeChanged()
    {
        if (lastLayoutWidth == Width) return;
        lastLayoutWidth = Width;
        base.OnSizeChanged();

        ApplyContentLayout();
    }

    public override void UpdateLayout()
    {
        if (Content != null)
        {
            ContentNode.IsVisible = !IsCollapsed;
            if (!IsCollapsed)
            {
                ApplyContentLayout();
                ContentNode.UpdateLayout();
            }
        }

        base.UpdateLayout();
    }

    protected override void OnUpdateLayout()
    {
        ContentNode.Position = new Vector2(ChildIndent, HeaderHeight + FirstItemSpacing);
    }

    protected override void OnUpdateSizes()
    {
        Height = IsCollapsed ? HeaderHeight : HeaderHeight + FirstItemSpacing + ContentNode.Height + ItemSpacing;
    }

    protected void RecalculateSectionLayout() => UpdateLayout();

    private void ApplyContentLayout()
    {
        if (Content == null) return;

        ContentNode.X = ChildIndent;
        ConfigurationLayout.SetWidth(ContentNode, Math.Max(0.0f, Width - ChildIndent));
    }
}
