using System;
using System.Linq;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using NativeMeters.Configuration;
using NativeMeters.Data.Stats;
using NativeMeters.Nodes.Color;
using NativeMeters.Nodes.Input;
using NativeMeters.Localization;

namespace NativeMeters.Nodes.Configuration.Meter.Sections;

public sealed class MeterDisplaySection : MeterConfigSection
{
    private readonly LabeledEnumDropdownNode<MeterLayout> layoutDropdown;
    private readonly LabeledDropdownNode statDropdown;
    private readonly NumericInputNode maxRowsInput;
    private readonly NumericInputNode scaleInput;
    private readonly CheckboxNode backgroundCheckbox;
    private readonly LabeledEnumDropdownNode<MeterBackgroundStyle> backgroundStyleDropdown;
    private readonly ColorInputRow backgroundColorInput;
    private readonly CheckboxNode headerToggle;
    private readonly NumericInputNode headerHeightInput;
    private readonly CheckboxNode footerToggle;
    private readonly NumericInputNode footerHeightInput;
    private readonly NumericInputNode rowHeightInput;
    private readonly NumericInputNode rowSpacingInput;
    private readonly CheckboxNode scrollbarToggle;
    private readonly CheckboxNode showLimitBreakToggle;
    private readonly CheckboxNode showNonPlayerToggle;
    private readonly CheckboxNode showPinSelfToggle;
    private readonly CheckboxNode keepSelfVisibleToggle;
    private readonly CheckboxNode selfHighlightToggle;
    private readonly LabeledEnumDropdownNode<SelfTextOverrideMode> selfTextTargetDropdown;
    private readonly CheckboxNode selfTextColorToggle;
    private readonly ColorInputRow selfTextColorInput;
    private readonly CheckboxNode selfTextOutlineColorToggle;
    private readonly ColorInputRow selfTextOutlineColorInput;
    private readonly CheckboxNode selfBarColorToggle;
    private readonly ColorInputRow selfBarColorInput;
    private readonly CheckboxNode selfTextStyleToggle;
    private readonly NumericInputNode selfTextFontSizeInput;
    private readonly LabeledEnumDropdownNode<FontType> selfTextFontTypeDropdown;
    private readonly LabeledTextFlagsInputNode selfTextFlagsInput;
    private readonly LabelTextNode rowHeightLabel = new();
    private readonly LabelTextNode rowSpacingLabel = new();

    private SelfRowOverrideSettings SelfRowOverride => Settings.SelfRowOverride;

