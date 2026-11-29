using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using static Noetic.Theme;

namespace Noetic;

// Noetic components: rows, toggles, sliders, segmented controls, buttons, chips, navigation, theme picker.
public static class Ui
{
    public const float ControlWidth = 220f; // standard width of the right-hand control column, unscaled

    // ---------- text ----------

    public static void Text(string text, uint color)
    {
        using var c = ImRaii.PushColor(ImGuiCol.Text, color);
        ImGui.TextUnformatted(text);
    }

    public static void Wrapped(string text, uint color)
    {
        using var c = ImRaii.PushColor(ImGuiCol.Text, color);
        using var w = ImRaii.TextWrapPos(0f);
        ImGui.TextUnformatted(text);
    }

    public static void PageHeader(string title, string subtitle)
    {
        using (Fonts.PushTitle())
        {
            ImGui.TextUnformatted(title);
        }
        if (subtitle.Length > 0)
        {
            using (Fonts.PushBody())
            {
                Wrapped(subtitle, Muted);
            }
        }
        ImGui.Dummy(new(0, S(6)));
    }

    public static void SectionLabel(string label)
    {
        ImGui.Dummy(new(0, S(8)));
        using (Fonts.PushSmall())
        {
            Text(label.ToUpperInvariant(), Faint);
        }
    }

    // ---------- states ----------

