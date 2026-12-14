using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.UI.Nodes.Components;
using NativeMeters.Localization;
using NativeMeters.Nodes.Configuration;

namespace NativeMeters.Nodes.Input;

internal sealed class LabeledTextFlagsInputNode : ConfigurationRowNode
{
    private TextButtonNode button = null!;

    internal static LabeledTextFlagsInputNode Build(string key, Action<TextFlags> changed,
        float labelWidth = ConfigurationLayout.StandardLabelWidth, float maxWidth = 360)
    {
        var builder = Create<LabeledTextFlagsInputNode>(Loc.Get(key), maxWidth, labelWidth);
        var row = builder.Build();
        builder.TextButton(string.Empty, () =>
        {
            if (!row.IsEnabled) return;
            System.TextFlagsPickerAddon.OpenFor(row.Value, value =>
            {
                if (row.IsDisposed) return;
                row.Value = value;
                changed(value);
            });
        }, out row.button);
        row.button.LabelNode.TextFlags = TextFlags.Ellipsis;
        return row;
    }

    internal TextFlags Value
    {
        get;
        set
        {
            field = value;
            button.String = TextFlagOptions.GetSummary(value);
        }
    }

    internal bool IsEnabled
    {
        get => button.IsEnabled;
        set
        {
            button.IsEnabled = value;
            Alpha = value ? 1 : 0.45f;
        }
    }
}

internal static class TextFlagOptions
{
    public static IReadOnlyList<TextFlags> SelectableFlags { get; } = Enum.GetValues<TextFlags>()
        .Where(flag => Convert.ToUInt64(flag) != 0)
        .Where(flag => IsSingleFlag(Convert.ToUInt64(flag)))
        .DistinctBy(flag => Convert.ToUInt64(flag))
        .ToList();

    public static string GetLabel(TextFlags flag)
        => Loc.EnumLabel(flag, SplitPascalCase(flag.ToString()));

    public static string GetSummary(TextFlags flags)
    {
        var selected = SelectableFlags
            .Where(flag => flags.HasFlag(flag))
            .Select(GetLabel)
            .ToList();

        return selected.Count == 0
            ? Loc.Get("CommonNone")
            : string.Join(", ", selected);
    }

    private static bool IsSingleFlag(ulong value)
        => (value & (value - 1)) == 0;

    private static string SplitPascalCase(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value;

        var builder = new StringBuilder(value.Length + 8);
        builder.Append(value[0]);

        for (var index = 1; index < value.Length; index++)
        {
            var current = value[index];
            var previous = value[index - 1];

            if (char.IsUpper(current) && !char.IsWhiteSpace(previous))
                builder.Append(' ');

            builder.Append(current);
        }

        return builder.ToString();
    }
}