    public MeterDisplaySection(
        Func<MeterSettings> getSettings,
        Action onLayoutChanged,
        Action<MeterSettings>? onLabelChanged)
        : base(getSettings)
    {
        Settings.EnsureInitialized();
        var list = Content.Build();
        layoutDropdown = new LabeledEnumDropdownNode<MeterLayout>
        {
            ShowStepButtons = true,
            Height = ConfigurationLayout.ControlHeight,
            LabelText = Loc.Get("MeterLayout"),
            Options = Enum.GetValues<MeterLayout>().ToList(),
            OnOptionSelected = value =>
            {
                if (Settings.Layout == value) return;
                Settings.Layout = value;
                ApplyDisplayDependencyState();
                onLayoutChanged();
                System.OverlayManager.Setup();
            },
        };
        statDropdown = new LabeledDropdownNode
        {
            ShowStepButtons = true,
            Height = ConfigurationLayout.ControlHeight,
            LabelText = Loc.Get("MeterSortBy"),
            GetOptionLabel = Loc.StatLabel,
            Options = StatSelector.GetAvailableStatSelectors(),
            OnOptionSelected = value =>
            {
                Settings.StatToTrack = value;
                onLabelChanged?.Invoke(Settings);
            },
        };

        Content.AddNode(layoutDropdown).AddNode(statDropdown);
        maxRowsInput = Number("MeterMaxCombatants", Settings.MaxCombatants, 1, 40,
            value => Settings.MaxCombatants = value);
        scaleInput = Number("MeterScale", Settings.Scale, 10, 400, value => Settings.Scale = value);
        scaleInput.Step = 10;
        rowHeightInput = Number("MeterRowHeight", (int)Settings.RowHeight, 10, 100, value =>
        {
            Settings.RowHeight = value;
            System.OverlayManager.Setup();
        }, rowHeightLabel);
        rowSpacingInput = Number("MeterRowSpacing", (int)Settings.RowSpacing, 0, 100,
            value => Settings.RowSpacing = value, rowSpacingLabel);

        Content.Checkbox(Loc.Get("MeterScrollbar"), Settings.ShowScrollbar,
            value => Settings.ShowScrollbar = value, out scrollbarToggle)
            .Checkbox(Loc.Get("MeterBackground"), Settings.ShowWindowBackground, value =>
            {
                Settings.ShowWindowBackground = value;
                ApplyDisplayDependencyState();
            }, out backgroundCheckbox);
        list.AddTab(1);
        backgroundColorInput = ColorRow("MeterBackgroundColor", Settings.WindowColor, new MeterSettings().WindowColor,
            value => Settings.WindowColor = value);
        backgroundStyleDropdown = new LabeledEnumDropdownNode<MeterBackgroundStyle>
        {
            ShowStepButtons = true,
            LabelWidth = ConfigurationLayout.StandardLabelWidth - TabSize,
            Height = ConfigurationLayout.ControlHeight,
            LabelText = Loc.Get("MeterBackgroundStyle"),
            Options = Enum.GetValues<MeterBackgroundStyle>().ToList(),
            OnOptionSelected = value =>
            {
                Settings.BackgroundStyle = value;
                if (value == MeterBackgroundStyle.Tooltip) return;
                Settings.WindowColor = Settings.WindowColor with { W = 1.0f };
                backgroundColorInput.CurrentColor = Settings.WindowColor;
            },
        };
        Content.AddNode(backgroundStyleDropdown).AddNode(backgroundColorInput);
        list.SubtractTab(1);

        Content.Checkbox(Loc.Get("MeterEnableHeader"), Settings.HeaderEnabled, value =>
        {
            Settings.HeaderEnabled = value;
            ApplyDisplayDependencyState();
        }, out headerToggle);
        list.AddTab(1);
        headerHeightInput = Number("MeterHeaderSpace", (int)Settings.HeaderHeight, 0, int.MaxValue,
            value => Settings.HeaderHeight = value);
        list.SubtractTab(1);

        Content.Checkbox(Loc.Get("MeterEnableFooter"), Settings.FooterEnabled, value =>
        {
            Settings.FooterEnabled = value;
            ApplyDisplayDependencyState();
        }, out footerToggle);
        list.AddTab(1);
        footerHeightInput = Number("MeterFooterSpace", (int)Settings.FooterHeight, 0, int.MaxValue,
            value => Settings.FooterHeight = value);
        list.SubtractTab(1);

        Content.Checkbox(Loc.Get("MeterShowLimitBreak"), Settings.ShowLimitBreak,
            value => Settings.ShowLimitBreak = value, out showLimitBreakToggle)
            .Checkbox(Loc.Get("MeterShowNonPlayers"), Settings.ShowNonPlayerCombatants,
                value => Settings.ShowNonPlayerCombatants = value, out showNonPlayerToggle)
            .Checkbox(Loc.Get("MeterPinSelf"), Settings.PinSelfToTop, value =>
            {
                Settings.PinSelfToTop = value;
                System.OverlayManager.Setup();
            }, out showPinSelfToggle)
            .Checkbox(Loc.Get("MeterKeepSelfVisible"), Settings.KeepSelfVisibleWhenCollapsed,
                value => Settings.KeepSelfVisibleWhenCollapsed = value, out keepSelfVisibleToggle,
                node => node.TextTooltip = Loc.Get("MeterKeepSelfTooltip"))
            .Checkbox(Loc.Get("MeterHighlightSelf"), SelfRowOverride.Enabled, value =>
            {
                SelfRowOverride.Enabled = value;
                ApplySelfOverrideState();
            }, out selfHighlightToggle, node => node.TextTooltip = Loc.Get("MeterHighlightSelfTooltip"));

        list.AddTab(1);
        selfTextTargetDropdown = new LabeledEnumDropdownNode<SelfTextOverrideMode>
        {
            LabelWidth = ConfigurationLayout.StandardLabelWidth - TabSize,
            Height = ConfigurationLayout.ControlHeight,
            LabelText = Loc.Get("MeterSelfTextTarget"),
            Options = Enum.GetValues<SelfTextOverrideMode>().ToList(),
            OnOptionSelected = value => SelfRowOverride.TextColorMode = value,
        };
        Content.AddNode(selfTextTargetDropdown);

        var defaults = new SelfRowOverrideSettings();
        selfTextColorToggle = OverrideToggle("MeterOverrideSelfTextColor", SelfRowOverride.OverrideTextColor,
            value => SelfRowOverride.OverrideTextColor = value);
        selfTextColorInput = ColorRow("MeterSelfTextColor", SelfRowOverride.TextColor, defaults.TextColor,
            value => SelfRowOverride.TextColor = value);
        list.AddNode(1, selfTextColorInput);

        selfTextOutlineColorToggle = OverrideToggle("MeterOverrideSelfOutline", SelfRowOverride.OverrideTextOutlineColor,
            value => SelfRowOverride.OverrideTextOutlineColor = value);
        selfTextOutlineColorInput = ColorRow("MeterSelfOutlineColor", SelfRowOverride.TextOutlineColor,
            defaults.TextOutlineColor, value => SelfRowOverride.TextOutlineColor = value);
        list.AddNode(1, selfTextOutlineColorInput);

        selfBarColorToggle = OverrideToggle("MeterOverrideSelfBarColor", SelfRowOverride.OverrideBarColor,
            value => SelfRowOverride.OverrideBarColor = value);
        selfBarColorInput = ColorRow("MeterSelfBarColor", SelfRowOverride.BarColor, defaults.BarColor,
            value => SelfRowOverride.BarColor = value);
        list.AddNode(1, selfBarColorInput);

        selfTextStyleToggle = OverrideToggle("MeterOverrideSelfTextStyle", SelfRowOverride.OverrideTextStyle,
            value => SelfRowOverride.OverrideTextStyle = value);
        list.AddTab(1);
        selfTextFontSizeInput = Number("MeterSelfTextSize", (int)SelfRowOverride.TextFontSize, 6, 72,
            value => SelfRowOverride.TextFontSize = (uint)value);
        selfTextFontTypeDropdown = new LabeledEnumDropdownNode<FontType>
        {
            ShowStepButtons = true,
            LabelWidth = ConfigurationLayout.StandardLabelWidth - 2 * TabSize,
            Height = ConfigurationLayout.ControlHeight,
            LabelText = Loc.Get("MeterSelfTextFont"),
            Options = Enum.GetValues<FontType>().ToList(),
            OnOptionSelected = value => SelfRowOverride.TextFontType = value,
        };
        selfTextFlagsInput = new LabeledTextFlagsInputNode
        {
            LabelWidth = ConfigurationLayout.StandardLabelWidth - 2 * TabSize,
            Height = ConfigurationLayout.ControlHeight,
            LabelText = Loc.Get("MeterSelfTextStyle"),
            OnValueChanged = value => SelfRowOverride.TextFlags = value,
        };
        Content.AddNode(selfTextFontTypeDropdown).AddNode(selfTextFlagsInput);
        list.SubtractTab(2);

        NumericInputNode Number(string key, int initial, int min, int max, Action<int> changed, LabelTextNode? label = null)
        {
            label ??= new LabelTextNode();
            label.Size = new Vector2(ConfigurationLayout.StandardLabelWidth - list.TabStep * TabSize,
                ConfigurationLayout.ControlHeight);
            label.TextFlags = TextFlags.Ellipsis;
            label.String = Loc.Get(key);
            var row = ConfigurationRowNode.Create(label, 180);
            row.InputInt(initial, min, max, changed, out var input);
            Content.AddNode(row.Build());
            return input;
        }

        CheckboxNode OverrideToggle(string key, bool initial, Action<bool> changed)
        {
            Content.Checkbox(Loc.Get(key), initial, value =>
            {
                changed(value);
                ApplySelfOverrideState();
            }, out var toggle, node => node.TextTooltip = Loc.Get("MeterSelfTextTargetTooltip"));
            return toggle;
        }
    }

