using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

// One cell of a shelf: a name, then a count with an optional note ("+4") and a percentage over a meter; or, for what
// can't be read yet, a dashed note saying what to do ("Open the Titles window once to read"). Never a zero for unknown.
public readonly record struct ShelfCell(string Name, float Fraction = 0f, string? Count = null, string? Percent = null, string? Note = null,
    string? Unknown = null);

// A group's shelf: a card with a picture column on the left (the group's newest art on a glow in its tint, fading into
// the card), then the group's name, a muted caption ("3 kinds") and a figure ("64%") on one line, and its cells side by
// side in equal columns, each one line of name, a mono count, a note and a percentage, and a meter in the tint. A cell
// lifts on hover and opens something; the shelf rises in. Draw-list only.
//
//   var hit = Shelf.Draw("##shelf-companions", new Vector2(w, h), art, "Companions", "3 kinds", "64%", Look.Sky, cells, out var hover, index);
//   if (hit >= 0) { open cells[hit] }
public static class Shelf
{
    public const float PictureWidth = 150f;

    // The least height a shelf needs: its heading and one row of cells (a two-line dashed note fits).
    public static float MinHeight
    {
        get
        {
            var (head, cell) = Heights();
            return S(10) * 2 + head + S(4) + cell;
        }
    }

    // Returns the index of the cell clicked, or -1; `hovered` is the cell under the mouse, or -1 (for its tooltip).
    public static int Draw(string id, Vector2 size, PictureDrawer? picture, string title, string? caption, string? figure, uint color,
        IReadOnlyList<ShelfCell> cells, out int hovered, int index = 0, float pictureWidth = PictureWidth)
    {
        hovered = -1;
        var p = ImGui.GetCursorScreenPos();
        var dl = ImGui.GetWindowDrawList();
        var appear = Motion.Appear(id + "##in", MathF.Min(index, 12) * 0.06f);
        var min = p + new Vector2(0, (1f - appear) * S(Motion.EnterOffset));
        var max = min + size;
        var r = S(Card.Radius + 4);
        var tint = color == 0 ? Accent : color;
        dl.AddRectFilled(min, max, Fade(Frame), r);

        // the picture column: a darker ground, a glow in the tint, the picture, a fade into the card
        var pw = S(pictureWidth);
        var colMax = new Vector2(min.X + pw, max.Y);
        dl.PushClipRect(min, colMax, true);
        dl.AddRectFilled(min, colMax, Fade(Rgb(0x121820)), r, ImDrawFlags.RoundCornersLeft);
        Gradient.Radial(dl, new Vector2(min.X + pw * 0.45f, min.Y + size.Y * 0.55f), new Vector2(pw * 0.75f, size.Y * 0.7f),
            [new Gradient.Stop(0f, Fade(WithAlpha(tint, 0.28f))), new Gradient.Stop(0.75f, Fade(WithAlpha(tint, 0f))), new Gradient.Stop(1f, Fade(WithAlpha(tint, 0f)))]);
        picture?.Invoke(dl, min, colMax);
        Gradient.Horizontal(dl, new Vector2(min.X + pw * 0.55f, min.Y), colMax, Fade(WithAlpha(Frame, 0f)), Fade(Frame));
        dl.PopClipRect();
        dl.AddRect(min, max, Fade(CardBorder), r);

        // the body: heading, then the cells, centred down the card
        var (headH, cellH) = Heights();
        var x0 = colMax.X + S(4);
        var right = max.X - S(14);
        var y = min.Y + MathF.Max(S(10), (size.Y - headH - S(4) - cellH) * 0.5f);
        var padX = S(10);
        var tx = x0 + padX;
        float fw = 0;
        if (figure is { Length: > 0 })
        {
            using (Fonts.PushMono())
            {
                fw = ImGui.CalcTextSize(figure).X;
                dl.AddText(new Vector2(right - padX - fw, y + (headH - ImGui.GetTextLineHeight()) * 0.5f), Fade(Fg2), figure);
            }
        }
        using (Fonts.PushHeading())
        {
            var shown = Ui.Fit(title, MathF.Max(0f, right - padX - fw - S(Space.Md) - tx));
            dl.AddText(new Vector2(tx, y), Fade(Fg), shown);
            tx += ImGui.CalcTextSize(shown).X + S(10);
        }
        if (caption is { Length: > 0 })
        {
            using (Fonts.PushSmall())
            {
                var room = right - padX - fw - S(Space.Md) - tx;
                if (room > S(24))
                {
                    dl.AddText(new Vector2(tx, y + (headH - ImGui.GetTextLineHeight()) * 0.75f), Fade(Muted), Ui.Fit(caption, room));
                }
            }
        }
        y += headH + S(4);

        var n = Math.Max(1, cells.Count);
        var gap = S(8);
        var cellW = (right - x0 - gap * (n - 1)) / n;
        var clicked = -1;
        for (var i = 0; i < cells.Count; i++)
        {
            var cmin = new Vector2(x0 + i * (cellW + gap), y);
            ImGui.SetCursorScreenPos(cmin);
            if (ImGui.InvisibleButton($"{id}##cell{i}", new Vector2(cellW, cellH)))
            {
                clicked = i;
            }
            var hot = ImGui.IsItemHovered();
            if (hot)
            {
                hovered = i;
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            }
            var t = Motion.Follow($"{id}##lift{i}", hot ? 1f : 0f);
            var lift = new Vector2(0, -S(2) * t);
            DrawCell(dl, $"{id}##cell{i}", cmin + lift, new Vector2(cellW, cellH), cells[i], tint, t, appear);
        }
        ImGui.SetCursorScreenPos(p);
        ImGui.Dummy(size);
        return clicked;
    }

