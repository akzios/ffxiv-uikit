using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

// One slot of a paired bar chart: two values (e.g. income and expenses) under one axis label.
public readonly record struct BarSlot(string Label, string Title, long A, long B);

// One point of a range chart: the low and high of a period and its middle value (e.g. a day's median sale).
public readonly record struct RangePoint(long Low, long Mid, long High);

// One series of a stacked area chart; Values align with the chart's times.
public sealed record AreaSeries(string Label, uint Color, IReadOnlyList<long> Values);

// Small charts drawn with the window draw list, in kit tokens only: recessive grid (Stroke), axis labels in Small
// Faint, 2 px series lines, a hover readout. Charts take data ready to draw; nothing beyond layout is computed.
public static class Charts
{
    // ---------- legend ----------

    // A small filled square sized to the current text line, for legends and tooltips.
    public static void Swatch(uint color)
    {
        var lh = ImGui.GetTextLineHeight();
        var s = S(Space.Sm);
        var p = ImGui.GetCursorScreenPos() + new Vector2(0, (lh - s) * 0.5f);
        ImGui.GetWindowDrawList().AddRectFilled(p, p + new Vector2(s, s), Fade(color), S(2));
        ImGui.Dummy(new Vector2(s, lh));
    }

    // A swatch and its label (Small, Muted). Put items on one line with ImGui.SameLine(0, S(Space.Lg)).
    public static void LegendItem(string label, uint color)
    {
        using var font = Fonts.PushSmall();
        Swatch(color);
        ImGui.SameLine(0, S(Space.Sm));
        Ui.Text(label, Muted);
    }

    // ---------- meter ----------

    // A thin (4 px) bar on a track, vertically centred on the current text line: `a` of `colorA`, then `b` of `colorB`
    // (fractions of the width, 0..1).
    public static void Meter(float width, float a, uint colorA, float b = 0f, uint colorB = 0u)
    {
        var lh = ImGui.GetTextLineHeight();
        var p = ImGui.GetCursorScreenPos();
        DrawMeter(ImGui.GetWindowDrawList(), new Vector2(p.X, p.Y + (lh - S(Space.Xs)) * 0.5f), width, a, colorA, b, colorB);
        ImGui.Dummy(new Vector2(width, lh));
    }

    // One bar split by share: a part per (value, color), 2 px apart, each as wide as its share of the total (negative
    // values count as 0; a part under 1 px is left out). An accent part shades like every accent fill.
    public static void DrawSplit(ImDrawListPtr dl, Vector2 p, float width, float height, IReadOnlyList<(double Value, uint Color)> parts)
    {
        var sum = 0d;
        foreach (var part in parts)
        {
            sum += Math.Max(0, part.Value);
        }
        if (sum <= 0)
        {
            dl.AddRectFilled(p, p + new Vector2(width, height), Fade(Track), S(3));
            return;
        }
        var x = p.X;
        foreach (var part in parts)
        {
            var pw = (float)(width * Math.Max(0, part.Value) / sum);
            if (pw >= 1)
            {
                Gradient.Fill(dl, new Vector2(x, p.Y), new Vector2(x + pw - S(2), p.Y + height), part.Color, S(3));
            }
            x += pw;
        }
    }

    public static void DrawMeter(ImDrawListPtr dl, Vector2 p, float width, float a, uint colorA, float b, uint colorB)
    {
        var h = S(Space.Xs);
        dl.AddRectFilled(p, p + new Vector2(width, h), Fade(Track), h * 0.5f);
        var wa = width * Math.Clamp(a, 0f, 1f);
        var wb = width * Math.Clamp(b, 0f, 1f - Math.Clamp(a, 0f, 1f));
        if (wa > 0)
        {
            Gradient.Fill(dl, p, p + new Vector2(MathF.Max(wa, h), h), colorA, h * 0.5f);
        }
        if (wb > 0)
        {
            Gradient.Fill(dl, p + new Vector2(wa, 0), p + new Vector2(wa + MathF.Max(wb, h), h), colorB, h * 0.5f);
        }
    }

    // A meter with its figure on the same line, right-aligned (slots "18/25", a condition "82%"): `p` is the top of the
    // line, `width` holds both. The figure is in Mono (or Small when `mono` is false); `valueWidth` (scaled, 0 = the
    // figure's own) reserves a column for it so meters line up across rows. `b` / `colorB` as DrawMeter.
    public static void DrawMeterValue(ImDrawListPtr dl, Vector2 p, float width, float a, uint colorA, string value, uint valueColor = 0,
        bool mono = true, float valueWidth = 0f, float b = 0f, uint colorB = 0)
    {
        using var font = mono ? Fonts.PushMono() : Fonts.PushSmall();
        var vw = ImGui.CalcTextSize(value).X;
        var lh = ImGui.GetTextLineHeight();
        var column = MathF.Max(vw, valueWidth);
        var barW = MathF.Max(S(20), width - column - S(Space.Sm));
        DrawMeter(dl, new Vector2(p.X, p.Y + (lh - S(Space.Xs)) * 0.5f), barW, a, colorA, b, colorB);
        dl.AddText(new Vector2(p.X + width - vw, p.Y), Fade(valueColor == 0 ? Muted : valueColor), value);
    }

