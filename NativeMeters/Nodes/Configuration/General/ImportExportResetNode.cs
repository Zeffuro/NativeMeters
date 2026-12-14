using System;
using System.IO;
using System.Numerics;
using Dalamud.Game.ClientState.Keys;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.UI;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using NativeMeters.Localization;
using NativeMeters.Configuration.ImportExport;
using NativeMeters.Services;

namespace NativeMeters.Nodes.Configuration.General;

public sealed class ImportExportResetNode : HorizontalListNode
{
    private int tabIndex;

    public static ImportExportResetNode Build(int tabIndex, string heading, Action? localReset = null)
    {
        var builder = new NodeBuilder<ImportExportResetNode>();
        var bar = builder.Build();
        bar.tabIndex = tabIndex;
        bar.Height = 36;
        bar.ItemSpacing = 2;

        builder.CategoryLabel(heading, out var title, label =>
            {
                label.LayoutFill = LayoutFill.Horizontal;
                label.TextFlags = TextFlags.Ellipsis;
            })
            .AddNode(new HoldButtonNode
            {
                Size = new Vector2(100, 32),
                Y = 2,
                String = Loc.Get("GeneralReset"),
                TextNode = { TextColor = ColorHelper.GetColor(50) },
                TextTooltip = Loc.Get(localReset == null ? "GeneralResetHelp" : "PartyListResetHelp"),
                UnlockAfterClick = localReset != null,
                OnClick = localReset ?? ResetConfig,
            });

        if (localReset == null)
        {
            var icons = Path.Combine(Service.PluginInterface.AssemblyLocation.Directory!.FullName, @"Assets\Icons");
            builder.ImGuiButton(Path.Combine(icons, "upload.png"), ExportConfig, button =>
                {
                    button.Size = new Vector2(30);
                    button.Y = 3;
                    button.TextTooltip = Loc.Get("GeneralExport");
                })
                .ImGuiButton(Path.Combine(icons, "download.png"), ImportConfig, button =>
                {
                    button.Size = new Vector2(30);
                    button.Y = 3;
                    button.TextTooltip = Loc.Get("GeneralImport");
                });
        }

        builder.Spacer(3);
        title.Height = 18;
        title.Y = (bar.Height - title.Height) / 2;
        return bar;
    }

    protected override void OnNavigationUpdate()
    {
        var first = ConfigurationPageNode.FirstIndex;
        var count = ConfigurationNavigation.GetNavigationTargets(this).Count;
        ConfigurationNavigation.Apply(this, first, tabIndex, first + count);
        base.OnNavigationUpdate();
    }

    private static void ResetConfig()
    {
        ConfigPorter.TryResetConfig();
        System.OverlayManager.Setup();
        System.PartyListMeterManager?.UpdateSettings();
        System.AddonConfigurationWindow.Close();
    }

    private static void ImportConfig()
    {
        if (!Service.KeyState[VirtualKey.SHIFT]) return;

        ConfigPorter.TryImportConfigFromClipboard();
        System.AddonConfigurationWindow.Close();
        System.OverlayManager.Setup();
        System.PartyListMeterManager?.UpdateSettings();
    }

    private static void ExportConfig() => ConfigPorter.TryExportConfigToClipboard(System.Config);
}
