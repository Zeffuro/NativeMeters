using System;
using System.Collections.Generic;
using System.Linq;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Layout;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Nodes.Layout;
using NativeMeters.Configuration;
using NativeMeters.Configuration.Persistence;
using NativeMeters.Nodes.Configuration.Meter.Panels;
using NativeMeters.Localization;

namespace NativeMeters.Nodes.Configuration.Meter;

public sealed class ComponentSettingsNode : CollapsingHeaderNode
{
    public override IEnumerable<NodeBase> NavigationChildren
        => IsCollapsed
            ? base.NavigationChildren.Take(1)
            : base.NavigationChildren.Where(LayoutVisibilityScope.IsShown);

    private const float HeaderHeight = 28.0f;
    private const float ChildIndent = 8.0f;

    private ComponentSettings? settings;

    private readonly ComponentBasicsPanel basicsPanel;
    private ComponentTypographyPanel? typographyPanel;
    private ComponentVisualsPanel? visualsPanel;
    private readonly HorizontalListNode buttonRow;

    private bool isLoadingComponent;
    private bool isCreatingPanels;
    private bool isInitialized;
    private float? lastLayoutWidth;

    public Action? OnChanged { get; set; }
    public Action? OnDeleted { get; set; }
    public Action? OnLayoutChanged { get; set; }
    public Action<ComponentSettings>? OnDuplicate { get; set; }

    public ComponentSettings? RowComponent
    {
        get => settings;
        set
        {
            settings = value;
            String = settings == null ? string.Empty : $"{settings.Type.GetDisplayName()} - {settings.Name}";

            isLoadingComponent = true;

            try
            {
                basicsPanel.LoadSettings(settings);
                if (settings != null)
                {
                    typographyPanel?.LoadSettings(settings);
                    visualsPanel?.LoadSettings(settings);
                }
            }
            finally
            {
                isLoadingComponent = false;
            }

            RefreshComponentLayout();
        }
    }

    public ComponentSettingsNode()
    {
        ItemSpacing = 0.0f;
        FirstItemSpacing = 6.0f;
        StretchWidth = false;

        basicsPanel = ComponentBasicsPanel.Build(NotifyChanged, name =>
        {
            if (settings != null) String = $"{settings.Type.GetDisplayName()} - {name}";
        });

        var actions = new NodeBuilder<HorizontalListNode>();
        buttonRow = actions.Build();
        buttonRow.Height = ConfigurationLayout.ControlHeight;
        buttonRow.ItemSpacing = 4;
        actions.TextButton(Loc.Get("CommonDuplicate"), () =>
            {
                if (settings != null) OnDuplicate?.Invoke(settings);
            })
            .TextButton(Loc.Get("CommonDelete"), () => OnDeleted?.Invoke());

        AddNode([basicsPanel, buttonRow]);
        isInitialized = true;
        UpdateLayout();
    }

    protected override void AddNodeInternal(NodeBase node)
    {
        if (node is ILayoutFiller filler) filler.LayoutFill = LayoutFill.Disabled;
        ApplyChildLayout(node);
        base.AddNodeInternal(node);
    }

    protected override void OnSizeChanged()
    {
        if (lastLayoutWidth == Width) return;
        lastLayoutWidth = Width;
        using var visibility = new LayoutVisibilityScope(this);
        foreach (var node in Nodes) ApplyChildLayout(node);
        base.OnSizeChanged();
    }

    public override void UpdateLayout()
    {
        if (!isInitialized || isCreatingPanels || isLoadingComponent) return;

        EnsureOptionalPanels();
        using var visibility = new LayoutVisibilityScope(this);
        foreach (var node in Nodes)
        {
            node.IsVisible = !IsCollapsed && settings != null && ShouldShowNode(node);
            if (node.IsVisible && node is ILayoutListNode panel) panel.UpdateLayout();
        }

        base.UpdateLayout();
    }

    protected override void OnUpdateLayout() { }

    protected override void OnUpdateSizes()
    {
        var yPosition = HeaderHeight;
        if (!IsCollapsed && settings != null)
        {
            yPosition += FirstItemSpacing;
            foreach (var node in Nodes)
            {
                if (!node.IsVisible) continue;
                node.Y = yPosition;
                yPosition += node.Height + ItemSpacing;
            }
        }

        Height = yPosition;
    }

    private void NotifyChanged()
    {
        if (settings == null || isLoadingComponent || isCreatingPanels) return;

        ConfigRepository.Save(System.Config);
        OnChanged?.Invoke();
    }

    private void RefreshComponentLayout()
    {
        if (!isInitialized || isLoadingComponent || isCreatingPanels) return;

        UpdateLayout();
        OnLayoutChanged?.Invoke();
    }

    private void ApplyChildLayout(NodeBase node)
    {
        node.X = ChildIndent;
        ConfigurationLayout.SetWidth(node, Math.Max(0.0f, Width - ChildIndent));
    }

    private bool ShouldShowNode(NodeBase node)
    {
        if (node == basicsPanel || node == buttonRow)
        {
            return true;
        }

        return node switch
        {
            _ when node == typographyPanel => settings?.Type == MeterComponentType.Text,
            _ when node == visualsPanel => settings?.Type is MeterComponentType.Text or MeterComponentType.ProgressBar or MeterComponentType.Background,
            _ => node.IsVisible
        };
    }

    private void EnsureOptionalPanels()
    {
        if (settings == null || IsCollapsed) return;
        var needsTypography = settings.Type == MeterComponentType.Text;
        var needsVisuals = settings.Type is MeterComponentType.Text or MeterComponentType.ProgressBar or MeterComponentType.Background;
        if ((!needsTypography || typographyPanel != null) && (!needsVisuals || visualsPanel != null)) return;

        isCreatingPanels = true;
        isLoadingComponent = true;
        try
        {
            if (needsTypography && typographyPanel == null)
            {
                typographyPanel = ComponentTypographyPanel.Build(NotifyChanged);
                typographyPanel.LoadSettings(settings);
                AddNode(typographyPanel);
            }

            if (needsVisuals && visualsPanel == null)
            {
                visualsPanel = ComponentVisualsPanel.Build(NotifyChanged, RefreshComponentLayout);
                visualsPanel.LoadSettings(settings);
                AddNode(visualsPanel);
            }

            NodeList.Sort((left, right) => ChildOrder(left).CompareTo(ChildOrder(right)));
        }
        finally
        {
            isLoadingComponent = false;
            isCreatingPanels = false;
        }
    }

    private int ChildOrder(NodeBase node) => node == basicsPanel ? 0 : node == typographyPanel ? 1 : node == visualsPanel ? 2 : 3;
}
