using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.GameContent;

namespace SeraphStatusHud;

internal sealed class StatusIconsHud(ICoreClientAPI api) : HudElement(api)
{
    private readonly record struct Icon(string Key, string Texture, string Tooltip, bool Border, bool Sparkles);
    private readonly SortedDictionary<string, Icon[]> sources = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ImageSurface> statusArt = [];
    private readonly HashSet<string> missingArt = [];
    private readonly List<StatusIconLayout.Obstacle> statusObstacles = new(32);
    private readonly IconSparkles sparkles = new(api);
    private Icon[] icons = [];
    private bool layoutDirty;
    private int statusColumns;
    private double iconSize;
    private double composedScale, statusAnimationTime;

    public override bool Focusable => false;
    public override double InputOrder => 1;
    public override bool ShouldReceiveKeyboardEvents() => false;
    public override void OnMouseDown(MouseEvent args) { }
    public override void OnMouseUp(MouseEvent args) { }
    public override void OnMouseMove(MouseEvent args)
    {
        if (SingleComposer is not { Enabled: true }) return;
        var handled = args.Handled;
        base.OnMouseMove(args);
        args.Handled = handled;
    }

    // Each call replaces only this provider's icons. Keep display order within each mod.
    internal void Publish(string modId, (string Id, string Texture, string Tooltip, bool Border, bool Sparkles)[] entries)
    {
        if (string.IsNullOrWhiteSpace(modId) || modId.Contains(':')) return;
        if (entries is not { Length: > 0 })
        {
            if (!sources.Remove(modId)) return;
        }
        else
        {
            // Earlier survival publishers requested a frame on every warning icon.
            var allowBorder = modId != "vsslssmod";
            var next = entries.Where(e => !string.IsNullOrWhiteSpace(e.Id) && !string.IsNullOrWhiteSpace(e.Texture))
                .DistinctBy(e => e.Id)
                .Select(e => new Icon(modId + ":" + e.Id, e.Texture, e.Tooltip ?? "", allowBorder && e.Border, e.Sparkles)).ToArray();
            if (sources.TryGetValue(modId, out var previous) && next.AsSpan().SequenceEqual(previous)) return;
            sources[modId] = next;
        }

        var old = icons;
        icons = sources.Values.SelectMany(group => group).ToArray();
        if (icons.Any(i => !old.Any(o => o.Key == i.Key))) statusAnimationTime = 0;
        if (!icons.Any(i => i.Sparkles)) sparkles.Reset();
        if (icons.Length != old.Length) layoutDirty = true;
        for (var i = 0; !layoutDirty && i < icons.Length; i++)
        {
            var icon = icons[i];
            if (old[i] == icon) continue;
            if (old[i] with { Tooltip = icon.Tooltip } != icon) layoutDirty = true;
            else SingleComposer.GetHoverText("icon-help-" + icon.Key).SetNewText(Hover(icon));
        }
        if (icons.Length == 0 && SingleComposer != null) SingleComposer.Enabled = false;
    }

    private static string Hover(Icon icon) => TooltipText.Panel(icon.Tooltip, CairoFont.WhiteDetailText());

    private void ComposeStatusIcons(StatusIconLayout.Placement placement)
    {
        var oldComposer = SingleComposer;
        // RightTop would cause the native coordinates HUD to move below us in turn.
        var composer = capi.Gui.CreateCompo("seraphstatushud-icons",
            ElementBounds.Fixed(EnumDialogArea.RightFixed, 0, 0, placement.Width, placement.Height)
                .WithFixedAlignmentOffset(-placement.RightMargin, placement.Top));
        for (var slot = 0; slot < icons.Length; slot++)
        {
            var icon = icons[slot];
            var bounds = ElementBounds.Fixed(slot % statusColumns * placement.CellPitch,
                slot / statusColumns * placement.CellPitch, iconSize, iconSize);
            composer.AddDynamicCustomDraw(bounds, (ctx, _, b) => DrawStatusIcon(ctx, b, icon), "icon-" + icon.Key)
                .AddHoverText(Hover(icon), CairoFont.WhiteDetailText(), TooltipText.PanelWidth, bounds.FlatCopy(), "icon-help-" + icon.Key);
        }
        SingleComposer = composer.Compose();
        layoutDirty = false;
        oldComposer?.Dispose();
    }

