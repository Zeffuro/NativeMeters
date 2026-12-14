using System;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Utility;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using NativeMeters.Configuration.Persistence;
using NativeMeters.Localization;
using NativeMeters.Nodes.Configuration;
using NativeMeters.Nodes.Configuration.Connection;
using NativeMeters.Nodes.Configuration.General;
using NativeMeters.Nodes.Configuration.Meter;
using NativeMeters.Nodes.Configuration.PartyList;
using NativeMeters.Nodes.Configuration.Visibility;
using NativeMeters.Services;
using static NativeMeters.Nodes.Configuration.Setup.SetupControls;

namespace NativeMeters.Addons;

public class AddonConfigurationWindow : NativeAddon
{
    private sealed class WindowLayout : VerticalListNode
    {
        protected override void AssignNavigationIndices(ref int currentIndex)
        {
            var headerIndex = (int)ConfigurationNavigation.PreviewIndex;
            foreach (var node in Nodes)
            {
                if (node is TabbedContentNode) AssignNavigationIndex(node, ref currentIndex);
                else AssignNavigationIndex(node, ref headerIndex);
            }
        }
    }

    private readonly MeterPreviewAddon preview;
    private readonly MeterImportConfirmationAddon meterImportConfirmation;
    private readonly AddMeterDialogAddon addMeterDialog = new()
    {
        InternalName = "NativeMetersAddMeter",
        Title = Loc.GetWindowHeader("MeterAdd").Title,
        Size = new Vector2(DialogWidth, DialogHeight),
        RememberClosePosition = false,
    };

    private GeneralScrollingAreaNode general = null!;
    private ConfigurationController? controller;
    private volatile bool isDisposing;
    private bool reopenForLanguageChange;
    private float languageChangeScrollPosition;

    public AddonConfigurationWindow()
    {
        preview = new MeterPreviewAddon(this)
        {
            InternalName = "NativeMetersPreview",
            Title = Loc.GetWindowHeader("PreviewAll").Title,
            Size = new Vector2(280, 120),
            EnableContextMenu = false,
        };

        meterImportConfirmation = new MeterImportConfirmationAddon(this)
        {
            InternalName = "NativeMetersImportConfirm",
            Title = Loc.GetWindowHeader("WindowImportMeter").Title,
            Size = new Vector2(456, 170),
            RememberClosePosition = false,
            EnableContextMenu = false,
            DepthLayer = 6,
        };
    }

    protected override unsafe void OnSetup(AtkUnitBase* addon, Span<AtkValue> atkValueSpan)
    {
        var isLanguageReopen = reopenForLanguageChange;
        reopenForLanguageChange = false;
        if (!isLanguageReopen) System.OverlayManager?.CancelPlacement();

        this.SetLocalizedTitle("WindowConfiguration");
        var tabs = new TabbedContentNode { Size = ContentSize };
        var builder = new TabbedContentBuilder(tabs);
        var navigation = new ConfigurationController(tabs);
        controller = navigation;
        const float gap = 16;
        AddPage("TabGeneral", () => general = new GeneralScrollingAreaNode(ChangeLanguage));
        AddPage("TabConnection", () => new ConnectionScrollingAreaNode());
        AddPage("TabPartyList", () => new PartyListScrollingAreaNode());
        MeterManagementNode meters = null!;
        builder.AddTab(Loc.Get("TabMeters"), page =>
        {
            meters = new MeterManagementNode(addMeterDialog, meterImportConfirmation)
            {
                Size = page.Build().Size - new Vector2(0, gap),
            };
            page.Spacer(gap).AddNode(meters);
        }, onTabChanged: () =>
        {
            meters.UpdateLayout();
            navigation.ShowMeters(meters);
        });
        AddPage("TabColors", () => new ColorConfigurationNode());
        AddPage("TabVisibility", () => new VisibilityScrollingAreaNode());

        const float headerY = 7;
        var headerHeight = ContentStartPosition.Y - headerY;
        var window = new NodeBuilder<WindowLayout>();
        var layout = window.Build();
        layout.Position = new Vector2(ContentStartPosition.X, headerY);
        layout.Size = ContentSize + new Vector2(0, headerHeight);
        window.HorizontalList(row => row
                .Spacer(Size.X - ContentStartPosition.X - 150)
                .TextButton(Loc.Get("GeneralPreview"), preview.TogglePreview, button => button.Width = 108),
                row =>
                {
                    row.FitHeight = false;
                    row.Height = headerHeight;
                })
            .AddNode(tabs);
        layout.AttachNode(this);
        navigation.ShowPage(general);
        base.OnSetup(addon, atkValueSpan);

        if (isLanguageReopen)
        {
            preview.RefreshLanguage();
            var scrollBar = general.ScrollBarNode;
            scrollBar.ScrollPosition = Math.Clamp(languageChangeScrollPosition, 0, scrollBar.ScrollMaxPosition);
        }

        addon->UldManager.SetupTextRecursive();

        void AddPage(string key, Func<ScrollingNode<VerticalListNode>> create)
        {
            ScrollingNode<VerticalListNode> area = null!;
            builder.AddTab(Loc.Get(key), page =>
            {
                area = create();
                area.LayoutFill = LayoutFill.Vertical;
                page.Build().Width = tabs.Width;
                area.Width = tabs.Width;
                page.Spacer(gap).AddNode(area);
            }, onTabChanged: () =>
            {
                meterImportConfirmation.Cancel();
                area.UpdateLayout();
                navigation.ShowPage(area);
            });
        }
    }

