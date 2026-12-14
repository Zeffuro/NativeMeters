using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using NativeMeters.Configuration;
using NativeMeters.Configuration.Persistence;
using NativeMeters.Localization;

namespace NativeMeters.Nodes.Configuration.Meter;

public class MeterManagementNode : HorizontalListNode
{
    internal const byte EditorNavigationIndex = 32;
    private const float MinimumListWidth = 180.0f;
    private const float MaximumListWidth = 240.0f;
    private const float SeparatorWidth = 4.0f;

    private readonly VerticalListNode selectionColumn;
    private readonly ListNode<MeterSettings, MeterListItemNode> selectionListNode;
    private readonly TextButtonNode addButtonNode;
    private readonly TextButtonNode removeButtonNode;
    private readonly MeterConfigurationNode configNode;
    private readonly MeterImportConfirmationAddon importConfirmation;

    private MeterSettings? selectedMeter;

    internal ScrollingNode<VerticalListNode>? EditorScroll => selectedMeter == null ? null : configNode.EditorScroll;

    protected override IEnumerable<INavigationTarget> GetNavigationTargets(NavigationEdge edge)
        => ((INavigationChildren)selectionColumn).GetNavigationTargets(edge);

    protected override void OnNavigationUpdate() => ApplyNavigation();

    public int TabBarNavIndex
    {
        get;
        set
        {
            field = value;
            ApplyNavigation();
        }
    } = 4;

    internal MeterManagementNode(AddMeterDialogAddon addMeterDialog, MeterImportConfirmationAddon importConfirmation)
    {
        this.importConfirmation = importConfirmation;
        addMeterDialog.OnMeterCreated = AddMeter;

        var builder = new NodeBuilder<VerticalListNode>();
        builder
            .TextButton(Loc.Get("CommonAdd"), addMeterDialog.Open, out addButtonNode)
            .TextButton(Loc.Get("CommonRemove"), OnRemoveSelectedMeter, out removeButtonNode,
                button => button.IsEnabled = false)
            .Separator()
            .List(GetSortedMeters(), SelectMeter, out selectionListNode, list =>
            {
                list.ItemSpacing = 2.0f;
                list.PlaceholderString = Loc.Get("MeterNoneFound");
            });
        selectionColumn = builder.Build();
        selectionColumn.ItemSpacing = 6.0f;
        selectionColumn.LayoutFill = LayoutFill.Disabled;

        configNode = new MeterConfigurationNode(importConfirmation, UpdateMeterLabel);
        LayoutFill = LayoutFill.Vertical;
        FitHeight = true;
        ItemSpacing = 4.0f;
        AddNode([selectionColumn, new VerticalLineNode { Width = SeparatorWidth }, configNode]);
    }

    public override void UpdateLayout()
    {
        using var visibility = new LayoutVisibilityScope(this);
        var available = Math.Max(0, Width - SeparatorWidth - 2 * ItemSpacing);
        var listWidth = Math.Clamp(Width * 0.35f, MinimumListWidth, MaximumListWidth);
        ConfigurationLayout.SetWidth(selectionColumn, Math.Min(listWidth, available));

        base.UpdateLayout();
        SyncSelection();
    }

    private static List<MeterSettings> GetSortedMeters()
    {
        var meters = System.Config.Meters.ToList();
        meters.Sort(MeterListItemNode.Compare);
        return meters;
    }

    private void SelectMeter(MeterSettings? meter)
    {
        if (!ReferenceEquals(selectedMeter, meter))
        {
            importConfirmation.Cancel();
            System.TextFlagsPickerAddon?.Close();
        }

        selectedMeter = meter;
        removeButtonNode.IsEnabled = meter is not null;
        configNode.SelectEntry(meter);

        SyncSelection();
        ApplyNavigation();
    }

    private void SyncSelection()
    {
        var selection = selectionListNode.SelectedOptions;
        if (ReferenceEquals(selection.FirstOrDefault(), selectedMeter)) return;

        selection.Clear();
        if (selectedMeter is not null) selection.Add(selectedMeter);
        selectionListNode.Update();
    }

