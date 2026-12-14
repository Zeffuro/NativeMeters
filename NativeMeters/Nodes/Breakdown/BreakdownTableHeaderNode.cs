using System.Numerics;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Layout;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Layout;
using NativeMeters.Models.Breakdown;

namespace NativeMeters.Nodes.Breakdown;

public sealed class BreakdownTableHeaderNode : ResNode, ILayoutFiller
{
    public const float TotalHeight = 22;
    public LayoutFill LayoutFill { get; set; } = LayoutFill.Horizontal;

    private readonly HorizontalListNode labels;
    private readonly TextNode? total;
    private readonly TextNode? perSecond;
    private readonly HorizontalLineNode separatorLine;

    public BreakdownTableHeaderNode(BreakdownTableLayout layout)
    {
        labels = BreakdownTableCells.Build(layout, 18, true, out var cells);
        labels.AttachNode(this);
        for (var index = 0; index < cells.Length; index++)
        {
            switch (layout.VisibleColumns[index].Key)
            {
                case "Total":
                    total = cells[index];
                    break;
                case "PerSec":
                    perSecond = cells[index];
                    break;
            }
        }

        separatorLine = new HorizontalLineNode
        {
            Y = 20,
            Height = 2,
            Color = new Vector4(1f, 1f, 1f, 0.2f),
        };
        separatorLine.AttachNode(this);
        Height = TotalHeight;
    }

    public void UpdateLabels(string totalLabel, string perSecLabel)
    {
        if (total != null) total.String = totalLabel;
        if (perSecond != null) perSecond.String = perSecLabel;
    }

    protected override void OnSizeChanged()
    {
        base.OnSizeChanged();
        labels.Width = separatorLine.Width = Width;
    }
}
