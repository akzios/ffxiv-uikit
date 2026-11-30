using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using static Noetic.Theme;

namespace Noetic;

// Where a step of a running job is.
public enum StepState
{
    Done,
    Current,
    Next,
    Skipped,
    Failed,
}

// Progress for running jobs: a thin bar and a list of steps (done with a check, current with a ring, next as a dot).
public static class Progress
{
    // A 4 px rounded bar, `fraction` 0..1, in `color` (0 = Accent), across `width` (0 = the content width).
    public static void Bar(float fraction, float width = 0f, uint color = 0, float height = 4f)
    {
        var w = width > 0 ? width : ImGui.GetContentRegionAvail().X;
        var h = S(height);
        var p = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(w, h));
        var dl = ImGui.GetWindowDrawList();
        dl.AddRectFilled(p, p + new Vector2(w, h), Fade(Track), h * 0.5f);
        var f = Math.Clamp(fraction, 0f, 1f);
        if (f > 0)
        {
            dl.AddRectFilled(p, p + new Vector2(MathF.Max(h, w * f), h), Fade(color == 0 ? Accent : color), h * 0.5f);
        }
    }

    // A 6 px bar for "how far did this get": `fraction` 0..1 in `color` (0 = Accent) with an optional white tick at
    // `mark` (a best or a target, 0..1), and a line of small labels under it: `left` and `right` at the ends in Muted,
    // `at` in Fg under the end of the fill (kept clear of the end labels). `width` 0 = the content width.
    public static void Reach(float fraction, float width = 0f, uint color = 0, float? mark = null, string? left = null, string? at = null,
        string? right = null)
    {
        var w = width > 0 ? width : ImGui.GetContentRegionAvail().X;
        var h = S(6);
        var tick = S(Space.Xs);
        var p = ImGui.GetCursorScreenPos() + new Vector2(0, tick);
        var dl = ImGui.GetWindowDrawList();
        dl.AddRectFilled(p, p + new Vector2(w, h), Fade(Track), h * 0.5f);
        var f = Math.Clamp(fraction, 0f, 1f);
        if (f > 0)
        {
            dl.AddRectFilled(p, p + new Vector2(MathF.Max(h, w * f), h), Fade(color == 0 ? Accent : color), h * 0.5f);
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

    // One step row: a state mark, the label (Fg for done and current, Muted otherwise) and an optional trailing note.
    public static void Step(StepState state, string label, string? trailing = null)
    {
        var w = ImGui.GetContentRegionAvail().X;
        var h = S(26);
        var p = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(w, h));
        var dl = ImGui.GetWindowDrawList();
        var cy = p.Y + h * 0.5f;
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
        var color = state is StepState.Done or StepState.Current ? Fg : Muted;
        dl.AddText(new Vector2(x, cy - ImGui.GetTextLineHeight() * 0.5f), Fade(color), Ui.Fit(label, w - (x - p.X) - trailW - S(Space.Sm)));
    }
}
