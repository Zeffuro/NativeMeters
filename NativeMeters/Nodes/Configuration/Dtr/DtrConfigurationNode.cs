using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.UI.Nodes.Components;
using Lumina.Text.ReadOnly;
using NativeMeters.Configuration.Persistence;
using NativeMeters.Localization;
using NativeMeters.Tags;

namespace NativeMeters.Nodes.Configuration.Dtr;

public static class DtrConfigurationNode
{
    public static IndentedListNode Build()
    {
        var settings = System.Config.DtrSettings;
        var builder = new NodeBuilder<IndentedListNode>();
        var list = builder.Build();
        list.ItemSpacing = 2;

        builder.CategoryLabel(Loc.Get("DtrHeading"), out var heading);
        heading.Height = 18;
        heading.TextFlags = TextFlags.Ellipsis;
        list.AddTab(1);

        builder.Checkbox(Loc.Get("GeneralEnabled"), settings.Enabled, enabled =>
            {
                settings.Enabled = enabled;
                System.DtrService?.UpdateBar();
                ConfigRepository.Save(System.Config);
            })
            .Checkbox(Loc.Get("DtrPersonalDps"), settings.UsePersonalDps, enabled =>
            {
                settings.UsePersonalDps = enabled;
                System.DtrService?.UpdateBar();
                ConfigRepository.Save(System.Config);
            }, node => node.TextTooltip = Loc.Get("DtrPersonalDpsHelp"))
            .Spacer(10);

        var format = ConfigurationRowNode.Create(Loc.Get("DtrFormat"), height: ConfigurationLayout.TextInputHeight);
        format.InputText(static _ => { }, out var formatInput, settings.FormatString, node =>
            {
                node.PlaceholderString = "[dps:k.1] DPS";
                node.OnInputComplete = SaveFormat;
            })
            .Spacer(4)
            .CircleButton(CircleButtonIcon.QuestionMark, static () => { }, button =>
            {
                button.Size = new Vector2(ConfigurationLayout.ControlHeight);
                button.Y = (ConfigurationLayout.TextInputHeight - ConfigurationLayout.ControlHeight) / 2;
                button.TextTooltip = TagFormatHelp.BasicTooltip;
            });

        var tags = ConfigurationRowNode.Create(Loc.Get("DtrInsertTag"));
        DropDownNode<string> tagDropdown = null!;
        tags.Combo(TagDefinitions.GetLabels(), TagDefinitions.DefaultDropdownLabel, InsertTag,
            label => Loc.TagLabel(label), out tagDropdown, node =>
            {
                node.LayoutFill = LayoutFill.Disabled;
                node.MaxListOptions = 10;
            });

        var disconnected = ConfigurationRowNode.Create(Loc.Get("DtrDisconnectedText"),
            height: ConfigurationLayout.TextInputHeight);
        disconnected.InputText(static _ => { }, settings.DisconnectedText, node => node.OnInputComplete = text =>
        {
            settings.DisconnectedText = text.ToString();
            ConfigRepository.Save(System.Config);
        });

        builder.AddNode(format.Build())
            .AddNode(tags.Build())
            .Spacer(10)
            .Checkbox(Loc.Get("DtrShowDisconnected"), settings.ShowWhenDisconnected, enabled =>
            {
                settings.ShowWhenDisconnected = enabled;
                ConfigRepository.Save(System.Config);
            })
            .AddNode(disconnected.Build())
            .Spacer(10)
            .Checkbox(Loc.Get("DtrClickConfig"), settings.ClickToOpenConfig, enabled =>
            {
                settings.ClickToOpenConfig = enabled;
                ConfigRepository.Save(System.Config);
            });

        return list;

        void SaveFormat(ReadOnlySeString text)
        {
            settings.FormatString = text.ToString();
            ConfigRepository.Save(System.Config);
        }

        void InsertTag(string selected)
        {
            if (!TagDefinitions.Templates.TryGetValue(selected, out var tag) || string.IsNullOrEmpty(tag))
                return;

            formatInput.String += tag;
            SaveFormat(formatInput.String);
            tagDropdown.SelectedOption = TagDefinitions.DefaultDropdownLabel;
        }
    }
}
