using System;
using System.Collections.Generic;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Nodes.Layout;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.Controls.Builders;
using NativeMeters.Nodes.Input;
using NativeMeters.Localization;

namespace NativeMeters.Addons;

public sealed class TextFlagsPickerAddon : NativeAddon
{
    private const float RowHeight = 20.0f;
    private const float ButtonHeight = 28.0f;
    private const float ButtonWidth = 92.0f;
    private const float RowSpacing = 2.0f;
    private const float ButtonSpacing = 8.0f;
    private readonly List<TextFlagCheckboxEntry> flagEntries = [];

    private TextFlags value;
    private Action<TextFlags>? onValueChanged;
    private bool isLoading;

    public void OpenFor(TextFlags initialValue, Action<TextFlags> onValueChanged)
    {
        value = initialValue;
        this.onValueChanged = onValueChanged;

        if (IsOpen)
        {
            RefreshCheckboxes();
            return;
        }

        Open();
    }

    protected override unsafe void OnSetup(AtkUnitBase* addon, Span<AtkValue> atkValueSpan)
    {
        base.OnSetup(addon, atkValueSpan);
        this.SetLocalizedTitle("WindowTextFlags");

        flagEntries.Clear();

        var listHeight = Math.Min(13, TextFlagOptions.SelectableFlags.Count) * (RowHeight + RowSpacing) - RowSpacing;
        SetWindowSize(Size.X, Size.Y - ContentSize.Y + listHeight + ButtonSpacing + ButtonHeight);

        if (WindowNode is WindowNode window)
        {
            window.InformationButtonNode.TextTooltip = Loc.Get("PickerTextFlagsHelp");
            window.ShowHelpButton = true;
        }

        ScrollingNode<VerticalListNode> scroll = null!;
        var layout = NativeUiBuilder.Create(ContentSize, ContentStartPosition, builder => builder
            .Scrolling(BuildFlags, out scroll)
            .Spacer(ButtonSpacing)
            .HorizontalList(BuildFooter, footer => footer.Height = ButtonHeight));

        scroll.ContentNode.UpdateLayout();
        scroll.ScrollBarNode.UpdateScrollParams();
        layout.AttachNode(this);

        RefreshCheckboxes();
        addon->UldManager.SetupTextRecursive();
    }

    protected override unsafe void OnFinalize(AtkUnitBase* addon)
    {
        flagEntries.Clear();
        onValueChanged = null;

        base.OnFinalize(addon);
    }

    private void BuildFlags(NodeBuilder builder)
    {
        builder.Build().ItemSpacing = RowSpacing;
        foreach (var flag in TextFlagOptions.SelectableFlags)
        {
            builder.Checkbox(TextFlagOptions.GetLabel(flag), value.HasFlag(flag),
                isChecked => SetFlag(flag, isChecked), out var checkbox);
            checkbox.Height = RowHeight;
            flagEntries.Add(new TextFlagCheckboxEntry(flag, checkbox));
        }
    }

    private void BuildFooter(NodeBuilder row)
    {
        row.Spacer((ContentSize.X - ButtonWidth * 2 - ButtonSpacing) / 2)
            .TextButton(Loc.Get("PickerClear"), Clear, out var clear)
            .Spacer(ButtonSpacing)
            .TextButton(Loc.Get("CommonClose"), Close, out var close);
        clear.Width = close.Width = ButtonWidth;
        row.Build().UpdateLayout();
    }

    private void SetFlag(TextFlags flag, bool isChecked)
    {
        if (isLoading)
            return;

        value = isChecked
            ? value | flag
            : value & ~flag;

        RefreshCheckboxes();
        onValueChanged?.Invoke(value);
    }

    private void Clear()
    {
        value = default;
        RefreshCheckboxes();
        onValueChanged?.Invoke(value);
    }

    private void RefreshCheckboxes()
    {
        isLoading = true;

        try
        {
            foreach (var entry in flagEntries)
            {
                entry.Checkbox.IsChecked = value.HasFlag(entry.Flag);
            }
        }
        finally
        {
            isLoading = false;
        }
    }

    private sealed record TextFlagCheckboxEntry(TextFlags Flag, CheckboxNode Checkbox);
}
