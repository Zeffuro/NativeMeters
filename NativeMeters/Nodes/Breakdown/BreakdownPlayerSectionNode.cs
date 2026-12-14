using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Layout;
using KamiToolKit.UI.Nodes.Parts;
using KamiToolKit.UI.Nodes.Simplified;
using NativeMeters.Configuration;
using NativeMeters.Extensions;
using NativeMeters.Localization;
using NativeMeters.Models;
using NativeMeters.Models.Breakdown;
using NativeMeters.Nodes.Configuration;
using NativeMeters.Services;
using NativeMeters.Tags.Formatting;

namespace NativeMeters.Nodes.Breakdown;

public sealed class BreakdownPlayerSectionNode : VerticalListNode
{
    public const float RowIndent = 8.0f;
    private const float HeaderHeight = 50.0f;
    private static readonly NumericFormatter Formatter = new();

    public bool IsCollapsed { get; private set; } = true;
    public Action<bool>? OnToggle { get; set; }
    public string CombatantKey { get; private set; } = string.Empty;

    private readonly SimpleNineGridNode headerBackgroundNode;
    private readonly CollisionNode headerCollisionNode;
    private readonly ImageNode toggleArrowNode;
    private readonly IconImageNode jobIconNode;
    private readonly GridNode labels;
    private readonly TextNode headerNameText;
    private readonly TextNode primaryStatText;
    private readonly VerticalListNode bodyNode;

    private readonly List<BreakdownTableRowNode> rowPool = new();
    private readonly BreakdownTableLayout tableLayout;

    public unsafe BreakdownPlayerSectionNode(BreakdownTableLayout tableLayout)
    {
        this.tableLayout = tableLayout;
        headerBackgroundNode = new SimpleNineGridNode
        {
            TexturePath = "ui/uld/ListItemB.tex",
            TextureSize = new Vector2(48.0f, 28.0f),
            TextureCoordinates = new Vector2(0.0f, 24.0f),
            NodeFlags = NodeFlags.Visible | NodeFlags.Enabled,
            TopOffset = 10,
            BottomOffset = 10,
            LeftOffset = 15,
            RightOffset = 15,
        };
        headerBackgroundNode.AttachNode(this);

        headerCollisionNode = new CollisionNode
        {
            NodeFlags = NodeFlags.Visible | NodeFlags.Enabled | NodeFlags.HasCollision | NodeFlags.RespondToMouse,
        };
        headerCollisionNode.AttachNode(this);
        headerCollisionNode.AddEvent(AtkEventType.MouseUp, OnClickEvent);

        toggleArrowNode = new ImageNode
        {
            Position = new Vector2(3, 10),
            PartId = (ushort)(IsCollapsed ? 1 : 0)
        };
        toggleArrowNode.AddPart([
            new Part { TexturePath = "ui/uld/ListItemB.tex", TextureCoordinates = new Vector2(24.0f, 0.0f), Size = new Vector2(24.0f, 24.0f) },
            new Part { TexturePath = "ui/uld/ListItemB.tex", TextureCoordinates = new Vector2(0.0f, 0.0f), Size = new Vector2(24.0f, 24.0f) },
        ]);
        toggleArrowNode.AttachNode(this);

        jobIconNode = new IconImageNode
        {
            Position = new Vector2(24, 10),
            Size = new Vector2(24, 24),
            FitTexture = true,
            IsVisible = true,
        };
        jobIconNode.AttachNode(this);

        var header = new NodeBuilder<TwoLineGridNode>();
        header.Text(string.Empty, out headerNameText, text =>
            {
                text.FontSize = 14;
                text.TextFlags = TextFlags.Edge | TextFlags.Ellipsis;
                text.AlignmentType = AlignmentType.Left;
            })
            .Text(string.Empty, out primaryStatText, text =>
            {
                text.FontSize = 12;
                text.TextFlags = TextFlags.Edge | TextFlags.Ellipsis;
                text.AlignmentType = AlignmentType.Left;
                text.TextColor = new Vector4(0.8f, 0.8f, 0.8f, 1f);
            });
        labels = header.Build();
        labels.Position = new Vector2(52, 5);
        labels.Height = 40;
        labels.AttachNode(this);

        bodyNode = new VerticalListNode
        {
            LayoutFill = LayoutFill.Disabled,
            StretchWidth = true,
            FitContents = true,
            ItemSpacing = 1,
            IsVisible = false,
        };
        LayoutFill = LayoutFill.Disabled;
        FirstItemSpacing = HeaderHeight;
        Alignment = VerticalListAlignment.Right;
        FitContents = true;
        AddNode(bodyNode);
    }

    private unsafe void OnClickEvent(AtkEventListener* thisPtr, AtkEventType eventType, int eventParam, AtkEvent* atkEvent, AtkEventData* atkEventData)
    {
        atkEvent->SetEventIsHandled();
        OnToggle?.Invoke(IsCollapsed);
    }

    public void SetCollapsed(bool isCollapsed)
    {
        IsCollapsed = isCollapsed;
        toggleArrowNode.PartId = (ushort)(IsCollapsed ? 1 : 0);
        bodyNode.IsVisible = !IsCollapsed;
    }

