namespace SeraphStatusHud;

internal static class StatusIconLayout
{
    internal const double Size = 48, Pitch = 54, Margin = 14, Gap = 10, DefaultTop = 80;
    internal readonly record struct Obstacle(double X, double Y, double Width, double Height);
    internal readonly record struct Placement(int Columns, double Width, double Height, double Top,
        double RightMargin, double IconSize)
    {
        internal bool Visible => Columns > 0;
        internal double CellPitch => IconSize + Pitch - Size;
    }

    private static readonly int[] Sizes = [48, 40, 32, 24, 16, 12];

    // Work in GUI units. Preserve the normal two-column strip whenever it fits.
    internal static Placement Place(int count, double screenWidth, double screenHeight, List<Obstacle> obstacles)
    {
        if (count <= 0 || !double.IsFinite(screenWidth) || !double.IsFinite(screenHeight)) return default;
        foreach (var size in Sizes)
        {
            var right = screenWidth - Margin;
            var placement = Fit(count, right, DefaultTop, screenHeight, size, obstacles);
            if (placement.Visible) return placement;

            // If moving down hits the hotbar, try the space beside the minimap or sidebar.
            // Every possible rightmost fit touches the screen margin or an obstacle's left edge.
            placement = Fit(count, right, Margin, screenHeight, size, obstacles);
            if (placement.Visible) return placement;
            var best = default(Placement);
            foreach (var obstacle in obstacles)
            {
                if (!Valid(obstacle)) continue;
                var edge = obstacle.X - Gap - 2;
                if (edge >= right || edge < Margin + size || best.Visible && screenWidth - edge >= best.RightMargin) continue;
                var candidate = Fit(count, edge, DefaultTop, screenHeight, size, obstacles);
                if (!candidate.Visible) candidate = Fit(count, edge, Margin, screenHeight, size, obstacles);
                if (candidate.Visible) best = candidate with { RightMargin = screenWidth - edge };
            }
            if (best.Visible) return best;
        }
        // A full-screen map can cover every available slot.
        return default;
    }

    private static bool Valid(Obstacle b) => b.Width > 0 && b.Height > 0
        && double.IsFinite(b.X + b.Y + b.Width + b.Height);

    private static Placement Fit(int count, double right, double start, double screenHeight,
        double size, List<Obstacle> obstacles)
    {
        const double spacing = Pitch - Size;
        var pitch = size + spacing;
        var maxCols = Math.Min(count, (int)Math.Floor((right - Margin + spacing) / pitch));
        var maxRows = (int)Math.Floor((screenHeight - Margin - start + spacing) / pitch);
        if (maxCols < 1 || maxRows < 1 || (long)maxRows * maxCols < count) return default;
        var minCols = Math.Max(Math.Min(2, maxCols), (int)Math.Ceiling(count / (double)maxRows));
        for (var columns = minCols; columns <= maxCols; columns++)
        {
            var width = columns * pitch - spacing;
            var height = Math.Ceiling(count / (double)columns) * pitch - spacing;
            var left = right - width;
            var top = start;
            while (top + height <= screenHeight - Margin)
            {
                var previous = top;
                foreach (var obstacle in obstacles)
                {
                    if (!Valid(obstacle)) continue;
                    if (left - 2 < obstacle.X + obstacle.Width && right + 2 > obstacle.X
                        && top < obstacle.Y + obstacle.Height + Gap && top + height > obstacle.Y - Gap)
                        top = obstacle.Y + obstacle.Height + Gap;
                }
                if (top == previous) return new(columns, width, height, top, Margin, size);
            }
        }
        return default;
    }

    internal static double Shake(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds < 0) return 0;
        var phase = seconds % 5;
        return phase >= .9 ? 0 : 2 * Math.Sin(phase / .9 * Math.PI) * Math.Sin(phase * Math.PI * 8);
    }
}
