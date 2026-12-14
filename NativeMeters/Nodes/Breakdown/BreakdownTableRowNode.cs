using System;
using System.Numerics;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Layout;
using KamiToolKit.UI.Nodes.Simplified;
using NativeMeters.Localization;
using NativeMeters.Models;
using NativeMeters.Models.Breakdown;
using NativeMeters.Nodes.Configuration;
using NativeMeters.Tags.Formatting;

namespace NativeMeters.Nodes.Breakdown;

public sealed class BreakdownTableRowNode : ResNode
{
    private static readonly NumericFormatter Formatter = new();

    private readonly SimpleNineGridNode contributionBar;
    private readonly IconImageNode actionIcon;
    private readonly HorizontalListNode cells;
    private readonly TextNode[] cellTexts;
    private readonly BreakdownTableLayout layout;

    public const float RowHeight = 26f;
    private const float IconSize = 22f;
    public const float ActionTextOffset = 30f;

    public BreakdownTableRowNode(BreakdownTableLayout layout)
    {
        this.layout = layout;

        contributionBar = new SimpleNineGridNode
        {
            TexturePath = "ui/uld/ToolTipS.tex",
            TextureCoordinates = Vector2.Zero,
            TextureSize = new Vector2(32.0f, 24.0f),
            TopOffset = 10,
            BottomOffset = 10,
            LeftOffset = 15,
            RightOffset = 15,
            Position = new Vector2(0, 0),
            Size = new Vector2(0, RowHeight),
            Color = new Vector4(0.85f, 0.85f, 0.95f, 0.25f),
            AddColor = new Vector3(1f, 1f, 1f),
            IsVisible = false,
        };
        contributionBar.AttachNode(this);

        actionIcon = new IconImageNode
        {
            Position = new Vector2(2, (RowHeight - IconSize) / 2),
            Size = new Vector2(IconSize, IconSize),
            FitTexture = true,
        };
        actionIcon.AttachNode(this);

        cells = BreakdownTableCells.Build(layout, RowHeight, false, out cellTexts);
        cells.AttachNode(this);
        Height = RowHeight;
    }

    public void SetData(ActionStatView action, bool isDamageMode, double contributionPct = 0)
    {
        var actionName = action.ActionName;
        var actionIconId = action.ActionIconId;

        if (actionName.Equals("attack", StringComparison.OrdinalIgnoreCase))
        {
            actionName = Loc.Get("BreakdownAttack");
            actionIconId = 101;
        }

        LayoutVisibilityScope.SetVisible(actionIcon, actionIconId > 0);
        if (actionIconId > 0) actionIcon.IconId = actionIconId;

        LayoutVisibilityScope.SetVisible(contributionBar, contributionPct > 0);
        if (contributionPct > 0)
        {
            float barWidth = (float)(Math.Min(1.0, contributionPct / 100.0) * Width);
            contributionBar.Size = new Vector2(Math.Max(30, barWidth), RowHeight);
        }

        var visible = layout.VisibleColumns;
        for (int i = 0; i < visible.Count && i < cellTexts.Length; i++)
        {
            cellTexts[i].String = visible[i].Key switch
            {
                "Action" => actionName,
                "Hits" => action.Hits.ToString(),
                "Crit" => action.Hits > 0 ? Loc.Format("BreakdownPercent", (int)Math.Round(action.CritHits * 100.0 / action.Hits)) : "-",
                "DH" => action.Hits > 0 ? Loc.Format("BreakdownPercent", (int)Math.Round(action.DirectHits * 100.0 / action.Hits)) : "-",
                "Pct" => isDamageMode
                    ? (action.DamagePercent > 0 ? Loc.Format("BreakdownDecimalPercent", action.DamagePercent) : "-")
                    : (action.HealingPercent > 0 ? Loc.Format("BreakdownDecimalPercent", action.HealingPercent) : "-"),
                "Total" => isDamageMode
                    ? Formatter.Format(action.TotalDamage, "", "k", 1)
                    : Formatter.Format(action.TotalHealing, "", "k", 1),
                "PerSec" => isDamageMode
                    ? (action.DamagePerSecond > 0 ? Formatter.Format(action.DamagePerSecond, "", "", 0) : "0")
                    : (action.HealingPerSecond > 0 ? Formatter.Format(action.HealingPerSecond, "", "", 0) : "0"),
                "Max" => action.MaxHit > 0 ? Formatter.Format(action.MaxHit, "", "k", 1) : "-",
                "Active" => action.ActiveSpan.TotalSeconds > 0 ? $"{action.ActiveSpan:m\\:ss}" : "-",
                "Overheal" => action.OverHeal > 0 ? Loc.Format("BreakdownDecimalPercent", action.OverHeal) : "-",
                _ => "",
            };
        }
    }

    protected override void OnSizeChanged()
    {
        base.OnSizeChanged();
        if (cells.Width != Width) cells.Width = Width;
    }
}
