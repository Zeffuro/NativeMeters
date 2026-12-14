using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Client.System.Input;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using NativeMeters.Localization;
using NativeMeters.Models;
using NativeMeters.Models.Breakdown;
using NativeMeters.Nodes.Breakdown;
using NativeMeters.Nodes.Configuration;
using NativeMeters.Services;

namespace NativeMeters.Addons;

public class AddonDetailedBreakdownWindow : NativeAddon
{
    private const float ScrollbarContentGutter = 16.0f;
    private const float ControlHeight = 24;
    private const float EncounterButtonWidth = 70;
    private const float SortDropdownWidth = 126;
    private const float LockButtonWidth = 22;

    private TabBarNode tabBarNode = null!;
    private EncounterSummaryBarNode summaryBar = null!;
    private ScrollingNode<VerticalListNode> scrollingContent = null!;
    private BreakdownTableHeaderNode tableHeader = null!;

    private TextButtonNode prevButton = null!;
    private TextButtonNode nextButton = null!;
    private TextNode encounterLabelNode = null!;
    private TextureButtonNode orderLockButton = null!;

    private BreakdownTab currentTab = BreakdownTab.Damage;
    private BreakdownSortMode sortMode = BreakdownSortMode.Output;
    private IMeterService? hookedService;
    private CombatDataMessage? selectedEncounter;
    private string damageLabel = string.Empty;
    private string healingLabel = string.Empty;
    private bool isOrderLocked;

    private readonly List<BreakdownPlayerSectionNode> sectionPool = new();
    private readonly HashSet<string> expandedCombatantKeys = new();
    private readonly List<string> currentCombatantOrder = new();
    private readonly List<string> lockedCombatantOrder = new();

    private BreakdownTableLayout tableLayout = null!;
    private bool needsCollisionRefresh;
    private float lastScrollPosition = -1.0f;
    private bool isUiReady;
    private bool togglePending;
    private bool needsRefresh;

    internal void RequestToggle() => togglePending = true;

    internal void ApplyPendingChanges()
    {
        if (togglePending)
        {
            togglePending = false;
            if (Service.ClientState.IsLoggedIn) Toggle();
            return;
        }

        if (!isUiReady || !needsRefresh) return;
        needsRefresh = false;
        RefreshData();
    }

    protected override unsafe void OnSetup(AtkUnitBase* addon, Span<AtkValue> atkValueSpan)
    {
        this.SetLocalizedTitle("WindowBreakdown");
        damageLabel = Loc.Get("BreakdownDamage");
        healingLabel = Loc.Get("BreakdownHealing");

        summaryBar = EncounterSummaryBarNode.Build();
        tableLayout = new BreakdownTableLayout();
        tableHeader = new BreakdownTableHeaderNode(tableLayout);

        var content = NativeUiBuilder.Create(ContentSize, ContentStartPosition, builder => builder
            .HorizontalList(BuildEncounterRow, row => row.Height = ControlHeight)
            .Spacer(4)
            .TabBar((TabBarBuilder tabs) => tabs
                .AddTab(damageLabel, () => SwitchTab(BreakdownTab.Damage))
                .AddTab(healingLabel, () => SwitchTab(BreakdownTab.Healing)), out tabBarNode)
            .Spacer(4)
            .HorizontalList(row => row.Spacer(8).AddNode(summaryBar).Spacer(8), row =>
            {
                row.Height = 28;
                row.FitHeight = false;
            })
            .Spacer(2)
            .HorizontalList(BuildSortRow, row =>
            {
                row.Height = ControlHeight;
                row.Alignment = HorizontalListAnchor.Right;
            })
            .Spacer(2)
            .HorizontalList(row => row
                .Spacer(BreakdownPlayerSectionNode.RowIndent)
                .AddNode(tableHeader)
                .Spacer(ScrollbarContentGutter), row => row.Height = BreakdownTableHeaderNode.TotalHeight)
            .Scrolling(list => list.Build().ItemSpacing = 2, out scrollingContent, area =>
            {
                area.LayoutFill = LayoutFill.Vertical;
                area.ContentNode.StretchWidth = false;
            }));

        scrollingContent.ScrollBarNode.OnScrollChanged = _ => QueueCollisionRefresh();
        if (currentTab == BreakdownTab.Healing) tabBarNode.SelectTab(healingLabel);
        content.AttachNode(this);

        isUiReady = true;
        ReSubscribeToEvents();

        base.OnSetup(addon, atkValueSpan);
    }

