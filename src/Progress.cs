using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

// Where a step of a running job is.
public enum StepState
{
    Done,
    Current,
    Next,
    Skipped,
    Failed,
    Unknown, // can't be checked: a dashed ring, never shown as not done
}

// Progress for running jobs: a thin bar and a list of steps (done with a check, current with a ring, next as a dot).
public static class Progress
{
    private static int _frame = -1;
    private static readonly Dictionary<uint, int> Order = [];

    // A bar's fill as drawn: it grows in the first time the bar is shown, then moves from its last value when the value
    // changes (Motion.Fill). `id` names the bar; without one it is keyed by its window and its order there this frame.
    private static float Animated(string? id, float fraction)
    {
        var key = id;
        if (key is null)
        {
            var frame = ImGui.GetFrameCount();
            if (frame != _frame)
            {
                _frame = frame;
                Order.Clear();
            }
            var window = ImGui.GetID("##progress");
            Order.TryGetValue(window, out var n);
            Order[window] = n + 1;
            key = $"##progress{window}:{n}";
        }
        return Motion.Follow(key, fraction, Motion.Fill) * Motion.Appear(key + "##in", 0.1f, Motion.Fill);
    }

    // A 4 px rounded bar, `fraction` 0..1, in `color` (0 = Accent), across `width` (0 = the content width). The fill
    // moves from its last value (`id` keeps it apart from other bars; see Animated).
    public static void Bar(float fraction, float width = 0f, uint color = 0, float height = 4f, string? id = null)
    {
        var w = width > 0 ? width : ImGui.GetContentRegionAvail().X;
        var h = S(height);
        var p = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(w, h));
        var dl = ImGui.GetWindowDrawList();
        dl.AddRectFilled(p, p + new Vector2(w, h), Fade(Track), h * 0.5f);
        var f = Animated(id, Math.Clamp(fraction, 0f, 1f));
        if (f > 0)
        {
            Gradient.Fill(dl, p, p + new Vector2(MathF.Max(h, w * f), h), color == 0 ? Accent : color, h * 0.5f);
        }
    }

    // A 6 px bar for "how far did this get": `fraction` 0..1 in `color` (0 = Accent) with an optional white tick at
    // `mark` (a best or a target, 0..1), and a line of small labels under it: `left` and `right` at the ends in Muted,
    // `at` in Fg under the end of the fill (kept clear of the end labels). `width` 0 = the content width.
    public static void Reach(float fraction, float width = 0f, uint color = 0, float? mark = null, string? left = null, string? at = null,
        string? right = null, string? id = null)
    {
        var w = width > 0 ? width : ImGui.GetContentRegionAvail().X;
        var h = S(6);
        var tick = S(Space.Xs);
        var p = ImGui.GetCursorScreenPos() + new Vector2(0, tick);
        var dl = ImGui.GetWindowDrawList();
        dl.AddRectFilled(p, p + new Vector2(w, h), Fade(Track), h * 0.5f);
        var f = Animated(id, Math.Clamp(fraction, 0f, 1f));
        if (f > 0)
        {
            Gradient.Fill(dl, p, p + new Vector2(MathF.Max(h, w * f), h), color == 0 ? Accent : color, h * 0.5f);
        }
        if (mark is { } m && m > 0)
        {
            var mx = p.X + w * Math.Clamp(m, 0f, 1f);
            dl.AddRectFilled(new Vector2(mx - S(1), p.Y - tick), new Vector2(mx + S(1), p.Y + h + tick), Fade(Fg), S(1));
        }
        ImGui.Dummy(new Vector2(w, h + 2 * tick));
        if (left is null && at is null && right is null)
        {
            return;
        }
        using (Fonts.PushSmall())
        {
            var y = ImGui.GetCursorScreenPos().Y;
            var lw = left is { Length: > 0 } ? ImGui.CalcTextSize(left).X : 0f;
            var rw = right is { Length: > 0 } ? ImGui.CalcTextSize(right).X : 0f;
            if (lw > 0)
            {
                dl.AddText(new Vector2(p.X, y), Fade(Muted), left);
            }
            if (rw > 0)
            {
                dl.AddText(new Vector2(p.X + w - rw, y), Fade(Muted), right);
            }
            if (at is { Length: > 0 })
            {
                var aw = ImGui.CalcTextSize(at).X;
                var lo = p.X + (lw > 0 ? lw + S(Space.Sm) : 0);
                var hi = p.X + w - (rw > 0 ? rw + S(Space.Sm) : 0) - aw;
                var ax = hi > lo ? Math.Clamp(p.X + w * f - aw * 0.5f, lo, hi) : lo;
                dl.AddText(new Vector2(ax, y), Fade(Fg), at);
            }
            ImGui.Dummy(new Vector2(w, ImGui.GetTextLineHeight()));
        }
    }

    // One step of a short vertical path ("what clearing it opens": the story done, the duty you're at, what comes after):
    // a 28 px round mark (done: a green dot with a tick; current: the accent dot with an arrow, breathing; next or
    // later: a ring with a lock; unknown: a dashed ring), a rail down to the next step unless `last`, the title and an
    // optional muted line under it. The mark pops in once per `id`.
    public static void Node(string id, StepState state, string title, string? sub = null, bool last = false)
    {
        var w = ImGui.GetContentRegionAvail().X;
        var d = S(28);
        float titleH, subH = 0;
        using (Fonts.PushBody())
        {
            titleH = ImGui.GetTextLineHeight();
        }
        if (sub is { Length: > 0 })
        {
            using (Fonts.PushSmall())
            {
                subH = ImGui.GetTextLineHeight() + S(2);
            }
        }
        var rowH = MathF.Max(d, S(4) + titleH + subH);
        var h = rowH + (last ? 0 : S(Space.Lg));
        var p = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(w, h));
        var dl = ImGui.GetWindowDrawList();
        var c = new Vector2(p.X + d * 0.5f, p.Y + d * 0.5f);
        if (!last)
        {
            dl.AddRectFilled(new Vector2(c.X - S(1), p.Y + d), new Vector2(c.X + S(1), p.Y + h), Fade(WithAlpha(Fg, 0.08f)));
        }
        var pop = Motion.Appear(id + "##node");
        var r = d * 0.5f * (0.6f + 0.4f * pop);
        uint ink;
        FontAwesomeIcon glyph;
        switch (state)
        {
            case StepState.Done:
                dl.AddCircleFilled(c, r, Fade(Safe));
                ink = Rgb(0x05261b);
                glyph = FontAwesomeIcon.Check;
                break;
            case StepState.Current:
                // a soft ring breathing out from the mark
                var t = Motion.Pulse(2.4f);
                if (t > 0)
                {
                    dl.AddCircle(c, r + S(7) * t, Fade(WithAlpha(Accent, 0.5f * (1 - t))), 0, S(2));
                }
                dl.AddCircleFilled(c, r, Fade(Accent));
                ink = AccentInk;
                glyph = FontAwesomeIcon.ArrowRight;
                break;
            case StepState.Unknown:
                Ui.DrawDashedPill(dl, c - new Vector2(r), c + new Vector2(r), WithAlpha(Fg, 0.3f));
                ink = Muted;
                glyph = FontAwesomeIcon.Question;
                break;
            default:
                dl.AddCircle(c, r - S(0.75f), Fade(WithAlpha(Fg, 0.18f)), 0, S(1.5f));
                ink = Muted;
                glyph = FontAwesomeIcon.Lock;
                break;
        }
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            var g = glyph.ToIconString();
            var scale = 0.7f * pop;
            var gs = ImGui.CalcTextSize(g) * scale;
            dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * scale, c - gs * 0.5f, Fade(ink), g);
        }
        var x = p.X + d + S(Space.Md);
        var ty = p.Y + (sub is { Length: > 0 } ? S(4) : (d - titleH) * 0.5f);
        using (Fonts.PushBody())
        {
            dl.AddText(new Vector2(x, ty), Fade(state is StepState.Next or StepState.Skipped ? Fg2 : Fg), Ui.Fit(title, p.X + w - x));
        }
        if (sub is { Length: > 0 })
        {
            using (Fonts.PushSmall())
            {
                dl.AddText(new Vector2(x, ty + titleH + S(2)), Fade(Muted), Ui.Fit(sub, p.X + w - x));
            }
        }
    }

    // One step row: a state mark, the label (Fg for done and current, Muted otherwise) and an optional trailing note.
    // `note` adds a muted line under the label ("You're Carpenter 24 · read live"); the mark stays on the label's line.
    public static void Step(StepState state, string label, string? trailing = null, string? note = null)
    {
        var w = ImGui.GetContentRegionAvail().X;
        float noteH = 0;
        if (note is { Length: > 0 })
        {
            using (Fonts.PushSmall())
            {
                noteH = ImGui.GetTextLineHeight() + S(1);
            }
        }
        var h = S(26) + noteH;
        var p = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(w, h));
        var dl = ImGui.GetWindowDrawList();
        var cy = p.Y + S(13);
        var mark = new Vector2(p.X + S(7), cy);
        switch (state)
        {
            case StepState.Done:
            case StepState.Skipped:
            case StepState.Failed:
                using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
                {
                    var glyph = (state == StepState.Done ? FontAwesomeIcon.Check : state == StepState.Skipped ? FontAwesomeIcon.Minus : FontAwesomeIcon.Times).ToIconString();
                    var scale = 0.75f;
                    var gs = ImGui.CalcTextSize(glyph) * scale;
                    var c = state == StepState.Done ? Safe : state == StepState.Skipped ? Warn : Danger;
                    dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * scale, mark - gs * 0.5f, Fade(c), glyph);
                }
                break;
            case StepState.Current:
                dl.AddCircle(mark, S(5), Fade(AccentText), 0, S(2));
                break;
            case StepState.Unknown:
                for (var i = 0; i < 8; i += 2)
                {
                    dl.PathArcTo(mark, S(5), MathF.Tau * i / 8f, MathF.Tau * (i + 1) / 8f, 4);
                    dl.PathStroke(Fade(WithAlpha(Fg, 0.4f)), ImDrawFlags.None, S(1.5f));
                }
                break;
            default:
                dl.AddCircleFilled(mark, S(3), Fade(Track));
                break;
        }
        var x = p.X + S(22);
        float trailW = 0;
        if (trailing is { Length: > 0 })
        {
            using (Fonts.PushSmall())
            {
                trailW = ImGui.CalcTextSize(trailing).X;
                dl.AddText(new Vector2(p.X + w - trailW, cy - ImGui.GetTextLineHeight() * 0.5f), Fade(Muted), trailing);
            }
        }
        var color = state is StepState.Done or StepState.Current ? Fg : state == StepState.Unknown ? Fg2 : Muted;
        dl.AddText(new Vector2(x, cy - ImGui.GetTextLineHeight() * 0.5f), Fade(color), Ui.Fit(label, w - (x - p.X) - trailW - S(Space.Sm)));
        if (noteH > 0)
        {
            using (Fonts.PushSmall())
            {
                dl.AddText(new Vector2(x, cy + S(8)), Fade(Muted), Ui.Fit(note!, w - (x - p.X)));
            }
        }
    }
}

