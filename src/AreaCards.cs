using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

// One part of a meter: its share of the whole (0..1), its color and what it is (the tooltip).
public readonly record struct MeterPart(float Fraction, uint Color, string? Tooltip = null);

// One line of an AreaCard: a muted label on the left, its value on the right (0 = Fg).
public readonly record struct AreaFact(string Label, string Value, uint Color = 0);

// A card that opens one area of a page (a home page's "Main scenario", "Duties"): a picture header that fades into the
// card with a tag on it (`overlay` draws over the picture, e.g. a row of job icons), the title with a figure on the
// right, a meter of one or more parts (a legend under it when `legend`), a few facts, and the way in at the foot
// ("Open every duty →"). Lifts on hover, rises in. Draw-list only.
public static class AreaCard
{
    public static bool Draw(string id, Vector2 size, PictureDrawer? picture, string tag, string title, string? figure, IReadOnlyList<MeterPart> meter,
        IReadOnlyList<AreaFact> facts, string action, uint figureColor = 0, PictureDrawer? overlay = null, IReadOnlyList<(string Label, uint Color)>? legend = null,
        float pictureHeight = 104f, int index = 0)
    {
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, size);
        var hovered = ImGui.IsItemHovered();
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
        var dl = ImGui.GetWindowDrawList();
        var t = Motion.Follow(id + "##lift", hovered ? 1f : 0f);
        var appear = Motion.Appear(id + "##in", MathF.Min(index, 8) * Motion.StaggerCards);
        var min = p - new Vector2(0, S(Card.LiftOffset + 1) * t - (1f - appear) * S(Motion.EnterOffset));
        var max = min + size;
        var r = S(Card.Radius + 4);
        if (t > 0.01f)
        {
            Gradient.Shadow(dl, min, max, r, Fade(Rgb(0x000000, 0.4f * t)), S(18), new Vector2(0, S(9) * t));
        }
        dl.AddRectFilled(min, max, Fade(Frame), r);

        // the picture, fading into the card
        var picMax = new Vector2(max.X, min.Y + S(pictureHeight));
        dl.PushClipRect(min, picMax, true);
        dl.AddRectFilled(min, picMax, Fade(Rgb(0x0b1016)), r, ImDrawFlags.RoundCornersTop);
        picture?.Invoke(dl, min, picMax);
        dl.PopClipRect();
        Picture.FadeBottom(dl, min, picMax, Frame, 0.3f);
        overlay?.Invoke(dl, min, picMax);
        Picture.Tag(dl, min + new Vector2(S(Space.Md + 2), S(Space.Md)), tag, maxWidth: size.X - S(Space.Md) * 2);

        var pad = S(Space.Lg + 2);
        var x = min.X + pad;
        var right = max.X - pad;
        var w = right - x;
        var y = picMax.Y + S(2);

        // title and figure
        float titleH;
        using (Fonts.PushHeading())
        {
            titleH = ImGui.GetTextLineHeight();
        }
        float fw = 0;
        if (figure is { Length: > 0 })
        {
            using (Fonts.PushMono())
            {
                fw = ImGui.CalcTextSize(figure).X;
                dl.AddText(new Vector2(right - fw, y + (titleH - ImGui.GetTextLineHeight()) * 0.5f), Fade(figureColor == 0 ? Rgb(0xc4ccd6) : figureColor), figure);
            }
        }
        using (Fonts.PushHeading())
        {
            dl.AddText(new Vector2(x, y), Fade(Fg), Ui.Fit(title, w - fw - S(Space.Md)));
        }
        y += titleH + S(Space.Sm);

