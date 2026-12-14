using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using NativeMeters.Configuration;
using NativeMeters.Data.Stats;
using NativeMeters.Localization;
using NativeMeters.Models;
using NativeMeters.Nodes.Configuration.Meter.Search;
using NativeMeters.Services;
using NativeMeters.Tags;

namespace NativeMeters.Nodes.Configuration.Meter.Panels;

public sealed class ComponentBasicsPanel : VerticalListNode
{
    public override IEnumerable<NodeBase> NavigationChildren => base.NavigationChildren.Where(LayoutVisibilityScope.IsShown);

    private ComponentSettings? settings;
    private TextInputNode name = null!;
    private ConfigurationRowNode sourceRow = null!;
    private TextInputNode source = null!;
    private ComponentStringDropdownRowNode barStat = null!;
    private ComponentEnumDropdownRowNode<JobIconType> jobIconType = null!;
    private ConfigurationRowNode actionRow = null!;
    private DropDownNode<MeterButtonAction> buttonAction = null!;
    private ConfigurationRowNode assetRow = null!;
    private DropDownNode<MeterAsset> asset = null!;
    private ConfigurationRowNode iconRow = null!;
    private NumericInputNode iconId = null!;
    private NumericInputNode positionX = null!;
    private NumericInputNode positionY = null!;
    private NumericInputNode widthInput = null!;
    private NumericInputNode heightInput = null!;
    private NumericInputNode zIndex = null!;

    private bool isDisposed;
    private Action<string>? currentTagInsertAction;
    private Action<TagInfo>? currentTagSelectionAction;
    private Action<uint>? currentIconSelectionAction;

    internal static ComponentBasicsPanel Build(Action changed, Action<string> renamed)
    {
        var builder = new NodeBuilder<ComponentBasicsPanel>();
        var panel = builder.Build();
        panel.FitContents = true;
        panel.ItemSpacing = 2;

        var name = Row("ComponentDisplayName", ConfigurationLayout.TextInputHeight);
        name.InputText(static _ => { }, out panel.name, configure: input =>
        {
            input.OnInputComplete = text =>
            {
                if (panel.settings == null) return;
                panel.settings.Name = text.ToString();
                renamed(panel.settings.Name);
                changed();
            };
        });

        var format = Row("ComponentFormatString", ConfigurationLayout.TextInputHeight);
        format.InputText(static _ => { }, out panel.source, configure: input =>
            {
                input.PlaceholderString = "[name] [dps]";
                input.OnInputComplete = text =>
                {
                    if (panel.settings == null) return;
                    panel.settings.DataSource = text.ToString();
                    changed();
                };
            })
            .Spacer(2).CircleButton(CircleButtonIcon.QuestionMark, static () => { }, out var help)
            .Spacer(2).CircleButton(CircleButtonIcon.MagnifyingGlass, panel.OpenTagPicker, out var browse);
        help.TextTooltip = TagFormatHelp.ComponentTooltip;
        help.Size = browse.Size = new Vector2(20);
        help.Y = browse.Y = (ConfigurationLayout.TextInputHeight - help.Height) / 2;
        panel.sourceRow = format.Build();

        panel.barStat = new ComponentStringDropdownRowNode
        {
            LabelText = Loc.Get("ComponentFillStat"),
            GetOptionLabel = Loc.StatLabel,
            Options = StatSelector.GetAvailableStatSelectors(),
            OnOptionSelected = value =>
            {
                panel.settings?.DataSource = value;
                changed();
            },
        };
        panel.jobIconType = new ComponentEnumDropdownRowNode<JobIconType>
        {
            LabelText = Loc.Get("ComponentIconStyle"),
            Options = [.. Enum.GetValues<JobIconType>()],
            OnOptionSelected = value =>
            {
                panel.settings?.JobIconType = value;
                changed();
            },
        };

        var action = Row("ComponentButtonAction");
        action.Combo<MeterButtonAction>([.. Enum.GetValues<MeterButtonAction>()], value =>
        {
            panel.settings?.ButtonAction = value;
            changed();
        }, value => Loc.EnumLabel(value), out panel.buttonAction, node => node.LayoutFill = LayoutFill.Disabled);
        panel.actionRow = action.Build();

        var asset = Row("ComponentAsset");
        asset.Combo<MeterAsset>([.. Enum.GetValues<MeterAsset>()], value =>
        {
            panel.settings?.Asset = value;
            changed();
        }, value => Loc.EnumLabel(value), out panel.asset, node => node.LayoutFill = LayoutFill.Disabled);
        panel.assetRow = asset.Build();

        var icon = Row("ComponentIconId");
        icon.InputInt(0, 0, int.MaxValue, value =>
            {
                panel.settings?.IconId = (uint)value;
                changed();
            }, out panel.iconId)
            .Spacer(8).CircleButton(CircleButtonIcon.MagnifyingGlass, () => panel.OpenIconPicker(changed),
                button => button.Size = new Vector2(ConfigurationLayout.ControlHeight));
        panel.iconRow = icon.Build();

        var order = Row("ComponentZOrder");
        order.InputInt(0, 0, int.MaxValue, value =>
        {
            panel.settings?.ZIndex = value;
            changed();
        }, out panel.zIndex);

        builder.AddNode(name.Build())
            .AddNode(panel.sourceRow)
            .AddNode(panel.barStat)
            .AddNode(panel.jobIconType)
            .AddNode(panel.actionRow)
            .AddNode(panel.assetRow)
            .AddNode(panel.iconRow)
            .RatioSplit([0.5f, 0.5f], out var position, split => split.ShowSeparators = false,
            left => panel.positionX = Number(left, "ComponentPositionX", -100, 1000, value =>
            {
                if (panel.settings == null) return;
                panel.settings.Position = panel.settings.Position with { X = value };
                changed();
            }),
            right => panel.positionY = Number(right, "ComponentPositionY", -100, 1000, value =>
            {
                if (panel.settings == null) return;
                panel.settings.Position = panel.settings.Position with { Y = value };
                changed();
            }))
            .RatioSplit([0.5f, 0.5f], out var size, split => split.ShowSeparators = false,
            left => panel.widthInput = Number(left, "ComponentWidth", 0, int.MaxValue, value =>
            {
                if (panel.settings == null) return;
                panel.settings.Size = panel.settings.Size with { X = value };
                changed();
            }),
            right => panel.heightInput = Number(right, "ComponentHeight", 0, int.MaxValue, value =>
            {
                if (panel.settings == null) return;
                panel.settings.Size = panel.settings.Size with { Y = value };
                changed();
            }))
            .AddNode(order.Build());
        position.ItemSpacing = size.ItemSpacing = 8;
        panel.positionX.Step = panel.positionY.Step = 10;
        return panel;

        static NodeBuilder<ConfigurationRowNode> Row(string key, float height = ConfigurationLayout.ControlHeight)
            => ConfigurationRowNode.Create(Loc.Get(key), float.PositiveInfinity,
                ConfigurationLayout.ComponentLabelWidth, height);

        static NumericInputNode Number(NodeBuilder column, string key, int min, int max, Action<int> update)
        {
            NumericInputNode input = null!;
            column.RatioSplit([0.54f, 0.46f], split => split.ShowSeparators = false,
                left => left.AddNode(new LabelTextNode
                {
                    Height = ConfigurationLayout.ControlHeight,
                    TextFlags = TextFlags.Ellipsis,
                    String = Loc.Get(key),
                }),
                right => right.InputInt(0, min, max, update, out input));
            return input;
        }
    }