    private void BuildEncounterRow(NodeBuilder row)
    {
        row.Build().ItemSpacing = 4;
        row.TextButton(Loc.Get("BreakdownPrevious"), () => NavigateEncounter(-1), out prevButton,
                button => button.Width = EncounterButtonWidth)
            .Text(Loc.Get("BreakdownLive"), out encounterLabelNode, label =>
            {
                label.FontSize = 14;
                label.TextFlags = TextFlags.Ellipsis;
                label.AlignmentType = AlignmentType.Center;
                label.LayoutFill = LayoutFill.Horizontal;
            })
            .TextButton(Loc.Get("BreakdownNext"), () => NavigateEncounter(1), out nextButton,
                button => button.Width = EncounterButtonWidth);
    }

    // Padlock artwork and scaling from Kami's VanillaPlus LockChatButton.
    private Vector2 OrderLockCoordinates => new(isOrderLocked ? 88 : 48, 0);

    private void BuildSortRow(NodeBuilder row)
    {
        var modes = Enum.GetValues<BreakdownSortMode>().ToList();
        row.Combo(modes, sortMode, SelectSortMode, value => Loc.EnumLabel(value), dropdown =>
            {
                dropdown.LayoutFill = LayoutFill.Disabled;
                dropdown.Width = SortDropdownWidth;
                dropdown.MaxListOptions = 4;
            })
            .Spacer(4)
            .TextureButton("ui/uld/ActionBar.tex", OrderLockCoordinates, new Vector2(20, 24),
                OnOrderLockClicked, out orderLockButton, button =>
                {
                    button.Size = new Vector2(LockButtonWidth, ControlHeight);
                    button.TextTooltip = Loc.Get("BreakdownLockOrder");
                });

        orderLockButton.ImageNode.Scale = new Vector2(0.9f);
        orderLockButton.ImageNode.Origin = orderLockButton.Size / 2;
    }

    private void SelectSortMode(BreakdownSortMode selected)
    {
        sortMode = selected;
        if (isOrderLocked) lockedCombatantOrder.Clear();
        needsRefresh = true;
    }

    public void ReSubscribeToEvents()
    {
        if (hookedService != null)
        {
            hookedService.CombatDataUpdated -= OnCombatDataUpdated;
            hookedService = null;
        }

        if (!isUiReady) return;
        hookedService = System.InternalMeterService;
        hookedService.CombatDataUpdated += OnCombatDataUpdated;

        needsRefresh = true;
    }

    private void NavigateEncounter(int direction)
    {
        var history = System.InternalMeterService.GetEncounterHistory();
        var index = System.InternalMeterService.IndexOfEncounter(selectedEncounter) - direction;
        if (index < -1 || index >= history.Count) return;

        selectedEncounter = index < 0 ? null : history[index];
        SetOrderLock(false);
        needsRefresh = true;
    }

    private void UpdateEncounterNavigation()
    {
        var service = System.InternalMeterService;
        var index = service.IndexOfEncounter(selectedEncounter);
        prevButton.IsEnabled = index + 1 < service.GetEncounterHistory().Count;
        nextButton.IsEnabled = index >= 0;
        if (index < 0)
        {
            selectedEncounter = null;
            encounterLabelNode.String = Loc.Get("BreakdownLive");
            return;
        }

        var enc = selectedEncounter?.Encounter;
        var title = enc?.Title ?? Loc.Get("BreakdownUnknown");
        var dur = enc?.Duration.ToString(@"mm\:ss") ?? "0:00";
        encounterLabelNode.String = Loc.Format("BreakdownEncounterTitle", title, dur);
    }

    private void SwitchTab(BreakdownTab tab)
    {
        if (currentTab == tab) return;
        currentTab = tab;
        needsRefresh = true;
    }

    private void OnCombatDataUpdated() => needsRefresh = true;

