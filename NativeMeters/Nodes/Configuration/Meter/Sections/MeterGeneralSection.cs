using System;
using KamiToolKit.UI.Nodes.Components;
using NativeMeters.Configuration;
using NativeMeters.Localization;

namespace NativeMeters.Nodes.Configuration.Meter.Sections;

public sealed class MeterGeneralSection : MeterConfigSection
{
    private readonly TextInputNode nameInput;
    private readonly CheckboxNode enabledCheckbox;
    private readonly CheckboxNode lockedCheckbox;
    private readonly CheckboxNode clickthroughCheckbox;

    public MeterGeneralSection(Func<MeterSettings> getSettings, Action<MeterSettings>? onLabelChanged = null)
        : base(getSettings)
    {
        var name = ConfigurationRowNode.Create(Loc.Get("MeterName"), height: ConfigurationLayout.TextInputHeight);
        name.InputText(static _ => { }, out nameInput, Settings.Name, input =>
        {
            input.OnInputComplete = text =>
            {
                var value = text.ToString();
                if (Settings.Name == value) return;
                Settings.Name = value;
                onLabelChanged?.Invoke(Settings);
            };
        });

        Content.AddNode(name.Build())
            .Checkbox(Loc.Get("MeterEnabled"), Settings.IsEnabled, enabled =>
            {
                Settings.IsEnabled = enabled;
                onLabelChanged?.Invoke(Settings);
                System.OverlayManager.Setup();
            }, out enabledCheckbox)
            .Checkbox(Loc.Get("MeterLockPositionSize"), Settings.IsLocked,
                value => Settings.IsLocked = value, out lockedCheckbox)
            .Checkbox(Loc.Get("MeterClickthrough"), Settings.IsClickthrough, value =>
            {
                Settings.IsClickthrough = value;
                System.OverlayManager.Setup();
            }, out clickthroughCheckbox);
    }

    public override void Refresh()
    {
        nameInput.SetValueSilent(Settings.Name);
        enabledCheckbox.SetValueSilent(Settings.IsEnabled);
        lockedCheckbox.SetValueSilent(Settings.IsLocked);
        clickthroughCheckbox.SetValueSilent(Settings.IsClickthrough);
        IsInitialized = true;
        RecalculateSectionLayout();
    }
}
