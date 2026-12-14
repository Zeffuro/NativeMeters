using System;
using System.Numerics;
using NativeMeters.Localization;
using NativeMeters.Nodes.Color;

namespace NativeMeters.Nodes.Configuration.Meter.Panels;

internal sealed class ComponentColorInputRowNode : ConfigurationRowNode
{
    private ColorPreviewButtonNode preview = null!;

    internal static ComponentColorInputRowNode Build(string key, Vector4 initial, Action<Vector4> changed)
    {
        var builder = Create<ComponentColorInputRowNode>(Loc.Get(key),
            ConfigurationLayout.ControlHeight, ConfigurationLayout.ComponentLabelWidth);
        var row = builder.Build();
        row.preview = new ColorPreviewButtonNode(previewPadding: 4)
        {
            Size = new Vector2(row.Height),
            OnClick = () => ColorInputRow.OpenSharedColorPicker(
                row.CurrentColor, initial, color => row.CurrentColor = color, () => !row.IsDisposed,
                changed, changed, changed),
        };
        row.CurrentColor = initial;
        builder.AddNode(row.preview);
        return row;
    }

    internal Vector4 CurrentColor
    {
        get;
        set
        {
            field = value;
            preview.Color = value;
        }
    }
}
