using System;
using System.Linq;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using KamiToolKit.UI.Overlays.UiOverlay;
using NativeMeters.Localization;
using NativeMeters.Nodes.LayoutNodes;
using NativeMeters.Services;

namespace NativeMeters.Nodes;

internal sealed class PreviewControlsOverlay : OverlayNode
{
    private const float TabWidth = 96;
    private const float ButtonSize = 24;
    private const float Gap = 4;
    private readonly PreviewTarget target;
    private readonly HorizontalListNode row;
    private readonly TabBarNode modes;
    private readonly TabBarRadioButtonNode[] tabs;
    private readonly CircleButtonNode refresh;
    private PreviewMode? displayedMode;
    private string language;

    public override OverlayLayer OverlayLayer => OverlayLayer.BehindUserInterface;
    public override bool HideWithNativeUi => System.Config.Visibility.HideWithNativeUi;

    internal PreviewControlsOverlay(PreviewTarget target)
    {
        this.target = target;
        Size = new Vector2(3 * TabWidth + Gap + ButtonSize, ButtonSize);
        RemoveNodeFlags(NodeFlags.EmitsEvents, NodeFlags.RespondToMouse, NodeFlags.HasCollision);

        var builder = new NodeBuilder<HorizontalListNode>();
        row = builder.Build();
        row.Size = Size;
        row.ItemSpacing = Gap;
        builder.TabBar((TabBarBuilder bar) => bar
                .AddTab(Loc.Get("PreviewLive"), () => Select(PreviewMode.Live))
                .AddTab(Loc.Get("PreviewStatic"), () => Select(PreviewMode.Static))
                .AddTab(Loc.Get("PreviewMoving"), () => Select(PreviewMode.Moving)),
                out modes, node => node.Width = 3 * TabWidth)
            .CircleButton(CircleButtonIcon.Refresh, Refresh, out refresh, node => node.Size = new Vector2(ButtonSize));
        row.RemoveNodeFlags(NodeFlags.EmitsEvents, NodeFlags.RespondToMouse, NodeFlags.HasCollision);
        modes.RemoveNodeFlags(NodeFlags.EmitsEvents, NodeFlags.RespondToMouse, NodeFlags.HasCollision);
        tabs = modes.NavigationChildren.Cast<TabBarRadioButtonNode>().ToArray();
        refresh.TextTooltip = Loc.Get("PreviewRefresh");
        language = Loc.DisplayLanguage;
        Hide();
        row.AttachNode(this);
    }

    internal unsafe void Show(Vector2 origin, Vector2 size, float scale, bool unlocked)
    {
        if (IsDisposed) return;
        var stage = AtkStage.Instance();
        if (!Active || stage is null || !float.IsFinite(scale) || scale <= 0
            || !float.IsFinite(origin.X) || !float.IsFinite(origin.Y)
            || !float.IsFinite(size.X) || !float.IsFinite(size.Y) || size.X <= 0 || size.Y <= 0)
        {
            Hide();
            return;
        }

        var screen = (Vector2)stage->ScreenSize;
        if (screen.X < Width || screen.Y < Height)
        {
            Hide();
            return;
        }

        Position = GetPosition(origin, size, scale, unlocked, screen);
        IsVisible = row.IsVisible = true;
        SyncControls();
    }

    internal void Hide()
    {
        if (!IsDisposed) IsVisible = row.IsVisible = false;
    }

    protected override void OnUpdate()
    {
        if (!Active) Hide();
    }

    private bool Active => !target.IsDisposed && System.Config.General is { IsEnabled: true, PreviewEnabled: true };

    private bool CanInteract => !IsDisposed && IsVisible && Active && (NodeFlags & NodeFlags.Visible) != 0;

    private void Select(PreviewMode mode)
    {
        if (CanInteract) target.Select(mode);
    }

    private void Refresh()
    {
        if (CanInteract) target.Refresh();
    }

    private void SyncControls()
    {
        if (language != Loc.DisplayLanguage)
        {
            language = Loc.DisplayLanguage;
            tabs[0].String = Loc.Get("PreviewLive");
            tabs[1].String = Loc.Get("PreviewStatic");
            tabs[2].String = Loc.Get("PreviewMoving");
            refresh.TextTooltip = Loc.Get("PreviewRefresh");
        }

        var mode = target.Mode;
        var selected = tabs[(int)mode];
        if (displayedMode == mode && selected.IsChecked && selected.IsSelected) return;

        displayedMode = mode;
        modes.SelectTab(selected.String);
    }

    private Vector2 GetPosition(Vector2 origin, Vector2 size, float scale, bool unlocked, Vector2 screen)
    {
        var limit = screen - Size;
        var anchor = Vector2.Clamp(origin, Vector2.Zero, limit);
        var margin = unlocked ? MeterListLayoutNode.EditMargin * scale : 0;
        var start = origin - new Vector2(margin);
        var end = origin + size * scale + new Vector2(margin);
        var fallback = new Vector2(anchor.X, start.Y > screen.Y - end.Y ? 0 : limit.Y);
        if (unlocked && MeterListLayoutNode.TryGetLockButtonPosition(origin, size, scale, screen, out var button))
        {
            var lockStart = origin + button * scale;
            var lockEnd = lockStart + MeterListLayoutNode.LockButtonSize * scale;
            if (anchor.X < lockEnd.X && anchor.X + Width > lockStart.X)
            {
                start.Y = Math.Min(start.Y, lockStart.Y);
                end.Y = Math.Max(end.Y, lockEnd.Y);
                if (fallback.Y < lockEnd.Y && fallback.Y + Height > lockStart.Y)
                {
                    if (lockStart.X >= Width + Gap) fallback.X = lockStart.X - Width - Gap;
                    else if (lockEnd.X + Gap <= limit.X) fallback.X = lockEnd.X + Gap;
                    else fallback.Y = limit.Y - fallback.Y;
                }
            }
            if (anchor.Y < lockEnd.Y && anchor.Y + Height > lockStart.Y)
            {
                start.X = Math.Min(start.X, lockStart.X);
                end.X = Math.Max(end.X, lockEnd.X);
            }
        }

        var above = Math.Min(start.Y - Gap - Height, limit.Y);
        var below = Math.Max(end.Y + Gap, 0);
        var step = Height + Gap;
        while (above >= 0 || below <= limit.Y)
        {
            if (above >= 0 && Available(anchor.X, above)) return new Vector2(anchor.X, above);
            if (below <= limit.Y && Available(anchor.X, below)) return new Vector2(anchor.X, below);
            above -= step;
            below += step;
        }

        var right = Math.Max(0, end.X + Gap);
        var left = Math.Min(limit.X, start.X - Width - Gap);
        for (var offset = 0f; offset <= limit.Y; offset += step)
        {
            foreach (var y in (ReadOnlySpan<float>)[anchor.Y + offset, anchor.Y - offset])
            {
                if (y < 0 || y > limit.Y) continue;
                if (right <= limit.X && Available(right, y)) return new Vector2(right, y);
                if (left >= 0 && Available(left, y)) return new Vector2(left, y);
            }
        }

        return fallback;
    }

    private bool Available(float x, float y)
    {
        bool Overlaps(PreviewControlsOverlay other)
            => other != this && other.IsVisible && !other.IsDisposed
                && Math.Abs(other.X - x) < Width + Gap && Math.Abs(other.Y - y) < Height + Gap;

        var manager = System.OverlayManager;
        if (manager.PartyPreview is { } party && Overlaps(party.Controls)) return false;
        foreach (var meter in manager.MeterPreviews)
        {
            if (Overlaps(meter.Controls)) return false;
        }

        return true;
    }
}
