using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

// A stand-in for the game screen, for previews of what a plugin draws in game (a radar, HUD windows, a bar): a
// rounded frame with a dusk-to-floor gradient, a small uppercase caption in the top-left corner, and, when `off`, the
// content faded with a note that the thing is turned off. The app draws its sketch with the draw list inside the
// returned area. Not a child window: it takes its room as one item.
//
//   var area = PreviewFrame.Begin("##radar-preview", new Vector2(w, h), "Game view (sample)", off: !radarOn);
//   ...draw into area.Min .. area.Max with ImGui.GetWindowDrawList()...
//   PreviewFrame.End(area);
public static class PreviewFrame
{
    public readonly record struct Area(Vector2 Min, Vector2 Max, bool Off, int Split)
    {
        public Vector2 Size => Max - Min;
        public Vector2 Center => (Min + Max) * 0.5f;
    }

    private static readonly uint Sky = Rgb(0x161c24);
    private static readonly uint Mid = Rgb(0x1e2631);
    private static readonly uint Floor = Rgb(0x2a3340);

    public static Area Begin(string id, Vector2 size, string? caption = null, bool off = false)
    {
        var avail = ImGui.GetContentRegionAvail();
        size = new Vector2(size.X > 0 ? size.X : avail.X, size.Y > 0 ? size.Y : avail.Y);
        var p = ImGui.GetCursorScreenPos();
        ImGui.Dummy(size);
        var dl = ImGui.GetWindowDrawList();
        var r = S(10);
        var mid = p.Y + size.Y * 0.4f;
        // a soft vertical gradient: sky into the floor, rounded like a card
        dl.AddRectFilled(p, p + size, Fade(Sky), r);
        dl.AddRectFilledMultiColor(new Vector2(p.X + r * 0.3f, p.Y + r), new Vector2(p.X + size.X - r * 0.3f, mid), Fade(Sky), Fade(Sky), Fade(Mid), Fade(Mid));
        dl.AddRectFilledMultiColor(new Vector2(p.X + r * 0.3f, mid), new Vector2(p.X + size.X - r * 0.3f, p.Y + size.Y - r), Fade(Mid), Fade(Mid), Fade(Floor), Fade(Floor));
        dl.AddRectFilled(new Vector2(p.X, p.Y + size.Y - r), p + size, Fade(Floor), r, ImDrawFlags.RoundCornersBottom);
        dl.AddRect(p, p + size, Fade(Stroke), r);
        if (caption is { Length: > 0 })
        {
            using (Fonts.PushSmall())
            {
                dl.AddText(p + new Vector2(S(Space.Md), S(Space.Sm)), Fade(Muted), caption.ToUpperInvariant());
            }
        }
        dl.PushClipRect(p, p + size, true);
        // everything drawn until End is faded when off: remember where it starts
        return new Area(p, p + size, off, dl.VtxBuffer.Size);
    }

    public static unsafe void End(Area area, string offNote = "Turned off. Shown here so you can see it.")
    {
        var dl = ImGui.GetWindowDrawList();
        if (area.Off)
        {
            // fade what was drawn since Begin to a third of its opacity
            for (var i = area.Split; i < dl.VtxBuffer.Size; i++)
            {
                var v = &dl.VtxBuffer.Data[i];
                var a = (v->Col >> 24) & 0xFF;
                v->Col = (v->Col & 0x00FFFFFF) | ((uint)(a * 0.3f) << 24);
            }
            using (Fonts.PushSmall())
            {
                var ts = ImGui.CalcTextSize(offNote);
                var at = new Vector2(area.Center.X - ts.X * 0.5f, area.Min.Y + S(Space.Sm));
                dl.AddRectFilled(at - new Vector2(S(8), S(3)), at + ts + new Vector2(S(8), S(3)), Fade(WithAlpha(Window, 0.85f)), S(6));
                dl.AddText(at, Fade(Fg), offNote);
            }
        }
        dl.PopClipRect();
    }
}
