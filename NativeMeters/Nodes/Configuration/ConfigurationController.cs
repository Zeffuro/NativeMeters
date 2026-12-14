using System;
using System.Linq;
using FFXIVClientStructs.FFXIV.Client.System.Input;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using NativeMeters.Nodes.Configuration.Meter;

namespace NativeMeters.Nodes.Configuration;

internal sealed class ConfigurationController(TabbedContentNode tabs)
{
    private readonly TabBarRadioButtonNode[] buttons = tabs.GetNodes<TabBarNode>().Single()
        .NavigationChildren.OfType<TabBarRadioButtonNode>().ToArray();
    private ScrollingNode<VerticalListNode>? page;
    private MeterManagementNode? meters;
    private nint lastFocus;
    private float lastContentHeight;
    private float lastViewportHeight;

    internal void ShowPage(ScrollingNode<VerticalListNode> area)
    {
        page = area;
        meters = null;
        lastFocus = 0;
    }

    internal void ShowMeters(MeterManagementNode management)
    {
        meters = management;
        page = null;
        lastFocus = 0;
    }

    internal unsafe void Update(AtkUnitBase* addon)
    {
        var manager = RaptureAtkUnitManager.Instance();
        if (manager == null || manager->FocusedAddon != addon || addon->ShouldIgnoreInputs()) return;

        var input = UIInputData.Instance();
        if (input == null) return;

        var shoulder = input->GamepadInputs.ButtonsPressed & (GamepadButtonsFlags.L1 | GamepadButtonsFlags.R1);
        if (shoulder is GamepadButtonsFlags.L1 or GamepadButtonsFlags.R1
            && (input->GamepadInputs.Buttons & (GamepadButtonsFlags.L2 | GamepadButtonsFlags.R2)) == 0)
        {
            var stage = AtkStage.Instance();
            if (stage == null || stage->AtkInputManager == null || stage->AtkInputManager->IsTextInputActive) return;

            foreach (var popup in addon->AdditionalFocusableNodes)
                if (popup.Value != null) return;

            SwitchTab(addon, shoulder == GamepadButtonsFlags.L1 ? -1 : 1);
            return;
        }

        var focus = addon->CursorTarget;
        if (focus == null) focus = addon->FocusNode;
        var area = page ?? meters?.EditorScroll;
        if (area == null || focus == null)
        {
            lastFocus = 0;
            return;
        }

        if (lastFocus == (nint)focus && lastContentHeight == area.ContentNode.Height
            && lastViewportHeight == area.ScrollingCollisionNode.Height) return;

        lastFocus = (nint)focus;
        lastContentHeight = area.ContentNode.Height;
        lastViewportHeight = area.ScrollingCollisionNode.Height;
        if (area.ScrollBarNode.ScrollMaxPosition > 0) Reveal(area, focus);
    }

    private unsafe void SwitchTab(AtkUnitBase* addon, int step)
    {
        var index = Array.FindIndex(buttons, button => button.IsSelected);
        if (index < 0) return;

        var next = buttons[(index + step + buttons.Length) % buttons.Length];
        tabs.SelectTab(next.String);
        addon->SetFocusNode(next.FocusNode, true);
    }

    private static unsafe void Reveal(ScrollingNode<VerticalListNode> area, AtkResNode* focus)
    {
        AtkResNode* content = area.ContentNode;
        var top = 0f;
        for (var node = focus; node != content; node = node->ParentNode)
        {
            if (node == null) return;
            top += node->Y;
        }

        var scroll = area.ScrollBarNode;
        var viewport = area.ScrollingCollisionNode.Height;
        var bottom = top + focus->Height;
        if (top < scroll.ScrollPosition)
            scroll.ScrollPosition = Math.Max(0, MathF.Floor(top) - 4);
        else if (bottom > scroll.ScrollPosition + viewport)
            scroll.ScrollPosition = Math.Min(scroll.ScrollMaxPosition, MathF.Ceiling(bottom - viewport) + 4);
    }
}
