using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Utility;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using NativeMeters.Clients;
using NativeMeters.Configuration;
using NativeMeters.Localization;
using NativeMeters.Models;
using NativeMeters.Services;
using static NativeMeters.Nodes.Configuration.Setup.SetupControls;

namespace NativeMeters.Nodes.Configuration.Setup;

internal sealed class SetupConnectionNode : IndentedListNode, IConfigurationNavigationNode
{
    private const int StatusPollIntervalMs = 750;
    private const int ProbeTimeoutSeconds = 4;
    private IndentedListNode act = null!;
    private IndentedListNode iinact = null!;
    private IndentedListNode local = null!;
    private TextNode iinactInstall = null!;
    private TextNode status = null!;
    private HorizontalListNode statusRow = null!;
    private CheckboxNode bypassCheck = null!;
    private Action changed = null!;
    private CancellationTokenSource? probeCancellation;
    private Task<bool>? probe;
    private bool? probeResult;
    private bool bypass;
    private long lastStatusUpdate;

    public ConnectionType Source { get; private set; }
    public string WebSocketUrl { get; private set; } = ConnectionSettings.DefaultWebSocketUrl;
    public bool CanContinue { get; private set; }

    public static SetupConnectionNode Build(float width, ConnectionSettings settings, Action changed)
    {
        var builder = PageBuilder<SetupConnectionNode>(width, 1);
        var page = builder.Build();
        page.changed = changed;
        page.Source = Enum.IsDefined(settings.SelectedConnectionType)
            ? settings.SelectedConnectionType : ConnectionType.WebSocket;
        page.WebSocketUrl = settings.WebSocketUrl ?? ConnectionSettings.DefaultWebSocketUrl;

        var sectionWidth = width - Indent - Spacing;
        page.act = page.BuildAct(sectionWidth);
        page.iinact = page.BuildIinact(sectionWidth);
        var local = PageBuilder<IndentedListNode>(sectionWidth);
        local.Text(Loc.Get("SetupLocalIntro"), ConfigureText)
            .Text(Loc.Get("SetupLocalDifferences"), ConfigureText)
            .Text(Loc.Get("SetupLocalNoLogs"), ConfigureText);
        page.local = local.Build();

        builder.AddNode(page.BuildSources())
            .Spacer(5)
            .AddNode(page.act)
            .AddNode(page.iinact)
            .AddNode(page.local)
            .Spacer(5)
            .HorizontalList(row =>
            {
                row.Text(Loc.Get("SetupUnchecked"), out page.status, ConfigureText)
                    .Spacer(8)
                    .TextButton(Loc.Get("SetupCheckConnection"), page.CheckConnection, button => button.Width = 180);
                page.status.Width = 272;
            }, out page.statusRow, row => row.Height = ConfigurationLayout.ControlHeight)
            .Checkbox(Loc.Get("SetupContinueOffline"), false, value =>
            {
                page.bypass = value;
                page.RefreshStatus();
            }, out page.bypassCheck);
        page.UpdateSource();
        return page;
    }

    public override IEnumerable<NodeBase> NavigationChildren => Nodes.Where(node => node.IsVisible);

    public IEnumerable<ConfigurationNavigationTarget> GetNavigationTargets()
        => GetNavigationTargets(NavigationEdge.Left)
            .OfType<ComponentNode>()
            .Select(ConfigurationNavigationTarget.From);

    private RadioButtonGroupNode BuildSources()
    {
        (ConnectionType Type, string Label)[] sources =
        [
            (ConnectionType.WebSocket, "ACT"),
            (ConnectionType.IINACTIPC, "IINACT"),
            (ConnectionType.Internal, Loc.Get("SetupInternalParser")),
        ];
        var radios = new RadioButtonGroupNode { VerticalPadding = 6 };
        foreach (var (type, label) in sources)
            radios.AddButton(label, () => Select(type));
        radios.SelectedOption = sources.First(entry => entry.Type == Source).Label;
        return radios;
    }

    private IndentedListNode BuildAct(float width)
    {
        var url = ConfigurationRowNode.Create(Loc.Get("SetupWebSocket"), height: ConfigurationLayout.TextInputHeight);
        url.InputText(text => ChangeUrl(text.ToString()), WebSocketUrl,
            input => input.OnInputComplete = text => ChangeUrl(text.ToString()));

        var builder = PageBuilder<IndentedListNode>(width);
        builder.Text(Loc.Get("SetupActIntro"), ConfigureText)
            .Text(Loc.Get("SetupActServer"), ConfigureText)
            .Text(Loc.Get("SetupActStart"), ConfigureText)
            .AddNode(url.Build())
            .HorizontalList(row => row.TextButton(Loc.Get("SetupActGuide"),
                () => Util.OpenLink("https://overlayplugin.github.io/docs/setup/"), button => button.Width = 152),
                row => row.Height = ConfigurationLayout.ControlHeight);
        return builder.Build();
    }

    private IndentedListNode BuildIinact(float width)
    {
        var builder = PageBuilder<IndentedListNode>(width);
        builder.Text(Loc.Get("SetupIinactIntro"), ConfigureText)
            .Text(Loc.Get("SetupIinactChecking"), out iinactInstall, ConfigureText)
            .HorizontalList(row => row.TextButton(Loc.Get("SetupIinactInstall"),
                () => Util.OpenLink("https://www.iinact.com/installation/"), button => button.Width = 152),
                row => row.Height = ConfigurationLayout.ControlHeight);
        return builder.Build();
    }

