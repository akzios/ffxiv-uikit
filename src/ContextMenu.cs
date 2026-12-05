using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

// A right-click menu in the kit's look: a muted title, icon rows (Ui.MenuRow) that close the menu when chosen,
// sections with a divider and a small caps label, and disabled rows that explain why on hover.
//
//   if (table.RightClicked is { } row) { _menuFor = row; ContextMenu.Open("##row-menu"); }
//   using (var menu = ContextMenu.Begin("##row-menu", _menuFor?.Name))
//   {
//       if (menu)
//       {
//           if (ContextMenu.Item("##open", FontAwesomeIcon.ChartLine, "Open on Market")) { ... }
//           ContextMenu.Section("Organize");
//           ...
//       }
//   }
//
// For any other item: ContextMenu.OpenOnItem("##id") right after drawing it.
public static class ContextMenu
{
    public static void Open(string id) => ImGui.OpenPopup(id);

    // Opens the menu when the item just drawn was right-clicked. Returns true when it opened.
    public static bool OpenOnItem(string id)
    {
        if (!ImGui.IsItemClicked(ImGuiMouseButton.Right))
        {
            return false;
        }
        ImGui.OpenPopup(id);
        return true;
    }

    // Begins the menu (padding, a minimum width, the title in small muted caps). Draw rows only while it is open.
    // The menu grows to fit its rows up to `maxWidth` (0 = minWidth + 160; unscaled). With `maxHeight` (unscaled) a
    // longer menu scrolls, and opens scrolled to its current row.
    public static Scope Begin(string id, string? title = null, float minWidth = 240, float maxWidth = 0f, float maxHeight = 0f)
    {
        var pad = ImRaii.PushStyle(ImGuiStyleVar.WindowPadding, new Vector2(S(Space.Sm), S(Space.Sm)));
        var maxW = maxWidth > 0f ? maxWidth : minWidth + 160;
        ImGui.SetNextWindowSizeConstraints(new Vector2(S(minWidth), 0), new Vector2(S(maxW), maxHeight > 0f ? S(maxHeight) : float.MaxValue));
        var popup = ImGui.BeginPopup(id);
        if (popup && title is { Length: > 0 })
        {
            using (Fonts.PushSmallStrong())
            {
                Ui.Text(Ui.Fit(title, S(maxW - 20)), Muted);
            }
            Ui.Gap(Space.Xs);
        }
        return new Scope(popup, pad);
    }

    // A row: icon and label (an accent fill while `current`), an optional muted `count` on the right. Chosen: closes
    // the menu and returns true. Disabled: muted, with `why` on hover. A menu that scrolls opens on its current row.
    public static bool Item(string id, FontAwesomeIcon icon, string label, bool current = false, bool enabled = true, string? why = null, string? count = null)
    {
        bool chosen;
        using (ImRaii.Disabled(!enabled))
        {
            chosen = Ui.MenuRow(id, icon, label, count, current);
        }
        if (current && ImGui.IsWindowAppearing())
        {
            ImGui.SetScrollHereY(0.5f);
        }
        if (!enabled && why is { Length: > 0 } && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
        {
            ImGui.SetTooltip(why);
        }
        if (chosen && enabled)
        {
            ImGui.CloseCurrentPopup();
            return true;
        }
        return false;
    }

    // A taller row for a choice that needs a second line (a character with its world and retainers): 44 px, the icon,
    // the title over a muted line, and while `current` an accent fill and a check on the right. Chosen: closes the menu
    // and returns true.
    public static bool Choice(string id, FontAwesomeIcon icon, string title, string sub, bool current = false)
    {
        var w = ImGui.GetContentRegionAvail().X;
        var h = S(44);
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, new Vector2(w, h));
        var hovered = ImGui.IsItemHovered();
        var dl = ImGui.GetWindowDrawList();
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
        if (current || hovered)
        {
            dl.AddRectFilled(p, p + new Vector2(w, h), Fade(current ? AccentSoft : HoverFill), S(8));
        }
        if (current && ImGui.IsWindowAppearing())
        {
            ImGui.SetScrollHereY(0.5f);
        }
        var x = p.X + S(Space.Md);
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            dl.AddText(new Vector2(x, p.Y + (h - ImGui.GetTextLineHeight()) * 0.5f), Fade(current ? AccentText : Muted), icon.ToIconString());
            if (current)
            {
                var mark = FontAwesomeIcon.Check.ToIconString();
                var cs = ImGui.CalcTextSize(mark);
                dl.AddText(new Vector2(p.X + w - cs.X - S(Space.Md), p.Y + (h - cs.Y) * 0.5f), Fade(AccentText), mark);
            }
        }
        x += S(18) + S(Space.Md);
        var textW = p.X + w - x - S(Space.Xl);
        float bodyH = ImGui.GetTextLineHeight(), smallH;
        using (Fonts.PushSmall())
        {
            smallH = ImGui.GetTextLineHeight();
        }
        var top = p.Y + (h - bodyH - smallH - S(2)) * 0.5f;
        using (Fonts.PushStrong())
        {
            dl.AddText(new Vector2(x, top), Fade(Fg), Ui.Fit(title, textW));
        }
        using (Fonts.PushSmall())
        {
            dl.AddText(new Vector2(x, top + bodyH + S(2)), Fade(Muted), Ui.Fit(sub, textW));
        }
        if (clicked)
        {
            ImGui.CloseCurrentPopup();
        }
        return clicked;
    }

    // A divider, then an optional small caps label for the next rows.
    public static void Section(string? label = null)
    {
        // the line sits in the middle of the space between the rows above and below (item spacing on both sides)
        var p = ImGui.GetCursorScreenPos();
        var h = S(Space.Xs);
        ImGui.Dummy(new Vector2(0, h));
        var y = MathF.Round(p.Y + h * 0.5f);
        ImGui.GetWindowDrawList().AddLine(new Vector2(p.X, y), new Vector2(p.X + ImGui.GetContentRegionAvail().X, y), Fade(Stroke));
        if (label is not { Length: > 0 })
        {
            return;
        }
        using (Fonts.PushSmallStrong())
        {
            Ui.Text("  " + label.ToUpperInvariant(), Muted);
        }
    }

    public sealed class Scope : IDisposable
    {
        private readonly bool _open;
        private readonly IDisposable _pad;

        internal Scope(bool open, IDisposable pad)
        {
            _open = open;
            _pad = pad;
        }

        public bool Success => _open;

        public static implicit operator bool(Scope s) => s.Success;

        public void Dispose()
        {
            if (_open)
            {
                ImGui.EndPopup();
            }
            _pad.Dispose();
        }
    }
}
