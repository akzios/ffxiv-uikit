using System.Numerics;
using Dalamud.Bindings.ImGui;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

// Status markers. A Badge is a small tinted pill with text in the tone's color (Undercut, Lowest, Ready, HQ, Live);
// a Dot is a small filled circle for a status beside text. Both take exactly one text line of the surrounding font,
// so they sit in a table cell or a line of text like a word would (and DataTable.CenterLine centres them).
public static class Badge
{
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
