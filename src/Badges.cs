using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

// Status markers. A Badge is a small tinted pill with text in the tone's color (Undercut, Lowest, Ready, HQ, Live);
// a Dot is a small filled circle for a status beside text. Both take exactly one text line of the surrounding font,
// so they sit in a table cell or a line of text like a word would (and DataTable.CenterLine centres them).
// One pill of a centered row (Badge.Centered): its text, tone, whether it is dashed (unknown) and a hover tip.
public readonly record struct BadgeSpec(string Text, Tone Tone = Tone.Neutral, bool Dashed = false, string? Tooltip = null);

public static class Badge
{
    // A row of roomy pills centered in the available width (a panel's state under a centered title). Each pill's
    // tooltip shows when it is hovered.
    public static void Centered(System.Collections.Generic.IReadOnlyList<BadgeSpec> badges)
    {
        if (badges.Count == 0)
        {
            return;
        }
        var gap = S(Space.Xs + 2);
        var widths = new float[badges.Count];
        var total = 0f;
        using (Fonts.PushSmallStrong())
        {
            for (var i = 0; i < badges.Count; i++)
            {
                widths[i] = ImGui.CalcTextSize(badges[i].Text).X + S(16);
                total += widths[i] + (i > 0 ? gap : 0);
            }
        }
        var avail = ImGui.GetContentRegionAvail().X;
        var p = ImGui.GetCursorScreenPos();
        var h = HeightAt(true);
        var x = p.X + MathF.Max(0, (avail - total) * 0.5f);
        var dl = ImGui.GetWindowDrawList();
        for (var i = 0; i < badges.Count; i++)
        {
            var b = badges[i];
            var at = new Vector2(x, p.Y);
            if (b.Dashed)
            {
                DrawDashedAt(dl, at, b.Text, roomy: true);
            }
            else
            {
                DrawAt(dl, at, b.Text, b.Tone, roomy: true);
            }
            if (b.Tooltip is { Length: > 0 } && ImGui.IsMouseHoveringRect(at, at + new Vector2(widths[i], h)) && ImGui.IsWindowHovered())
            {
                using (Fonts.PushBody())
                {
                    ImGui.SetTooltip(b.Tooltip);
                }
            }
            x += widths[i] + gap;
        }
        ImGui.Dummy(new Vector2(avail, h));
    }

    // Width of a badge with this text.
    public static float Width(string text)
    {
        using (Fonts.PushSmallStrong())
        {
            return ImGui.CalcTextSize(text).X + 2 * S(Space.Sm);
        }
    }

    public static void Draw(string text, Tone tone)
    {
        var lineH = ImGui.GetTextLineHeight(); // the surrounding font's line: the badge occupies one
        var p = ImGui.GetCursorScreenPos();
        var dl = ImGui.GetWindowDrawList();
        float w;
        using (Fonts.PushSmallStrong())
        {
            var ts = ImGui.CalcTextSize(text);
            var h = ts.Y + S(Space.Xs);
            w = ts.X + 2 * S(Space.Sm);
            var top = p.Y + (lineH - h) * 0.5f;
            dl.AddRectFilled(new Vector2(p.X, top), new Vector2(p.X + w, top + h), Fade(ToneFill(tone)), h * 0.5f);
            dl.AddText(new Vector2(p.X + S(Space.Sm), top + (h - ts.Y) * 0.5f), Fade(ToneColor(tone)), text);
        }
        ImGui.Dummy(new Vector2(w, lineH));
    }

    // Draw in an app's own tint (`color`, fill at 16 %): a kind of thing or a source ("From the Lodestone"), not a state.
    public static void Draw(string text, uint color)
    {
        var lineH = ImGui.GetTextLineHeight();
        var p = ImGui.GetCursorScreenPos();
        var dl = ImGui.GetWindowDrawList();
        float w;
        using (Fonts.PushSmallStrong())
        {
            var ts = ImGui.CalcTextSize(text);
            var h = ts.Y + S(Space.Xs);
            w = ts.X + 2 * S(Space.Sm);
            var top = p.Y + (lineH - h) * 0.5f;
            dl.AddRectFilled(new Vector2(p.X, top), new Vector2(p.X + w, top + h), Fade(WithAlpha(color, 0.16f)), h * 0.5f);
            dl.AddText(new Vector2(p.X + S(Space.Sm), top + (h - ts.Y) * 0.5f), Fade(color), text);
        }
        ImGui.Dummy(new Vector2(w, lineH));
    }

    // A dashed badge: something unknown ("Not read yet", "Can't check"), never shown as a state like "not done".
    public static void Dashed(string text)
    {
        var lineH = ImGui.GetTextLineHeight();
        var p = ImGui.GetCursorScreenPos();
        var dl = ImGui.GetWindowDrawList();
        float w;
        using (Fonts.PushSmallStrong())
        {
            var ts = ImGui.CalcTextSize(text);
            var h = ts.Y + S(Space.Xs);
            w = ts.X + 2 * S(Space.Sm);
            var top = p.Y + (lineH - h) * 0.5f;
            Ui.DrawDashedPill(dl, new Vector2(p.X, top), new Vector2(p.X + w, top + h), WithAlpha(Fg, 0.35f));
            dl.AddText(new Vector2(p.X + S(Space.Sm), top + (h - ts.Y) * 0.5f), Fade(Fg2), text);
        }
        ImGui.Dummy(new Vector2(w, lineH));
    }

