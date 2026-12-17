using System.Reflection;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Icon = (string Id, string Texture, string Tooltip, bool Border, bool Sparkles);

namespace SeraphStatusHud;

internal sealed class ExternalStatusIcons(ICoreClientAPI api, StatusIconsHud hud)
{
    private readonly bool herbs = api.ModLoader.IsModEnabled(HerbalInfusions.ModId);
    private readonly bool downed = api.ModLoader.IsModEnabled("downed");
    private readonly AlcoholSettings? alcohol = AlcoholSettings.Load(api.ModLoader);
    private readonly SmokeReader? smoke = api.ModLoader.IsModEnabled("smokescent")
        ? new SmokeReader(api.ModLoader.GetModSystem("SmokeScent.SmokeScentMod"), api.Logger) : null;
    private bool alternate;

    internal void Refresh(float dt)
    {
        var player = api.World.Player;
        var tree = player?.Entity is { Alive: true } entity ? entity.WatchedAttributes : null;
        // The server publishes the target's state even without a client copy of Progressive Bleeding.
        var target = tree == null ? null : player?.CurrentEntitySelection?.Entity;
        hud.Publish("progressivebleeding", ReadBleeding(target is EntityAgent { Alive: true } and not EntityPlayer
            ? target.WatchedAttributes.GetTreeAttribute(BleedSync.Key) : null));
        if (downed) hud.Publish("downed", ReadDowned(tree));
        alternate = !alternate;
        if (!alternate && tree != null) return;
        if (alcohol != null) hud.Publish("slowtox", ReadAlcohol(tree, alcohol));
        if (herbs) hud.Publish(HerbalInfusions.ModId, tree == null ? [] :
            HerbalInfusions.Read(tree.GetTreeAttribute(HerbalInfusions.ModId), api.World.Calendar.TotalHours,
                alcohol == null ? tree.GetFloat("intoxication") : 0));
        var synced = (EnvironmentStatus)(tree?.GetInt(StatusServerSystem.Key) ?? 0);
        hud.Publish("smokescent", tree == null ? [] :
            smoke?.Read(player!, tree, synced) ?? ReadSmoke(false, false, false, synced));
    }

    private static Icon Make(string mod, string id, string tip) =>
        (id, $"seraphstatushud:textures/gui/status/{mod}/{id}.png", tip, false, false);

    private static string Text(string id, params object[] args) => Lang.Get("seraphstatushud:" + id, args);

    internal static Icon[] ReadBleeding(ITreeAttribute? state)
    {
        var stacks = state?.GetInt("stacks") ?? 0;
        if (stacks <= 0) return [];
        var id = stacks == 1 ? "light" : stacks == 2 ? "moderate" : "heavy";
        var tip = Text("bleeding-" + id, stacks);
        var rate = state!.GetFloat("hpPerSecond", -1);
        if (rate >= 0 && float.IsFinite(rate)) tip += "\n" + Text("bleeding-rate", rate.ToString("0.####"));
        return [Make("progressivebleeding", id, tip)];
    }

    internal static Icon[] ReadDowned(ITreeAttribute? tree)
    {
        if (tree == null || !tree.GetBool("downed") || tree.GetBool("downeddied")) return [];
        var phase = tree.GetInt("downedphase");
        var seconds = tree.GetInt("downedSecondsLeft", -1);
        var id = phase switch { 0 => "rescuable", 1 or 2 => "near-death", _ => "passed-out" };
        var tip = Text("downed-" + id);
        if (phase == 2) tip += "\n" + Text("downed-deciding");
        else if (seconds >= 0) tip += "\n" + Text("downed-seconds", seconds);
        return [Make("downed", id, tip)];
    }

    internal sealed record AlcoholSettings(float Medium = .6f, float Excess = 1.2f)
    {
        internal static AlcoholSettings? Load(IModLoader loader)
        {
            if (!loader.IsModEnabled("slowtox")) return null;
            var type = loader.GetModSystem("SlowTox.SlowToxSystem")?.GetType().Assembly.GetType("SlowTox.Config.ModConfig");
            var config = type?.GetProperty("Instance")?.GetValue(null);
            var settings = config?.GetType().GetProperty("Intoxication")?.GetValue(config);
            object? Value(string key) => settings?.GetType().GetProperty(key)?.GetValue(settings);
            if (Value("Enabled") is false) return null;
            return new(Value("WalkSpeedPenaltyIntoxBeginApply") as float? ?? .6f,
                Value("OverintoxicationThreshold") as float? ?? 1.2f);
        }
    }