// A marker on a Scrubber: where (0..1), its tone, and what it is (shown on hover). `Strong` draws a taller, 3 px mark
// in the tone (a death); otherwise a thin faint tick (a mechanic).
public readonly record struct ScrubMark(float At, Tone Tone, string Label, bool Strong = false);

// A seek bar for playback: a 6 px track filled up to `position` (0..1) in the accent, markers along it, and a knob
// at the position while hovered or dragged. Click or drag anywhere on it to seek. Hovering near a marker shows its
// label. `width` 0 = the content width. Returns true while the position changes.
public static class Scrubber
{
    public static float Height => S(22);

    public static bool Draw(string id, ref float position, IReadOnlyList<ScrubMark>? marks = null, float width = 0f)
    {
        var w = width > 0 ? width : ImGui.GetContentRegionAvail().X;
        var h = Height;
        var p = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton(id, new Vector2(w, h));
        var hovered = ImGui.IsItemHovered();
        var active = ImGui.IsItemActive();
        var changed = false;
        if (active)
        {
            var f = Math.Clamp((ImGui.GetMousePos().X - p.X) / MathF.Max(1, w), 0f, 1f);
            if (MathF.Abs(f - position) > 1e-5f)
            {
                position = f;
                changed = true;
            }
        }
        if (hovered || active)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }

