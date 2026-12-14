using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.UI;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using NativeMeters.Configuration;
using NativeMeters.Configuration.ImportExport;
using NativeMeters.Configuration.Persistence;
using NativeMeters.Configuration.Presets;
using NativeMeters.Extensions;
using NativeMeters.Nodes.Configuration.Meter.Sections;
using NativeMeters.Services;
using NativeMeters.Localization;

namespace NativeMeters.Nodes.Configuration.Meter;

public sealed class MeterDefinitionConfigurationNode : ResNode
{
    private sealed class EditorLayout : VerticalListNode
    {
        private bool overflow;

        protected override void AssignNavigationIndices(ref int currentIndex)
        {
            currentIndex = MeterManagementNode.EditorNavigationIndex;
            base.AssignNavigationIndices(ref currentIndex);
            overflow = currentIndex > ConfigurationNavigation.FirstPopupIndex;
        }

        protected override void OnNavigationUpdate()
        {
            base.OnNavigationUpdate();
            if (Nodes.Count < 2) return;

            const int sidebar = ConfigurationPageNode.FirstIndex;
            if (overflow)
            {
                var body = (ScrollingNode<VerticalListNode>)Nodes[1];
                body.ScrollBarNode.NavIndex = 0;
                ConfigurationNavigation.Apply([Nodes[0], body.ContentNode], MeterManagementNode.EditorNavigationIndex,
                    sidebar, sidebar, sidebar, sidebar, ConfigurationNavigation.FirstPopupIndex);
                return;
            }

            var group = (INavigationChildren)this;
            foreach (var target in group.GetNavigationTargets(NavigationEdge.Left)) target.NavLeft = sidebar;
            foreach (var target in group.GetNavigationTargets(NavigationEdge.Top)) target.NavUp = sidebar;
        }
    }

    private const float ScrollbarContentGutter = 14.0f;
    private MeterSettings settings = new();
    private bool isRefreshing;

    private readonly VerticalListNode containerLayout;
    private readonly HorizontalListNode headerContainer;
    private readonly HorizontalListNode buttonsList;
    private readonly ScrollingNode<VerticalListNode> scrollingArea;
    private readonly MeterImportConfirmationAddon importConfirmation;
    private readonly Action<MeterSettings>? onLabelChanged;

    private readonly List<MeterConfigSection> sections = [];
    private readonly Dictionary<MeterConfigSection, bool> sectionExpandedStates = [];

    internal ScrollingNode<VerticalListNode> EditorScroll => scrollingArea;

    internal MeterDefinitionConfigurationNode(MeterImportConfirmationAddon importConfirmation,
        Action<MeterSettings>? onLabelChanged = null)
    {
        this.importConfirmation = importConfirmation;
        this.onLabelChanged = onLabelChanged;
        var builder = new NodeBuilder<EditorLayout>();
        containerLayout = builder.Build();
        containerLayout.ItemSpacing = 4;
        containerLayout.AttachNode(this);

        var header = new NodeBuilder<HorizontalListNode>();
        headerContainer = header.Build();
        headerContainer.Height = 32;
        headerContainer.LayoutFill = LayoutFill.Disabled;
        header.Spacer(5).Text(Loc.Get("MeterHeading"), out var title, text =>
        {
            text.FontSize = 18;
            text.LineSpacing = 24;
            text.AlignmentType = AlignmentType.Left;
            text.TextFlags = TextFlags.Ellipsis;
            text.TextColor = ColorHelper.GetColor(50);
            text.LayoutFill = LayoutFill.Horizontal;
        });
        title.Height = headerContainer.Height;

        var buttons = new NodeBuilder<HorizontalListNode>();
        buttonsList = buttons.Build();
        buttonsList.LayoutFill = LayoutFill.Disabled;
        buttonsList.Size = new Vector2(200, ConfigurationLayout.ControlHeight);
        buttonsList.Y = (headerContainer.Height - buttonsList.Height) / 2;
        buttonsList.ItemSpacing = 2;

        var icons = Path.Combine(Service.PluginInterface.AssemblyLocation.Directory!.FullName, @"Assets\Icons");
        buttons.ImGuiButton(Path.Combine(icons, "upload.png"), () => ConfigPorter.TryExportMeterToClipboard(settings),
            button =>
            {
                button.Size = new Vector2(ConfigurationLayout.ControlHeight);
                button.TextTooltip = Loc.Get("MeterExportTooltip");
            })
            .ImGuiButton(Path.Combine(icons, "download.png"), HandleImport, button =>
            {
                button.Size = new Vector2(ConfigurationLayout.ControlHeight);
                button.TextTooltip = Loc.Get("MeterImportTooltip");
            })
            .Combo(MeterPresets.GetPresetNames(), HandlePresetSelection, name => name);
        header.AddNode(buttonsList).Spacer(10);

        sections.Add(new MeterGeneralSection(() => settings, onLabelChanged)
        {
            String = Loc.Get("MeterGeneralSettings"),
        });
        sections.Add(new MeterDisplaySection(() => settings, HandleLayoutChange, onLabelChanged)
        {
            String = Loc.Get("MeterDisplaySettings"),
        });
        sections.Add(new MeterComponentsSection(() => settings, HandleLayoutChange, ComponentTarget.Header)
        {
            String = Loc.Get("MeterHeaderComponents"),
        });
        sections.Add(new MeterComponentsSection(() => settings, HandleLayoutChange, ComponentTarget.Row)
        {
            String = Loc.Get("MeterRowComponents"),
        });
        sections.Add(new MeterComponentsSection(() => settings, HandleLayoutChange, ComponentTarget.Footer)
        {
            String = Loc.Get("MeterFooterComponents"),
        });

        sections[0].Uncollapse(false);
        sections[1].Uncollapse(false);

        builder.AddNode(headerContainer)
            .Scrolling(content =>
            {
                content.Build().ItemSpacing = 6;
                content.AddNode(sections);
            }, out scrollingArea, area =>
            {
                area.LayoutFill = LayoutFill.Vertical;
                area.ContentNode.StretchWidth = false;
                area.ScrollSpeed = 36;
            });

        foreach (var section in sections)
        {
            sectionExpandedStates[section] = !section.IsCollapsed;

            section.OnCollapseToggled = _ =>
            {
                var isExpanded = !section.IsCollapsed;
                if (sectionExpandedStates.TryGetValue(section, out var previousExpandedState)
                    && previousExpandedState == isExpanded)
                {
                    return;
                }

                sectionExpandedStates[section] = isExpanded;

                if (section is { IsCollapsed: false, IsInitialized: false })
                {
                    section.Refresh();
                    if (section is not MeterComponentsSection) HandleLayoutChange();
                }
                else
                {
                    HandleLayoutChange();
                }
            };
        }
    }