    private void Select(ConnectionType type)
    {
        if (Source == type) return;
        Source = type;
        ResetCheck();
        UpdateSource();
        changed();
    }

    private void ChangeUrl(string text)
    {
        if (WebSocketUrl == text) return;
        WebSocketUrl = text;
        ResetCheck();
        RefreshStatus();
    }

    private void ResetCheck()
    {
        CancelProbe();
        probeResult = null;
        bypass = false;
        bypassCheck.SetValueSilent(false);
    }

    private void UpdateSource()
    {
        act.IsVisible = Source == ConnectionType.WebSocket;
        iinact.IsVisible = Source == ConnectionType.IINACTIPC;
        local.IsVisible = Source == ConnectionType.Internal;
        statusRow.IsVisible = bypassCheck.IsVisible = !local.IsVisible;
        UpdateLayout();
        RefreshStatus();
    }

    private void CheckConnection()
    {
        if (Source == ConnectionType.WebSocket && TryGetWebSocketUri(out var uri))
        {
            CancelProbe();
            probeResult = null;
            probeCancellation = new CancellationTokenSource(TimeSpan.FromSeconds(ProbeTimeoutSeconds));
            probe = CheckWebSocketAsync(uri, probeCancellation.Token);
        }
        RefreshStatus();
    }

    public void Tick()
    {
        if (probe is { IsCompleted: true })
        {
            probeResult = probe.IsCompletedSuccessfully && probe.Result;
            if (probe.Exception is { } exception) Service.Logger.Error(exception, "ACT connection check failed.");
            CancelProbe();
            RefreshStatus();
        }
        else if (Stopwatch.GetElapsedTime(lastStatusUpdate).TotalMilliseconds >= StatusPollIntervalMs)
        {
            RefreshStatus();
        }
    }

    private void RefreshStatus()
    {
        lastStatusUpdate = Stopwatch.GetTimestamp();
        var valid = Source != ConnectionType.WebSocket || TryGetWebSocketUri(out _);
        var ready = Source switch
        {
            ConnectionType.Internal => true,
            ConnectionType.IINACTIPC => IINACTIpcClient.IsListening(),
            _ => valid && (probeResult is true ||
                (System.Config.ConnectionSettings.SelectedConnectionType == ConnectionType.WebSocket &&
                 WebSocketUrl.Trim() == System.Config.ConnectionSettings.WebSocketUrl && System.MeterService.IsConnected)),
        };

        var label = Source switch
        {
            ConnectionType.IINACTIPC when ready => Loc.Get("SetupIinactReady"),
            ConnectionType.IINACTIPC => Loc.Get("SetupIinactNotReady"),
            _ when !valid => Loc.Get("SetupInvalidUrl"),
            _ when probe != null => Loc.Get("SetupChecking"),
            _ when ready => Loc.Get("SetupConnected"),
            _ when probeResult == false => Loc.Get("SetupActUnavailable"),
            _ => Loc.Get("SetupUnchecked"),
        };
        if (ready) label += " ✓";
        if (status.String.ToString() != label)
        {
            status.String = label;
            status.TextColor = ColorHelper.GetColor(!valid || probeResult == false && !ready ? 14u : 8u);
        }

        if (Source == ConnectionType.IINACTIPC)
        {
            var plugin = Service.PluginInterface.InstalledPlugins.FirstOrDefault(entry => entry.InternalName == "IINACT");
            var installation = plugin is null ? Loc.Get("SetupIinactMissing")
                : !plugin.IsLoaded ? Loc.Get("SetupIinactDisabled")
                : ready ? Loc.Get("SetupIinactEnabled") : Loc.Get("SetupIinactLoaded");
            if (iinactInstall.String.ToString() != installation) iinactInstall.String = installation;
        }

        var canContinue = valid && (ready || bypass);
        if (CanContinue == canContinue) return;
        CanContinue = canContinue;
        changed();
    }

    private bool TryGetWebSocketUri(out Uri uri)
    {
        if (Uri.TryCreate(WebSocketUrl.Trim(), UriKind.Absolute, out var parsed)
            && parsed.Scheme is "ws" or "wss" && parsed.Host.Length != 0)
        {
            uri = parsed;
            return true;
        }
        uri = null!;
        return false;
    }

    private static async Task<bool> CheckWebSocketAsync(Uri uri, CancellationToken token)
    {
        try
        {
            using var socket = new ClientWebSocket();
            await WebSocketClient.ConnectAndSubscribeAsync(socket, uri, token).ConfigureAwait(false);
            return true;
        }
        catch (Exception exception) when (exception is WebSocketException or OperationCanceledException
            or ArgumentException or InvalidOperationException)
        {
            return false;
        }
    }

    private void CancelProbe()
    {
        probeCancellation?.Cancel();
        probeCancellation?.Dispose();
        probeCancellation = null;
        probe = null;
    }

    protected override void Dispose(bool isNativeDestructor)
    {
        CancelProbe();
        base.Dispose(isNativeDestructor);
    }
}
