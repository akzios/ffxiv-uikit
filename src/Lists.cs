using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

// Draws an item's picture into a square at a screen position (a game icon, an avatar, a tinted glyph).
public delegate void IconDrawer(ImDrawListPtr dl, Vector2 pos, float size);

// The selected-row look shared by every list: a soft accent fill with a thin accent outline.
public static class RowLook
{
    public static void Selected(ImDrawListPtr dl, Vector2 min, Vector2 max)
    {
        dl.AddRectFilled(min, max, Fade(AccentSoft), S(8));
        dl.AddRect(min, max, Fade(WithAlpha(AccentText, 0.45f)), S(8));
    }

    public static void Hovered(ImDrawListPtr dl, Vector2 min, Vector2 max) => dl.AddRectFilled(min, max, Fade(HoverFill), S(8));

    // The hover fill at `amount` (0..1): fades in and out with Motion.Follow.
    public static void Hovered(ImDrawListPtr dl, Vector2 min, Vector2 max, float amount) => dl.AddRectFilled(min, max, Fade(WithAlpha(HoverFill, amount)), S(8));

    // A row being dragged to reorder: lifted over the list on a soft drop shadow, an accent tint and an accent edge.
    public static void Dragged(ImDrawListPtr dl, Vector2 min, Vector2 max)
    {
        Gradient.Shadow(dl, min, max, S(8), Fade(Rgb(0x000000, 0.45f)), S(14), new Vector2(0, S(6)));
        dl.AddRectFilled(min, max, Fade(Frame), S(8));
        dl.AddRectFilled(min, max, Fade(WithAlpha(Accent, 0.18f)), S(8));
        dl.AddRect(min, max, Fade(Accent), S(8), ImDrawFlags.None, S(1.5f));
    }
}

// One row of a list on the left of a page (places, actions, retainers, plans, ideas): an icon, a title over one muted
// line, and up to two right-aligned figures. `badge` (optional) is a tinted status pill just left of the figures, in
// `badgeTone` (a grade, a state). Hover and selection use RowLook. Returns true when clicked.
public static class ListRow
{
    public static float Height => S(56);

