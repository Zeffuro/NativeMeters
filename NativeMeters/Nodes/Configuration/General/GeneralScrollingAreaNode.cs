using System;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.UI.Nodes.Layout;
using NativeMeters.Commands;
using NativeMeters.Localization;
using NativeMeters.Nodes.Configuration.Dtr;

namespace NativeMeters.Nodes.Configuration.General;

public sealed class GeneralScrollingAreaNode : ConfigurationScrollingAreaNode
{
    private readonly GeneralConfigurationNode general;

    public GeneralScrollingAreaNode(Action<string?> changeLanguage)
        : this(GeneralConfigurationNode.Build(changeLanguage)) { }

    private GeneralScrollingAreaNode(GeneralConfigurationNode general)
        : base(1, BuildContent(general), Loc.Get("GeneralHeading"))
    {
        this.general = general;
    }

    private static ConfigurationPageNode BuildContent(GeneralConfigurationNode general)
    {
        var builder = new NodeBuilder<ConfigurationPageNode>();
        var content = builder.Build();
        content.NodeFlags = NodeFlags.AnchorTop | NodeFlags.AnchorLeft
            | NodeFlags.Visible | NodeFlags.Enabled | NodeFlags.EmitsEvents;
        content.ItemSpacing = ConfigurationLayout.SectionSpacing;
        builder.AddNode(general)
            .AddNode(DtrConfigurationNode.Build())
            .AddNode(BuildTroubleshooting());
        return content;
    }

    private static IndentedListNode BuildTroubleshooting()
    {
        var config = System.Config.General;
        var builder = new NodeBuilder<IndentedListNode>();
        var list = builder.Build();
        list.ItemSpacing = 2;

        builder.CategoryLabel(Loc.Get("GeneralTroubleshooting"), out var heading);
        heading.TextFlags = TextFlags.Ellipsis;
        heading.Height = 18;
        list.AddTab(1);

        var actions = new NodeBuilder<HorizontalListNode>();
        var row = actions.Build();
        row.ItemSpacing = 8;
        row.Height = ConfigurationLayout.ControlHeight;
        actions.TextButton(Loc.Get("GeneralStartCapture"), CaptureActions.Start, out var start)
            .TextButton(Loc.Get("GeneralStopCapture"), CaptureActions.Stop, out var stop)
            .TextButton(Loc.Get("GeneralOpenCaptureFolder"), CaptureActions.OpenFolder, out var open);
        start.Width = stop.Width = open.Width = 152;
        start.IsEnabled = stop.IsEnabled = config.DebugEnabled;

        builder.Checkbox(Loc.Get("GeneralAllowParserCaptures"), config.DebugEnabled, enabled =>
        {
            config.DebugEnabled = enabled;
            start.IsEnabled = stop.IsEnabled = enabled;
        }, out var capture).AddNode(row);
        capture.TextTooltip = Loc.Get("GeneralParserCaptureHelp") + "\n\n/ntm debug capture start\n/ntm debug capture stop";
        return list;
    }

    private protected override void UpdateContentVisibility() => general.UpdateParserVisibility();
}
