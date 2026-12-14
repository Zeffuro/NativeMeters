using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.UI;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Layout;
using NativeMeters.Tags;
using NativeMeters.Localization;

namespace NativeMeters.Nodes.Configuration.Meter.Tags;

public class TagListItemNode : ListItemNode<TagInfo>, IListItemNode
{
    public static float ItemHeight => 46.0f;

    private readonly HorizontalListNode row;
    private TextNode tagTextNode = null!;
    private TextNode exampleTextNode = null!;
    private TextNode descTextNode = null!;

    public TagListItemNode()
    {
        var builder = new NodeBuilder<HorizontalListNode>();
        row = builder.Build();
        row.FirstItemSpacing = 4;
        builder.VerticalList(details => details
            .HorizontalList(title => title
                .Text(string.Empty, out tagTextNode, node =>
                {
                    node.LayoutFill = LayoutFill.Horizontal;
                    node.FontSize = 14;
                    node.AlignmentType = AlignmentType.Left;
                    node.TextColor = ColorHelper.GetColor(66);
                })
                .Spacer(6)
                .Text(string.Empty, out exampleTextNode, node =>
                {
                    node.FontSize = 14;
                    node.AlignmentType = AlignmentType.Right;
                    node.TextColor = ColorHelper.GetColor(1);
                })
                .Spacer(4), line =>
                {
                    line.LayoutFill = LayoutFill.Disabled;
                    line.Height = 18;
                })
            .Text(string.Empty, out descTextNode, node =>
            {
                node.FontSize = 12;
                node.AlignmentType = AlignmentType.Left;
                node.TextColor = ColorHelper.GetColor(3);
            }), column =>
            {
                column.LayoutFill = LayoutFill.Horizontal;
                column.FirstItemSpacing = 4;
                column.ItemSpacing = 2;
                column.Height = ItemHeight;
            })
            .Spacer(6)
            .TextButton(Loc.Get("TagInsert"), Insert, out var insert)
            .Spacer(5);

        exampleTextNode.Width = 120;
        descTextNode.Height = 18;
        insert.Width = 60;
        insert.Y = (ItemHeight - insert.Height) / 2;
        row.AttachNode(this);
    }

    private void Insert()
    {
        if (ItemData is { } info) System.TagSearchAddon.OnInsertClicked?.Invoke(info.Tag);
    }

    protected override void OnSizeChanged()
    {
        base.OnSizeChanged();
        row.Size = Size;
    }

    protected override void SetNodeData(TagInfo info)
    {
        tagTextNode.String = info.Tag;
        exampleTextNode.String = Loc.Format("TagExample", info.Example);
        descTextNode.String = info.Description;
    }
}
