using System.Globalization;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Translations;

namespace CS2_SimpleAdmin.Menus;

internal static class MenuText
{
    internal static CultureInfo Language(CCSPlayerController player)
    {
        if (player.IsValid && CS2_SimpleAdmin.Instance.Config.MenuConfigs.PlayerLanguages
                ?.GetValueOrDefault(player.SteamID.ToString(CultureInfo.InvariantCulture)) is string language && language is "de" or "en")
            return CultureInfo.GetCultureInfo(language);
        return player.GetLanguage();
    }

    internal static string For(CCSPlayerController player, string key, string fallback)
    {
        using var culture = new WithTemporaryCulture(Language(player));
        var text = CS2_SimpleAdmin._localizer?[key];
        return text is { ResourceNotFound: false } ? text.Value : fallback;
    }

    // Only the label is translated. Commands keep the original configured value.
    internal static string Preset(CCSPlayerController player, string value) =>
        For(player, "sa_preset_" + value, value);
}