    private static void DrawCell(ImDrawListPtr dl, string id, Vector2 min, Vector2 size, ShelfCell c, uint tint, float hover, float appear)
    {
        if (hover > 0.01f)
        {
            dl.AddRectFilled(min, min + size, Fade(Rgb(0xffffff, 0.045f * hover)), S(10));
        }
        var x = min.X + S(10);
        var w = size.X - S(20);
        var y = min.Y + S(8);
        dl.AddText(new Vector2(x, y), Fade(Fg), Ui.Fit(c.Name, w));
        y += ImGui.GetTextLineHeight() + S(5);
        if (c.Unknown is { Length: > 0 } unknown)
        {
            using (Fonts.PushSmall())
            {
                var lines = Ui.WrapLines(unknown, w - S(14));
                if (lines.Count > 2)
                {
                    lines = [lines[0], Ui.Fit(string.Join(" ", lines.GetRange(1, lines.Count - 1)), w - S(14))];
                }
                var lh = ImGui.GetTextLineHeight();
                var boxH = lines.Count * lh + S(8);
                Ui.DrawDashedRect(dl, new Vector2(x, y), new Vector2(x + w, y + boxH), WithAlpha(Fg, 0.3f), S(8));
                for (var i = 0; i < lines.Count; i++)
                {
                    dl.AddText(new Vector2(x + S(7), y + S(4) + i * lh), Fade(Muted), lines[i]);
                }
            }
            return;
        }
        using (Fonts.PushMono())
        {
            var lh = ImGui.GetTextLineHeight();
            float pw = 0;
            if (c.Percent is { Length: > 0 } pct)
            {
                pw = ImGui.CalcTextSize(pct).X;
                dl.AddText(new Vector2(x + w - pw, y), Fade(c.Fraction >= 1f ? Safe : Fg2), pct);
            }
            var cx = x;
            if (c.Count is { Length: > 0 } count)
            {
                var shown = Ui.Fit(count, w - pw - S(Space.Sm));
                dl.AddText(new Vector2(cx, y), Fade(Muted), shown);
                cx += ImGui.CalcTextSize(shown).X + S(6);
            }
            if (c.Note is { Length: > 0 } note && cx + ImGui.CalcTextSize(note).X < x + w - pw - S(Space.Sm))
            {
                dl.AddText(new Vector2(cx, y), Fade(Safe), note);
            }
            y += lh + S(5);
        }
        var barH = S(5);
        dl.AddRectFilled(new Vector2(x, y), new Vector2(x + w, y + barH), Fade(Nav), barH * 0.5f);
        var f = Motion.Follow(id + "##fill", Math.Clamp(c.Fraction, 0f, 1f), Motion.Fill) * appear;
        if (f > 0)
        {
            Gradient.Fill(dl, new Vector2(x, y), new Vector2(x + MathF.Max(barH, w * f), y + barH), tint, barH * 0.5f);
        }
    }

    // The heading's height and a cell's (the taller of a count with its meter and a two-line dashed note).
    private static (float Head, float Cell) Heights()
    {
        float head, body = ImGui.GetTextLineHeight(), mono, small;
        using (Fonts.PushHeading())
        {
            head = ImGui.GetTextLineHeight();
        }
        using (Fonts.PushMono())
        {
            mono = ImGui.GetTextLineHeight();
        }
        using (Fonts.PushSmall())
        {
            small = ImGui.GetTextLineHeight();
        }
        var known = mono + S(5) + S(5);
        var unknown = small * 2 + S(8);
        return (head, S(8) * 2 + body + S(5) + MathF.Max(known, unknown));
    }
}