    public override bool IsVisible
    {
        get => base.IsVisible;
        set
        {
            base.IsVisible = value;
            if (settings == null) return;

            sourceRow.IsVisible = value && settings.Type == MeterComponentType.Text;
            barStat.IsVisible = value && settings.Type == MeterComponentType.ProgressBar;
            jobIconType.IsVisible = value && settings.Type == MeterComponentType.JobIcon;
            actionRow.IsVisible = value && settings.Type == MeterComponentType.MenuButton;
            assetRow.IsVisible = value && settings.Type == MeterComponentType.Asset;
            iconRow.IsVisible = value && settings.Type == MeterComponentType.Icon;
            if (!actionRow.IsVisible) buttonAction.Collapse(false);
            if (!assetRow.IsVisible) asset.Collapse(false);
        }
    }

    internal void LoadSettings(ComponentSettings? component)
    {
        settings = component;
        if (component == null) return;

        name.SetValueSilent(component.Name);
        source.SetValueSilent(component.DataSource);
        iconId.SetValueSilent((int)component.IconId);
        positionX.SetValueSilent((int)component.Position.X);
        positionY.SetValueSilent((int)component.Position.Y);
        widthInput.SetValueSilent((int)component.Size.X);
        heightInput.SetValueSilent((int)component.Size.Y);
        zIndex.SetValueSilent(component.ZIndex);

        switch (component.Type)
        {
            case MeterComponentType.ProgressBar:
                barStat.SelectedOption = component.DataSource;
                break;
            case MeterComponentType.JobIcon:
                jobIconType.SelectedOption = component.JobIconType;
                break;
            case MeterComponentType.MenuButton:
                buttonAction.SelectedOption = component.ButtonAction;
                break;
            case MeterComponentType.Asset:
                asset.SelectedOption = component.Asset;
                break;
        }
    }

    private void OpenIconPicker(Action changed)
    {
        if (settings is not { Type: MeterComponentType.Icon } target) return;
        IconRegistry.Initialize(Service.DataManager);
        currentIconSelectionAction = value =>
        {
            if (isDisposed || settings != target) return;
            target.IconId = value;
            iconId.SetValueSilent((int)value);
            changed();
        };

        System.IconSearchAddon.SelectionResult = currentIconSelectionAction;
        System.IconSearchAddon.Open();
    }

    private void OpenTagPicker()
    {
        if (settings is not { Type: MeterComponentType.Text } target) return;
        currentTagInsertAction = Insert;
        currentTagSelectionAction = tag => Insert(tag.Tag);
        System.TagSearchAddon.OnInsertClicked = currentTagInsertAction;
        System.TagSearchAddon.SelectionResult = currentTagSelectionAction;
        System.TagSearchAddon.Open();

        void Insert(string tag)
        {
            if (isDisposed || settings != target) return;
            source.String += tag;
            source.OnInputComplete?.Invoke(source.String);
        }
    }

    protected override void Dispose(bool isNativeDestructor)
    {
        isDisposed = true;
        var canCloseSearchAddons = !isNativeDestructor;

        if (currentTagInsertAction != null && System.TagSearchAddon != null)
        {
            if (System.TagSearchAddon.OnInsertClicked == currentTagInsertAction)
            {
                System.TagSearchAddon.OnInsertClicked = null;
                System.TagSearchAddon.SelectionResult = null;
                if (canCloseSearchAddons) System.TagSearchAddon.Close();
            }
        }

        if (currentIconSelectionAction != null && System.IconSearchAddon != null)
        {
            if (System.IconSearchAddon.SelectionResult == currentIconSelectionAction)
            {
                System.IconSearchAddon.SelectionResult = null;
                if (canCloseSearchAddons) System.IconSearchAddon.Close();
            }
        }

        base.Dispose(isNativeDestructor);
    }
}
