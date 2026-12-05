using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

// The one container: a Frame-colored, rounded (10 px), borderless child window with the standard inner padding
// (16 horizontal, 14 vertical) and an optional title row.
//
//   using (var card = Card.Begin("##history", new Vector2(w, h)))
//   {
//       if (card)
//       {
//           if (Card.Header("Net worth history", "since 1 May", Ui.SegmentedWidth(opts)))
//           {
//               Ui.Segmented("##range", ref range, opts);
//               Card.HeaderEnd();
//           }
//           ...content...
//       }
//   }
public static class Card
{
    public const float Radius = 10f;
    public const float LiftOffset = 2f; // how far a lift card rises on hover (unscaled px)

    private static float _rowX;
    private static float _rowTop;
    private static float _rowH;

    private static int _frame = -1;
    private static int _index;

    // Opens a card of `size` (0 on an axis = fill the available space). Always dispose the result, visible or not.
    // The card fades in and its content rises into place when it comes into view (Motion.Appear; the cards drawn in
    // one frame follow each other by Motion.StaggerCards), and its top edge is lit with the accent. `glow` adds a soft
    // accent glow from the top-left corner and a faint green one from the bottom-right (Glow): for the one hero card of a
    // page. Every card has a faint edge (Theme.CardBorder). `lift` raises the card on hover
    // (LiftOffset px, an accent edge and a drop shadow): for a card that opens something when clicked.
    public static Scope Begin(string id, Vector2 size, bool scroll = false, bool glow = false, bool lift = false)
    {
        var frame = ImGui.GetFrameCount();
        if (frame != _frame)
        {
            _frame = frame;
            _index = 0;
        }
        var appear = Motion.Appear(id + "##enter", MathF.Min(_index++, 5) * Motion.StaggerCards);
        ImGui.PushStyleVar(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * (0.001f + 0.999f * appear));
        var dy = 0f;
        if (lift)
        {
            // the card's own box, drawn behind the child on the parent's draw list so it can rise above its slot
            var pos = ImGui.GetCursorScreenPos();
            var avail = ImGui.GetContentRegionAvail();
            var box = new Vector2(size.X > 0 ? size.X : avail.X, size.Y > 0 ? size.Y : avail.Y);
            var hovered = ImGui.IsWindowHovered(ImGuiHoveredFlags.ChildWindows) && ImGui.IsMouseHoveringRect(pos, pos + box);
            var t = Motion.Follow(id + "##lift", hovered ? 1f : 0f);
            dy = S(LiftOffset) * t;
            var pdl = ImGui.GetWindowDrawList();
            var min = pos - new Vector2(0, dy);
            var max = min + box;
            if (t > 0.01f)
            {
                Gradient.Shadow(pdl, min, max, S(Radius), Fade(Rgb(0x000000, 0.35f * t)), S(16), new Vector2(0, S(8) * t));
            }
            pdl.AddRectFilled(min, max, Fade(Frame), S(Radius));
            if (glow)
            {
                Glow(pdl, min, max);
            }
            pdl.AddRect(min, max, Fade(Mix(CardBorder, WithAlpha(AccentText, 0.28f), t)), S(Radius));
            Gradient.EdgeLine(pdl, min.X + S(Radius), max.X - S(Radius), min.Y, Fade(WithAlpha(AccentText, 0.35f)));
        }
        ImGui.PushStyleColor(ImGuiCol.ChildBg, lift ? 0u : Frame);
        ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, S(Radius));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(S(Space.CardX), S(Space.CardY)));
        var flags = ImGuiWindowFlags.AlwaysUseWindowPadding | (scroll ? ImGuiWindowFlags.None : ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
        var visible = ImGui.BeginChild(id, size, false, flags);
        ImGui.PopStyleVar(2);
        ImGui.PopStyleColor();
        if (visible && lift)
        {
            // content rises with the box (the top padding leaves room above it)
            ImGui.SetCursorPosY(ImGui.GetCursorPosY() - dy + (1f - appear) * S(Motion.EnterOffset));
        }
        else if (visible)
        {
            var dl = ImGui.GetWindowDrawList();
            var min = ImGui.GetWindowPos();
            var max = min + ImGui.GetWindowSize();
            // the card's own box: the child's clip stops short of its sides (half its padding), which would cut the
            // glow in a hard line and hide the edge's sides
            dl.PushClipRect(min, max, false);
            if (glow)
            {
                Glow(dl, min, max);
            }
            dl.AddRect(min, max, Fade(CardBorder), S(Radius));
            Gradient.EdgeLine(dl, min.X + S(Radius), max.X - S(Radius), min.Y, Fade(WithAlpha(AccentText, 0.35f)));
            dl.PopClipRect();
            if (appear < 1f)
            {
                ImGui.SetCursorPosY(ImGui.GetCursorPosY() + (1f - appear) * S(Motion.EnterOffset));
            }
        }
        return new Scope(visible, true);
    }

    // The hero card's glow: the accent from the top-left corner (gone by 55% of 120% x 90% of the card) and a faint
    // safe green from the bottom-right (gone by 60% of 80% x 60%), both inside the rounded corners.
    public static void Glow(ImDrawListPtr dl, Vector2 min, Vector2 max)
    {
        var size = max - min;
        var accent = Fade(WithAlpha(Accent, 0.22f));
        var safe = Fade(WithAlpha(Safe, 0.07f));
        Gradient.CornerRadial(dl, min, max, Gradient.Corner.TopLeft, size * new Vector2(1.2f, 0.9f),
            [new(0f, accent), new(0.55f, WithAlpha(accent, 0f))], S(Radius));
        Gradient.CornerRadial(dl, min, max, Gradient.Corner.BottomRight, size * new Vector2(0.8f, 0.6f),
            [new(0f, safe), new(0.6f, WithAlpha(safe, 0f))], S(Radius));
    }

    // The title row: the title in the Heading font and an optional muted caption on its baseline. With an action
    // (actionWidth > 0) it returns true with the cursor at the right end of the row, vertically centred for a control
    // of `actionHeight` (0 = Ui.ControlHeight): draw the action, then call HeaderEnd. Without one it ends the row itself.
    // Content starts 12 px below the row.
    public static bool Header(string title, string? caption = null, float actionWidth = 0f, float actionHeight = 0f)
    {
        var start = ImGui.GetCursorPos();
        float titleH, titleAscent;
        using (Fonts.PushHeading())
        {
            titleH = ImGui.GetTextLineHeight();
            titleAscent = Ui.Ascent();
        }
        var hasAction = actionWidth > 0f;
        var actionH = hasAction ? (actionHeight > 0f ? actionHeight : Ui.ControlHeight) : 0f;
        _rowX = start.X;
        _rowTop = start.Y;
        _rowH = MathF.Max(titleH, actionH);

        var titleY = start.Y + (_rowH - titleH) * 0.5f;
        ImGui.SetCursorPos(new Vector2(start.X, titleY));
        using (Fonts.PushHeading())
        {
            Ui.Text(title, Fg);
        }
        if (caption is { Length: > 0 })
        {
            ImGui.SameLine(0, S(Space.Sm));
            using (Fonts.PushSmall())
            {
                ImGui.SetCursorPosY(titleY + titleAscent - Ui.Ascent());
                var maxW = ImGui.GetContentRegionAvail().X - (hasAction ? actionWidth + S(Space.Md) : 0f);
                Ui.Text(Ui.Fit(caption, MathF.Max(0f, maxW)), Muted);
            }
        }
        if (!hasAction)
        {
            HeaderEnd();
            return false;
        }
        ImGui.SetCursorPos(new Vector2(ImGui.GetContentRegionMax().X - actionWidth, start.Y + (_rowH - actionH) * 0.5f));
        return true;
    }

    // Ends a title row that had an action: content continues 12 px below the row.
    public static void HeaderEnd()
    {
        ImGui.SetCursorPos(new Vector2(_rowX, _rowTop));
        ImGui.Dummy(new Vector2(0, _rowH + S(Space.Md) - ImGui.GetStyle().ItemSpacing.Y));
    }

    public readonly struct Scope(bool visible, bool popAlpha = false) : IDisposable
    {
        public bool Visible { get; } = visible;

        public static implicit operator bool(Scope s) => s.Visible;

        public void Dispose()
        {
            ImGui.EndChild();
            if (popAlpha)
            {
                ImGui.PopStyleVar();
            }
        }
    }
}

