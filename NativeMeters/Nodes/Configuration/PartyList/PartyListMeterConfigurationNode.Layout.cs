using System;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using NativeMeters.Configuration;
using NativeMeters.Localization;
using NativeMeters.Nodes.Color;
using NativeMeters.Tags;

namespace NativeMeters.Nodes.Configuration.PartyList;

internal sealed partial class PartyListMeterConfigurationNode
{
    private ColorInputRow CreateColorInput(string key, Vector4 current, Vector4 fallback, Action<Vector4> set)
    {
        return new ColorInputRow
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

        void SaveColor(Vector4 color)
        {
            set(color);
            SaveAndUpdate();
        }
    }

    private void AddSections(NodeBuilder builder)
    {
        TabStep = 1;
        enabledToggle = Toggle("GeneralEnabled", config.Enabled,
            value => config.Enabled = value, "PartyListEnableHelp", true);

        Section(MeterComponentType.MenuButton.GetDisplayName());
        menuToggle = Toggle("PartyListShowMenu", config.ShowContextMenuButton,
            value => config.ShowContextMenuButton = value, refresh: true);
        builder.AddNode(buttonActionDropdown)
            .AddNode(menuIconDropdown)
            .AddNode(menuSideDropdown);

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
        builder.AddNode(anchorDropdown);
        (offsetXInput, offsetYInput) = PositionInputs("PartyListPosition", config.OffsetX, config.OffsetY,
            x => config.OffsetX = x, y => config.OffsetY = y);
        (widthInput, heightInput) = SizeInputs(config.Width, config.Height,
            w => config.Width = w, h => config.Height = h);
        builder.AddNode(memberAlignmentDropdown);

        Section(Loc.Get("PartyListTopMember"));
        highlightTopMemberToggle = Toggle("PartyListHighlightTop", config.HighlightTopMember,
            value => config.HighlightTopMember = value, "PartyListHighlightTopHelp", true);
        builder.AddNode(topMemberStatDropdown);
        topMemberFormatInput = FormatRow("PartyListTopFormat",
            config.TopMemberFormat, "[dps:c.1]", text => config.TopMemberFormat = text);
        builder.AddNode(topMemberTextColorInput);

        Section(Loc.Get("PartyListMemberBar"));
        showMemberBarsToggle = Toggle("PartyListShowBars", config.ShowMemberBars,
            value => config.ShowMemberBars = value, "PartyListShowBarsHelp", true);
        builder.AddNode(barTypeDropdown)
            .AddNode(barSizingDropdown)
            .AddNode(barFillStatDropdown);
        barFillRightToLeftToggle = Toggle("PartyListFillLeft", config.BarFillRightToLeft,
            value => config.BarFillRightToLeft = value);
        builder.Spacer(12)
            .AddNode(barColorModeDropdown)
            .AddNode(barColorTreatmentDropdown)
            .AddNode(barColorInput)
            .AddNode(barBackgroundColorInput)
            .Spacer(4);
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
        builder.AddNode(raidAlignmentDropdown);
        raidFontSizeInput = FontSizeInput("PartyListRaidFontSize", config.RaidFontSize,
            value => config.RaidFontSize = value);
        builder.AddNode(raidFontTypeDropdown)
            .AddNode(raidTextFlagsInput)
            .AddNode(raidTextColorInput)
            .AddNode(raidOutlineColorInput);

        Section(Loc.Get("PartyListMemberStyle"));
        fontSizeInput = FontSizeInput("PartyListFontSize", config.FontSize, value => config.FontSize = value);
        builder.AddNode(fontTypeDropdown)
            .AddNode(textFlagsInput)
            .AddNode(textColorInput)
            .AddNode(outlineColorInput);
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

    private static NodeBuilder<HorizontalListNode> Row(string key, float height = ControlHeight)
    {
        var row = new NodeBuilder<HorizontalListNode>();
        row.Build().Height = height;
        row.AddNode(Label(key, ConfigurationLayout.StandardLabelWidth, height)).Spacer(8);
        return row;
    }

    private static LabelTextNode Label(string key, float width, float height = ControlHeight) => new()
    {
        Size = new Vector2(width, height),
        TextFlags = TextFlags.Ellipsis,
        String = Loc.Get(key),
    };
}