    private void AddMeter(MeterSettings newMeter)
    {
        if (string.IsNullOrWhiteSpace(newMeter.Name))
        {
            newMeter.Name = Loc.Format("MeterNew", System.Config.Meters.Count + 1);
        }

        newMeter.IsLocked = false;
        ClampMeterToScreen(newMeter);

        System.Config.Meters.Add(newMeter);
        ConfigRepository.Save(System.Config);

        selectionListNode.Options = GetSortedMeters();
        SelectMeter(newMeter);

        System.OverlayManager.Setup();
    }

    private void OnRemoveSelectedMeter()
    {
        if (selectedMeter is null) return;

        var options = selectionListNode.Options;
        var index = options.IndexOf(selectedMeter);
        var neighbor = options.ElementAtOrDefault(index + 1) ?? options.ElementAtOrDefault(index - 1);
        var scroll = selectionListNode.ScrollBarNode.ScrollPosition;

        System.Config.Meters.Remove(selectedMeter);
        ConfigRepository.Save(System.Config);

        var meters = GetSortedMeters();
        selectionListNode.Options = meters;
        var nextIndex = neighbor is null ? 0 : Math.Max(0, meters.IndexOf(neighbor));
        SelectMeter(meters.ElementAtOrDefault(nextIndex));
        RestoreListScroll(scroll, nextIndex);
        System.OverlayManager.Setup();
    }

    private void RestoreListScroll(float position, int index)
    {
        var visible = selectionListNode.OptionNodes.Count;
        var options = selectionListNode.Options;
        if (visible == 0 || options.Count <= visible) return;

        var stride = MeterListItemNode.ItemHeight + selectionListNode.ItemSpacing;
        var first = Math.Clamp((int)(position / stride), Math.Max(0, index - visible + 1),
            Math.Min(index, options.Count - visible));
        if (first == 0) return;

        var scrollBar = selectionListNode.ScrollBarNode;
        scrollBar.ScrollPosition = first * stride;
        if (!ReferenceEquals(selectionListNode.OptionNodes[0].ItemData, options[first]))
        {
            scrollBar.OnScrollChanged?.Invoke((int)scrollBar.ScrollPosition);
        }
    }

    private void UpdateMeterLabel(MeterSettings meter)
    {
        foreach (var node in selectionListNode.OptionNodes)
        {
            if (!ReferenceEquals(node.ItemData, meter)) continue;

            node.Refresh();
        }
    }

    private void ApplyNavigation()
    {
        var editor = (byte)(selectedMeter is null ? 0 : EditorNavigationIndex);
        addButtonNode.NavIndex = 7;
        addButtonNode.NavUp = (byte)TabBarNavIndex;
        addButtonNode.NavRight = editor;
        removeButtonNode.NavIndex = 8;
        removeButtonNode.NavUp = addButtonNode.NavIndex;
        removeButtonNode.NavRight = editor;

        INavigationTarget previous = addButtonNode;
        if (selectedMeter is not null)
        {
            addButtonNode.NavDown = removeButtonNode.NavIndex;
            previous = removeButtonNode;
        }

        var index = 0;
        foreach (var row in ((INavigationChildren)selectionListNode).GetNavigationTargets(NavigationEdge.Left))
        {
            if (index >= selectionListNode.Options.Count)
            {
                row.NavIndex = 0;
                continue;
            }

            row.NavIndex = (byte)(9 + index++);
            row.NavUp = previous.NavIndex;
            row.NavRight = editor;
            previous.NavDown = row.NavIndex;
            previous = row;
        }
        previous.NavDown = (byte)TabBarNavIndex;
    }

    private static unsafe void ClampMeterToScreen(MeterSettings meter)
    {
        var screenSize = (Vector2)AtkStage.Instance()->ScreenSize;
        var scale = Math.Max(0.1f, meter.Scale / 100.0f);
        var scaledSize = meter.Size * scale;

        var maxX = Math.Max(0.0f, screenSize.X - scaledSize.X);
        var maxY = Math.Max(0.0f, screenSize.Y - scaledSize.Y);

        meter.Position = new Vector2(
            Math.Clamp(meter.Position.X, 0.0f, maxX),
            Math.Clamp(meter.Position.Y, 0.0f, maxY));
    }
}