    private void DrawStatusIcon(Context ctx, ElementBounds bounds, Icon icon)
    {
        if (!statusArt.TryGetValue(icon.Texture, out var surface))
        {
            if (missingArt.Contains(icon.Texture)) return;
            try
            {
                surface = GuiElement.getImageSurfaceFromAsset(capi, new AssetLocation(icon.Texture));
                statusArt.Add(icon.Texture, surface);
            }
            catch (Exception ex)
            {
                missingArt.Add(icon.Texture);
                capi.Logger.Warning("[seraphstatushud] Cannot load {0} for {1}: {2}", icon.Texture, icon.Key, ex.Message);
                return;
            }
        }
        ctx.Save();
        ctx.Scale(bounds.InnerWidth / surface.Width, bounds.InnerHeight / surface.Height);
        ctx.SetSourceSurface(surface, 0, 0);
        ctx.Paint();
        if (icon.Border)
        {
            ctx.SetSourceRGBA(1, .36, .15, .95);
            ctx.LineWidth = 1.5; ctx.Rectangle(1, 1, surface.Width - 2, surface.Height - 2); ctx.Stroke();
        }
        ctx.Restore();
    }

    internal void PositionStatusIcons(float deltaTime)
    {
        var count = icons.Length;
        if (count == 0) return;
        var scale = Math.Max(.1, RuntimeEnv.GUIScale);
        statusObstacles.Clear();
        // Read actual visible bounds: supports map resizing/moving and other native HUD dialogs.
        foreach (var dialog in capi.Gui.OpenedGuis)
        {
            if (ReferenceEquals(dialog, this) || !dialog.IsOpened()
                || dialog.DialogType != EnumDialogType.HUD && dialog is not GuiDialogWorldMap) continue;
            var obstacle = dialog.SingleComposer;
            if (obstacle is not { Enabled: true }) continue;
            var b = obstacle.Bounds;
            statusObstacles.Add(new(b.renderX / scale, b.renderY / scale, b.OuterWidth / scale, b.OuterHeight / scale));
        }
        var placement = StatusIconLayout.Place(count, capi.Render.FrameWidth / scale, capi.Render.FrameHeight / scale, statusObstacles);
        if (!placement.Visible)
        {
            if (SingleComposer != null) SingleComposer.Enabled = false;
            return;
        }
        if (layoutDirty || statusColumns != placement.Columns || iconSize != placement.IconSize || composedScale != scale)
        {
            statusColumns = placement.Columns;
            iconSize = placement.IconSize;
            composedScale = scale;
            ComposeStatusIcons(placement);
        }
        SingleComposer.Enabled = true;
        var bounds = SingleComposer.Bounds;
        var hovering = bounds.PointInside(capi.Input.MouseX, capi.Input.MouseY);
        var paused = capi.IsGamePaused;
        if (!paused && !hovering && float.IsFinite(deltaTime)) statusAnimationTime += Math.Clamp(deltaTime, 0, .1f);
        var offsetX = -placement.RightMargin + (paused || hovering ? 0 : StatusIconLayout.Shake(statusAnimationTime));
        if (bounds.fixedOffsetX == offsetX && bounds.fixedOffsetY == placement.Top) return;
        bounds.fixedOffsetX = offsetX; bounds.fixedOffsetY = placement.Top;
        // Move existing textures and their hitboxes together. Never redraw/recompose for animation.
        bounds.MarkDirtyRecursive(); bounds.CalcWorldBounds();
    }

    public override void OnRenderGUI(float deltaTime)
    {
        PositionStatusIcons(deltaTime);
        if (SingleComposer is not { Enabled: true }) return;
        base.OnRenderGUI(deltaTime);
        var advanced = false;
        foreach (var icon in icons)
        {
            if (!icon.Sparkles) continue;
            if (!advanced) { sparkles.Advance(deltaTime, capi.IsGamePaused); advanced = true; }
            var bounds = SingleComposer.GetElement("icon-" + icon.Key).Bounds;
            capi.Render.GlPushMatrix();
            try { capi.Render.GlTranslate(0, 0, -150); sparkles.Render(bounds); }
            finally { capi.Render.GlPopMatrix(); }
        }
    }

    internal void Reset()
    {
        TryClose();
        Composers.ClearComposers();
        sources.Clear();
        icons = [];
        sparkles.Reset();
        sparkles.Dispose();
        foreach (var surface in statusArt.Values) surface.Dispose();
        statusArt.Clear();
        missingArt.Clear();
    }

    public override void Dispose()
    {
        Reset();
        base.Dispose();
    }
}
