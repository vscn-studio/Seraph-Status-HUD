using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace SeraphStatusHud;

/// <summary>Wrap only our own text, including CJK with no spaces; preserve inline color tags.</summary>
internal static class TooltipText
{
    internal const int PanelWidth = 300;
    internal static string Panel(string text, CairoFont font)
    {
        const double unscaledWidth = PanelWidth - 16;
        try
        {
            // CairoFont.GetTextExtents resets the font and allocates native font
            // options on every character. Set up one isolated measuring context.
            using var surface = new Cairo.ImageSurface(Cairo.Format.Argb32, 1, 1);
            using var context = new Cairo.Context(surface);
            using var options = new Cairo.FontOptions { Antialias = Cairo.Antialias.Subpixel };
            context.SetFontSize(font.UnscaledFontsize * Math.Max(.1, RuntimeEnv.GUIScale));
            context.SelectFontFace(font.Fontname, font.Slant, font.FontWeight);
            context.FontOptions = options;
            return WrapLines(text, unscaledWidth, value => context.TextExtents(value).XAdvance);
        }
        catch (Exception) { return WrapApprox(text, unscaledWidth, font.UnscaledFontsize); }
    }

    private static string WrapApprox(string text, double unscaledWidth, double fontSize)
        => WrapLines(text, unscaledWidth, value => ApproximateWidth(value, fontSize));

    private static string WrapLines(string text, double unscaledWidth, Func<string, double> measure)
    {
        var result = new StringBuilder();
        var line = "";
        var space = false;
        var width = unscaledWidth * Math.Max(.1, RuntimeEnv.GUIScale);
        bool Fits(string value) => measure(value) <= width - 2;
        void Break()
        {
            if (result.Length > 0 && result[^1] != '\n') result.Append('\n');
            line = ""; space = false;
        }
        foreach (Match token in Regex.Matches(text.Replace("\r", ""), @"<[^>]+>|\n|[^\S\n]+|[A-Za-z0-9_.,%/+−°℃-]+|[\uD800-\uDBFF][\uDC00-\uDFFF]|[^\s]"))
        {
            var value = token.Value;
            if (value[0] == '<') { result.Append(value); continue; }
            if (value == "\n") { Break(); continue; }
            if (string.IsNullOrWhiteSpace(value)) { space = line.Length > 0; continue; }
            var prefix = space ? " " : "";
            var fits = Fits(line + prefix + value);
            if (line.Length > 0 && !fits) { Break(); prefix = ""; fits = Fits(value); }
            // Measure whole words first to avoid unnecessary Cairo calls.
            if (fits)
            {
                result.Append(prefix).Append(value); line += prefix + value;
                space = false; continue;
            }
            var elements = StringInfo.GetTextElementEnumerator(prefix + value);
            while (elements.MoveNext())
            {
                var character = elements.GetTextElement();
                if (line.Length > 0 && !Fits(line + character)) Break();
                if (line.Length == 0 && character == " ") continue;
                result.Append(character); line += character;
            }
            space = false;
        }
        return result.ToString().Trim();
    }

    private static double ApproximateWidth(string value, double fontSize)
    {
        var width = 0d;
        var elements = StringInfo.GetTextElementEnumerator(value);
        while (elements.MoveNext())
        {
            var element = elements.GetTextElement();
            if (element.Length == 0 || element[0] == '<') continue;
            var rune = element.EnumerateRunes().FirstOrDefault();
            if (rune.Value == 0) continue;
            width += rune.Value >= 0x2E80 || rune.Value is >= 0x1F000 and <= 0x1FAFF
                ? fontSize
                : fontSize * .56;
        }
        return width;
    }
}
