using System;
using System.Collections.Generic;
using System.Linq;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.Core.Layout;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Nodes;

namespace NativeMeters.Nodes.Configuration;

public interface IConfigurationNavigationNode
{
    IEnumerable<ConfigurationNavigationTarget> GetNavigationTargets();
}

public readonly struct ConfigurationNavigationTarget
{
    private readonly INavigationTarget target;

    public NodeBase Node { get; }
    public bool IsVisible => Node.IsVisible;

    private ConfigurationNavigationTarget(NodeBase node, INavigationTarget target)
    {
        Node = node;
        this.target = target;
    }

    public void SetNavigation(int navIndex, int navUp, int navDown, int navLeft, int navRight)
    {
        target.NavIndex = (byte)navIndex;
        target.NavUp = (byte)navUp;
        target.NavDown = (byte)navDown;
        target.NavLeft = (byte)navLeft;
        target.NavRight = (byte)navRight;
    }

    public static ConfigurationNavigationTarget From(ComponentNode node) => new(node, node);

    public static ConfigurationNavigationTarget From(NodeBase node, INavigationTarget navigable)
        => new(node, navigable);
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
        var targets = roots.SelectMany(EnumerateNavigationTargets)
            .Where(target => target.IsVisible)
            .ToList();
        var count = Math.Clamp(endIndex - startIndex, 0, targets.Count);

        for (var index = 0; index < targets.Count; index++)
        {
            if (index >= count)
            {
                targets[index].SetNavigation(0, 0, 0, 0, 0);
                continue;
            }

            var navIndex = startIndex + index;
            var up = index == 0 ? navUp : navIndex - 1;
            var down = index == count - 1 ? navDown : navIndex + 1;

            targets[index].SetNavigation(navIndex, up, down, navLeft, navRight);
        }

        return startIndex + count;
    }

    public static IReadOnlyList<ConfigurationNavigationTarget> GetNavigationTargets(NodeBase root)
        => EnumerateNavigationTargets(root).ToList();

    private static IEnumerable<ConfigurationNavigationTarget> EnumerateNavigationTargets(NodeBase node)
    {
        if (!node.IsVisible) yield break;

        if (node is IConfigurationNavigationNode navigationNode)
        {
            foreach (var target in navigationNode.GetNavigationTargets())
            {
                if (target.IsVisible) yield return target;
            }

            yield break;
        }

        if (node is ComponentNode componentNode)
        {
            yield return ConfigurationNavigationTarget.From(componentNode);
            yield break;
        }

        if (node is INavigationTarget navigable)
        {
            yield return ConfigurationNavigationTarget.From(node, navigable);
            yield break;
        }

        if (node is ILayoutListNode layoutNode)
        {
            var children = node is INavigationChildren group ? group.NavigationChildren : layoutNode.Nodes;
            foreach (var childNode in children)
            {
                foreach (var target in EnumerateNavigationTargets(childNode))
                {
                    yield return target;
                }
            }
        }
    }
}