        // the meter: its parts side by side, each filling in
        var barH = S(5);
        dl.AddRectFilled(new Vector2(x, y), new Vector2(right, y + barH), Fade(Track), barH * 0.5f);
        var mx = x;
        var grow = Motion.Follow(id + "##fill", 1f, Motion.Fill) * appear;
        string? tip = null;
        foreach (var part in meter)
        {
            var pw = w * Math.Clamp(part.Fraction, 0f, 1f) * grow;
            if (pw <= 0.5f)
            {
                continue;
            }
            var a = new Vector2(mx, y);
            var b = new Vector2(MathF.Min(right, mx + pw), y + barH);
            var flags = (mx <= x + 0.5f ? ImDrawFlags.RoundCornersLeft : ImDrawFlags.None) | (b.X >= right - 0.5f ? ImDrawFlags.RoundCornersRight : ImDrawFlags.None);
            dl.AddRectFilled(a, b, Fade(part.Color == 0 ? Accent : part.Color), flags == ImDrawFlags.None ? 0 : barH * 0.5f, flags);
            if (part.Tooltip is { Length: > 0 } && ImGui.IsMouseHoveringRect(a - new Vector2(0, S(4)), b + new Vector2(0, S(4))))
            {
                tip = part.Tooltip;
            }
            mx += pw;
        }
        y += barH + S(Space.Sm + 2);

        using (Fonts.PushSmall())
        {
            var lineH = ImGui.GetTextLineHeight();
            if (legend is { Count: > 0 })
            {
                var lx = x;
                foreach (var (label, color) in legend)
                {
                    var sw = S(8);
                    var lw = sw + S(5) + ImGui.CalcTextSize(label).X;
                    if (lx + lw > right)
                    {
                        break;
                    }
                    dl.AddRectFilled(new Vector2(lx, y + (lineH - sw) * 0.5f), new Vector2(lx + sw, y + (lineH + sw) * 0.5f), Fade(color), S(2.5f));
                    dl.AddText(new Vector2(lx + sw + S(5), y), Fade(Muted), label);
                    lx += lw + S(Space.Md);
                }
                y += lineH + S(Space.Sm);
            }
            foreach (var f in facts)
            {
                if (y + lineH > max.Y - S(Space.Lg) - lineH - S(Space.Sm))
                {
                    break; // the foot keeps its place; a fact that doesn't fit waits for a taller card
                }
                var vw = MathF.Min(ImGui.CalcTextSize(f.Value).X, w * 0.62f);
                var value = Ui.Fit(f.Value, w * 0.62f);
                dl.AddText(new Vector2(x, y), Fade(Muted), Ui.Fit(f.Label, w - vw - S(Space.Md)));
                Ui.DrawTextRight(dl, right, y, value, f.Color == 0 ? Rgb(0xc4ccd6) : f.Color);
                y += lineH + S(Space.Xs + 2);
            }

            // the way in, at the foot
            var footY = max.Y - S(Space.Lg) - lineH;
            dl.AddText(new Vector2(x, footY), Fade(hovered ? Brighten(AccentText, 1.15f) : AccentText), action);
            Arrow(dl, new Vector2(right - S(12) + S(3) * t, footY + lineH * 0.5f), hovered ? Brighten(AccentText, 1.15f) : AccentText);
        }
        dl.AddRect(min, max, Fade(Mix(CardBorder, WithAlpha(AccentText, 0.28f), t)), r);
        if (tip is not null)
        {
            using (Fonts.PushBody())
            {
                ImGui.SetTooltip(tip);
            }
        }
        return clicked;
    }

    // "→" drawn with lines, 12 px wide, centred on `c`'s y with its left at c.X.
    internal static void Arrow(ImDrawListPtr dl, Vector2 c, uint color)
    {
        var w = S(11);
        var h = S(4.5f);
        var th = S(1.8f);
        dl.AddLine(c, c + new Vector2(w, 0), Fade(color), th);
        dl.AddLine(c + new Vector2(w - h, -h), c + new Vector2(w, 0), Fade(color), th);
        dl.AddLine(c + new Vector2(w - h, h), c + new Vector2(w, 0), Fade(color), th);
    }
}

// A wide strip that opens one more area (a home page's "Relic weapons"): a picture on the left fading into the card, a
// title with a muted caption, a row of short bars (one per thing, each with its tooltip) with a note after them, and
// the way in on the right. Lifts on hover. Height: `Height`.
public static class AreaStrip
{
    public static float Height => S(78);