// One supporting line under a stat card's value. Color is Muted or Faint for context; a semantic color only for state.
public readonly record struct StatLine(string Text, uint Color, string? Tooltip = null);

// A stat card: small uppercase label, one large mono value (with an optional unit), an optional thin progress bar and
// a few supporting lines. Drawn with the draw list in one fixed size, so a row of cards lines up; use Height() to size
// a row for its tallest card. Lines that do not fit the width are shortened; tooltips carry the details.
// `gil: true` puts the gil coin after the value, sized to it, in place of a unit (format the value with Gil.Format or
// Gil.Compact and color it with Gil.Color).
public static class StatCard
{
    // Height that fits `lines` supporting lines and, optionally, the progress bar.
    public static float Height(int lines, bool progress = false)
    {
        float label, value, line;
        using (Fonts.PushSmallStrong())
        {
            label = ImGui.GetTextLineHeight();
        }
        using (Fonts.PushMonoLarge())
        {
            value = ImGui.GetTextLineHeight();
        }
        using (Fonts.PushSmall())
        {
            line = ImGui.GetTextLineHeight();
        }
        var h = 2 * S(Space.CardY) + label + S(Space.Sm) + value;
        if (progress)
        {
            h += S(Space.Sm) + S(Space.Xs);
        }
        if (lines > 0)
        {
            h += S(Space.Sm) + lines * line + (lines - 1) * S(Space.Xs);
        }
        return MathF.Ceiling(h);
    }

