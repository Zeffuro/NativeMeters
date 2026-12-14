using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.Core.Layout;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using NativeMeters.Configuration;
using NativeMeters.Configuration.Persistence;
using NativeMeters.Localization;

namespace NativeMeters.Nodes.Configuration.Meter;

public class MeterManagementNode : ResNode, ILayoutFiller, INavigationChildren, INavigationUpdatable
{
    internal const byte EditorNavigationIndex = 32;
    private const float MinimumListWidth = 180.0f;
    private const float MaximumListWidth = 240.0f;
    private const float SeparatorWidth = 4.0f;
    private const float LayoutSpacing = 4.0f;

    private readonly VerticalListNode selectionColumn;
    private readonly ListNode<MeterSettings, MeterListItemNode> selectionListNode;
    private readonly TextButtonNode addButtonNode;
    private readonly TextButtonNode removeButtonNode;
    private readonly VerticalLineNode separatorNode;
    private readonly MeterConfigurationNode configNode;
    private readonly MeterImportConfirmationAddon importConfirmation;

    private MeterSettings? selectedMeter;

    public LayoutFill LayoutFill { get; set; } = LayoutFill.Vertical;
    public IEnumerable<NodeBase> NavigationChildren => [selectionColumn, configNode];

    internal ScrollingNode<VerticalListNode>? EditorScroll => selectedMeter == null ? null : configNode.EditorScroll;

    IEnumerable<INavigationTarget> INavigationChildren.GetNavigationTargets(NavigationEdge edge)
        => ((INavigationChildren)selectionColumn).GetNavigationTargets(edge);

    void INavigationUpdatable.UpdateNavigation() => ApplyNavigation();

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
        selectionColumn.AttachNode(this);

        separatorNode = new VerticalLineNode { Width = SeparatorWidth };
        separatorNode.AttachNode(this);
        configNode = new MeterConfigurationNode(importConfirmation, UpdateMeterLabel);
        configNode.AttachNode(this);

        ApplyNavigation();
    }

    public void UpdateLayout()
        => OnSizeChanged();

    protected override void OnSizeChanged()
    {
        base.OnSizeChanged();

        var maxListWidth = Math.Max(0.0f, Width - SeparatorWidth - LayoutSpacing * 2.0f);
        var listWidth = Math.Min(MaximumListWidth, Math.Max(MinimumListWidth, Width * 0.35f));
        listWidth = Math.Min(listWidth, maxListWidth);

        selectionColumn.Size = new Vector2(listWidth, Height);
        selectionColumn.UpdateLayout();

        separatorNode.X = listWidth + LayoutSpacing;
        separatorNode.Height = Height;

        var configX = listWidth + SeparatorWidth + LayoutSpacing * 2.0f;
        configNode.X = configX;
        configNode.Size = new Vector2(Math.Max(0.0f, Width - configX), Height);

        SyncSelection();
        ApplyNavigation();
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
