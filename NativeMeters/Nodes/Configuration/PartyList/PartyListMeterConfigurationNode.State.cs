using System.Linq;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Nodes.Layout;
using NativeMeters.Configuration;
using NativeMeters.Configuration.Persistence;

namespace NativeMeters.Nodes.Configuration.PartyList;

internal sealed partial class PartyListMeterConfigurationNode
{
    internal void ResetPartyListSettings()
    {
        config.ResetToDefaults();
        RefreshControls();
        SaveAndUpdate();
    }

    private void RefreshControls()
    {
        isLoading = true;

        try
        {
            enabledToggle.SetValueSilent(config.Enabled);
            menuToggle.SetValueSilent(config.ShowContextMenuButton);
            buttonActionDropdown.SelectedOption = config.ButtonAction;
            menuIconDropdown.SelectedOption = config.MenuIcon;
            menuSideDropdown.SelectedOption = config.MenuSide;
            menuOpacity.SetValueSilent(config.MenuOpacity);
            menuOffsetXInput.SetValueSilent(config.MenuOffsetX);
            menuOffsetYInput.SetValueSilent(config.MenuOffsetY);
            menuOnTextToggle.SetValueSilent(config.OpenMenuOnText);
            showSelfToggle.SetValueSilent(config.ShowSelf);
            showPartyToggle.SetValueSilent(config.ShowPartyMembers);
            hideWhenNoDataToggle.SetValueSilent(config.HideWhenNoCombatData);
            formatInput.SetValueSilent(config.MemberFormat);
            highlightTopMemberToggle.SetValueSilent(config.HighlightTopMember);
            topMemberStatDropdown.SelectedOption = config.TopMemberStat;
            topMemberFormatInput.SetValueSilent(config.TopMemberFormat);
            topMemberTextColorInput.CurrentColor = config.TopMemberTextColor;
            anchorDropdown.SelectedOption = config.Anchor;
            offsetXInput.SetValueSilent(config.OffsetX);
            offsetYInput.SetValueSilent(config.OffsetY);
            widthInput.SetValueSilent(config.Width);
            heightInput.SetValueSilent(config.Height);
            memberAlignmentDropdown.SelectedOption = config.MemberAlignment;

            showMemberBarsToggle.SetValueSilent(config.ShowMemberBars);
            barOffsetXInput.SetValueSilent(config.BarOffsetX);
            barOffsetYInput.SetValueSilent(config.BarOffsetY);
            barWidthInput.SetValueSilent(config.BarWidth);
            barHeightInput.SetValueSilent(config.BarHeight);
            barTypeDropdown.SelectedOption = config.BarType;
            barFillStatDropdown.SelectedOption = config.BarFillStat;
            barFillRightToLeftToggle.SetValueSilent(config.BarFillRightToLeft);
            barColorModeDropdown.SelectedOption = config.BarColorMode;
            barColorTreatmentDropdown.SelectedOption = config.BarColorTreatment;
            barColorInput.CurrentColor = config.BarColor;
            barBackgroundColorInput.CurrentColor = config.BarBackgroundColor;

            showRaidDpsToggle.SetValueSilent(config.ShowRaidDps);
            raidFormatInput.SetValueSilent(config.RaidDpsFormat);
            raidOffsetXInput.SetValueSilent(config.RaidOffsetX);
            raidOffsetYInput.SetValueSilent(config.RaidOffsetY);
            raidWidthInput.SetValueSilent(config.RaidWidth);
            raidHeightInput.SetValueSilent(config.RaidHeight);
            raidAlignmentDropdown.SelectedOption = config.RaidAlignment;
            raidFontSizeInput.SetValueSilent((int)config.RaidFontSize);
            raidFontTypeDropdown.SelectedOption = config.RaidFontType;
            raidTextFlagsInput.Value = config.RaidTextFlags;
            raidTextColorInput.CurrentColor = config.RaidTextColor;
            raidOutlineColorInput.CurrentColor = config.RaidTextOutlineColor;

            fontSizeInput.SetValueSilent((int)config.FontSize);
            fontTypeDropdown.SelectedOption = config.FontType;
            textFlagsInput.Value = config.TextFlags;
            textColorInput.CurrentColor = config.TextColor;
            outlineColorInput.CurrentColor = config.TextOutlineColor;
        }
        finally
        {
            isLoading = false;
        }

        ApplyEnabledState();
    }

