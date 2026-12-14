using System;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.UI;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Layout;
using NativeMeters.Configuration;
using NativeMeters.Localization;

namespace NativeMeters.Nodes.Configuration.Meter;

public class MeterListItemNode : ListItemNode<MeterSettings>, IListItemNode
{
    public static float ItemHeight => 48.0f;

    private const float Inset = 8;
    private readonly GridNode labels;
    private readonly TextNode labelTextNode;
    private readonly TextNode subLabelTextNode;

    public MeterListItemNode()
    {
        var builder = new NodeBuilder<TwoLineGridNode>();
        builder.Text(string.Empty, out labelTextNode, text =>
            {
                text.AlignmentType = AlignmentType.BottomLeft;
                text.FontSize = 14;
                text.TextFlags = TextFlags.Ellipsis | TextFlags.Emboss;
            })
            .Text(string.Empty, out subLabelTextNode, text =>
            {
                text.AlignmentType = AlignmentType.TopLeft;
                text.TextFlags = TextFlags.Ellipsis | TextFlags.Emboss;
                text.TextColor = ColorHelper.GetColor(3);
            });
        labels = builder.Build();
        labels.X = Inset;
        labels.AttachNode(this);
    }

    protected override void SetNodeData(MeterSettings data)
    {
        labelTextNode.String = GetLabel(data);
        subLabelTextNode.String = GetSubLabel(data);
    }

    public static string GetLabel(MeterSettings settings)
        => string.IsNullOrWhiteSpace(settings.Name) ? Loc.Get("MeterUnnamed") : settings.Name;

    public static string GetSubLabel(MeterSettings settings)
    {
        var status = settings.IsEnabled ? Loc.Get("MeterEnabled") : Loc.Get("MeterDisabled");
        return $"{status} ({Loc.StatLabel(settings.StatToTrack)})";
    }

    public static uint? GetIconId(MeterSettings settings) => 0;

    public static int Compare(MeterSettings left, MeterSettings right)
        => string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase);

    protected override void OnSizeChanged()
    {
        base.OnSizeChanged();
        labels.Size = new Vector2(Math.Max(0, Width - 2 * Inset), Height);
    }
}
