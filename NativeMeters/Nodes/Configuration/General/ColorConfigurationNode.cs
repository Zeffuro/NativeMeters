using System;
using System.Linq;
using System.Numerics;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using Lumina.Excel.Sheets;
using NativeMeters.Configuration.Persistence;
using NativeMeters.Localization;
using NativeMeters.Models;
using NativeMeters.Nodes.Color;
using NativeMeters.Services;

namespace NativeMeters.Nodes.Configuration.General;

public sealed class ColorConfigurationNode : ConfigurationScrollingAreaNode
{
    public ColorConfigurationNode() : base(5, BuildColors()) { }

    private static ConfigurationPageNode BuildColors()
    {
        var config = System.Config.General;
        var builder = new NodeBuilder<ConfigurationPageNode>();
        builder.CategoryLabel(Loc.Get("ColorsRole"), out var colorsRoleLabel);
        colorsRoleLabel.Height = 18;

        var roleDefinitions = new (RoleType Role, string Label, Vector4 Current, Vector4 Default, Action<Vector4> Setter)[]
        {
            (RoleType.Tank, Loc.Get("ColorsTanks"), config.TankColor, new Vector4(0.18f, 0.43f, 0.71f, 1.0f), c => config.TankColor = c),
            (RoleType.Healer, Loc.Get("ColorsHealers"), config.HealerColor, new Vector4(0.18f, 0.58f, 0.18f, 1.0f), c => config.HealerColor = c),
            (RoleType.DPS, Loc.Get("ColorsDps"), config.DpsColor, new Vector4(0.62f, 0.16f, 0.16f, 1.0f), c => config.DpsColor = c),
            (RoleType.Other, Loc.Get("ColorsOther"), config.OtherColor, JobColorMaps.DefaultColors[0], c => config.OtherColor = c)
        };

        foreach (var role in roleDefinitions)
        {
            AddColor(new RoleIconNode { Role = role.Role }, role.Label, role.Current, role.Default, role.Setter);
        }

        builder.Spacer(ConfigurationLayout.SectionSpacing).CategoryLabel(Loc.Get("ColorsJob"), out var colorsJobLabel);
        colorsJobLabel.Height = 18;
        var jobs = Service.DataManager.GetExcelSheet<ClassJob>()
            .Where(classJob => classJob.JobIndex > 0 && classJob.Role != 0)
            .OrderBy(GetJobPriority)
            .ThenBy(j => j.RowId)
            .ToList();

        foreach (var job in jobs)
        {
            var jobId = job.RowId;
            var icon = new IconImageNode
            {
                Size = new Vector2(24),
                IconId = JobIconMaps.GetIcon(jobId, JobIconType.Default),
                FitTexture = true,
            };
            AddColor(icon, GameNames.JobName(job),
                config.JobColors.TryGetValue(jobId, out var current) ? current : config.OtherColor,
                JobColorMaps.DefaultColors.TryGetValue(jobId, out var fallback) ? fallback : config.OtherColor,
                color => config.JobColors[jobId] = color);
        }

        return builder.Build();

        void AddColor(NodeBase icon, string label, Vector4 current, Vector4 fallback, Action<Vector4> set)
        {
            var inset = (24 - icon.Width) / 2;
            icon.Y = (24 - icon.Height) / 2;
            var input = new ColorInputRow(previewPadding: 3)
            {
                Size = new Vector2(300, 24),
                Label = label,
                DefaultColor = fallback,
                CurrentColor = current,
                OnColorConfirmed = color =>
                {
                    set(color);
                    ConfigRepository.Save(System.Config);
                },
                OnColorPreviewed = set,
                OnColorCanceled = set,
            };

            builder.HorizontalList(row => row
                .Spacer(8 + inset)
                .AddNode(icon)
                .Spacer(6 + inset)
                .AddNode(input), layout =>
                {
                    layout.FitHeight = false;
                    layout.Height = 24;
                    layout.LayoutFill = LayoutFill.Disabled;
                });
        }
    }

    private static int GetJobPriority(ClassJob job)
    {
        if (job.RowId == 36) return 6; // Blue Mage

        return job.Role switch
        {
            1 => 1, // Tank
            4 => 2, // Healer
            2 => 3, // Melee
            3 => job.PrimaryStat == 4 ? 5 : 4,
            _ => 7,
        };
    }
}
