using System;
using System.Linq;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.UI.Nodes.Components;
using NativeMeters.Localization;
using NativeMeters.Configuration;
using NativeMeters.Data.Stats;
using NativeMeters.Nodes.Color;
using NativeMeters.Nodes.Input;
using NativeMeters.Tags;

namespace NativeMeters.Nodes.Configuration.PartyList;

internal sealed partial class PartyListMeterConfigurationNode : IndentedListNode
{
    private const float ControlHeight = ConfigurationLayout.ControlHeight;
    private const float FormatButtonSize = 20.0f;

    private readonly PartyListMeterSettings defaults = new();
    private readonly PartyListMeterSettings config = System.Config.PartyListMeter;

    private SliderNode menuOpacity = null!;
    private CheckboxNode menuToggle = null!;
    private LabeledEnumDropdownNode<MeterButtonAction> buttonActionDropdown = null!;
    private LabeledEnumDropdownNode<PartyListMenuIcon> menuIconDropdown = null!;
    private LabeledEnumDropdownNode<PartyListMenuSide> menuSideDropdown = null!;
    private NumericInputNode menuOffsetXInput = null!;
    private NumericInputNode menuOffsetYInput = null!;
    private CheckboxNode menuOnTextToggle = null!;
    private CheckboxNode enabledToggle = null!;
    private TextInputNode formatInput = null!;
    private CheckboxNode highlightTopMemberToggle = null!;
    private LabeledDropdownNode topMemberStatDropdown = null!;
    private TextInputNode topMemberFormatInput = null!;
    private ColorInputRow topMemberTextColorInput = null!;
    private NumericInputNode offsetXInput = null!;
    private NumericInputNode offsetYInput = null!;
    private NumericInputNode widthInput = null!;
    private NumericInputNode heightInput = null!;
    private NumericInputNode fontSizeInput = null!;
    private LabeledEnumDropdownNode<FontType> fontTypeDropdown = null!;
    private LabeledTextFlagsInputNode textFlagsInput = null!;
    private LabeledEnumDropdownNode<AlignmentType> memberAlignmentDropdown = null!;
    private ColorInputRow textColorInput = null!;
    private ColorInputRow outlineColorInput = null!;

    private CheckboxNode showSelfToggle = null!;
    private CheckboxNode showPartyToggle = null!;
    private CheckboxNode hideWhenNoDataToggle = null!;
    private LabeledEnumDropdownNode<PartyListMeterAnchor> anchorDropdown = null!;
    private CheckboxNode showRaidDpsToggle = null!;
    private TextInputNode raidFormatInput = null!;
    private NumericInputNode raidOffsetXInput = null!;
    private NumericInputNode raidOffsetYInput = null!;
    private NumericInputNode raidWidthInput = null!;
    private NumericInputNode raidHeightInput = null!;
    private LabeledEnumDropdownNode<AlignmentType> raidAlignmentDropdown = null!;
    private NumericInputNode raidFontSizeInput = null!;
    private LabeledEnumDropdownNode<FontType> raidFontTypeDropdown = null!;
    private LabeledTextFlagsInputNode raidTextFlagsInput = null!;
    private ColorInputRow raidTextColorInput = null!;
    private ColorInputRow raidOutlineColorInput = null!;

    private bool isDisposed;
    private bool isLoading;
    private Action<string>? currentTagInsertAction;
    private Action<TagInfo>? currentTagSelectionAction;

    public static PartyListMeterConfigurationNode Build()
    {
        var builder = new NodeBuilder<PartyListMeterConfigurationNode>();
        var list = builder.Build();
        list.ItemSpacing = 1;
        list.BuildGeneralControls();
        list.BuildMemberTextControls();
        list.BuildTopMemberControls();
        list.BuildMemberBarControls();
        list.BuildRaidDpsControls();
        list.BuildMemberTextStyleControls();
        list.AddSections(builder);
        list.RefreshControls();
        return list;
    }

    private void BuildGeneralControls()
    {
        buttonActionDropdown = new LabeledEnumDropdownNode<MeterButtonAction>
        {
            ShowStepButtons = true,
            Size = new Vector2(360, ControlHeight),
            LabelText = Loc.Get("ComponentButtonAction"),
            Options = [.. PartyListMeterSettings.ButtonActions],
            SelectedOption = config.ButtonAction,
            OnOptionSelected = value =>
            {
                config.ButtonAction = value;
                SaveAndUpdate();
            },
        };

        menuIconDropdown = new LabeledEnumDropdownNode<PartyListMenuIcon>
        {
            ShowStepButtons = true,
            Size = new Vector2(360, ControlHeight),
            LabelText = Loc.Get("PartyListMenuIcon"),
            Options = Enum.GetValues<PartyListMenuIcon>().ToList(),
            SelectedOption = config.MenuIcon,
            OnOptionSelected = value =>
            {
                config.MenuIcon = value;
                SaveAndUpdate();
            },
        };

        menuSideDropdown = new LabeledEnumDropdownNode<PartyListMenuSide>
        {
            ShowStepButtons = true,
            Size = new Vector2(360, ControlHeight),
            LabelText = Loc.Get("PartyListMenuSide"),
            Options = Enum.GetValues<PartyListMenuSide>().ToList(),
            SelectedOption = config.MenuSide,
            OnOptionSelected = value =>
            {
                config.MenuSide = value;
                SaveAndUpdate();
            },
        };
    }