    public static bool Draw(string id, float width, PictureDrawer? picture, string title, string? caption, IReadOnlyList<MeterPart> bars, string? note,
        string action, int index = 0)
    {
        var size = new Vector2(width, Height);
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, size);
        var hovered = ImGui.IsItemHovered();
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
        var dl = ImGui.GetWindowDrawList();
        var t = Motion.Follow(id + "##lift", hovered ? 1f : 0f);
        var appear = Motion.Appear(id + "##in", MathF.Min(index, 8) * Motion.StaggerCards);
        var min = p - new Vector2(0, S(Card.LiftOffset + 1) * t - (1f - appear) * S(Motion.EnterOffset));
        var max = min + size;
        var r = S(Card.Radius + 4);
        if (t > 0.01f)
        {
            Gradient.Shadow(dl, min, max, r, Fade(Rgb(0x000000, 0.4f * t)), S(18), new Vector2(0, S(9) * t));
        }
        dl.AddRectFilled(min, max, Fade(Frame), r);
        var picW = S(150);
        var picMax = new Vector2(min.X + picW, max.Y);
        if (picture is not null)
        {
            dl.PushClipRect(min, picMax, true);
            picture(dl, min, picMax);
            dl.PopClipRect();
            Gradient.Horizontal(dl, new Vector2(min.X + picW * 0.4f, min.Y), picMax, WithAlpha(Frame, 0f), Frame);
        }

        var x = picMax.X + S(Space.Lg);
        float actionW;
        using (Fonts.PushSmall())
        {
            actionW = ImGui.CalcTextSize(action).X + S(12) + S(Space.Sm);
        }
        var right = max.X - S(Space.Lg + 2);
        float titleH, smallH;
        using (Fonts.PushHeading())
        {
            titleH = ImGui.GetTextLineHeight();
        }
        using (Fonts.PushSmall())
        {
            smallH = ImGui.GetTextLineHeight();
        }
        var barH = S(6);
        var y = min.Y + (size.Y - titleH - S(Space.Sm) - MathF.Max(barH, smallH)) * 0.5f;
        float tw;
        using (Fonts.PushHeading())
        {
            tw = ImGui.CalcTextSize(title).X;
            dl.AddText(new Vector2(x, y), Fade(Fg), title);
        }
        if (caption is { Length: > 0 })
        {
            using (Fonts.PushSmall())
            {
                dl.AddText(new Vector2(x + tw + S(Space.Sm), y + titleH - smallH - S(1)), Fade(Muted), caption);
            }
        }
        y += titleH + S(Space.Sm);
        var bx = x;
        var bw = S(46);
        var by = y + (MathF.Max(barH, smallH) - barH) * 0.5f;
        string? tip = null;
        foreach (var bar in bars)
        {
            if (bx + bw > right - actionW)
            {
                break;
            }
            var a = new Vector2(bx, by);
            var b = new Vector2(bx + bw, by + barH);
            dl.AddRectFilled(a, b, Fade(Track), barH * 0.5f);
            var f = Math.Clamp(bar.Fraction, 0f, 1f) * appear;
            if (f > 0)
            {
                dl.AddRectFilled(a, new Vector2(bx + MathF.Max(barH, bw * f), by + barH), Fade(bar.Color == 0 ? Accent : bar.Color), barH * 0.5f);
            }
            if (bar.Tooltip is { Length: > 0 } && ImGui.IsMouseHoveringRect(a - new Vector2(0, S(6)), b + new Vector2(0, S(6))))
            {
                tip = bar.Tooltip;
            }
            bx += bw + S(6);
        }
        using (Fonts.PushSmall())
        {
            if (note is { Length: > 0 } && bx + S(Space.Sm) < right - actionW)
            {
                dl.AddText(new Vector2(bx + S(Space.Xs), y), Fade(Muted), Ui.Fit(note, right - actionW - bx - S(Space.Sm)));
            }
            var ay = min.Y + (size.Y - smallH) * 0.5f;
            var color = hovered ? Brighten(AccentText, 1.15f) : AccentText;
            dl.AddText(new Vector2(right - actionW + S(Space.Sm), ay), Fade(color), action);
            AreaCard.Arrow(dl, new Vector2(right - S(12) + S(3) * t, ay + smallH * 0.5f), color);
        }
        dl.AddRect(min, max, Fade(Mix(CardBorder, WithAlpha(AccentText, 0.28f), t)), r);
        if (tip is not null)
        {
            using (Fonts.PushBody())
            {
                ImGui.SetTooltip(tip);
            }
        }
        return clicked;
    }
}
