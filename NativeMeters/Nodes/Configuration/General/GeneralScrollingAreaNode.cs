using System;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using NativeMeters.Commands;
using NativeMeters.Localization;
using NativeMeters.Nodes.Configuration.Dtr;

namespace NativeMeters.Nodes.Configuration.General;

public sealed class GeneralScrollingAreaNode : ConfigurationScrollingAreaNode
{
    private readonly GeneralConfigurationNode general;

    public GeneralScrollingAreaNode(Action<string?> changeLanguage)
        : base(1, new ConfigurationPageNode
        {
            NodeFlags = NodeFlags.AnchorTop | NodeFlags.AnchorLeft
                | NodeFlags.Visible | NodeFlags.Enabled | NodeFlags.EmitsEvents,
            ItemSpacing = ConfigurationLayout.SectionSpacing,
        }, Loc.Get("GeneralHeading"))
    {
        general = GeneralConfigurationNode.Build(changeLanguage);
        ContentNode.AddNode([general, DtrConfigurationNode.Build(), BuildTroubleshooting()]);
    }

    private static IndentedListNode BuildTroubleshooting()
    {
        var config = System.Config.General;
        var builder = new NodeBuilder<IndentedListNode>();
        var list = builder.Build();
        list.ItemSpacing = 2;

        builder.CategoryLabel(Loc.Get("GeneralTroubleshooting"), out var heading);
        heading.Height = 18;
        heading.TextFlags = TextFlags.Ellipsis;
        list.AddTab(1);

        builder.Checkbox(Loc.Get("GeneralAllowParserCaptures"), config.DebugEnabled,
            enabled => config.DebugEnabled = enabled, out var capture);
        capture.TextTooltip = Loc.Get("GeneralParserCaptureHelp") + "\n\n/ntm debug capture start\n/ntm debug capture stop";

        builder.HorizontalList(actions =>
        {
            actions.Build().ItemSpacing = 8;
            actions.TextButton(Loc.Get("GeneralStartCapture"), CaptureActions.Start, out var start)
                .TextButton(Loc.Get("GeneralStopCapture"), CaptureActions.Stop, out var stop)
                .TextButton(Loc.Get("GeneralOpenCaptureFolder"), CaptureActions.OpenFolder, out var open);
            start.Width = stop.Width = open.Width = 152;
            start.IsEnabled = stop.IsEnabled = config.DebugEnabled;
            capture.OnChecked += enabled => start.IsEnabled = stop.IsEnabled = enabled;
        }, row => row.Height = ConfigurationLayout.ControlHeight);
        return list;
    }

    private protected override void UpdateContentVisibility() => general.UpdateParserVisibility();
}
