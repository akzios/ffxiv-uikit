using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

// How sure a timeline row is of its time, drawn as the node's shape (the badge still says it in words):
// Exact a filled dot (seen happen), Window a dashed ring (between two times), Baseline a square (already there when the
// tool first looked, no date), Imported a dotted ring (a date from elsewhere, e.g. the Lodestone).
public enum TimelineNode
{
    Exact,
    Window,
    Baseline,
    Imported,
}

// A vertical timeline: a day column on the left, a rail through the rows with one node per row, and the row itself
// (a ListRow: icon, title, sub, the time on the right, a badge). Rows of the same day leave the day blank.
public static class Timeline
{
    public const float DayWidth = 64f;

    // One row. `day` is drawn in the day column ("Sun 30"; null for a repeat). `first` and `last` stop the rail at the
    // node. `highlight` tints the row from the left (a milestone). Returns true when clicked.
    public static bool Row(string id, bool selected, string? day, TimelineNode node, IconDrawer? icon, string title, string? sub, string? time,
        string? badge = null, Tone badgeTone = Tone.Neutral, bool highlight = false, bool first = false, bool last = false, float height = 0f,
        bool badgeDashed = false)
    {
        var p = ImGui.GetCursorScreenPos();
        var h = height > 0 ? S(height) : ListRow.Height;
        var dl = ImGui.GetWindowDrawList();
        var dayW = S(DayWidth);
        var railX = p.X + dayW + S(8);
        var cy = p.Y + h * 0.5f;

        if (day is { Length: > 0 })
        {
            using (Fonts.PushSmall())
            {
                dl.AddText(new Vector2(p.X, cy - ImGui.GetTextLineHeight() * 0.5f), Fade(Muted), Ui.Fit(day, dayW - S(Space.Sm)));
            }
        }
        var top = first ? cy : p.Y;
        var bottom = last ? cy : p.Y + h + S(2);
        dl.AddLine(new Vector2(railX, top), new Vector2(railX, bottom), Fade(Stroke2), S(1.5f));

        var r = S(5);
        var c = new Vector2(railX, cy);
        var nodeColor = highlight ? AccentText : Fg2;
        switch (node)
        {
            case TimelineNode.Exact:
                dl.AddCircleFilled(c, r + S(2), Fade(Window));
                dl.AddCircleFilled(c, r, Fade(nodeColor));
                if (highlight)
                {
                    dl.AddCircle(c, r + S(3), Fade(WithAlpha(Accent, 0.5f)), 0, S(1.5f));
                }
                break;
            case TimelineNode.Window:
                dl.AddCircleFilled(c, r + S(1), Fade(Window));
                for (var i = 0; i < 8; i += 2)
                {
                    dl.PathArcTo(c, r, MathF.Tau * i / 8f, MathF.Tau * (i + 1) / 8f, 4);
                    dl.PathStroke(Fade(nodeColor), ImDrawFlags.None, S(1.5f));
                }
                break;
            case TimelineNode.Baseline:
                dl.AddRectFilled(c - new Vector2(r + S(1)), c + new Vector2(r + S(1)), Fade(Window), S(2));
                dl.AddRect(c - new Vector2(r), c + new Vector2(r), Fade(nodeColor), S(2), ImDrawFlags.None, S(1.5f));
                break;
            default:
                dl.AddCircleFilled(c, r + S(1), Fade(Window));
                for (var i = 0; i < 6; i++)
                {
                    var a = MathF.Tau * i / 6f;
                    dl.AddCircleFilled(c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r, S(1.2f), Fade(nodeColor));
                }
                break;
        }

        var bodyX = railX + S(16);
        var bodyMin = new Vector2(bodyX, p.Y);
        var bodyMax = new Vector2(p.X + ImGui.GetContentRegionAvail().X, p.Y + h);
        if (highlight)
        {
            Gradient.Horizontal(dl, bodyMin, new Vector2(bodyMin.X + (bodyMax.X - bodyMin.X) * 0.6f, bodyMax.Y), Fade(WithAlpha(Accent, 0.12f)), WithAlpha(Accent, 0f));
        }
        ImGui.SetCursorScreenPos(bodyMin);
        RowFigure[] figures = time is { Length: > 0 } ? [new RowFigure(time, Color: Muted)] : [];
        var clicked = ListRow.Draw(id, selected, icon, title, sub, Muted, figures, badge, badgeTone, height > 0 ? S(height) : 0f, badgeDashed);
        return clicked;
    }

    // ---------- the picture timeline ----------
    // A month heading, then entries: the day on the left (a repeat left blank), a rail with a dot per entry (its shape
    // says how sure the time is, its colour what kind of entry it is), and the entry itself: a row with a wide picture,
    // or a milestone's card with its banner. The rail runs through every entry under a heading.

    public const float DayColumn = 56f;

