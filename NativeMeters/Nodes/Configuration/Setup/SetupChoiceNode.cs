using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using NativeMeters.Localization;

namespace NativeMeters.Nodes.Configuration.Setup;

internal sealed class SetupChoiceNode : HorizontalListNode, IConfigurationNavigationNode
{
    private const float LabelWidth = 108;
    private const float ArrowSize = 22;
    private const float Gap = 4;
    private CircleButtonNode previous = null!;
    private DropDownNode<int> dropdown = null!;
    private CircleButtonNode next = null!;
    private Action<int> changed = null!;
    private int index;

    public static SetupChoiceNode Build(string title, IReadOnlyList<string> labels, int selected, Action<int> changed)
    {
        var builder = new NodeBuilder<SetupChoiceNode>();
        var row = builder.Build();
        row.index = selected;
        row.changed = changed;
        row.Size = new Vector2(LabelWidth + (ArrowSize + Gap) * 2 + 100, ConfigurationLayout.ControlHeight);
        builder.AddNode(new LabelTextNode
            {
                Size = new Vector2(LabelWidth, row.Height),
                String = title,
                TextFlags = TextFlags.Ellipsis,
            })
            .CircleButton(CircleButtonIcon.LeftArrow, () => row.Step(-1), out row.previous,
                node => node.Size = new Vector2(ArrowSize))
            .Spacer(Gap)
            .Combo(Enumerable.Range(0, labels.Count).ToList(), selected, row.Select,
                option => labels[option], out row.dropdown)
            .Spacer(Gap)
            .CircleButton(CircleButtonIcon.RightArrow, () => row.Step(1), out row.next,
                node => node.Size = new Vector2(ArrowSize));

        row.previous.TextTooltip = Loc.Format("SetupPreviousChoice", title);
        row.next.TextTooltip = Loc.Format("SetupNextChoice", title);
        row.previous.Y = row.next.Y = (row.Height - ArrowSize) / 2;
        return row;
    }

    public bool IsEnabled
    {
        get => dropdown.IsEnabled;
        set
        {
            if (dropdown.IsEnabled == value) return;
            if (!value) Collapse();
            previous.IsEnabled = dropdown.IsEnabled = next.IsEnabled = value;
            Alpha = value ? 1f : 0.45f;
        }
    }

    public void SetTooltip(string text) => dropdown.TextTooltip = text;

    public void Collapse() => dropdown.Collapse(playSoundEffect: false);

    public IEnumerable<ConfigurationNavigationTarget> GetNavigationTargets()
    {
        if (!IsEnabled) yield break;
        yield return ConfigurationNavigationTarget.From(previous);
        yield return ConfigurationNavigationTarget.From(dropdown);
        yield return ConfigurationNavigationTarget.From(next);
    }

    private void Step(int offset)
    {
        if (!IsEnabled) return;
        Collapse();
        var count = dropdown.Options.Count;
        var selected = (index + offset + count) % count;
        dropdown.SelectedOption = selected;
        Select(selected);
    }

    private void Select(int selected)
    {
        if (index == selected) return;
        index = selected;
        changed(selected);
    }
}
