using System;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using NativeMeters.Configuration.Persistence;
using NativeMeters.Localization;
using NativeMeters.Models;

namespace NativeMeters.Nodes.Configuration.General;

internal sealed class GeneralConfigurationNode : IndentedListNode
{
    private NodeBase[] externalControls = [];

    public static GeneralConfigurationNode Build(Action<string?> changeLanguage)
    {
        var config = System.Config.General;
        var builder = new NodeBuilder<GeneralConfigurationNode>();
        var list = builder.Build();
        list.ItemSpacing = 2;
        list.AddTab(1);

        builder.Checkbox(Loc.Get("GeneralEnabled"), config.IsEnabled, enabled =>
            {
                config.IsEnabled = enabled;
                ConfigRepository.Save(System.Config);
                System.OverlayManager.Setup();
                System.PartyListMeterManager?.UpdateSettings();
            })
            .AddNode(LanguageDropdown.Create(changeLanguage))
            .Spacer(10);

        Toggle("GeneralReplaceYou", config.ReplaceYou, value => config.ReplaceYou = value);
        var privacy = Toggle("GeneralPrivacy", config.PrivacyMode, value => config.PrivacyMode = value);
        privacy.TextTooltip = Loc.Get("GeneralPrivacyHelp");

        builder.Spacer(10)
            .Checkbox(Loc.Get("GeneralBreakdownParser"), config.EnableInternalParserForBreakdown,
                SetBreakdownParser, out var breakdownParser);
        Toggle("GeneralHistoryEnabled", config.EnableEncounterHistory, value => config.EnableEncounterHistory = value);

        list.AddTab(1);
        Toggle("GeneralSwitchLive", config.AutoSwitchToLiveEncounter, value => config.AutoSwitchToLiveEncounter = value);
        var historySize = ConfigurationRowNode.Create(Loc.Get("GeneralHistorySize"), 180);
        historySize.InputInt(config.MaxEncounterHistory, 1, 50, value =>
        {
            config.MaxEncounterHistory = value;
            ConfigRepository.Save(System.Config);
        });
        builder.AddNode(historySize.Build());
        list.SubtractTab(1);

        var actSpacing = new ResNode { Height = 10 };
        builder.AddNode(actSpacing);
        var clearAct = Toggle("GeneralClearAct", config.ClearActWithMeter, value => config.ClearActWithMeter = value);
        var endAct = Toggle("GeneralEndAct", config.ForceEndEncounter, value => config.ForceEndEncounter = value);
        endAct.TextTooltip = Loc.Get("GeneralEndActHelp");

        builder.Spacer(10).HorizontalList(row =>
        {
            row.Build().ItemSpacing = 8;
            row.TextButton(Loc.Get("GeneralEndEncounter"), () => System.ActiveMeterService.EndEncounter(), out var end)
                .TextButton(Loc.Get("GeneralClearMeter"), () => System.ActiveMeterService.ClearMeter(), out var clear);
            end.Width = clear.Width = 120;
        }, layout => layout.Height = ConfigurationLayout.ControlHeight);

        list.externalControls = [breakdownParser, actSpacing, clearAct, endAct];
        list.UpdateParserVisibility();
        return list;

        CheckboxNode Toggle(string key, bool current, Action<bool> set)
        {
            builder.Checkbox(Loc.Get(key), current, value =>
            {
                set(value);
                ConfigRepository.Save(System.Config);
            }, out var checkbox);
            return checkbox;
        }

        void SetBreakdownParser(bool enabled)
        {
            config.EnableInternalParserForBreakdown = enabled;
            ConfigRepository.Save(System.Config);

            if (enabled)
            {
                if (System.InternalMeterService.IsDisposed)
                {
                    System.InternalMeterService = new Services.Internal.InternalMeterService();
                    System.AddonDetailedBreakdownWindow.ReSubscribeToEvents();
                }

                System.InternalMeterService.Enable();
            }
            else if (System.Config.ConnectionSettings.SelectedConnectionType != ConnectionType.Internal)
            {
                System.InternalMeterService.Dispose();
            }
        }
    }

    public void UpdateParserVisibility()
    {
        var external = System.Config.ConnectionSettings.SelectedConnectionType != ConnectionType.Internal;
        foreach (var control in externalControls)
            control.IsVisible = external;
        UpdateLayout();
    }
}
