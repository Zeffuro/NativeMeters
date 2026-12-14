using System;
using NativeMeters.Nodes.Input;

namespace NativeMeters.Nodes.Configuration.Meter.Panels;

internal sealed class ComponentEnumDropdownRowNode<T> : LabeledEnumDropdownNode<T> where T : struct, Enum
{
    public ComponentEnumDropdownRowNode()
    {
        LabelWidth = ConfigurationLayout.ComponentLabelWidth;
        Height = ConfigurationLayout.ControlHeight;
        ShowStepButtons = true;
        MaximumControlWidth = float.PositiveInfinity;
    }
}