    // A rail dot: Exact filled, Window a dashed ring, Imported a dotted ring, Baseline a rounded square (tinted fill,
    // solid edge). `radius` is scaled.
    public static void Dot(ImDrawListPtr dl, Vector2 c, float radius, TimelineNode node, uint color)
    {
        switch (node)
        {
            case TimelineNode.Exact:
                dl.AddCircleFilled(c, radius, Fade(color));
                break;
            case TimelineNode.Window:
                dl.AddCircleFilled(c, radius, Fade(Window));
                for (var i = 0; i < 10; i += 2)
                {
                    dl.PathArcTo(c, radius - S(0.75f), MathF.Tau * i / 10f, MathF.Tau * (i + 1) / 10f, 4);
                    dl.PathStroke(Fade(color), ImDrawFlags.None, S(1.5f));
                }
                break;
            case TimelineNode.Imported:
                dl.AddCircleFilled(c, radius, Fade(Window));
                for (var i = 0; i < 9; i++)
                {
                    var a = MathF.Tau * i / 9f;
                    dl.AddCircleFilled(c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (radius - S(0.75f)), S(1.1f), Fade(color));
                }
                break;
            default:
                dl.AddRectFilled(c - new Vector2(radius), c + new Vector2(radius), Fade(Window), S(3));
                dl.AddRectFilled(c - new Vector2(radius), c + new Vector2(radius), Fade(WithAlpha(color, 0.25f)), S(3));
                dl.AddRect(c - new Vector2(radius - S(0.75f)), c + new Vector2(radius - S(0.75f)), Fade(color), S(3), ImDrawFlags.None, S(1.5f));
                break;
        }
    }

    // A month's heading: its name, a rule fading out to the right, and a count.
    public static void Month(string name, string? count)
    {
        var p = ImGui.GetCursorScreenPos();
        var w = ImGui.GetContentRegionAvail().X;
        var dl = ImGui.GetWindowDrawList();
        var top = S(10);
        float nameW, nameH;
        using (Fonts.PushHeading())
        {
            nameW = ImGui.CalcTextSize(name).X;
            nameH = ImGui.GetTextLineHeight();
            dl.AddText(new Vector2(p.X, p.Y + top), Fade(Fg), name);
        }
        var right = p.X + w;
        if (count is { Length: > 0 })
        {
            using (Fonts.PushSmall())
            {
                var cs = ImGui.CalcTextSize(count);
                dl.AddText(new Vector2(right - cs.X, p.Y + top + nameH - cs.Y - S(2)), Fade(Muted), count);
                right -= cs.X + S(Space.Md);
            }
        }
        var x0 = p.X + nameW + S(Space.Md);
        if (right > x0)
        {
            var ly = p.Y + top + nameH * 0.6f;
            Gradient.Horizontal(dl, new Vector2(x0, ly), new Vector2(right, ly + MathF.Max(1f, S(1))), Fade(Rgb(0xffffff, 0.12f)), Rgb(0xffffff, 0f));
        }
        ImGui.Dummy(new Vector2(w, top + nameH + S(6)));
    }

    // The day column and the rail for an entry `h` high at `p`; the dot `dotY` below its top. Returns the body's left.
    private static float Rail(ImDrawListPtr dl, Vector2 p, float h, string? day, TimelineNode node, uint color, float dotY)
    {
        var dayW = S(DayColumn);
        if (day is { Length: > 0 })
        {
            using (Fonts.PushMono())
            {
                var text = Ui.Fit(day, dayW);
                var ts = ImGui.CalcTextSize(text);
                dl.AddText(new Vector2(p.X + dayW - ts.X, p.Y + dotY - ts.Y * 0.5f), Fade(Muted), text);
            }
        }
        var railX = p.X + dayW + S(Space.Md) + S(9);
        dl.AddRectFilled(new Vector2(railX - S(1), p.Y), new Vector2(railX + S(1), p.Y + h), Fade(Rgb(0xffffff, 0.07f)));
        Dot(dl, new Vector2(railX, p.Y + dotY), S(5), node, color);
        return railX + S(9) + S(Space.Md);
    }

    public static float PictureRowHeight => S(56);

