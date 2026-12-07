using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

// One figure for a page header: a label, a value (mono; gil adds the coin) and a short caption that says how fresh or
// how sure it is ("live", "2 h ago", "estimate"). Never shows an estimate as a fact: the caption carries it.
// `Text` shows a word value ("Not yet", a mechanic's name) in the strong body font instead of large mono figures,
// sitting on the same baseline, shortened with an ellipsis when it does not fit.
// `Icon` draws a small picture before the label (what the figure is about); `Fill` 0..1 a short bar beside the value
// (-1: none), for a share ("61%" collected) or how far into a period.
// `Tooltip` explains the figure on hover (PageHead).
public readonly record struct Figure(string Label, string Value, string? Caption = null, uint ValueColor = 0, uint CaptionColor = 0, bool Gil = false,
    bool Text = false, IconDrawer? Icon = null, float Fill = -1f, string? Tooltip = null);

// The page header of the redesign: title and one muted line on the left, up to four figure tiles on the right.
public static class PageHead
{
    public const float TileWidth = 132f;

    public static float Height
    {
        get
        {
            float body, small, mono;
            using (Fonts.PushBody())
            {
                body = ImGui.GetTextLineHeight();
            }
            using (Fonts.PushSmall())
            {
                small = ImGui.GetTextLineHeight();
            }
            using (Fonts.PushMonoLarge())
            {
                mono = ImGui.GetTextLineHeight();
            }
            return S(10) * 2 + small * 2 + mono + S(4) + 0 * body;
        }
    }

    // Draws the header across the content width and moves the cursor under it.
    public static void Draw(string title, string? subtitle, params Figure[] figures) => Draw(null, title, subtitle, figures);

    // The same with a control right after the title, `actionSize`, centred on the title line (a picker of what the
    // page shows: Ui.DropdownChip). `action` draws it at the cursor.
    public static void Draw(string title, string? subtitle, Vector2 actionSize, Action action, params Figure[] figures)
        => Draw(null, title, subtitle, figures, actionSize, action);

    // The same with a 44 px picture before the title (an item's icon when the page shows one item).
    public static void Draw(IconDrawer? icon, string title, string? subtitle, params Figure[] figures) => Draw(icon, title, subtitle, figures, default, null);

    // The same with a wide picture before the title (a duty's banner), `pictureWidth` x `pictureHeight` (unscaled),
    // with rounded corners and a soft shadow.
    public static void Draw(PictureDrawer picture, float pictureWidth, float pictureHeight, string title, string? subtitle, params Figure[] figures)
        => Draw(null, title, subtitle, figures, default, null, picture, new Vector2(pictureWidth, pictureHeight));

    // The same with a state pill leading the muted line ("Unlocked · not cleared" before "Savage · Endwalker · level 90"):
    // what the page's subject is to you, beside what it is.
    public static void Draw(PictureDrawer picture, float pictureWidth, float pictureHeight, string title, BadgeSpec status, string? subtitle,
        params Figure[] figures)
        => Draw(null, title, subtitle, figures, default, null, picture, new Vector2(pictureWidth, pictureHeight), status);

    // The same with a 44 px picture and a state pill leading the muted line.
    public static void Draw(IconDrawer? icon, string title, BadgeSpec status, string? subtitle, params Figure[] figures)
        => Draw(icon, title, subtitle, figures, default, null, null, default, status);