    public static void Draw(string id, Vector2 size, string label, string value, string? unit = null, uint valueColor = 0,
        ReadOnlySpan<StatLine> lines = default, float? progress = null, uint progressColor = 0, string? tooltip = null, bool gil = false)
    {
        var dl = ImGui.GetWindowDrawList();
        var p = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton(id, size);
        var hovered = ImGui.IsItemHovered();
        dl.AddRectFilled(p, p + size, Fade(Frame), S(Card.Radius));
        var pad = new Vector2(S(Space.CardX), S(Space.CardY));
        var innerW = size.X - pad.X * 2;
        dl.PushClipRect(p, p + size, true);

        var x = p.X + pad.X;
        var y = p.Y + pad.Y;
        using (Fonts.PushSmallStrong())
        {
            dl.AddText(new Vector2(x, y), Fade(Muted), Ui.Fit(label.ToUpperInvariant(), innerW));
            y += ImGui.GetTextLineHeight() + S(Space.Sm);
        }

        // the value: large mono; a value too wide for the card falls back to the regular mono size
        float unitW = 0f;
        if (gil)
        {
            unit = null;
            using (Fonts.PushMonoLarge())
            {
                unitW = Gil.UnitWidth;
            }
        }
        else if (unit is not null)
        {
            using (Fonts.PushSmall())
            {
                unitW = ImGui.CalcTextSize(unit).X + S(Space.Sm);
            }
        }
        float valueH;
        using (Fonts.PushMonoLarge())
        {
            valueH = ImGui.GetTextLineHeight();
        }
        var color = Fade(valueColor == 0 ? Fg : valueColor);
        using (FitsLarge(value, innerW - unitW) ? Fonts.PushMonoLarge() : Fonts.PushMono())
        {
            var vs = ImGui.CalcTextSize(value);
            var top = y + (valueH - vs.Y); // bottom-aligned in the large line, so cards in a row share a baseline
            var baseline = top + Ui.Ascent();
            dl.AddText(new Vector2(x, top), color, value);
            if (gil)
            {
                Gil.DrawUnitAt(dl, new Vector2(x + vs.X, top));
            }
            else if (unit is not null)
            {
                using (Fonts.PushSmall())
                {
                    dl.AddText(new Vector2(x + vs.X + S(Space.Sm), baseline - Ui.Ascent()), Fade(Muted), unit);
                }
            }
        }
        y += valueH;

        if (progress is { } fraction)
        {
            y += S(Space.Sm);
            Charts.DrawMeter(dl, new Vector2(x, y), innerW, Math.Clamp(fraction, 0f, 1f), progressColor == 0 ? Accent : progressColor, 0f, 0u);
            y += S(Space.Xs);
        }

        string? lineTip = null;
        if (!lines.IsEmpty)
        {
            y += S(Space.Sm);
            using (Fonts.PushSmall())
            {
                var lh = ImGui.GetTextLineHeight();
                foreach (var line in lines)
                {
                    var at = new Vector2(x, y);
                    dl.AddText(at, Fade(line.Color), Ui.Fit(line.Text, innerW));
                    if (hovered && line.Tooltip is { } tip && ImGui.IsMouseHoveringRect(at, at + new Vector2(innerW, lh)))
                    {
                        lineTip = tip;
                    }
                    y += lh + S(Space.Xs);
                }
            }
        }
        dl.PopClipRect();

        if (hovered && (lineTip ?? tooltip) is { Length: > 0 } text)
        {
            using var font = Fonts.PushBody();
            using var tt = ImRaii.Tooltip();
            using var wrap = ImRaii.TextWrapPos(S(360));
            ImGui.TextUnformatted(text);
        }
    }

