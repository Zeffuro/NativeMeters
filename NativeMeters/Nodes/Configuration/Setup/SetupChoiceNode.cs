using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.UI.Nodes;
using NativeMeters.Localization;
using NativeMeters.Nodes.Input;

namespace NativeMeters.Nodes.Configuration.Setup;

internal sealed class SetupChoiceNode : ChoiceRow<int>, IConfigurationNavigationNode
{
    private const float LabelWidth = 108;
    private const float ArrowSize = 22;
    private const float Gap = 4;

    public static SetupChoiceNode Build(string title, IReadOnlyList<string> labels, int selected, Action<int> changed)
    {
        var builder = new NodeBuilder<SetupChoiceNode>();
        var row = builder.Build();
        row.Size = new Vector2(LabelWidth + (ArrowSize + Gap) * 2 + 100, ConfigurationLayout.ControlHeight);
        builder.AddNode(new LabelTextNode
        {
            Size = new Vector2(LabelWidth, row.Height),
            String = title,
            TextFlags = TextFlags.Ellipsis,
        });
        row.AddArrow(builder, CircleButtonIcon.LeftArrow, ArrowSize, Loc.Format("SetupPreviousChoice", title));
        builder.Spacer(Gap)
            .Combo(Enumerable.Range(0, labels.Count).ToList(), selected, Select,
                option => labels[option], out row.dropdown)
            .Spacer(Gap);
        row.AddArrow(builder, CircleButtonIcon.RightArrow, ArrowSize, Loc.Format("SetupNextChoice", title));
        return row;

        void Select(int option)
        {
            if (selected == option) return;
            selected = option;
            changed(option);
        }
    }

    public void SetTooltip(string text) => dropdown.TextTooltip = text;

    public IEnumerable<INavigationTarget> GetNavigationTargets()
        => IsVisible && IsEnabled ? NavigationChildren.OfType<INavigationTarget>() : [];
}
