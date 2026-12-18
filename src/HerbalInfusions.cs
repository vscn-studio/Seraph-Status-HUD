using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Icon = (string Id, string Texture, string Tooltip, bool Border, bool Sparkles);

namespace SeraphStatusHud;

// Herbal Infusions 1.47 stores the applied modifiers and absolute expiry in game hours.
internal static class HerbalInfusions
{
    internal const string ModId = "herbalinfusions";
    private const string Prefix = "seraphstatushud:herbal-";
    internal const string Art = "seraphstatushud:textures/gui/status/herbalinfusions/";
    private static readonly string[] Ids = [
        "wilddaisy", "horsetail", "cowparsley", "heather", "mugwort", "catmint",
        "goldenpoppy", "cornflower", "edelweiss", "licorice", "fennel", "resin", "mushroom",
        "wood-oak", "wood-birch", "wood-maple", "wood-acacia", "wood-baldcypress",
        "wood-redwood", "wood-ebony", "wood-walnut", "wood-purpleheart", "wood-pine",
        "wood-kapok", "wood-larch", "round"
    ];

    // Check both sources in the player's language before falling back to English.
    private static string? Translate(string modKey, string hudKey, params object[] args)
    {
        string? Lookup(ITranslationService language)
        {
            var text = language.GetIfExists(ModId + ":" + modKey, args);
            return string.IsNullOrWhiteSpace(text) ? language.GetIfExists(Prefix + hudKey, args) : text;
        }

        var current = Lang.CurrentLocale;
        var result = Lookup(Lang.AvailableLanguages[current]);
        return result ?? (current == Lang.DefaultLocale ? null : Lookup(Lang.AvailableLanguages[Lang.DefaultLocale]));
    }

    internal static Icon[] Read(ITreeAttribute? buffs, double now, float intoxication = 0)
    {
        List<Icon>? active = null;
        // Intoxication is a vanilla player attribute, independent of the timed buff tree.
        // The deep stage follows Herbal Infusions 1.47's default drink penalty threshold.
        if (float.IsFinite(intoxication) && intoxication > 0)
        {
            var stage = intoxication >= .8f ? "drunk-deep" : "drunk";
            active = [(stage, Art + stage + ".png", Lang.Get(Prefix + stage), false, false)];
        }
        if (buffs == null) return active?.ToArray() ?? [];
        foreach (var id in Ids)
        {
            var buff = buffs.GetTreeAttribute(id);
            if (buff == null) continue;
            var minutes = Math.Ceiling((buff.GetDouble("until") - now) * 60 - 1e-8);
            if (!double.IsFinite(minutes) || minutes <= 0) continue;

            var title = Translate("buff-" + id, id) ?? id;
            var stat = buff.GetString("stat")?.ToLowerInvariant();
            var value = buff.GetFloat("value");
            if (!string.IsNullOrEmpty(stat) && float.IsFinite(value))
            {
                var amount = buff.GetBool("flat") ? value.ToString("+0.##;-0.##;0")
                    : (value * 100).ToString("+0.##;-0.##;0") + "%";
                var key = "stat-" + stat;
                var change = Translate(key, key, amount) ?? stat + " " + amount;
                title += "\n" + change;
            }
            var tip = title + "\n" + Lang.Get(Prefix + "remaining", minutes);
            (active ??= []).Add((id, Art + id + ".png", tip, false, false));
        }
        return active?.ToArray() ?? [];
    }
}