    public static bool Draw(string id, bool selected, IconDrawer? icon, string title, string? sub = null, uint subColor = 0,
        string? right = null, uint rightColor = 0, string? right2 = null, uint right2Color = 0, float right2Width = 0f,
        string? badge = null, Tone badgeTone = Tone.Neutral)
    {
        var w = ImGui.GetContentRegionAvail().X;
        var h = Height;
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, new Vector2(w, h));
        var hovered = ImGui.IsItemHovered();
        var dl = ImGui.GetWindowDrawList();
        var hover = Motion.Follow(id + "##hover", hovered ? 1f : 0f);
        if (selected)
        {
            RowLook.Selected(dl, p, p + new Vector2(w, h));
        }
        else if (hover > 0.01f)
        {
            RowLook.Hovered(dl, p, p + new Vector2(w, h), hover);
        }
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }

        var pad = S(Space.Md);
        var x = p.X + pad;
        if (icon is not null)
        {
            var size = S(32);
            icon(dl, new Vector2(x, p.Y + (h - size) * 0.5f), size);
            x += size + pad;
        }

        var rightEdge = p.X + w - pad;
        using (Fonts.PushMono())
        {
            var cy = p.Y + (h - ImGui.GetTextLineHeight()) * 0.5f;
            if (right2 is { Length: > 0 })
            {
                var rw = right2Width > 0 ? right2Width : ImGui.CalcTextSize(right2).X;
                dl.AddText(new Vector2(rightEdge - ImGui.CalcTextSize(right2).X, cy), Fade(right2Color == 0 ? Fg : right2Color), right2);
                rightEdge -= rw + S(Space.Lg);
            }
            if (right is { Length: > 0 })
            {
                var rw = ImGui.CalcTextSize(right).X;
                dl.AddText(new Vector2(rightEdge - rw, cy), Fade(rightColor == 0 ? Fg : rightColor), right);
                rightEdge -= rw + S(Space.Lg);
            }
        }

        if (badge is { Length: > 0 })
        {
            float bw;
            using (Fonts.PushSmallStrong())
            {
                bw = ImGui.CalcTextSize(badge).X + S(16);
            }
            var bh = Badge.HeightAt(true);
            Badge.DrawAt(dl, new Vector2(rightEdge - bw, p.Y + (h - bh) * 0.5f), badge, badgeTone, roomy: true);
            rightEdge -= bw + S(Space.Md);
        }

        var textW = MathF.Max(0, rightEdge - x);
        float bodyH = ImGui.GetTextLineHeight(), smallH;
        using (Fonts.PushSmall())
        {
            smallH = ImGui.GetTextLineHeight();
        }
        var hasSub = sub is { Length: > 0 };
        var top = p.Y + (h - bodyH - (hasSub ? smallH + S(2) : 0)) * 0.5f;
        dl.AddText(new Vector2(x, top), Fade(Fg), Ui.Fit(title, textW));
        if (hasSub)
        {
            using (Fonts.PushSmall())
            {
                dl.AddText(new Vector2(x, top + bodyH + S(2)), Fade(subColor == 0 ? Muted : subColor), Ui.Fit(sub!, textW));
            }
        }
        return clicked;
    }

    // The same row with up to two right-hand figures that each carry a caption under them ("1.2M" over "after tax",
    // "high" over "2 h ago"), rightmost first in `figures`. A figure with a caption sits on the title line and its
    // caption on the second line; one without is centered. `height` 0 is Height (56 px); a row inside a card may be
    // shorter (44 px). The last item is the row, so ImGui.IsItemHovered() after the call is the row's hover (for a
    // hover card). Returns true when clicked.
    public static bool Draw(string id, bool selected, IconDrawer? icon, string title, string? sub, uint subColor,
        System.Collections.Generic.IReadOnlyList<RowFigure> figures, string? badge = null, Tone badgeTone = Tone.Neutral, float height = 0f,
        bool badgeDashed = false, PictureDrawer? picture = null, float pictureWidth = 40f, float pictureHeight = 40f, bool pictureDashed = false,
        bool pictureDim = false, float lineFill = -1f, uint lineFillColor = 0)
    {
        var w = ImGui.GetContentRegionAvail().X;
        var h = height > 0 ? height : Height;
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, new Vector2(w, h));
        var hovered = ImGui.IsItemHovered();
        var dl = ImGui.GetWindowDrawList();
        var hover = Motion.Follow(id + "##hover", hovered ? 1f : 0f);
        if (selected)
        {
            RowLook.Selected(dl, p, p + new Vector2(w, h));
        }
        else if (hover > 0.01f)
        {
            RowLook.Hovered(dl, p, p + new Vector2(w, h), hover);
        }
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }

        var pad = S(Space.Md);
        var x = p.X + pad;
        if (picture is not null)
        {
            // a picture in place of the icon: a square thumb (40 px) or a wide banner (96 x 40), with rounded corners
            var size = new Vector2(S(pictureWidth), S(pictureHeight));
            var pmin = new Vector2(p.X + S(Space.Sm), p.Y + (h - size.Y) * 0.5f);
            var pmax = pmin + size;
            dl.PushClipRect(pmin, pmax, true);
            picture(dl, pmin, pmax);
            dl.PopClipRect();
            if (pictureDim)
            {
                dl.AddRectFilled(pmin, pmax, Fade(WithAlpha(Window, 0.5f)), S(8));
            }
            if (pictureDashed)
            {
                Ui.DrawDashedRect(dl, pmin, pmax, WithAlpha(Fg, 0.4f), S(8));
            }
            x = pmax.X + S(Space.Md + 2);
        }
        else if (icon is not null)
        {
            var size = h < S(50) ? S(28) : S(32);
            icon(dl, new Vector2(x, p.Y + (h - size) * 0.5f), size);
            x += size + pad;
        }

        float bodyH = ImGui.GetTextLineHeight(), smallH;
        using (Fonts.PushSmall())
        {
            smallH = ImGui.GetTextLineHeight();
        }
        var hasSub = sub is { Length: > 0 };
        var twoLines = hasSub || System.Linq.Enumerable.Any(figures, f => f.Caption is { Length: > 0 } || f.Fill >= 0);
        var barH = lineFill >= 0 ? S(5) + S(Space.Sm) : 0f;
        var top = p.Y + (h - bodyH - (twoLines ? smallH + S(2) : 0) - barH) * 0.5f;
        var subY = top + bodyH + S(2);
        var mid = p.Y + (h - bodyH) * 0.5f;

        var rightEdge = p.X + w - pad;
        var maxCaption = w * 0.4f;
        foreach (var f in figures)
        {
            float vw, cw = 0f;
            using (Fonts.PushMono())
            {
                vw = f.Gil ? Gil.Width(f.Value) : ImGui.CalcTextSize(f.Value).X;
            }
            var caption = "";
            if (f.Caption is { Length: > 0 })
            {
                using (Fonts.PushSmall())
                {
                    caption = Ui.Fit(f.Caption, maxCaption);
                    cw = ImGui.CalcTextSize(caption).X;
                }
            }
            var colW = MathF.Max(MathF.Max(vw, cw), f.Width > 0 ? S(f.Width) : f.Fill >= 0 ? S(64) : 0f);
            var vy = caption.Length > 0 || f.Fill >= 0 ? top : mid;
            using (Fonts.PushMono())
            {
                var color = f.Color == 0 ? Fg : f.Color;
                if (f.Gil)
                {
                    Gil.DrawRight(dl, rightEdge, vy, f.Value, color);
                }
                else
                {
                    dl.AddText(new Vector2(rightEdge - vw, vy), Fade(color), f.Value);
                }
            }
            if (caption.Length > 0)
            {
                using (Fonts.PushSmall())
                {
                    dl.AddText(new Vector2(rightEdge - cw, subY), Fade(f.CaptionColor == 0 ? Muted : f.CaptionColor), caption);
                }
            }
            else if (f.Fill >= 0)
            {
                // a progress figure: a 4 px bar on the second line, under the value, moving from its last value
                var bh = S(4);
                var by = subY + (smallH - bh) * 0.5f;
                var bmin = new Vector2(rightEdge - colW, by);
                dl.AddRectFilled(bmin, new Vector2(rightEdge, by + bh), Fade(Track), bh * 0.5f);
                var fill = Motion.Follow(id + "##fill", Math.Clamp(f.Fill, 0f, 1f), Motion.Fill);
                if (fill > 0.001f)
                {
                    Gradient.Fill(dl, bmin, new Vector2(bmin.X + MathF.Max(bh, colW * fill), by + bh), f.Color == 0 ? Accent : f.Color, bh * 0.5f);
                }
            }
            rightEdge -= colW + S(Space.Lg);
        }

        if (badge is { Length: > 0 })
        {
            float bw;
            using (Fonts.PushSmallStrong())
            {
                bw = ImGui.CalcTextSize(badge).X + S(16);
            }
            var bh = Badge.HeightAt(true);
            if (badgeDashed)
            {
                Badge.DrawDashedAt(dl, new Vector2(rightEdge - bw, p.Y + (h - bh) * 0.5f), badge, roomy: true);
            }
            else
            {
                Badge.DrawAt(dl, new Vector2(rightEdge - bw, p.Y + (h - bh) * 0.5f), badge, badgeTone, roomy: true);
            }
            rightEdge -= bw + S(Space.Md);
        }

        var textW = MathF.Max(0, rightEdge - x);
        dl.AddText(new Vector2(x, hasSub || barH > 0 ? top : mid), Fade(Fg), Ui.Fit(title, textW));
        if (hasSub)
        {
            using (Fonts.PushSmall())
            {
                dl.AddText(new Vector2(x, subY), Fade(subColor == 0 ? Muted : subColor), Ui.Fit(sub!, textW));
            }
        }
        if (barH > 0)
        {
            // a progress bar under the text, across its width (a goal's progress), moving from its last value
            // under the second line whenever `top` left room for one (a figure's caption sits there even without a sub)
            var by = (twoLines ? subY + smallH : top + bodyH) + S(Space.Sm);
            var bh = S(5);
            var right = p.X + w - pad;
            dl.AddRectFilled(new Vector2(x, by), new Vector2(right, by + bh), Fade(Track), bh * 0.5f);
            var fill = Motion.Follow(id + "##line", Math.Clamp(lineFill, 0f, 1f), Motion.Fill);
            if (fill > 0.001f)
            {
                Gradient.Fill(dl, new Vector2(x, by), new Vector2(x + MathF.Max(bh, (right - x) * fill), by + bh), lineFillColor == 0 ? Accent : lineFillColor, bh * 0.5f);
            }
        }
        return clicked;
    }

    // A rounded square tinted with a tone, with a Font Awesome glyph in the tone: the icon for rows that are not items.
    public static IconDrawer Glyph(FontAwesomeIcon glyph, Tone tone) => (dl, pos, size) =>
    {
        dl.AddRectFilled(pos, pos + new Vector2(size, size), Fade(ToneFill(tone)), S(8));
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            var text = glyph.ToIconString();
            var scale = 0.85f;
            var gs = ImGui.CalcTextSize(text) * scale;
            dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * scale, pos + (new Vector2(size, size) - gs) * 0.5f, Fade(ToneColor(tone)), text);
        }
    };

    // The glyph in any color on that color's soft fill: a row icon tinted by what kind of thing it is (a plugin's own
    // kind colors), where Glyph(glyph, tone) tints by a status tone.
    public static IconDrawer Glyph(FontAwesomeIcon glyph, uint color) => (dl, pos, size) =>
    {
        dl.AddRectFilled(pos, pos + new Vector2(size, size), Fade(WithAlpha(color, 0.15f)), S(8));
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            var text = glyph.ToIconString();
            var scale = 0.85f;
            var gs = ImGui.CalcTextSize(text) * scale;
            dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * scale, pos + (new Vector2(size, size) - gs) * 0.5f, Fade(color), text);
        }
    };

    // A game icon (an item, a job, a currency) from the game's textures, with its HQ version when `hq`; nothing while it
    // loads or when the plugin gave Kit.Init no texture provider.
    public static IconDrawer GameIcon(uint iconId, bool hq = false) => (dl, pos, size) =>
    {
        if (iconId != 0 && Kit.Textures is { } textures
            && textures.TryGetFromGameIcon(new Dalamud.Interface.Textures.GameIconLookup(iconId, hq), out var tex) && tex.GetWrapOrEmpty() is { } wrap)
        {
            dl.AddImage(wrap.Handle, pos, pos + new Vector2(size, size));
        }
    };

    // Something not read yet: the glyph in Muted inside a dashed outline, no fill (unknown, never "missing").
    public static IconDrawer Unread(FontAwesomeIcon glyph) => (dl, pos, size) =>
    {
        Ui.DrawDashedRect(dl, pos, pos + new Vector2(size, size), WithAlpha(Fg, 0.3f), S(8));
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            var text = glyph.ToIconString();
            var scale = 0.85f;
            var gs = ImGui.CalcTextSize(text) * scale;
            dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * scale, pos + (new Vector2(size, size) - gs) * 0.5f, Fade(Muted), text);
        }
    };

    // A short tinted label as a row's icon ("WIPE", "DRG"): the tone's fill with its text in the small strong font,
    // shrunk to fit the square when longer.
    public static IconDrawer Tag(string text, Tone tone) => (dl, pos, size) =>
    {
        dl.AddRectFilled(pos, pos + new Vector2(size, size), Fade(ToneFill(tone)), S(8));
        using (Fonts.PushSmallStrong())
        {
            var ts = ImGui.CalcTextSize(text);
            var scale = MathF.Min(1f, (size - S(6)) / MathF.Max(1f, ts.X));
            var gs = ts * scale;
            dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * scale, pos + (new Vector2(size, size) - gs) * 0.5f, Fade(ToneColor(tone)), text);
        }
    };

    // A round avatar with one letter (retainers, characters).
    public static IconDrawer Avatar(string letter) => (dl, pos, size) =>
    {
        var c = pos + new Vector2(size, size) * 0.5f;
        dl.AddCircleFilled(c, size * 0.5f, Fade(FrameActive));
        using (Fonts.PushStrong())
        {
            var ts = ImGui.CalcTextSize(letter);
            dl.AddText(c - ts * 0.5f, Fade(Fg), letter);
        }
    };
}