    // A label and its figure on one line (small text: the label in Fg, the figure right-aligned in `valueColor`), and a
    // meter under them (a page of slots, a share). `p` is the top-left; returns the height it took.
    public static float DrawMeterUnder(ImDrawListPtr dl, Vector2 p, float width, string label, string value, float a, uint colorA,
        uint valueColor = 0, float b = 0f, uint colorB = 0)
    {
        using var font = Fonts.PushSmall();
        var lh = ImGui.GetTextLineHeight();
        var vw = ImGui.CalcTextSize(value).X;
        dl.AddText(p, Fade(Fg), Ui.Fit(label, width - vw - S(Space.Xs)));
        dl.AddText(p + new Vector2(width - vw, 0), Fade(valueColor == 0 ? Muted : valueColor), value);
        DrawMeter(dl, p + new Vector2(0, lh + S(Space.Xs)), width, a, colorA, b, colorB);
        return lh + S(Space.Xs) * 2;
    }

    // ---------- trend mark ----------

    // A small filled triangle centred on `center`, pointing up (a rise) or down (a fall), `size` px (scaled) from its
    // centre to a corner: the direction beside a change, in the change's color.
    public static void TrendMark(ImDrawListPtr dl, Vector2 center, bool up, uint color, float size = 4f)
    {
        var a = S(size);
        var c = Fade(color);
        if (up)
        {
            dl.AddTriangleFilled(center + new Vector2(-a, a * 0.6f), center + new Vector2(a, a * 0.6f), center + new Vector2(0, -a * 0.8f), c);
        }
        else
        {
            dl.AddTriangleFilled(center + new Vector2(-a, -a * 0.6f), center + new Vector2(a, -a * 0.6f), center + new Vector2(0, a * 0.8f), c);
        }
    }

    // ---------- sparkline ----------

    // A small trend line (oldest to newest) with a faint fill below and a dot on the latest value. Hovering shows the
    // nearest point; `tooltip` (optional) gives its text, otherwise the value. `reference` (a usual value, a median)
    // draws a faint dashed line at that value when it falls inside the line's range.
    public static void Sparkline(string id, IReadOnlyList<long> values, Vector2 size, uint color, Func<int, string>? tooltip = null,
        long? reference = null)
    {
        var p = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton(id, size);
        var n = values.Count;
        if (n < 2)
        {
            return;
        }
        long lo = long.MaxValue, hi = long.MinValue;
        for (var i = 0; i < n; i++)
        {
            lo = Math.Min(lo, values[i]);
            hi = Math.Max(hi, values[i]);
        }
        var span = Math.Max(1, hi - lo);
        var inset = S(Space.Xs);
        var w = size.X - 2 * inset;
        var h = size.Y - 2 * inset;
        Vector2 Pt(int i) => p + new Vector2(inset + i * w / (n - 1), inset + h * (1 - (float)(values[i] - lo) / span));

        var dl = ImGui.GetWindowDrawList();
        var bottom = p.Y + size.Y - inset;
        if (reference is { } refValue && refValue >= lo && refValue <= hi)
        {
            var ry = p.Y + inset + h * (1 - (float)(refValue - lo) / span);
            for (var x = p.X + inset; x < p.X + size.X - inset; x += S(7))
            {
                dl.AddLine(new Vector2(x, ry), new Vector2(MathF.Min(x + S(3), p.X + size.X - inset), ry), Fade(Faint), S(1));
            }
        }
        var fill = Fade(WithAlpha(color, 0.12f));
        for (var i = 1; i < n; i++)
        {
            var a = Pt(i - 1);
            var b = Pt(i);
            dl.AddQuadFilled(a, b, new Vector2(b.X, bottom), new Vector2(a.X, bottom), fill);
        }
        for (var i = 0; i < n; i++)
        {
            dl.PathLineTo(Pt(i));
        }
        dl.PathStroke(Fade(color), ImDrawFlags.None, S(1.5f));
        dl.AddCircleFilled(Pt(n - 1), S(3), Fade(color));

        if (ImGui.IsItemHovered())
        {
            var mx = ImGui.GetMousePos().X;
            var best = (int)MathF.Round(Math.Clamp((mx - p.X - inset) / w, 0f, 1f) * (n - 1));
            var pt = Pt(best);
            dl.AddLine(new Vector2(pt.X, p.Y + inset), new Vector2(pt.X, bottom), Fade(Stroke2));
            dl.AddCircleFilled(pt, S(4), Fade(Window));
            dl.AddCircleFilled(pt, S(3), Fade(color));
            using var font = Fonts.PushBody();
            ImGui.SetTooltip(tooltip?.Invoke(best) ?? values[best].ToString("N0"));
        }
    }

