using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using NativeMeters.Configuration;
using NativeMeters.Localization;
using NativeMeters.Nodes.Input;

namespace NativeMeters.Nodes.Configuration.Meter.Panels;

public sealed class ComponentVisualsPanel : IndentedListNode
{
    public override IEnumerable<NodeBase> NavigationChildren => base.NavigationChildren.Where(LayoutVisibilityScope.IsShown);

    private ComponentSettings? settings;
    private CategoryTextNode heading = null!;
    private DropdownRow<ColorMode> colorMode = null!;
    private DropdownRow<ProgressBarType> barType = null!;
    private DropdownRow<ProgressBarSizing> barSizing = null!;
    private DropdownRow<ProgressBarColorTreatment> barTint = null!;
    private CheckboxNode fillRightToLeft = null!;
    private CheckboxNode background = null!;
    private ComponentColorInputRowNode textColor = null!;
    private ComponentColorInputRowNode outlineColor = null!;
    private ComponentColorInputRowNode textBackground = null!;
    private ComponentColorInputRowNode barColor = null!;
    private ComponentColorInputRowNode barBackground = null!;

    internal static ComponentVisualsPanel Build(Action changed, Action layoutChanged)
    {
        var builder = new NodeBuilder<ComponentVisualsPanel>();
        var panel = builder.Build();
        panel.ItemSpacing = 2;

        panel.colorMode = DropdownRow.Component<ColorMode>("ComponentColoring", value =>
        {
            panel.settings?.ColorMode = value;
            changed();
        });
        panel.barType = DropdownRow.Component<ProgressBarType>("ComponentBarType", value =>
        {
            if (panel.settings is not { } current || current.ProgressBarType == value) return;
            var hadSizing = ProgressBarTypeOptions.SupportsPreservingEnds(current.ProgressBarType);
            current.ProgressBarType = value;
            if (hadSizing != ProgressBarTypeOptions.SupportsPreservingEnds(value)) layoutChanged();
            changed();
        }, ProgressBarTypeOptions.Ordered());
        panel.barSizing = DropdownRow.Component<ProgressBarSizing>("ComponentBarSizing", value =>
        {
            if (panel.settings is not { } current || current.ProgressBarSizing == value) return;
            current.ProgressBarSizing = value;
            changed();
        });
        panel.barTint = DropdownRow.Component<ProgressBarColorTreatment>("ComponentBarTint", value =>
        {
            panel.settings?.ProgressBarColorTreatment = value;
            changed();
        });

        var defaults = new ComponentSettings();
        panel.textColor = ColorRow("ComponentStaticColor", defaults.TextColor,
            (model, value) => model.TextColor = value);
        panel.outlineColor = ColorRow("ComponentOutlineColor", defaults.TextOutlineColor,
            (model, value) => model.TextOutlineColor = value);
        panel.textBackground = ColorRow("MeterBackgroundColor", defaults.TextBackgroundColor,
            (model, value) => model.TextBackgroundColor = value);
        panel.barColor = ColorRow("ComponentBarColor", defaults.BarColor,
            (model, value) => model.BarColor = value);
        panel.barBackground = ColorRow("ComponentBarBackground", defaults.BarBackgroundColor,
            (model, value) => model.BarBackgroundColor = value);

        builder.CategoryLabel(Loc.Get("ComponentVisuals"), out panel.heading)
            .AddNode(panel.colorMode)
            .AddNode(panel.textColor)
            .AddNode(panel.outlineColor)
            .AddNode(panel.barType)
            .AddNode(panel.barSizing)
            .AddNode(panel.barTint)
            .Checkbox(Loc.Get("ComponentFillRtl"), false, value =>
            {
                panel.settings?.ProgressBarFillRightToLeft = value;
                changed();
            }, out panel.fillRightToLeft)
            .AddNode(panel.barColor)
            .AddNode(panel.barBackground)
            .Checkbox(Loc.Get("MeterBackground"), false, value =>
            {
                panel.settings?.ShowBackground = value;
                changed();
            }, out panel.background)
            .AddNode(panel.textBackground);
        panel.heading.HeightPadding = 0;
        panel.heading.Height = 20;
        return panel;

        ComponentColorInputRowNode ColorRow(string key, Vector4 initial, Action<ComponentSettings, Vector4> set)
        {
            return ComponentColorInputRowNode.Build(key, initial, value =>
            {
                if (panel.settings == null) return;
                set(panel.settings, value);
                changed();
            });
        }
    }

    public override bool IsVisible
    {
        get => base.IsVisible;
        set
        {
            base.IsVisible = value;
            var text = value && settings?.Type == MeterComponentType.Text;
            var bar = value && settings?.Type == MeterComponentType.ProgressBar;
            heading.IsVisible = value;
            colorMode.IsVisible = text || bar;
            textColor.IsVisible = text || (value && settings?.Type == MeterComponentType.Background);
            outlineColor.IsVisible = background.IsVisible = textBackground.IsVisible = text;
            barType.IsVisible = barTint.IsVisible = fillRightToLeft.IsVisible = bar;
            barSizing.IsVisible = bar && ProgressBarTypeOptions.SupportsPreservingEnds(settings!.ProgressBarType);
            barColor.IsVisible = barBackground.IsVisible = bar;
        }
    }

    internal void LoadSettings(ComponentSettings component)
    {
        settings = component;
        if (component.Type is not (MeterComponentType.Text
            or MeterComponentType.ProgressBar
            or MeterComponentType.Background))
            return;

        textColor.Label.String = Loc.Get(component.Type == MeterComponentType.Background
            ? "ComponentPlateColor" : "ComponentStaticColor");
        colorMode.SelectedOption = component.ColorMode;
        textColor.CurrentColor = component.TextColor;
        outlineColor.CurrentColor = component.TextOutlineColor;
        background.SetValueSilent(component.ShowBackground);
        textBackground.CurrentColor = component.TextBackgroundColor;
        barType.SelectedOption = component.ProgressBarType;
        barSizing.SelectedOption = component.ProgressBarSizing;
        barTint.SelectedOption = component.ProgressBarColorTreatment;
        fillRightToLeft.SetValueSilent(component.ProgressBarFillRightToLeft);
        barColor.CurrentColor = component.BarColor;
        barBackground.CurrentColor = component.BarBackgroundColor;
    }
}
