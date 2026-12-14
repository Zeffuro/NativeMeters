using System;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Nodes.Layout;
using NativeMeters.Localization;

namespace NativeMeters.Nodes.Configuration.Meter;

internal sealed class MeterImportConfirmationAddon(NativeAddon owner) : NativeAddon
{
    private sealed record RequestData(string MeterName, Action Apply);

    private RequestData? request;
    private int blockedOwnerId;

    public unsafe bool IsBusy => InternalAddon is not null || request is not null;

    public unsafe void Request(string name, Action onConfirm)
    {
        if (IsBusy || !owner.IsOpen) return;

        var meterName = string.IsNullOrWhiteSpace(name) ? Loc.Get("MeterUnnamed") : name.Replace('\r', ' ').Replace('\n', ' ');
        request = new RequestData(meterName, onConfirm);
        try
        {
            Open();
        }
        finally
        {
            if (InternalAddon is null) ClearRequest();
        }
    }

    protected override unsafe void OnSetup(AtkUnitBase* addon, Span<AtkValue> values)
    {
        if (request is not { } pending) return;

        this.SetLocalizedTitle("WindowImportMeter");
        const float gap = 8;
        const float buttonWidth = 156;
        var size = ContentSize - new Vector2(2 * gap);
        NativeUiBuilder.Create(size, ContentStartPosition + new Vector2(gap), builder =>
        {
            builder.TextWrapped(Loc.Get("MeterReplacePrompt"), 2, out var prompt, text => text.FontSize = 14);
            prompt.Height = 36;
            builder.Text(pending.MeterName, text =>
                {
                    text.FontSize = 14;
                    text.TextFlags = TextFlags.Ellipsis;
                })
                .Spacer(gap)
                .HorizontalList(row => row
                    .AddNode(new HorizontalListNode())
                    .TextButton(Loc.Get("MeterCancel"), () =>
                    {
                        if (ReferenceEquals(request, pending)) Cancel();
                    }, button => button.Width = buttonWidth)
                    .Spacer(gap)
                    .TextButton(Loc.Get("MeterReplace"), () => Confirm(pending), button => button.Width = buttonWidth),
                    footer =>
                    {
                        footer.LayoutFill = LayoutFill.Disabled;
                        footer.Height = ConfigurationLayout.ControlHeight;
                    });
        }).AttachNode(this);
    }

    protected override unsafe void OnShow(AtkUnitBase* addon)
    {
        AtkUnitBase* ownerAddon = owner;
        if (ownerAddon is null || request is null || blockedOwnerId != 0 || ownerAddon->NumBlockingAddons == byte.MaxValue) return;

        ownerAddon->NumBlockingAddons++;
        blockedOwnerId = ownerAddon->Id;
    }

    protected override unsafe void OnHide(AtkUnitBase* addon) => ClearRequest();

    protected override unsafe void OnFinalize(AtkUnitBase* addon) => ClearRequest();

    public void Cancel()
    {
        if (request is null) return;

        ClearRequest();
        Close();
    }

    private void Confirm(RequestData pending)
    {
        if (!ReferenceEquals(request, pending)) return;

        Cancel();
        pending.Apply();
    }

    private unsafe void ClearRequest()
    {
        request = null;

        if (blockedOwnerId == 0) return;
        AtkUnitBase* ownerAddon = owner;
        if (ownerAddon is not null && ownerAddon->Id == blockedOwnerId && ownerAddon->NumBlockingAddons > 0)
            ownerAddon->NumBlockingAddons--;

        blockedOwnerId = 0;
    }
}
