using KamiToolKit.UI.Overlays.UiOverlay;
using NativeMeters.Addons;
using NativeMeters.Commands;
using NativeMeters.Configuration;
using NativeMeters.Nodes.Configuration.Meter.Search;
using NativeMeters.Nodes.Configuration.Meter.Tags;
using NativeMeters.Services;
using NativeMeters.Services.Internal;

namespace NativeMeters;

public static class System
{
    public static IMeterService ActiveMeterService { get; set; } = null!;
    public static AddonConfigurationWindow AddonConfigurationWindow { get; set; } = null!;
    public static AddonDetailedBreakdownWindow AddonDetailedBreakdownWindow { get; set; } = null!;
    public static SystemConfiguration Config { get; set; } = null!;
    public static CommandHandler CommandHandler { get; set; } = null!;
    public static DtrService DtrService { get; set; } = null!;
    public static MeterService MeterService { get; set; } = null!;
    public static InternalMeterService InternalMeterService { get; set; } = null!;
    public static OverlayController OverlayController { get; set; } = null!;
    public static OverlayManager OverlayManager { get; set; } = null!;
    public static PartyListMeterManager PartyListMeterManager { get; set; } = null!;
    internal static SetupWizardAddon SetupWizard { get; set; } = null!;
    internal static MeterPlacementAddon MeterPlacementAddon { get; set; } = null!;
    public static TestMeterService TestMeterService { get; set; } = null!;

    public static TagSearchAddon TagSearchAddon { get; set; } = null!;
    public static IconSearchAddon IconSearchAddon { get; set; } = null!;
    public static TextFlagsPickerAddon TextFlagsPickerAddon { get; set; } = null!;

    public static void Clear()
    {
        ActiveMeterService = null!;
        AddonConfigurationWindow = null!;
        AddonDetailedBreakdownWindow = null!;
        Config = null!;
        CommandHandler = null!;
        DtrService = null!;
        MeterService = null!;
        InternalMeterService = null!;
        OverlayController = null!;
        OverlayManager = null!;
        PartyListMeterManager = null!;
        SetupWizard = null!;
        MeterPlacementAddon = null!;
        TestMeterService = null!;
        TagSearchAddon = null!;
        IconSearchAddon = null!;
        TextFlagsPickerAddon = null!;
    }
}