    // A trend line (oldest to newest) drawn straight into a table cell: no item is added, so the row underneath stays
    // clickable. 18 px tall, centred in `rowHeight` (scaled), `width` wide. Colored by direction: Safe when the last
    // value is over 2% above the first, Danger when over 2% below, Muted otherwise; pass `color` to override.
    public static void CellTrend(IReadOnlyList<long> values, float width, float rowHeight, uint color = 0)
    {
        var n = values.Count;
        if (n < 2)
        {
            return;
        }
        var p = ImGui.GetCursorScreenPos();
        var h = S(18);
        var top = p.Y + (rowHeight - h) * 0.5f;
        long lo = long.MaxValue, hi = long.MinValue;
        for (var i = 0; i < n; i++)
        {
            lo = Math.Min(lo, values[i]);
            hi = Math.Max(hi, values[i]);
        }
        var span = Math.Max(1, hi - lo);
        var dl = ImGui.GetWindowDrawList();
        for (var i = 0; i < n; i++)
        {
            dl.PathLineTo(new Vector2(p.X + i * (width - S(2)) / (n - 1) + S(1), top + h - (values[i] - lo) / (float)span * h));
        }
        if (color == 0)
        {
            var first = values[0];
            var last = values[n - 1];
            color = last > first * 1.02 ? Safe : last < first * 0.98 ? Danger : Muted;
        }
        dl.PathStroke(Fade(color), ImDrawFlags.None, S(1.5f));
    }

    // ---------- score bar ----------

    // One line of a score breakdown, `width` wide: a muted label in a `labelWidth` column (unscaled), a 6 px bar
    // filled to `fill` (0..1) in the accent color, and the value (mono, Fg) right-aligned in a `valueWidth` column.
    // Hovering the line shows `tooltip`.
    // `color` (0 = the accent's shaded fill) draws the bar in one flat status color (Safe for a job at the cap); the
    // line brightens its label and bar on hover.
    public static void ScoreBar(string label, float fill, string value, float width, string? tooltip = null, float labelWidth = 118f, float valueWidth = 48f,
        uint color = 0)
    {
        var labelW = S(labelWidth);
        var valueW = S(valueWidth);
        var p = ImGui.GetCursorScreenPos();
        var lineH = ImGui.GetTextLineHeight();
        ImGui.Dummy(new Vector2(width, lineH + S(Space.Xs)));
        var hovered = ImGui.IsItemHovered();
        if (tooltip is { Length: > 0 } && hovered)
        {
            Ui.Tooltip(tooltip);
        }
        var dl = ImGui.GetWindowDrawList();
        dl.AddText(p, Fade(hovered ? Fg : Muted), Ui.Fit(label, labelW - S(Space.Sm)));
        var barX = p.X + labelW;
        var barW = width - labelW - valueW - S(Space.Md);
        var h = S(6);
        var y = p.Y + (lineH - h) * 0.5f;
        dl.AddRectFilled(new Vector2(barX, y), new Vector2(barX + barW, y + h), Fade(Track), h * 0.5f);
        // the fill moves from its last value (keyed by the window and the label)
        var key = $"##score{ImGui.GetID("##score")}:{label}";
        var shown = Motion.Follow(key, Math.Clamp(fill, 0f, 1f), Motion.Fill) * Motion.Appear(key + "##in", 0.1f, Motion.Fill);
        if (shown > 0.001f)
        {
            Gradient.Fill(dl, new Vector2(barX, y), new Vector2(barX + MathF.Max(h, barW * shown), y + h), color == 0 ? Accent : color, h * 0.5f,
                brightness: hovered ? 1.25f : 1f);
        }
        using (Fonts.PushMono())
        {
            var vw = ImGui.CalcTextSize(value).X;
            dl.AddText(new Vector2(p.X + width - vw, p.Y + (lineH - ImGui.GetTextLineHeight()) * 0.5f), Fade(Fg), value);
        }
    }

    // ---------- columns ----------

