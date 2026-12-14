using System;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using NativeMeters.Configuration;
using NativeMeters.Configuration.Persistence;
using NativeMeters.Localization;

namespace NativeMeters.Nodes.Configuration.Connection;

internal static class InternalParserConfigurationNode
{
    public static IndentedListNode Build()
    {
        var config = System.Config.InternalParser;
        var builder = new NodeBuilder<IndentedListNode>();
        var list = builder.Build();
        list.ItemSpacing = 2;
        builder.CategoryLabel(Loc.Get("ConnectionParserOptions"), out var heading);
        heading.Height = 18;
        list.AddTab(1);

        var filter = ConfigurationRowNode.Create(Loc.Get("ConnectionParseFilter"), 360, 190);
        filter.Combo([.. Enum.GetValues<ParseFilter>()], config.ParseFilter, option =>
        {
            config.ParseFilter = option;
            ConfigRepository.Save(System.Config);
        }, value => Loc.EnumLabel(value), node => node.LayoutFill = LayoutFill.Disabled);

        builder.AddNode(filter.Build())
            .Checkbox(Loc.Get("ConnectionMergePets"), config.MergePetDamage, value =>
            {
                config.MergePetDamage = value;
                ConfigRepository.Save(System.Config);
            }, node => node.TextTooltip = Loc.Get("ConnectionMergePetsHelp"))
            .Checkbox(Loc.Get("ConnectionUseYou"), config.UseYouForLocalPlayer, value =>
            {
                config.UseYouForLocalPlayer = value;
                ConfigRepository.Save(System.Config);
            }, node => node.TextTooltip = Loc.Get("ConnectionUseYouHelp"))
            .Checkbox(Loc.Get("ConnectionSeparateCompanions"), config.ShowCompanions, value =>
            {
                config.ShowCompanions = value;
                ConfigRepository.Save(System.Config);
            }, node => node.TextTooltip = Loc.Get("ConnectionSeparateCompanionsHelp"));
        return list;
    }
}