    private static ColorInputRow ColorRow(string key, Vector4 current, Vector4 fallback,
        Action<Vector4> changed) => new(previewPadding: 4)
    {
        Label = Loc.Get(key),
        Height = ConfigurationLayout.ControlHeight,
        CurrentColor = current,
        DefaultColor = fallback,
        OnColorConfirmed = changed,
        OnColorCanceled = changed,
        OnColorPreviewed = changed,
    };

    public override void Refresh()
    {
        Settings.EnsureInitialized();
        IsInitialized = true;
        layoutDropdown.SelectedOption = Settings.Layout == MeterLayout.Horizontal
            ? MeterLayout.Horizontal : MeterLayout.Vertical;
        statDropdown.SelectedOption = Settings.StatToTrack;
        maxRowsInput.SetValueSilent(Settings.MaxCombatants);
        scaleInput.SetValueSilent(Settings.Scale);
        rowHeightInput.SetValueSilent((int)Settings.RowHeight);
        rowSpacingInput.SetValueSilent((int)Settings.RowSpacing);
        scrollbarToggle.SetValueSilent(Settings.ShowScrollbar);
        backgroundCheckbox.SetValueSilent(Settings.ShowWindowBackground);
        backgroundStyleDropdown.SelectedOption = Settings.BackgroundStyle;
        backgroundColorInput.CurrentColor = Settings.WindowColor;
        headerHeightInput.SetValueSilent((int)Settings.HeaderHeight);
        footerHeightInput.SetValueSilent((int)Settings.FooterHeight);
        headerToggle.SetValueSilent(Settings.HeaderEnabled);
        footerToggle.SetValueSilent(Settings.FooterEnabled);
        showLimitBreakToggle.SetValueSilent(Settings.ShowLimitBreak);
        showNonPlayerToggle.SetValueSilent(Settings.ShowNonPlayerCombatants);
        showPinSelfToggle.SetValueSilent(Settings.PinSelfToTop);
        keepSelfVisibleToggle.SetValueSilent(Settings.KeepSelfVisibleWhenCollapsed);
        selfHighlightToggle.SetValueSilent(SelfRowOverride.Enabled);
        selfTextTargetDropdown.SelectedOption = SelfRowOverride.TextColorMode;
        selfTextColorToggle.SetValueSilent(SelfRowOverride.OverrideTextColor);
        selfTextColorInput.CurrentColor = SelfRowOverride.TextColor;
        selfTextOutlineColorToggle.SetValueSilent(SelfRowOverride.OverrideTextOutlineColor);
        selfTextOutlineColorInput.CurrentColor = SelfRowOverride.TextOutlineColor;
        selfBarColorToggle.SetValueSilent(SelfRowOverride.OverrideBarColor);
        selfBarColorInput.CurrentColor = SelfRowOverride.BarColor;
        selfTextStyleToggle.SetValueSilent(SelfRowOverride.OverrideTextStyle);
        selfTextFontSizeInput.SetValueSilent((int)SelfRowOverride.TextFontSize);
        selfTextFontTypeDropdown.SelectedOption = SelfRowOverride.TextFontType;
        selfTextFlagsInput.Value = SelfRowOverride.TextFlags;

        ApplyDisplayDependencyState();
        ApplySelfOverrideState();
        RecalculateSectionLayout();
    }

