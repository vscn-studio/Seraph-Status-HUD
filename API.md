# Seraph Status HUD client API

This API is available to client-side mods when `seraphstatushud` is installed. Providers do not reference its assembly. They exchange only standard .NET types through the client object cache.

## Discovering the publisher

Look up `seraphstatushud:publish-v1` in the client object cache. If the key is absent, skip the update. The callback has this signature.

```csharp
Action<string, (string Id, string Texture, string Tooltip, bool Border, bool Sparkles)[]>
```

The first argument is the publishing mod's ID. Each tuple contains a provider-local status ID, a Vintage Story asset location, localized tooltip text, a border request and a sparkle request.

```csharp
using Vintagestory.API.Client;
using Icon = (string Id, string Texture, string Tooltip, bool Border, bool Sparkles);

static void Publish(ICoreClientAPI api, bool active, string tooltip)
{
    if (api.ObjectCache.GetValueOrDefault("seraphstatushud:publish-v1")
        is not Action<string, Icon[]> publish) return;

    Icon[] icons = active
        ? [("cold", "mymod:textures/gui/cold.png", tooltip, false, false)]
        : [];
    publish("mymod", icons);
}
```

Call the publisher on the client main thread, after the client world is ready. Resolve the callback when publishing so the provider can handle HUD load order and optional installation. The callback is removed when the HUD system is disposed.

## Update and clear semantics

- Each call replaces the complete icon list for that mod ID. Include every active icon on each update.
- Publish an empty array when no statuses remain, on world leave, or when the provider stops. The HUD clears all providers on world leave.
- Mod IDs must be nonempty and cannot contain `:`. Empty status IDs and texture locations are ignored.
- Duplicate status IDs in one submission keep the first entry. Status IDs are scoped by mod ID, so two providers may use the same ID.
- Providers are displayed in ordinal mod ID order. Icons retain their order within each provider.
- Repeated identical snapshots are ignored. Tooltip-only changes update hover text without rebuilding icon textures.

## Textures and tooltips

Place PNG files in the provider's normal mod assets and refer to them using a location such as `mymod:textures/gui/cold.png`. A transparent 48 × 48 PNG is recommended. Texture load errors are logged and that image is skipped.

Tooltip text should already be localized by the provider. Newlines are supported. An empty tooltip is allowed. The HUD wraps tooltip text in its standard panel.

`Border` requests an orange-red outline. `Sparkles` requests subtle white glints. For backward-compatible Seraph artwork, the HUD suppresses `Border` for provider ID `vsslssmod`. Herbal Infusions artwork supplies its own markers and submits both flags as false.

## Lifecycle guidance

Register provider updates after world initialization and refresh them when status or localized tooltip text changes. Clear the provider's list when the player dies or becomes unavailable. Stop scheduled refresh listeners and publish an empty list when leaving the world. Do not retain the delegate beyond the client's world or system lifetime.
