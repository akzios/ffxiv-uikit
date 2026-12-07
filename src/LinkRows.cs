using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

public enum LinkRowClick
{
    None,
    Open,
    Remove,
}

// A row for a link (a plan, a video, a doc): a tinted icon, the name over its site in mono, an external-link mark at
// the end and, when `removable` (a link the player saved), a × on hover to remove it. 46 px tall; hover uses RowLook and nudges the row 2 px right.
// Returns what was clicked; the caller opens or removes the link.
public static class LinkRow
{
    public static float Height => S(46);

    public static LinkRowClick Draw(string id, IconDrawer? icon, string title, string site, string? tooltip = null, bool removable = true)
    {
        var w = ImGui.GetContentRegionAvail().X;
        var h = Height;
        var p = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton(id, new Vector2(w, h));
        var hovered = ImGui.IsItemHovered();
        var clicked = ImGui.IsItemClicked();
        var dl = ImGui.GetWindowDrawList();
        var hover = Motion.Follow(id + "##hover", hovered ? 1f : 0f);
        if (hover > 0.01f)
        {
            RowLook.Hovered(dl, p, p + new Vector2(w, h), hover);
        }
        var x = p.X + S(8) + S(2) * hover;
        var iconSize = S(32);
        icon?.Invoke(dl, new Vector2(x, p.Y + (h - iconSize) * 0.5f), iconSize);
        x += iconSize + S(10);

        // the end: the external-link mark, and the × before it while hovered
        string ext = FontAwesomeIcon.ExternalLinkAlt.ToIconString(), cross = FontAwesomeIcon.Times.ToIconString();
        Vector2 extSize, crossSize;
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            extSize = ImGui.CalcTextSize(ext) * 0.8f;
            crossSize = ImGui.CalcTextSize(cross) * 0.85f;
        }
        var extX = p.X + w - S(8) - extSize.X;
        var crossMin = new Vector2(extX - S(10) - crossSize.X - S(4), p.Y + (h - crossSize.Y) * 0.5f - S(4));
        var crossMax = crossMin + crossSize + new Vector2(S(8), S(8));
        var overCross = removable && hovered && ImGui.IsMouseHoveringRect(crossMin, crossMax);
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            var font = ImGui.GetFont();
            dl.AddText(font, ImGui.GetFontSize() * 0.8f, new Vector2(extX, p.Y + (h - extSize.Y) * 0.5f), Fade(Muted), ext);
            if (removable && hover > 0.01f)
            {
                dl.AddText(font, ImGui.GetFontSize() * 0.85f, crossMin + new Vector2(S(4), S(4)), Fade(WithAlpha(overCross ? Fg : Muted, hover)), cross);
            }
        }

        // the name over its site
        var room = (removable ? crossMin.X : extX) - S(Space.Sm) - x;
        float lh, sh;
        lh = ImGui.GetTextLineHeight();
        using (Fonts.PushMono())
        {
            sh = ImGui.GetTextLineHeight();
        }
        var top = p.Y + (h - lh - sh - S(1)) * 0.5f;
        dl.AddText(new Vector2(x, top), Fade(Fg), Ui.Fit(title, room));
        using (Fonts.PushMono())
        {
            dl.AddText(new Vector2(x, top + lh + S(1)), Fade(Muted), Ui.Fit(site, room));
        }

        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            if (overCross)
            {
                Ui.Tooltip("Remove");
            }
            else if (tooltip is { Length: > 0 })
            {
                Ui.Tooltip(tooltip);
            }
        }
        if (!clicked)
        {
            return LinkRowClick.None;
        }
        return overCross ? LinkRowClick.Remove : LinkRowClick.Open;
    }
}

// A plain button that leads to somewhere else ("Video guides ›"): a thin edge, an icon in its own color at the left,
// the label after it and a muted "›" at the right end. `width` 0 = the available width; 34 px tall.
public static class LeadButton
{
    public static float Height => S(34);

    public static bool Draw(string id, FontAwesomeIcon icon, uint iconColor, string label, float width = 0f)
    {
        var w = width > 0 ? width : ImGui.GetContentRegionAvail().X;
        var h = Height;
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, new Vector2(w, h));
        var hovered = ImGui.IsItemHovered();
        var dl = ImGui.GetWindowDrawList();
        var hover = Motion.Follow(id + "##hover", hovered ? 1f : 0f);
        var r = S(10);
        if (hover > 0.01f)
        {
            dl.AddRectFilled(p, p + new Vector2(w, h), Fade(WithAlpha(HoverFill, hover)), r);
        }
        dl.AddRect(p, p + new Vector2(w, h), Fade(hover > 0.5f ? WithAlpha(AccentText, 0.4f) : Stroke2), r);
        var x = p.X + S(12);
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            var g = icon.ToIconString();
            var gs = ImGui.CalcTextSize(g) * 0.85f;
            dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * 0.85f, new Vector2(x, p.Y + (h - gs.Y) * 0.5f), Fade(iconColor), g);
            x += gs.X + S(Space.Sm);
        }
        var chevron = "›";
        var cw = ImGui.CalcTextSize(chevron).X;
        var lh = ImGui.GetTextLineHeight();
        using (Fonts.PushStrong())
        {
            dl.AddText(new Vector2(x, p.Y + (h - ImGui.GetTextLineHeight()) * 0.5f), Fade(Fg2), Ui.Fit(label, p.X + w - S(12) - cw - S(Space.Sm) - x));
        }
        dl.AddText(new Vector2(p.X + w - S(12) - cw, p.Y + (h - lh) * 0.5f), Fade(Muted), chevron);
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
        return clicked;
    }
}