        var dl = ImGui.GetWindowDrawList();
        var th = S(6);
        var ty = p.Y + (h - th) * 0.5f;
        var pos = Math.Clamp(position, 0f, 1f);
        dl.AddRectFilled(new Vector2(p.X, ty), new Vector2(p.X + w, ty + th), Fade(Track), th * 0.5f);
        if (pos > 0)
        {
            Gradient.Fill(dl, new Vector2(p.X, ty), new Vector2(p.X + MathF.Max(th, w * pos), ty + th), Accent, th * 0.5f);
        }

        string? tip = null;
        if (marks is not null)
        {
            var mouseX = ImGui.GetMousePos().X;
            var nearest = S(5);
            foreach (var m in marks)
            {
                var x = p.X + w * Math.Clamp(m.At, 0f, 1f);
                if (m.Strong)
                {
                    dl.AddRectFilled(new Vector2(x - S(1.5f), p.Y + S(3)), new Vector2(x + S(1.5f), p.Y + h - S(3)), Fade(ToneColor(m.Tone)), S(1.5f));
                }
                else
                {
                    dl.AddRectFilled(new Vector2(x - S(1), ty - S(3)), new Vector2(x + S(1), ty + th + S(3)), Fade(WithAlpha(m.Tone == Tone.Neutral ? Fg : ToneColor(m.Tone), 0.45f)), S(1));
                }
                var d = MathF.Abs(mouseX - x);
                if (hovered && !active && d < nearest)
                {
                    nearest = d;
                    tip = m.Label;
                }
            }
        }
        if (hovered || active)
        {
            var kx = p.X + w * pos;
            dl.AddCircleFilled(new Vector2(kx, ty + th * 0.5f), S(7), Fade(Fg));
            dl.AddCircleFilled(new Vector2(kx, ty + th * 0.5f), S(4), Fade(Accent));
        }
        if (tip is { Length: > 0 })
        {
            Ui.Tooltip(tip);
        }
        return changed;
    }
}
