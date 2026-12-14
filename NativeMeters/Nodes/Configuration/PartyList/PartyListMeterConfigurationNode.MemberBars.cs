using System;
using System.Linq;
using System.Numerics;
using KamiToolKit.UI.Nodes.Components;
using NativeMeters.Localization;
using NativeMeters.Configuration;
using NativeMeters.Data.Stats;
using NativeMeters.Nodes.Color;
using NativeMeters.Nodes.Input;

namespace NativeMeters.Nodes.Configuration.PartyList;

internal sealed partial class PartyListMeterConfigurationNode
{
    private CheckboxNode showMemberBarsToggle = null!;
    private NumericInputNode barOffsetXInput = null!;
    private NumericInputNode barOffsetYInput = null!;
    private NumericInputNode barWidthInput = null!;
    private NumericInputNode barHeightInput = null!;
    private LabeledEnumDropdownNode<ProgressBarType> barTypeDropdown = null!;
    private LabeledEnumDropdownNode<ProgressBarSizing> barSizingDropdown = null!;
    private LabeledDropdownNode barFillStatDropdown = null!;
    private CheckboxNode barFillRightToLeftToggle = null!;
    private LabeledEnumDropdownNode<ColorMode> barColorModeDropdown = null!;
    private LabeledEnumDropdownNode<ProgressBarColorTreatment> barColorTreatmentDropdown = null!;
    private ColorInputRow barColorInput = null!;
    private ColorInputRow barBackgroundColorInput = null!;

    private void BuildMemberBarControls()
    {
        barTypeDropdown = new LabeledEnumDropdownNode<ProgressBarType>
        {
            ShowStepButtons = true,
            Size = new Vector2(360, ControlHeight),
            LabelText = Loc.Get("PartyListBarType"),
            Options = ProgressBarTypeOptions.Ordered(),
            SelectedOption = config.BarType,
            OnOptionSelected = value =>
            {
                config.BarType = value;
                SaveAndUpdate();
                if (!isLoading)
                    ApplyEnabledState();
            },
        };

        barSizingDropdown = new LabeledEnumDropdownNode<ProgressBarSizing>
        {
            ShowStepButtons = true,
            Size = new Vector2(360, ControlHeight),
            LabelText = Loc.Get("PartyListBarSizing"),
            Options = Enum.GetValues<ProgressBarSizing>().ToList(),
            SelectedOption = config.BarSizing,
            OnOptionSelected = value =>
            {
                config.BarSizing = value;
                SaveAndUpdate();
            },
        };

        barFillStatDropdown = new LabeledDropdownNode
        {
            ShowStepButtons = true,
            Size = new Vector2(360, ControlHeight),
            LabelText = Loc.Get("PartyListFillStat"),
            GetOptionLabel = Loc.StatLabel,
            Options = StatSelector.GetAvailableStatSelectors(),
            SelectedOption = config.BarFillStat,
            OnOptionSelected = value =>
            {
                config.BarFillStat = StatSelector.NormalizeStatSelector(value);
                SaveAndUpdate();
            },
        };

        barColorModeDropdown = new LabeledEnumDropdownNode<ColorMode>
        {
            ShowStepButtons = true,
            Size = new Vector2(360, ControlHeight),
            LabelText = Loc.Get("PartyListBarColorMode"),
            Options = Enum.GetValues<ColorMode>().ToList(),
            SelectedOption = config.BarColorMode,
            OnOptionSelected = value =>
            {
                config.BarColorMode = value;
                SaveAndUpdate();
                ApplyEnabledState();
            },
        };

        barColorTreatmentDropdown = new LabeledEnumDropdownNode<ProgressBarColorTreatment>
        {
            ShowStepButtons = true,
            Size = new Vector2(360, ControlHeight),
            LabelText = Loc.Get("PartyListBarTint"),
            Options = Enum.GetValues<ProgressBarColorTreatment>().ToList(),
            SelectedOption = config.BarColorTreatment,
            OnOptionSelected = value =>
            {
                config.BarColorTreatment = value;
                SaveAndUpdate();
            },
        };

        barColorInput = CreateColorInput("PartyListBarColor", config.BarColor,
            defaults.BarColor, color => config.BarColor = color);

        barBackgroundColorInput = CreateColorInput("PartyListBarBackground", config.BarBackgroundColor,
            defaults.BarBackgroundColor, color => config.BarBackgroundColor = color);
    }
}