    // An entry as a row: a wide picture (88 x 38; `dashed` edges it for a window of time: pass it dimmed), the title over
    // one muted line, the time on the right. Brightens and nudges right on hover. Returns true when clicked.
    public static bool PictureRow(string id, bool selected, string? day, TimelineNode node, uint dotColor, PictureDrawer? picture, string title,
        string? sub, string? time, bool dashed = false)
    {
        var p = ImGui.GetCursorScreenPos();
        var w = ImGui.GetContentRegionAvail().X;
        var h = PictureRowHeight;
        var clicked = ImGui.InvisibleButton(id, new Vector2(w, h));
        var hovered = ImGui.IsItemHovered();
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
        var dl = ImGui.GetWindowDrawList();
        var t = Motion.Follow(id + "##hover", hovered ? 1f : 0f);
        var bodyX = Rail(dl, p, h, day, node, dotColor, S(21));
        var min = new Vector2(bodyX + S(2) * t, p.Y + S(2));
        var max = new Vector2(p.X + w, p.Y + h - S(2));
        var r = S(12);
        if (selected)
        {
            dl.AddRectFilled(min, max, Fade(WithAlpha(Accent, 0.10f)), r);
            dl.AddRect(min, max, Fade(WithAlpha(AccentText, 0.4f)), r);
        }
        else if (t > 0.01f)
        {
            dl.AddRectFilled(min, max, Fade(Rgb(0xffffff, 0.035f * t)), r);
        }
        var cy = (min.Y + max.Y) * 0.5f;
        var pm = new Vector2(min.X + S(7), cy - S(19));
        var px = pm + new Vector2(S(88), S(38));
        dl.AddRectFilled(pm, px, Fade(Nav), S(9));
        if (picture is not null)
        {
            dl.PushClipRect(pm, px, true);
            picture(dl, pm, px);
            dl.PopClipRect();
        }
        else
        {
            Picture.Placeholder(dl, pm, px, S(9));
        }
        if (dashed)
        {
            Ui.DrawDashedRect(dl, pm, px, WithAlpha(Muted, 0.6f), S(9));
        }
        var x = px.X + S(14);
        var right = max.X - S(10);
        if (time is { Length: > 0 })
        {
            using (Fonts.PushMono())
            {
                var ts = ImGui.CalcTextSize(time);
                dl.AddText(new Vector2(right - ts.X, cy - ts.Y * 0.5f), Fade(Muted), time);
                right -= ts.X + S(14);
            }
        }
        var textW = MathF.Max(0f, right - x);
        float bodyH, smallH;
        using (Fonts.PushBody())
        {
            bodyH = ImGui.GetTextLineHeight();
        }
        using (Fonts.PushSmall())
        {
            smallH = ImGui.GetTextLineHeight();
        }
        var hasSub = sub is { Length: > 0 };
        var y = cy - (bodyH + (hasSub ? smallH + S(2) : 0)) * 0.5f;
        dl.AddText(new Vector2(x, y), Fade(Fg), Ui.Fit(title, textW));
        if (hasSub)
        {
            using (Fonts.PushSmall())
            {
                dl.AddText(new Vector2(x, y + bodyH + S(2)), Fade(Muted), Ui.Fit(sub!, textW));
            }
        }
        return clicked;
    }

    public static float MilestoneHeight => S(104);

    // A milestone as a card: its banner on the left (200 x 96) fading into the card, then the title with the time on the
    // right, one muted line and your own words. `edge` tints the card's border (the milestone colour). Lifts on hover;
    // selected draws the accent edge. Returns true when clicked.
    public static bool Milestone(string id, bool selected, string? day, TimelineNode node, uint dotColor, PictureDrawer? picture, string title,
        string? time, string? sub, string? note, uint edge)
    {
        var p = ImGui.GetCursorScreenPos();
        var w = ImGui.GetContentRegionAvail().X;
        var h = MilestoneHeight;
        var clicked = ImGui.InvisibleButton(id, new Vector2(w, h));
        var hovered = ImGui.IsItemHovered();
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
        var dl = ImGui.GetWindowDrawList();
        var t = Motion.Follow(id + "##lift", hovered ? 1f : 0f);
        var bodyX = Rail(dl, p, h, day, node, dotColor, S(21));
        var min = new Vector2(bodyX, p.Y + S(4) - S(2) * t);
        var max = new Vector2(p.X + w, min.Y + S(96));
        var r = S(14);
        if (t > 0.01f)
        {
            Gradient.Shadow(dl, min, max, r, Fade(Rgb(0x000000, 0.45f * t)), S(16), new Vector2(0, S(8) * t));
        }
        dl.AddRectFilled(min, max, Fade(Frame), r);
        var picW = MathF.Min(S(200), (max.X - min.X) * 0.4f);
        var pm = new Vector2(min.X + picW, max.Y);
        dl.AddRectFilled(min, pm, Fade(Nav), r, ImDrawFlags.RoundCornersLeft);
        if (picture is not null)
        {
            dl.PushClipRect(min, pm, true);
            picture(dl, min, pm);
            dl.PopClipRect();
        }
        Gradient.Horizontal(dl, new Vector2(min.X + picW * 0.55f, min.Y), pm, Fade(WithAlpha(Frame, 0f)), Frame);

        var x = pm.X + S(Space.Lg);
        var right = max.X - S(Space.Lg);
        float strongH, smallH, bodyH;
        using (Fonts.PushStrong())
        {
            strongH = ImGui.GetTextLineHeight();
        }
        using (Fonts.PushSmall())
        {
            smallH = ImGui.GetTextLineHeight();
        }
        using (Fonts.PushBody())
        {
            bodyH = ImGui.GetTextLineHeight();
        }
        var hasSub = sub is { Length: > 0 };
        var hasNote = note is { Length: > 0 };
        var gap = S(5);
        var total = strongH + (hasSub ? gap + smallH : 0) + (hasNote ? gap + bodyH : 0);
        var y = (min.Y + max.Y - total) * 0.5f;
        var titleRight = right;
        if (time is { Length: > 0 })
        {
            using (Fonts.PushMono())
            {
                var ts = ImGui.CalcTextSize(time);
                dl.AddText(new Vector2(right - ts.X, y + strongH - ts.Y - S(1)), Fade(Muted), time);
                titleRight -= ts.X + S(10);
            }
        }
        using (Fonts.PushStrong())
        {
            dl.AddText(new Vector2(x, y), Fade(Fg), Ui.Fit(title, MathF.Max(0f, titleRight - x)));
        }
        y += strongH;
        if (hasSub)
        {
            using (Fonts.PushSmall())
            {
                dl.AddText(new Vector2(x, y + gap), Fade(Muted), Ui.Fit(sub!, MathF.Max(0f, right - x)));
            }
            y += gap + smallH;
        }
        if (hasNote)
        {
            dl.AddText(new Vector2(x, y + gap), Fade(Fg2), Ui.Fit($"“{note}”", MathF.Max(0f, right - x)));
        }

        if (selected)
        {
            dl.AddRect(min, max, Fade(Accent), r, ImDrawFlags.None, S(1.5f));
            dl.AddRect(min - new Vector2(S(3)), max + new Vector2(S(3)), Fade(WithAlpha(Accent, 0.18f)), r + S(3), ImDrawFlags.None, S(3));
        }
        else
        {
            dl.AddRect(min, max, Fade(WithAlpha(edge == 0 ? AccentText : edge, 0.24f + 0.16f * t)), r);
        }
        return clicked;
    }

