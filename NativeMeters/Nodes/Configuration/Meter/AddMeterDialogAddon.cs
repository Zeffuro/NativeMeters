using System;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using NativeMeters.Configuration;
using NativeMeters.Configuration.ImportExport;
using NativeMeters.Configuration.Presets;
using NativeMeters.Nodes.Configuration.Setup;
using NativeMeters.Services;
using static NativeMeters.Nodes.Configuration.Setup.SetupControls;
using NativeMeters.Localization;

namespace NativeMeters.Nodes.Configuration.Meter;

public sealed class AddMeterDialogAddon : NativeAddon
{
    public Action<MeterSettings>? OnMeterCreated { get; set; }

    private SetupMeterNode? editor;
    private TextButtonNode cancel = null!, import = null!, add = null!;
    private bool closing;

    protected override unsafe void OnSetup(AtkUnitBase* addon, Span<AtkValue> values)
    {
        this.SetLocalizedTitle("MeterAdd");
        const float importWidth = 176;
        const float buttonGap = 12;
        closing = false;
        var start = ContentStartPosition + new Vector2(DialogInset);
        var width = ContentSize.X - DialogInset * 2;
        var buttonY = ContentStartPosition.Y + ContentSize.Y - FooterInset;

        editor = SetupMeterNode.Build(width, buttonY - start.Y - FooterClearance,
            new SetupSampleFight(), RefreshNavigation);
        editor.Position = start;
        editor.AttachNode(this);

        var footer = new NodeBuilder<HorizontalListNode>();
        footer.TextButton(Loc.Get("MeterCancel"), Close, out cancel, node => node.Width = ButtonWidth)
            .Spacer(width - ButtonWidth * 2 - buttonGap - importWidth)
            .TextButton(Loc.Get("MeterImportClipboard"), ImportFromClipboard, out import, node => node.Width = importWidth)
            .Spacer(buttonGap)
            .TextButton(Loc.Get("MeterAdd"), CreateFromEditor, out add, node => node.Width = ButtonWidth);
        var buttons = footer.Build();
        buttons.FitHeight = true;
        buttons.Position = new Vector2(start.X, buttonY);
        buttons.Size = new Vector2(width, ConfigurationLayout.ControlHeight);
        buttons.AttachNode(this);
        RefreshNavigation();
    }

    protected override unsafe void OnUpdate(AtkUnitBase* addon)
    {
        if (!closing && addon->IsVisible && !Service.Framework.IsFrameworkUnloading) editor?.UpdatePreview();
    }

    protected override unsafe void OnHide(AtkUnitBase* addon)
    {
        closing = true;
        editor?.CollapseChoices();
    }

    protected override unsafe void OnFinalize(AtkUnitBase* addon)
    {
        editor = null;
        cancel = import = add = null!;
    }

    private void RefreshNavigation()
    {
        if (editor == null) return;
        add.IsEnabled = editor.CanContinue;
        const int editorNavStart = 16;
        var end = editor.ApplyNavigation(editorNavStart, add.IsEnabled ? 3 : 1);
        cancel.NavIndex = 1;
        import.NavIndex = 2;
        add.NavIndex = 3;
        cancel.NavUp = import.NavUp = add.NavUp = (byte)(end - 1);
        cancel.NavDown = import.NavDown = add.NavDown = editorNavStart;
        cancel.NavRight = 2;
        import.NavLeft = 1;
        import.NavRight = (byte)(add.IsEnabled ? 3 : 0);
        add.NavLeft = 2;
    }

    private unsafe void CreateFromEditor()
    {
        if (closing || editor == null || !editor.CanContinue) return;
        var meter = editor.CreateMeter(CreateNewMeterName());
        if (meter.Layout == MeterLayout.Horizontal && meter.Size.X > 0)
        {
            const float screenMargin = 16;
            var screenWidth = AtkStage.Instance()->ScreenSize.Width;
            var fitScale = (int)((screenWidth - screenMargin) * 100 / meter.Size.X);
            meter.Scale = Math.Clamp(Math.Min(meter.Scale, fitScale), 10, 400);
        }
        Create(meter);
    }

    private void ImportFromClipboard()
    {
        if (closing) return;
        var imported = ConfigPorter.TryImportMeterFromClipboard();
        if (imported == null) return;

        var meter = new MeterSettings();
        MeterPresets.ApplySettings(imported, meter);
        Create(meter);
    }

    private void Create(MeterSettings meter)
    {
        if (string.IsNullOrWhiteSpace(meter.Name)) meter.Name = CreateNewMeterName();
        closing = true;
        OnMeterCreated?.Invoke(meter);
        Close();
    }

    private static string CreateNewMeterName()
        => Loc.Format("MeterNew", System.Config.Meters.Count + 1);
}