// A vertical list of sections, each a name over a muted line (Settings sections). Returns true when the selection
// changed.
public static class SectionList
{
    public static bool Draw(string id, string[] names, string[] subs, ref int index) => Draw(id, names, subs, ref index, null);

    // The same with a 30 px icon before each section's name (`icons[i]`, null for none).
    public static bool Draw(string id, string[] names, string[] subs, ref int index, IconDrawer?[]? icons)
    {
        var changed = false;
        var w = ImGui.GetContentRegionAvail().X;
        float bodyH = ImGui.GetTextLineHeight(), smallH;
        using (Fonts.PushSmall())
        {
            smallH = ImGui.GetTextLineHeight();
        }
        var h = S(Space.Sm) * 2 + bodyH + smallH + S(2);
        for (var i = 0; i < names.Length; i++)
        {
            var p = ImGui.GetCursorScreenPos();
            if (ImGui.InvisibleButton($"{id}-{i}", new Vector2(w, h)) && index != i)
            {
                index = i;
                changed = true;
            }
            var hovered = ImGui.IsItemHovered();
            var dl = ImGui.GetWindowDrawList();
            if (i == index)
            {
                RowLook.Selected(dl, p, p + new Vector2(w, h));
            }
            else if (hovered)
            {
                RowLook.Hovered(dl, p, p + new Vector2(w, h));
            }
            if (hovered)
            {
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            }
            var x = p.X + S(Space.Md);
            if (icons is not null && i < icons.Length && icons[i] is { } icon)
            {
                var size = S(30);
                icon(dl, new Vector2(x, p.Y + (h - size) * 0.5f), size);
                x += size + S(Space.Md);
            }
            var tw = w - (x - p.X) - S(Space.Md);
            dl.AddText(new Vector2(x, p.Y + S(Space.Sm)), Fade(Fg), Ui.Fit(names[i], tw));
            if (i < subs.Length && subs[i].Length > 0)
            {
                using (Fonts.PushSmall())
                {
                    dl.AddText(new Vector2(x, p.Y + S(Space.Sm) + bodyH + S(2)), Fade(Muted), Ui.Fit(subs[i], tw));
                }
            }
            ImGui.Dummy(new Vector2(0, S(2)));
        }
        return changed;
    }

