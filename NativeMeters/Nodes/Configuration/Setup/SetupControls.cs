using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Interfaces.Nodes;

namespace NativeMeters.Nodes.Configuration.Setup;

internal static class SetupControls
{
    public const float TextHeight = 20;
    public const float CheckHeight = 24;
    public const float Spacing = 4;
    public const float Indent = 16;
    public const float DialogWidth = 660;
    public const float DialogHeight = 596;
    public const float DialogInset = 12;
    public const float FooterInset = 36;
    public const float FooterClearance = 10;
    public const float ButtonWidth = 112;

    public static IndentedListNode Page(float width) => PageBuilder<IndentedListNode>(width).Build();

    public static NodeBuilder<T> PageBuilder<T>(float width, int tabs = 0) where T : IndentedListNode, new()
    {
        var builder = new NodeBuilder<T>();
        var page = builder.Build();
        page.Width = width;
        page.ItemSpacing = Spacing;
        page.TabSize = Indent;
        page.TabStep = tabs;
        page.CheckboxHeight = CheckHeight;
        return builder;
    }

    public static void ConfigureText(ITextNode text)
    {
        text.FontSize = 14;
        text.TextFlags = TextFlags.Ellipsis;
    }
}
