using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

// The look of a Ui.Pill.
public enum PillStyle
{
    Plain,    // Frame fill (FrameHover on hover): a filter or toggle on the window background
    Raised,   // FrameHover fill (FrameActive on hover): a pill inside a card
    Selected, // accent-tinted fill and accent outline: the active toggle of a group
    Marked,   // Raised with an accent outline: a pill that stands apart from its Raised neighbours
    Ghost,    // no fill (HoverFill on hover), solid Stroke2 outline, muted label: an "add" action
    Dashed,   // no fill (HoverFill on hover), dashed Stroke2 outline, muted label: an optional setting toggle
}

// What happened to a Ui.ImageChip this frame.
public enum ChipAction
{
    None,
    Open,   // the pill was clicked
    Remove, // its x was clicked
}

// Prism components: rows, toggles, sliders, segmented controls, buttons, chips, navigation, theme picker.
public static class Ui
{
    public const float ControlWidth = 220f; // standard width of the right-hand control column, unscaled

    // ---------- text ----------

    public static void Text(string text, uint color)
    {
        using var c = ImRaii.PushColor(ImGuiCol.Text, color);
        ImGui.TextUnformatted(text);
    }

    // Wraps at the content region's right edge (a table cell's in a table). Text in a column laid out by hand (SameLine,
    // a group) passes `wrapWidth` (scaled): it then wraps that far from the cursor, as an outer PushTextWrapPos would.
    public static void Wrapped(string text, uint color, float wrapWidth = 0f)
    {
        using var c = ImRaii.PushColor(ImGuiCol.Text, color);
        using var w = ImRaii.TextWrapPos(wrapWidth > 0f ? ImGui.GetCursorPosX() + wrapWidth : 0f);
        ImGui.TextUnformatted(text);
    }

    // Page title (Title font) and an optional one-line subtitle (Muted), then the standard block gap.
    public static void PageHeader(string title, string subtitle)
    {
        using (Fonts.PushTitle())
        {
            ImGui.TextUnformatted(title);
        }
        if (subtitle.Length > 0)
        {
            Gap(Space.Xs);
            using (Fonts.PushBody())
            {
                Wrapped(subtitle, Muted);
            }
        }
        Gap(Space.Lg);
    }

