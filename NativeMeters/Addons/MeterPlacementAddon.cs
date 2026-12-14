using System;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using NativeMeters.Localization;
using NativeMeters.Nodes.Configuration;
using static NativeMeters.Nodes.Configuration.Setup.SetupControls;

namespace NativeMeters.Addons;

internal enum MeterPlacementOutcome { Skip, KeepMovable, Lock }

internal sealed class MeterPlacementAddon : NativeAddon
{
    private const float MinimumWidth = 448;
    private const float MinimumHeight = 152;
    private const float PreferredMaximumWidth = 520;
    private const float InstructionGap = 2;
    private const float InstructionClearance = 8;
    private object? pendingPlacement;

    public Action<MeterPlacementOutcome>? Completed { get; set; }

    public MeterPlacementAddon() => Size = new Vector2(MinimumWidth, MinimumHeight);

    public unsafe bool TryOpenForPlacement()
    {
        if (InternalAddon is not null) return false;

        pendingPlacement = new object();
        try
        {
            Open();
        }
        catch
        {
            pendingPlacement = null;
            throw;
        }

        if (InternalAddon is null) pendingPlacement = null;
        return pendingPlacement is not null;
    }

    public void CloseWithoutCompletion()
    {
        pendingPlacement = null;
        Close();
    }

    protected override unsafe void OnSetup(AtkUnitBase* addon, Span<AtkValue> values)
    {
        if (pendingPlacement is not { } placement) return;

        this.SetLocalizedTitle("WindowPlacement");
        const float buttonGap = 8;
        var start = ContentStartPosition + new Vector2(DialogInset, 8);
        var screen = (Vector2)AtkStage.Instance()->ScreenSize;
        var horizontalPadding = Size.X - ContentSize.X + 2 * DialogInset;
        var verticalPadding = Size.Y - ContentSize.Y;
        var builder = new NodeBuilder<VerticalListNode>();
        var content = builder.Build();
        content.Position = start;
        content.Width = MinimumWidth - horizontalPadding;
        content.FitContents = true;

        var gap = new ResNode();
        TextButtonNode skip = null!, keep = null!, finish = null!;
        builder.Text(Loc.Get("PlacementMove"), out var move, text => text.FontSize = 14)
            .Spacer(InstructionGap)
            .Text(Loc.Get("PlacementSample"), out var sample, text => text.FontSize = 14)
            .Spacer(InstructionClearance)
            .HorizontalList(row => row
                .TextButton(Loc.Get("PlacementSkip"), () => Choose(MeterPlacementOutcome.Skip), out skip)
                .AddNode(gap)
                .TextButton(Loc.Get("PlacementMovable"), () => Choose(MeterPlacementOutcome.KeepMovable), out keep)
                .Spacer(buttonGap)
                .TextButton(Loc.Get("PlacementLock"), () => Choose(MeterPlacementOutcome.Lock), out finish),
                out var footerRow, footer =>
                {
                    footer.Height = ConfigurationLayout.ControlHeight;
                    footer.LayoutFill = LayoutFill.Disabled;
                });

        FitButton(skip, 72);
        FitButton(keep, 128);
        FitButton(finish, 132);
        var buttonWidth = skip.Width + keep.Width + finish.Width;
        var measuredWidth = Math.Max(move.GetTextDrawSize(considerScale: false).X, sample.GetTextDrawSize(considerScale: false).X);
        var minimumWidth = Math.Max(MinimumWidth, buttonWidth + 2 * buttonGap + horizontalPadding);
        var widthLimit = Math.Max(minimumWidth, Math.Min(PreferredMaximumWidth, screen.X / addon->Scale));
        var windowWidth = MathF.Floor(Math.Clamp(measuredWidth + horizontalPadding + 4, minimumWidth, widthLimit));
        content.Width = windowWidth - horizontalPadding;
        gap.Width = content.Width - buttonWidth - buttonGap;
        footerRow.UpdateLayout();

        Wrap(move);
        Wrap(sample);
        content.UpdateLayout();
        var windowHeight = verticalPadding + 8 + content.Height + FooterInset - ConfigurationLayout.ControlHeight;
        SetWindowSize(windowWidth, Math.Max(MinimumHeight, windowHeight));
        content.AttachNode(this);

        var scaledSize = Size * addon->Scale;
        SetWindowPosition(Vector2.Max(Vector2.Zero, new Vector2(
            (screen.X - scaledSize.X) / 2, screen.Y * 0.94f - scaledSize.Y)));

        void Choose(MeterPlacementOutcome outcome)
        {
            if (ReferenceEquals(pendingPlacement, placement)) Complete(outcome);
        }
    }

    private static void FitButton(TextButtonNode button, float minimumWidth)
    {
        var label = button.LabelNode;
        var padding = button.Width - label.Width;
        button.Width = Math.Max(minimumWidth, label.GetTextDrawSize(considerScale: false).X + padding + 4);
    }

    private static void Wrap(TextNode line)
    {
        line.TextFlags = TextFlags.MultiLine | TextFlags.WordWrap;
        line.Height = Math.Max(TextHeight, line.GetTextDrawSize(considerScale: false).Y + 2);
    }

    protected override unsafe void OnHide(AtkUnitBase* addon) => Complete(MeterPlacementOutcome.Skip);

    protected override unsafe void OnFinalize(AtkUnitBase* addon) => Complete(MeterPlacementOutcome.Skip);

    private void Complete(MeterPlacementOutcome outcome)
    {
        if (pendingPlacement is null) return;

        pendingPlacement = null;
        Completed?.Invoke(outcome);
    }
}