    // A section that opens into entries of its own ("Display" over Radar, HUD, ...): the name over its muted line, with
    // a chevron on the right (down while open). Drawn like a Draw row; it is never the selected row itself (its
    // entries are). Returns true when clicked: the caller flips `open`.
    public static bool Group(string id, string name, string sub, bool open)
    {
        var w = ImGui.GetContentRegionAvail().X;
        float bodyH = ImGui.GetTextLineHeight(), smallH;
        using (Fonts.PushSmall())
        {
            smallH = ImGui.GetTextLineHeight();
        }
        var h = S(Space.Sm) * 2 + bodyH + smallH + S(2);
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, new Vector2(w, h));
        var hovered = ImGui.IsItemHovered();
        var dl = ImGui.GetWindowDrawList();
        if (hovered)
        {
            RowLook.Hovered(dl, p, p + new Vector2(w, h));
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
        var x = p.X + S(Space.Md);
        var chevW = S(12);
        var tw = w - S(Space.Md) * 3 - chevW;
        dl.AddText(new Vector2(x, p.Y + S(Space.Sm)), Fade(Fg), Ui.Fit(name, tw));
        if (sub.Length > 0)
        {
            using (Fonts.PushSmall())
            {
                dl.AddText(new Vector2(x, p.Y + S(Space.Sm) + bodyH + S(2)), Fade(Muted), Ui.Fit(sub, tw));
            }
        }
        // chevron: right while closed, down while open
        var c = new Vector2(p.X + w - S(Space.Md) - chevW * 0.5f, p.Y + h * 0.5f);
        var k = S(3.5f);
        var col = Fade(hovered ? Fg : Muted);
        var (a, m, e) = open
            ? (c + new Vector2(-k, -k * 0.5f), c + new Vector2(0, k * 0.5f), c + new Vector2(k, -k * 0.5f))
            : (c + new Vector2(-k * 0.5f, -k), c + new Vector2(k * 0.5f, 0), c + new Vector2(-k * 0.5f, k));
        dl.AddLine(a, m, col, S(1.6f));
        dl.AddLine(m, e, col, S(1.6f));
        ImGui.Dummy(new Vector2(0, S(2)));
        return clicked;
    }

    // One entry inside a Group, indented under a thin guide line: a status dot (Safe when `on`, Faint when off), the
    // name, and a short muted state on the right ("On", "Off"). Selection and hover use RowLook. Returns true when
    // clicked.
    public static bool Child(string id, string name, bool selected, bool on, string? state = null)
    {
        var indent = S(Space.Md);
        var w = ImGui.GetContentRegionAvail().X - indent;
        var h = S(34);
        var start = ImGui.GetCursorScreenPos();
        var p = start + new Vector2(indent, 0);
        ImGui.SetCursorScreenPos(p);
        var clicked = ImGui.InvisibleButton(id, new Vector2(w, h));
        var hovered = ImGui.IsItemHovered();
        var dl = ImGui.GetWindowDrawList();
        dl.AddLine(new Vector2(start.X + S(Space.Sm), p.Y), new Vector2(start.X + S(Space.Sm), p.Y + h + S(2)), Fade(Stroke), S(1));
        if (selected)
        {
            RowLook.Selected(dl, p, p + new Vector2(w, h));
        }
        else if (hovered)
        {
            RowLook.Hovered(dl, p, p + new Vector2(w, h));
        }
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
        var dot = S(3.5f);
        var x = p.X + S(Space.Md);
        dl.AddCircleFilled(new Vector2(x + dot, p.Y + h * 0.5f), dot, Fade(on ? Safe : Faint));
        x += dot * 2 + S(Space.Sm);
        float stateW = 0;
        if (state is { Length: > 0 })
        {
            using (Fonts.PushSmall())
            {
                stateW = ImGui.CalcTextSize(state).X;
                dl.AddText(new Vector2(p.X + w - S(Space.Md) - stateW, p.Y + (h - ImGui.GetTextLineHeight()) * 0.5f), Fade(Muted), state);
            }
        }
        var tw = p.X + w - S(Space.Md) - (stateW > 0 ? stateW + S(Space.Sm) : 0) - x;
        dl.AddText(new Vector2(x, p.Y + (h - ImGui.GetTextLineHeight()) * 0.5f), Fade(selected || hovered ? Fg : Rgb(0xc4ccd6)), Ui.Fit(name, MathF.Max(0, tw)));
        ImGui.SetCursorScreenPos(new Vector2(start.X, p.Y + h));
        ImGui.Dummy(new Vector2(0, S(2)));
        return clicked;
    }
}