    // A short list of entries around one (an entry's page): a dot shaped like the timeline's, a small picture (56 x 28),
    // the title (strong for `here`, the one the page is about, with a halo on its dot) and when. A rail joins the dots;
    // `last` ends it. Returns true when clicked.
    public static bool Near(string id, bool here, TimelineNode node, uint color, PictureDrawer? picture, string title, string? when, bool last)
    {
        var p = ImGui.GetCursorScreenPos();
        var w = ImGui.GetContentRegionAvail().X;
        float bodyH, smallH;
        using (Fonts.PushBody())
        {
            bodyH = ImGui.GetTextLineHeight();
        }
        using (Fonts.PushSmall())
        {
            smallH = ImGui.GetTextLineHeight();
        }
        var hasWhen = when is { Length: > 0 };
        var content = MathF.Max(S(28), bodyH + (hasWhen ? S(2) + smallH : 0));
        var h = content + S(Space.Lg);
        var clicked = ImGui.InvisibleButton(id, new Vector2(w, h));
        var hovered = ImGui.IsItemHovered() && !here;
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
        var dl = ImGui.GetWindowDrawList();
        var t = Motion.Follow(id + "##hover", hovered ? 1f : 0f);
        var c = new Vector2(p.X + S(8), p.Y + S(14));
        if (!last)
        {
            dl.AddRectFilled(new Vector2(c.X - S(1), c.Y + S(8)), new Vector2(c.X + S(1), p.Y + h + S(14)), Fade(Rgb(0xffffff, 0.07f)));
        }
        if (here)
        {
            dl.AddCircleFilled(c, S(12), Fade(WithAlpha(Accent, 0.22f)));
        }
        Dot(dl, c, S(8), node, color);
        var pm = new Vector2(p.X + S(16) + S(Space.Md), p.Y);
        var px = pm + new Vector2(S(56), S(28));
        dl.AddRectFilled(pm, px, Fade(Nav), S(7));
        if (picture is not null)
        {
            dl.PushClipRect(pm, px, true);
            picture(dl, pm, px);
            dl.PopClipRect();
        }
        var x = px.X + S(Space.Md);
        var textW = MathF.Max(0f, p.X + w - x);
        using (here ? Fonts.PushStrong() : Fonts.PushBody())
        {
            dl.AddText(new Vector2(x, p.Y), Fade(t > 0.01f ? Mix(Fg, AccentText, t) : Fg), Ui.Fit(title, textW));
        }
        if (hasWhen)
        {
            using (Fonts.PushSmall())
            {
                dl.AddText(new Vector2(x, p.Y + bodyH + S(2)), Fade(Muted), Ui.Fit(when!, textW));
            }
        }
        return clicked && !here;
    }
}
