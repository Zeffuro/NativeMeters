using NativeMeters.Nodes.Input;

namespace NativeMeters.Nodes.Configuration.Meter.Panels;

internal sealed class ComponentStringDropdownRowNode : LabeledDropdownNode
{
    public ComponentStringDropdownRowNode()
    {
        LabelWidth = ConfigurationLayout.ComponentLabelWidth;
        Height = ConfigurationLayout.ControlHeight;
        ShowStepButtons = true;
        MaximumControlWidth = float.PositiveInfinity;
    }
}
