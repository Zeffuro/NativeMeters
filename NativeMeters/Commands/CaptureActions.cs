using System;
using System.Diagnostics;
using NativeMeters.Localization;
using NativeMeters.Services;
using NativeMeters.Services.Internal;

namespace NativeMeters.Commands;

internal static class CaptureActions
{
    internal static void Start() => Run(() =>
        CommandHandler.PrintChat(Loc.Format("CommandCaptureStarted", System.InternalMeterService.StartCapture())));

    internal static void Stop() => Run(() =>
    {
        var path = System.InternalMeterService.StopCapture();
        CommandHandler.PrintChat(path == null ? Loc.Get("CommandCaptureNotRunning") : Loc.Format("CommandCaptureSaved", path));
    });

    internal static void OpenFolder() => Run(() =>
    {
        using var process = Process.Start(new ProcessStartInfo(ParserCapture.GetDirectory()) { UseShellExecute = true });
    }, "GeneralCaptureFolderFailed");

    private static void Run(Action action, string errorKey = "CommandCaptureFailed")
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Service.Logger.Error(ex, "Parser capture action failed.");
            CommandHandler.PrintChat(Loc.Format(errorKey, ex.Message));
        }
    }
}