    // One column per item, left to right (e.g. how far each attempt got), on a card-less plot `size` big: three grid
    // lines with `axis` labels (Mono, Muted) on the left, columns in a muted accent and the `highlight` one (-1 = none)
    // in the full accent, `colorOf(i)` overriding a column's color (0 = default, e.g. Safe for a success). `label(i)` is
    // drawn under a column when there is room (about every 28 px), and always under the last one. Hovering a column
    // tints its slot and shows `tooltip(i)`. `max` 0 = the largest value.
    // `glow` lights the highlighted column with a soft accent glow (this week, the newest).
    public static void Columns(string id, IReadOnlyList<float> values, Vector2 size, int highlight = -1, Func<int, string>? label = null,
        Func<int, string>? tooltip = null, Func<float, string>? axis = null, float max = 0f, Func<int, uint>? colorOf = null, bool glow = false)
    {
        var p = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton(id, size);
        var hovered = ImGui.IsItemHovered();
        var n = values.Count;
        if (n == 0)
        {
            return;
        }
        var top = 0f;
        for (var i = 0; i < n; i++)
        {
            top = MathF.Max(top, values[i]);
        }
        top = max > 0 ? max : MathF.Max(top, 1e-6f);

        var dl = ImGui.GetWindowDrawList();
        float smallH;
        using (Fonts.PushSmall())
        {
            smallH = ImGui.GetTextLineHeight();
        }
        var left = 0f;
        if (axis is not null)
        {
            using (Fonts.PushMono())
            {
                for (var k = 0; k <= 2; k++)
                {
                    left = MathF.Max(left, ImGui.CalcTextSize(axis(top * k / 2)).X);
                }
            }
            left += S(Space.Sm);
        }
        var bottomPad = label is null ? 0f : smallH + S(Space.Xs);
        var plotX = p.X + left;
        var plotW = size.X - left;
        var plotTop = p.Y + S(Space.Sm);
        var plotH = size.Y - bottomPad - S(Space.Sm);
        float Y(float v) => plotTop + plotH * (1 - Math.Clamp(v / top, 0f, 1f));

        for (var k = 0; k <= 2; k++)
        {
            var y = Y(top * k / 2);
            dl.AddLine(new Vector2(plotX, y), new Vector2(plotX + plotW, y), Fade(k == 0 ? Stroke2 : Stroke));
            if (axis is not null && k > 0)
            {
                using (Fonts.PushMono())
                {
                    var t = axis(top * k / 2);
                    dl.AddText(new Vector2(p.X + left - S(Space.Sm) - ImGui.CalcTextSize(t).X, y - ImGui.GetTextLineHeight() * 0.5f), Fade(Muted), t);
                }
            }
        }

        var slot = plotW / n;
        var colW = MathF.Min(S(30), MathF.Max(S(3), slot - S(6)));
        var every = Math.Max(1, (int)MathF.Ceiling(S(28) / slot));
        var hoverIndex = -1;
        if (hovered)
        {
            hoverIndex = Math.Clamp((int)((ImGui.GetMousePos().X - plotX) / slot), 0, n - 1);
            var hx = plotX + hoverIndex * slot;
            dl.AddRectFilled(new Vector2(hx, plotTop), new Vector2(hx + slot, plotTop + plotH), Fade(HoverFill), S(4));
        }
        for (var i = 0; i < n; i++)
        {
            var x0 = plotX + i * slot + (slot - colW) * 0.5f;
            var y0 = Y(values[i]);
            var bottom = Y(0);
            var custom = colorOf?.Invoke(i) ?? 0u;
            var c = custom != 0 ? custom : i == highlight ? Accent : WithAlpha(Accent, 0.45f);
            if (bottom - y0 > 0.5f)
            {
                if (glow && i == highlight)
                {
                    Gradient.Shadow(dl, new Vector2(x0, y0), new Vector2(x0 + colW, bottom), MathF.Min(S(4), colW * 0.5f), Fade(WithAlpha(Accent, 0.35f)), S(14));
                }
                Gradient.Column(dl, new Vector2(x0, y0), new Vector2(x0 + colW, bottom), c, MathF.Min(S(4), colW * 0.5f),
                    brightness: i == hoverIndex ? 1.25f : 1f);
            }
            if (label is not null && (i % every == 0 || i == n - 1))
            {
                using (Fonts.PushSmall())
                {
                    var t = label(i);
                    var tw = ImGui.CalcTextSize(t).X;
                    dl.AddText(new Vector2(x0 + colW * 0.5f - tw * 0.5f, bottom + S(Space.Xs)), Fade(i == highlight ? Fg : Muted), t);
                }
            }
        }
        if (hoverIndex >= 0 && tooltip is not null)
        {
            Ui.Tooltip(tooltip(hoverIndex));
        }
    }

    // ---------- cells ----------

    // A row of equal cells, one per attempt or sample, each filled with its tone's color (e.g. clean = Safe, someone
    // died = Danger), `height` px tall (unscaled) across `width` (0 = the content width). Hovering a cell shows
    // `tooltip(i)`. Pair it with LegendItem when the tones need naming.
    // `faintNeutral` draws Neutral cells as a faint empty square (a day not played) instead of the neutral fill.
    public static void Cells(string id, IReadOnlyList<Tone> cells, float width = 0f, float height = 22f, Func<int, string>? tooltip = null,
        bool faintNeutral = false)
    {
        var w = width > 0 ? width : ImGui.GetContentRegionAvail().X;
        var h = S(height);
        var p = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton(id, new Vector2(w, h));
        var n = cells.Count;
        if (n == 0)
        {
            return;
        }
        var gap = S(Space.Xs);
        var cw = MathF.Max(S(2), (w - gap * (n - 1)) / n);
        var dl = ImGui.GetWindowDrawList();
        var hoverIndex = ImGui.IsItemHovered() ? Math.Clamp((int)((ImGui.GetMousePos().X - p.X) / (cw + gap)), 0, n - 1) : -1;
        for (var i = 0; i < n; i++)
        {
            var x = p.X + i * (cw + gap);
            var c = faintNeutral && cells[i] == Tone.Neutral ? WithAlpha(Fg, i == hoverIndex ? 0.14f : 0.07f) : ToneColor(cells[i]);
            dl.AddRectFilled(new Vector2(x, p.Y), new Vector2(x + cw, p.Y + h), Fade(i == hoverIndex || (faintNeutral && cells[i] == Tone.Neutral) ? c : WithAlpha(c, 0.8f)), S(4));
        }
        if (hoverIndex >= 0 && tooltip is not null)
        {
            Ui.Tooltip(tooltip(hoverIndex));
        }
    }

    // ---------- ring ----------

