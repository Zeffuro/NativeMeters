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
    private DropdownRow<FontType> font = null!;
    private DropdownRow<AlignmentType> alignment = null!;
    private NumericInputNode fontSize = null!;
    private LabeledTextFlagsInputNode style = null!;

    internal static ComponentTypographyPanel Build(Action changed)
    {
        var builder = new NodeBuilder<ComponentTypographyPanel>();
        var panel = builder.Build();
        panel.FitContents = true;
        panel.ItemSpacing = 2;

        panel.font = DropdownRow.Component<FontType>("ComponentFont", value =>
        {
            panel.settings?.FontType = value;
            changed();
        });
        panel.alignment = DropdownRow.Component<AlignmentType>("ComponentAlignment", value =>
        {
            panel.settings?.AlignmentType = value;
            changed();
        });

        var size = ConfigurationRowNode.Create(Loc.Get("ComponentFontSize"), float.PositiveInfinity,
            ConfigurationLayout.ComponentLabelWidth);
        size.InputInt(14, 6, 72, value =>
        {
            panel.settings?.FontSize = (uint)value;
            changed();
        }, out panel.fontSize);

        panel.style = LabeledTextFlagsInputNode.Build("ComponentStyle", value =>
        {
            panel.settings?.TextFlags = value;
            changed();
        }, ConfigurationLayout.ComponentLabelWidth, float.PositiveInfinity);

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
