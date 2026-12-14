using System;
using System.Collections.Generic;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using NativeMeters.Configuration;
using NativeMeters.Data.Stats;
using NativeMeters.Localization;
using NativeMeters.Nodes.Color;
using NativeMeters.Nodes.Input;
using NativeMeters.Tags;

namespace NativeMeters.Nodes.Configuration.PartyList;

internal sealed partial class PartyListMeterConfigurationNode
{
    private void AddSections(NodeBuilder builder)
    {
        TabStep = 1;
        enabledToggle = Toggle("GeneralEnabled", config.Enabled,
            value => config.Enabled = value, "PartyListEnableHelp", true);

        Section(MeterComponentType.MenuButton.GetDisplayName());
        menuToggle = Toggle("PartyListShowMenu", config.ShowContextMenuButton,
            value => config.ShowContextMenuButton = value, refresh: true);
        buttonActionDropdown = Dropdown<MeterButtonAction>("ComponentButtonAction",
            value => config.ButtonAction = value, [.. PartyListMeterSettings.ButtonActions]);
        menuIconDropdown = Dropdown<PartyListMenuIcon>("PartyListMenuIcon", value => config.MenuIcon = value);
        menuSideDropdown = Dropdown<PartyListMenuSide>("PartyListMenuSide", value => config.MenuSide = value);

        var opacity = ConfigurationRowNode.Create(Loc.Get("PartyListMenuOpacity"), 240);
        opacity.IntSlider(config.MenuOpacity, 0, 100, value =>
        {
            config.MenuOpacity = value;
            SaveAndUpdate();
        }, out menuOpacity, slider =>
        {
            slider.Size = new Vector2(240, 20);
            slider.Y = 2;
            slider.Step = 1;
        });
        builder.AddNode(opacity.Build());
        (menuOffsetXInput, menuOffsetYInput) = PositionInputs("PartyListMenuOffset",
            config.MenuOffsetX, config.MenuOffsetY, x => config.MenuOffsetX = x, y => config.MenuOffsetY = y);
        menuOnTextToggle = Toggle("PartyListMenuOnText", config.OpenMenuOnText,
            value => config.OpenMenuOnText = value);

        Section(Loc.Get("PartyListMemberText"));
        showSelfToggle = Toggle("PartyListShowSelf", config.ShowSelf, value => config.ShowSelf = value);
        showPartyToggle = Toggle("PartyListShowMembers", config.ShowPartyMembers,
            value => config.ShowPartyMembers = value);
        hideWhenNoDataToggle = Toggle("PartyListHideEmpty", config.HideWhenNoCombatData,
            value => config.HideWhenNoCombatData = value);
        formatInput = FormatRow("PartyListFormat", config.MemberFormat,
            "[dps:c.1]", text => config.MemberFormat = text);
        anchorDropdown = Dropdown<PartyListMeterAnchor>("PartyListAnchor", value => config.Anchor = value);
        (offsetXInput, offsetYInput) = PositionInputs("PartyListPosition", config.OffsetX, config.OffsetY,
            x => config.OffsetX = x, y => config.OffsetY = y);
        (widthInput, heightInput) = SizeInputs(config.Width, config.Height,
            w => config.Width = w, h => config.Height = h);
        memberAlignmentDropdown = Dropdown<AlignmentType>("PartyListAlignment", value => config.MemberAlignment = value);

        Section(Loc.Get("PartyListTopMember"));
        highlightTopMemberToggle = Toggle("PartyListHighlightTop", config.HighlightTopMember,
            value => config.HighlightTopMember = value, "PartyListHighlightTopHelp", true);
        topMemberStatDropdown = StatDropdown("PartyListTopStat", value => config.TopMemberStat = value);
        topMemberFormatInput = FormatRow("PartyListTopFormat",
            config.TopMemberFormat, "[dps:c.1]", text => config.TopMemberFormat = text);
        topMemberTextColorInput = Color("PartyListTopColor", config.TopMemberTextColor,
            defaults.TopMemberTextColor, color => config.TopMemberTextColor = color);

        Section(Loc.Get("PartyListMemberBar"));
        showMemberBarsToggle = Toggle("PartyListShowBars", config.ShowMemberBars,
            value => config.ShowMemberBars = value, "PartyListShowBarsHelp", true);
        barTypeDropdown = Dropdown<ProgressBarType>("PartyListBarType", value => config.BarType = value,
            ProgressBarTypeOptions.Ordered(), refresh: true);
        barSizingDropdown = Dropdown<ProgressBarSizing>("PartyListBarSizing", value => config.BarSizing = value);
        barFillStatDropdown = StatDropdown("PartyListFillStat", value => config.BarFillStat = value);
        barFillRightToLeftToggle = Toggle("PartyListFillLeft", config.BarFillRightToLeft,
            value => config.BarFillRightToLeft = value);
        builder.Spacer(12);
        barColorModeDropdown = Dropdown<ColorMode>("PartyListBarColorMode", value => config.BarColorMode = value,
            refresh: true);
        barColorTreatmentDropdown = Dropdown<ProgressBarColorTreatment>("PartyListBarTint",
            value => config.BarColorTreatment = value);
        barColorInput = Color("PartyListBarColor", config.BarColor, defaults.BarColor, color => config.BarColor = color);
        barBackgroundColorInput = Color("PartyListBarBackground", config.BarBackgroundColor,
            defaults.BarBackgroundColor, color => config.BarBackgroundColor = color);
        builder.Spacer(4);
        (barWidthInput, barHeightInput) = SizeInputs(config.BarWidth, config.BarHeight,
            w => config.BarWidth = w, h => config.BarHeight = h);
        (barOffsetXInput, barOffsetYInput) = PositionInputs("PartyListPosition", config.BarOffsetX, config.BarOffsetY,
            x => config.BarOffsetX = x, y => config.BarOffsetY = y);

        Section(Loc.Get("PartyListRaidDps"));
        showRaidDpsToggle = Toggle("PartyListShowRaid", config.ShowRaidDps,
            value => config.ShowRaidDps = value, "PartyListRaidHelp", true);
        raidFormatInput = FormatRow("PartyListRaidFormat",
            config.RaidDpsFormat, "[encdps:c.1]", text => config.RaidDpsFormat = text);
        (raidOffsetXInput, raidOffsetYInput) = PositionInputs("PartyListPosition",
            config.RaidOffsetX, config.RaidOffsetY, x => config.RaidOffsetX = x, y => config.RaidOffsetY = y);
        (raidWidthInput, raidHeightInput) = SizeInputs(config.RaidWidth, config.RaidHeight,
            w => config.RaidWidth = w, h => config.RaidHeight = h);
        raidAlignmentDropdown = Dropdown<AlignmentType>("PartyListRaidAlignment", value => config.RaidAlignment = value);
        raidFontSizeInput = FontSizeInput("PartyListRaidFontSize", config.RaidFontSize,
            value => config.RaidFontSize = value);
        raidFontTypeDropdown = Dropdown<FontType>("PartyListRaidFont", value => config.RaidFontType = value);
        raidTextFlagsInput = TextStyle("PartyListRaidStyle", value => config.RaidTextFlags = value);
        raidTextColorInput = Color("PartyListRaidColor", config.RaidTextColor, defaults.RaidTextColor,
            color => config.RaidTextColor = color);
        raidOutlineColorInput = Color("PartyListRaidOutline", config.RaidTextOutlineColor, defaults.RaidTextOutlineColor,
            color => config.RaidTextOutlineColor = color);

        Section(Loc.Get("PartyListMemberStyle"));
        fontSizeInput = FontSizeInput("PartyListFontSize", config.FontSize, value => config.FontSize = value);
        fontTypeDropdown = Dropdown<FontType>("PartyListFont", value => config.FontType = value);
        textFlagsInput = TextStyle("PartyListTextStyle", value => config.TextFlags = value);
        textColorInput = Color("PartyListTextColor", config.TextColor, defaults.TextColor,
            color => config.TextColor = color);
        outlineColorInput = Color("PartyListOutline", config.TextOutlineColor, defaults.TextOutlineColor,
            color => config.TextOutlineColor = color);
        TabStep = 0;

        void Section(string title)
        {
            TabStep = 0;
            builder.Spacer(ConfigurationLayout.SectionSpacing).CategoryLabel(title, out var heading);
            heading.Height = 18;
            TabStep = 1;
        }

        CheckboxNode Toggle(string key, bool current, Action<bool> set, string? tooltip = null, bool refresh = false)
        {
            builder.Checkbox(Loc.Get(key), current, value =>
            {
                set(value);
                SaveAndUpdate();
                if (refresh && !isLoading)
                    ApplyEnabledState();
            }, out var checkbox);

            if (tooltip != null)
                checkbox.TextTooltip = Loc.Get(tooltip);

            return checkbox;
        }

        DropdownRow<T> Dropdown<T>(string key, Action<T> set, List<T>? options = null,
            bool refresh = false) where T : struct, Enum
        {
            var dropdown = DropdownRow.ForEnum<T>(key, value =>
            {
                set(value);
                SaveAndUpdate();
                if (refresh && !isLoading) ApplyEnabledState();
            }, options);
            builder.AddNode(dropdown);
            return dropdown;
        }

        DropdownRow<string> StatDropdown(string key, Action<string> set)
        {
            var dropdown = DropdownRow.Stat(key, value =>
            {
                set(StatSelector.NormalizeStatSelector(value));
                SaveAndUpdate();
            });
            builder.AddNode(dropdown);
            return dropdown;
        }

        LabeledTextFlagsInputNode TextStyle(string key, Action<TextFlags> set)
        {
            var style = LabeledTextFlagsInputNode.Build(key, value =>
            {
                set(value);
                SaveAndUpdate();
            });
            builder.AddNode(style);
            return style;
        }

        ColorInputRow Color(string key, Vector4 current, Vector4 fallback, Action<Vector4> set)
        {
            var row = new ColorInputRow
            {
                Label = Loc.Get(key),
                CurrentColor = current,
                DefaultColor = fallback,
                Size = new Vector2(Width, ControlHeight),
                OnColorConfirmed = SaveColor,
                OnColorCanceled = SaveColor,
                OnColorPreviewed = color =>
                {
                    set(color);
                    System.PartyListMeterManager?.UpdateSettings();
                },
            };

            builder.AddNode(row);
            return row;

            void SaveColor(Vector4 color)
            {
                set(color);
                SaveAndUpdate();
            }
        }

        TextInputNode FormatRow(string key, string value, string placeholder, Action<string> set)
        {
            var row = ConfigurationRowNode.Create(Loc.Get(key), height: ConfigurationLayout.TextInputHeight);
            row.InputText(static _ => { }, out var input, value, node =>
            {
                node.Width = 360;
                node.PlaceholderString = placeholder;
                node.OnInputComplete = text =>
                {
                    set(text.ToString());
                    SaveAndUpdate();
                };
            });
            row.Spacer(2)
                .CircleButton(CircleButtonIcon.QuestionMark, static () => { }, out var help, button =>
                {
                    button.Size = new Vector2(FormatButtonSize);
                    button.Y = (ConfigurationLayout.TextInputHeight - FormatButtonSize) / 2;
                    button.TextTooltip = TagFormatHelp.ComponentTooltip;
                })
                .Spacer(2)
                .CircleButton(CircleButtonIcon.MagnifyingGlass, () => OpenTagPicker(input), out var browse);
            browse.Size = help.Size;
            browse.Y = help.Y;
            builder.AddNode(row.Build());
            return input;
        }

        NumericInputNode FontSizeInput(string key, uint current, Action<uint> set)
        {
            var row = ConfigurationRowNode.Create(Loc.Get(key), 180);
            var input = Number(row, (int)current, 6, 72, value => set((uint)value), 180);
            builder.AddNode(row.Build());
            return input;
        }

        (NumericInputNode, NumericInputNode) PositionInputs(
            string key, int x, int y, Action<int> setX, Action<int> setY)
        {
            var row = Row(key);
            var first = Number(row.AddNode(Label("PartyListPosX", 64)).Spacer(4), x, -500, 500, setX);
            var second = Number(row.Spacer(6).AddNode(Label("PartyListPosY", 64)).Spacer(4), y, -500, 500, setY);
            builder.AddNode(row.Build());
            return (first, second);
        }

        (NumericInputNode, NumericInputNode) SizeInputs(
            int width, int height, Action<int> setWidth, Action<int> setHeight)
        {
            var row = Row("PartyListSize");
            var first = Number(row.AddNode(Label("PartyListWidth", 64)).Spacer(4), width, 1, 500, setWidth);
            var second = Number(row.Spacer(6).AddNode(Label("PartyListHeight", 64)).Spacer(4), height, 1, 100, setHeight);
            builder.AddNode(row.Build());
            return (first, second);
        }
    }

    private NumericInputNode Number(NodeBuilder row, int value, int min, int max, Action<int> set, float width = 82)
    {
        row.InputInt(value, min, max, next =>
        {
            set(next);
            SaveAndUpdate();
        }, out var input, node => node.Size = new Vector2(width, ControlHeight));
        return input;
    }

    private static NodeBuilder<HorizontalListNode> Row(string key)
    {
        var row = new NodeBuilder<HorizontalListNode>();
        row.Build().Height = ControlHeight;
        row.AddNode(Label(key, ConfigurationLayout.StandardLabelWidth)).Spacer(8);
        return row;
    }

    private static LabelTextNode Label(string key, float width) => new()
    {
        Size = new Vector2(width, ControlHeight),
        TextFlags = TextFlags.Ellipsis,
        String = Loc.Get(key),
    };
}