    // A line centered in the available width, shortened with "…" to fit: a panel's title (`heading`, the heading
    // font in Fg) or the muted small line under it.
    public static void TextCentered(string text, bool heading = false, uint color = 0)
    {
        var avail = ImGui.GetContentRegionAvail().X;
        using (heading ? Fonts.PushHeading() : Fonts.PushSmall())
        {
            var t = Fit(text, avail);
            var w = ImGui.CalcTextSize(t).X;
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + MathF.Max(0, (avail - w) * 0.5f));
            Text(t, color != 0 ? color : heading ? Fg : Muted);
        }
    }

    // A small uppercase muted label that starts a group inside a page, card or panel, with an optional faint note
    // right-aligned on the same line. Leaves a block gap above it unless it is the first thing in its window.
    public static void SectionLabel(string label, string? trailing = null)
    {
        if (ImGui.GetCursorPosY() > ImGui.GetCursorStartPos().Y + 0.5f)
        {
            Gap(Space.Lg);
        }
        using (Fonts.PushSmallStrong())
        {
            Text(label.ToUpperInvariant(), Muted);
        }
        if (trailing is { Length: > 0 })
        {
            using (Fonts.PushSmall())
            {
                ImGui.SameLine();
                var w = ImGui.CalcTextSize(trailing).X;
                ImGui.SetCursorPosX(ImGui.GetCursorPosX() + MathF.Max(0, ImGui.GetContentRegionAvail().X - w));
                Text(trailing, Faint);
            }
        }
    }

    // ---------- layout ----------

    // Leaves exactly `px` (unscaled, from the Space scale) between the previous item and the next one. ImGui already
    // adds ItemSpacing.y after every item, so this adds only the difference. Call it between two items.
    public static void Gap(float px)
    {
        var sp = ImGui.GetStyle().ItemSpacing.Y;
        var extra = S(px) - sp;
        if (extra >= sp)
        {
            ImGui.Dummy(new(0, extra - sp));
        }
        else
        {
            ImGui.SetCursorPosY(ImGui.GetCursorPosY() + extra);
        }
    }

    // Height shared by every control that sits on a toolbar or title row: Button, DangerButton, IconButton (square),
    // SearchBox, Combo, MultiSelect, Segmented, FilterChip, TextButton, SwitchLabel and RowLabel are all this tall, in
    // any font, so a row of them lines up without nudging. Only SmallButton is shorter (see SmallButtonHeight).
    public static float ControlHeight
    {
        get
        {
            using (Fonts.PushBody())
            {
                return ImGui.GetTextLineHeight() + S(14);
            }
        }
    }

    // After SameLine on a toolbar row: moves the cursor down so a line of text in the current font is centred on the
    // row's controls. For text that starts a row (before the controls), use RowLabel instead.
    public static void AlignToControl()
        => ImGui.SetCursorPosY(ImGui.GetCursorPosY() + MathF.Max(0f, (ControlHeight - ImGui.GetTextLineHeight()) * 0.5f));

    // A plain label that occupies a full row height (default ControlHeight; pass SmallButtonHeight for a row of small
    // buttons) with its text centred on it, followed by SameLine with the small gap. For a caption that starts a row of
    // controls ("Open in"), so the controls after it keep the row's top edge.
    public static void RowLabel(string text, uint color, float rowHeight = 0f)
    {
        var h = rowHeight > 0f ? rowHeight : ControlHeight;
        var p = ImGui.GetCursorScreenPos();
        var size = ImGui.CalcTextSize(text);
        ImGui.GetWindowDrawList().AddText(new Vector2(p.X, p.Y + MathF.Max(0f, (h - size.Y) * 0.5f)), Fade(color), text);
        ImGui.Dummy(new Vector2(size.X, h));
        ImGui.SameLine(0, S(Space.Sm));
    }

    // Vertical frame padding that makes a framed widget in the current font exactly ControlHeight tall.
    private static float ControlPadY() => MathF.Max(0f, (ControlHeight - ImGui.GetTextLineHeight()) * 0.5f);

    // Ends a toolbar row: a muted count or summary, right-aligned on the same line. The row then leaves the standard
    // 8 px gap below (plain ItemSpacing), so the content under it needs no extra spacing.
    public static void ToolbarSummary(string text, uint color = 0)
    {
        ImGui.SameLine();
        var w = ImGui.CalcTextSize(text).X;
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + MathF.Max(0, ImGui.GetContentRegionAvail().X - w));
        AlignToControl();
        Text(text, color == 0 ? Muted : color);
    }

    // Shortens text with an ellipsis so it fits `width` in the current font. Returns the text unchanged when it fits.
    public static string Fit(string text, float width)
    {
        if (ImGui.CalcTextSize(text).X <= width)
        {
            return text;
        }
        int lo = 0, hi = text.Length - 1; // longest prefix that fits, with the ellipsis
        while (lo < hi)
        {
            var mid = (lo + hi + 1) / 2;
            if (ImGui.CalcTextSize(string.Concat(text.AsSpan(0, mid).TrimEnd(), "…")).X <= width)
            {
                lo = mid;
            }
            else
            {
                hi = mid - 1;
            }
        }
        return lo == 0 ? "" : string.Concat(text.AsSpan(0, lo).TrimEnd(), "…");
    }

    // Ascent of the current font, for aligning baselines of text in different sizes on one line.
    public static float Ascent() => ImGui.GetFont().Ascent;

    // ---------- states ----------

    // A centered message for an empty, loading or failed view: a title and a short explanation.
    public static void EmptyState(string title, string body) => EmptyState(title, body, null, null);

    // The same with a glyph in a soft accent circle above the title, and an optional button under the text (what to do
    // next: "Show every pull"). Every line is centered; the text wraps at 420 px. Returns true when the button is
    // clicked. It fades in (Motion.Appear).
    public static bool EmptyState(string title, string body, FontAwesomeIcon? icon, string? action)
    {
        var avail = ImGui.GetContentRegionAvail();
        var x0 = ImGui.GetCursorPosX();
        var maxW = MathF.Min(avail.X * 0.85f, S(420));
        var lines = WrapLines(body, maxW);
        float titleH, lineH;
        using (Fonts.PushHeading())
        {
            titleH = ImGui.GetTextLineHeight();
        }
        lineH = ImGui.GetTextLineHeight() + S(2);
        var iconD = icon != null ? S(48) : 0f;
        var total = (icon != null ? iconD + S(Space.Md) : 0f) + titleH + S(Space.Sm) + lines.Count * lineH + (action != null ? S(Space.Lg) + ControlHeight : 0f);
        var appear = Motion.Appear("##empty-state", 0f, Motion.Enter);
        using var alpha = ImRaii.PushStyle(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * MathF.Max(0.01f, appear));
        var y = ImGui.GetCursorPosY() + MathF.Max(S(24), (avail.Y - total) * 0.42f) + (1f - appear) * S(Motion.EnterOffset);
        var dl = ImGui.GetWindowDrawList();
        var wx = ImGui.GetWindowPos().X - ImGui.GetScrollX();
        var wy = ImGui.GetWindowPos().Y - ImGui.GetScrollY();

        if (icon is { } glyph)
        {
            var c = new Vector2(wx + x0 + avail.X * 0.5f, wy + y + iconD * 0.5f);
            dl.AddCircleFilled(c, iconD * 0.5f, Fade(WithAlpha(Accent, 0.14f)));
            using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
            {
                var g = glyph.ToIconString();
                var gs = ImGui.CalcTextSize(g);
                dl.AddText(c - gs * 0.5f, Fade(AccentText), g);
            }
            y += iconD + S(Space.Md);
        }
        using (Fonts.PushHeading())
        {
            var tw = ImGui.CalcTextSize(title).X;
            ImGui.SetCursorPos(new Vector2(x0 + MathF.Max(0, (avail.X - tw) * 0.5f), y));
            Text(title, Fg);
        }
        y += titleH + S(Space.Sm);
        foreach (var line in lines)
        {
            var lw = ImGui.CalcTextSize(line).X;
            ImGui.SetCursorPos(new Vector2(x0 + MathF.Max(0, (avail.X - lw) * 0.5f), y));
            Text(line, Muted);
            y += lineH;
        }
        if (action == null)
        {
            return false;
        }
        y += S(Space.Lg) - S(2);
        ImGui.SetCursorPos(new Vector2(x0 + MathF.Max(0, (avail.X - ButtonWidth(action)) * 0.5f), y));
        return Button(action);
    }

    // `text` broken into lines no wider than `width` (in the current font), at spaces.
    public static List<string> WrapLines(string text, float width)
    {
        List<string> lines = [];
        var line = "";
        foreach (var word in text.Split(' '))
        {
            var next = line.Length == 0 ? word : $"{line} {word}";
            if (line.Length > 0 && ImGui.CalcTextSize(next).X > width)
            {
                lines.Add(line);
                line = word;
            }
            else
            {
                line = next;
            }
        }
        if (line.Length > 0)
        {
            lines.Add(line);
        }
        return lines;
    }

    // ---------- loading ----------

    // A turning cog at the cursor, `size` square (0: one text line), in AccentText unless a color is given. Takes its
    // room as an item, so text can follow on the same line.
    public static unsafe void Spinner(float size = 0f, uint color = 0)
    {
        size = size > 0 ? size : ImGui.GetTextLineHeight();
        var p = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(size, size));
        var dl = ImGui.GetWindowDrawList();
        var text = FontAwesomeIcon.Cog.ToIconString();
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            var fontSize = size * 0.9f;
            var ts = ImGui.CalcTextSize(text) * (fontSize / ImGui.GetFontSize());
            var first = dl.VtxBuffer.Size;
            dl.AddText(ImGui.GetFont(), fontSize, p + (new Vector2(size, size) - ts) * 0.5f, Fade(color == 0 ? AccentText : color), text);
            var angle = (float)(ImGui.GetTime() * Math.PI * 1.5 % (Math.PI * 2));
            var (sin, cos) = MathF.SinCos(angle);
            var c = p + new Vector2(size, size) * 0.5f;
            for (var i = first; i < dl.VtxBuffer.Size; i++)
            {
                var v = &dl.VtxBuffer.Data[i];
                var d = v->Pos - c;
                v->Pos = c + new Vector2(d.X * cos - d.Y * sin, d.X * sin + d.Y * cos);
            }
        }
    }

    // A line that says something is loading: a small turning cog, then the text (in `color`, Muted by default).
    public static void LoadingText(string text, uint color = 0)
    {
        var y = ImGui.GetCursorPosY();
        Spinner(ImGui.GetTextLineHeight(), color == 0 ? 0 : color);
        ImGui.SameLine(0, S(Space.Sm));
        ImGui.SetCursorPosY(y);
        Text(text, color == 0 ? Muted : color);
    }

    // EmptyState for something still loading: the same centred title and line, with a turning cog above them.
    public static void LoadingState(string title, string body)
    {
        var avail = ImGui.GetContentRegionAvail();
        var cog = S(28);
        var top = ImGui.GetCursorPosY() + MathF.Max(S(24), avail.Y * 0.3f) - cog - S(Space.Md);
        ImGui.SetCursorPos(new Vector2(ImGui.GetCursorPosX() + MathF.Max(0, (avail.X - cog) * 0.5f), MathF.Max(ImGui.GetCursorPosY(), top)));
        var x = ImGui.GetCursorPosX() - MathF.Max(0, (avail.X - cog) * 0.5f);
        Spinner(cog);
        ImGui.SetCursorPosX(x);
        Gap(Space.Md);
        var avail2 = ImGui.GetContentRegionAvail();
        float w;
        using (Fonts.PushHeading())
        {
            w = ImGui.CalcTextSize(title).X;
        }
        var bodyW = MathF.Min(ImGui.CalcTextSize(body).X, avail2.X * 0.8f);
        using (Fonts.PushHeading())
        {
            ImGui.SetCursorPosX(x + MathF.Max(0, (avail2.X - w) * 0.5f));
            Text(title, Fg);
        }
        ImGui.SetCursorPosX(x + MathF.Max(0, (avail2.X - bodyW) * 0.5f));
        using (ImRaii.TextWrapPos(ImGui.GetCursorPosX() + bodyW))
        using (ImRaii.PushColor(ImGuiCol.Text, Muted))
        {
            ImGui.TextUnformatted(body);
        }
    }

    // ---------- setting rows ----------
    // A rows table: label + description on the left, control right-aligned in a fixed column. controlWidth (scaled
    // px): a wider control column for a section whose controls need more room than the standard one (a dropdown and a
    // button side by side); a narrower value keeps the standard width.

    public static bool BeginRows(string id, float controlWidth = 0f)
    {
        using var cp = ImRaii.PushStyle(ImGuiStyleVar.CellPadding, new Vector2(0, S(9)));
        if (!ImGui.BeginTable(id, 2, ImGuiTableFlags.BordersInnerH | ImGuiTableFlags.SizingStretchProp))
        {
            return false;
        }
        ImGui.TableSetupColumn("label", ImGuiTableColumnFlags.WidthStretch);
        ImGui.TableSetupColumn("control", ImGuiTableColumnFlags.WidthFixed, MathF.Max(S(ControlWidth + 16), controlWidth));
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
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, new(S(40), S(22)));
        if (clicked)
        {
            value = !value;
        }
        var hovered = ImGui.IsItemHovered();
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
        DrawSwitch(p, value, hovered);
        return clicked;
    }

    // A switch with its label to the right, as one click target of ControlHeight (for toolbars).
    public static bool SwitchLabel(string id, string label, ref bool value)
    {
        var p = ImGui.GetCursorScreenPos();
        var h = ControlHeight;
        var labelW = ImGui.CalcTextSize(label).X;
        var clicked = ImGui.InvisibleButton(id, new(S(40) + S(Space.Sm) + labelW, h));
        if (clicked)
        {
            value = !value;
        }
        var hovered = ImGui.IsItemHovered();
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
        DrawSwitch(new(p.X, p.Y + (h - S(22)) * 0.5f), value, hovered);
        var th = ImGui.GetTextLineHeight();
        ImGui.GetWindowDrawList().AddText(new(p.X + S(40) + S(Space.Sm), p.Y + (h - th) * 0.5f), Fade(hovered || value ? Fg : Muted), label);
        return clicked;
    }

    private static void DrawSwitch(Vector2 p, bool value, bool hovered)
    {
        var w = S(40);
        var h = S(22);
        var dl = ImGui.GetWindowDrawList();
        var track = value ? (hovered ? AccentHover : Accent) : (hovered ? TrackHover : Track);
        dl.AddRectFilled(p, p + new Vector2(w, h), Fade(track), h * 0.5f);
        var r = h * 0.5f - S(3);
        var cx = value ? p.X + w - h * 0.5f : p.X + h * 0.5f;
        dl.AddCircleFilled(new(cx, p.Y + h * 0.5f), r, Fade(value ? AccentInk : Knob));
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

    public static float SegmentedWidth(string[] options, string?[]? badges = null)
    {
        var w = S(4);
        using (Fonts.PushBody())
        {
            for (var i = 0; i < options.Length; i++)
            {
                w += ImGui.CalcTextSize(options[i]).X + S(32) + BadgeRoom(badges, i);
            }
        }
        return w;
    }

    private static float BadgeRoom(string?[]? badges, int i)
    {
        if (badges is null || i >= badges.Length || badges[i] is not { Length: > 0 } b)
        {
            return 0f;
        }
        using (Fonts.PushSmallStrong())
        {
            return ImGui.CalcTextSize(b).X + S(12) + S(6);
        }
    }

    // A segmented switch (view tabs, NQ/HQ), as tall as every toolbar control: a dark track with a 2 px inset, the
    // selected segment a raised pill (lighter grey, thin light outline, soft shadow) with white text, the others muted.
    // `badges` puts a small count pill after a label (e.g. "Declutter 14"); `tips` is each option's tooltip (what
    // choosing it does), shown on hover.
    public static bool Segmented(string id, ref int index, string[] options, string?[]? badges = null, string?[]? tips = null)
    {
        var changed = false;
        using var font = Fonts.PushBody();
        var dl = ImGui.GetWindowDrawList();
        var h = ControlHeight;
        var innerH = h - S(4); // the selected segment, inset 2 px on every side
        var p = ImGui.GetCursorScreenPos();
        var total = SegmentedWidth(options, badges);
        dl.AddRectFilled(p, p + new Vector2(total, h), Fade(Nav), S(9));

        var x = p.X + S(2);
        for (var i = 0; i < options.Length; ++i)
        {
            var ts = ImGui.CalcTextSize(options[i]);
            var room = BadgeRoom(badges, i);
            var w = ts.X + S(32) + room;
            ImGui.SetCursorScreenPos(new(x, p.Y + S(2)));
            if (ImGui.InvisibleButton($"{id}_{i}", new(w, innerH)) && index != i)
            {
                index = i;
                changed = true;
            }
            var hovered = ImGui.IsItemHovered();
            if (hovered)
            {
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                if (tips is not null && i < tips.Length && tips[i] is { Length: > 0 } tip)
                {
                    Tooltip(tip);
                }
            }
            var mn = ImGui.GetItemRectMin();
            var mx = ImGui.GetItemRectMax();
            if (i == index)
            {
                dl.AddRectFilled(mn + new Vector2(0, S(1)), mx + new Vector2(0, S(1.5f)), Fade(Theme.Rgb(0x000000, 0.45f)), S(7)); // soft shadow
                dl.AddRectFilled(mn, mx, Fade(Track), S(7));
                dl.AddRect(mn, mx, Fade(Theme.Rgb(0xffffff, 0.10f)), S(7));
            }
            else if (hovered)
            {
                dl.AddRectFilled(mn, mx, Fade(HoverFill), S(7));
            }
            var tx = mn.X + S(16);
            dl.AddText(new(tx, mn.Y + (innerH - ts.Y) * 0.5f), Fade(i == index ? Fg : hovered ? Fg : Muted), options[i]);
            if (room > 0)
            {
                using (Fonts.PushSmallStrong())
                {
                    var b = badges![i]!;
                    var bs = ImGui.CalcTextSize(b);
                    var bw = bs.X + S(12);
                    var bh = bs.Y + S(2);
                    var bmin = new Vector2(tx + ts.X + S(6), mn.Y + (innerH - bh) * 0.5f);
                    dl.AddRectFilled(bmin, bmin + new Vector2(bw, bh), Fade(AccentSoft), bh * 0.5f);
                    dl.AddText(new(bmin.X + S(6), bmin.Y + S(1)), Fade(AccentText), b);
                }
            }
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
        using var fp = ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(S(10), ControlPadY()));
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
        using var fp = ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(S(10), ControlPadY()));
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
        var row = p;
        p.Y += (ControlHeight - h) * 0.5f;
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
        // occupy the full control height so the toolbar row keeps its height
        ImGui.SetCursorScreenPos(row);
        ImGui.Dummy(new Vector2(size.X, ControlHeight));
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

    // The standard button, ControlHeight tall. `primary` (accent fill) is for the one main action of a view or dialog;
    // every other action is a plain Button (frame fill and a thin Stroke2 edge), a link-like one a TextButton, a
    // destructive one a DangerButton.
    public static bool Button(string label, bool primary = false, float width = 0f)
    {
        using var font = Fonts.PushStrong();
        using var fp = ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(S(14), ControlPadY()));
        using var c1 = ImRaii.PushColor(ImGuiCol.Button, primary ? Accent : Frame);
        using var c2 = ImRaii.PushColor(ImGuiCol.ButtonHovered, primary ? AccentHover : FrameHover);
        using var c3 = ImRaii.PushColor(ImGuiCol.ButtonActive, primary ? Accent : FrameActive);
        using var c4 = ImRaii.PushColor(ImGuiCol.Text, primary ? AccentInk : Fg);
        // a plain button carries a thin edge so it reads as a button next to text, never as a label
        using var fb = ImRaii.PushStyle(ImGuiStyleVar.FrameBorderSize, primary ? 0f : 1f);
        using var c5 = ImRaii.PushColor(ImGuiCol.Border, Stroke2);
        var clicked = ImGui.Button(label, new(width, 0));
        if (primary)
        {
            Gradient.Sheen(ImGui.GetWindowDrawList(), ImGui.GetItemRectMin(), ImGui.GetItemRectMax(), ImGui.GetStyle().FrameRounding);
        }
        return clicked;
    }

    // A button that names what the player must do first ("Go to a summoning bell") in place of an action that cannot
    // run yet: same size as Button, warning-tinted text and a thin warning outline so it reads as a button and as a
    // to-do, never as a faded, disabled control. The caller decides what a click does (often nothing, or open a page).
    public static bool HintButton(string label, float width = 0f)
    {
        using var font = Fonts.PushStrong();
        using var fp = ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(S(14), ControlPadY()));
        using var fb = ImRaii.PushStyle(ImGuiStyleVar.FrameBorderSize, 1f);
        using var c1 = ImRaii.PushColor(ImGuiCol.Button, WithAlpha(Warn, 0.10f));
        using var c2 = ImRaii.PushColor(ImGuiCol.ButtonHovered, WithAlpha(Warn, 0.18f));
        using var c3 = ImRaii.PushColor(ImGuiCol.ButtonActive, WithAlpha(Warn, 0.24f));
        using var c4 = ImRaii.PushColor(ImGuiCol.Border, WithAlpha(Warn, 0.55f));
        using var c5 = ImRaii.PushColor(ImGuiCol.Text, Warn);
        return ImGui.Button(label, new(width, 0));
    }

    // A destructive action: same size as Button, tinted with the danger color, with a danger edge.
    public static bool DangerButton(string label, float width = 0f)
    {
        using var font = Fonts.PushStrong();
        using var fp = ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(S(14), ControlPadY()));
        using var c1 = ImRaii.PushColor(ImGuiCol.Button, WithAlpha(Danger, 0.16f));
        using var c2 = ImRaii.PushColor(ImGuiCol.ButtonHovered, WithAlpha(Danger, 0.28f));
        using var c3 = ImRaii.PushColor(ImGuiCol.ButtonActive, WithAlpha(Danger, 0.38f));
        using var c4 = ImRaii.PushColor(ImGuiCol.Text, Danger);
        using var fb = ImRaii.PushStyle(ImGuiStyleVar.FrameBorderSize, 1f);
        using var c5 = ImRaii.PushColor(ImGuiCol.Border, WithAlpha(Danger, 0.45f));
        return ImGui.Button(label, new(width, 0));
    }

    // Width of a Button or DangerButton with this label (for right-aligned setting rows and toolbars).
    public static float ButtonWidth(string label)
    {
        using var font = Fonts.PushStrong();
        return ImGui.CalcTextSize(label).X + 2 * S(14);
    }

    // A Button with an icon before its label ("Settings" with a cog), the pair centred. The label is also its ID, so
    // two on one window need different labels (or a "##suffix", which isn't shown). A label too long for `width` ends
    // in "…", with the whole label on hover.
    public static bool Button(string label, FontAwesomeIcon icon, bool primary = false, float width = 0f)
    {
        var w = width > 0 ? width : ButtonWidth(label, icon);
        var clicked = Button("##" + label, primary, w);
        var min = ImGui.GetItemRectMin();
        var h = ImGui.GetItemRectSize().Y;
        var dl = ImGui.GetWindowDrawList();
        var ink = Fade(primary ? AccentInk : Fg);
        float iconW;
        string glyph = icon.ToIconString();
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            iconW = ImGui.CalcTextSize(glyph).X;
        }
        var hovered = ImGui.IsItemHovered();
        var visible = Visible(label);
        string shown;
        using (Fonts.PushStrong())
        {
            shown = Fit(visible, MathF.Max(0f, w - 2 * S(14) - iconW - S(Space.Sm)));
            var x = min.X + (w - iconW - S(Space.Sm) - ImGui.CalcTextSize(shown).X) * 0.5f;
            using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
            {
                dl.AddText(new Vector2(x, min.Y + (h - ImGui.GetTextLineHeight()) * 0.5f), ink, glyph);
            }
            dl.AddText(new Vector2(x + iconW + S(Space.Sm), min.Y + (h - ImGui.GetTextLineHeight()) * 0.5f), ink, shown);
        }
        if (hovered && shown != visible)
        {
            Tooltip(visible);
        }
        return clicked;
    }

    // Width of a Button with an icon.
    public static float ButtonWidth(string label, FontAwesomeIcon icon)
    {
        float iconW;
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            iconW = ImGui.CalcTextSize(icon.ToIconString()).X;
        }
        return ButtonWidth(Visible(label)) + iconW + S(Space.Sm);
    }

    // A label without its "##id" part, as ImGui shows it.
    private static string Visible(string label) => label.IndexOf("##", StringComparison.Ordinal) is var i and >= 0 ? label[..i] : label;

    // A popup's or callout's closing row, right-aligned in the available width: the cancel as a TextButton, then the
    // confirm (accent, or the danger color when it destroys something; its label says what happens). While `enabled`
    // is false the confirm is greyed and `why` shows on hover. Returns 1 for the confirm, -1 for the cancel, 0 otherwise.
    public static int ConfirmRow(string id, string confirm, string cancel = "Cancel", bool danger = false, bool enabled = true, string? why = null)
    {
        var gap = S(Space.Lg);
        var confirmW = ButtonWidth(confirm);
        var cancelW = ImGui.CalcTextSize(cancel).X;
        var x = ImGui.GetCursorPosX() + MathF.Max(0f, ImGui.GetContentRegionAvail().X - confirmW - gap - cancelW);
        ImGui.SetCursorPosX(x);
        var result = 0;
        if (TextButton(id + "-cancel", cancel))
        {
            result = -1;
        }
        ImGui.SameLine(0, gap);
        using (Dalamud.Interface.Utility.Raii.ImRaii.Disabled(!enabled))
        {
            if ((danger ? DangerButton(confirm + id + "-confirm") : Button(confirm + id + "-confirm", primary: true)) && enabled)
            {
                result = 1;
            }
        }
        if (!enabled && why is { Length: > 0 } && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
        {
            ImGui.SetTooltip(why);
        }
        return result;
    }

    // Plain muted text that acts as a button (e.g. "Clear" beside filter pills): Fg on hover, ControlHeight tall.
    public static bool TextButton(string id, string label)
    {
        var p = ImGui.GetCursorScreenPos();
        var size = new Vector2(ImGui.CalcTextSize(label).X, ControlHeight);
        var clicked = ImGui.InvisibleButton(id, size);
        var hovered = ImGui.IsItemHovered();
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
        ImGui.GetWindowDrawList().AddText(new(p.X, p.Y + (size.Y - ImGui.GetTextLineHeight()) * 0.5f), Fade(hovered ? Fg : Muted), label);
        return clicked;
    }

    // A text link in AccentText (Small font), a hand cursor and a slightly brighter color on hover: "All nights on
    // this fight ›". Returns true when clicked.
    public static bool Link(string id, string label)
    {
        using var font = Fonts.PushSmall();
        var p = ImGui.GetCursorScreenPos();
        var size = new Vector2(ImGui.CalcTextSize(label).X, ImGui.GetTextLineHeight());
        var clicked = ImGui.InvisibleButton(id, size);
        var hovered = ImGui.IsItemHovered();
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
        ImGui.GetWindowDrawList().AddText(p, Fade(hovered ? Brighten(AccentText, 1.15f) : AccentText), label);
        return clicked;
    }

    // Height of a DropdownChip.
    public static float DropdownChipHeight => S(28);

    // Width of a DropdownChip with this label.
    public static float DropdownChipWidth(string label)
    {
        float tw;
        using (Fonts.PushBody())
        {
            tw = ImGui.CalcTextSize(label).X;
        }
        return tw + S(10) * 2 + S(6) + S(10);
    }

    // A compact picker button: the label and a small chevron in a Nav box with a faint edge (8 px radius, 28 px high),
    // beside a page title ("AAC Heavyweight M1 (Savage) · Tonight ⌄"). Open a ContextMenu when it returns true.
    public static bool DropdownChip(string id, string label, string? tooltip = null)
    {
        var dl = ImGui.GetWindowDrawList();
        var p = ImGui.GetCursorScreenPos();
        var size = new Vector2(DropdownChipWidth(label), DropdownChipHeight);
        var clicked = ImGui.InvisibleButton(id, size);
        var hovered = ImGui.IsItemHovered();
        var hover = Motion.Follow(id + "##hover", hovered ? 1f : 0f);
        dl.AddRectFilled(p, p + size, Fade(Nav), S(8));
        dl.AddRectFilled(p, p + size, Fade(WithAlpha(HoverFill, hover)), S(8));
        dl.AddRect(p, p + size, Fade(Stroke), S(8));
        float tw;
        using (Fonts.PushBody())
        {
            tw = ImGui.CalcTextSize(label).X;
            dl.AddText(p + new Vector2(S(10), (size.Y - ImGui.GetTextLineHeight()) * 0.5f), Fade(Fg), label);
        }
        // the chevron: two strokes, 10 px wide
        var cx = p.X + S(10) + tw + S(6) + S(5);
        var cy = p.Y + size.Y * 0.5f;
        var r = S(3.2f);
        dl.PathLineTo(new Vector2(cx - r, cy - r * 0.5f));
        dl.PathLineTo(new Vector2(cx, cy + r * 0.5f));
        dl.PathLineTo(new Vector2(cx + r, cy - r * 0.5f));
        dl.PathStroke(Fade(Muted), ImDrawFlags.None, S(1.6f));
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            if (tooltip is { Length: > 0 })
            {
                Tooltip(tooltip);
            }
        }
        return clicked;
    }

    // A quick action: an icon over a short label in a 10 px rounded box (Rewatch, Damage, Deaths, Coach under a pull).
    // `primary`: the accent's diagonal fill (Accent → AccentGlint); the others an inset box that lights its edge on
    // hover. Disabled: faded, with `why` on hover. Returns true when clicked while enabled.
    public static bool ActionTile(string id, FontAwesomeIcon icon, string label, Vector2 size, bool primary = false, bool enabled = true, string? why = null)
    {
        var dl = ImGui.GetWindowDrawList();
        var min = ImGui.GetCursorScreenPos();
        var max = min + size;
        var hit = ImGui.InvisibleButton(id, size);
        var hovered = ImGui.IsItemHovered();
        var hov = Motion.Follow(id + "##hover", hovered && enabled ? 1f : 0f);
        var alpha = enabled ? 1f : 0.4f;
        var r = S(10);
        if (primary)
        {
            var b = 1f + 0.08f * hov;
            Gradient.Rect(dl, min, max, 135f, [new(0f, Fade(WithAlpha(Brighten(Accent, b), alpha))), new(1f, Fade(WithAlpha(Brighten(AccentGlint, b), alpha)))], r);
        }
        else
        {
            dl.AddRectFilled(min, max, Fade(WithAlpha(Rgb(0x0f151d), alpha)), r);
            dl.AddRectFilled(min, max, Fade(WithAlpha(FrameHover, hov)), r);
            dl.AddRect(min, max, Fade(WithAlpha(Mix(CardBorder, WithAlpha(AccentText, 0.35f), hov), alpha)), r);
        }
        var fg = Fade(WithAlpha(primary ? AccentInk : Mix(Fg2, Fg, hov), alpha));
        float gh;
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            var g = icon.ToIconString();
            var gs = ImGui.CalcTextSize(g);
            gh = gs.Y;
        }
        float lh;
        using (Fonts.PushSmall())
        {
            lh = ImGui.GetTextLineHeight();
        }
        // icon and label centred as one block, 5 px apart
        var top = min.Y + (size.Y - gh - S(5) - lh) * 0.5f;
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            var g = icon.ToIconString();
            dl.AddText(new Vector2(min.X + (size.X - ImGui.CalcTextSize(g).X) * 0.5f, top), fg, g);
        }
        using (Fonts.PushSmall())
        {
            dl.AddText(new Vector2(min.X + (size.X - ImGui.CalcTextSize(label).X) * 0.5f, top + gh + S(5)), fg, label);
        }
        if (hovered)
        {
            if (enabled)
            {
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            }
            else if (why is { Length: > 0 })
            {
                Tooltip(why);
            }
        }
        return hit && enabled;
    }

    // One line of text in several colors ("2 deaths" in a tone, the rest muted), drawn with the draw list in the current
    // font from `pos`, cut with an ellipsis at `width`. Returns the width drawn.
    public static float DrawSpans(ImDrawListPtr dl, Vector2 pos, float width, params (string Text, uint Color)[] spans)
    {
        var x = pos.X;
        var right = pos.X + width;
        foreach (var (text, color) in spans)
        {
            if (text.Length == 0)
            {
                continue;
            }
            var room = right - x;
            if (room <= 0f)
            {
                break;
            }
            var shown = Fit(text, room);
            dl.AddText(new Vector2(x, pos.Y), Fade(color), shown);
            x += ImGui.CalcTextSize(shown).X;
            if (shown != text)
            {
                break;
            }
        }
        return x - pos.X;
    }

    // Height of a SmallButton: one SmallStrong line plus 2 px above and below.
    public static float SmallButtonHeight
    {
        get
        {
            using (Fonts.PushSmallStrong())
            {
                return ImGui.GetTextLineHeight() + S(4);
            }
        }
    }

    // A compact accent-text button for inline actions inside a panel or card, in a run of small text ("Open in"
    // links, Retry under an error). Never on a toolbar or title row: use Button there. A row of them that starts with a
    // caption uses RowLabel(text, color, SmallButtonHeight).
    public static bool SmallButton(string label)
    {
        using var fp = ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(S(8), S(2)));
        using var c1 = ImRaii.PushColor(ImGuiCol.Button, Frame);
        using var c2 = ImRaii.PushColor(ImGuiCol.ButtonHovered, FrameHover);
        using var c3 = ImRaii.PushColor(ImGuiCol.ButtonActive, FrameActive);
        using var c4 = ImRaii.PushColor(ImGuiCol.Text, AccentText);
        using var fb = ImRaii.PushStyle(ImGuiStyleVar.FrameBorderSize, 1f);
        using var c5 = ImRaii.PushColor(ImGuiCol.Border, Stroke2);
        using var font = Fonts.PushSmallStrong();
        return ImGui.Button(label);
    }

    public static bool SearchBox(string id, ref string text, string hint, float width)
    {
        ImGui.SetNextItemWidth(width);
        using var fp = ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(S(10), ControlPadY()));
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

    // A requirement as a chip ("Level 100", "Item level 690", "Unlocked"): an outline pill with a green check when it is
    // met, a dashed outline when it can't be checked, plain when it isn't met yet. Lays out inline: call
    // ImGui.SameLine between chips. `tooltip` shows on hover.
    public static void RequirementChip(string text, bool? met, string? tooltip = null)
    {
        using var font = Fonts.PushSmall();
        var ts = ImGui.CalcTextSize(text);
        var check = met == true ? S(16) : 0f;
        var pad = new Vector2(S(10), S(5));
        var size = new Vector2(ts.X + check, ts.Y) + pad * 2;
        // wraps against the room left from the cursor (a table cell or column, not only the window), only after SameLine
        // (the cursor still on the previous item's line, right of it)
        var at = ImGui.GetCursorScreenPos();
        if (size.X > ImGui.GetContentRegionAvail().X && at.Y < ImGui.GetItemRectMax().Y && at.X >= ImGui.GetItemRectMax().X)
        {
            ImGui.NewLine();
        }
        // a chip wider than a whole line (a long quest name in a narrow panel) ends in "…" with the whole text on hover
        var avail = ImGui.GetContentRegionAvail().X;
        if (size.X > avail && avail > 0)
        {
            var full = text;
            text = Fit(text, MathF.Max(0f, avail - pad.X * 2 - check));
            ts = ImGui.CalcTextSize(text);
            size = new Vector2(ts.X + check, ts.Y) + pad * 2;
            tooltip = tooltip is { Length: > 0 } ? full + "\n" + tooltip : full;
        }
        var p = ImGui.GetCursorScreenPos();
        var dl = ImGui.GetWindowDrawList();
        if (met is null)
        {
            DrawDashedRect(dl, p, p + size, WithAlpha(Fg, 0.35f), size.Y * 0.5f);
        }
        else
        {
            dl.AddRect(p, p + size, Fade(Stroke2), size.Y * 0.5f);
        }
        dl.AddText(p + pad, Fade(met is null ? Muted : Fg2), text);
        if (met == true)
        {
            using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
            {
                var glyph = FontAwesomeIcon.Check.ToIconString();
                var scale = 0.7f;
                var gs = ImGui.CalcTextSize(glyph) * scale;
                dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * scale, new Vector2(p.X + pad.X + ts.X + S(6), p.Y + (size.Y - gs.Y) * 0.5f), Fade(Safe), glyph);
            }
        }
        ImGui.Dummy(size);
        if (tooltip is { Length: > 0 })
        {
            Tooltip(tooltip);
        }
    }

    // ---------- navigation ----------

    // Width of the ThemePicker (for a right-aligned settings row).
    public static float ThemePickerWidth
    {
        get
        {
            var n = Theme.Choices.Count;
            return n * S(34) + (n - 1) * S(12);
        }
    }

    // Color theme picker: one swatch per theme (primary color with a ring when selected); returns true when changed.
    public static bool ThemePicker(ref AccentTheme theme)
    {
        var changed = false;
        var d = S(26);
        var gap = S(12);
        theme = Theme.Resolve(theme);
        foreach (var t in Theme.Choices)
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

    // A square icon button of ControlHeight: close, refresh and other icon actions on toolbars, title rows and panels.
    public static bool IconButton(string id, FontAwesomeIcon icon) => IconButton(id, icon, ControlHeight);

    // A square icon button of `size` (scaled). Prefer the ControlHeight overload.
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
            dl.AddRectFilled(p, p + new Vector2(size, size), Fade(HoverFill), S(8));
        }
        var text = icon.ToIconString();
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            var ts = ImGui.CalcTextSize(text);
            dl.AddText(p + (new Vector2(size, size) - ts) * 0.5f, Fade(hovered ? Fg : Muted), text);
        }
        return clicked;
    }

    // An IconButton (ControlHeight square, same hover and colors) whose glyph turns while `spinning`, in the accent
    // text color: a refresh that is in progress. The glyph's vertices are rotated about the button's centre. No hand
    // cursor while spinning; the click is still reported, so the caller decides whether to ignore it.
    public static bool SpinningIconButton(string id, FontAwesomeIcon icon, bool spinning) => SpinningIconButton(id, icon, spinning, ControlHeight);

    // The same at a given size (a small one sits inline with a line of text; the glyph shrinks with it).
    public static unsafe bool SpinningIconButton(string id, FontAwesomeIcon icon, bool spinning, float size)
    {
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, new Vector2(size, size));
        var hovered = ImGui.IsItemHovered();
        if (hovered && !spinning)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
        var dl = ImGui.GetWindowDrawList();
        if (hovered)
        {
            dl.AddRectFilled(p, p + new Vector2(size, size), Fade(HoverFill), MathF.Min(S(8), size * 0.3f));
        }
        var text = icon.ToIconString();
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            var fontSize = ImGui.GetFontSize() * MathF.Min(1f, size / ControlHeight * 1.15f);
            var ts = ImGui.CalcTextSize(text) * (fontSize / ImGui.GetFontSize());
            var first = dl.VtxBuffer.Size;
            dl.AddText(ImGui.GetFont(), fontSize, p + (new Vector2(size, size) - ts) * 0.5f, Fade(spinning ? AccentText : hovered ? Fg : Muted), text);
            if (spinning)
            {
                var angle = (float)(ImGui.GetTime() * Math.PI * 2 % (Math.PI * 2));
                var (sin, cos) = MathF.SinCos(angle);
                var c = p + new Vector2(size, size) * 0.5f;
                for (var i = first; i < dl.VtxBuffer.Size; i++)
                {
                    var v = &dl.VtxBuffer.Data[i];
                    var d = v->Pos - c;
                    v->Pos = c + new Vector2(d.X * cos - d.Y * sin, d.X * sin + d.Y * cos);
                }
            }
        }
        return clicked;
    }

    // ---------- pills ----------

    // Width of a Pill with this label (current font), optional count and status dot.
    public static float PillWidth(string label, int? count = null, bool dot = false)
    {
        var w = S(Space.Md) * 2 + ImGui.CalcTextSize(label).X + (dot ? PillDotW : 0f);
        if (count is { } c)
        {
            using (Fonts.PushMono())
            {
                w += ImGui.CalcTextSize(c.ToString()).X + S(Space.Sm);
            }
        }
        return w;
    }

    // The room a pill's status dot takes before its label: the 8 px dot and a gap.
    private static float PillDotW => S(8) + S(Space.Sm);

    // A rounded clickable pill of ControlHeight: the label in the current font and an optional muted mono count after
    // it. `style` picks the look (see PillStyle). `dot` (a color, 0 for none) puts a status dot before the label: a tab
    // for something that is on (Accent) or off (Track). Returns true when clicked; the caller keeps the state.
    public static bool Pill(string id, string label, int? count = null, PillStyle style = PillStyle.Plain, uint dot = 0)
    {
        var h = ControlHeight;
        var pad = S(Space.Md);
        var labelW = ImGui.CalcTextSize(label).X;
        var w = PillWidth(label, count, dot != 0);
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, new Vector2(w, h));
        var hovered = ImGui.IsItemHovered();
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
        var dl = ImGui.GetWindowDrawList();
        var max = p + new Vector2(w, h);
        var r = h * 0.5f;
        switch (style)
        {
            case PillStyle.Selected:
                dl.AddRectFilled(p, max, Fade(AccentSoft), r);
                dl.AddRect(p, max, Fade(WithAlpha(Accent, 0.45f)), r);
                break;
            case PillStyle.Dashed:
                if (hovered)
                {
                    dl.AddRectFilled(p, max, Fade(HoverFill), r);
                }
                DrawDashedPill(dl, p, max, Stroke2);
                break;
            case PillStyle.Ghost:
                if (hovered)
                {
                    dl.AddRectFilled(p, max, Fade(HoverFill), r);
                }
                dl.AddRect(p, max, Fade(Stroke2), r);
                break;
            case PillStyle.Raised:
            case PillStyle.Marked:
                dl.AddRectFilled(p, max, Fade(hovered ? FrameActive : FrameHover), r);
                if (style == PillStyle.Marked)
                {
                    dl.AddRect(p, max, Fade(WithAlpha(Accent, 0.45f)), r);
                }
                break;
            default:
                dl.AddRectFilled(p, max, Fade(hovered ? FrameHover : Frame), r);
                break;
        }
        var muted = style is PillStyle.Dashed or PillStyle.Ghost;
        var lx = p.X + pad;
        if (dot != 0)
        {
            dl.AddCircleFilled(new Vector2(lx + S(4), p.Y + h * 0.5f), S(4), Fade(dot));
            lx += PillDotW;
        }
        dl.AddText(new Vector2(lx, p.Y + (h - ImGui.GetTextLineHeight()) * 0.5f), Fade(muted ? Muted : Fg), label);
        if (count is { } c)
        {
            using (Fonts.PushMono())
            {
                dl.AddText(new Vector2(lx + labelW + S(Space.Sm), p.Y + (h - ImGui.GetTextLineHeight()) * 0.5f), Fade(Muted), c.ToString());
            }
        }
        return clicked;
    }

    // A 1 px dashed outline of a pill (fully rounded ends) from `min` to `max`, in `color` (faded for disabled).
    // A placeholder in the shape of what is loading (a row, a tile, a chart): a rounded block with a soft light
    // sweeping across it. Show it only when a read takes longer than about 300 ms, so a quick read never flickers.
    public static void Skeleton(Vector2 size, float rounding = 8f)
    {
        var w = size.X > 0 ? size.X : ImGui.GetContentRegionAvail().X;
        var p = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(w, size.Y));
        var dl = ImGui.GetWindowDrawList();
        var max = p + new Vector2(w, size.Y);
        dl.AddRectFilled(p, max, Fade(WithAlpha(Fg, 0.05f)), S(rounding));
        if (!Motion.Enabled)
        {
            return;
        }
        var t = Motion.Pulse(1.4f);
        var band = MathF.Min(S(160), w * 0.5f);
        var cx = p.X - band + (w + band * 2) * t;
        dl.PushClipRect(p, max, true);
        Gradient.Horizontal(dl, new Vector2(cx - band, p.Y), new Vector2(cx, max.Y), WithAlpha(Fg, 0f), Fade(WithAlpha(Fg, 0.05f)));
        Gradient.Horizontal(dl, new Vector2(cx, p.Y), new Vector2(cx + band, max.Y), Fade(WithAlpha(Fg, 0.05f)), WithAlpha(Fg, 0f));
        dl.PopClipRect();
    }

    // A tile to tick (a job to include in a run): a tick box, the title in small strong text and a figure in Mono under
    // it, `note` on hover. An accent tint and edge while on. Click to include or leave it out. `badge` (a short marker,
    // in `badgeTone`) sits after the figure when it fits.
    public static void CheckTile(string id, Vector2 size, string title, string value, string note, ref bool on, string? badge = null, Tone badgeTone = Tone.Warn)
    {
        var (w, h) = (size.X, size.Y);
        var p = ImGui.GetCursorScreenPos();
        if (ImGui.InvisibleButton(id, new Vector2(w, h)))
        {
            on = !on;
        }
        var hovered = ImGui.IsItemHovered();
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            ImGui.SetTooltip(note);
        }
        var dl = ImGui.GetWindowDrawList();
        dl.AddRectFilled(p, p + new Vector2(w, h), Fade(on ? AccentSoft : FrameHover), S(8));
        if (on || hovered)
        {
            dl.AddRect(p, p + new Vector2(w, h), Fade(WithAlpha(AccentText, on ? 0.45f : 0.2f)), S(8));
        }
        var x = p.X + S(Space.Sm) + S(2);
        var box = S(14);
        float titleH, valueH;
        using (Fonts.PushSmallStrong())
        {
            titleH = ImGui.GetTextLineHeight();
        }
        using (Fonts.PushMono())
        {
            valueH = ImGui.GetTextLineHeight();
        }
        var y = p.Y + (h - titleH - valueH) * 0.5f;
        var by = p.Y + (h - box) * 0.5f;
        DrawCheckAt(dl, new Vector2(x, by), box, on);
        var tx = x + box + S(Space.Sm);
        var room = w - (tx - p.X) - S(Space.Sm);
        using (Fonts.PushSmallStrong())
        {
            dl.AddText(new Vector2(tx, y), Fade(on ? Fg : Muted), Fit(title, room));
        }
        using (Fonts.PushMono())
        {
            var shown = Fit(value, room);
            dl.AddText(new Vector2(tx, y + titleH), Fade(on ? Fg2 : Faint), shown);
            if (badge is not null)
            {
                // a marker beside the figure (a first run), drawn only when it fits
                var bx = tx + ImGui.CalcTextSize(shown).X + S(Space.Xs);
                Badge.DrawAt(dl, new Vector2(bx, y + titleH + (valueH - Badge.HeightAt()) * 0.5f), badge, badgeTone, p.X + w - S(Space.Sm));
            }
        }
    }

    // A key cap at a position: a short code (a sector letter, a hotkey) in small strong text on an Inset fill with a
    // Stroke edge, at least square. Returns its width, for the next one beside it.
    public static float KeyCapAt(ImDrawListPtr dl, Vector2 p, string text)
    {
        using (Fonts.PushSmallStrong())
        {
            var tw = ImGui.CalcTextSize(text).X;
            var ch = S(18);
            var cw = MathF.Max(ch, tw + S(6));
            dl.AddRectFilled(p, p + new Vector2(cw, ch), Fade(Inset), S(5));
            dl.AddRect(p, p + new Vector2(cw, ch), Fade(Stroke), S(5));
            dl.AddText(new Vector2(p.X + (cw - tw) * 0.5f, p.Y + (ch - ImGui.GetTextLineHeight()) * 0.5f), Fade(Fg), text);
            return cw;
        }
    }

    // A tick box at a position, for rows that draw their own layout (a list of things to tick): on, an accent square
    // with the tick drawn as two strokes (no font needed, sharp at any size); off, a muted outline (Fg while hovered).
    // Disabled: both at 40%. DataTable.CheckCell draws the same box.
    public static void DrawCheckAt(ImDrawListPtr dl, Vector2 p, float size, bool on, bool hovered = false, bool enabled = true)
    {
        var alpha = enabled ? 1f : 0.4f;
        var r = MathF.Round(size * 0.22f);
        var max = p + new Vector2(size, size);
        if (on)
        {
            dl.AddRectFilled(p, max, Fade(WithAlpha(Accent, alpha)), r);
            var ink = Fade(WithAlpha(AccentInk, alpha));
            var t = MathF.Max(1.2f, size * 0.13f);
            var a = p + new Vector2(size * 0.24f, size * 0.52f);
            var b = p + new Vector2(size * 0.43f, size * 0.70f);
            var c = p + new Vector2(size * 0.77f, size * 0.32f);
            dl.AddLine(a, b, ink, t);
            dl.AddLine(b, c, ink, t);
        }
        else
        {
            dl.AddRect(p, max, Fade(WithAlpha(hovered && enabled ? Fg : Muted, alpha)), r, ImDrawFlags.None, S(1.5f));
        }
    }

    // A dashed rounded box outline (something not read yet): dashes along the straight edges, solid corner arcs.
    public static void DrawDashedRect(ImDrawListPtr dl, Vector2 min, Vector2 max, uint color, float rounding)
    {
        color = Fade(color);
        var dash = S(4);
        var r = MathF.Min(rounding, MathF.Min(max.X - min.X, max.Y - min.Y) * 0.5f);
        for (var x = min.X + r; x < max.X - r; x += dash * 2)
        {
            var e = MathF.Min(x + dash, max.X - r);
            dl.AddLine(new Vector2(x, min.Y), new Vector2(e, min.Y), color);
            dl.AddLine(new Vector2(x, max.Y - 1), new Vector2(e, max.Y - 1), color);
        }
        for (var y = min.Y + r; y < max.Y - r; y += dash * 2)
        {
            var e = MathF.Min(y + dash, max.Y - r);
            dl.AddLine(new Vector2(min.X, y), new Vector2(min.X, e), color);
            dl.AddLine(new Vector2(max.X - 1, y), new Vector2(max.X - 1, e), color);
        }
        void Corner(Vector2 c, float a0)
        {
            dl.PathArcTo(c, r - 0.5f, a0, a0 + MathF.PI * 0.5f, 6);
            dl.PathStroke(color, ImDrawFlags.None, 1f);
        }
        Corner(new Vector2(min.X + r, min.Y + r), MathF.PI);
        Corner(new Vector2(max.X - r, min.Y + r), MathF.PI * 1.5f);
        Corner(new Vector2(max.X - r, max.Y - r), 0f);
        Corner(new Vector2(min.X + r, max.Y - r), MathF.PI * 0.5f);
    }

    // A dotted rounded box outline (a date from elsewhere, e.g. the Lodestone): round dots along the straight edges and
    // around the corners.
    public static void DrawDottedRect(ImDrawListPtr dl, Vector2 min, Vector2 max, uint color, float rounding)
    {
        color = Fade(color);
        var step = S(5);
        var dot = MathF.Max(1f, S(1.1f));
        var r = MathF.Min(rounding, MathF.Min(max.X - min.X, max.Y - min.Y) * 0.5f);
        for (var x = min.X + r; x <= max.X - r; x += step)
        {
            dl.AddCircleFilled(new Vector2(x, min.Y), dot, color, 6);
            dl.AddCircleFilled(new Vector2(x, max.Y), dot, color, 6);
        }
        for (var y = min.Y + r + step; y <= max.Y - r - step * 0.5f; y += step)
        {
            dl.AddCircleFilled(new Vector2(min.X, y), dot, color, 6);
            dl.AddCircleFilled(new Vector2(max.X, y), dot, color, 6);
        }
        var n = Math.Max(2, (int)(MathF.PI * 0.5f * r / step));
        void Corner(Vector2 c, float a0)
        {
            for (var i = 1; i < n; i++)
            {
                var a = a0 + MathF.PI * 0.5f * i / n;
                dl.AddCircleFilled(c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r, dot, color, 6);
            }
        }
        Corner(new Vector2(min.X + r, min.Y + r), MathF.PI);
        Corner(new Vector2(max.X - r, min.Y + r), MathF.PI * 1.5f);
        Corner(new Vector2(max.X - r, max.Y - r), 0f);
        Corner(new Vector2(min.X + r, max.Y - r), MathF.PI * 0.5f);
    }

    public static void DrawDashedPill(ImDrawListPtr dl, Vector2 min, Vector2 max, uint color)
    {
        color = Fade(color);
        var dash = S(4);
        var r = (max.Y - min.Y) * 0.5f;
        for (var x = min.X + r; x < max.X - r; x += dash * 2)
        {
            var e = MathF.Min(x + dash, max.X - r);
            dl.AddLine(new Vector2(x, min.Y), new Vector2(e, min.Y), color);
            dl.AddLine(new Vector2(x, max.Y - 1), new Vector2(e, max.Y - 1), color);
        }
        dl.PathArcTo(new Vector2(min.X + r, min.Y + r), r - 0.5f, MathF.PI * 0.5f, MathF.PI * 1.5f, 10);
        dl.PathStroke(color, ImDrawFlags.None, 1f);
        dl.PathArcTo(new Vector2(max.X - r, min.Y + r), r - 0.5f, -MathF.PI * 0.5f, MathF.PI * 0.5f, 10);
        dl.PathStroke(color, ImDrawFlags.None, 1f);
    }

    // Width of an ImageChip with this label (current font).
    public static float ImageChipWidth(string label, float maxLabelWidth = 200f)
        => S(6) + S(20) + S(Space.Sm) + ImGui.CalcTextSize(Fit(label, S(maxLabelWidth))).X + S(Space.Xs) + ImageChipCloseSize();

    private static float ImageChipCloseSize() => ControlHeight - S(Space.Xs);

    // A ControlHeight pill with a 20 px image, a label (shortened to `maxLabelWidth`, unscaled) and a remove x at its
    // right end that shows while the pill is hovered: a recently viewed thing. `drawImage(drawList, topLeft, size)`
    // draws the image (the kit does not know textures). Returns Open for a click on the pill, Remove for the x.
    public static ChipAction ImageChip(string id, string label, Action<ImDrawListPtr, Vector2, float> drawImage, string? removeTooltip = null,
        float maxLabelWidth = 200f)
    {
        var h = ControlHeight;
        var icon = S(20);
        var name = Fit(label, S(maxLabelWidth));
        var w = ImageChipWidth(label, maxLabelWidth);
        var close = ImageChipCloseSize();
        var p = ImGui.GetCursorScreenPos();
        var chipHovered = ImGui.IsMouseHoveringRect(p, p + new Vector2(w, h)) && ImGui.IsWindowHovered();

        var open = ImGui.InvisibleButton(id, new Vector2(w - close, h));
        var openHovered = ImGui.IsItemHovered();
        ImGui.SameLine(0, 0);
        var closeP = ImGui.GetCursorScreenPos();
        var remove = ImGui.InvisibleButton(id + "-x", new Vector2(close, h));
        var closeHovered = ImGui.IsItemHovered();
        if (openHovered || closeHovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
        if (closeHovered && removeTooltip is { Length: > 0 })
        {
            Tooltip(removeTooltip);
        }

        var dl = ImGui.GetWindowDrawList();
        dl.AddRectFilled(p, p + new Vector2(w, h), Fade(chipHovered ? FrameHover : Frame), h * 0.5f);
        drawImage(dl, p + new Vector2(S(6), (h - icon) * 0.5f), icon);
        dl.AddText(p + new Vector2(S(6) + icon + S(Space.Sm), (h - ImGui.GetTextLineHeight()) * 0.5f), Fade(Fg), name);
        if (chipHovered)
        {
            var c = closeP + new Vector2(close * 0.5f, h * 0.5f);
            if (closeHovered)
            {
                dl.AddCircleFilled(c, close * 0.36f, Fade(HoverFill));
            }
            var a = S(3.5f);
            var color = Fade(closeHovered ? Fg : Muted);
            dl.AddLine(c + new Vector2(-a, -a), c + new Vector2(a, a), color, S(1.5f));
            dl.AddLine(c + new Vector2(-a, a), c + new Vector2(a, -a), color, S(1.5f));
        }
        return remove ? ChipAction.Remove : open ? ChipAction.Open : ChipAction.None;
    }

    // ---------- dropdowns and menus ----------

    // Width of a chip dropdown showing `preview` (text, padding and the chevron).
    // Width of a dropdown with a picture (BeginDropdown's `icon`): 12 px, the 20 px picture, 8 px, the label, 8 px, the
    // chevron, 12 px.
    public static float DropdownWidth(string preview, bool strong)
    {
        using (strong ? Fonts.PushStrong() : Fonts.PushBody())
        {
            return S(12) + S(20) + S(8) + ImGui.CalcTextSize(preview).X + S(8) + S(10) + S(12);
        }
    }

    public static float DropdownWidth(string preview)
    {
        using (Fonts.PushBody())
        {
            return ImGui.CalcTextSize(preview).X + S(10) * 2 + S(16);
        }
    }

    // A quiet chip that opens a popup the caller fills (menu rows, a search box, buttons): the preview in the body
    // font, a small chevron, a Frame fill with a thin outline. `width` 0 sizes it to the preview. `minSize` and
    // `maxSize` (scaled) constrain the popup. Returns true when open: draw the contents, then call EndDropdown.
    public static bool BeginDropdown(string id, string preview, float width, Vector2? minSize = null, Vector2? maxSize = null,
        bool strong = false, ImGuiComboFlags flags = ImGuiComboFlags.HeightLarge, IconDrawer? icon = null)
    {
        var w = width > 0 ? width : icon is not null ? DropdownWidth(preview, strong) : DropdownWidth(preview);
        ImGui.SetNextItemWidth(w);
        if (minSize is not null || maxSize is not null)
        {
            ImGui.SetNextWindowSizeConstraints(minSize ?? Vector2.Zero, maxSize ?? new Vector2(float.MaxValue, float.MaxValue));
        }
        var p = ImGui.GetCursorScreenPos();
        bool open;
        using (ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(S(10), ControlPadY())))
        using (ImRaii.PushStyle(ImGuiStyleVar.FrameBorderSize, 1f))
        using (ImRaii.PushColor(ImGuiCol.FrameBg, Frame).Push(ImGuiCol.FrameBgHovered, FrameHover).Push(ImGuiCol.FrameBgActive, FrameHover)
                   .Push(ImGuiCol.Border, Theme.Rgb(0xffffff, 0.06f)).Push(ImGuiCol.Text, Theme.Rgb(0xc4ccd6)))
        using (ImRaii.PushStyle(ImGuiStyleVar.FrameRounding, S(8)))
        using (strong ? Fonts.PushStrong() : null)
        {
            open = ImGui.BeginCombo(id, icon is null ? preview : "", flags | ImGuiComboFlags.NoArrowButton);
        }
        var h = ImGui.GetItemRectSize().Y;
        if (icon is not null)
        {
            // a 20 px picture before the label (the kind's own game icon), 12 px in, 8 px before the label
            var dl = ImGui.GetWindowDrawList();
            var size = MathF.Floor(S(20));
            icon(dl, new Vector2(p.X + S(12), MathF.Floor(p.Y + (h - size) * 0.5f)), size);
            using (strong ? Fonts.PushStrong() : null)
            {
                dl.AddText(new Vector2(p.X + S(12) + size + S(8), p.Y + (h - ImGui.GetTextLineHeight()) * 0.5f), Fade(Fg),
                    Fit(preview, w - S(12) - size - S(8) - S(8) - S(10) - S(12)));
            }
        }
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            var glyph = FontAwesomeIcon.ChevronDown.ToIconString();
            var scale = 0.6f;
            var gs = ImGui.CalcTextSize(glyph) * scale;
            ImGui.GetWindowDrawList().AddText(ImGui.GetFont(), ImGui.GetFontSize() * scale, new Vector2(p.X + w - S(10) - gs.X, p.Y + (h - gs.Y) * 0.5f), Fade(Muted), glyph);
        }
        return open;
    }

    // A quiet chip that opens something (a rules popup, a menu): same look as a dropdown chip, without the chevron, with
    // an optional Font Awesome icon before the label. ControlHeight tall. Returns true when clicked.
    public static bool ChipButton(string id, string label, FontAwesomeIcon? icon = null)
    {
        float tw;
        using (Fonts.PushBody())
        {
            tw = ImGui.CalcTextSize(label).X;
        }
        var iconW = icon is null ? 0f : S(14) + S(6);
        var size = new Vector2(tw + iconW + S(10) * 2, ControlHeight);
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
        dl.AddRect(p, p + size, Fade(Theme.Rgb(0xffffff, 0.06f)), r);
        var x = p.X + S(10);
        if (icon is { } glyph)
        {
            using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
            {
                var g = glyph.ToIconString();
                var scale = 0.75f;
                var gs = ImGui.CalcTextSize(g) * scale;
                dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * scale, new Vector2(x + (S(14) - gs.X) * 0.5f, p.Y + (size.Y - gs.Y) * 0.5f), Fade(Muted), g);
            }
            x += iconW;
        }
        using (Fonts.PushBody())
        {
            dl.AddText(new Vector2(x, p.Y + (size.Y - ImGui.GetTextLineHeight()) * 0.5f), Fade(hovered ? Fg : Theme.Rgb(0xc4ccd6)), label);
        }
        return clicked;
    }

    // A quiet chip that toggles a filter ("Only stale"): Frame with an outline when off, FrameActive with white text and
    // an accent outline when on. ControlHeight tall. Returns true when clicked (the value is flipped).
    public static bool ToggleChip(string id, string label, ref bool on)
    {
        float tw;
        using (Fonts.PushBody())
        {
            tw = ImGui.CalcTextSize(label).X;
        }
        var size = new Vector2(tw + S(10) * 2, ControlHeight);
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, size);
        var hovered = ImGui.IsItemHovered();
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
        if (clicked)
        {
            on = !on;
        }
        var dl = ImGui.GetWindowDrawList();
        var r = S(8);
        dl.AddRectFilled(p, p + size, Fade(on ? FrameActive : hovered ? FrameHover : Frame), r);
        dl.AddRect(p, p + size, Fade(on ? WithAlpha(AccentText, 0.5f) : Theme.Rgb(0xffffff, 0.06f)), r);
        using (Fonts.PushBody())
        {
            dl.AddText(new Vector2(p.X + S(10), p.Y + (size.Y - ImGui.GetTextLineHeight()) * 0.5f), Fade(on ? Fg : Theme.Rgb(0xc4ccd6)), label);
        }
        return clicked;
    }

    // A filter chip made of an icon and a short mono count, ControlHeight tall, in a run of filters (roles, kinds): the
    // icon is drawn by `icon` in a 20 px square; `on` tints it like ToggleChip; `tooltip` names it on hover (an icon
    // needs its name). A chip whose count is "0" is dimmed. Returns true when clicked (the caller flips its state).
    public static bool IconChip(string id, IconDrawer icon, string count, bool on, string tooltip)
    {
        var iconSize = S(20);
        float tw;
        using (Fonts.PushMono())
        {
            tw = ImGui.CalcTextSize(count).X;
        }
        var size = new Vector2(S(6) + iconSize + S(5) + tw + S(8), ControlHeight);
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, size);
        var hovered = ImGui.IsItemHovered();
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            using (Fonts.PushBody())
            {
                ImGui.SetTooltip(tooltip);
            }
        }
        var dl = ImGui.GetWindowDrawList();
        var r = S(8);
        dl.AddRectFilled(p, p + size, Fade(on ? FrameActive : hovered ? FrameHover : Frame), r);
        dl.AddRect(p, p + size, Fade(on ? WithAlpha(AccentText, 0.5f) : Theme.Rgb(0xffffff, 0.06f)), r);
        var dim = count == "0";
        var ip = new Vector2(p.X + S(6), p.Y + (size.Y - iconSize) * 0.5f);
        icon(dl, ip, iconSize);
        if (dim)
        {
            dl.AddRectFilled(ip, ip + new Vector2(iconSize, iconSize), Fade(WithAlpha(Frame, 0.6f)), S(4));
        }
        using (Fonts.PushMono())
        {
            dl.AddText(new Vector2(ip.X + iconSize + S(5), p.Y + (size.Y - ImGui.GetTextLineHeight()) * 0.5f),
                Fade(dim ? Faint : on ? Fg : Theme.Rgb(0xc4ccd6)), count);
        }
        return clicked;
    }

    // A thin vertical rule between groups of chips in a toolbar (the role filter's combat / crafters / gatherers).
    public static void ChipDivider()
    {
        var p = ImGui.GetCursorScreenPos();
        var h = S(20);
        ImGui.Dummy(new Vector2(S(1), ControlHeight));
        ImGui.GetWindowDrawList().AddLine(new Vector2(p.X, p.Y + (ControlHeight - h) * 0.5f), new Vector2(p.X, p.Y + (ControlHeight + h) * 0.5f), Fade(Stroke));
    }

    // Closes a dropdown opened by BeginDropdown (only when it returned true).
    public static void EndDropdown() => ImGui.EndCombo();

    // A menu row (in a dropdown or popup), 30 px tall and at least 200 px wide: an icon, the label, an optional muted
    // mono count on the right. `current` marks the active entry with an accent tint and an accent icon. Returns true
    // when clicked.
    // The row asks for the width its label and count need, so a popup that sizes to its content grows to fit (up to the
    // popup's maximum width; a label still too long ends in "…").
    public static bool MenuRow(string id, FontAwesomeIcon icon, string label, string? count = null, bool current = false)
    {
        var w = MathF.Max(MathF.Max(S(200), ImGui.GetContentRegionAvail().X), MenuRowWidth(label, count));
        var h = S(30);
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, new Vector2(w, h));
        DrawMenuRow(p, w, h, S(Space.Md), icon, label, count, false, current, false);
        return clicked;
    }

    // The same menu row with a picture for its icon (a game icon: the kind's own menu icon), 22 px.
    public static bool MenuRow(string id, IconDrawer icon, string label, string? count = null, bool current = false)
    {
        var w = MathF.Max(MathF.Max(S(200), ImGui.GetContentRegionAvail().X), MenuRowWidth(label, count) + S(4));
        var h = S(32);
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, new Vector2(w, h));
        DrawMenuRow(p, w, h, S(Space.Md), FontAwesomeIcon.None, label, count, false, current, false, icon);
        return clicked;
    }

    // A toggle menu row, 28 px tall and full width: an icon (indented by 16 px with `indent`, Faint with `muted`), the
    // label and an accent check on the right while `value` is on. A click toggles `value` and returns true.
    public static bool MenuRow(string id, FontAwesomeIcon icon, string label, ref bool value, bool indent = false, bool muted = false)
    {
        var w = ImGui.GetContentRegionAvail().X;
        var h = S(28);
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, new Vector2(w, h));
        if (clicked)
        {
            value = !value;
        }
        DrawMenuRow(p, w, h, S(Space.Sm) + (indent ? S(Space.Lg) : 0), icon, label, null, value, false, muted);
        return clicked;
    }

    // A group heading inside a dropdown or popup menu: small uppercase muted text with room above it (less for the
    // first), so a long menu reads in groups ("RIDES AND COMPANIONS").
    public static void MenuHeading(string label, bool first = false)
    {
        var w = MathF.Max(S(200), ImGui.GetContentRegionAvail().X);
        var h = S(first ? 20 : 28);
        var p = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(w, h));
        using (Fonts.PushSmallStrong())
        {
            ImGui.GetWindowDrawList().AddText(new Vector2(p.X + S(Space.Md), p.Y + h - ImGui.GetTextLineHeight() - S(4)), Fade(Muted), label.ToUpperInvariant());
        }
    }

    // Draws a menu row over the item just submitted (an InvisibleButton at `p` of w x h).
    // The width a menu row needs to show `label` and `count` whole (scaled).
    public static float MenuRowWidth(string label, string? count = null)
    {
        var w = S(Space.Md) + S(18) + S(Space.Sm) + ImGui.CalcTextSize(label).X + S(Space.Md);
        if (count is { Length: > 0 })
        {
            using (Fonts.PushMono())
            {
                w += S(Space.Lg) + ImGui.CalcTextSize(count).X;
            }
        }
        return w;
    }

    private static void DrawMenuRow(Vector2 p, float w, float h, float padX, FontAwesomeIcon icon, string label, string? count, bool on, bool current, bool muted,
        IconDrawer? art = null)
    {
        float countW = 0;
        if (count is { Length: > 0 })
        {
            using (Fonts.PushMono())
            {
                countW = S(Space.Lg) + ImGui.CalcTextSize(count).X;
            }
        }
        // what the row cannot show ends in "…" (the visible width: a popup may still be growing to fit)
        var visibleRight = MathF.Min(p.X + w, ImGui.GetWindowPos().X + ImGui.GetWindowSize().X - ImGui.GetStyle().WindowPadding.X);
        label = Fit(label, MathF.Max(0f, visibleRight - (p.X + padX + S(18) + S(Space.Sm)) - countW - S(Space.Md) - (on ? S(18) : 0f)));
        var hovered = ImGui.IsItemHovered();
        var dl = ImGui.GetWindowDrawList();
        if (current || hovered)
        {
            dl.AddRectFilled(p, p + new Vector2(w, h), Fade(current ? AccentSoft : HoverFill), S(6));
        }
        var x = p.X + padX;
        if (art is not null)
        {
            var size = S(22);
            art(dl, new Vector2(x - S(2), p.Y + (h - size) * 0.5f), size);
        }
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            if (art is null)
            {
                var glyph = icon.ToIconString();
                dl.AddText(new Vector2(x, p.Y + (h - ImGui.GetTextLineHeight()) * 0.5f), Fade(current ? AccentText : muted ? Faint : Muted), glyph);
            }
            if (on)
            {
                var mark = FontAwesomeIcon.Check.ToIconString();
                var cs = ImGui.CalcTextSize(mark);
                dl.AddText(new Vector2(visibleRight - cs.X - S(Space.Sm), p.Y + (h - cs.Y) * 0.5f), Fade(AccentText), mark);
            }
        }
        dl.AddText(new Vector2(x + S(18) + S(Space.Sm), p.Y + (h - ImGui.GetTextLineHeight()) * 0.5f), Fade(Fg), label);
        if (count is { Length: > 0 })
        {
            using (Fonts.PushMono())
            {
                var cw = ImGui.CalcTextSize(count).X;
                dl.AddText(new Vector2(visibleRight - S(Space.Md) - cw, p.Y + (h - ImGui.GetTextLineHeight()) * 0.5f), Fade(Muted), count);
            }
        }
    }

    // ---------- small drawing helpers ----------

    // A 1 px Stroke line across `width` (scaled; 0 = the available width) with a gap of `above` (unscaled, from Space)
    // before it and `below` (default: the same) after it: separates groups in a card, panel, popup or tooltip.
    public static void Divider(float above = Space.Md, float? below = null, float width = 0f)
    {
        // `above` and `below` are the distances from the previous item's bottom to the line and from the line to the next
        // item's top, item spacing included (so small values do not put the line inside the next row)
        var p = ImGui.GetCursorScreenPos();
        var lineY = MathF.Round(p.Y - ImGui.GetStyle().ItemSpacing.Y + S(above));
        var w = width > 0f ? width : ImGui.GetContentRegionAvail().X;
        ImGui.GetWindowDrawList().AddLine(new Vector2(p.X, lineY), new Vector2(p.X + w, lineY), Fade(Stroke));
        Gap(above + (below ?? above));
    }

    // Draws text in the current font with its right edge at `right`, top at `y` (screen coordinates), with the draw
    // list: for right-aligned figures inside a custom-drawn row or card.
    public static void DrawTextRight(ImDrawListPtr dl, float right, float y, string text, uint color)
        => dl.AddText(new Vector2(right - ImGui.CalcTextSize(text).X, y), Fade(color), text);

    public static void Tooltip(string text)
    {
        if (text.Length > 0 && ImGui.IsItemHovered())
        {
            using var font = Fonts.PushBody();
            ImGui.SetTooltip(text);
        }
    }
}
