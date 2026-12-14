using System;
using System.Linq;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Search;
using Lumina.Text.ReadOnly;
using NativeMeters.Localization;
using NativeMeters.Services;

namespace NativeMeters.Nodes.Configuration.Meter.Search;

public class IconSearchAddon : AbstractSearchAddon<uint, IconListItemNode>
{
    private bool initialized;

    public Action<uint>? SelectionResult { get; set; }

    protected override unsafe void OnSetup(AtkUnitBase* addon, Span<AtkValue> atkValueSpan)
    {
        base.OnSetup(addon, atkValueSpan);
        this.SetLocalizedTitle("WindowIconPicker");

        IconRegistry.Initialize(Service.DataManager);
        TryPopulateIcons();
    }

    protected override unsafe void OnUpdate(AtkUnitBase* addon)
    {
        base.OnUpdate(addon);
        TryPopulateIcons();
    }

    protected override void OnSearchInputReceived(ReadOnlySeString searchString)
    {
        if (ResultsListNode == null) return;
        var query = searchString.ToString();
        ResultsListNode.SelectedOptions.RemoveAll(item => !IsMatch(item, query));
        ResultsListNode.Options = query.Length == 0
            ? OptionsList
            : OptionsList.Where(item => IsMatch(item, query)).ToList();

        base.OnSearchInputReceived(searchString);
    }

    protected override void OnConfirmClicked()
    {
        if (ResultsListNode?.SelectedOptions is { Count: > 0 } selectedItems)
        {
            SelectionResult?.Invoke(selectedItems[0]);
        }

        base.OnConfirmClicked();
    }

    private void TryPopulateIcons()
    {
        if (initialized || !IconRegistry.IsLoaded) return;

        OptionsList = IconRegistry.ValidIconIds.OrderBy(iconId => iconId).ToList();
        initialized = true;
        if (SearchInputNode is { } input && !input.String.IsEmpty)
            OnSearchInputReceived(input.String);
    }

    private static bool IsMatch(uint item, string searchString)
    {
        if (string.IsNullOrEmpty(searchString)) return true;
        return item.ToString().Contains(searchString, StringComparison.OrdinalIgnoreCase);
    }
}
