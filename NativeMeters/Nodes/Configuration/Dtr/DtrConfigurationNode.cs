using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.UI.Nodes.Components;
using NativeMeters.Configuration.Persistence;
using NativeMeters.Localization;
using NativeMeters.Tags;

namespace NativeMeters.Nodes.Configuration.Dtr;

public static class DtrConfigurationNode
{
    private const float HelpButtonSize = 24.0f;

    public static IndentedListNode Build()
    {
        var settings = System.Config.DtrSettings;
        var builder = new NodeBuilder<IndentedListNode>();
        var list = builder.Build();
        list.ItemSpacing = 2;

        builder.CategoryLabel(Loc.Get("DtrHeading"), out var heading);
        heading.TextFlags = TextFlags.Ellipsis;
        heading.Height = 18;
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
            }, out var personalDps)
            .Spacer(10);
        personalDps.TextTooltip = Loc.Get("DtrPersonalDpsHelp");

        var format = ConfigurationRowNode.Create(Loc.Get("DtrFormat"), height: ConfigurationLayout.TextInputHeight);
        format.InputText(static _ => { }, out var formatInput, settings.FormatString, node =>
        {
            node.PlaceholderString = "[dps:k.1] DPS";
            node.OnInputComplete = text =>
            {
                settings.FormatString = text.ToString();
                ConfigRepository.Save(System.Config);
            };
        });
        format.Spacer(4).CircleButton(CircleButtonIcon.QuestionMark, static () => { }, button =>
        {
            button.Size = new Vector2(HelpButtonSize);
            button.Y = (ConfigurationLayout.TextInputHeight - HelpButtonSize) / 2;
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
        disconnected.InputText(static _ => { }, settings.DisconnectedText, node =>
        {
            node.OnInputComplete = text =>
            {
                settings.DisconnectedText = text.ToString();
                ConfigRepository.Save(System.Config);
            };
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

        void InsertTag(string selected)
        {
            if (!TagDefinitions.Templates.TryGetValue(selected, out var tag) || string.IsNullOrEmpty(tag))
                return;

            formatInput.String += tag;
            settings.FormatString = formatInput.String.ToString();
            ConfigRepository.Save(System.Config);
            tagDropdown.SelectedOption = TagDefinitions.DefaultDropdownLabel;
        }
    }
}
