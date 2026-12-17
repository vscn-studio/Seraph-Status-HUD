using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.Server;

namespace SeraphStatusHud;

[Flags]
internal enum EnvironmentStatus { None = 0, Fire = 1, Smoke = 2, Bait = 4 }

public sealed class StatusServerSystem : ModSystem
{
    internal const string Key = "seraphstatushud:environment";
    private ICoreServerAPI? server;
    private long? listener;
    private bool bleeding;
    private OpttageReader? wildlife;
    private bool smokeWarning;

    public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Server;
    public override double ExecuteOrder() => 1.1;

    public override void StartServerSide(ICoreServerAPI api)
    {
        server = api;
        bleeding = api.ModLoader.IsModEnabled("progressivebleeding");
        api.Event.OnEntityLoaded += Attach;
        if (bleeding) api.Event.OnEntitySpawn += Attach;
        if (api.ModLoader.IsModEnabled("opttageia"))
            wildlife = OpttageReader.Bind(api.ModLoader.GetModSystem("OpttageIa.OpttageIaSystem")?.GetType().Assembly, api.Logger);
        listener = api.Event.RegisterGameTickListener(Refresh, 500);
    }

    private void Attach(Entity entity)
    {
        if (entity is not EntityAgent || entity is EntityPlayer) return;
        if (bleeding)
        {
            if (!entity.HasBehavior<BleedSync>()) entity.AddBehavior(new BleedSync(entity));
        }
        else if (entity.WatchedAttributes.HasAttribute(BleedSync.Key))
        {
            // Discard saved snapshots after Progressive Bleeding has been removed.
            entity.WatchedAttributes.RemoveAttribute(BleedSync.Key);
        }
    }

    private void Refresh(float dt)
    {
        if (server is not { } api) return;
        var world = api.World;
        wildlife?.Refresh(world.ElapsedMilliseconds);
        // Real Smoke 2.0 publishes this query for use on the server main thread only.
        var query = world.Config.GetBool("RealSmokeEnabled", true)
            ? api.ObjectCache.GetValueOrDefault("realsmoke:smokeAmountNear") as System.Func<double, double, double, double, int>
            : null;
        foreach (var player in world.AllOnlinePlayers)
        {
            if (player.Entity is not { } entity) continue;
            var status = EnvironmentStatus.None;
            if (entity.Alive && entity.Pos.Dimension == 0)
            {
                var pos = entity.Pos;
                status = wildlife?.Read(player.PlayerUID, pos.X, pos.Y, pos.Z) ?? EnvironmentStatus.None;
                if (query != null)
                {
                    try
                    {
                        var eye = entity.LocalEyePos;
                        if (query(pos.X + eye.X, pos.Y + eye.Y, pos.Z + eye.Z, .5) > 0)
                            status |= EnvironmentStatus.Smoke;
                    }
                    catch (Exception ex)
                    {
                        if (!smokeWarning) api.Logger.Warning("[seraphstatushud] Real Smoke query failed: {0}", ex.Message);
                        smokeWarning = true;
                    }
                }
            }
            Publish(entity.WatchedAttributes, status);
        }
    }

    internal static void Publish(SyncedTreeAttribute tree, EnvironmentStatus status)
    {
        if (tree.GetInt(Key) == (int)status) return;
        if (status == EnvironmentStatus.None) tree.RemoveAttribute(Key);
        else tree.SetInt(Key, (int)status);
        tree.MarkPathDirty(Key);
    }

    public override void Dispose()
    {
        if (server != null)
        {
            server.Event.OnEntityLoaded -= Attach;
            if (bleeding) server.Event.OnEntitySpawn -= Attach;
            if (listener is long id) server.Event.UnregisterGameTickListener(id);
            server = null;
            wildlife = null;
            listener = null;
        }
        base.Dispose();
    }
}
