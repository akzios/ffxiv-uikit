using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

// What was clicked on a PageNav strip.
public enum PageNavClick
{
    None,
    Back,
    Previous,
    Next,
    Action,
    Crumb,  // one of the trail's middle crumbs (its index in PageNav.Draw's `crumb`)
}

// The strip above an opened page (a full page reached from a list's preview panel): "‹ Back" to the list, "/ where you
// are", then on the right "‹ previous" and "next ›" in that list and the page's one action. Every control is a quiet
// chip of ControlHeight, so the row lines up with toolbars. A page two levels down passes a trail: "‹ Collections / Mounts /
// Wings of Ruin", the root a chip, the middle a quiet crumb. Generic: the app passes the labels and handles the click.
//
//   switch (PageNav.Draw("##nav", "Retainers", "Culina", previous: "Mira", next: "Sol", action: "Open in game"))
//   {
//       case PageNavClick.Back: ...; break;
//   }
public static class PageNav
{
    public static PageNavClick Draw(string id, string back, string title, string? previous = null, string? next = null, string? action = null) =>
        Draw(id, back, [], title, out _, previous, next, action);

    // The same strip a level deeper: "‹ Root" stays the chip, then each of `trail` as a quiet text crumb you can click
    // ("/ Mounts"), then "/ where you are". A crumb click returns Crumb with its index in `crumb` (-1 otherwise).
    public static PageNavClick Draw(string id, string back, string[] trail, string title, out int crumb, string? previous = null, string? next = null,
        string? action = null)
    {
        crumb = -1;
        var click = PageNavClick.None;
        var start = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        var h = Ui.ControlHeight;
        var gap = S(Space.Sm);

        // left: back, then where you are
        if (Chip($"{id}-back", back, FontAwesomeIcon.ChevronLeft, before: true))
        {
            click = PageNavClick.Back;
        }
        ImGui.SameLine(0, gap);
        var dl = ImGui.GetWindowDrawList();
        var x = ImGui.GetCursorScreenPos().X;
        using (Fonts.PushBody())
        {
            var y = start.Y + (h - ImGui.GetTextLineHeight()) * 0.5f;
            dl.AddText(new Vector2(x, y), Fade(Muted), "/");
            x += ImGui.CalcTextSize("/").X + gap;
            for (var i = 0; i < trail.Length; i++)
            {
                var size = new Vector2(ImGui.CalcTextSize(trail[i]).X, h);
                ImGui.SetCursorScreenPos(new Vector2(x, start.Y));
                if (ImGui.InvisibleButton($"{id}-crumb{i}", size))
                {
                    click = PageNavClick.Crumb;
                    crumb = i;
                }
                var hovered = ImGui.IsItemHovered();
                if (hovered)
                {
                    ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                }
                dl.AddText(new Vector2(x, y), Fade(hovered ? Fg : Rgb(0xc4ccd6)), trail[i]);
                x += size.X + gap;
                dl.AddText(new Vector2(x, y), Fade(Muted), "/");
                x += ImGui.CalcTextSize("/").X + gap;
            }
        }
        using (Fonts.PushStrong())
        {
            var y = start.Y + (h - ImGui.GetTextLineHeight()) * 0.5f;
            var rightW = ChipWidth(previous, true) + ChipWidth(next, true) + ChipWidth(action, false);
            var room = start.X + width - rightW - x - gap;
            dl.AddText(new Vector2(x, y), Fade(Fg), Ui.Fit(title, MathF.Max(0, room)));
        }

        // right: previous, next, action (laid out from the right edge)
        var right = start.X + width;
        if (action is { Length: > 0 })
        {
            right -= ChipWidth(action, false) - gap;
            ImGui.SetCursorScreenPos(new Vector2(right, start.Y));
            if (Chip($"{id}-action", action, null, before: true))
            {
                click = PageNavClick.Action;
            }
            right -= gap;
        }
        if (next is { Length: > 0 })
        {
            right -= ChipWidth(next, true) - gap;
            ImGui.SetCursorScreenPos(new Vector2(right, start.Y));
            if (Chip($"{id}-next", next, FontAwesomeIcon.ChevronRight, before: false))
            {
                click = PageNavClick.Next;
            }
            right -= gap;
        }
        if (previous is { Length: > 0 })
        {
            right -= ChipWidth(previous, true) - gap;
            ImGui.SetCursorScreenPos(new Vector2(right, start.Y));
            if (Chip($"{id}-prev", previous, FontAwesomeIcon.ChevronLeft, before: true))
            {
                click = PageNavClick.Previous;
            }
        }
        ImGui.SetCursorScreenPos(new Vector2(start.X, start.Y + h + ImGui.GetStyle().ItemSpacing.Y));
        return click;
    }

    // The width a chip takes, gap included (0 when there is no label).
    private static float ChipWidth(string? label, bool icon)
    {
        if (label is not { Length: > 0 })
        {
            return 0;
        }
        float tw;
        using (Fonts.PushBody())
        {
            tw = ImGui.CalcTextSize(label).X;
        }
        return tw + (icon ? S(12) + S(6) : 0) + S(10) * 2 + S(Space.Sm);
    }

    // A quiet chip (Ui.ChipButton's look) with its chevron before or after the label.
    private static bool Chip(string id, string label, FontAwesomeIcon? icon, bool before)
    {
        float tw;
        using (Fonts.PushBody())
        {
            tw = ImGui.CalcTextSize(label).X;
        }
        var iconW = icon is null ? 0f : S(12) + S(6);
        var size = new Vector2(tw + iconW + S(10) * 2, Ui.ControlHeight);
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, size);
        var hovered = ImGui.IsItemHovered();
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
        var dl = ImGui.GetWindowDrawList();
        var r = S(8);
        dl.AddRectFilled(p, p + size, Fade(hovered ? FrameHover : Frame), r);
        dl.AddRect(p, p + size, Fade(Rgb(0xffffff, 0.06f)), r);
        var x = p.X + S(10);
        void Glyph(float at)
        {
            using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
            {
                var g = icon!.Value.ToIconString();
                var scale = 0.7f;
                var gs = ImGui.CalcTextSize(g) * scale;
                dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * scale, new Vector2(at + (S(12) - gs.X) * 0.5f, p.Y + (size.Y - gs.Y) * 0.5f), Fade(Muted), g);
            }
        }
        if (icon is not null && before)
        {
            Glyph(x);
            x += iconW;
        }
        using (Fonts.PushBody())
        {
            dl.AddText(new Vector2(x, p.Y + (size.Y - ImGui.GetTextLineHeight()) * 0.5f), Fade(hovered ? Fg : Rgb(0xc4ccd6)), label);
        }
        if (icon is not null && !before)
        {
            Glyph(x + tw + S(6));
        }
        return clicked;
    }
}
