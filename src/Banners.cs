using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

// A page head drawn on a picture (a home page's greeting on the character's own art): the picture covers a wide rounded
// panel, darkened from the left and from the foot so the text on it stays readable; a tag at the top; at the foot an
// avatar, the title and one line; at the right up to two figures on glass that open something (they lift on hover).
// Returns the index of the figure clicked, or -1. Draw-list only; rises in.
//
//   var clicked = BannerHead.Draw("##home-head", Picture.Drifting(banner, S(Card.Radius + 6)), "Paladin", avatar,
//       "Good evening, Akzios", "Paladin 100 · main story done", [open, reset], ["What's still open", null]);
public static class BannerHead
{
    public const float DefaultHeight = 168f;
    public const float Rounding = Card.Radius + 6f;

    public static int Draw(string id, PictureDrawer? backdrop, string? tag, IconDrawer? avatar, string title, string? subtitle,
        IReadOnlyList<Figure> figures, IReadOnlyList<string?>? tooltips = null, float height = DefaultHeight)
    {
        var p = ImGui.GetCursorScreenPos();
        var w = ImGui.GetContentRegionAvail().X;
        var h = S(height);
        var dl = ImGui.GetWindowDrawList();
        var appear = Motion.Appear(id + "##in");
        var min = p + new Vector2(0, (1f - appear) * S(Motion.EnterOffset));
        var max = min + new Vector2(w, h);
        var r = S(Rounding);

        dl.AddRectFilled(min, max, Fade(Nav), r);
        if (backdrop is not null)
        {
            dl.PushClipRect(min, max, true);
            backdrop(dl, min, max);
            dl.PopClipRect();
        }
        // readable text: dark from the left, and from the foot up
        Gradient.Rect(dl, min, max, [new Gradient.Stop(0f, Fade(WithAlpha(Window, 0.94f))), new Gradient.Stop(0.42f, Fade(WithAlpha(Window, 0.62f))),
            new Gradient.Stop(1f, Fade(WithAlpha(Window, 0.12f)))], r, horizontal: true);
        Gradient.Rect(dl, new Vector2(min.X, min.Y + h * 0.38f), max, [new Gradient.Stop(0f, Fade(WithAlpha(Window, 0f))),
            new Gradient.Stop(1f, Fade(WithAlpha(Window, 0.7f)))], r, ImDrawFlags.RoundCornersBottom);
        dl.AddRect(min, max, Fade(CardBorder), r);

        var padX = S(Space.Xl + 2);
        var padB = S(Space.Lg + 4);
        if (tag is { Length: > 0 })
        {
            Picture.Tag(dl, min + new Vector2(padX, S(Space.Md + 6)), tag, maxWidth: w * 0.5f);
        }

        // right: the figures, on glass
        var clicked = -1;
        var tileW = S(PageHead.TileWidth);
        var tileH = PageHead.Height;
        var gap = S(Space.Sm + 2);
        var shown = Math.Min(figures.Count, 2);
        var tx = max.X - S(Space.Xl) - (shown * tileW + Math.Max(0, shown - 1) * gap);
        var leftOfTiles = shown == 0 ? max.X - padX : tx - S(Space.Lg);
        for (var i = 0; i < shown; i++)
        {
            var at = new Vector2(tx + i * (tileW + gap), max.Y - padB - tileH);
            ImGui.SetCursorScreenPos(at);
            if (ImGui.InvisibleButton($"{id}-figure-{i}", new Vector2(tileW, tileH)))
            {
                clicked = i;
            }
            var hovered = ImGui.IsItemHovered();
            if (hovered)
            {
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                if (tooltips is not null && i < tooltips.Count && tooltips[i] is { Length: > 0 } tip)
                {
                    Ui.Tooltip(tip);
                }
            }
            var t = Motion.Follow($"{id}-figure-{i}##lift", hovered ? 1f : 0f);
            PageHead.Tile(dl, at - new Vector2(0, S(2) * t), new Vector2(tileW, tileH), figures[i], WithAlpha(Window, 0.62f),
                t > 0.01f ? WithAlpha(AccentText, 0.1f + 0.22f * t) : Rgb(0xffffff, 0.09f));
        }

        // left: the avatar, the title and its line, sitting on the foot
        float titleH, lineH = 0;
        using (Fonts.PushTitle())
        {
            titleH = ImGui.GetTextLineHeight();
        }
        if (subtitle is { Length: > 0 })
        {
            using (Fonts.PushBody())
            {
                lineH = ImGui.GetTextLineHeight() + S(4);
            }
        }
        var x = min.X + padX;
        var foot = max.Y - padB;
        var textH = titleH + lineH;
        if (avatar is not null)
        {
            var size = S(60);
            avatar(dl, new Vector2(x, foot - size), size);
            x += size + S(Space.Lg);
            foot -= (size - textH) * 0.5f; // the text centred on the avatar
        }
        var textW = MathF.Max(0f, leftOfTiles - x);
        using (Fonts.PushTitle())
        {
            dl.AddText(new Vector2(x, foot - textH), Fade(Fg), Ui.Fit(title, textW));
        }
        if (subtitle is { Length: > 0 })
        {
            using (Fonts.PushBody())
            {
                dl.AddText(new Vector2(x, foot - lineH + S(4)), Fade(Fg2), Ui.Fit(subtitle, textW));
            }
        }

        ImGui.SetCursorScreenPos(p);
        ImGui.Dummy(new Vector2(w, h));
        return clicked;
    }
}