// A soft tinted strip inside a panel that points somewhere else ("Could go: old medicine · Suggested: sell" with
// "Declutter >" on the right). Returns true when clicked.
public static class Strip
{
    public static bool Draw(string id, Tone tone, string title, string? sub = null, string? link = null)
    {
        var w = ImGui.GetContentRegionAvail().X;
        float bodyH = ImGui.GetTextLineHeight(), smallH;
        using (Fonts.PushSmall())
        {
            smallH = ImGui.GetTextLineHeight();
        }
        var pad = S(Space.Md);
        var h = pad * 2 + bodyH + (sub is { Length: > 0 } ? smallH + S(2) : 0);
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, new Vector2(w, h));
        var hovered = ImGui.IsItemHovered();
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
        var dl = ImGui.GetWindowDrawList();
        dl.AddRectFilled(p, p + new Vector2(w, h), Fade(ToneFill(tone, hovered ? 0.14f : 0.08f)), S(8));
        float linkW = 0;
        if (link is { Length: > 0 })
        {
            using (Fonts.PushSmall())
            {
                linkW = ImGui.CalcTextSize(link).X;
                dl.AddText(new Vector2(p.X + w - pad - linkW, p.Y + (h - smallH) * 0.5f), Fade(hovered ? Fg : Muted), link);
            }
        }
        var tw = w - pad * 2 - (linkW > 0 ? linkW + S(Space.Md) : 0);
        using (Fonts.PushStrong())
        {
            dl.AddText(new Vector2(p.X + pad, p.Y + pad), Fade(ToneColor(tone)), Ui.Fit(title, tw));
        }
        if (sub is { Length: > 0 })
        {
            using (Fonts.PushSmall())
            {
                dl.AddText(new Vector2(p.X + pad, p.Y + pad + bodyH + S(2)), Fade(Muted), Ui.Fit(sub, tw));
            }
        }
        return clicked;
    }
}

// A labelled list inside a panel: an uppercase small heading, then rows of a label on the left and a value (and an
// optional muted note) on the right, each over a thin rule.
public static class Facts
{
    public static void Heading(string label)
    {
        using (Fonts.PushSmallStrong())
        {
            Ui.Text(label.ToUpperInvariant(), Muted);
        }
        ImGui.Dummy(new Vector2(0, S(2)));
    }

    public static void Row(string label, string value, uint valueColor = 0, string? note = null, uint noteColor = 0, bool mono = false, bool gil = false,
        uint labelColor = 0)
    {
        var w = ImGui.GetContentRegionAvail().X;
        var p = ImGui.GetCursorScreenPos();
        var lh = ImGui.GetTextLineHeight();
        var h = lh + S(Space.Sm) * 2;
        var dl = ImGui.GetWindowDrawList();
        dl.AddLine(p, p + new Vector2(w, 0), Fade(Stroke));
        var right = p.X + w;
        var y = p.Y + S(Space.Sm);
        if (note is { Length: > 0 })
        {
            using (Fonts.PushSmall())
            {
                var nw = ImGui.CalcTextSize(note).X;
                dl.AddText(new Vector2(right - nw, y + (lh - ImGui.GetTextLineHeight()) * 0.5f), Fade(noteColor == 0 ? Muted : noteColor), note);
                right -= nw + S(Space.Sm);
            }
        }
        float vw;
        using (mono || gil ? Fonts.PushMono() : null)
        {
            vw = ImGui.CalcTextSize(value).X + (gil ? Gil.UnitWidth : 0);
            var vy = y + (lh - ImGui.GetTextLineHeight()) * 0.5f;
            dl.AddText(new Vector2(right - vw, vy), Fade(valueColor == 0 ? Fg : valueColor), value);
            if (gil)
            {
                Gil.DrawUnitAt(dl, new Vector2(right - Gil.UnitWidth, vy));
            }
        }
        dl.AddText(new Vector2(p.X, y), Fade(labelColor == 0 ? Muted : labelColor), Ui.Fit(label, right - vw - S(Space.Md) - p.X));
        ImGui.Dummy(new Vector2(w, h));
    }
}

// A group heading in a list that opens and closes ("Developer" under the Settings sections): a thin rule above, the
// small uppercase label, a chevron on the right; hover tints the row. Returns true when clicked (the caller flips).
public static class Disclosure
{
    public static bool Draw(string id, string label, bool open)
    {
        var w = ImGui.GetContentRegionAvail().X;
        var p0 = ImGui.GetCursorScreenPos();
        var dl = ImGui.GetWindowDrawList();
        dl.AddLine(new Vector2(p0.X + S(Space.Sm), p0.Y + S(Space.Sm)), new Vector2(p0.X + w - S(Space.Sm), p0.Y + S(Space.Sm)), Fade(Stroke));
        ImGui.Dummy(new Vector2(w, S(Space.Md)));
        float smallH;
        using (Fonts.PushSmallStrong())
        {
            smallH = ImGui.GetTextLineHeight();
        }
        var h = smallH + S(Space.Sm) * 2;
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, new Vector2(w, h));
        var hovered = ImGui.IsItemHovered();
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            RowLook.Hovered(dl, p, p + new Vector2(w, h));
        }
        using (Fonts.PushSmallStrong())
        {
            dl.AddText(new Vector2(p.X + S(Space.Md), p.Y + (h - smallH) * 0.5f), Fade(hovered ? Fg : Muted), label.ToUpperInvariant());
        }
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            var glyph = (open ? FontAwesomeIcon.ChevronDown : FontAwesomeIcon.ChevronRight).ToIconString();
            var scale = 0.6f;
            var gs = ImGui.CalcTextSize(glyph) * scale;
            dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * scale, new Vector2(p.X + w - S(Space.Md) - gs.X, p.Y + (h - gs.Y) * 0.5f), Fade(Muted), glyph);
        }
        return clicked;
    }
}

