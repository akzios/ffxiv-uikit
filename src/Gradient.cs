using System.Numerics;
using Dalamud.Bindings.ImGui;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

// Gradients, always built from one color fading to itself at zero alpha (so the fade never darkens through black).
// Use the theme's accent so a color theme changes every gradient; danger, safe and role colors stay flat.
public static class Gradient
{
    private static uint Clear(uint color) => color & 0x00FFFFFFu;

    // Top color to bottom color.
    public static void Vertical(ImDrawListPtr dl, Vector2 min, Vector2 max, uint top, uint bottom)
        => dl.AddRectFilledMultiColor(min, max, top, top, bottom, bottom);

    // Left color to right color.
    public static void Horizontal(ImDrawListPtr dl, Vector2 min, Vector2 max, uint left, uint right)
        => dl.AddRectFilledMultiColor(min, max, left, right, right, left);

    // `color` at the top, clear at the bottom (under a chart line, inside a bar).
    public static void FadeDown(ImDrawListPtr dl, Vector2 min, Vector2 max, uint color) => Vertical(dl, min, max, color, Clear(color));

    // A soft glow of `color` from the top-left corner of a box, gone by `reach` of its size. Inset by `inset` (the
    // box's corner radius) so it stays inside rounded corners.
    public static void CornerGlow(ImDrawListPtr dl, Vector2 min, Vector2 max, uint color, float inset, float reach = 0.6f)
    {
        var a = min + new Vector2(inset * 0.5f);
        var b = min + (max - min) * reach;
        var c = Clear(color);
        dl.AddRectFilledMultiColor(a, b, color, c, c, c);
    }

    // A one-pixel line along a top edge, clear at both ends and `color` in the middle: a card's lit edge.
    public static void EdgeLine(ImDrawListPtr dl, float x0, float x1, float y, uint color)
    {
        var mid = (x0 + x1) * 0.5f;
        var c = Clear(color);
        Horizontal(dl, new Vector2(x0, y), new Vector2(mid, y + 1f), c, color);
        Horizontal(dl, new Vector2(mid, y), new Vector2(x1, y + 1f), color, c);
    }

    // The primary button's sheen: the accent brightened toward the right, drawn over a button that is already filled.
    public static void Sheen(ImDrawListPtr dl, Vector2 min, Vector2 max, float rounding, float strength = 0.18f)
    {
        dl.PushClipRect(new Vector2(min.X + rounding, min.Y), new Vector2(max.X - rounding * 0.4f, max.Y), true);
        Horizontal(dl, min, max, 0x00FFFFFFu, Rgb(0xffffff, strength));
        dl.PopClipRect();
    }
}
