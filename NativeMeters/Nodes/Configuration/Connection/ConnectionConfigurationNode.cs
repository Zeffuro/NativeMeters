using System;
using System.Diagnostics;
using System.Numerics;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using NativeMeters.Configuration;
using NativeMeters.Configuration.Persistence;
using NativeMeters.Localization;
using NativeMeters.Models;
using NativeMeters.Services;

namespace NativeMeters.Nodes.Configuration.Connection;

internal sealed class ConnectionConfigurationNode : IndentedListNode
{
    private const float LabelWidth = 190;
    private const float InlineControlWidth = 400 - LabelWidth - 8;
    private const float InlineSpacing = 4;

    private readonly LabelTextNode statusNode = new()
    {
        Size = new Vector2(LabelWidth, ConfigurationLayout.ControlHeight),
        TextFlags = TextFlags.Ellipsis,
        String = StatusLabel(System.ActiveMeterService?.IsConnected == true),
    };
    private bool? lastConnectionState;
    private long lastStatusCheck;

    public static ConnectionConfigurationNode Build(Action onConnectionTypeChanged)
    {
        var config = System.Config.ConnectionSettings;
        var builder = new NodeBuilder<ConnectionConfigurationNode>();
        var list = builder.Build();
        list.ItemSpacing = 2;
        builder.CategoryLabel(Loc.Get("ConnectionSettings"), out var heading);
        heading.Height = 18;
        list.AddTab(1);

        var status = ConfigurationRowNode.Create(list.statusNode, 180);
        status.TextButton(Loc.Get("ConnectionReconnect"), OnReconnectClicked, button => button.NavUp = 2);

        var url = ConfigurationRowNode.Create(Loc.Get("ConnectionUrl"), InlineControlWidth, LabelWidth,
            ConfigurationLayout.TextInputHeight);
        url.InputText(static _ => { }, out var input, config.WebSocketUrl,
                node => node.OnInputComplete = text => SaveUrl(text.ToString()))
            .Spacer(InlineSpacing)
            .CircleButton(CircleButtonIcon.Undo, () =>
            {
                input.SetValueSilent(ConnectionSettings.DefaultWebSocketUrl);
                SaveUrl(ConnectionSettings.DefaultWebSocketUrl);
            }, out var reset, button =>
            {
                button.Size = new Vector2(ConfigurationLayout.ControlHeight);
                button.Y = (ConfigurationLayout.TextInputHeight - ConfigurationLayout.ControlHeight) / 2;
                button.TextTooltip = Loc.Get("ConnectionResetUrl");
            });
        var urlRow = url.Build();

        CircleButtonNode warning = null!;
        var type = ConfigurationRowNode.Create(Loc.Get("ConnectionTypeLabel"), InlineControlWidth, LabelWidth);
        var typeRow = type.Build();
        type.Combo([.. Enum.GetValues<ConnectionType>()], config.SelectedConnectionType, SelectType,
                value => Loc.EnumLabel(value), node => node.LayoutFill = LayoutFill.Disabled)
            .Spacer(InlineSpacing)
            .CircleButton(CircleButtonIcon.Exclamation, static () => { }, out warning, button =>
            {
                button.Size = new Vector2(ConfigurationLayout.ControlHeight);
                button.TextTooltip = Loc.Get("ConnectionParserWarning");
            });

        UpdateVisibility(config.SelectedConnectionType);
        builder.AddNode(status.Build()).AddNode(typeRow).AddNode(urlRow);
        Service.Framework.Update += list.OnFrameworkUpdate;
        return list;

        void SelectType(ConnectionType selected)
        {
            ConnectionSelection.Apply(selected);
            ConfigRepository.Save(System.Config);

            UpdateVisibility(selected);
            list.UpdateLayout();
            onConnectionTypeChanged();
        }

        void UpdateVisibility(ConnectionType selected)
        {
            warning.IsVisible = selected == ConnectionType.Internal;
            typeRow.UpdateLayout();
            urlRow.IsVisible = input.IsVisible = reset.IsVisible = selected == ConnectionType.WebSocket;
        }

        void SaveUrl(string value)
        {
            config.WebSocketUrl = value;
            OnReconnectClicked();
            ConfigRepository.Save(System.Config);
        }
    }

    private static void OnReconnectClicked()
    {
        if (System.Config.ConnectionSettings.SelectedConnectionType == ConnectionType.Internal)
        {
            System.InternalMeterService.Dispose();
            System.InternalMeterService = new Services.Internal.InternalMeterService();
            System.AddonDetailedBreakdownWindow.ReSubscribeToEvents();
            System.InternalMeterService.Enable();
            System.OverlayManager.UpdateActiveService();
        }
        else
        {
            System.MeterService.Reconnect();
        }
    }

    private void OnFrameworkUpdate(IFramework framework)
    {
        if (System.ActiveMeterService is null)
            return;

        var timestamp = Stopwatch.GetTimestamp();
        if (lastConnectionState.HasValue && Stopwatch.GetElapsedTime(lastStatusCheck, timestamp).TotalMilliseconds < 250)
            return;

        lastStatusCheck = timestamp;
        bool isConnected = System.ActiveMeterService.IsConnected;
        if (lastConnectionState == isConnected)
            return;

        lastConnectionState = isConnected;

        statusNode.String = StatusLabel(isConnected);
    }

    private static string StatusLabel(bool connected)
        => connected ? Loc.Get("ConnectionConnected") + " ✓" : Loc.Get("ConnectionDisconnected") + " ×";

    protected override void Dispose(bool isNativeDestructor)
    {
        if (Service.Framework is not null)
        {
            Service.Framework.Update -= OnFrameworkUpdate;
        }

        base.Dispose(isNativeDestructor);
    }
}
