using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Layout;
using KamiToolKit.UI;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Layout;
using NativeMeters.Localization;
using NativeMeters.Models;
using NativeMeters.Models.Breakdown;
using NativeMeters.Tags.Formatting;

namespace NativeMeters.Nodes.Breakdown;

public sealed class EncounterSummaryBarNode : GridNode, ILayoutFiller
{
    private static readonly NumericFormatter Formatter = new();

    private TextNode primaryValueText = null!;
    private TextNode secondaryValueText = null!;
    private TextNode durationText = null!;

    public LayoutFill LayoutFill { get; set; } = LayoutFill.Horizontal;

    [SetsRequiredMembers]
    public EncounterSummaryBarNode()
    {
        GridSize = new(3, 1);
        Height = 20;
        Y = 4;
    }

    public static EncounterSummaryBarNode Build()
    {
        var builder = new NodeBuilder<EncounterSummaryBarNode>();
        var bar = builder.Build();
        bar.primaryValueText = Value(AlignmentType.Left, 14, ColorHelper.GetColor(8));
        bar.secondaryValueText = Value(AlignmentType.Center, 14, ColorHelper.GetColor(2));
        bar.durationText = Value(AlignmentType.Right, 12, ColorHelper.GetColor(2));
        return bar;

        TextNode Value(AlignmentType alignment, uint fontSize, Vector4 color)
        {
            builder.Text(string.Empty, out var value, text =>
            {
                text.FontSize = fontSize;
                text.TextFlags = TextFlags.Ellipsis;
                text.AlignmentType = alignment;
                text.TextColor = color;
            });
            return value;
        }
    }

    public void Update(Encounter? encounter, BreakdownTab tab = BreakdownTab.Damage)
    {
        if (encounter == null)
        {
            primaryValueText.String = Loc.Get("BreakdownNoData");
            secondaryValueText.String = "";
            durationText.String = "";
            return;
        }

        switch (tab)
        {
            case BreakdownTab.Damage:
                primaryValueText.String = Loc.Format("BreakdownTotalDamage", Formatter.Format(encounter.Damage, "", "m", 2));
                secondaryValueText.String = Loc.Format("BreakdownRaidDps", Formatter.Format(encounter.ENCDPS, "", "", 0));
                break;
            case BreakdownTab.Healing:
                primaryValueText.String = Loc.Format("BreakdownTotalHealing", Formatter.Format(encounter.Healed, "", "m", 2));
                secondaryValueText.String = Loc.Format("BreakdownRaidHps", Formatter.Format(encounter.ENCHPS, "", "", 0));
                break;
        }

        durationText.String = $"{encounter.Duration:mm\\:ss}";
    }
}
