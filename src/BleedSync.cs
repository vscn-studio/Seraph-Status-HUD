using System.Reflection;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;

namespace SeraphStatusHud;

// Progressive Bleeding 1.7.1 keeps its state in unsynchronized entity.Attributes.
// Only publish a small snapshot when the stacks or the configured rate change.
internal sealed class BleedSync(Entity owner) : EntityBehavior(owner)
{
    internal const string Key = "seraphstatushud:bleeding";
    private float elapsed;
    public override string PropertyName() => "seraphstatushud-bleeding";

    public override void OnGameTick(float dt)
    {
        elapsed += dt;
        if (elapsed < .25f) return;
        elapsed = 0;
        var stacks = entity.Alive && entity.Attributes.GetBool("progressivebleeding:active")
            ? entity.Attributes.GetInt("progressivebleeding:stacks") : 0;
        if (stacks <= 0) { Clear(); return; }

        var maxHealth = entity.WatchedAttributes.GetTreeAttribute("health")?.GetFloat("maxhealth") ?? 0;
        var rate = LossPerSecond(entity.GetBehavior("progressivebleeding"), maxHealth, stacks);
        var previous = entity.WatchedAttributes.GetTreeAttribute(Key);
        if (previous?.GetInt("stacks") == stacks && previous.GetFloat("hpPerSecond") == rate) return;
        var snapshot = new TreeAttribute();
        snapshot.SetInt("stacks", stacks);
        snapshot.SetFloat("hpPerSecond", rate);
        entity.WatchedAttributes[Key] = snapshot;
        entity.WatchedAttributes.MarkPathDirty(Key);
    }

    internal static float LossPerSecond(object? behavior, float maxHealth, int stacks)
    {
        // Read the live validated settings, including per-species adjustments.
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var config = behavior?.GetType().GetField("config", flags)?.GetValue(behavior);
        var profile = behavior?.GetType().GetField("profile", flags)?.GetValue(behavior);
        if (config?.GetType().GetProperty("DamagePercentPerStackPerSecond")?.GetValue(config) is not float percent ||
            profile?.GetType().GetProperty("DamageMultiplier")?.GetValue(profile) is not float multiplier ||
            maxHealth <= 0 || stacks <= 0) return -1;
        var rate = maxHealth * (percent / 100) * stacks * multiplier;
        return float.IsFinite(rate) && rate >= 0 ? rate : -1;
    }

    public override void OnEntityDeath(DamageSource source) => Clear();

    private void Clear()
    {
        if (!entity.WatchedAttributes.HasAttribute(Key)) return;
        entity.WatchedAttributes.RemoveAttribute(Key);
        entity.WatchedAttributes.MarkPathDirty(Key);
    }
}