    // A compact stat tile for inside a card or panel: a FrameHover box (8 px radius) with the small uppercase label,
    // the value in the regular mono size (`valueColor`, 0 = Fg) with an optional small unit after it, then either a
    // thin progress bar (`progress`, 0..1, in `progressColor`, 0 = Accent) or a small muted note. Not interactive.
    // `gil: true` puts the gil coin after the value in place of a unit.
    public static void DrawCompact(Vector2 size, string label, string value, string? unit = null, float? progress = null,
        uint progressColor = 0, string? note = null, uint valueColor = 0, bool gil = false)
    {
        var p = ImGui.GetCursorScreenPos();
        ImGui.Dummy(size);
        var dl = ImGui.GetWindowDrawList();
        dl.AddRectFilled(p, p + size, Fade(FrameHover), S(8));
        var x = p.X + S(Space.Md);
        var y = p.Y + S(Space.Sm);
        using (Fonts.PushSmallStrong())
        {
            dl.AddText(new Vector2(x, y), Fade(Muted), label.ToUpperInvariant());
            y += ImGui.GetTextLineHeight() + S(Space.Xs);
        }
        float vw, vh;
        using (Fonts.PushMono())
        {
            dl.AddText(new Vector2(x, y), Fade(valueColor == 0 ? Fg : valueColor), value);
            vw = ImGui.CalcTextSize(value).X;
            vh = ImGui.GetTextLineHeight();
            if (gil)
            {
                Gil.DrawUnitAt(dl, new Vector2(x + vw, y));
            }
        }
        if (unit is not null && !gil)
        {
            using (Fonts.PushSmall())
            {
                dl.AddText(new Vector2(x + vw + S(Space.Xs), y + vh - ImGui.GetTextLineHeight()), Fade(Muted), unit);
            }
        }
        y += vh + S(Space.Xs);
        if (progress is { } f)
        {
            Charts.DrawMeter(dl, new Vector2(x, y + S(2)), size.X - S(Space.Md) * 2, f, progressColor == 0 ? Accent : progressColor, 0f, 0u);
        }
        else if (note is not null)
        {
            using (Fonts.PushSmall())
            {
                dl.AddText(new Vector2(x, y), Fade(Muted), note);
            }
        }
    }

    // A small sunken stat tile for a row of them (a build's five stats): the label in small caps at the top and the
    // number in Mono at the foot, both centred, on an Inset fill. Returns true while hovered.
    public static bool DrawStat(Vector2 size, string label, string value, uint valueColor = 0)
    {
        var p = ImGui.GetCursorScreenPos();
        ImGui.Dummy(size);
        var hovered = ImGui.IsItemHovered();
        var dl = ImGui.GetWindowDrawList();
        dl.AddRectFilled(p, p + size, Fade(Inset), S(8));
        using (Fonts.PushSmall())
        {
            var text = Ui.Fit(label.ToUpperInvariant(), size.X - S(4));
            var lw = ImGui.CalcTextSize(text).X;
            dl.AddText(new Vector2(p.X + (size.X - lw) * 0.5f, p.Y + S(6)), Fade(Muted), text);
        }
        using (Fonts.PushMono())
        {
            var vw = ImGui.CalcTextSize(value).X;
            dl.AddText(new Vector2(p.X + (size.X - vw) * 0.5f, p.Y + size.Y - ImGui.GetTextLineHeight() - S(6)), Fade(valueColor == 0 ? Fg : valueColor), value);
        }
        return hovered;
    }