    private void BuildMemberTextControls()
    {
        anchorDropdown = new LabeledEnumDropdownNode<PartyListMeterAnchor>
        {
            ShowStepButtons = true,
            Size = new Vector2(360, ControlHeight),
            LabelText = Loc.Get("PartyListAnchor"),
            Options = Enum.GetValues<PartyListMeterAnchor>().ToList(),
            SelectedOption = config.Anchor,
            OnOptionSelected = value =>
            {
                config.Anchor = value;
                SaveAndUpdate();
            },
        };

        memberAlignmentDropdown = new LabeledEnumDropdownNode<AlignmentType>
        {
            ShowStepButtons = true,
            Size = new Vector2(360, ControlHeight),
            LabelText = Loc.Get("PartyListAlignment"),
            Options = Enum.GetValues<AlignmentType>().ToList(),
            SelectedOption = config.MemberAlignment,
            OnOptionSelected = value =>
            {
                config.MemberAlignment = value;
                SaveAndUpdate();
            },
        };
    }

    private void BuildTopMemberControls()
    {
        topMemberStatDropdown = new LabeledDropdownNode
        {
            ShowStepButtons = true,
            Size = new Vector2(360, ControlHeight),
            LabelText = Loc.Get("PartyListTopStat"),
            GetOptionLabel = Loc.StatLabel,
            Options = StatSelector.GetAvailableStatSelectors(),
            SelectedOption = config.TopMemberStat,
            OnOptionSelected = value =>
            {
                config.TopMemberStat = StatSelector.NormalizeStatSelector(value);
                SaveAndUpdate();
            },
        };

        topMemberTextColorInput = CreateColorInput("PartyListTopColor", config.TopMemberTextColor,
            defaults.TopMemberTextColor, color => config.TopMemberTextColor = color);
    }

    private void BuildRaidDpsControls()
    {
        raidAlignmentDropdown = new LabeledEnumDropdownNode<AlignmentType>
        {
            ShowStepButtons = true,
            Size = new Vector2(360, ControlHeight),
            LabelText = Loc.Get("PartyListRaidAlignment"),
            Options = Enum.GetValues<AlignmentType>().ToList(),
            SelectedOption = config.RaidAlignment,
            OnOptionSelected = value =>
            {
                config.RaidAlignment = value;
                SaveAndUpdate();
            },
        };

        raidFontTypeDropdown = new LabeledEnumDropdownNode<FontType>
        {
            ShowStepButtons = true,
            Size = new Vector2(360, ControlHeight),
            LabelText = Loc.Get("PartyListRaidFont"),
            Options = Enum.GetValues<FontType>().ToList(),
            SelectedOption = config.RaidFontType,
            OnOptionSelected = value =>
            {
                config.RaidFontType = value;
                SaveAndUpdate();
            },
        };

        raidTextFlagsInput = new LabeledTextFlagsInputNode
        {
            Width = 360,
            LabelText = Loc.Get("PartyListRaidStyle"),
            OnValueChanged = value =>
            {
                config.RaidTextFlags = value;
                SaveAndUpdate();
            },
        };

        raidTextColorInput = CreateColorInput("PartyListRaidColor", config.RaidTextColor,
            defaults.RaidTextColor, color => config.RaidTextColor = color);

        raidOutlineColorInput = CreateColorInput("PartyListRaidOutline", config.RaidTextOutlineColor,
            defaults.RaidTextOutlineColor, color => config.RaidTextOutlineColor = color);
    }

    private void BuildMemberTextStyleControls()
    {
        fontTypeDropdown = new LabeledEnumDropdownNode<FontType>
        {
            ShowStepButtons = true,
            Size = new Vector2(360, ControlHeight),
            LabelText = Loc.Get("PartyListFont"),
            Options = Enum.GetValues<FontType>().ToList(),
            SelectedOption = config.FontType,
            OnOptionSelected = value =>
            {
                config.FontType = value;
                SaveAndUpdate();
            },
        };

        textFlagsInput = new LabeledTextFlagsInputNode
        {
            Width = 360,
            LabelText = Loc.Get("PartyListTextStyle"),
            OnValueChanged = value =>
            {
                config.TextFlags = value;
                SaveAndUpdate();
            },
        };

        textColorInput = CreateColorInput("PartyListTextColor", config.TextColor,
            defaults.TextColor, color => config.TextColor = color);

        outlineColorInput = CreateColorInput("PartyListOutline", config.TextOutlineColor,
            defaults.TextOutlineColor, color => config.TextOutlineColor = color);
    }
}
