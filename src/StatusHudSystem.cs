using Vintagestory.API.Client;
using Vintagestory.API.Common;
using PublishIcons = System.Action<string, (string Id, string Texture, string Tooltip, bool Border, bool Sparkles)[]>;

namespace SeraphStatusHud;

public sealed class StatusHudSystem : ModSystem
{
    internal const string PublishKey = "seraphstatushud:publish-v1";
    private ICoreClientAPI? api;
    private StatusIconsHud? hud;
    private long? listener;

    public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Client;

    public override void StartClientSide(ICoreClientAPI api)
    {
        this.api = api;
        hud = new StatusIconsHud(api);
        api.ObjectCache[PublishKey] = (PublishIcons)hud.Publish;
        api.Event.LevelFinalize += Open;
        api.Event.LeaveWorld += Reset;
    }

    private void Open()
    {
        hud?.TryOpen(false);
        if (listener != null || api?.ModLoader == null || hud == null) return;
        var adapters = new ExternalStatusIcons(api, hud);
        listener = api.Event.RegisterGameTickListener(adapters.Refresh, 250);
    }

    private void Reset()
    {
        if (listener is long id) api?.Event.UnregisterGameTickListener(id);
        listener = null;
        hud?.Reset();
    }

    public override void Dispose()
    {
        if (api != null)
        {
            if (listener is long id) api.Event.UnregisterGameTickListener(id);
            listener = null;
            api.Event.LevelFinalize -= Open;
            api.Event.LeaveWorld -= Reset;
            api.ObjectCache.Remove(PublishKey);
            hud?.Dispose();
            hud = null;
            api = null;
        }
        base.Dispose();
    }
}
