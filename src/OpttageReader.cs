using System.Collections;
using System.Reflection;
using Vintagestory.API.Common;

namespace SeraphStatusHud;

// Opttage IA 0.9.3 owns both the fire index and the confirmed bait list.
// Never scan blocks, change AI tasks or infer bait from inventory contents.
internal sealed class OpttageReader
{
    private delegate bool NearFire(double x, double y, double z, double radius,
        out double fireX, out double fireZ, bool includeOtherFires);

    private readonly ILogger logger;
    private readonly FieldInfo? config, perception, fear, radius, otherFires, baitEnabled, meatEnabled;
    private readonly FieldInfo? kind, owner, until, portions, removed;
    private readonly NearFire? near;
    private readonly IEnumerable? baits;
    private readonly object? meat;
    private readonly HashSet<string> owners = new(StringComparer.Ordinal);
    private double fireRadius;
    private bool includeOthers, warned;

    internal static OpttageReader? Bind(Assembly? assembly, ILogger logger)
    {
        if (assembly == null) return null;
        try { return new OpttageReader(assembly, logger); }
        catch (Exception ex)
        {
            logger.Warning("[seraphstatushud] Cannot bind Opttage IA: {0}", ex.Message);
            return null;
        }
    }

    private OpttageReader(Assembly assembly, ILogger logger)
    {
        this.logger = logger;
        Type? Find(string name) => assembly.GetType("OpttageIa." + name);
        config = Find("Mundo")?.GetField("Config");
        FieldInfo? Setting(string name) => config?.FieldType.GetField(name);
        perception = Setting("Percepcion");
        fear = Setting("MiedoFogatas");
        radius = Setting("MiedoFogatasRadio");
        otherFires = Setting("MiedoFuegosOtros");
        baitEnabled = Setting("Cebos");
        meatEnabled = Setting("CebosCarne");
        var index = Find("Fogatas")?.GetField("Indice")?.GetValue(null);
        var byRef = typeof(double).MakeByRefType();
        var query = index?.GetType().GetMethod("HayCerca",
            [typeof(double), typeof(double), typeof(double), typeof(double), byRef, byRef, typeof(bool)]);
        if (query?.ReturnType == typeof(bool)) near = query.CreateDelegate<NearFire>(index);

        baits = Find("Cebos")?.GetField("lista", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null) as IEnumerable;
        var bait = Find("CeboConocido");
        kind = bait?.GetField("Tipo");
        owner = bait?.GetField("Jugador");
        until = bait?.GetField("VenceMs");
        portions = bait?.GetField("Porciones");
        removed = bait?.GetField("FueraIndice");
        if (kind?.FieldType.IsEnum == true) Enum.TryParse(kind.FieldType, "Carne", out meat);
    }

    // At most 128 entries in 0.9.3. Collect owners once per tick for all players.
    internal void Refresh(long now)
    {
        owners.Clear();
        fireRadius = 0;
        try
        {
            var settings = config?.GetValue(null);
            if (settings == null || perception?.GetValue(settings) is not true) return;
            if (fear?.GetValue(settings) is true && radius?.GetValue(settings) is double r && double.IsFinite(r))
                fireRadius = r;
            includeOthers = otherFires?.GetValue(settings) is true;
            if (baits == null || meat == null || baitEnabled?.GetValue(settings) is not true ||
                meatEnabled?.GetValue(settings) is not true) return;
            foreach (var item in baits)
            {
                if (item != null && meat.Equals(kind?.GetValue(item)) && removed?.GetValue(item) is false &&
                    until?.GetValue(item) is long end && end > now && portions?.GetValue(item) is int count && count > 0 &&
                    owner?.GetValue(item) is string { Length: > 0 } uid)
                    owners.Add(uid);
            }
        }
        catch (Exception ex) { owners.Clear(); Warn(ex); }
    }

    internal EnvironmentStatus Read(string uid, double x, double y, double z)
    {
        var status = owners.Contains(uid) ? EnvironmentStatus.Bait : EnvironmentStatus.None;
        try
        {
            if (fireRadius > 0 && near != null && near(x, y, z, fireRadius, out _, out _, includeOthers))
                status |= EnvironmentStatus.Fire;
        }
        catch (Exception ex) { Warn(ex); }
        return status;
    }

    private void Warn(Exception ex)
    {
        if (!warned) logger.Warning("[seraphstatushud] Opttage IA query failed: {0}", ex.Message);
        warned = true;
    }
}
