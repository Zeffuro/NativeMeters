using System;
using NativeMeters.Nodes;

namespace NativeMeters.Services;

internal enum PreviewMode { Live, Static, Moving }

internal sealed class PreviewTarget : IDisposable
{
    private TestMeterService? sample;
    private bool live;

    internal PreviewControlsOverlay Controls { get; }
    internal bool IsDisposed { get; private set; }

    internal PreviewMode Mode => live ? PreviewMode.Live
        : (sample ?? System.TestMeterService).IsMoving ? PreviewMode.Moving : PreviewMode.Static;

    internal IMeterService Source => live ? OverlayManager.LiveService : sample ?? System.TestMeterService;

    internal PreviewTarget()
    {
        Controls = new PreviewControlsOverlay(this);
        System.OverlayController.AddNode(Controls);
    }

    internal void Select(PreviewMode mode)
    {
        if (IsDisposed || mode == Mode) return;

        live = mode == PreviewMode.Live;
        if (live) return;

        sample ??= new TestMeterService(System.TestMeterService);
        sample.IsMoving = mode == PreviewMode.Moving;
    }

    internal void Refresh()
    {
        if (IsDisposed) return;

        live = false;
        sample ??= new TestMeterService(System.TestMeterService);
        sample.IsMoving = false;
        sample.ResetLocalData();
        sample.Reconnect();
    }

    internal void RefreshFromMaster()
    {
        live = false;
        sample?.Dispose();
        sample = null;
    }

    internal void Tick()
    {
        if (!live) sample?.Tick();
    }

    public void Dispose()
    {
        if (IsDisposed) return;

        IsDisposed = true;
        Controls.Hide();
        System.OverlayController.RemoveNode(Controls);
        sample?.Dispose();
    }
}
