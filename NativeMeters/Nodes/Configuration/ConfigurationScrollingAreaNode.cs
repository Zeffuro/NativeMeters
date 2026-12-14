using System;
using System.Collections.Generic;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using NativeMeters.Nodes.Configuration.General;

namespace NativeMeters.Nodes.Configuration;

internal sealed class ConfigurationPageNode : VerticalListNode
{
    internal const int FirstIndex = 7;

    public int TabIndex { get; set; }
    public int ToolbarSize { get; set; }

    protected override void OnNavigationUpdate()
    {
        if (TabIndex == 0) return;
        var first = FirstIndex + ToolbarSize;
        ConfigurationNavigation.Apply(this, first, ToolbarSize == 0 ? TabIndex : first - 1, TabIndex);
    }
}

public abstract class ConfigurationScrollingAreaNode : ScrollingNode<VerticalListNode>, INavigationChildren
{
    private readonly ImportExportResetNode? toolbar;

    IEnumerable<NodeBase> INavigationChildren.NavigationChildren
        => toolbar == null ? [ContentNode] : [toolbar, ContentNode];

    IEnumerable<INavigationTarget> INavigationChildren.GetNavigationTargets(NavigationEdge edge)
    {
        INavigationChildren entry = edge == NavigationEdge.Top && toolbar != null ? toolbar : ContentNode;
        return entry.GetNavigationTargets(edge);
    }

    private protected ConfigurationScrollingAreaNode(int tabIndex, ConfigurationPageNode? content = null,
        string? heading = null, Action? localReset = null)
        : base(content ?? new ConfigurationPageNode())
    {
        var page = (ConfigurationPageNode)ContentNode;
        page.TabIndex = tabIndex;
        page.StretchWidth = true;
        if (heading == null) return;

        toolbar = ImportExportResetNode.Build(tabIndex, heading, localReset);
        page.ToolbarSize = ConfigurationNavigation.GetNavigationTargets(toolbar).Count;
        toolbar.AttachNode(this);
    }

    private protected virtual void UpdateContentVisibility() { }

    protected override void OnSizeChanged()
    {
        using var visibility = new LayoutVisibilityScope(ContentNode);
        UpdateContentVisibility();
        var position = ScrollBarNode.ScrollPosition;
        base.OnSizeChanged();

        ContentNode.UpdateLayout();
        if (toolbar != null)
        {
            ConfigurationLayout.SetWidth(toolbar, Width);
            var top = Math.Min(toolbar.Height, Height);
            ClippingContentNode.Y = ScrollBarNode.Y = top;
            ClippingContentNode.Height = ScrollingCollisionNode.Height = ScrollBarNode.Height = Height - top;
        }
        ScrollBarNode.UpdateScrollParams();
        ScrollBarNode.ScrollPosition = Math.Clamp(position, 0, ScrollBarNode.ScrollMaxPosition);
    }
}