    private void ApplyDisplayDependencyState()
    {
        backgroundColorInput.IsEnabled = Settings.ShowWindowBackground;
        backgroundStyleDropdown.IsEnabled = Settings.ShowWindowBackground;
        SetNumberEnabled(headerHeightInput, Settings.HeaderEnabled);
        SetNumberEnabled(footerHeightInput, Settings.FooterEnabled);
        var horizontal = Settings.Layout == MeterLayout.Horizontal;
        scrollbarToggle.IsEnabled = !horizontal;
        rowHeightLabel.String = horizontal ? Loc.Get("MeterCardHeight") : Loc.Get("MeterRowHeight");
        rowSpacingLabel.String = horizontal ? Loc.Get("MeterCardSpacing") : Loc.Get("MeterRowSpacing");
        showPinSelfToggle.String = horizontal ? Loc.Get("MeterPinSelfCard") : Loc.Get("MeterPinSelf");
    }

    private void ApplySelfOverrideState()
    {
        var enabled = SelfRowOverride.Enabled;
        selfTextTargetDropdown.IsEnabled = enabled;
        selfTextColorToggle.IsEnabled = enabled;
        selfTextColorInput.IsEnabled = enabled && SelfRowOverride.OverrideTextColor;
        selfTextOutlineColorToggle.IsEnabled = enabled;
        selfTextOutlineColorInput.IsEnabled = enabled && SelfRowOverride.OverrideTextOutlineColor;
        selfBarColorToggle.IsEnabled = enabled;
        selfBarColorInput.IsEnabled = enabled && SelfRowOverride.OverrideBarColor;
        selfTextStyleToggle.IsEnabled = enabled;
        var styleEnabled = enabled && SelfRowOverride.OverrideTextStyle;
        SetNumberEnabled(selfTextFontSizeInput, styleEnabled);
        selfTextFontTypeDropdown.IsEnabled = styleEnabled;
        selfTextFlagsInput.IsEnabled = styleEnabled;
    }

    private void SetNumberEnabled(NumericInputNode input, bool enabled)
    {
        input.IsEnabled = enabled;
        var row = Content.Build().GetNodes<ConfigurationRowNode>().First(row => row.Nodes.Contains(input));
        row.Alpha = enabled ? 1 : 0.45f;
    }
}
