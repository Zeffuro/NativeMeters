using System;
using Dalamud.Game.Gui.ContextMenu;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.ContextMenu;
using NativeMeters.Configuration;
using NativeMeters.Configuration.Persistence;
using NativeMeters.Data.Stats;
using NativeMeters.Extensions;
using NativeMeters.Localization;
using NativeMeters.Services;
using NativeMeters.Utilities;
using ContextMenu = KamiToolKit.UI.ContextMenu.ContextMenu;

namespace NativeMeters.Addons;

public static class MeterContextMenu
{
    private static ContextMenuItem Separator => new()
    {
        Name = "---------------------------",
        IsEnabled = false,
        OnClick = () => { }
    };

    private static ContextMenu? sharedMenu;
    private static bool opening;
    private static bool ownsMenu;

    private static ContextMenu Prepare()
    {
        if (sharedMenu == null)
        {
            sharedMenu = new ContextMenu();
            Service.ContextMenu.OnMenuOpened += OnMenuOpened;
        }

        sharedMenu.Clear();
        return sharedMenu;
    }

    private static void OnMenuOpened(IMenuOpenedArgs args) => ownsMenu = opening;

    private static void Show(NodeBase sourceNode, ContextMenu menu, Func<IMeterService> current)
    {
        AddActions(menu, current);
        opening = true;
        try
        {
            menu.Open(sourceNode);
        }
        finally
        {
            opening = false;
        }
    }

    internal static void Dispose()
    {
        if (sharedMenu == null) return;
        Service.ContextMenu.OnMenuOpened -= OnMenuOpened;
        if (ownsMenu && !Service.Framework.IsFrameworkUnloading) sharedMenu.Close();
        sharedMenu.Dispose();
        sharedMenu = null;
        ownsMenu = false;
    }

    public static void Open(NodeBase sourceNode, MeterSettings meterSettings)
    {
        var menu = Prepare();

        var collapseLabel = meterSettings.IsCollapsed ? "▼ " + Loc.Get("MenuExpand") : "▲ " + Loc.Get("MenuCollapse");
        menu.AddItem(collapseLabel, () =>
        {
            meterSettings.IsCollapsed = !meterSettings.IsCollapsed;
        });

        var lockLabel = CheckedLabel(Loc.Get("MenuLocked"), meterSettings.IsLocked);
        menu.AddItem(lockLabel, () =>
        {
            if (!System.Config.Meters.Contains(meterSettings)) return;
            meterSettings.IsLocked = !meterSettings.IsLocked;
            ConfigRepository.Save(System.Config);
        });

        var clickthroughLabel = CheckedLabel(Loc.Get("MeterClickthrough"), meterSettings.IsClickthrough);
        menu.AddItem(clickthroughLabel, () =>
        {
            meterSettings.IsClickthrough = !meterSettings.IsClickthrough;
            System.OverlayManager.Setup();
        });

        IMeterService Current() => System.OverlayManager.SourceFor(meterSettings);
        AddEncounterOptions(menu, Current);

        var sortSubMenu = new ContextMenuSubItem
        {
            Name = Loc.Get("MenuSortBy"),
            OnClick = () => { }
        };

        var sortOptions = StatSelector.GetAvailableStatSelectors();
        foreach (var stat in sortOptions)
        {
            bool isSelected = meterSettings.StatToTrack == stat;
            sortSubMenu.AddItem(CheckedLabel(Loc.StatLabel(stat), isSelected), () =>
            {
                meterSettings.StatToTrack = stat;
            });
        }

        menu.AddItem(sortSubMenu);

        Show(sourceNode, menu, Current);
    }

    internal static void OpenPartyList(NodeBase sourceNode)
    {
        var menu = Prepare();
        static IMeterService Current() => System.OverlayManager.SourceFor(null);
        AddEncounterOptions(menu, Current);
        Show(sourceNode, menu, Current);
    }

    private static void AddEncounterOptions(ContextMenu menu, Func<IMeterService> currentSource)
    {
        var privacyLabel = CheckedLabel(Loc.Get("MenuPrivacy"), System.Config.General.PrivacyMode);
        menu.AddItem(privacyLabel, () =>
        {
            System.Config.General.PrivacyMode = !System.Config.General.PrivacyMode;
            ConfigRepository.Save(System.Config);
        });

        var service = currentSource();
        var history = service.GetEncounterHistory();
        if (history.Count == 0) return;

        menu.AddItem(Separator);
        const int pageSize = 20;
        for (var start = 0; start < history.Count; start += pageSize)
        {
            var end = Math.Min(start + pageSize, history.Count);
            var name = Loc.Get("MenuPreviousEncounters");
            var page = new ContextMenuSubItem
            {
                Name = history.Count <= pageSize ? name : $"{name} {start + 1}–{end}",
                OnClick = () => { }
            };
            page.AddItem(CheckedLabel(Loc.Get("MenuLive"), !service.IsViewingHistory), () =>
            {
                if (ReferenceEquals(service, currentSource())) service.SelectLiveEncounter();
            });

            for (var i = start; i < end; i++)
            {
                var entry = history[i];
                var encounter = entry.Encounter;
                var title = encounter?.Title ?? Loc.Get("MenuUnknownEncounter");
                var duration = encounter?.Duration.ToString(@"mm\:ss") ?? "0:00";
                var label = $"{title} ({duration}) - {encounter?.ENCDPS ?? 0:N0} rDPS";
                page.AddItem(CheckedLabel(label, service.SelectedHistoryIndex == i), () =>
                {
                    if (!ReferenceEquals(service, currentSource())) return;
                    var current = service.GetEncounterHistory();
                    for (var index = 0; index < current.Count; index++)
                    {
                        if (!ReferenceEquals(current[index], entry)) continue;
                        service.SelectEncounter(index);
                        break;
                    }
                });
            }

            menu.AddItem(page);
        }
    }

    private static void AddActions(ContextMenu menu, Func<IMeterService> current)
    {
        var service = current();
        void IfCurrent(Action action)
        {
            if (ReferenceEquals(service, current())) action();
        }

        menu.AddItem(Separator);
        menu.AddItem(Loc.Get("MenuCopyClipboard"), () => IfCurrent(() => ClipboardService.CopyEncounterSummary(service)));

        menu.AddItem(Separator);

        menu.AddItem(Loc.EnumLabel(MeterButtonAction.ResetDummies), EnmityUtilities.ResetAllStrikingDummies);

        menu.AddItem(Loc.Get("MenuEndEncounter"), () => IfCurrent(service.EndEncounter));
        menu.AddItem(Loc.Get("MenuClearMeter"), () => IfCurrent(service.ClearMeter));

        if (service.GetEncounterHistory().Count > 0)
            menu.AddItem(Loc.Get("MenuClearHistory"), () => IfCurrent(service.ClearHistory));

        menu.AddItem(Separator);

        menu.AddItem(Loc.EnumLabel(MeterButtonAction.DetailedBreakdown),
            () => System.AddonDetailedBreakdownWindow.RequestToggle());

        menu.AddItem(Loc.EnumLabel(MeterButtonAction.Settings), () => System.AddonConfigurationWindow.Toggle());
    }

    private static string CheckedLabel(string label, bool selected) => selected ? "✓ " + label : label;
}