    // A progress ring `radius` px (unscaled) around its centre, filling clockwise from the top to `fill` (0..1) and
    // moving from its last value: a track, the accent shaded from its light end to its deep end (flat Safe when
    // complete), `center` in the title font and an optional `caption` under it. Size it with RingSize.
    public static void Ring(string id, float fill, string center, string? caption = null, float radius = 44f, float thickness = 8f)
    {
        var r = S(radius);
        var th = S(thickness);
        var p = ImGui.GetCursorScreenPos();
        var box = new Vector2(r * 2 + th, r * 2 + th);
        ImGui.Dummy(box);
        var dl = ImGui.GetWindowDrawList();
        var c = p + box * 0.5f;
        dl.AddCircle(c, r, Fade(Track), 64, th);
        var f = Motion.Follow(id + "##ring", Math.Clamp(fill, 0f, 1f), Motion.CountUp);
        if (f > 0.001f)
        {
            var a0 = -MathF.PI / 2;
            var a1 = a0 + MathF.Tau * MathF.Max(f, 0.02f);
            if (fill >= 1f)
            {
                dl.PathArcTo(c, r, a0, a1, 64);
                dl.PathStroke(Fade(Safe), ImDrawFlags.None, th);
            }
            else
            {
                Gradient.Arc(dl, c, r, a0, a1, th, [new(0f, Fade(AccentText)), new(0.6f, Fade(Accent)), new(1f, Fade(AccentDeep))]);
            }
        }
        float vh;
        using (Fonts.PushTitle())
        {
            var size = ImGui.CalcTextSize(center);
            vh = size.Y;
            dl.AddText(new Vector2(c.X - size.X * 0.5f, caption is null ? c.Y - vh * 0.5f : c.Y - vh * 0.62f), Fade(Fg), center);
        }
        if (caption is not null)
        {
            using (Fonts.PushSmall())
            {
                var cs = ImGui.CalcTextSize(caption);
                dl.AddText(new Vector2(c.X - cs.X * 0.5f, c.Y + vh * 0.38f), Fade(Muted), caption);
            }
        }
    }

    // The square a Ring of this radius and thickness takes (scaled).
    public static float RingSize(float radius = 44f, float thickness = 8f) => S(radius) * 2 + S(thickness);

    // ---------- range chart ----------

    // Evenly spaced ranges (e.g. one per day): a vertical low-high line per point with its middle value as a dot, a
    // faint line through the middles, and an optional dashed `reference` line (e.g. a current price). Five grid lines
    // with `formatValue` labels (Mono, Muted) on the left, about five `label(i)` labels (Small, Muted) below, and on
    // hover a crosshair, a larger dot and `tooltip(i)`. `color` (0 = Accent) draws the ranges, `referenceColor`
    // (0 = Info) the reference line.
    public static void RangeChart(string id, IReadOnlyList<RangePoint> points, long? reference, Vector2 size, Func<long, string> formatValue,
        Func<int, string> label, Func<int, string>? tooltip = null, uint color = 0, uint referenceColor = 0)
    {
        var dl = ImGui.GetWindowDrawList();
        var p = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton(id, size);
        var hovered = ImGui.IsItemHovered();
        var n = points.Count;
        if (n == 0)
        {
            return;
        }
        color = color == 0 ? Accent : color;
        referenceColor = referenceColor == 0 ? Info : referenceColor;

        float labelH;
        using (Fonts.PushSmall())
        {
            labelH = ImGui.GetTextLineHeight();
        }
        var axisW = S(56);
        var plot0 = p + new Vector2(axisW, S(Space.Xs));
        var plot1 = p + new Vector2(size.X - S(Space.Sm), size.Y - labelH - S(Space.Sm));
        long lo = long.MaxValue, hi = long.MinValue;
        for (var i = 0; i < n; i++)
        {
            lo = Math.Min(lo, points[i].Low);
            hi = Math.Max(hi, points[i].High);
        }
        if (reference is { } l)
        {
            lo = Math.Min(lo, l);
            hi = Math.Max(hi, l);
        }
        var pad = Math.Max(1, (long)((hi - lo) * 0.08));
        lo = Math.Max(0, lo - pad);
        hi += pad;
        float Y(long v) => plot1.Y - (plot1.Y - plot0.Y) * (float)(v - lo) / Math.Max(1, hi - lo);
        var step = (plot1.X - plot0.X) / Math.Max(1, n - 1);
        float X(int i) => plot0.X + i * step;

        // grid and axis labels
        using (Fonts.PushMono())
        {
            for (var g = 0; g <= 4; g++)
            {
                var v = lo + (hi - lo) * g / 4;
                var y = Y(v);
                dl.AddLine(new Vector2(plot0.X, y), new Vector2(plot1.X, y), Fade(Stroke));
                var text = formatValue(v);
                var tw = ImGui.CalcTextSize(text).X;
                dl.AddText(new Vector2(plot0.X - S(Space.Sm) - tw, y - labelH * 0.5f), Fade(Muted), text);
            }
        }
        using (Fonts.PushSmall())
        {
            var every = Math.Max(1, (int)MathF.Ceiling(n / 5f));
            for (var i = 0; i < n; i++)
            {
                if (i % every != 0 && i != n - 1)
                {
                    continue;
                }
                var text = label(i);
                var tw = ImGui.CalcTextSize(text).X;
                var x = Math.Clamp(X(i) - tw * 0.5f, plot0.X, plot1.X - tw);
                if (i == n - 1 || X(i) + tw < X(n - 1) - tw)
                {
                    dl.AddText(new Vector2(x, plot1.Y + S(Space.Sm)), Fade(Muted), text);
                }
            }
        }

        if (reference is { } now)
        {
            DashedLine(dl, plot0.X, plot1.X, Y(now), Fade(referenceColor), S(5), S(1.5f));
        }

        // middle line, ranges and dots
        for (var i = 0; i < n; i++)
        {
            dl.PathLineTo(new Vector2(X(i), Y(points[i].Mid)));
        }
        dl.PathStroke(Fade(WithAlpha(color, 0.6f)), ImDrawFlags.None, S(1.5f));
        var hover = hovered ? (int)MathF.Round(Math.Clamp((ImGui.GetMousePos().X - plot0.X) / Math.Max(1f, step), 0, n - 1)) : -1;
        for (var i = 0; i < n; i++)
        {
            var d = points[i];
            dl.AddLine(new Vector2(X(i), Y(d.High)), new Vector2(X(i), Y(d.Low)), Fade(WithAlpha(color, 0.55f)), S(1.5f));
            dl.AddCircleFilled(new Vector2(X(i), Y(d.Mid)), S(i == hover ? 4.5f : 3.5f), Fade(color));
        }
        if (hover >= 0)
        {
            dl.AddLine(new Vector2(X(hover), plot0.Y), new Vector2(X(hover), plot1.Y), Fade(Stroke2));
            if (tooltip is not null)
            {
                using var font = Fonts.PushBody();
                ImGui.SetTooltip(tooltip(hover));
            }
        }
    }