// A picture tile in a strip (a home page's "Lately"): a wide picture with rounded corners, a title under it and one muted
// line (when it happened). `dashed` marks something known only within a window of time: a dashed edge (pass the
// picture dimmed). Lifts on hover; the caller rises it in (Motion.Rise). Returns true when clicked.
public static class FilmTile
{
    public static float Height(float pictureHeight)
    {
        float body, small;
        using (Fonts.PushBody())
        {
            body = ImGui.GetTextLineHeight();
        }
        using (Fonts.PushSmall())
        {
            small = ImGui.GetTextLineHeight();
        }
        return S(pictureHeight) + S(Space.Sm) + body + S(2) + small;
    }

    public static bool Draw(string id, float width, float pictureHeight, PictureDrawer? picture, string title, string? line, bool dashed = false,
        string? tooltip = null)
    {
        var p = ImGui.GetCursorScreenPos();
        var h = Height(pictureHeight);
        var clicked = ImGui.InvisibleButton(id, new Vector2(width, h));
        var hovered = ImGui.IsItemHovered();
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            if (tooltip is { Length: > 0 })
            {
                Ui.Tooltip(tooltip);
            }
        }
        var dl = ImGui.GetWindowDrawList();
        var t = Motion.Follow(id + "##lift", hovered ? 1f : 0f);
        var r = S(Card.Radius + 1);
        var min = p - new Vector2(0, S(3) * t);
        var max = min + new Vector2(width, S(pictureHeight));
        if (t > 0.01f)
        {
            Gradient.Shadow(dl, min, max, r, Fade(Rgb(0x000000, 0.45f * t)), S(16), new Vector2(0, S(8) * t));
        }
        dl.AddRectFilled(min, max, Fade(Nav), r);
        if (picture is not null)
        {
            dl.PushClipRect(min, max, true);
            picture(dl, min, max);
            dl.PopClipRect();
        }
        else
        {
            Picture.Placeholder(dl, min, max, r);
        }
        if (dashed)
        {
            Ui.DrawDashedRect(dl, min, max, WithAlpha(Muted, 0.6f), r);
        }
        else
        {
            dl.AddRect(min, max, Fade(t > 0.01f ? WithAlpha(AccentText, 0.25f * t) : CardBorder), r);
        }

        var y = p.Y + S(pictureHeight) + S(Space.Sm);
        using (Fonts.PushBody())
        {
            dl.AddText(new Vector2(p.X, y), Fade(Fg), Ui.Fit(title, width));
            y += ImGui.GetTextLineHeight() + S(2);
        }
        if (line is { Length: > 0 })
        {
            using (Fonts.PushSmall())
            {
                dl.AddText(new Vector2(p.X, y), Fade(Muted), Ui.Fit(line, width));
            }
        }
        return clicked;
    }
}
