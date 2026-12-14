using System;
using System.Collections.Generic;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.Core.Interfaces.Nodes;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using NativeMeters.Data.Stats;
using NativeMeters.Localization;
using NativeMeters.Nodes.Configuration;

namespace NativeMeters.Nodes.Input;

internal static class DropdownRow
{
    internal static DropdownRow<T> ForEnum<T>(string key, Action<T> select, List<T>? options = null,
        float labelWidth = ConfigurationLayout.StandardLabelWidth, bool arrows = true, float maxWidth = 360)
        where T : struct, Enum
        => DropdownRow<T>.Build(Loc.Get(key), options ?? [.. Enum.GetValues<T>()], select,
            value => Loc.EnumLabel(value), labelWidth, arrows, maxWidth);

    internal static DropdownRow<T> Component<T>(string key, Action<T> select, List<T>? options = null, bool arrows = true)
        where T : struct, Enum
        => ForEnum(key, select, options, ConfigurationLayout.ComponentLabelWidth, arrows, float.PositiveInfinity);

    internal static DropdownRow<string> Stat(string key, Action<string> select,
        float labelWidth = ConfigurationLayout.StandardLabelWidth, float maxWidth = 360)
        => DropdownRow<string>.Build(Loc.Get(key), StatSelector.GetAvailableStatSelectors(), select,
            Loc.StatLabel, labelWidth, maxWidth: maxWidth);
}

internal abstract class ChoiceRow<T> : HorizontalListNode
{
    protected CircleButtonNode? previous;
    protected CircleButtonNode? next;
    protected DropDownNode<T> dropdown = null!;

    internal bool IsEnabled
    {
        get => dropdown.IsEnabled;
        set
        {
            if (dropdown.IsEnabled == value) return;
            if (!value) Collapse();
            dropdown.IsEnabled = value;
            if (previous != null && next != null) previous.IsEnabled = next.IsEnabled = value;
            Alpha = value ? 1 : 0.45f;
        }
    }

    public override bool IsVisible
    {
        get => base.IsVisible;
        set
        {
            base.IsVisible = value;
            if (!value && dropdown != null) Collapse();
        }
    }

    internal void Collapse() => dropdown.Collapse(playSoundEffect: false);

    protected void AddArrow(NodeBuilder builder, CircleButtonIcon icon, float size, string tooltip)
    {
        if (icon == CircleButtonIcon.LeftArrow)
            builder.CircleButton(icon, () => Step(-1), out previous, Configure);
        else
            builder.CircleButton(icon, () => Step(1), out next, Configure);

        void Configure(ICircleButtonNode button)
        {
            button.Size = new Vector2(size);
            button.Y = (Height - size) / 2;
            button.TextTooltip = tooltip;
        }
    }

    private void Step(int direction)
    {
        if (!IsEnabled || !IsVisible || previous is not { IsVisible: true } || next is not { IsVisible: true }) return;

        Collapse();
        var options = dropdown.Options;
        if (options.Count < 2) return;
        var index = dropdown.SelectedOption is { } selected ? options.IndexOf(selected) : -1;
        if (index < 0) index = direction > 0 ? options.Count - 1 : 0;

        var option = options[(index + direction + options.Count) % options.Count];
        dropdown.SelectedOption = option;
        dropdown.OnOptionSelected?.Invoke(option);
    }
}

internal sealed class DropdownRow<T> : ChoiceRow<T>
{
    private const float ArrowSize = 18;
    private const float Gap = 4;
    private const float MinimumLabelWidth = 92;
    private const float MinimumDropdownWidth = 96;

    private float labelWidth;
    private float maxWidth;
    private bool showArrows;
    private LabelTextNode label = null!;

    internal static DropdownRow<T> Build(string title, List<T> options, Action<T> select,
        Func<T, string> optionLabel, float labelWidth, bool arrows = true, float maxWidth = 360)
    {
        var builder = new NodeBuilder<DropdownRow<T>>();
        var row = builder.Build();
        row.Height = ConfigurationLayout.ControlHeight;
        row.ItemSpacing = Gap;
        row.labelWidth = labelWidth;
        row.maxWidth = maxWidth;
        row.label = new LabelTextNode { String = title, Height = row.Height, TextFlags = TextFlags.Ellipsis };
        builder.AddNode(row.label);
        if (arrows)
            row.AddArrow(builder, CircleButtonIcon.LeftArrow, ArrowSize, Loc.Get("CommonPreviousOption"));

        builder.Combo(options, select, value => optionLabel(value), out row.dropdown,
            node => node.LayoutFill = LayoutFill.Disabled);

        if (arrows)
            row.AddArrow(builder, CircleButtonIcon.RightArrow, ArrowSize, Loc.Get("CommonNextOption"));

        return row;
    }

    internal T? SelectedOption
    {
        get => dropdown.SelectedOption;
        set => dropdown.SelectedOption = value;
    }

    public override IEnumerable<NodeBase> NavigationChildren
    {
        get
        {
            if (dropdown == null) return [];
            return showArrows ? [previous!, dropdown, next!] : [dropdown];
        }
    }

    protected override IEnumerable<INavigationTarget> GetNavigationTargets(NavigationEdge edge)
        => showArrows && edge is NavigationEdge.Top or NavigationEdge.Bottom
            ? [dropdown, previous!, next!]
            : base.GetNavigationTargets(edge);

    public override bool IsVisible
    {
        get => base.IsVisible;
        set
        {
            base.IsVisible = value;
            if (dropdown == null) return;
            label.IsVisible = dropdown.IsVisible = value;
            UpdateLayout();
        }
    }

    protected override void OnUpdateSizes()
    {
        base.OnUpdateSizes();
        if (dropdown == null) return;
        var controlX = Math.Min(Width, labelWidth + 8);
        var available = Math.Min(maxWidth, Width - controlX);

        showArrows = previous != null && next != null && dropdown.Options.Count > 1
            && controlX >= MinimumLabelWidth + ArrowSize + Gap
            && available >= MinimumDropdownWidth + ArrowSize + Gap;
        if (previous != null && next != null)
            previous.IsVisible = next.IsVisible = IsVisible && showArrows;

        var arrowSpace = showArrows ? ArrowSize + Gap : 0;
        ConfigurationLayout.SetWidth(label, Math.Max(0, controlX - Gap - arrowSpace));
        ConfigurationLayout.SetWidth(dropdown, available - arrowSpace);
    }
}