    private void RefreshData()
    {
        UpdateEncounterNavigation();

        bool isDamageMode = currentTab == BreakdownTab.Damage;
        tableHeader.UpdateLabels(isDamageMode ? damageLabel : healingLabel, isDamageMode ? "DPS" : "HPS");

        using var visibility = new LayoutVisibilityScope(scrollingContent.ContentNode);
        var snapshot = System.InternalMeterService.GetBreakdownSnapshot(selectedEncounter);
        if (snapshot?.Encounter == null || snapshot.Combatant == null)
        {
            summaryBar.Update(null, currentTab);
            currentCombatantOrder.Clear();
            for (int i = 0; i < sectionPool.Count; i++)
                sectionPool[i].IsVisible = false;
            RecalculateScrollingContent();
            return;
        }

        var encounter = snapshot.Encounter;
        var combatants = snapshot.Combatant.Values.ToList();
        summaryBar.Update(encounter, currentTab);
        OrderCombatants(combatants);

        float listWidth = GetScrollingContentWidth();

        double duration = encounter.DURATION > 0 ? encounter.DURATION : 1.0;

        while (sectionPool.Count < combatants.Count)
        {
            var section = new BreakdownPlayerSectionNode(tableLayout) { IsVisible = false };
            section.OnToggle = isExpanded =>
            {
                if (!string.IsNullOrEmpty(section.CombatantKey))
                {
                    if (isExpanded)
                    {
                        expandedCombatantKeys.Add(section.CombatantKey);
                    }
                    else
                    {
                        expandedCombatantKeys.Remove(section.CombatantKey);
                    }
                }

                needsRefresh = true;
            };
            sectionPool.Add(section);
            scrollingContent.ContentNode.AddNode(section);
        }

        for (int i = 0; i < combatants.Count; i++)
        {
            var section = sectionPool[i];
            var combatantKey = BreakdownPlayerSectionNode.GetCombatantKey(combatants[i]);
            section.IsVisible = true;
            if (section.Width != listWidth) section.Width = listWidth;
            section.SetCollapsed(!expandedCombatantKeys.Contains(combatantKey));
            section.SetData(combatants[i], currentTab, duration);
        }

        for (int i = combatants.Count; i < sectionPool.Count; i++)
            sectionPool[i].IsVisible = false;

        RecalculateScrollingContent();
    }

    private float GetScrollingContentWidth()
        => Math.Max(0, scrollingContent.Width - ScrollbarContentGutter);

    private void RecalculateScrollingContent()
    {
        var scrollBar = scrollingContent.ScrollBarNode;
        var position = scrollBar.ScrollPosition;
        scrollingContent.UpdateLayout();
        scrollingContent.ContentNode.Width = GetScrollingContentWidth();
        scrollingContent.ContentNode.UpdateLayout();
        scrollBar.UpdateScrollParams();
        scrollBar.ScrollPosition = Math.Clamp(position, 0, scrollBar.ScrollMaxPosition);
        QueueCollisionRefresh();
    }

    private void QueueCollisionRefresh()
        => needsCollisionRefresh = true;

    private void OnOrderLockClicked()
    {
        SetOrderLock(!isOrderLocked);
        needsRefresh = true;
    }

    private void SetOrderLock(bool locked)
    {
        if (orderLockButton == null || isOrderLocked == locked) return;
        isOrderLocked = locked;
        orderLockButton.TextureCoordinates = OrderLockCoordinates;

        lockedCombatantOrder.Clear();
        if (locked)
        {
            lockedCombatantOrder.AddRange(currentCombatantOrder);
        }
    }

    private void OrderCombatants(List<Combatant> combatants)
    {
        SortCombatants(combatants);

        if (isOrderLocked)
        {
            ApplyLockedCombatantOrder(combatants);
        }

        currentCombatantOrder.Clear();
        currentCombatantOrder.AddRange(combatants.Select(BreakdownPlayerSectionNode.GetCombatantKey));
    }

    private void SortCombatants(List<Combatant> combatants)
    {
        combatants.Sort((a, b) => sortMode switch
        {
            BreakdownSortMode.Name => CompareName(a, b),
            BreakdownSortMode.Job => CompareJob(a, b),
            BreakdownSortMode.Role => CompareRole(a, b),
            _ => CompareOutputThenName(a, b),
        });
    }

