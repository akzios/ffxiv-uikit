using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;
using System.IO;

namespace Noetic;

// Kit typefaces: Inter (body), Space Grotesk (headings) and IBM Plex Mono (numbers), all SIL OFL 1.1, embedded in the
// plugin assembly by Noetic.props. Each role is a separate Dalamud font handle; push one with `using`.
// Glyphs for the client language (e.g. Japanese names) are merged in from Dalamud's own fonts.
public sealed class Fonts : IDisposable
{
    public static Fonts? Instance { get; set; }

    // basic Latin + Latin-1, general punctuation (dashes, quotes, bullets), arrows, geometric shapes, check mark
    private static readonly ushort[] GlyphRanges = [0x0020, 0x00FF, 0x2000, 0x206F, 0x2190, 0x21FF, 0x25A0, 0x25FF, 0x2713, 0x2713, 0];

    public readonly IFontHandle Body;
    public readonly IFontHandle Strong;
    public readonly IFontHandle Small;
    public readonly IFontHandle SmallStrong;
    public readonly IFontHandle Mono;
    public readonly IFontHandle MonoLarge; // the big figure of a stat card
    public readonly IFontHandle Heading;
    public readonly IFontHandle Title;

    public Fonts(IFontAtlas atlas)
    {
        var regular = LoadResource("Inter-Regular.ttf");
        var semibold = LoadResource("Inter-SemiBold.ttf");
        var display = LoadResource("SpaceGrotesk-SemiBold.ttf");
        var mono = LoadResource("IBMPlexMono-Medium.ttf");
        var basePx = UiBuilder.DefaultFontSizePx;

        Body = Create(atlas, regular, basePx, "Noetic Inter");
        Strong = Create(atlas, semibold, basePx, "Noetic Inter SemiBold");
        Small = Create(atlas, regular, basePx * 0.86f, "Noetic Inter Small");
        SmallStrong = Create(atlas, semibold, basePx * 0.82f, "Noetic Inter SemiBold Small");
        Mono = Create(atlas, mono, basePx * 0.86f, "Noetic Plex Mono");
        MonoLarge = Create(atlas, mono, basePx * 1.36f, "Noetic Plex Mono Large");
        Heading = Create(atlas, display, basePx * 1.22f, "Noetic Space Grotesk");
        Title = Create(atlas, display, basePx * 1.5f, "Noetic Space Grotesk Title");
    }

    public void Dispose()
    {
        Body.Dispose();
        Strong.Dispose();
        Small.Dispose();
        SmallStrong.Dispose();
        Mono.Dispose();
        MonoLarge.Dispose();
        Heading.Dispose();
        Title.Dispose();
    }

    private static IFontHandle Create(IFontAtlas atlas, byte[] data, float sizePx, string name)
        => atlas.NewDelegateFontHandle(e => e.OnPreBuild(tk =>
        {
            var cfg = new SafeFontConfig { SizePx = sizePx, GlyphRanges = GlyphRanges };
            var font = tk.AddFontFromMemory(data, cfg, name);
            var extra = new SafeFontConfig { SizePx = sizePx, MergeFont = font };
            tk.AttachExtraGlyphsForDalamudLanguage(extra);
        }));

    private static byte[] LoadResource(string fileName)
    {
        var name = $"Noetic.Fonts.{fileName}";
        using var stream = typeof(Fonts).Assembly.GetManifestResourceStream(name)
            ?? throw new FileNotFoundException($"Embedded font resource '{name}' not found");
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return ms.ToArray();
    }

    // Convenience pushes; fall back to the current font when fonts are unavailable (returns a no-op).
    public static IDisposable PushBody() => Instance?.Body.Push() ?? Noop.Instance;
    public static IDisposable PushStrong() => Instance?.Strong.Push() ?? Noop.Instance;
    public static IDisposable PushSmall() => Instance?.Small.Push() ?? Noop.Instance;
    public static IDisposable PushSmallStrong() => Instance?.SmallStrong.Push() ?? Noop.Instance;
    public static IDisposable PushMono() => Instance?.Mono.Push() ?? Noop.Instance;
    public static IDisposable PushMonoLarge() => Instance?.MonoLarge.Push() ?? Noop.Instance;
    public static IDisposable PushHeading() => Instance?.Heading.Push() ?? Noop.Instance;
    public static IDisposable PushTitle() => Instance?.Title.Push() ?? Noop.Instance;

    private sealed class Noop : IDisposable
    {
        public static readonly Noop Instance = new();
        public void Dispose() { }
    }
}
