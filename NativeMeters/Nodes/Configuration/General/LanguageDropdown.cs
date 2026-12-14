using System;
using NativeMeters.Localization;
using KamiToolKit.Core.Enums;

namespace NativeMeters.Nodes.Configuration.General;

internal static class LanguageDropdown
{
    private const string UseGameLanguage = "Game";

    internal static ConfigurationRowNode Create(Action<string?> changeLanguage)
    {
        var row = ConfigurationRowNode.Create(Loc.Get("GeneralLanguage"));
        row.Combo<string>([UseGameLanguage, .. Loc.LanguageChoices], Loc.LanguageOverride ?? UseGameLanguage,
            choice => changeLanguage(choice == UseGameLanguage ? null : choice),
            choice => GetLabel(choice), node => node.LayoutFill = LayoutFill.Disabled);
        return row.Build();
    }

    private static string GetLabel(string language) => language switch
    {
        "English" => "English",
        "Japanese" => "日本語",
        "German" => "Deutsch",
        "French" => "Français",
        "Korean" => "한국어 (KO)",
        "ChineseSimplified" => "简体中文 (CN)",
        "TraditionalChinese" => "繁體中文 (TC)",
        _ => Loc.Get("GeneralLanguageGame"),
    };
}