    // The dashed badge drawn with the draw list (as DrawAt). Returns the x after it.
    public static float DrawDashedAt(ImDrawListPtr dl, Vector2 p, string text, bool roomy = false)
    {
        using (Fonts.PushSmallStrong())
        {
            var ts = ImGui.CalcTextSize(text);
            var pad = roomy ? new Vector2(S(8), S(3)) : new Vector2(S(6), S(2));
            var size = ts + pad * 2;
            Ui.DrawDashedPill(dl, p, p + size, WithAlpha(Fg, 0.35f));
            dl.AddText(p + pad, Fade(Fg2), text);
            return p.X + size.X + S(Space.Xs);
        }
    }

    // A badge that pops in once (grows past full size and settles) the first time `id` is drawn: a new unlock.
    public static void Pop(string id, string text, Tone tone)
    {
        var t = Motion.Appear(id + "##pop", 0.1f, Motion.Enter);
        var scale = t < 0.7f ? t / 0.7f * 1.15f : 1.15f - 0.15f * ((t - 0.7f) / 0.3f);
        var lineH = ImGui.GetTextLineHeight();
        var p = ImGui.GetCursorScreenPos();
        var dl = ImGui.GetWindowDrawList();
        float w;
        using (Fonts.PushSmallStrong())
        {
            var ts = ImGui.CalcTextSize(text);
            var h = ts.Y + S(Space.Xs);
            w = ts.X + 2 * S(Space.Sm);
            var c = new Vector2(p.X + w * 0.5f, p.Y + lineH * 0.5f);
            var half = new Vector2(w, h) * 0.5f * scale;
            var a = Math.Clamp(t * 1.5f, 0f, 1f);
            dl.AddRectFilled(c - half, c + half, Fade(WithAlpha(ToneFill(tone), ((ToneFill(tone) >> 24) / 255f) * a)), half.Y);
            if (scale > 0.6f)
            {
                dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * scale, c - ts * 0.5f * scale, Fade(WithAlpha(ToneColor(tone), a)), text);
            }
        }
        ImGui.Dummy(new Vector2(w, lineH));
    }

    // Height of a badge drawn with DrawAt (`roomy` as passed there).
    public static float HeightAt(bool roomy = false)
    {
        using (Fonts.PushSmallStrong())
        {
            return ImGui.GetTextLineHeight() + S(roomy ? 6 : 4);
        }
    }

    // A badge drawn with the draw list with its top-left at `p`, for rows and cards drawn the same way (no item is
    // added). Padding is 6 x 2 px, or 8 x 3 px when `roomy`. Returns the x where the next badge starts (after a 4 px
    // gap); when the badge would end past `limit` nothing is drawn and `limit` is returned.
    public static float DrawAt(ImDrawListPtr dl, Vector2 p, string text, Tone tone, float limit = float.MaxValue, bool roomy = false)
    {
        using (Fonts.PushSmallStrong())
        {
            var ts = ImGui.CalcTextSize(text);
            var pad = roomy ? new Vector2(S(8), S(3)) : new Vector2(S(6), S(2));
            var size = ts + pad * 2;
            if (p.X + size.X > limit)
            {
                return limit;
            }
            dl.AddRectFilled(p, p + size, Fade(ToneFill(tone)), size.Y * 0.5f);
            dl.AddText(p + pad, Fade(ToneColor(tone)), text);
            return p.X + size.X + S(Space.Xs);
        }
    }

    // DrawAt in an app's own tint (`color`, fill at 16 %): a source tag such as "FF Logs", where the tint says what kind
    // of thing it is rather than a state.
    public static float DrawAt(ImDrawListPtr dl, Vector2 p, string text, uint color, float limit = float.MaxValue, bool roomy = false)
    {
        using (Fonts.PushSmallStrong())
        {
            var ts = ImGui.CalcTextSize(text);
            var pad = roomy ? new Vector2(S(8), S(3)) : new Vector2(S(6), S(2));
            var size = ts + pad * 2;
            if (p.X + size.X > limit)
            {
                return limit;
            }
            dl.AddRectFilled(p, p + size, Fade(WithAlpha(color, 0.16f)), size.Y * 0.5f);
            dl.AddText(p + pad, Fade(color), text);
            return p.X + size.X + S(Space.Xs);
        }
    }

    // An 8 px status dot, vertically centred on a text line.
    public static void Dot(uint color)
    {
        var lineH = ImGui.GetTextLineHeight();
        var p = ImGui.GetCursorScreenPos();
        var r = S(Space.Xs);
        ImGui.GetWindowDrawList().AddCircleFilled(new Vector2(p.X + r, p.Y + lineH * 0.5f), r, Fade(color));
        ImGui.Dummy(new Vector2(2 * r, lineH));
    }

    public static void Dot(Tone tone) => Dot(ToneColor(tone));
}