    private static bool FitsLarge(string value, float width)
    {
        using (Fonts.PushMonoLarge())
        {
            return ImGui.CalcTextSize(value).X <= width;
        }
    }
}

// A tinted, rounded box around a block of content: notices, disclosures, confirmations. Info, Warn or Danger tone; no
// border. The box sizes itself to its content: content goes on a foreground draw channel and the box is drawn behind
// it once its height is known. Callouts do not nest.
//
//   using (Callout.Begin("Title", Tone.Info, FontAwesomeIcon.InfoCircle))
//   {
//       Callout.Text("Wrapped at the box's inner edge.", Muted);
//   }
public static class Callout
{
    private static float _wrapX; // window-local wrap position of the open callout

    public static Scope Begin(string title, Tone tone, FontAwesomeIcon icon)
    {
        var dl = ImGui.GetWindowDrawList();
        var start = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        var pad = new Vector2(S(Space.CardX), S(Space.CardY));
        dl.ChannelsSplit(2);
        dl.ChannelsSetCurrent(1);
        ImGui.SetCursorScreenPos(start + pad);
        ImGui.BeginGroup();
        _wrapX = ImGui.GetCursorPosX() + width - 2 * pad.X;
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            Ui.Text(icon.ToIconString(), ToneColor(tone));
        }
        ImGui.SameLine(0, S(Space.Sm));
        using (Fonts.PushStrong())
        {
            Text(title, Fg);
        }
        Ui.Gap(Space.Xs);
        return new Scope(start, width, pad.Y, tone);
    }

    public static void Text(string text, uint color)
    {
        using var c = ImRaii.PushColor(ImGuiCol.Text, color);
        using var w = ImRaii.TextWrapPos(_wrapX);
        ImGui.TextUnformatted(text);
    }

    public readonly struct Scope(Vector2 start, float width, float padY, Tone tone) : IDisposable
    {
        public void Dispose()
        {
            ImGui.EndGroup();
            var end = new Vector2(start.X + width, ImGui.GetItemRectMax().Y + padY);
            var dl = ImGui.GetWindowDrawList();
            dl.ChannelsSetCurrent(0);
            dl.AddRectFilled(start, end, Fade(ToneFill(tone, 0.10f)), S(Card.Radius));
            dl.ChannelsMerge();
            // one item covering the whole box, so the next item follows it with the normal spacing
            ImGui.SetCursorScreenPos(start);
            ImGui.Dummy(end - start);
        }
    }
}

// A sunken box that sizes to what is in it: an Inset fill with 10 px corners behind a padded group (figures under a
// panel head, a short note). Draw inside it with the kit's parts; give width-taking rows `Width`, the room inside the
// padding (KeyValue.Begin(well.Width)), since a group does not narrow the available width.
//
//   using (var well = Well.Begin())
//   {
//       KeyValue.Begin(well.Width);
//       KeyValue.Row("Paid", "3 × 1,200", mono: true);
//       KeyValue.End();
//   }
public static class Well
{
    public static Scope Begin(float padX = Space.Md, float padY = Space.Sm)
    {
        var dl = ImGui.GetWindowDrawList();
        var start = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        var pad = new Vector2(S(padX), S(padY));
        dl.ChannelsSplit(2);
        dl.ChannelsSetCurrent(1);
        ImGui.SetCursorScreenPos(start + pad);
        ImGui.BeginGroup();
        return new Scope(start, width, pad, width - 2 * pad.X);
    }

    public readonly struct Scope(Vector2 start, float width, Vector2 pad, float inner) : IDisposable
    {
        // The width inside the padding.
        public float Width => inner;

        public void Dispose()
        {
            ImGui.EndGroup();
            var end = new Vector2(start.X + width, ImGui.GetItemRectMax().Y + pad.Y);
            var dl = ImGui.GetWindowDrawList();
            dl.ChannelsSetCurrent(0);
            dl.AddRectFilled(start, end, Fade(Inset), S(10));
            dl.ChannelsMerge();
            ImGui.SetCursorScreenPos(start);
            ImGui.Dummy(end - start);
        }
    }
}
