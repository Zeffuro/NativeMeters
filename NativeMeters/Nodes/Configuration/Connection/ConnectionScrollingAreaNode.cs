using System;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using NativeMeters.Configuration;
using NativeMeters.Configuration.Persistence;
using NativeMeters.Localization;
using NativeMeters.Models;

namespace NativeMeters.Nodes.Configuration.Connection;

public sealed class ConnectionScrollingAreaNode : ConfigurationScrollingAreaNode
{
    private readonly IndentedListNode logging = BuildSection("ConnectionLogging", AddLogging);
    private readonly IndentedListNode parser = BuildSection("ConnectionParserOptions", AddParserOptions);

    public ConnectionScrollingAreaNode() : base(2)
    {
        ContentNode.ItemSpacing = ConfigurationLayout.SectionSpacing;
        UpdateContentVisibility();
        ContentNode.AddNode([ConnectionConfigurationNode.Build(UpdateLayout), logging, parser]);
    }

    private protected override void UpdateContentVisibility()
    {
        var useInternal = System.Config.ConnectionSettings.SelectedConnectionType == ConnectionType.Internal;
        logging.IsVisible = !useInternal;
        parser.IsVisible = useInternal;
    }

    private static IndentedListNode BuildSection(string key, Action<NodeBuilder> addControls)
    {
        var builder = new NodeBuilder<IndentedListNode>();
        var list = builder.Build();
        list.ItemSpacing = 2;
        builder.CategoryLabel(Loc.Get(key), out var heading);
        heading.Height = 18;
        list.AddTab(1);
        addControls(builder);
        return list;
    }

    private static void AddLogging(NodeBuilder builder)
    {
        var config = System.Config.ConnectionSettings;
        var intervalRow = ConfigurationRowNode.Create(Loc.Get("ConnectionInterval"), 180, 190);
        intervalRow.InputInt(config.AutoReconnectInterval, 1, 60, value =>
        {
            config.AutoReconnectInterval = value;
            ConfigRepository.Save(System.Config);
        }, out var interval);
        var row = intervalRow.Build();
        SetIntervalEnabled(config.AutoReconnect);

        builder.Checkbox(Loc.Get("ConnectionAutoReconnect"), config.AutoReconnect, value =>
            {
                config.AutoReconnect = value;
                SetIntervalEnabled(value);
                ConfigRepository.Save(System.Config);
            })
            .AddNode(row)
            .Checkbox(Loc.Get("ConnectionLogErrors"), config.LogConnectionErrors, value =>
            {
                config.LogConnectionErrors = value;
                ConfigRepository.Save(System.Config);
            });

        void SetIntervalEnabled(bool enabled)
        {
            interval.IsEnabled = enabled;
            row.Alpha = enabled ? 1.0f : 0.45f;
        }
    }

    private static void AddParserOptions(NodeBuilder builder)
    {
        var config = System.Config.InternalParser;
        var filter = ConfigurationRowNode.Create(Loc.Get("ConnectionParseFilter"), labelWidth: 190);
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
    }
}
