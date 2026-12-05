using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

// Gradients, always built from one color fading to itself at zero alpha (so the fade never darkens through black).
// Use the theme's accent so a color theme changes every gradient; danger, safe and role colors stay flat.
// Accent fills (bars, meters, columns) shade along the accent's ramp: AccentDeep where they start, AccentText at their tip.
public static class Gradient
{
    // One color of a multi-stop gradient, at `At` (0..1) along it.
    public readonly record struct Stop(float At, uint Color);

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

    // Recolors everything drawn since vertex `first` with a linear gradient from `from` (stops at 0) to `to` (stops at
    // 1), screen positions. Each vertex keeps its own alpha (antialiased edges stay soft), multiplied by the stop's.
    // Draw any shape, then shade it: rounded rects, arcs, paths, text.
    //
    //   var first = dl.VtxBuffer.Size;
    //   dl.AddRectFilled(min, max, 0xFFFFFFFF, S(6));
    //   Gradient.Shade(dl, first, min, new Vector2(min.X, max.Y), [new(0, top), new(1, bottom)]);
    public static unsafe void Shade(ImDrawListPtr dl, int first, Vector2 from, Vector2 to, ReadOnlySpan<Stop> stops)
    {
        if (stops.IsEmpty)
        {
            return;
        }
        var axis = to - from;
        var len2 = MathF.Max(1e-4f, axis.LengthSquared());
        for (var i = first; i < dl.VtxBuffer.Size; i++)
        {
            var v = &dl.VtxBuffer.Data[i];
            var t = Math.Clamp(Vector2.Dot(v->Pos - from, axis) / len2, 0f, 1f);
            var c = At(stops, t);
            var a = (v->Col >> 24) * (c >> 24) / 255u;
            v->Col = (c & 0x00FFFFFFu) | (a << 24);
        }
    }

    // The color of a gradient at `t` (0..1). Stops are in order of `At`.
    public static uint At(ReadOnlySpan<Stop> stops, float t)
    {
        if (t <= stops[0].At)
        {
            return stops[0].Color;
        }
        for (var i = 1; i < stops.Length; i++)
        {
            if (t <= stops[i].At)
            {
                var a = stops[i - 1];
                var b = stops[i];
                return Mix(a.Color, b.Color, (t - a.At) / MathF.Max(1e-4f, b.At - a.At));
            }
        }
        return stops[^1].Color;
    }

    // A filled box (optionally rounded) shaded top to bottom, or left to right with `horizontal`, through `stops`.
    public static void Rect(ImDrawListPtr dl, Vector2 min, Vector2 max, ReadOnlySpan<Stop> stops, float rounding = 0f,
        ImDrawFlags corners = ImDrawFlags.RoundCornersAll, bool horizontal = false)
    {
        var first = dl.VtxBuffer.Size;
        dl.AddRectFilled(min, max, 0xFFFFFFFFu, rounding, rounding > 0 ? corners : ImDrawFlags.None);
        Shade(dl, first, min, horizontal ? new Vector2(max.X, min.Y) : new Vector2(min.X, max.Y), stops);
    }

    // An arc stroke of `thickness` around `center` from angle `a0` to `a1` (radians, 0 = right, clockwise), shaded
    // along `direction` across the circle's bounding box ((1, 1): top-left to bottom-right), with rounded ends.
    public static void Arc(ImDrawListPtr dl, Vector2 center, float radius, float a0, float a1, float thickness,
        ReadOnlySpan<Stop> stops, Vector2? direction = null, bool roundCaps = true, int segments = 48)
    {
        var d = direction ?? Vector2.One;
        var half = new Vector2(radius + thickness * 0.5f);
        // the axis through the box: the corner `d` points away from to the corner it points to
        var from = center - half * d;
        var to = center + half * d;
        var first = dl.VtxBuffer.Size;
        dl.PathArcTo(center, radius, a0, a1, segments);
        dl.PathStroke(0xFFFFFFFFu, ImDrawFlags.None, thickness);
        if (roundCaps)
        {
            dl.AddCircleFilled(center + radius * new Vector2(MathF.Cos(a0), MathF.Sin(a0)), thickness * 0.5f, 0xFFFFFFFFu, 16);
            dl.AddCircleFilled(center + radius * new Vector2(MathF.Cos(a1), MathF.Sin(a1)), thickness * 0.5f, 0xFFFFFFFFu, 16);
        }
        Shade(dl, first, from, to, stops);
    }

