using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.UI;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Layout;
using NativeMeters.Models.Breakdown;

namespace NativeMeters.Nodes.Breakdown;

internal sealed class BreakdownTableCells : HorizontalListNode
{
    private BreakdownTableLayout? layout;

    public static HorizontalListNode Build(BreakdownTableLayout layout, float height, bool header, out TextNode[] cells)
    {
        var builder = new NodeBuilder<BreakdownTableCells>();
        var row = builder.Build();
        row.Height = height;
        var columns = layout.VisibleColumns;
        cells = new TextNode[columns.Count];
        for (var i = 0; i < columns.Count; i++)
        {
            var column = columns[i];
            builder.Text(header ? column.Label : string.Empty, out var cell, text =>
            {
                text.FontSize = 12;
                text.TextFlags = header ? TextFlags.Ellipsis : TextFlags.Edge | TextFlags.Ellipsis;
                text.AlignmentType = column.Alignment switch
                {
                    ColumnAlignment.Left => AlignmentType.Left,
                    ColumnAlignment.Center => AlignmentType.Center,
                    _ => AlignmentType.Right,
                };
                text.TextColor = header ? ColorHelper.GetColor(2) : column.Key switch
                {
                    "Total" => Vector4.One,
                    "Action" or "Pct" => new Vector4(0.92f, 0.92f, 0.92f, 1f),
                    _ => new Vector4(0.82f, 0.82f, 0.82f, 1f),
                };
            });
            cells[i] = cell;
        }

        row.layout = layout;
        return row;
    }

    protected override void OnUpdateLayout()
    {
        if (layout == null || Width == 0) return;

        var columns = layout.Resolve(Width);
        for (var index = 0; index < columns.Count; index++)
        {
            var (column, x, width) = columns[index];
            var inset = column.Key == "Action" ? BreakdownTableRowNode.ActionTextOffset : 0;
            var cell = Nodes[index];
            cell.X = x + inset;
            cell.Size = new Vector2(width - inset, Height);
        }
    }
}
