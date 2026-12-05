using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

// The left navigation rail. Open it shows group labels, icons, page names and count badges; collapsed it is icons
// only (the name in a tooltip, a count as a dot on the icon). A round chevron on the rail's right edge switches.
//
//   if (Rail.Begin("##rail", collapsed, height)) { Rail.Group("Items", collapsed); if (Rail.Item(...)) ... } Rail.End();
//   if (Rail.Handle("##rail-handle", railMin, height, collapsed)) collapsed = !collapsed;  // after the page, so it is on top
public static class Rail
{
    public static float Width(bool collapsed) => S(collapsed ? 56 : 208);

    // A child window of the rail's width with its background and right edge line. Always call End after it.
    public static bool Begin(string id, bool collapsed, float height)
    {
        var min = ImGui.GetCursorScreenPos();
        var w = Width(collapsed);
        var dl = ImGui.GetWindowDrawList();
        dl.AddRectFilled(min, min + new Vector2(w, height), Nav, S(12), ImDrawFlags.RoundCornersBottomLeft);
        dl.AddLine(min + new Vector2(w, 0), min + new Vector2(w, height), Stroke);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(S(10), S(PadY)));
        // never scrolls: the rail is laid out to fit (BottomItems pins the last entries to the foot)
        var visible = ImGui.BeginChild(id, new Vector2(w, height), false,
            ImGuiWindowFlags.AlwaysUseWindowPadding | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
        ImGui.PopStyleVar();
        return visible;
    }

    public static void End() => ImGui.EndChild();

    private const float PadY = 14f;

    // Moves the cursor so the next `count` items sit at the foot of the rail (Settings), without making it scroll.
    public static void BottomItems(int count = 1)
    {
        var y = ImGui.GetWindowHeight() - S(PadY) - count * S(34) - (count - 1) * ImGui.GetStyle().ItemSpacing.Y;
        if (ImGui.GetCursorPosY() < y)
        {
            ImGui.SetCursorPosY(y);
        }
    }

