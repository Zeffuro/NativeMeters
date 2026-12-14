using System;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using NativeMeters.Configuration;
using NativeMeters.Localization;
using NativeMeters.Nodes.Input;

namespace NativeMeters.Nodes.Configuration.Meter.Panels;

public sealed class ComponentTypographyPanel : VerticalListNode
{
    private ComponentSettings? settings;
    private ComponentEnumDropdownRowNode<FontType> font = null!;
    private ComponentEnumDropdownRowNode<AlignmentType> alignment = null!;
    private NumericInputNode fontSize = null!;
    private LabeledTextFlagsInputNode style = null!;

    internal static ComponentTypographyPanel Build(Action changed)
    {
        var builder = new NodeBuilder<ComponentTypographyPanel>();
        var panel = builder.Build();
        panel.FitContents = true;
        panel.ItemSpacing = 2;

        panel.font = new ComponentEnumDropdownRowNode<FontType>
        {
            LabelText = Loc.Get("ComponentFont"),
            Options = [.. Enum.GetValues<FontType>()],
            OnOptionSelected = value =>
            {
                panel.settings?.FontType = value;
                changed();
            },
        };
        panel.alignment = new ComponentEnumDropdownRowNode<AlignmentType>
        {
            LabelText = Loc.Get("ComponentAlignment"),
            Options = [.. Enum.GetValues<AlignmentType>()],
            OnOptionSelected = value =>
            {
                panel.settings?.AlignmentType = value;
                changed();
            },
        };

        var size = ConfigurationRowNode.Create(Loc.Get("ComponentFontSize"), float.PositiveInfinity,
            ConfigurationLayout.ComponentLabelWidth);
        size.InputInt(14, 6, 72, value =>
        {
            panel.settings?.FontSize = (uint)value;
            changed();
        }, out panel.fontSize);

        panel.style = new LabeledTextFlagsInputNode
        {
            Height = ConfigurationLayout.ControlHeight,
            LabelWidth = ConfigurationLayout.ComponentLabelWidth,
            MaximumControlWidth = float.PositiveInfinity,
            LabelText = Loc.Get("ComponentStyle"),
            OnValueChanged = value =>
            {
                panel.settings?.TextFlags = value;
                changed();
            },
        };

        builder.CategoryLabel(Loc.Get("ComponentTypography"), out var heading)
            .AddNode(panel.font)
            .AddNode(panel.alignment)
            .AddNode(size.Build())
            .AddNode(panel.style);
        heading.HeightPadding = 0;
        heading.Height = 20;
        return panel;
    }

    public override bool IsVisible
    {
        get => base.IsVisible;
        set
        {
            base.IsVisible = value;
            foreach (var row in Nodes) row.IsVisible = value;
        }
    }

    internal void LoadSettings(ComponentSettings component)
    {
        settings = component;
        if (component.Type != MeterComponentType.Text) return;

        font.SelectedOption = component.FontType;
        alignment.SelectedOption = component.AlignmentType;
        fontSize.SetValueSilent((int)component.FontSize);
        style.Value = component.TextFlags;
    }
}