    // ---------- time line ----------

    // A compact time-scaled line (e.g. a price at each check over a week) for tooltips and panels: a base line, the
    // series in `color` (0 = Accent) with a dot and its `formatValue` label (Small, Fg) at the latest point, an
    // optional dashed `reference` line (e.g. a target) in `referenceColor` (0 = Muted) labelled on the right, and the
    // first and last `formatTime` labels below. Not interactive (a Dummy item, so it works inside a tooltip).
    public static void TimeLine(IReadOnlyList<(long Time, long Value)> points, long? reference, Vector2 size, Func<long, string> formatValue,
        Func<long, string> formatTime, uint color = 0, uint referenceColor = 0)
    {
        var dl = ImGui.GetWindowDrawList();
        var p = ImGui.GetCursorScreenPos();
        ImGui.Dummy(size);
        var n = points.Count;
        if (n == 0)
        {
            return;
        }
        color = color == 0 ? Accent : color;
        referenceColor = referenceColor == 0 ? Muted : referenceColor;
        float labelH;
        using (Fonts.PushSmall())
        {
            labelH = ImGui.GetTextLineHeight();
        }
        var plot0 = p;
        var plot1 = p + new Vector2(size.X - S(56), size.Y - labelH - S(Space.Xs));
        long lo = long.MaxValue, hi = long.MinValue;
        for (var i = 0; i < n; i++)
        {
            lo = Math.Min(lo, points[i].Value);
            hi = Math.Max(hi, points[i].Value);
        }
        if (reference is { } t)
        {
            lo = Math.Min(lo, t);
            hi = Math.Max(hi, t);
        }
        var pad = Math.Max(1, (long)((hi - lo) * 0.1));
        lo -= pad;
        hi += pad;
        long t0 = points[0].Time, t1 = Math.Max(points[n - 1].Time, t0 + 1);
        float X(long at) => plot0.X + (plot1.X - plot0.X) * (at - t0) / (float)(t1 - t0);
        float Y(long v) => plot1.Y - (plot1.Y - plot0.Y) * (v - lo) / (float)Math.Max(1, hi - lo);

        dl.AddLine(new Vector2(plot0.X, plot1.Y), new Vector2(plot1.X, plot1.Y), Fade(Stroke));
        if (reference is { } tv)
        {
            var y = Y(tv);
            DashedLine(dl, plot0.X, plot1.X, y, Fade(referenceColor), S(4), S(1));
            using (Fonts.PushSmall())
            {
                dl.AddText(new Vector2(plot1.X + S(Space.Sm), y - labelH * 0.5f), Fade(referenceColor), formatValue(tv));
            }
        }
        for (var i = 0; i < n; i++)
        {
            dl.PathLineTo(new Vector2(X(points[i].Time), Y(points[i].Value)));
        }
        dl.PathStroke(Fade(color), ImDrawFlags.None, S(1.5f));
        var last = new Vector2(X(points[n - 1].Time), Y(points[n - 1].Value));
        dl.AddCircleFilled(last, S(3), Fade(color));
        using (Fonts.PushSmall())
        {
            dl.AddText(new Vector2(plot1.X + S(Space.Sm), last.Y - labelH * 0.5f), Fade(Fg), formatValue(points[n - 1].Value));
            var from = formatTime(t0);
            var to = formatTime(points[n - 1].Time);
            dl.AddText(new Vector2(plot0.X, plot1.Y + S(Space.Xs)), Fade(Muted), from);
            dl.AddText(new Vector2(plot1.X - ImGui.CalcTextSize(to).X, plot1.Y + S(Space.Xs)), Fade(Muted), to);
        }
    }