    public void SetData(Combatant combatant, BreakdownTab tab, double encounterDuration)
    {
        CombatantKey = GetCombatantKey(combatant);
        headerNameText.String = GetDisplayName(combatant);
        headerNameText.TextColor = combatant.GetColor(ColorMode.Job);

        var iconId = combatant.GetIconId();
        LayoutVisibilityScope.SetVisible(jobIconNode, iconId > 0);
        if (iconId > 0) jobIconNode.IconId = iconId;

        switch (tab)
        {
            case BreakdownTab.Damage:
                var uptimePct = combatant.ActiveTime.HasValue && encounterDuration > 0
                    ? combatant.ActiveTime.Value.TotalSeconds / encounterDuration * 100.0 : 0;
                var critPct = combatant.Swings > 0 ? combatant.Crithits * 100.0 / combatant.Swings : 0;
                var dhPct = combatant.Hits > 0 ? combatant.DirectHitCount * 100.0 / combatant.Hits : 0;
                primaryStatText.String = Loc.Format("BreakdownDamageStats",
                    Formatter.Format(combatant.ENCDPS, "", "", 0), critPct, dhPct, uptimePct);
                break;
            case BreakdownTab.Healing:
                var healUp = combatant.ActiveTime.HasValue && encounterDuration > 0
                    ? combatant.ActiveTime.Value.TotalSeconds / encounterDuration * 100.0 : 0;
                var critHealPct = combatant.Heals > 0 ? combatant.Critheals * 100.0 / combatant.Heals : 0;
                var ohPct = combatant.Healed > 0 ? combatant.OverHeal * 100.0 / combatant.Healed : 0;
                primaryStatText.String = Loc.Format("BreakdownHealingStats",
                    Formatter.Format(combatant.ENCHPS, "", "", 0), critHealPct, ohPct, healUp);
                break;
        }

        if (!IsCollapsed)
        {
            PopulateActions(combatant, tab);
            bodyNode.UpdateLayout();
        }
        UpdateLayout();
    }

    public static string GetCombatantKey(Combatant combatant)
        => $"{combatant.Name}|{combatant.Job.RowId}";

    public static string GetDisplayName(Combatant combatant) => GetDisplayName(combatant, localized: true);

    internal static string GetDisplayName(Combatant combatant, bool localized)
    {
        if (combatant.Name.Equals("Limit Break", StringComparison.OrdinalIgnoreCase))
            return localized ? Loc.Get("HudLimitBreak") : combatant.Name;

        if (System.Config.General.PrivacyMode)
        {
            var jobName = localized ? GameNames.JobName(combatant.Job) : combatant.Job.NameEnglish.ToString();
            if (string.IsNullOrEmpty(jobName)) jobName = combatant.Name;
            return combatant.PrivacyIndex.HasValue ? $"{jobName} {combatant.PrivacyIndex.Value}" : jobName;
        }

        if (System.Config.General.ReplaceYou && combatant.Name.Equals("YOU", StringComparison.OrdinalIgnoreCase))
        {
            return Service.ObjectTable.LocalPlayer?.Name.TextValue ?? "YOU";
        }

        return combatant.Name;
    }

    private void PopulateActions(Combatant combatant, BreakdownTab tab)
    {
        foreach (var tableRowNode in rowPool)
        {
            tableRowNode.IsVisible = false;
        }

        if (combatant.ActionBreakdownList == null || combatant.ActionBreakdownList.Count == 0)
        {
            return;
        }

        bool isDamageMode = tab == BreakdownTab.Damage;

        var actions = isDamageMode
            ? combatant.ActionBreakdownList.Where(a => a.TotalDamage > 0).OrderByDescending(a => a.TotalDamage).ToList()
            : combatant.ActionBreakdownList.Where(a => a.TotalHealing > 0).OrderByDescending(a => a.TotalHealing).ToList();

        long maxValue = actions.Count > 0
            ? (isDamageMode ? actions[0].TotalDamage : actions[0].TotalHealing)
            : 1;

        while (rowPool.Count < actions.Count)
        {
            var row = new BreakdownTableRowNode(tableLayout) { IsVisible = false };
            rowPool.Add(row);
            bodyNode.AddNode(row);
        }

        for (int i = 0; i < actions.Count; i++)
        {
            var row = rowPool[i];
            row.IsVisible = true;

            long val = isDamageMode ? actions[i].TotalDamage : actions[i].TotalHealing;
            double barPct = maxValue > 0 ? val * 100.0 / maxValue : 0;
            row.SetData(actions[i], isDamageMode, barPct);
        }
    }

    protected override void OnSizeChanged()
    {
        if (headerBackgroundNode.Width != Width)
        {
            headerBackgroundNode.Size = headerCollisionNode.Size = new Vector2(Width, HeaderHeight);
            labels.Width = Math.Max(0, Width - labels.X - RowIndent);
            bodyNode.Width = Math.Max(0, Width - RowIndent);
        }

        base.OnSizeChanged();
    }
}
