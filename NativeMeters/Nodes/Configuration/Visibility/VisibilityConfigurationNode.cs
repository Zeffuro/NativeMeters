using System;
using KamiToolKit.Controls.Builders;
using NativeMeters.Configuration.Persistence;
using NativeMeters.Localization;

namespace NativeMeters.Nodes.Configuration.Visibility;

internal static class VisibilityConfigurationNode
{
    public static IndentedListNode Build()
    {
        var config = System.Config.Visibility;
        var builder = new NodeBuilder<IndentedListNode>();
        var list = builder.Build();
        list.ItemSpacing = 2;
        list.CheckboxHeight = 18;

        builder.CategoryLabel(Loc.Get("VisibilityGeneral"), out var visibilityGeneralLabel);
        visibilityGeneralLabel.Height = 18;
        list.AddTab(1);
        Toggle("VisibilityWithHud", config.HideWithNativeUi, value => config.HideWithNativeUi = value);
        list.SubtractTab(1);

        builder.Spacer(ConfigurationLayout.SectionSpacing);
        builder.CategoryLabel(Loc.Get("VisibilityHideConditions"), out var visibilityHideConditionsLabel);
        visibilityHideConditionsLabel.Height = 18;
        list.AddTab(1);
        Toggle("VisibilityOutOfCombat", config.HideOutsideOfCombat, value => config.HideOutsideOfCombat = value);
        Toggle("VisibilityInCombat", config.HideInCombat, value => config.HideInCombat = value);
        Toggle("VisibilityGoldSaucer", config.HideInGoldSaucer, value => config.HideInGoldSaucer = value);
        Toggle("VisibilityFullHp", config.HideWhileFullHp, value => config.HideWhileFullHp = value);
        Toggle("VisibilityInDuty", config.HideWhenInDuty, value => config.HideWhenInDuty = value);
        Toggle("VisibilitySanctuary", config.HideInSanctuary, value => config.HideInSanctuary = value);
        Toggle("VisibilityPvp", config.HideInPvP, value => config.HideInPvP = value, Loc.Get("VisibilityPvpHelp"));
        Toggle("VisibilityPerforming", config.HideWhilePerforming, value => config.HideWhilePerforming = value);
        Toggle("VisibilityCutscene", config.HideInCutscene, value => config.HideInCutscene = value);
        Toggle("VisibilityCrafting", config.HideWhenCrafting, value => config.HideWhenCrafting = value);
        Toggle("VisibilityGathering", config.HideWhenGathering, value => config.HideWhenGathering = value);
        list.SubtractTab(1);

        builder.Spacer(ConfigurationLayout.SectionSpacing);
        builder.CategoryLabel(Loc.Get("VisibilityAlwaysConditions"), out var visibilityAlwaysConditionsLabel);
        visibilityAlwaysConditionsLabel.Height = 18;
        list.AddTab(1);
        Toggle("VisibilityAlwaysDuty", config.AlwaysShowWhenInDuty, value => config.AlwaysShowWhenInDuty = value);
        Toggle("VisibilityAlwaysDrawn", config.AlwaysShowWhenWeaponDrawn,
            value => config.AlwaysShowWhenWeaponDrawn = value);
        Toggle("VisibilityAlwaysParty", config.AlwaysShowWhileInParty, value => config.AlwaysShowWhileInParty = value);
        Toggle("VisibilityAlwaysPvp", config.AlwaysShowWhileInPvP, value => config.AlwaysShowWhileInPvP = value);
        Toggle("VisibilityAlwaysTarget", config.AlwaysShowWhileTargetExists,
            value => config.AlwaysShowWhileTargetExists = value);
        list.UpdateLayout();
        return list;

        void Toggle(string key, bool current, Action<bool> set, string? tooltip = null)
        {
            builder.Checkbox(Loc.Get(key), current, value =>
            {
                set(value);
                ConfigRepository.Save(System.Config);
            }, out var checkbox);
            if (tooltip != null) checkbox.TextTooltip = tooltip;
        }
    }
}