    // A horizontal dashed line from x0 to x1 at y: dashes of `dash` (scaled) every 1.8 dashes, `thickness` thick.
    private static void DashedLine(ImDrawListPtr dl, float x0, float x1, float y, uint color, float dash, float thickness)
    {
        for (var x = x0; x < x1; x += dash * 1.8f)
        {
            dl.AddLine(new Vector2(x, y), new Vector2(MathF.Min(x + dash, x1), y), color, thickness);
        }
    }

    // ---------- paired bars ----------

    // Two bars per slot (A then B), from a zero baseline; grid at top, middle and base with the top value on the axis;
    // every Nth label so they never overlap; a tooltip with both values for the hovered slot.
    public static void PairedBars(string id, IReadOnlyList<BarSlot> slots, Vector2 size, uint colorA, uint colorB,
        Func<long, string> axis, string nameA, string nameB)
    {
        var dl = ImGui.GetWindowDrawList();
        var origin = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton(id, size);
        var hovered = ImGui.IsItemHovered();
        if (slots.Count == 0)
        {
            return;
        }
        long top = 0;
        for (var i = 0; i < slots.Count; i++)
        {
            top = Math.Max(top, Math.Max(slots[i].A, slots[i].B));
        }
        var max = Math.Max(1, top);

        using var font = Fonts.PushSmall();
        var lh = ImGui.GetTextLineHeight();
        var axisW = MathF.Max(ImGui.CalcTextSize(axis(max)).X, ImGui.CalcTextSize("0").X) + S(Space.Sm);
        var plotMin = origin + new Vector2(axisW, S(Space.Xs));
        var plotMax = origin + new Vector2(size.X, size.Y - lh - S(Space.Sm));
        var plotH = plotMax.Y - plotMin.Y;

        for (var i = 0; i <= 2; i++)
        {
            var y = plotMin.Y + plotH * i / 2f;
            dl.AddLine(new Vector2(plotMin.X, y), new Vector2(plotMax.X, y), Fade(i == 2 ? Stroke2 : Stroke));
            var text = i == 2 ? "0" : axis(max * (2 - i) / 2);
            var ts = ImGui.CalcTextSize(text);
            dl.AddText(new Vector2(plotMin.X - S(Space.Sm) - ts.X, y - ts.Y * 0.5f), Fade(Faint), text);
        }

        var slotW = (plotMax.X - plotMin.X) / slots.Count;
        var gap = MathF.Max(S(1), slotW * 0.12f);
        var barW = MathF.Max(S(1), (slotW - gap * 3) / 2);
        var mouse = ImGui.GetMousePos();
        var hoveredSlot = hovered && mouse.X >= plotMin.X && mouse.X < plotMax.X ? (int)((mouse.X - plotMin.X) / slotW) : -1;

        var labelW = 0f;
        for (var i = 0; i < slots.Count; i++)
        {
            labelW = MathF.Max(labelW, ImGui.CalcTextSize(slots[i].Label).X);
        }
        var every = Math.Max(1, (int)MathF.Ceiling((labelW + S(Space.Sm)) / slotW));
        for (var i = 0; i < slots.Count; i++)
        {
            var x = plotMin.X + i * slotW;
            if (i == hoveredSlot)
            {
                dl.AddRectFilled(new Vector2(x, plotMin.Y), new Vector2(x + slotW, plotMax.Y), Fade(HoverFill), S(4));
            }
            Bar(dl, x + gap, barW, plotMax.Y, plotH * slots[i].A / max, colorA);
            Bar(dl, x + gap * 2 + barW, barW, plotMax.Y, plotH * slots[i].B / max, colorB);
            if (i % every == 0 || i == hoveredSlot)
            {
                var ts = ImGui.CalcTextSize(slots[i].Label);
                dl.AddText(new Vector2(x + (slotW - ts.X) * 0.5f, plotMax.Y + S(Space.Xs)), Fade(i == hoveredSlot ? Fg : Faint), slots[i].Label);
            }
        }

        if (hoveredSlot >= 0 && hoveredSlot < slots.Count)
        {
            var s = slots[hoveredSlot];
            using var body = Fonts.PushBody();
            using var tip = ImRaii.Tooltip();
            Ui.Text(s.Title, Muted);
            Swatch(colorA);
            ImGui.SameLine(0, S(Space.Sm));
            Ui.Text($"{nameA}  {s.A:N0}", Fg);
            Swatch(colorB);
            ImGui.SameLine(0, S(Space.Sm));
            Ui.Text($"{nameB}  {s.B:N0}", Fg);
        }
    }

    private static void Bar(ImDrawListPtr dl, float x, float w, float baseline, float h, uint color)
    {
        if (h <= 0)
        {
            return;
        }
        h = MathF.Max(h, S(2)); // a tiny amount stays visible
        Gradient.Column(dl, new Vector2(x, baseline - h), new Vector2(x + w, baseline), color, MathF.Min(S(3), w * 0.5f));
    }

    // ---------- stacked area ----------