    internal static Icon[] ReadAlcohol(ITreeAttribute? tree, AlcoholSettings settings)
    {
        if (tree == null) return [];
        var amount = tree.GetFloat("intoxication");
        if (!float.IsFinite(amount) || amount < 0) return [];
        var stats = tree.GetTreeAttribute("stats");
        float Modifier(string name, string source = "intoxicated") =>
            stats?.GetTreeAttribute(name)?.GetFloat(source) ?? 0;
        var icons = new List<Icon>();
        void Add(string id, params object[] args) => icons.Add(Make("slowtox", id, Text("slowtox-" + id, args)));
        if (amount > 0)
        {
            var level = amount >= settings.Excess ? "overintoxicated" :
                amount >= settings.Medium ? "drunk-medium" : "drunk-light";
            Add(level, amount.ToString("0.###"));
        }
        else if (tree.GetFloat("slowtox:newToxins") <= 0 && tree.GetFloat("slowtox:digestingToxins") <= 0)
        {
            // 5.1.0 models habitual tolerance, but has no withdrawal debuff.
            var tolerance = Modifier("slowtox:tolerance", "habitualTolerance");
            if (float.IsFinite(tolerance) && tolerance > 1) Add("abstinence", tolerance.ToString("0.####"));
        }
        var strength = Modifier("miningSpeedMul");
        var speed = Modifier("walkspeed");
        if (float.IsFinite(strength) && strength > 0) Add("benefit", (strength * 100).ToString("0.##"));
        if (float.IsFinite(speed) && speed < 0) Add("penalty", (-speed * 100).ToString("0.##"));
        return icons.ToArray();
    }

    // Use Smoke and Scent's own tests if its bottom-right icons are switched off.
    // Otherwise reuse the cached result of its firepit scan.
    internal sealed class SmokeReader
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
        private readonly object? system;
        private readonly FieldInfo? hudField, showIcons, fire, meat;
        private readonly object? config;
        private readonly Type? state;
        private readonly System.Func<bool>? nearFire;
        private readonly System.Func<IPlayer, bool>? hasMeat, hasCarcass;
        private readonly ILogger logger;
        private bool warned;

        internal SmokeReader(object? mod, ILogger logger)
        {
            this.logger = logger;
            system = mod;
            if (mod == null) return;
            var type = mod.GetType();
            state = type.Assembly.GetType("SmokeScent.SmokeScentState");
            hudField = type.GetField("hud", Fields);
            fire = hudField?.FieldType.GetField("nearFire", Fields);
            meat = hudField?.FieldType.GetField("hasMeat", Fields);
            config = type.GetField("ClientConfig", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null);
            showIcons = config?.GetType().GetField("ShowHudIcons");
            var scan = type.GetMethod("IsNearLitFirepitClient", Fields, Type.EmptyTypes);
            if (scan?.ReturnType == typeof(bool)) nearFire = scan.CreateDelegate<System.Func<bool>>(mod);
            System.Func<IPlayer, bool>? Check(string name)
            {
                var method = type.GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic, [typeof(IPlayer)]);
                return method?.ReturnType == typeof(bool) ? method.CreateDelegate<System.Func<IPlayer, bool>>() : null;
            }
            hasMeat = Check("PlayerHasRawMeatOwn");
            hasCarcass = Check("PlayerHasButcheringCarcassOwn");
        }

        internal Icon[] Read(IPlayer player, ITreeAttribute tree, EnvironmentStatus synced = EnvironmentStatus.None)
        {
            bool near = false, carrying = false;
            try
            {
                var original = hudField?.GetValue(system);
                var cached = original != null && showIcons?.GetValue(config) is not false;
                bool Enabled(string key) => state?.GetField(key)?.GetValue(null) is true;
                near = cached ? fire?.GetValue(original) is true :
                    Enabled("RepelEnabled") && nearFire?.Invoke() == true;
                carrying = cached ? meat?.GetValue(original) is true :
                    Enabled("MeatEnabled") && (hasMeat?.Invoke(player) == true ||
                        Enabled("CarcassEnabled") && hasCarcass?.Invoke(player) == true);
            }
            catch (Exception ex)
            {
                // Keep the synced smoke effect and retry the optional mod's local checks next tick.
                if (!warned) logger.Warning("[seraphstatushud] Smoke and Scent check failed: {0}", ex.Message);
                warned = true;
            }
            return ReadSmoke(near, tree.GetBool("smokescent_smoky"), carrying, synced);
        }
    }

    internal static Icon[] ReadSmoke(bool near, bool smoky, bool meat, EnvironmentStatus synced = EnvironmentStatus.None)
    {
        if (!near && !smoky && !meat && synced == EnvironmentStatus.None) return [];
        var icons = new List<Icon>();
        void Add(string id, bool original, EnvironmentStatus flag, string alternateText)
        {
            var active = (synced & flag) != 0;
            if (!original && !active) return;
            var tip = original ? Text("smokescent-" + id) : "";
            if (active) tip += (original ? "\n" : "") + Text(alternateText);
            icons.Add(Make("smokescent", id, tip));
        }
        Add("campfire", near, EnvironmentStatus.Fire, "opttageia-fire");
        Add("smoky", smoky, EnvironmentStatus.Smoke, "realsmoke-exposure");
        Add("meat-scent", meat, EnvironmentStatus.Bait, "opttageia-bait");
        return icons.ToArray();
    }
}
