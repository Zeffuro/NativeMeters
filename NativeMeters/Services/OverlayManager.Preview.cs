using System.Collections.Generic;
using NativeMeters.Configuration;
using NativeMeters.Models;

namespace NativeMeters.Services;

public partial class OverlayManager
{
    private readonly Dictionary<MeterSettings, PreviewTarget> previews = new();

    private PreviewTarget? partyPreview;

    internal Dictionary<MeterSettings, PreviewTarget>.ValueCollection MeterPreviews => previews.Values;
    internal PreviewTarget? PartyPreview => System.Config.General.PreviewEnabled ? partyPreview : null;

    internal IMeterService SourceFor(MeterSettings? meter)
    {
        if (!System.Config.General.PreviewEnabled) return System.ActiveMeterService;
        var target = meter == null ? PartyPreview : GetPreview(meter);
        return target?.Source ?? System.ActiveMeterService;
    }

    internal static IMeterService LiveService =>
        System.Config.ConnectionSettings.SelectedConnectionType == ConnectionType.Internal
            ? System.InternalMeterService : System.MeterService;

    internal PreviewTarget? GetPreview(MeterSettings meter)
        => System.Config.General.PreviewEnabled ? previews.GetValueOrDefault(meter) : null;

    internal bool HasPreviewOverrides()
    {
        var mode = System.TestMeterService.IsMoving ? PreviewMode.Moving : PreviewMode.Static;
        if (PartyPreview is { } party && party.Mode != mode) return true;

        foreach (var target in previews.Values)
            if (target.Mode != mode) return true;

        return false;
    }

    internal void SetPreviewMoving(bool moving)
    {
        System.TestMeterService.IsMoving = moving;
        var mode = moving ? PreviewMode.Moving : PreviewMode.Static;
        foreach (var target in previews.Values) target.Select(mode);
        PartyPreview?.Select(mode);
    }

    internal void RefreshPreview()
    {
        System.TestMeterService.IsMoving = false;
        System.TestMeterService.ResetLocalData();
        System.TestMeterService.Reconnect();
        foreach (var target in previews.Values) target.RefreshFromMaster();
        PartyPreview?.RefreshFromMaster();
    }

    private void UpdatePreviews()
    {
        var config = System.Config;
        if (!config.General.PreviewEnabled || !config.General.IsEnabled || !Service.ClientState.IsLoggedIn)
        {
            ClearPreviews();
            return;
        }

        foreach (var (meter, target) in previews)
        {
            if (meter.IsEnabled && activeMeters.TryGetValue(meter.Id, out var node) && node.MeterSettings == meter
                && node.Placement == null)
                continue;

            previews.Remove(meter);
            target.Dispose();
        }

        foreach (var node in activeMeters.Values)
        {
            if (node.MeterSettings is not { IsEnabled: true } meter || node.Placement != null) continue;
            if (!previews.TryGetValue(meter, out var target))
            {
                target = new PreviewTarget();
                previews.Add(meter, target);
            }
            target.Tick();
        }

        if (config.PartyListMeter.Enabled)
        {
            partyPreview ??= new PreviewTarget();
            partyPreview.Tick();
        }
        else
        {
            partyPreview?.Dispose();
            partyPreview = null;
        }
    }

    private void ClearPreviews()
    {
        if (partyPreview == null && previews.Count == 0) return;

        partyPreview?.Dispose();
        partyPreview = null;
        foreach (var target in previews.Values) target.Dispose();
        previews.Clear();
    }
}
