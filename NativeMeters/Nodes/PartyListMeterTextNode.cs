using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Extensions;
using KamiToolKit.UI.Nodes;
using NativeMeters.Addons;
using NativeMeters.Localization;

namespace NativeMeters.Nodes;

internal sealed class PartyListMeterTextNode : TextNode
{
    private string? displayedText;
    private CollisionNode? menuTarget;
    private string? menuLanguage;
    private (Vector2, FontType, uint, TextFlags, AlignmentType) measuredStyle;

    public PartyListMeterTextNode()
    {
        IsVisible = false;
        RemoveNodeFlags(NodeFlags.EmitsEvents, NodeFlags.RespondToMouse, NodeFlags.HasCollision);
    }

    public void HideText()
    {
        if (menuTarget != null) menuTarget.IsVisible = false;
        IsVisible = false;
    }

    public void ShowText(string text, bool clickable)
    {
        var changed = displayedText != text;
        if (changed)
        {
            String = text;
            displayedText = text;
        }

        IsVisible = true;
        MarkDirty();

        if (!clickable || string.IsNullOrWhiteSpace(text))
        {
            if (menuTarget != null) menuTarget.IsVisible = false;
            return;
        }

        var target = menuTarget ?? CreateMenuTarget();
        if (menuLanguage != Loc.DisplayLanguage)
        {
            menuLanguage = Loc.DisplayLanguage;
            target.TextTooltip = Loc.Get("PartyListMenuTooltip");
        }

        var style = (Size, FontType, FontSize, TextFlags, AlignmentType);
        if (!changed && target.IsVisible && measuredStyle == style) return;
        measuredStyle = style;
        var bounds = Vector2.Min(Size, GetTextDrawSize(considerScale: false));
        target.Size = bounds;
        target.Position = GetTextOffset(Size - bounds, AlignmentType);
        target.IsVisible = bounds.X > 0 && bounds.Y > 0;
        if (menuTarget == null)
        {
            target.AttachNode(this);
            menuTarget = target;
        }
    }

    private unsafe CollisionNode CreateMenuTarget()
    {
        var target = new CollisionNode
        {
            NodeFlags = NodeFlags.Enabled,
            ShowClickableCursor = true,
        };
        target.AddEvent(AtkEventType.MouseClick, (_, _, _, evt, data) =>
        {
            if (IsDisposed || !IsVisible || !target.IsVisible || !data->IsLeftClick) return;
            if (!System.Config.PartyListMeter.OpenMenuOnText) return;
            evt->SetEventIsHandled();
            MeterContextMenu.OpenPartyList(target);
        });
        return target;
    }

    private static Vector2 GetTextOffset(Vector2 free, AlignmentType alignment)
    {
        var x = alignment switch
        {
            AlignmentType.Right or AlignmentType.TopRight or AlignmentType.BottomRight => free.X,
            AlignmentType.Center or AlignmentType.Top or AlignmentType.Bottom => free.X / 2,
            _ => 0,
        };
        var y = alignment switch
        {
            AlignmentType.BottomLeft or AlignmentType.Bottom or AlignmentType.BottomRight => free.Y,
            AlignmentType.TopLeft or AlignmentType.Top or AlignmentType.TopRight => 0,
            _ => free.Y / 2,
        };
        return new Vector2(x, y);
    }
}
