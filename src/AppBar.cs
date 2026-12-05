using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

// What was clicked on an AppBar.Status chip.
public enum StatusClick
{
    None,
    Body,   // the chip itself (open the activity panel)
    Action, // its trailing action ("Stop")
}

// The app bar that replaces a window's title bar (see the "Ledger redesign" canvas): a brand block as wide as the rail
// on the left, one large search field in the middle, and quiet ghost buttons on the right (status, money, profile).
// Everything is placed with screen positions so the caller lays the right side out from the right edge:
//
//   var bar = AppBar.Begin(width);
//   AppBar.Brand(bar, railWidth, drawMark, "Ledger");
//   AppBar.Search("##q", ref text, "Search", center, S(480));
//   var x = bar.Max.X - S(Space.Lg);
//   x -= AppBar.GhostWidth(name, avatar: "A"); AppBar.Ghost("##me", new(x, AppBar.ControlTop(bar)), name, avatar: "A");
//   AppBar.End(bar);
public static class AppBar
{
    public static float Height => S(52);

    // The y of a control centred on the bar.
    public static float ControlTop((Vector2 Min, Vector2 Max) bar) => bar.Min.Y + (Height - ControlHeight) * 0.5f;

    // The height of ghost buttons and the status chip on the bar.
    public static float ControlHeight => S(32);

    // Draws the bar's background and bottom line at the cursor; returns its screen rectangle. Rounded top corners
    // match a window drawn with zero padding and a 12 px radius.
    public static (Vector2 Min, Vector2 Max) Begin(float width)
    {
        var min = ImGui.GetCursorScreenPos();
        var max = min + new Vector2(width, Height);
        var dl = ImGui.GetWindowDrawList();
        dl.AddRectFilled(min, max, Nav, S(12), ImDrawFlags.RoundCornersTop);
        dl.AddLine(new Vector2(min.X, max.Y), max, Stroke);
        return (min, max);
    }

    // Moves the cursor under the bar.
    public static void End((Vector2 Min, Vector2 Max) bar) => ImGui.SetCursorScreenPos(new Vector2(bar.Min.X, bar.Max.Y + 1));

    // The brand block: `mark` draws the logo at the given size and returns its width; the name follows in the heading
    // font. `blockWidth` is the rail's width so the brand lines up with it (a closed rail shows the mark only).
    public static void Brand((Vector2 Min, Vector2 Max) bar, float blockWidth, Func<float, float> mark, string name, bool markOnly = false)
    {
        var size = S(20);
        var x = markOnly ? bar.Min.X + (blockWidth - size) * 0.5f : bar.Min.X + S(Space.Xl) - S(4);
        ImGui.SetCursorScreenPos(new Vector2(x, bar.Min.Y + (Height - size) * 0.5f));
        var w = mark(size);
        if (markOnly)
        {
            return;
        }
        using (Fonts.PushHeading())
        {
            var th = ImGui.GetTextLineHeight();
            ImGui.GetWindowDrawList().AddText(new Vector2(x + w + S(Space.Sm), bar.Min.Y + (Height - th) * 0.5f), Fade(Fg), name);
        }
    }

