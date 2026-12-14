using System;
using System.Linq;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using NativeMeters.Localization;
using NativeMeters.Services;

namespace NativeMeters.Addons;

internal sealed class MeterPreviewAddon(NativeAddon owner) : NativeAddon
{
    private TabBarNode modes = null!;
    private TextButtonNode refresh = null!;
    private bool requested;
    private bool active;
    private bool positioned;
    private bool mixed;

    internal unsafe void TogglePreview()
    {
        if (InternalAddon is not null)
        {
            Stop();
            return;
        }

        if (!owner.IsOpen) return;

        requested = true;
        Open();
    }

    protected override unsafe void OnSetup(AtkUnitBase* addon, Span<AtkValue> values)
    {
        AtkUnitBase* parent = owner;
        if (!requested || parent is null || !owner.IsOpen) return;

        this.SetLocalizedTitle("PreviewAll");
        var service = System.TestMeterService;
        NativeUiBuilder.Create(ContentSize, ContentStartPosition, builder =>
        {
            builder.TabBar((TabBarBuilder tabs) => tabs
                    .AddTab(Loc.Get("PreviewStatic"), () => System.OverlayManager.SetPreviewMoving(false))
                    .AddTab(Loc.Get("PreviewMoving"), () => System.OverlayManager.SetPreviewMoving(true)), out modes)
                .Spacer(8)
                .TextButton(Loc.Get("PreviewRefreshAll"), RefreshSamples, out refresh);
        }).AttachNode(this);

        if (!positioned)
        {
            var screen = (Vector2)AtkStage.Instance()->ScreenSize;
            var bounds = Vector2.Max(Vector2.Zero, screen - Size * addon->Scale);
            var x = parent->X + owner.Size.X * parent->Scale + 4;
            if (x > bounds.X) x = parent->X - Size.X * addon->Scale - 4;
            SetWindowPosition(Vector2.Clamp(new Vector2(x, parent->Y), Vector2.Zero, bounds));
            positioned = true;
        }

        service.IsMoving = false;
        service.ResetLocalData();
        service.Reconnect();
        mixed = false;
        active = true;
        SetPreview(true);
    }

    private void RefreshSamples()
    {
        if (!active) return;

        System.OverlayManager.RefreshPreview();
        modes.SelectTab(Loc.Get("PreviewStatic"));
        mixed = false;
    }

    protected override unsafe void OnUpdate(AtkUnitBase* addon)
    {
        if (!active) return;

        var hasOverrides = System.OverlayManager.HasPreviewOverrides();
        if (mixed == hasOverrides) return;

        mixed = hasOverrides;
        if (!mixed)
        {
            modes.SelectTab(Loc.Get(System.TestMeterService.IsMoving ? "PreviewMoving" : "PreviewStatic"));
            return;
        }

        foreach (var button in modes.NavigationChildren.OfType<TabBarRadioButtonNode>())
        {
            button.IsChecked = false;
            button.IsSelected = false;
        }
    }

    internal void RefreshLanguage()
    {
        if (!active || !IsOpen) return;

        this.SetLocalizedTitle("PreviewAll");
        var buttons = modes.NavigationChildren.OfType<TabBarRadioButtonNode>().ToArray();
        buttons[0].String = Loc.Get("PreviewStatic");
        buttons[1].String = Loc.Get("PreviewMoving");
        refresh.String = Loc.Get("PreviewRefreshAll");
    }

    internal void Stop()
    {
        if (!requested) return;

        EndPreview();
        Close();
    }

    private void EndPreview()
    {
        requested = false;
        if (!active) return;

        active = false;
        System.TestMeterService.IsMoving = false;
        SetPreview(false);
    }

    private static void SetPreview(bool enabled)
    {
        System.Config.General.PreviewEnabled = enabled;
        if (Service.Framework is not { IsFrameworkUnloading: false }) return;

        System.OverlayManager?.UpdateActiveService();
        System.PartyListMeterManager?.UpdateSettings();
    }

    protected override unsafe void OnHide(AtkUnitBase* addon) => EndPreview();

    protected override unsafe void OnFinalize(AtkUnitBase* addon) => EndPreview();
}