// The top of a detail panel: a 40 px icon, the title in the heading font, one muted line under it.
// What a ColumnRow's shell reports: its rectangle, a click (never while dragged), hover, the press held (a drag), and
// for a row with a grip, whether the grip is hovered or was just pressed (start a drag).
public readonly record struct RowHit(Vector2 Min, Vector2 Max, bool Clicked, bool Hovered, bool Active, bool OnGrip, bool GripPressed);

// A label of a ColumnRow.Header: at X (scaled px from the row's left), right-aligned in Width when Right.
public readonly record struct HeaderLabel(string Label, float X, float Width = 0f, bool Right = false);

// A selectable row whose columns the caller lays out and draws itself (a retainer with its gil, badges and venture; a
// place with its to-do and slots): the kit draws the shell and the caller draws into Min..Max. The shell is the click
// target, the cursor (a hand, or the move cursor while dragging or over the grip), and the look: dragged
// (RowLook.Dragged), selected, or a hover that fades in. `grip` (unscaled px) puts a drag handle on the left, its own
// item so pressing it never moves the window. `rule` draws a Stroke line above. A row that isn't `enabled` (locked)
// shows no hover and never reports a click.
public static class ColumnRow
{
    public static RowHit Begin(string id, float height, bool selected, bool dragging = false, float grip = 0f, bool rule = false, bool enabled = true)
    {
        var w = ImGui.GetContentRegionAvail().X;
        var p = ImGui.GetCursorScreenPos();
        var h = S(height);
        var gw = grip > 0 ? S(grip) : 0f;
        bool onGrip = false, gripPressed = false;
        if (gw > 0)
        {
            ImGui.InvisibleButton(id + "-grip", new Vector2(gw, h));
            onGrip = ImGui.IsItemHovered();
            gripPressed = ImGui.IsItemActivated();
            ImGui.SameLine(0, 0);
        }
        var clicked = ImGui.InvisibleButton(id, new Vector2(MathF.Max(1, w - gw), h));
        var hovered = enabled && (onGrip || ImGui.IsItemHovered());
        var active = ImGui.IsItemActive();
        if (dragging || !enabled)
        {
            clicked = false;
        }
        if (dragging || onGrip)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeNs);
        }
        else if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
        var dl = ImGui.GetWindowDrawList();
        var max = p + new Vector2(w, h);
        if (rule)
        {
            dl.AddLine(p, new Vector2(max.X, p.Y), Fade(Stroke));
        }
        var hover = Motion.Follow(id + "##hover", hovered ? 1f : 0f);
        if (dragging)
        {
            RowLook.Dragged(dl, p, max);
        }
        else if (selected)
        {
            RowLook.Selected(dl, p, max);
        }
        else if (hover > 0.01f)
        {
            RowLook.Hovered(dl, p, max, hover);
        }
        if (gw > 0)
        {
            using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
            {
                var g = FontAwesomeIcon.GripVertical.ToIconString();
                var gs = ImGui.CalcTextSize(g);
                dl.AddText(new Vector2(p.X + (gw - gs.X) * 0.5f, p.Y + (h - gs.Y) * 0.5f), Fade(dragging ? AccentText : onGrip ? Muted : Faint), g);
            }
        }
        return new RowHit(p, max, clicked, hovered, active, onGrip, gripPressed);
    }

    // The labels over a list of ColumnRows, in small strong muted caps, placed with the rows' own column positions.
    public static void Header(params HeaderLabel[] labels)
    {
        var p = ImGui.GetCursorScreenPos();
        var w = ImGui.GetContentRegionAvail().X;
        using (Fonts.PushSmallStrong())
        {
            var dl = ImGui.GetWindowDrawList();
            foreach (var l in labels)
            {
                var text = l.Label.ToUpperInvariant();
                var x = l.Right ? p.X + l.X + l.Width - ImGui.CalcTextSize(text).X : p.X + l.X;
                dl.AddText(new Vector2(x, p.Y), Fade(Muted), text);
            }
            ImGui.Dummy(new Vector2(w, ImGui.GetTextLineHeight() + S(Space.Xs)));
        }
    }
}

// The head of a group in a list (one character's retainers): 30 px, a muted icon, the title in Strong, a small muted
// note after it (a world), and on the right a small muted summary, optionally led by a gil amount with the coin
// ("1.2M (coin) · 18/60 listed"). Not clickable.
public static class GroupHead
{
    public static void Draw(FontAwesomeIcon icon, string title, string? sub = null, string? gil = null, string? trailing = null)
    {
        var h = S(30);
        var p = ImGui.GetCursorScreenPos();
        var w = ImGui.GetContentRegionAvail().X;
        ImGui.Dummy(new Vector2(w, h));
        var dl = ImGui.GetWindowDrawList();
        var y = p.Y + (h - ImGui.GetTextLineHeight()) * 0.5f;
        var x = p.X + S(Space.Sm);
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            dl.AddText(new Vector2(x, y), Fade(Muted), icon.ToIconString());
        }
        x += S(18) + S(Space.Sm);
        using (Fonts.PushStrong())
        {
            dl.AddText(new Vector2(x, y), Fade(Fg), title);
            x += ImGui.CalcTextSize(title).X + S(Space.Sm);
        }
        using (Fonts.PushSmall())
        {
            var sy = p.Y + (h - ImGui.GetTextLineHeight()) * 0.5f;
            if (sub is { Length: > 0 })
            {
                dl.AddText(new Vector2(x, sy), Fade(Muted), sub);
            }
            var rest = trailing is { Length: > 0 } ? (gil is { Length: > 0 } ? " · " : "") + trailing : "";
            var rw = ImGui.CalcTextSize(rest).X;
            var sx = p.X + w - S(Space.Sm) - rw - (gil is { Length: > 0 } ? Gil.Width(gil) : 0f);
            if (gil is { Length: > 0 })
            {
                sx += Gil.DrawAt(dl, new Vector2(sx, sy), gil, Muted);
            }
            if (rest.Length > 0)
            {
                dl.AddText(new Vector2(sx, sy), Fade(Muted), rest);
            }
        }
    }
}