    // The large search field: 36 px, no border, a soft fill, the magnifier inside, and an accent ring while typing.
    // Returns true when the text changed.
    public static bool Search(string id, ref string text, string hint, Vector2 pos, float width)
    {
        var h = S(36);
        ImGui.SetCursorScreenPos(pos);
        var dl = ImGui.GetWindowDrawList();
        var iconPad = S(36);
        bool changed, active;
        using (ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(iconPad, (h - ImGui.GetTextLineHeight()) * 0.5f)))
        using (ImRaii.PushStyle(ImGuiStyleVar.FrameRounding, S(10)))
        using (ImRaii.PushStyle(ImGuiStyleVar.FrameBorderSize, 0f))
        using (ImRaii.PushColor(ImGuiCol.FrameBg, HoverFill))
        using (ImRaii.PushColor(ImGuiCol.FrameBgHovered, WithAlpha(0xFFFFFFFF, 0.07f)))
        using (ImRaii.PushColor(ImGuiCol.FrameBgActive, WithAlpha(0xFFFFFFFF, 0.07f)))
        using (ImRaii.PushColor(ImGuiCol.TextDisabled, Muted))
        {
            ImGui.SetNextItemWidth(width);
            changed = ImGui.InputTextWithHint(id, hint, ref text, 200);
            active = ImGui.IsItemActive();
        }
        if (active || text.Length > 0)
        {
            dl.AddRect(pos, pos + new Vector2(width, h), Fade(WithAlpha(AccentText, active ? 0.6f : 0.3f)), S(10), ImDrawFlags.None, 1f);
        }
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            var glyph = FontAwesomeIcon.Search.ToIconString();
            var gs = ImGui.CalcTextSize(glyph);
            dl.AddText(new Vector2(pos.X + S(14), pos.Y + (h - gs.Y) * 0.5f), Fade(active ? AccentText : Muted), glyph);
        }
        return changed;
    }

    // ---------- ghost buttons (no fill until hovered) ----------

    // Width of a Ghost button with these parts.
    public static float GhostWidth(string label, bool dot = false, string? avatar = null, bool chevron = false, bool mono = false)
    {
        float tw;
        using (mono ? Fonts.PushMono() : Fonts.PushBody())
        {
            tw = ImGui.CalcTextSize(label).X;
        }
        var w = S(Space.Sm) * 2 + tw;
        if (dot)
        {
            w += S(10) + S(Space.Sm);
        }
        if (avatar is not null)
        {
            w += S(26) + S(Space.Sm);
        }
        if (chevron)
        {
            w += S(10) + S(Space.Sm);
        }
        return w;
    }

    // A quiet button for the bar: an optional colored dot (gil, status), an optional round avatar with one letter, the
    // label (mono for figures), an optional chevron. Returns true when clicked.
    public static bool Ghost(string id, Vector2 pos, string label, uint dot = 0, string? avatar = null, bool chevron = false, bool mono = false)
    {
        var w = GhostWidth(label, dot != 0, avatar, chevron, mono);
        var h = ControlHeight;
        ImGui.SetCursorScreenPos(pos);
        var clicked = ImGui.InvisibleButton(id, new Vector2(w, h));
        var hovered = ImGui.IsItemHovered();
        var dl = ImGui.GetWindowDrawList();
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            dl.AddRectFilled(pos, pos + new Vector2(w, h), Fade(HoverFill), S(8));
        }
        var x = pos.X + S(Space.Sm);
        var cy = pos.Y + h * 0.5f;
        if (dot != 0)
        {
            dl.AddCircleFilled(new Vector2(x + S(5), cy), S(5), Fade(dot));
            x += S(10) + S(Space.Sm);
        }
        if (avatar is not null)
        {
            var r = S(13);
            dl.AddCircleFilled(new Vector2(x + r, cy), r, Fade(FrameActive));
            using (Fonts.PushSmallStrong())
            {
                var ts = ImGui.CalcTextSize(avatar);
                dl.AddText(new Vector2(x + r - ts.X * 0.5f, cy - ts.Y * 0.5f), Fade(Fg), avatar);
            }
            x += S(26) + S(Space.Sm);
        }
        using (mono ? Fonts.PushMono() : Fonts.PushBody())
        {
            var ts = ImGui.CalcTextSize(label);
            dl.AddText(new Vector2(x, cy - ts.Y * 0.5f), Fade(Fg), label);
            x += ts.X + S(Space.Sm);
        }
        if (chevron)
        {
            using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
            {
                var glyph = FontAwesomeIcon.ChevronDown.ToIconString();
                var scale = 0.65f;
                var gs = ImGui.CalcTextSize(glyph) * scale;
                dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * scale, new Vector2(x, cy - gs.Y * 0.5f), Fade(Muted), glyph);
            }
        }
        return clicked;
    }

    // ---------- status chip ----------

    public static float StatusWidth(string label, string? action = null)
    {
        float w;
        using (Fonts.PushSmall())
        {
            w = S(Space.Md) + S(7) + S(Space.Sm) + ImGui.CalcTextSize(label).X + S(Space.Md);
        }
        if (action is not null)
        {
            using (Fonts.PushSmallStrong())
            {
                w += ImGui.CalcTextSize(action).X + S(Space.Md);
            }
        }
        return w;
    }

    // What Ledger-like tools are doing: a dot in the tone, a short label ("Ready", "Selling 3 of 8"), and an optional
    // trailing action ("Stop" in the danger color, "Close all" in another tone). Busy (any action given) tints the chip with the tone.
    // `pulse` lets the dot breathe (an expanding ring) while the tool is reading live: the one looping motion.
    public static StatusClick Status(string id, Vector2 pos, Tone tone, string label, string? action = null, Tone actionTone = Tone.Danger, bool pulse = false)
    {
        var w = StatusWidth(label, action);
        var h = ControlHeight;
        var dl = ImGui.GetWindowDrawList();
        var busy = action is not null;
        if (busy)
        {
            dl.AddRectFilled(pos, pos + new Vector2(w, h), Fade(ToneFill(tone, 0.10f)), S(8));
        }
        float actionW = 0;
        if (action is not null)
        {
            using (Fonts.PushSmallStrong())
            {
                actionW = ImGui.CalcTextSize(action).X + S(Space.Md);
            }
        }
        ImGui.SetCursorScreenPos(pos);
        var body = ImGui.InvisibleButton(id, new Vector2(w - actionW, h));
        var bodyHovered = ImGui.IsItemHovered();
        if (bodyHovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            if (!busy)
            {
                dl.AddRectFilled(pos, pos + new Vector2(w, h), Fade(HoverFill), S(8));
            }
        }
        var cy = pos.Y + h * 0.5f;
        var x = pos.X + S(Space.Md);
        if (pulse && Motion.Pulse() is var t and > 0f)
        {
            dl.AddCircleFilled(new Vector2(x + S(3.5f), cy), S(3.5f) + S(6) * t, Fade(WithAlpha(ToneColor(tone), 0.45f * (1 - t))));
        }
        dl.AddCircleFilled(new Vector2(x + S(3.5f), cy), S(3.5f), Fade(ToneColor(tone)));
        x += S(7) + S(Space.Sm);
        using (Fonts.PushSmall())
        {
            var ts = ImGui.CalcTextSize(label);
            dl.AddText(new Vector2(x, cy - ts.Y * 0.5f), Fade(busy ? Fg : Muted), label);
        }
        var clickedAction = false;
        if (action is not null)
        {
            var ap = new Vector2(pos.X + w - actionW, pos.Y);
            ImGui.SetCursorScreenPos(ap);
            clickedAction = ImGui.InvisibleButton(id + "-action", new Vector2(actionW, h));
            var hovered = ImGui.IsItemHovered();
            if (hovered)
            {
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                dl.AddRectFilled(ap, ap + new Vector2(actionW, h), Fade(ToneFill(actionTone, 0.16f)), S(8));
            }
            using (Fonts.PushSmallStrong())
            {
                var ts = ImGui.CalcTextSize(action);
                dl.AddText(new Vector2(ap.X + (actionW - ts.X) * 0.5f, cy - ts.Y * 0.5f), Fade(ToneColor(actionTone)), action);
            }
        }
        return clickedAction ? StatusClick.Action : body ? StatusClick.Body : StatusClick.None;
    }
}