    // A group heading (open) or a thin divider (collapsed).
    public static void Group(string label, bool collapsed)
    {
        if (collapsed)
        {
            var p = ImGui.GetCursorScreenPos();
            var w = ImGui.GetContentRegionAvail().X;
            ImGui.Dummy(new Vector2(w, S(14)));
            ImGui.GetWindowDrawList().AddLine(new Vector2(p.X + S(6), p.Y + S(7)), new Vector2(p.X + w - S(6), p.Y + S(7)), Fade(Stroke));
            return;
        }
        ImGui.Dummy(new Vector2(0, S(6)));
        using (Fonts.PushSmallStrong())
        {
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + S(10));
            Ui.Text(label.ToUpperInvariant(), Muted);
        }
        ImGui.Dummy(new Vector2(0, S(2)));
    }

    // One page: 34 px, the icon, the name and an optional count badge on the right. Active: a soft accent fill with
    // the icon in the accent. Collapsed: the icon centred, the name as a tooltip, the badge as a dot. Returns true when
    // clicked.
    // `badgeTip` says what the badge counts ("5 open before their reset"), shown when the row is hovered.
    public static bool Item(string id, FontAwesomeIcon icon, string label, bool active, bool collapsed, string? badge = null, Tone badgeTone = Tone.Accent,
        string? badgeTip = null)
    {
        var w = ImGui.GetContentRegionAvail().X;
        var h = S(34);
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, new Vector2(w, h));
        var hovered = ImGui.IsItemHovered();
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            if (collapsed)
            {
                Ui.Tooltip(badge is null ? label : $"{label} · {badgeTip ?? badge}");
            }
            else if (badge is not null && badgeTip is { Length: > 0 })
            {
                Ui.Tooltip(badgeTip);
            }
        }
        var dl = ImGui.GetWindowDrawList();
        if (active)
        {
            dl.AddRectFilled(p, p + new Vector2(w, h), Fade(AccentSoft), S(8));
        }
        else if (hovered)
        {
            dl.AddRectFilled(p, p + new Vector2(w, h), Fade(HoverFill), S(8));
        }

        var iconColor = active ? AccentText : hovered ? Fg : Muted;
        var glyph = icon.ToIconString();
        Vector2 iconPos;
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            var isz = ImGui.CalcTextSize(glyph);
            iconPos = collapsed
                ? new Vector2(p.X + (w - isz.X) * 0.5f, p.Y + (h - isz.Y) * 0.5f)
                : new Vector2(p.X + S(10), p.Y + (h - isz.Y) * 0.5f);
            dl.AddText(iconPos, Fade(iconColor), glyph);
            if (collapsed && badge is not null)
            {
                dl.AddCircleFilled(new Vector2(iconPos.X + isz.X + S(2), iconPos.Y), S(3.5f), Fade(ToneColor(badgeTone)));
            }
        }
        if (collapsed)
        {
            return clicked;
        }

        var right = p.X + w - S(Space.Sm);
        if (badge is not null)
        {
            using (Fonts.PushSmallStrong())
            {
                var bs = ImGui.CalcTextSize(badge);
                var bw = bs.X + S(14);
                var bh = bs.Y + S(2);
                var bmin = new Vector2(right - bw, p.Y + (h - bh) * 0.5f);
                dl.AddRectFilled(bmin, bmin + new Vector2(bw, bh), Fade(ToneFill(badgeTone)), bh * 0.5f);
                dl.AddText(new Vector2(bmin.X + S(7), bmin.Y + S(1)), Fade(ToneColor(badgeTone)), badge);
                right = bmin.X - S(Space.Sm);
            }
        }
        using (Fonts.PushBody())
        {
            var tsz = ImGui.CalcTextSize(label);
            var x = p.X + S(36);
            dl.AddText(new Vector2(x, p.Y + (h - tsz.Y) * 0.5f), Fade(active ? Fg : hovered ? Fg : Fg2), Ui.Fit(label, right - x));
        }
        return clicked;
    }

    // The round chevron on the rail's right edge (24 px, half over the page), drawn as its own small child window so
    // it sits on top of the rail and the page. Call it after both are drawn. Returns true when clicked.
    public static bool Handle(string id, Vector2 railMin, bool collapsed, float top = 18f)
    {
        var size = S(24);
        var center = new Vector2(railMin.X + Width(collapsed), railMin.Y + S(top) + size * 0.5f);
        var min = center - new Vector2(size * 0.5f, size * 0.5f);
        var back = ImGui.GetCursorScreenPos();
        ImGui.SetCursorScreenPos(min);
        bool clicked;
        using (ImRaii.PushStyle(ImGuiStyleVar.WindowPadding, Vector2.Zero))
        using (var child = ImRaii.Child(id, new Vector2(size, size), false,
                   ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoBackground))
        {
            if (!child)
            {
                ImGui.SetCursorScreenPos(back);
                return false;
            }
            clicked = ImGui.InvisibleButton(id + "-btn", new Vector2(size, size));
            var hovered = ImGui.IsItemHovered();
            if (hovered)
            {
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                Ui.Tooltip(collapsed ? "Expand the menu" : "Collapse the menu");
            }
            var dl = ImGui.GetWindowDrawList();
            var r = size * 0.5f - 1;
            dl.AddCircleFilled(center, r, Fade(hovered ? FrameActive : Frame));
            dl.AddCircle(center, r, Fade(hovered ? WithAlpha(AccentText, 0.6f) : Stroke2), 0, 1f);
            using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
            {
                var glyph = (collapsed ? FontAwesomeIcon.ChevronRight : FontAwesomeIcon.ChevronLeft).ToIconString();
                var scale = 0.6f;
                var gs = ImGui.CalcTextSize(glyph) * scale;
                dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * scale, center - gs * 0.5f, Fade(Fg), glyph);
            }
        }
        ImGui.SetCursorScreenPos(back);
        return clicked;
    }
}