// One right-hand figure of a LineRow: its text in Mono (Small when `Small`), its color (0: Fg), and a column (unscaled
// px, 0: its own width) it sits in, right-aligned or, with `Left`, left-aligned, so figures line up from row to row.
public readonly record struct LineCell(string Text, uint Color = 0, float Width = 0f, bool Small = false, bool Left = false);

// A dense row inside a card (a short list under a heading: currencies, price moves, retainers at a glance): a Stroke
// rule above, an optional icon, the title (with a muted " · trail" after it when there is room), and figures on the
// right, the last cell at the right edge. Not selectable; returns true while hovered, so the caller can show a card or
// a tooltip for it. Options: `strong` sets the title in Strong (a to-do); `reserve` (unscaled px) keeps room at the
// right for a control the caller draws there itself (a button); `lead` is a muted Mono column before everything (a
// time, "14:05", `leadWidth` wide) and `dot` a small status dot before the title (an activity feed).
public static class LineRow
{
    // `sub` is a small muted line under the title (a two-line row); `fill` (0..1, negative for none) a thin meter under
    // it instead, in `fillColor` (0 = Accent), as a share of the best; `hoverable` gives the row the kit's hover look.
    public static bool Draw(IconDrawer? icon, string title, string? trail = null, IReadOnlyList<LineCell>? cells = null,
        float height = 36f, float iconSize = 22f, bool rule = true, uint titleColor = 0, bool strong = false, float reserve = 0f,
        string? lead = null, float leadWidth = 48f, uint dot = 0, string? sub = null, float fill = -1f, uint fillColor = 0,
        bool hoverable = false)
    {
        var w = ImGui.GetContentRegionAvail().X;
        var p = ImGui.GetCursorScreenPos();
        var h = S(height);
        ImGui.Dummy(new Vector2(w, h));
        var hovered = ImGui.IsItemHovered();
        var dl = ImGui.GetWindowDrawList();
        if (hoverable && hovered)
        {
            RowLook.Hovered(dl, p, p + new Vector2(w, h));
        }
        if (rule)
        {
            dl.AddLine(p, p + new Vector2(w, 0), Fade(Stroke));
        }
        var x = p.X;
        if (lead is not null)
        {
            using (Fonts.PushMono())
            {
                dl.AddText(new Vector2(x, p.Y + (h - ImGui.GetTextLineHeight()) * 0.5f), Fade(Muted), lead);
            }
            x += S(leadWidth);
        }
        if (dot != 0)
        {
            dl.AddCircleFilled(new Vector2(x + S(3), p.Y + h * 0.5f), S(3.5f), Fade(dot));
            x += S(Space.Md);
        }
        if (icon is not null)
        {
            var size = S(iconSize);
            icon(dl, new Vector2(x, p.Y + (h - size) * 0.5f), size);
            x += size + S(Space.Sm);
        }
        var right = p.X + w - (reserve > 0 ? S(reserve) + S(Space.Sm) : 0f);
        if (cells is not null)
        {
            for (var i = cells.Count - 1; i >= 0; i--)
            {
                var c = cells[i];
                using var font = c.Small ? Fonts.PushSmall() : Fonts.PushMono();
                var cw = ImGui.CalcTextSize(c.Text).X;
                var colW = c.Width > 0 ? MathF.Max(S(c.Width), cw) : cw;
                var tx = c.Left ? right - colW : right - cw;
                dl.AddText(new Vector2(tx, p.Y + (h - ImGui.GetTextLineHeight()) * 0.5f), Fade(c.Color == 0 ? Fg : c.Color),
                    c.Left ? Ui.Fit(c.Text, colW) : c.Text);
                right -= colW + S(Space.Md);
            }
        }
        var room = right - x;
        var lh = ImGui.GetTextLineHeight();
        float below = 0;
        if (sub is { Length: > 0 })
        {
            using (Fonts.PushSmall())
            {
                below = S(2) + ImGui.GetTextLineHeight();
            }
        }
        else if (fill >= 0)
        {
            below = S(Space.Xs) * 2;
        }
        var ty = p.Y + (h - lh - below) * 0.5f;
        string shown;
        float tw;
        using (strong ? Fonts.PushStrong() : null)
        {
            shown = Ui.Fit(title, room);
            dl.AddText(new Vector2(x, ty), Fade(titleColor == 0 ? Fg : titleColor), shown);
            tw = ImGui.CalcTextSize(shown).X;
        }
        if (trail is { Length: > 0 } && ReferenceEquals(shown, title))
        {
            var rest = room - tw;
            if (rest > S(40))
            {
                dl.AddText(new Vector2(x + tw, ty), Fade(Muted), Ui.Fit(" · " + trail, rest));
            }
        }
        if (sub is { Length: > 0 })
        {
            using (Fonts.PushSmall())
            {
                dl.AddText(new Vector2(x, ty + lh + S(2)), Fade(Muted), Ui.Fit(sub, room));
            }
        }
        else if (fill >= 0)
        {
            Charts.DrawMeter(dl, new Vector2(x, ty + lh + S(Space.Xs)), room, MathF.Min(fill, 1f), fillColor == 0 ? Accent : fillColor, 0f, 0u);
        }
        return hovered;
    }
}

