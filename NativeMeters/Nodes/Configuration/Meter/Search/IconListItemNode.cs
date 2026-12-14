using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.UI;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Layout;
using NativeMeters.Localization;

namespace NativeMeters.Nodes.Configuration.Meter.Search;

public class IconListItemNode : ListItemNode<uint>, IListItemNode
{
    public static float ItemHeight => 40.0f;

    private readonly HorizontalListNode row;
    private readonly IconImageNode iconNode;
    private readonly TextNode idTextNode;

    public IconListItemNode()
    {
        iconNode = new IconImageNode
        {
            FitTexture = true,
            Size = new Vector2(32),
            Y = 4,
        };

        var builder = new NodeBuilder<HorizontalListNode>();
        row = builder.Build();
        row.FirstItemSpacing = 4;
        builder.AddNode(iconNode)
            .Spacer(9)
            .Text(string.Empty, out idTextNode, node =>
            {
                node.LayoutFill = LayoutFill.Horizontal;
                node.FontSize = 14;
                node.AlignmentType = AlignmentType.Left;
                node.TextColor = ColorHelper.GetColor(8);
            })
            .Spacer(5);
        idTextNode.Height = ItemHeight;
        row.AttachNode(this);
    }

    protected override void OnSizeChanged()
    {
        base.OnSizeChanged();
        row.Size = Size;
    }

    protected override void SetNodeData(uint iconId)
    {
        iconNode.IconId = iconId;
        idTextNode.String = Loc.Format("IconIdLabel", iconId);
    }
}
