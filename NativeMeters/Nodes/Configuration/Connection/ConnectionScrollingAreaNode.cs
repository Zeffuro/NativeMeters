using KamiToolKit.Controls.Builders;
using NativeMeters.Configuration.Persistence;
using NativeMeters.Localization;
using NativeMeters.Models;

namespace NativeMeters.Nodes.Configuration.Connection;

public sealed class ConnectionScrollingAreaNode : ConfigurationScrollingAreaNode
{
    public ConnectionScrollingAreaNode() : base(2)
    {
        ContentNode.ItemSpacing = ConfigurationLayout.SectionSpacing;

        var useInternal = System.Config.ConnectionSettings.SelectedConnectionType == ConnectionType.Internal;
        var logging = BuildLogging();
        var parser = InternalParserConfigurationNode.Build();
        logging.IsVisible = !useInternal;
        parser.IsVisible = useInternal;

        var connectionNode = ConnectionConfigurationNode.Build(type =>
        {
            logging.IsVisible = type != ConnectionType.Internal;
            parser.IsVisible = type == ConnectionType.Internal;
            UpdateLayout();
        });

        ContentNode.AddNode([connectionNode, logging, parser]);
    }

    private static IndentedListNode BuildLogging()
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

        var builder = new NodeBuilder<IndentedListNode>();
        var list = builder.Build();
        list.ItemSpacing = 2;
        builder.CategoryLabel(Loc.Get("ConnectionLogging"), out var heading);
        heading.Height = 18;
        list.AddTab(1);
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
        return list;

        void SetIntervalEnabled(bool enabled)
        {
            interval.IsEnabled = enabled;
            row.Alpha = enabled ? 1.0f : 0.45f;
        }
    }
}
