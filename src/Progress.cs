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