    private void ApplyLockedCombatantOrder(List<Combatant> combatants)
    {
        if (lockedCombatantOrder.Count == 0)
        {
            lockedCombatantOrder.AddRange(combatants.Select(BreakdownPlayerSectionNode.GetCombatantKey));
            return;
        }

        var lockedIndex = lockedCombatantOrder
            .Select((key, index) => (key, index))
            .ToDictionary(entry => entry.key, entry => entry.index);

        var ordered = combatants
            .Select((combatant, sortedIndex) => new
            {
                Combatant = combatant,
                SortedIndex = sortedIndex,
                LockedIndex = lockedIndex.GetValueOrDefault(BreakdownPlayerSectionNode.GetCombatantKey(combatant), int.MaxValue),
            })
            .OrderBy(entry => entry.LockedIndex)
            .ThenBy(entry => entry.SortedIndex)
            .Select(entry => entry.Combatant)
            .ToList();

        combatants.Clear();
        combatants.AddRange(ordered);

        foreach (var key in combatants.Select(BreakdownPlayerSectionNode.GetCombatantKey))
        {
            if (!lockedIndex.ContainsKey(key))
            {
                lockedCombatantOrder.Add(key);
            }
        }
    }

    private int CompareOutputThenName(Combatant a, Combatant b)
    {
        var outputComparison = currentTab switch
        {
            BreakdownTab.Healing => b.ENCHPS.CompareTo(a.ENCHPS),
            _ => b.ENCDPS.CompareTo(a.ENCDPS),
        };

        return outputComparison != 0 ? outputComparison : CompareName(a, b);
    }

    private int CompareRole(Combatant a, Combatant b)
    {
        var roleComparison = GetRoleSortPriority(a).CompareTo(GetRoleSortPriority(b));
        return roleComparison != 0 ? roleComparison : CompareOutputThenName(a, b);
    }

    private int CompareJob(Combatant a, Combatant b)
    {
        var jobComparison = string.Compare(GetJobSortLabel(a), GetJobSortLabel(b), StringComparison.OrdinalIgnoreCase);
        return jobComparison != 0 ? jobComparison : CompareOutputThenName(a, b);
    }

    private static int CompareName(Combatant a, Combatant b)
        => string.Compare(
            BreakdownPlayerSectionNode.GetDisplayName(a, localized: false),
            BreakdownPlayerSectionNode.GetDisplayName(b, localized: false),
            StringComparison.OrdinalIgnoreCase);

    private static string GetJobSortLabel(Combatant combatant)
    {
        if (combatant.Job.RowId == 0)
        {
            return combatant.Name.Equals("Limit Break", StringComparison.OrdinalIgnoreCase)
                ? "ZZY Limit Break"
                : "ZZZ Other";
        }

        return combatant.Job.Abbreviation.ToString();
    }

    private static int GetRoleSortPriority(Combatant combatant)
        => combatant.Job.Role switch
        {
            1 => 0,
            4 => 1,
            2 or 3 => 2,
            _ => 3,
        };

    protected override unsafe void OnUpdate(AtkUnitBase* addon)
    {
        base.OnUpdate(addon);
        if (!isUiReady) return;

        var currentScrollPosition = scrollingContent?.ScrollBarNode.ScrollPosition ?? 0.0f;
        if (Math.Abs(currentScrollPosition - lastScrollPosition) > 0.1f)
        {
            lastScrollPosition = currentScrollPosition;
            QueueCollisionRefresh();
        }

        if (needsCollisionRefresh)
        {
            addon->UpdateCollisionNodeList(false);
            needsCollisionRefresh = false;
        }

        ref var focus = ref RaptureAtkUnitManager.Instance()->FocusedUnitsList;
        if (focus.Count == 0 || focus.Entries[focus.Count - 1].Value != addon) return;

        var input = UIInputData.Instance();
        if (input->IsInputIdDown(InputId.TAB_PREV) || input->IsInputIdDown(InputId.TAB_NEXT))
            tabBarNode.SelectTab(currentTab == BreakdownTab.Damage ? healingLabel : damageLabel);
    }

    protected override unsafe void OnHide(AtkUnitBase* addon)
    {
        isUiReady = false;
        base.OnHide(addon);
    }

    protected override unsafe void OnFinalize(AtkUnitBase* addon)
    {
        isUiReady = false;
        needsRefresh = false;
        needsCollisionRefresh = false;
        lastScrollPosition = -1.0f;
        if (hookedService != null)
        {
            hookedService.CombatDataUpdated -= OnCombatDataUpdated;
            hookedService = null;
        }

        selectedEncounter = null;
        sectionPool.Clear();
        tabBarNode = null!;
        summaryBar = null!;
        scrollingContent = null!;
        tableHeader = null!;
        prevButton = null!;
        nextButton = null!;
        encounterLabelNode = null!;
        orderLockButton = null!;

        base.OnFinalize(addon);
    }
}
