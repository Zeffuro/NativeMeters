using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Extensions;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Overlays.UiOverlay;
using NativeMeters.Addons;
using NativeMeters.Configuration;
using NativeMeters.Localization;
using NativeMeters.Services;
using NativeMeters.Utilities;

namespace NativeMeters.Nodes;

internal sealed class PartyListMenuOverlay : OverlayNode
{
    private readonly CircleButtonNode button;
    private MeterButtonAction buttonAction;
    private string? menuLanguage;

    public override OverlayLayer OverlayLayer => OverlayLayer.BehindUserInterface;
    public override bool HideWithNativeUi => System.Config.Visibility.HideWithNativeUi;

    public PartyListMenuOverlay()
    {
        Size = new Vector2(24);
        RemoveNodeFlags(NodeFlags.EmitsEvents, NodeFlags.RespondToMouse, NodeFlags.HasCollision);
        button = new CircleButtonNode
        {
            Icon = CircleButtonIcon.Exclamation,
            Size = Size,
            IsVisible = false,
            OnClick = ExecuteAction,
        };
        button.AttachNode(this);
    }

    public void ShowButton(Vector2 origin, float scale, PartyListMeterSettings settings)
    {
        if (settings.MenuOpacity == 0)
        {
            HideButton();
            return;
        }

        Alpha = settings.MenuOpacity / 100f;
        var icon = settings.MenuIcon == PartyListMenuIcon.Cog
            ? CircleButtonIcon.GearCog
            : CircleButtonIcon.Exclamation;
        if (button.Icon != icon)
            button.Icon = icon;

        if (buttonAction != settings.ButtonAction || menuLanguage != Loc.DisplayLanguage)
        {
            buttonAction = settings.ButtonAction;
            menuLanguage = Loc.DisplayLanguage;
            button.TextTooltip = buttonAction == MeterButtonAction.ContextMenu
                ? Loc.Get("PartyListMenuTooltip")
                : Loc.EnumLabel(buttonAction);
        }

        Position = origin + settings.GetMenuButtonOffset(button.Width) * scale;
        Scale = new Vector2(scale);
        button.IsVisible = true;
    }

    public void HideButton() => button.IsVisible = false;

    protected override void OnUpdate() => IsVisible = button.IsVisible;

    private void ExecuteAction()
    {
        if (IsDisposed || !button.IsVisible)
            return;

        var settings = System.Config.PartyListMeter;
        if (!settings.Enabled || !settings.ShowContextMenuButton || settings.MenuOpacity == 0
            || settings.ButtonAction != buttonAction)
            return;

        switch (buttonAction)
        {
            case MeterButtonAction.ResetDummies:
                EnmityUtilities.ResetAllStrikingDummies();
                break;
            case MeterButtonAction.DetailedBreakdown:
                System.AddonDetailedBreakdownWindow.RequestToggle();
                break;
            case MeterButtonAction.Settings:
                System.AddonConfigurationWindow.Toggle();
                break;
            case MeterButtonAction.CopyEncounterSummary:
                ClipboardService.CopyEncounterSummary(System.OverlayManager.SourceFor(null));
                break;
            default:
                MeterContextMenu.OpenPartyList(button);
                break;
        }
    }
}