    // The axis of a CSS linear-gradient at `degrees` across a box (0: bottom to top, 90: left to right, 135: top-left to
    // bottom-right), as the `from` and `to` that Shade takes: the line's length is CSS's, so corners land on 0 and 1.
    public static (Vector2 From, Vector2 To) Axis(Vector2 min, Vector2 max, float degrees)
    {
        var a = degrees * MathF.PI / 180f;
        var dir = new Vector2(MathF.Sin(a), -MathF.Cos(a));
        var size = max - min;
        var half = (MathF.Abs(size.X * dir.X) + MathF.Abs(size.Y * dir.Y)) * 0.5f;
        var c = (min + max) * 0.5f;
        return (c - dir * half, c + dir * half);
    }

    // A filled box (optionally rounded) shaded along a CSS angle (135: top-left to bottom-right) through `stops`.
    public static void Rect(ImDrawListPtr dl, Vector2 min, Vector2 max, float degrees, ReadOnlySpan<Stop> stops, float rounding = 0f,
        ImDrawFlags corners = ImDrawFlags.RoundCornersAll)
    {
        var first = dl.VtxBuffer.Size;
        dl.AddRectFilled(min, max, 0xFFFFFFFFu, rounding, rounding > 0 ? corners : ImDrawFlags.None);
        var (from, to) = Axis(min, max, degrees);
        Shade(dl, first, from, to, stops);
    }

    // A chart bar: rounded by `top` at its top corners and by `bottom` at its foot (CSS 5px 5px 2px 2px), shaded top
    // to bottom through `stops`. The radii shrink to fit a short bar.
    public static void Bar(ImDrawListPtr dl, Vector2 min, Vector2 max, ReadOnlySpan<Stop> stops, float top, float bottom)
    {
        var size = max - min;
        if (size.X <= 0f || size.Y <= 0f)
        {
            return;
        }
        var limit = MathF.Min(size.X, size.Y) * 0.5f;
        top = MathF.Min(top, limit);
        bottom = MathF.Min(bottom, limit);
        var first = dl.VtxBuffer.Size;
        void Round(Vector2 c, float r, float a0)
        {
            if (r < 0.5f)
            {
                dl.PathLineTo(c + new Vector2(MathF.Cos(a0 + MathF.PI * 0.25f), MathF.Sin(a0 + MathF.PI * 0.25f)) * r * MathF.Sqrt(2f));
                return;
            }
            dl.PathArcTo(c, r, a0, a0 + MathF.PI * 0.5f, 6);
        }
        Round(new Vector2(min.X + top, min.Y + top), top, MathF.PI);
        Round(new Vector2(max.X - top, min.Y + top), top, MathF.PI * 1.5f);
        Round(new Vector2(max.X - bottom, max.Y - bottom), bottom, 0f);
        Round(new Vector2(min.X + bottom, max.Y - bottom), bottom, MathF.PI * 0.5f);
        dl.PathFillConvex(0xFFFFFFFFu);
        Shade(dl, first, min, new Vector2(min.X, max.Y), stops);
    }

    // Recolors everything drawn since vertex `first` with a radial gradient: stops at 0 on `center`, at 1 on the
    // ellipse of `radii` around it. Each vertex keeps its own alpha, multiplied by the stop's (as Shade).
    public static unsafe void ShadeRadial(ImDrawListPtr dl, int first, Vector2 center, Vector2 radii, ReadOnlySpan<Stop> stops)
    {
        if (stops.IsEmpty)
        {
            return;
        }
        var inv = new Vector2(1f / MathF.Max(1e-3f, radii.X), 1f / MathF.Max(1e-3f, radii.Y));
        for (var i = first; i < dl.VtxBuffer.Size; i++)
        {
            var v = &dl.VtxBuffer.Data[i];
            var t = Math.Clamp(((v->Pos - center) * inv).Length(), 0f, 1f);
            var c = At(stops, t);
            var a = (v->Col >> 24) * (c >> 24) / 255u;
            v->Col = (c & 0x00FFFFFFu) | (a << 24);
        }
    }

