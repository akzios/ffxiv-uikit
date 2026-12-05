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
}
