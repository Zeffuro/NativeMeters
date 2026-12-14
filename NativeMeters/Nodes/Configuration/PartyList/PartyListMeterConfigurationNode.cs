using System;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.UI.Nodes.Components;
using NativeMeters.Configuration;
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
    private DropdownRow<MeterButtonAction> buttonActionDropdown = null!;
    private DropdownRow<PartyListMenuIcon> menuIconDropdown = null!;
    private DropdownRow<PartyListMenuSide> menuSideDropdown = null!;
    private NumericInputNode menuOffsetXInput = null!;
    private NumericInputNode menuOffsetYInput = null!;
    private CheckboxNode menuOnTextToggle = null!;
    private CheckboxNode enabledToggle = null!;
    private TextInputNode formatInput = null!;
    private CheckboxNode highlightTopMemberToggle = null!;
    private DropdownRow<string> topMemberStatDropdown = null!;
    private TextInputNode topMemberFormatInput = null!;
    private ColorInputRow topMemberTextColorInput = null!;
    private NumericInputNode offsetXInput = null!;
    private NumericInputNode offsetYInput = null!;
    private NumericInputNode widthInput = null!;
    private NumericInputNode heightInput = null!;
    private NumericInputNode fontSizeInput = null!;
    private DropdownRow<FontType> fontTypeDropdown = null!;
    private LabeledTextFlagsInputNode textFlagsInput = null!;
    private DropdownRow<AlignmentType> memberAlignmentDropdown = null!;
    private ColorInputRow textColorInput = null!;
    private ColorInputRow outlineColorInput = null!;

    private CheckboxNode showSelfToggle = null!;
    private CheckboxNode showPartyToggle = null!;
    private CheckboxNode hideWhenNoDataToggle = null!;
    private DropdownRow<PartyListMeterAnchor> anchorDropdown = null!;

    private CheckboxNode showMemberBarsToggle = null!;
    private NumericInputNode barOffsetXInput = null!;
    private NumericInputNode barOffsetYInput = null!;
    private NumericInputNode barWidthInput = null!;
    private NumericInputNode barHeightInput = null!;
    private DropdownRow<ProgressBarType> barTypeDropdown = null!;
    private DropdownRow<ProgressBarSizing> barSizingDropdown = null!;
    private DropdownRow<string> barFillStatDropdown = null!;
    private CheckboxNode barFillRightToLeftToggle = null!;
    private DropdownRow<ColorMode> barColorModeDropdown = null!;
    private DropdownRow<ProgressBarColorTreatment> barColorTreatmentDropdown = null!;
    private ColorInputRow barColorInput = null!;
    private ColorInputRow barBackgroundColorInput = null!;

    private CheckboxNode showRaidDpsToggle = null!;
    private TextInputNode raidFormatInput = null!;
    private NumericInputNode raidOffsetXInput = null!;
    private NumericInputNode raidOffsetYInput = null!;
    private NumericInputNode raidWidthInput = null!;
    private NumericInputNode raidHeightInput = null!;
    private DropdownRow<AlignmentType> raidAlignmentDropdown = null!;
    private NumericInputNode raidFontSizeInput = null!;
    private DropdownRow<FontType> raidFontTypeDropdown = null!;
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
        list.AddSections(builder);
        list.RefreshControls();
        return list;
    }
}