    private static void Draw(IconDrawer? icon, string title, string? subtitle, Figure[] figures, Vector2 actionSize, Action? action,
        PictureDrawer? picture = null, Vector2 pictureSize = default, BadgeSpec? status = null)
    {
        var start = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        var h = Height;
        var tileW = S(TileWidth);
        var gap = S(Space.Sm) + S(2);
        var tilesW = figures.Length == 0 ? 0 : figures.Length * tileW + (figures.Length - 1) * gap;

        // left: title and subtitle, bottom-aligned with the tiles
        float titleH, subH = 0;
        using (Fonts.PushTitle())
        {
            titleH = ImGui.GetTextLineHeight();
        }
        if (subtitle is { Length: > 0 } || status is not null)
        {
            using (Fonts.PushBody())
            {
                subH = MathF.Max(ImGui.GetTextLineHeight(), status is null ? 0f : Badge.HeightAt()) + S(6);
            }
        }
        var y = start.Y + h - titleH - subH;
        var dl = ImGui.GetWindowDrawList();
        var x = start.X;
        if (icon is not null)
        {
            var size = S(44);
            icon(dl, new Vector2(x, y + (titleH + subH - size) * 0.5f), size); // centred on the title and subtitle
            x += size + S(Space.Md);
        }
        else if (picture is not null)
        {
            var size = new Vector2(S(pictureSize.X), S(pictureSize.Y));
            // centred on the title and subtitle, but kept inside the header: a banner taller than the text (69 px
            // against 44) would otherwise hang ~12 px below the Dummy and over the content under the header
            var py = y + (titleH + subH - size.Y) * 0.5f;
            var pmin = new Vector2(x, MathF.Max(start.Y, MathF.Min(py, start.Y + h - size.Y)));
            var appear = Motion.Appear("##pagehead-picture-" + title);
            Gradient.Shadow(dl, pmin, pmin + size, S(14), Fade(Rgb(0x000000, 0.4f * appear)), S(16), new Vector2(0, S(8)));
            picture(dl, pmin, pmin + size);
            x += size.X + S(Space.Lg);
        }
        var textW = width - tilesW - S(Space.Lg) - (x - start.X);
        Vector2 actionAt;
        using (Fonts.PushTitle())
        {
            var actionW = action != null ? actionSize.X + S(Space.Md) : 0f;
            var shown = Ui.Fit(title, MathF.Max(0f, textW - actionW));
            dl.AddText(new Vector2(x, y), Fade(Fg), shown);
            actionAt = new Vector2(x + ImGui.CalcTextSize(shown).X + S(Space.Md), y + (titleH - actionSize.Y) * 0.5f);
        }
        if (action != null)
        {
            ImGui.SetCursorScreenPos(actionAt);
            action();
            ImGui.SetCursorScreenPos(start);
        }
        if (subtitle is { Length: > 0 } || status is not null)
        {
            using (Fonts.PushBody())
            {
                // the pill and the line share one middle
                var lineY = y + titleH + S(6);
                var mid = lineY + (subH - S(6)) * 0.5f;
                var sx = x;
                if (status is { } st)
                {
                    var bh = Badge.HeightAt();
                    var bp = new Vector2(x, mid - bh * 0.5f);
                    // both return the x after the pill and its 4 px gap
                    var after = st.Dashed ? Badge.DrawDashedAt(dl, bp, st.Text) : Badge.DrawAt(dl, bp, st.Text, st.Tone, x + textW);
                    var bw = MathF.Max(0f, after - bp.X - S(Space.Xs));
                    if (st.Tooltip is { Length: > 0 } tip && bw > 0 && ImGui.IsMouseHoveringRect(bp, bp + new Vector2(bw, bh)) && ImGui.IsWindowHovered())
                    {
                        Ui.Tooltip(tip);
                    }
                    sx = after + S(Space.Sm) - S(Space.Xs);
                }
                if (subtitle is { Length: > 0 })
                {
                    dl.AddText(new Vector2(sx, mid - ImGui.GetTextLineHeight() * 0.5f), Fade(Muted), Ui.Fit(subtitle, textW - (sx - x)));
                }
            }
        }

        // right: the tiles
        var tx = start.X + width - tilesW;
        foreach (var f in figures)
        {
            Tile(dl, new Vector2(tx, start.Y), new Vector2(tileW, h), f);
            if (f.Tooltip is { Length: > 0 } tip && ImGui.IsMouseHoveringRect(new Vector2(tx, start.Y), new Vector2(tx + tileW, start.Y + h)) && ImGui.IsWindowHovered())
            {
                Ui.Tooltip(tip);
            }
            tx += tileW + gap;
        }
        ImGui.Dummy(new Vector2(width, h));
    }

    // One tile drawn with the draw list (no widget). Used by Draw; also usable on its own. `surface` and `edge` (0: the
    // card's) let it sit on a picture as glass (BannerHead).
    public static void Tile(ImDrawListPtr dl, Vector2 p, Vector2 size, Figure f, uint surface = 0, uint edge = 0)
    {
        dl.AddRectFilled(p, p + size, Fade(surface == 0 ? Frame : surface), S(10));
        dl.AddRect(p, p + size, Fade(edge == 0 ? Stroke : edge), S(10));
        var x = p.X + S(Space.Md);
        var y = p.Y + S(10);
        var inner = size.X - S(Space.Md) * 2;
        using (Fonts.PushSmall())
        {
            var lx = x;
            if (f.Icon is { } icon)
            {
                var isz = ImGui.GetTextLineHeight() + S(2);
                icon(dl, new Vector2(x, y - S(1)), isz);
                lx += isz + S(Space.Xs) + S(2);
            }
            dl.AddText(new Vector2(lx, y), Fade(Muted), Ui.Fit(f.Label, inner - (lx - x)));
            y += ImGui.GetTextLineHeight() + (f.Icon is null ? 0 : S(2));
        }
        if (f.Text)
        {
            float line;
            using (Fonts.PushMonoLarge())
            {
                line = ImGui.GetTextLineHeight();
            }
            using (Fonts.PushStrong())
            {
                var th = ImGui.GetTextLineHeight();
                dl.AddText(new Vector2(x, y + line - th - S(1)), Fade(f.ValueColor == 0 ? Fg : f.ValueColor), Ui.Fit(f.Value, inner));
            }
            y += line + S(2);
        }
        else
        using (Fonts.PushMonoLarge())
        {
            var value = Ui.Fit(f.Value, inner - (f.Gil ? Gil.UnitWidth : 0));
            dl.AddText(new Vector2(x, y), Fade(f.ValueColor == 0 ? Fg : f.ValueColor), value);
            if (f.Fill >= 0)
            {
                // a short bar after the value, centred on its line
                var vx = x + ImGui.CalcTextSize(value).X + S(Space.Sm);
                var bh = S(5);
                var by = y + (ImGui.GetTextLineHeight() - bh) * 0.5f;
                var bw = x + inner - vx;
                if (bw > S(16))
                {
                    dl.AddRectFilled(new Vector2(vx, by), new Vector2(vx + bw, by + bh), Fade(Track), bh * 0.5f);
                    var fill = Math.Clamp(f.Fill, 0f, 1f);
                    if (fill > 0.001f)
                    {
                        Gradient.Fill(dl, new Vector2(vx, by), new Vector2(vx + MathF.Max(bh, bw * fill), by + bh), Accent, bh * 0.5f);
                    }
                }
            }
            if (f.Gil)
            {
                Gil.DrawUnitAt(dl, new Vector2(x + ImGui.CalcTextSize(value).X, y));
            }
            y += ImGui.GetTextLineHeight() + S(2);
        }
        if (f.Caption is { Length: > 0 } caption)
        {
            using (Fonts.PushSmall())
            {
                dl.AddText(new Vector2(x, y), Fade(f.CaptionColor == 0 ? Muted : f.CaptionColor), Ui.Fit(caption, inner));
            }
        }
    }
}