    // Two or more series stacked over time from a zero baseline: one y axis rounded up to 1/2/5 x 10^n, a recessive
    // grid, first and last time labels, and a crosshair with every series and the total on hover.
    public static void StackedArea(string id, Vector2 size, IReadOnlyList<long> times, IReadOnlyList<AreaSeries> series,
        Func<long, string> formatValue, Func<long, string> formatTime)
    {
        var dl = ImGui.GetWindowDrawList();
        var origin = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton(id, size);
        var hovered = ImGui.IsItemHovered();
        var n = times.Count;
        if (n == 0 || series.Count == 0)
        {
            return;
        }

        // cumulative tops per series
        var tops = new long[series.Count][];
        long peak = 1;
        for (var s = 0; s < series.Count; s++)
        {
            tops[s] = new long[n];
            for (var i = 0; i < n; i++)
            {
                tops[s][i] = (s > 0 ? tops[s - 1][i] : 0) + Math.Max(0, series[s].Values[i]);
                peak = Math.Max(peak, tops[s][i]);
            }
        }
        var max = Nice(peak);

        using var font = Fonts.PushSmall();
        var lh = ImGui.GetTextLineHeight();
        var axisW = ImGui.CalcTextSize(formatValue(max)).X + S(Space.Md);
        var plotMin = origin + new Vector2(axisW, S(Space.Xs));
        var plotMax = origin + size - new Vector2(S(Space.Xs), lh + S(Space.Sm));
        var w = plotMax.X - plotMin.X;
        var h = plotMax.Y - plotMin.Y;
        var t0 = times[0];
        var span = Math.Max(1, times[n - 1] - t0);
        float X(int i) => n == 1 ? plotMin.X + w * 0.5f : plotMin.X + w * (times[i] - t0) / span;
        float Y(long v) => plotMax.Y - h * (float)((double)v / max);

        for (var g = 0; g <= 4; g++)
        {
            var v = max * g / 4;
            var y = Y(v);
            dl.AddLine(new Vector2(plotMin.X, y), new Vector2(plotMax.X, y), Fade(g == 0 ? Stroke2 : Stroke));
            var label = formatValue(v);
            dl.AddText(new Vector2(plotMin.X - S(Space.Sm) - ImGui.CalcTextSize(label).X, y - lh * 0.5f), Fade(Faint), label);
        }

        // areas, bottom series first; each band is a run of trapezoids (convex, so AddQuadFilled is exact)
        for (var s = 0; s < series.Count; s++)
        {
            var fill = Fade(WithAlpha(series[s].Color, 0.28f));
            var line = Fade(series[s].Color);
            if (n == 1)
            {
                var y = Y(tops[s][0]);
                dl.AddLine(new Vector2(plotMin.X, y), new Vector2(plotMax.X, y), line, S(2));
                continue;
            }
            for (var i = 0; i < n - 1; i++)
            {
                var b0 = s > 0 ? Y(tops[s - 1][i]) : plotMax.Y;
                var b1 = s > 0 ? Y(tops[s - 1][i + 1]) : plotMax.Y;
                dl.AddQuadFilled(new Vector2(X(i), Y(tops[s][i])), new Vector2(X(i + 1), Y(tops[s][i + 1])), new Vector2(X(i + 1), b1), new Vector2(X(i), b0), fill);
            }
            for (var i = 0; i < n; i++)
            {
                dl.PathLineTo(new Vector2(X(i), Y(tops[s][i])));
            }
            dl.PathStroke(line, ImDrawFlags.None, S(2));
        }

        var first = formatTime(times[0]);
        dl.AddText(new Vector2(plotMin.X, plotMax.Y + S(Space.Xs)), Fade(Faint), first);
        if (n > 1)
        {
            var last = formatTime(times[n - 1]);
            dl.AddText(new Vector2(plotMax.X - ImGui.CalcTextSize(last).X, plotMax.Y + S(Space.Xs)), Fade(Faint), last);
        }

        if (!hovered)
        {
            return;
        }
        var mx = ImGui.GetMousePos().X;
        var best = 0;
        for (var i = 1; i < n; i++)
        {
            if (MathF.Abs(X(i) - mx) < MathF.Abs(X(best) - mx))
            {
                best = i;
            }
        }
        var cx = X(best);
        dl.AddLine(new Vector2(cx, plotMin.Y), new Vector2(cx, plotMax.Y), Fade(Stroke2), 1);
        for (var s = 0; s < series.Count; s++)
        {
            var pt = new Vector2(cx, Y(tops[s][best]));
            dl.AddCircleFilled(pt, S(5), Fade(Window));
            dl.AddCircleFilled(pt, S(3.5f), Fade(series[s].Color));
        }
        using var body = Fonts.PushBody();
        using var tip = ImRaii.Tooltip();
        Ui.Text(formatTime(times[best]), Muted);
        for (var s = series.Count - 1; s >= 0; s--)
        {
            Swatch(series[s].Color);
            ImGui.SameLine(0, S(Space.Sm));
            Ui.Text($"{series[s].Label}  {formatValue(series[s].Values[best])}", Fg);
        }
        Ui.Text($"Total  {formatValue(tops[^1][best])}", Fg);
    }

    // 1, 2 or 5 times a power of ten, at or above v.
    private static long Nice(long v)
    {
        var p = 1L;
        while (p * 10 <= v && p < long.MaxValue / 100)
        {
            p *= 10;
        }
        if (p >= v)
        {
            return p;
        }
        if (p * 2 >= v)
        {
            return p * 2;
        }
        return p * 5 >= v ? p * 5 : p * 10;
    }
}
