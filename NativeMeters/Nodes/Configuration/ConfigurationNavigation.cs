using System;
using System.Collections.Generic;
using System.Linq;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Layout;

namespace NativeMeters.Nodes.Configuration;

public interface IConfigurationNavigationNode
{
    IEnumerable<INavigationTarget> GetNavigationTargets();
}

internal static class ConfigurationNavigation
{
    internal const byte PreviewIndex = byte.MaxValue;
    internal const int FirstPopupIndex = PreviewIndex - 16;

    public static void ApplyTabs(TabBarNode tabs, int start, int up, int down)
    {
        foreach (var target in tabs.NavigationChildren.OfType<INavigationTarget>())
        {
            target.NavIndex = (byte)start++;
            target.NavUp = (byte)up;
            target.NavDown = (byte)down;
        }
        tabs.UpdateNavigation();
    }

    public static int Apply(NodeBase root, int startIndex, int navUp, int navDown, int navLeft = 0, int navRight = 0)
    {
        return Apply([root], startIndex, navUp, navDown, navLeft, navRight);
    }

    public static int Apply(IEnumerable<NodeBase> roots, int startIndex, int navUp, int navDown, int navLeft, int navRight,
        int endIndex = PreviewIndex)
    {
        var targets = roots.SelectMany(EnumerateNavigationTargets).ToList();
        var count = Math.Clamp(endIndex - startIndex, 0, targets.Count);

        for (var index = 0; index < targets.Count; index++)
        {
            var target = targets[index];
            if (index >= count)
            {
                target.NavIndex = target.NavUp = target.NavDown = target.NavLeft = target.NavRight = 0;
                continue;
            }

            var navIndex = startIndex + index;
            target.NavIndex = (byte)navIndex;
            target.NavUp = (byte)(index == 0 ? navUp : navIndex - 1);
            target.NavDown = (byte)(index == count - 1 ? navDown : navIndex + 1);
            target.NavLeft = (byte)navLeft;
            target.NavRight = (byte)navRight;
        }

        return startIndex + count;
    }

    public static IReadOnlyList<INavigationTarget> GetNavigationTargets(NodeBase root)
        => EnumerateNavigationTargets(root).ToList();

    private static IEnumerable<INavigationTarget> EnumerateNavigationTargets(NodeBase node)
    {
        if (!node.IsVisible) yield break;

        if (node is IConfigurationNavigationNode navigationNode)
        {
            foreach (var target in navigationNode.GetNavigationTargets())
            {
                if (target is NodeBase { IsVisible: true }) yield return target;
            }

            yield break;
        }

        if (node is INavigationTarget navigable)
        {
            yield return navigable;
            yield break;
        }

        if (node is not LayoutNode group) yield break;

        foreach (var child in group.NavigationChildren)
        {
            foreach (var target in EnumerateNavigationTargets(child))
                yield return target;
        }
    }
}