    // A centered message for an empty, loading or failed view: a title and one line of explanation.
    public static void EmptyState(string title, string body)
    {
        var avail = ImGui.GetContentRegionAvail();
        float w;
        using (Fonts.PushHeading())
        {
            w = ImGui.CalcTextSize(title).X;
        }
        var bodyW = MathF.Min(ImGui.CalcTextSize(body).X, avail.X * 0.8f);
        var top = ImGui.GetCursorPosY() + MathF.Max(S(24), avail.Y * 0.3f);
        ImGui.SetCursorPosY(top);
        using (Fonts.PushHeading())
        {
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + MathF.Max(0, (avail.X - w) * 0.5f));
            Text(title, Fg);
        }
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + MathF.Max(0, (avail.X - bodyW) * 0.5f));
        using (ImRaii.TextWrapPos(ImGui.GetCursorPosX() + bodyW))
        using (ImRaii.PushColor(ImGuiCol.Text, Muted))
        {
            ImGui.TextUnformatted(body);
        }
    }

    // ---------- setting rows ----------
    // A rows table: label + description on the left, control right-aligned in a fixed column.

    public static bool BeginRows(string id)
    {
        using var cp = ImRaii.PushStyle(ImGuiStyleVar.CellPadding, new Vector2(0, S(9)));
        if (!ImGui.BeginTable(id, 2, ImGuiTableFlags.BordersInnerH | ImGuiTableFlags.SizingStretchProp))
        {
            return false;
        }
        ImGui.TableSetupColumn("label", ImGuiTableColumnFlags.WidthStretch);
        ImGui.TableSetupColumn("control", ImGuiTableColumnFlags.WidthFixed, S(ControlWidth + 16));
        return true;
    }

    public static void EndRows() => ImGui.EndTable();

    // Draws one row. `control` draws the control and returns true when the value changed.
    public static bool Row(string id, string label, string? description, float controlWidth, Func<bool> control, bool enabled = true)
    {
        ImGui.TableNextRow();
        ImGui.TableNextColumn();
        using (ImRaii.Disabled(!enabled))
        {
            using (Fonts.PushStrong())
            {
                Wrapped(label, Fg);
            }
            if (!string.IsNullOrEmpty(description))
            {
                using (Fonts.PushSmall())
                {
                    Wrapped(description, Muted);
                }
            }
        }

        ImGui.TableNextColumn();
        var avail = ImGui.GetContentRegionAvail().X;
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + MathF.Max(0f, avail - controlWidth));
        using var pid = ImRaii.PushId(id);
        using var dis = ImRaii.Disabled(!enabled);
        return control();
    }

    // ---------- controls ----------

    public static float SwitchWidth => S(40);

    public static bool Switch(string id, ref bool value)
    {
        var w = S(40);
        var h = S(22);
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, new(w, h));
        if (clicked)
        {
            value = !value;
        }
        var hovered = ImGui.IsItemHovered();
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }

        var dl = ImGui.GetWindowDrawList();
        var track = value ? (hovered ? AccentHover : Accent) : (hovered ? TrackHover : Track);
        dl.AddRectFilled(p, p + new Vector2(w, h), Fade(track), h * 0.5f);
        var r = h * 0.5f - S(3);
        var cx = value ? p.X + w - h * 0.5f : p.X + h * 0.5f;
        dl.AddCircleFilled(new(cx, p.Y + h * 0.5f), r, Fade(value ? AccentInk : Knob));
        return clicked;
    }

    public static bool SliderFloat(string id, ref float value, float min, float max, string format, bool logarithmic, float width)
    {
        ImGui.SetNextItemWidth(width);
        using var fp = ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(S(8), S(4)));
        return ImGui.SliderFloat(id, ref value, min, max, format, logarithmic ? ImGuiSliderFlags.Logarithmic : ImGuiSliderFlags.None);
    }

    public static bool SliderInt(string id, ref int value, int min, int max, float width)
    {
        ImGui.SetNextItemWidth(width);
        using var fp = ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(S(8), S(4)));
        return ImGui.SliderInt(id, ref value, min, max);
    }

    public static bool DragFloat(string id, ref float value, float width)
    {
        ImGui.SetNextItemWidth(width);
        return ImGui.DragFloat(id, ref value, 0.05f);
    }

    public static bool DragInt(string id, ref int value, float width)
    {
        ImGui.SetNextItemWidth(width);
        return ImGui.DragInt(id, ref value);
    }

    public static float SegmentedWidth(string[] options)
    {
        var w = S(6);
        using (Fonts.PushStrong())
        {
            foreach (var o in options)
            {
                w += ImGui.CalcTextSize(o).X + S(24);
            }
        }
        return w;
    }

    public static bool Segmented(string id, ref int index, string[] options)
    {
        var changed = false;
        using var font = Fonts.PushStrong();
        var dl = ImGui.GetWindowDrawList();
        var lineH = ImGui.GetTextLineHeight();
        var innerH = lineH + S(10);
        var h = innerH + S(6);
        var p = ImGui.GetCursorScreenPos();
        var total = SegmentedWidth(options);
        dl.AddRectFilled(p, p + new Vector2(total, h), Fade(Inset), S(9));

        var x = p.X + S(3);
        for (var i = 0; i < options.Length; ++i)
        {
            var ts = ImGui.CalcTextSize(options[i]);
            var w = ts.X + S(24);
            ImGui.SetCursorScreenPos(new(x, p.Y + S(3)));
            if (ImGui.InvisibleButton($"{id}_{i}", new(w, innerH)) && index != i)
            {
                index = i;
                changed = true;
            }
            var hovered = ImGui.IsItemHovered();
            if (hovered)
            {
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            }
            var mn = ImGui.GetItemRectMin();
            var mx = ImGui.GetItemRectMax();
            if (i == index)
            {
                dl.AddRectFilled(mn, mx, Fade(Accent), S(7));
            }
            else if (hovered)
            {
                dl.AddRectFilled(mn, mx, Fade(HoverFill), S(7));
            }
            dl.AddText(new(mn.X + (w - ts.X) * 0.5f, mn.Y + (innerH - ts.Y) * 0.5f), Fade(i == index ? AccentInk : Muted), options[i]);
            x += w;
        }

        ImGui.SetCursorScreenPos(p);
        ImGui.Dummy(new(total, h));
        return changed;
    }

    public static bool Combo(string id, ref int index, string[] options, float width)
    {
        var changed = false;
        ImGui.SetNextItemWidth(width);
        var preview = index >= 0 && index < options.Length ? options[index] : "";
        if (ImGui.BeginCombo(id, preview))
        {
            for (var i = 0; i < options.Length; ++i)
            {
                if (ImGui.Selectable(options[i], i == index))
                {
                    index = i;
                    changed = true;
                }
            }
            ImGui.EndCombo();
        }
        return changed;
    }

    // A dropdown where any number of options can be ticked (a check mark on the right, no checkboxes). Nothing ticked
    // means "all" (shown as `allLabel`).
    // The popup stays open while ticking; returns true when the selection changed.
    public static bool MultiSelect(string id, string[] options, bool[] selected, string allLabel, float width)
    {
        var count = 0;
        var first = -1;
        for (var i = 0; i < selected.Length; i++)
        {
            if (selected[i])
            {
                count++;
                first = first < 0 ? i : first;
            }
        }
        var preview = count == 0 ? allLabel : count == 1 ? options[first] : $"{count} selected";
        var changed = false;
        ImGui.SetNextItemWidth(width);
        if (ImGui.BeginCombo(id, preview, ImGuiComboFlags.HeightLarge))
        {
            if (count > 0)
            {
                if (ImGui.Selectable(allLabel, false, ImGuiSelectableFlags.DontClosePopups))
                {
                    Array.Clear(selected);
                    changed = true;
                }
                ImGui.Separator();
            }
            for (var i = 0; i < options.Length; ++i)
            {
                if (CheckRow($"{options[i]}##{id}-{i}", ref selected[i]))
                {
                    changed = true;
                }
            }
            ImGui.EndCombo();
        }
        return changed;
    }

    // A full-width row that toggles `value` on click and shows a small accent check mark on the right when on.
    // Plain text otherwise (no checkbox square). Keeps a surrounding popup open.
    public static bool CheckRow(string label, ref bool value)
    {
        var pos = ImGui.GetCursorScreenPos();
        var w = ImGui.GetContentRegionAvail().X;
        var clicked = ImGui.Selectable(label, false, ImGuiSelectableFlags.DontClosePopups);
        if (clicked)
        {
            value = !value;
        }
        if (value)
        {
            var check = FontAwesomeIcon.Check.ToIconString();
            var lineH = ImGui.GetTextLineHeight();
            using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
            {
                var size = ImGui.CalcTextSize(check);
                ImGui.GetWindowDrawList().AddText(new(pos.X + w - size.X - S(4), pos.Y + (lineH - size.Y) * 0.5f), Fade(AccentText), check);
            }
        }
        return clicked;
    }

    // A removable pill for an active filter: accent-tinted, label plus a small x. Returns true when clicked (remove).
    public static bool FilterChip(string id, string label)
    {
        var x = FontAwesomeIcon.Times.ToIconString();
        Vector2 labelSize;
        Vector2 xSize;
        using (Fonts.PushSmall())
        {
            labelSize = ImGui.CalcTextSize(label);
        }
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            xSize = ImGui.CalcTextSize(x) * 0.75f;
        }
        var padX = S(10);
        var h = MathF.Max(labelSize.Y, xSize.Y) + S(8);
        var size = new Vector2(padX + labelSize.X + S(7) + xSize.X + padX * 0.8f, h);
        var p = ImGui.GetCursorScreenPos();
        p.Y += (ImGui.GetFrameHeight() - h) * 0.5f;
        ImGui.SetCursorScreenPos(p);
        var clicked = ImGui.InvisibleButton(id, size);
        var hovered = ImGui.IsItemHovered();
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
        var dl = ImGui.GetWindowDrawList();
        dl.AddRectFilled(p, p + size, Fade(hovered ? WithAlpha(Accent, 0.26f) : AccentSoft), h * 0.5f);
        using (Fonts.PushSmall())
        {
            dl.AddText(new Vector2(p.X + padX, p.Y + (h - labelSize.Y) * 0.5f), Fade(AccentText), label);
        }
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            var font = ImGui.GetFont();
            dl.AddText(font, ImGui.GetFontSize() * 0.75f, new Vector2(p.X + padX + labelSize.X + S(7), p.Y + (h - xSize.Y) * 0.5f), Fade(hovered ? Fg : AccentText), x);
        }
        return clicked;
    }

    public static float ColorWidth => S(30);

    // Color swatch that opens a picker; `abgr` is an ImGui color (0xAABBGGRR).
    public static bool ColorField(string id, ref uint abgr)
    {
        var changed = false;
        var size = new Vector2(S(30), S(22));
        var p = ImGui.GetCursorScreenPos();
        var popup = $"{id}_picker";
        if (ImGui.InvisibleButton(id, size))
        {
            ImGui.OpenPopup(popup);
        }
        if (ImGui.IsItemHovered())
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
        var dl = ImGui.GetWindowDrawList();
        dl.AddRectFilled(p, p + size, Fade(abgr), S(6));
        dl.AddRect(p, p + size, Fade(Stroke2), S(6));

        if (ImGui.BeginPopup(popup))
        {
            var v = ImGui.ColorConvertU32ToFloat4(abgr);
            if (ImGui.ColorPicker4("##pick", ref v, ImGuiColorEditFlags.AlphaBar | ImGuiColorEditFlags.PickerHueWheel))
            {
                abgr = ImGui.ColorConvertFloat4ToU32(v);
                changed = true;
            }
            ImGui.EndPopup();
        }
        return changed;
    }

    public static bool Button(string label, bool primary = false, float width = 0f)
    {
        using var fp = ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(S(14), S(7)));
        using var c1 = ImRaii.PushColor(ImGuiCol.Button, primary ? Accent : Frame);
        using var c2 = ImRaii.PushColor(ImGuiCol.ButtonHovered, primary ? AccentHover : FrameHover);
        using var c3 = ImRaii.PushColor(ImGuiCol.ButtonActive, primary ? Accent : FrameActive);
        using var c4 = ImRaii.PushColor(ImGuiCol.Text, primary ? AccentInk : Fg);
        using var font = Fonts.PushStrong();
        return ImGui.Button(label, new(width, 0));
    }

    public static bool SmallButton(string label)
    {
        using var fp = ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(S(8), S(2)));
        using var c1 = ImRaii.PushColor(ImGuiCol.Button, Frame);
        using var c2 = ImRaii.PushColor(ImGuiCol.ButtonHovered, FrameHover);
        using var c3 = ImRaii.PushColor(ImGuiCol.ButtonActive, FrameActive);
        using var c4 = ImRaii.PushColor(ImGuiCol.Text, AccentText);
        using var font = Fonts.PushSmallStrong();
        return ImGui.Button(label);
    }

    public static bool SearchBox(string id, ref string text, string hint, float width)
    {
        ImGui.SetNextItemWidth(width);
        using var fp = ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(S(10), S(7)));
        using var c1 = ImRaii.PushColor(ImGuiCol.FrameBg, Inset);
        using var c2 = ImRaii.PushColor(ImGuiCol.FrameBgHovered, Inset);
        using var c3 = ImRaii.PushColor(ImGuiCol.FrameBgActive, Inset);
        using var b = ImRaii.PushStyle(ImGuiStyleVar.FrameBorderSize, 1f);
        return ImGui.InputTextWithHint(id, hint, ref text, 100);
    }

    public static void Chip(string text, uint fg, uint border)
    {
        using var font = Fonts.PushSmall();
        var ts = ImGui.CalcTextSize(text);
        var pad = new Vector2(S(7), S(2));
        var p = ImGui.GetCursorScreenPos();
        var size = ts + pad * 2;
        var dl = ImGui.GetWindowDrawList();
        dl.AddRect(p, p + size, Fade(border), S(6));
        dl.AddText(p + pad, Fade(fg), text);
        ImGui.Dummy(size);
    }

    // ---------- navigation ----------

    public static void NavGroup(string label)
    {
        ImGui.Dummy(new(0, S(6)));
        using (Fonts.PushSmall())
        {
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + S(10));
            Text(label.ToUpperInvariant(), Faint);
        }
    }

    public static bool NavItem(string id, FontAwesomeIcon icon, string label, bool active)
    {
        var w = ImGui.GetContentRegionAvail().X;
        var h = S(34);
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, new(w, h));
        var hovered = ImGui.IsItemHovered();
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }

        var dl = ImGui.GetWindowDrawList();
        if (active)
        {
            dl.AddRectFilled(p, p + new Vector2(w, h), Accent, S(9));
        }
        else if (hovered)
        {
            dl.AddRectFilled(p, p + new Vector2(w, h), HoverFill, S(9));
        }

        var fg = active ? AccentInk : hovered ? Fg : Muted;
        var iconText = icon.ToIconString();
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            var isz = ImGui.CalcTextSize(iconText);
            dl.AddText(new(p.X + S(12), p.Y + (h - isz.Y) * 0.5f), fg, iconText);
        }
        using (Fonts.PushStrong())
        {
            var tsz = ImGui.CalcTextSize(label);
            dl.AddText(new(p.X + S(40), p.Y + (h - tsz.Y) * 0.5f), fg, label);
        }
        return clicked;
    }

    // Color theme picker: one swatch per theme (primary color with a ring when selected); returns true when changed.
    public static bool ThemePicker(ref AccentTheme theme)
    {
        var changed = false;
        var d = S(26);
        var gap = S(12);
        foreach (var t in Enum.GetValues<AccentTheme>())
        {
            var p = ImGui.GetCursorScreenPos();
            if (ImGui.InvisibleButton($"##theme{t}", new(d + S(8), d + S(8))))
            {
                changed |= theme != t;
                theme = t;
            }
            var hovered = ImGui.IsItemHovered();
            if (hovered)
            {
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                ImGui.SetTooltip(t switch { AccentTheme.Blue => "Steel blue", AccentTheme.Pink => "Pastel pink", _ => t.ToString() });
            }
            var (primary, hover, _, _) = Palette(t);
            var c = p + new Vector2((d + S(8)) * 0.5f);
            var dl = ImGui.GetWindowDrawList();
            if (t == theme)
            {
                dl.AddCircle(c, d * 0.5f + S(3.5f), Fg, 32, S(2));
            }
            dl.AddCircleFilled(c, d * 0.5f, Rgb(hovered ? hover : primary), 32);
            ImGui.SameLine(0, gap);
        }
        ImGui.NewLine();
        return changed;
    }

    // collapsible group header for the sidebar: chevron, label and a count; returns true when clicked (caller toggles)
    public static bool NavSection(string id, string label, int count, bool open)
    {
        var w = ImGui.GetContentRegionAvail().X;
        var h = S(28);
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, new(w, h));
        var hovered = ImGui.IsItemHovered();
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
        var dl = ImGui.GetWindowDrawList();
        var fg = hovered ? Fg : Muted;
        var chevron = (open ? FontAwesomeIcon.ChevronDown : FontAwesomeIcon.ChevronRight).ToIconString();
        using (Fonts.PushSmall())
        {
            var countText = count.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var csz = ImGui.CalcTextSize(countText);
            dl.AddText(new(p.X + w - S(10) - csz.X, p.Y + (h - csz.Y) * 0.5f), Faint, countText);
            var maxW = w - S(36) - csz.X;
            var text = label.ToUpperInvariant();
            if (ImGui.CalcTextSize(text).X > maxW)
            {
                while (text.Length > 1 && ImGui.CalcTextSize(text + "…").X > maxW)
                {
                    text = text[..^1];
                }
                text += "…";
            }
            var tsz = ImGui.CalcTextSize(text);
            dl.AddText(new(p.X + S(28), p.Y + (h - tsz.Y) * 0.5f), fg, text);
        }
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            var isz = ImGui.CalcTextSize(chevron);
            dl.AddText(new(p.X + S(10), p.Y + (h - isz.Y) * 0.5f), fg, chevron);
        }
        if (hovered && label.Length > 0)
        {
            ImGui.SetTooltip(label);
        }
        return clicked;
    }

    public static bool IconButton(string id, FontAwesomeIcon icon, float size)
    {
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, new(size, size));
        var hovered = ImGui.IsItemHovered();
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
        var dl = ImGui.GetWindowDrawList();
        if (hovered)
        {
            dl.AddRectFilled(p, p + new Vector2(size, size), HoverFill, S(8));
        }
        var text = icon.ToIconString();
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            var ts = ImGui.CalcTextSize(text);
            dl.AddText(p + (new Vector2(size, size) - ts) * 0.5f, hovered ? Fg : Muted, text);
        }
        return clicked;
    }

    public static void Tooltip(string text)
    {
        if (text.Length > 0 && ImGui.IsItemHovered())
        {
            using var font = Fonts.PushBody();
            ImGui.SetTooltip(text);
        }
    }
}
