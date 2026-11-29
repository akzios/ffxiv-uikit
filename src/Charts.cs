using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using static Noetic.Theme;

namespace Noetic;

// One slot of a paired bar chart: two values (e.g. income and expenses) under one axis label.
public readonly record struct BarSlot(string Label, string Title, long A, long B);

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

    public static void DrawMeter(ImDrawListPtr dl, Vector2 p, float width, float a, uint colorA, float b, uint colorB)
    {
        var h = S(Space.Xs);
        dl.AddRectFilled(p, p + new Vector2(width, h), Fade(Track), h * 0.5f);
        var wa = width * Math.Clamp(a, 0f, 1f);
        var wb = width * Math.Clamp(b, 0f, 1f - Math.Clamp(a, 0f, 1f));
        if (wa > 0)
        {
            dl.AddRectFilled(p, p + new Vector2(MathF.Max(wa, h), h), Fade(colorA), h * 0.5f);
        }
        if (wb > 0)
        {
            dl.AddRectFilled(p + new Vector2(wa, 0), p + new Vector2(wa + MathF.Max(wb, h), h), Fade(colorB), h * 0.5f);
        }
    }

    // ---------- sparkline ----------

    // A small trend line (oldest to newest) with a faint fill below and a dot on the latest value. Hovering shows the
    // nearest point; `tooltip` (optional) gives its text, otherwise the value.
    public static void Sparkline(string id, IReadOnlyList<long> values, Vector2 size, uint color, Func<int, string>? tooltip = null)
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
        dl.AddRectFilled(new Vector2(x, baseline - h), new Vector2(x + w, baseline), Fade(color), MathF.Min(S(3), w * 0.5f), ImDrawFlags.RoundCornersTop);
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