    // A radial glow, as CSS radial-gradient(radii at center, stops): an elliptical mesh with a ring at each stop, so the
    // color is exact along every ray. End on a clear stop for a glow that fades out (WithAlpha(color, 0)). Clipped by
    // the draw list's clip rect: a glow from a page's top edge shows its lower half.
    public static void Radial(ImDrawListPtr dl, Vector2 center, Vector2 radii, ReadOnlySpan<Stop> stops, int segments = 64)
    {
        if (stops.IsEmpty)
        {
            return;
        }
        Span<float> rings = stackalloc float[stops.Length];
        var n = 0;
        foreach (var s in stops)
        {
            if (s.At > 0f && (n == 0 || s.At > rings[n - 1]))
            {
                rings[n++] = MathF.Min(1f, s.At);
            }
        }
        Vector2 P(float t, int k)
        {
            var a = MathF.Tau * k / segments;
            return center + radii * t * new Vector2(MathF.Cos(a), MathF.Sin(a));
        }
        var first = dl.VtxBuffer.Size;
        using (NoFillAntiAliasing(dl))
        {
            for (var k = 0; k < segments; k++)
            {
                if (n == 0)
                {
                    break;
                }
                dl.AddTriangleFilled(center, P(rings[0], k), P(rings[0], k + 1), 0xFFFFFFFFu);
                for (var r = 1; r < n; r++)
                {
                    dl.AddQuadFilled(P(rings[r - 1], k), P(rings[r], k), P(rings[r], k + 1), P(rings[r - 1], k + 1), 0xFFFFFFFFu);
                }
            }
        }
        ShadeRadial(dl, first, center, radii, stops);
    }

    public enum Corner { TopLeft, TopRight, BottomRight, BottomLeft }

    // A radial glow from a corner of a rounded box (CSS radial-gradient(radii at 0% 0%, stops) on a card with
    // overflow hidden): the quarter inside the box, trimmed to the corner's `rounding` so nothing shows outside it.
    // Keep `radii` times the last stop inside the box.
    public static void CornerRadial(ImDrawListPtr dl, Vector2 min, Vector2 max, Corner corner, Vector2 radii, ReadOnlySpan<Stop> stops,
        float rounding, int segments = 24)
    {
        if (stops.IsEmpty)
        {
            return;
        }
        var left = corner is Corner.TopLeft or Corner.BottomLeft;
        var top = corner is Corner.TopLeft or Corner.TopRight;
        var origin = new Vector2(left ? min.X : max.X, top ? min.Y : max.Y);
        var sign = new Vector2(left ? 1f : -1f, top ? 1f : -1f);
        var last = MathF.Min(1f, stops[^1].At);
        // per angle: where the ray leaves the rounded corner (t_in), then a ring at each stop past it
        Span<float> ts = stackalloc float[stops.Length + 1];
        Span<Vector2> prev = stackalloc Vector2[stops.Length + 1];
        Span<Vector2> cur = stackalloc Vector2[stops.Length + 1];
        var count = 0;
        var first = dl.VtxBuffer.Size;
        using (NoFillAntiAliasing(dl))
        {
            for (var k = 0; k <= segments; k++)
            {
                var phi = MathF.PI * 0.5f * k / segments;
                var unit = radii * new Vector2(MathF.Cos(phi), MathF.Sin(phi)); // the ray's point at t = 1 (local, into the box)
                var len = MathF.Max(1e-3f, unit.Length());
                var d = unit / len;
                var uv = d.X + d.Y;
                var sIn = rounding * (uv - MathF.Sqrt(MathF.Max(0f, uv * uv - 1f)));
                var tIn = MathF.Min(last, sIn / len);
                var m = 0;
                ts[m++] = tIn;
                foreach (var s in stops)
                {
                    if (s.At > 0f)
                    {
                        ts[m++] = Math.Clamp(s.At, tIn, last);
                    }
                }
                for (var i = 0; i < m; i++)
                {
                    cur[i] = origin + sign * unit * ts[i];
                }
                if (k > 0)
                {
                    for (var i = 1; i < Math.Min(m, count); i++)
                    {
                        dl.AddQuadFilled(prev[i - 1], cur[i - 1], cur[i], prev[i], 0xFFFFFFFFu);
                    }
                }
                cur[..m].CopyTo(prev);
                count = m;
            }
        }
        ShadeRadial(dl, first, origin, radii, stops);
    }