    protected override unsafe void OnUpdate(AtkUnitBase* addon)
    {
        if (IsOpen && !isDisposing) controller?.Update(addon);
    }

    private void ChangeLanguage(string? language)
    {
        // The dropdown still uses its native nodes after invoking this callback.
        _ = Service.Framework.RunOnTick(() =>
        {
            if (!CanReopen() || Loc.LanguageOverride == language) return;

            Loc.SetLanguage(language);
            System.Config.General.UiLanguage = Loc.LanguageOverride;
            ConfigRepository.Save(System.Config);

            if (!IsOpen || reopenForLanguageChange) return;

            languageChangeScrollPosition = general.ScrollBarNode.ScrollPosition;
            reopenForLanguageChange = true;
            Close();
        }, delayTicks: 1);
    }

    private bool CanReopen()
        => !isDisposing && ReferenceEquals(System.AddonConfigurationWindow, this)
            && Service.Framework is { IsFrameworkUnloading: false };

    private unsafe void ReopenAfterLanguageChange(int ticksRemaining)
    {
        if (!reopenForLanguageChange || !CanReopen()) return;

        if (InternalAddon is null)
        {
            Open();
            if (InternalAddon is null)
            {
                reopenForLanguageChange = false;
                ClosePreview();
            }
        }
        else if (ticksRemaining > 0)
        {
            _ = Service.Framework.RunOnTick(() => ReopenAfterLanguageChange(ticksRemaining - 1), delayTicks: 1);
        }
        else
        {
            reopenForLanguageChange = false;
            ClosePreview();
            Service.Logger.Warning("The settings window did not finish closing after the language changed.");
        }
    }

    internal void ClosePreview() => preview.Stop();

    internal void CancelLanguageReopen() => isDisposing = true;

    protected override unsafe void OnFinalize(AtkUnitBase* addon)
    {
        controller = null;
        general = null!;
        meterImportConfirmation.Cancel();
        addMeterDialog.OnMeterCreated = null;

        if (reopenForLanguageChange && CanReopen())
        {
            base.OnFinalize(addon);
            _ = Service.Framework.RunOnTick(() => ReopenAfterLanguageChange(60), delayTicks: 1);
            return;
        }

        ClosePreview();
        if (System.Config is { } config) ConfigRepository.Save(config);

        base.OnFinalize(addon);
    }

    protected override unsafe void OnHide(AtkUnitBase* addon)
    {
        if (!reopenForLanguageChange || !CanReopen()) ClosePreview();
        meterImportConfirmation.Cancel();
        addMeterDialog.Close();
        System.TextFlagsPickerAddon?.Close();
        base.OnHide(addon);
    }

    public override void Dispose()
    {
        CancelLanguageReopen();
        preview.Dispose();
        meterImportConfirmation.Dispose();
        addMeterDialog.Close();
        System.TextFlagsPickerAddon?.Close();
        addMeterDialog.OnMeterCreated = null;
        addMeterDialog.Dispose();
        base.Dispose();
    }

    public override async ValueTask DisposeAsync()
    {
        CancelLanguageReopen();
        if (ThreadSafety.IsMainThread)
        {
            Dispose();
            return;
        }

        await preview.DisposeAsync();
        await addMeterDialog.CloseAsync();
        await meterImportConfirmation.DisposeAsync();
        if (System.TextFlagsPickerAddon is not null)
        {
            await System.TextFlagsPickerAddon.CloseAsync();
        }

        addMeterDialog.OnMeterCreated = null;
        await addMeterDialog.DisposeAsync();
        await base.DisposeAsync();
    }
}