    protected override void OnSizeChanged()
    {
        base.OnSizeChanged();

        ConfigurationLayout.SetWidth(buttonsList, Math.Max(200, Width * 0.6f));
        ConfigurationLayout.SetSize(containerLayout, Size);
        headerContainer.UpdateLayout();

        HandleLayoutChange();
    }

    public void SetMeter(MeterSettings meterSettings)
    {
        if (ReferenceEquals(settings, meterSettings)) return;
        settings = meterSettings;

        RefreshSections(reset: false);
    }

    private void RefreshSections(bool reset)
    {
        isRefreshing = true;
        try
        {
            foreach (var section in sections)
            {
                if (reset) section.IsInitialized = false;
                section.Refresh();
            }
        }
        finally
        {
            isRefreshing = false;
        }
        HandleLayoutChange();
    }

    private void HandleLayoutChange()
    {
        if (isRefreshing) return;

        using var layoutVisibility = new LayoutVisibilityScope(scrollingArea.ContentNode);
        var oldScrollPosition = scrollingArea.ScrollBarNode.ScrollPosition;
        var contentWidth = Math.Max(0.0f, scrollingArea.Width - ScrollbarContentGutter);

        ConfigurationLayout.SetWidth(scrollingArea.ContentNode, contentWidth);

        foreach (var section in sections)
        {
            ConfigurationLayout.SetWidth(section, contentWidth);
            section.UpdateLayout();
        }

        scrollingArea.ContentNode.UpdateLayout();
        scrollingArea.ScrollBarNode.UpdateScrollParams();
        scrollingArea.ScrollBarNode.ScrollPosition = Math.Clamp(oldScrollPosition, 0, scrollingArea.ScrollBarNode.ScrollMaxPosition);
    }

    private void HandlePresetSelection(string presetName)
    {
        System.OverlayManager.CancelPlacement(settings);
        MeterPresets.ApplyPreset(presetName, settings);

        ConfigRepository.Save(System.Config);
        System.OverlayManager.Setup();
        RefreshSections(reset: true);
        onLabelChanged?.Invoke(settings);
    }

    private void HandleImport()
    {
        var target = settings;
        var config = System.Config;
        if (importConfirmation.IsBusy || !config.Meters.Contains(target)) return;

        var imported = ConfigPorter.ReadMeterFromClipboard();
        if (imported == null) return;

        importConfirmation.Request(target.Name, () =>
        {
            if (!ReferenceEquals(config, System.Config) || !ReferenceEquals(target, settings) || !config.Meters.Contains(target)) return;

            System.OverlayManager.CancelPlacement(target);
            MeterPresets.ApplySettings(imported, target);
            ConfigRepository.Save(config);
            System.OverlayManager.Setup();
            RefreshSections(reset: true);
            onLabelChanged?.Invoke(target);
            Service.NotificationManager.Success(Loc.Get("NotifyMeterImported"));
        });
    }
}