    // Draws filled shapes without the antialiased fringe while it lives: a mesh of touching pieces shows no seams.
    private static FillFlags NoFillAntiAliasing(ImDrawListPtr dl) => new(dl);

    private readonly ref struct FillFlags
    {
        private readonly ImDrawListPtr _dl;
        private readonly ImDrawListFlags _saved;

        public FillFlags(ImDrawListPtr dl)
        {
            _dl = dl;
            _saved = dl.Flags;
            dl.Flags = _saved & ~ImDrawListFlags.AntiAliasedFill;
        }

        public void Dispose() => _dl.Flags = _saved;
    }

    // A bar's fill, shaded along its length: AccentDeep where it starts, Accent, then AccentText at its tip, so the eye
    // lands where it stops. Any color but the accent (a status or role color) is drawn flat. The color's alpha is kept;
    // `brightness` scales it (1.25: hovered).
    public static void Fill(ImDrawListPtr dl, Vector2 min, Vector2 max, uint color, float rounding = 0f,
        ImDrawFlags corners = ImDrawFlags.RoundCornersAll, float brightness = 1f)
        => Ramped(dl, min, max, color, rounding, corners, brightness, horizontal: true);

    // A column's fill (a chart bar): AccentText at its top, Accent, then AccentDeep at its foot. Other colors flat.
    public static void Column(ImDrawListPtr dl, Vector2 min, Vector2 max, uint color, float rounding = 0f,
        ImDrawFlags corners = ImDrawFlags.RoundCornersTop, float brightness = 1f)
        => Ramped(dl, min, max, color, rounding, corners, brightness, horizontal: false);

    private static void Ramped(ImDrawListPtr dl, Vector2 min, Vector2 max, uint color, float rounding, ImDrawFlags corners,
        float brightness, bool horizontal)
    {
        if ((color & 0x00FFFFFFu) != (Accent & 0x00FFFFFFu))
        {
            dl.AddRectFilled(min, max, Fade(Brighten(color, brightness)), rounding, rounding > 0 ? corners : ImDrawFlags.None);
            return;
        }
        var alpha = ((color >> 24) & 0xFF) / 255f;
        uint K(uint c) => Fade(WithAlpha(Brighten(c, brightness) | 0xFF000000u, alpha));
        Span<Stop> stops = horizontal
            ? [new(0f, K(AccentDeep)), new(0.55f, K(Accent)), new(1f, K(AccentText))]
            : [new(0f, K(AccentText)), new(0.45f, K(Accent)), new(1f, K(AccentDeep))];
        Rect(dl, min, max, stops, rounding, corners, horizontal);
    }

    // A soft shadow or glow under a box: `color` fading out over `blur` px around it, moved by `offset` (a drop
    // shadow: (0, 8) and black; a glow: no offset and a color).
    public static void Shadow(ImDrawListPtr dl, Vector2 min, Vector2 max, float rounding, uint color, float blur, Vector2 offset = default)
    {
        const int Layers = 8;
        // layers overlap, so each carries a share of the alpha: densest at the box, fading outward
        var alpha = (color >> 24) / 255f / Layers * 2f;
        color |= 0xFF000000u;
        for (var i = Layers; i >= 1; i--)
        {
            var grow = blur * i / Layers;
            var a = alpha * (1f - (float)(i - 1) / Layers);
            dl.AddRectFilled(min + offset - new Vector2(grow), max + offset + new Vector2(grow), WithAlpha(color, a), rounding + grow);
        }
    }

    // The primary button's sheen: the accent brightened toward the right, drawn over a button that is already filled.
    public static void Sheen(ImDrawListPtr dl, Vector2 min, Vector2 max, float rounding, float strength = 0.18f)
    {
        dl.PushClipRect(new Vector2(min.X + rounding, min.Y), new Vector2(max.X - rounding * 0.4f, max.Y), true);
        Horizontal(dl, min, max, 0x00FFFFFFu, Rgb(0xffffff, strength));
        dl.PopClipRect();
    }
}