    private void ApplyEnabledState()
    {
        var isEnabled = config.Enabled;

        menuToggle.IsEnabled = isEnabled;
        menuOnTextToggle.IsEnabled = isEnabled;
        var buttonEnabled = isEnabled && config.ShowContextMenuButton;
        buttonActionDropdown.IsEnabled = buttonEnabled;
        menuIconDropdown.IsEnabled = buttonEnabled;
        menuSideDropdown.IsEnabled = buttonEnabled;
        SetRowEnabled(menuOpacity, buttonEnabled);
        SetRowEnabled(menuOffsetXInput, buttonEnabled);
        showSelfToggle.IsEnabled = isEnabled;
        showPartyToggle.IsEnabled = isEnabled;
        hideWhenNoDataToggle.IsEnabled = isEnabled;
        highlightTopMemberToggle.IsEnabled = isEnabled;
        showMemberBarsToggle.IsEnabled = isEnabled;
        showRaidDpsToggle.IsEnabled = isEnabled;

        var areMemberBarsEnabled = isEnabled && config.ShowMemberBars;
        var supportsBarSizing = ProgressBarTypeOptions.SupportsPreservingEnds(config.BarType);
        var isRaidDpsEnabled = isEnabled && config.ShowRaidDps;
        var isTopMemberEnabled = isEnabled && config.HighlightTopMember;

        SetRowEnabled(formatInput, isEnabled);
        topMemberStatDropdown.IsEnabled = isTopMemberEnabled;
        SetRowEnabled(topMemberFormatInput, isTopMemberEnabled);
        topMemberTextColorInput.IsEnabled = isTopMemberEnabled;
        anchorDropdown.IsEnabled = isEnabled;
        SetRowEnabled(offsetXInput, isEnabled);
        SetRowEnabled(widthInput, isEnabled);
        memberAlignmentDropdown.IsEnabled = isEnabled;
        SetRowEnabled(barOffsetXInput, areMemberBarsEnabled);
        SetRowEnabled(barWidthInput, areMemberBarsEnabled);
        barTypeDropdown.IsEnabled = areMemberBarsEnabled;
        barSizingDropdown.SelectedOption = supportsBarSizing ? config.BarSizing : ProgressBarSizing.Stretch;
        barSizingDropdown.IsEnabled = areMemberBarsEnabled && supportsBarSizing;
        barFillStatDropdown.IsEnabled = areMemberBarsEnabled;
        barFillRightToLeftToggle.IsEnabled = areMemberBarsEnabled;
        barColorModeDropdown.IsEnabled = areMemberBarsEnabled;
        barColorTreatmentDropdown.IsEnabled = areMemberBarsEnabled;
        barColorInput.IsEnabled = areMemberBarsEnabled && config.BarColorMode == ColorMode.Static;
        barBackgroundColorInput.IsEnabled = areMemberBarsEnabled;
        SetRowEnabled(raidFormatInput, isRaidDpsEnabled);
        SetRowEnabled(raidOffsetXInput, isRaidDpsEnabled);
        SetRowEnabled(raidWidthInput, isRaidDpsEnabled);
        raidAlignmentDropdown.IsEnabled = isRaidDpsEnabled;
        SetRowEnabled(raidFontSizeInput, isRaidDpsEnabled);
        raidFontTypeDropdown.IsEnabled = isRaidDpsEnabled;
        raidTextFlagsInput.IsEnabled = isRaidDpsEnabled;
        raidTextColorInput.IsEnabled = isRaidDpsEnabled;
        raidOutlineColorInput.IsEnabled = isRaidDpsEnabled;
        SetRowEnabled(fontSizeInput, isEnabled);
        fontTypeDropdown.IsEnabled = isEnabled;
        textFlagsInput.IsEnabled = isEnabled;
        textColorInput.IsEnabled = isEnabled;
        outlineColorInput.IsEnabled = isEnabled;
    }

    private void SetRowEnabled(ComponentNode input, bool enabled)
    {
        var row = GetNodes<HorizontalListNode>().First(candidate => candidate.Nodes.Contains(input));
        row.Alpha = enabled ? 1.0f : 0.45f;
        foreach (var node in row.Nodes)
        {
            if (node is ComponentNode control)
                control.IsEnabled = enabled;
        }
    }

    private void SaveAndUpdate()
    {
        if (isLoading)
            return;

        ConfigRepository.Save(System.Config);
        System.PartyListMeterManager?.UpdateSettings();
    }
}
