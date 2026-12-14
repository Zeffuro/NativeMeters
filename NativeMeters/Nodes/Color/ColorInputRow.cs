using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using AetherBags.Nodes.Color;
using Dalamud.Utility;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.UI.Addons;
using KamiToolKit.UI.Nodes;
using NativeMeters.Nodes.Configuration;
using NativeMeters.Localization;

namespace NativeMeters.Nodes.Color;

public class ColorInputRow : ResNode, IConfigurationNavigationNode
{
    private static ColorPickerAddon? _sharedColorPickerAddon;
    private readonly LabelTextNode labelTextNode;
    private readonly ColorPreviewButtonNode colorPreview;
    private bool isEnabled = true;

    public ColorInputRow(float previewPadding = 6)
    {
        InitializeColorPicker();

        colorPreview = new ColorPreviewButtonNode(previewPadding) { Size = new Vector2(28) };
        labelTextNode = new LabelTextNode
        {
            TextFlags = TextFlags.AutoAdjustNodeSize,
            Position = new Vector2(28, 0),
            Height = 28,
        };

        colorPreview.OnClick = () =>
        {
            if (!IsEnabled) return;

            OpenSharedColorPicker(
                CurrentColor,
                DefaultColor,
                color => CurrentColor = color,
                () => !IsDisposed,
                OnColorConfirmed,
                OnColorPreviewed,
                OnColorCanceled);
        };

        colorPreview.AttachNode(this);
        labelTextNode.AttachNode(colorPreview);
    }

    public IEnumerable<ConfigurationNavigationTarget> GetNavigationTargets()
    {
        yield return ConfigurationNavigationTarget.From(colorPreview);
    }

    protected override void OnSizeChanged()
    {
        base.OnSizeChanged();
        if (Width <= 0 || Height <= 0) return;
        var previewSize = Math.Min(Height, 28.0f);
        ConfigurationLayout.SetSize(colorPreview,
            new Vector2(Math.Min(Width, previewSize + labelTextNode.Width), previewSize));
        labelTextNode.X = previewSize;
        labelTextNode.Height = Height;
    }

    public override bool IsVisible
    {
        get => base.IsVisible;
        set
        {
            base.IsVisible = value;
            colorPreview.IsVisible = value;
            labelTextNode.IsVisible = value;
        }
    }

    public bool IsEnabled
    {
        get => isEnabled;
        set
        {
            isEnabled = value;
            colorPreview.IsEnabled = value;
            colorPreview.Alpha = value ? 1.0f : 0.45f;
        }
    }

    public static void OpenSharedColorPicker(
        Vector4 currentColor,
        Vector4 defaultColor,
        Action<Vector4> applyColor,
        Func<bool> ownerIsAlive,
        Action<Vector4>? onColorConfirmed,
        Action<Vector4>? onColorPreviewed,
        Action<Vector4>? onColorCanceled)
    {
        InitializeColorPicker();

        var snapshot = currentColor;

        if (_sharedColorPickerAddon is not null)
        {
            _sharedColorPickerAddon.InitialColor = snapshot;
            _sharedColorPickerAddon.DefaultColor = defaultColor;
            _sharedColorPickerAddon.Toggle();

            _sharedColorPickerAddon.OnColorConfirmed = color =>
            {
                if (!ownerIsAlive()) return;
                applyColor(color);
                onColorConfirmed?.Invoke(color);
            };

            _sharedColorPickerAddon.OnColorPreviewed = color =>
            {
                if (!ownerIsAlive()) return;
                applyColor(color);
                onColorPreviewed?.Invoke(color);
            };

            _sharedColorPickerAddon.OnColorCancelled = () =>
            {
                if (!ownerIsAlive()) return;
                applyColor(snapshot);
                onColorCanceled?.Invoke(snapshot);
            };
        }
    }

    private static void InitializeColorPicker() {
        if (_sharedColorPickerAddon is not null) return;

        var (title, subtitle) = Loc.GetWindowHeader("WindowColorPicker");
        _sharedColorPickerAddon = new ColorPickerAddon {
            InternalName = "ColorPicker_NativeMeters",
            Title = title,
            Subtitle = subtitle is null ? null : subtitle,
        };
    }

    public static async ValueTask DisposeSharedColorPicker()
    {
        if (_sharedColorPickerAddon != null)
        {
            if (ThreadSafety.IsMainThread)
            {
                _sharedColorPickerAddon.Dispose();
            }
            else
            {
                await _sharedColorPickerAddon.DisposeAsync();
            }

            _sharedColorPickerAddon = null;
        }
    }

    public required string Label
    {
        get;
        set
        {
            field = value;
            labelTextNode.String = value;
            labelTextNode.Width = labelTextNode.GetTextDrawSize(false).X;
            OnSizeChanged();
        }
    }

    public required Vector4 CurrentColor
    {
        get;
        set
        {
            field = value;
            colorPreview.Color = value;
        }
    }

    public required Vector4 DefaultColor { get; set; }
    public Action<Vector4>? OnColorConfirmed { get; set; }
    public Action<Vector4>? OnColorCanceled { get; set; }
    public Action<Vector4>? OnColorPreviewed { get; set; }
}
