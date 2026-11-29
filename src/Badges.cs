using System.Numerics;
using Dalamud.Bindings.ImGui;
using static Noetic.Theme;

namespace Noetic;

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