public static class PanelHead
{
    // The head of a detail panel: an icon (iconSize px), the title in Heading over an optional small line (`subColor`,
    // Muted by default), and on the right either a text action ("Remove", "Skip") or a badge (the thing's state). The
    // title is shortened to leave room for them. Returns true when the action is clicked; `actionTip` shows on hover.
    public static bool Draw(IconDrawer? icon, string title, string? sub = null, uint subColor = 0, string? action = null,
        string? actionTip = null, string? badge = null, Tone badgeTone = Tone.Neutral, float iconSize = 40f)
    {
        var w = ImGui.GetContentRegionAvail().X;
        var p = ImGui.GetCursorScreenPos();
        var size = icon is null ? 0f : S(iconSize);
        var dl = ImGui.GetWindowDrawList();
        var x = p.X;
        if (icon is not null)
        {
            icon(dl, p, size);
            x += size + S(Space.Md);
        }
        var trailW = action is { Length: > 0 } ? ImGui.CalcTextSize(action).X
            : badge is { Length: > 0 } ? Badge.Width(badge) : 0f;
        var trailGap = trailW > 0 ? S(Space.Md) : 0f;
        float headH, smallH = 0;
        using (Fonts.PushHeading())
        {
            headH = ImGui.GetTextLineHeight();
        }
        if (sub is { Length: > 0 })
        {
            using (Fonts.PushSmall())
            {
                smallH = ImGui.GetTextLineHeight() + S(2);
            }
        }
        var top = p.Y + MathF.Max(0, (size - headH - smallH) * 0.5f);
        var tw = p.X + w - x;
        using (Fonts.PushHeading())
        {
            dl.AddText(new Vector2(x, top), Fade(Fg), Ui.Fit(title, tw - trailW - trailGap));
        }
        if (sub is { Length: > 0 })
        {
            using (Fonts.PushSmall())
            {
                dl.AddText(new Vector2(x, top + headH + S(2)), Fade(subColor == 0 ? Muted : subColor), Ui.Fit(sub, tw));
            }
        }
        var height = MathF.Max(size, headH + smallH);
        if (badge is { Length: > 0 } && action is not { Length: > 0 })
        {
            Badge.DrawAt(dl, new Vector2(p.X + w - trailW, top + (headH - Badge.HeightAt()) * 0.5f), badge, badgeTone);
        }
        var clicked = false;
        if (action is { Length: > 0 })
        {
            var back = ImGui.GetCursorScreenPos();
            ImGui.SetCursorScreenPos(new Vector2(p.X + w - trailW, top + (headH - Ui.ControlHeight) * 0.5f));
            clicked = Ui.TextButton("##panel-action-" + title, action);
            if (actionTip is { Length: > 0 })
            {
                Ui.Tooltip(actionTip);
            }
            ImGui.SetCursorScreenPos(back);
        }
        ImGui.Dummy(new Vector2(w, height));
        return clicked;
    }
}

// A list row that is a bar (rankings: "clean rate by mechanic", "what kills people most"): the name in a fixed left
// column, a 6 px bar filled to `fill` (0..1) in `color` (0 = Accent), the value right-aligned in mono and an optional
// muted note after it. 40 px tall; hover and selection use RowLook. Long names are shortened; the full name and
// `tooltip` show on hover. Returns true when clicked.
public static class BarRow
{
    public static float Height => S(40);

    public static bool Draw(string id, bool selected, string label, float fill, string value, string? note = null, uint color = 0,
        string? tooltip = null, float labelWidth = 190f, float valueWidth = 44f, float noteWidth = 72f)
    {
        var w = ImGui.GetContentRegionAvail().X;
        var h = Height;
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, new Vector2(w, h));
        var hovered = ImGui.IsItemHovered();
        var dl = ImGui.GetWindowDrawList();
        if (selected)
        {
            RowLook.Selected(dl, p, p + new Vector2(w, h));
        }
        else if (hovered)
        {
            RowLook.Hovered(dl, p, p + new Vector2(w, h));
        }

        var pad = S(Space.Md);
        var labelW = MathF.Min(S(labelWidth), w * 0.4f);
        var valueW = S(valueWidth);
        var noteW = note is null ? 0f : S(noteWidth);
        var cy = p.Y + h * 0.5f;
        var shown = Ui.Fit(label, labelW - S(Space.Sm));
        dl.AddText(new Vector2(p.X + pad, cy - ImGui.GetTextLineHeight() * 0.5f), Fade(Fg), shown);

        var right = p.X + w - pad;
        if (note is { Length: > 0 })
        {
            using (Fonts.PushSmall())
            {
                var nw = ImGui.CalcTextSize(note).X;
                dl.AddText(new Vector2(right - nw, cy - ImGui.GetTextLineHeight() * 0.5f), Fade(Muted), note);
            }
            right -= noteW + S(Space.Sm);
        }
        using (Fonts.PushMono())
        {
            var vw = ImGui.CalcTextSize(value).X;
            dl.AddText(new Vector2(right - vw, cy - ImGui.GetTextLineHeight() * 0.5f), Fade(Fg), value);
        }
        right -= valueW + S(Space.Md);

        var barX = p.X + pad + labelW;
        var barW = MathF.Max(0, right - barX);
        var bh = S(6);
        var by = cy - bh * 0.5f;
        dl.AddRectFilled(new Vector2(barX, by), new Vector2(barX + barW, by + bh), Fade(Track), bh * 0.5f);
        var f = Math.Clamp(fill, 0f, 1f);
        if (f > 0 && barW > 0)
        {
            dl.AddRectFilled(new Vector2(barX, by), new Vector2(barX + MathF.Max(bh, barW * f), by + bh), Fade(color == 0 ? Accent : color), bh * 0.5f);
        }

        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            var tip = shown != label ? (tooltip is { Length: > 0 } ? $"{label}\n{tooltip}" : label) : tooltip;
            if (tip is { Length: > 0 })
            {
                Ui.Tooltip(tip);
            }
        }
        return clicked;
    }
}

// One right-hand column of a ListRow: a value in mono (with the gil coin when `Gil`) over an optional small caption.
// `Width` (unscaled px, 0: fit) keeps a column the same width on every row. Color 0: Fg (value), Muted (caption).
// `Fill` 0..1 draws a progress bar on the second line instead of a caption (-1: none); `Color` then tints the bar.
public readonly record struct RowFigure(string Value, string? Caption = null, uint Color = 0, uint CaptionColor = 0, bool Gil = false, float Width = 0f,
    float Fill = -1f);
