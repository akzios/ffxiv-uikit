using System.Numerics;
using Dalamud.Bindings.ImGui;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

// The foot of a detail panel: optionally up to two secondary actions as plain buttons in one row, then what the one
// action needs (a dot in its tone and one short line, e.g. "Needs: you at a summoning bell"), then the panel's single
// primary button, full width. Pinned to the bottom of the current child
// window; content above should stop at ActionFooter.Top().
// What the run strip's controls did.
public enum RunClick
{
    None,
    Stop,
    RunNext,    // queue the panel's own action
    RemoveNext, // drop the first queued action
}

public static class ActionFooter
{
    public static float Height(bool needs)
    {
        float small;
        using (Fonts.PushSmall())
        {
            small = ImGui.GetTextLineHeight();
        }
        return Ui.ControlHeight + (needs ? small + S(Space.Sm) : 0);
    }

    // The y (window-relative) where the footer starts, for laying out the content above it.
    public static float Top(bool needs) => ImGui.GetWindowHeight() - ImGui.GetStyle().WindowPadding.Y - Height(needs);

    // Draws the footer. `enabled` false greys the button and shows `why` on hover. `plain`: the button is a plain one,
    // for an action that only opens a question (a destructive one is asked in Danger there). Returns true when clicked.
    public static bool Draw(string id, string label, bool enabled = true, string? needs = null, Tone needsTone = Tone.Warn, string? why = null,
        bool plain = false)
    {
        var hasNeeds = needs is { Length: > 0 };
        var top = Top(hasNeeds);
        if (ImGui.GetCursorPosY() < top)
        {
            ImGui.SetCursorPosY(top);
        }
        var w = ImGui.GetContentRegionAvail().X;
        if (hasNeeds)
        {
            var p = ImGui.GetCursorScreenPos();
            using (Fonts.PushSmall())
            {
                var lh = ImGui.GetTextLineHeight();
                var dl = ImGui.GetWindowDrawList();
                dl.AddCircleFilled(new Vector2(p.X + S(3.5f), p.Y + lh * 0.5f), S(3.5f), Fade(ToneColor(needsTone)));
                dl.AddText(new Vector2(p.X + S(14), p.Y), Fade(Muted), Ui.Fit(needs!, w - S(14)));
                ImGui.Dummy(new Vector2(w, lh + S(Space.Sm)));
            }
        }
        bool clicked;
        using (ImRaii_Disabled(!enabled))
        {
            clicked = Ui.Button(label + id, primary: !plain, width: w);
        }
        if (!enabled && why is { Length: > 0 } && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
        {
            using (Fonts.PushBody())
            {
                ImGui.SetTooltip(why);
            }
        }
        return clicked && enabled;
    }

    // Height and top with `secondary` plain buttons (at most two) in one row above the needs line and the primary.
    public static float Height(bool needs, int secondary) => Height(needs) + (secondary > 0 ? Ui.ControlHeight + S(Space.Sm) : 0);

    public static float Top(bool needs, int secondary) => ImGui.GetWindowHeight() - ImGui.GetStyle().WindowPadding.Y - Height(needs, secondary);

    // The footer with up to two secondary actions as plain buttons, sharing one row above the primary (a panel's other
    // actions: "Stop watching", "Snooze 7 days"). Returns 0 when the primary was clicked, 1 or 2 for a secondary button,
    // -1 when nothing was.
    public static int Draw(string id, string label, System.Collections.Generic.IReadOnlyList<string> secondary, bool enabled = true,
        string? needs = null, Tone needsTone = Tone.Warn, string? why = null, bool plain = false)
    {
        var n = System.Math.Min(secondary.Count, 2);
        var hasNeeds = needs is { Length: > 0 };
        var result = -1;
        if (n > 0)
        {
            var top = Top(hasNeeds, n);
            if (ImGui.GetCursorPosY() < top)
            {
                ImGui.SetCursorPosY(top);
            }
            var gap = S(Space.Sm);
            var bw = (ImGui.GetContentRegionAvail().X - gap * (n - 1)) / n;
            for (var i = 0; i < n; i++)
            {
                if (i > 0)
                {
                    ImGui.SameLine(0, gap);
                }
                if (Ui.Button(secondary[i] + id + "-" + i, width: bw))
                {
                    result = i + 1;
                }
            }
            ImGui.Dummy(new Vector2(0, S(Space.Sm) - ImGui.GetStyle().ItemSpacing.Y));
        }
        return Draw(id, label, enabled, needs, needsTone, why, plain) ? 0 : result;
    }

    // ---------- while a job runs ----------

    // Height of the run strip: name line, step line, bar, Stop.
    public static float RunningHeight => RunningHeightWith(false);

    // With the "Next: ..." line (something waits in the queue).
    public static float RunningHeightWith(bool next)
    {
        float small;
        using (Fonts.PushSmall())
        {
            small = ImGui.GetTextLineHeight();
        }
        using (Fonts.PushStrong())
        {
            return ImGui.GetTextLineHeight() + S(Space.Xs) + small + S(Space.Sm) + S(4) + S(Space.Sm) + Ui.ControlHeight
                   + (next ? small + S(Space.Sm) : 0f);
        }
    }

    public static float RunningTop() => RunningTop(false);

    public static float RunningTop(bool next) => ImGui.GetWindowHeight() - ImGui.GetStyle().WindowPadding.Y - RunningHeightWith(next);

    // The footer while a job runs, in place of its buttons (the same on every panel): a tone dot, the job's name and
    // "3 of 5" on one line, the current step under it (warning-tinted when it waits for the player), a thin bar, then
    // Stop (danger), full width. Pinned to the bottom like Draw, or drawn where the cursor is with `pin` false (above a
    // run's item list). `steps` 0: no count and no bar fill. Returns true when Stop is clicked.
    public static bool Running(string id, string name, int step, int steps, string? stepText, bool yourTurn = false, bool pin = true)
        => Running(id, name, step, steps, stepText, yourTurn, null, null, pin) == RunClick.Stop;

    // The run strip with a queue: `next` ("Next: Equip #3 · then 1 more") shows on its own line with an x to drop it,
    // and `runNext` ("Run next: Equip this set") adds a plain button beside Stop that queues the panel's own action.
    public static RunClick Running(string id, string name, int step, int steps, string? stepText, bool yourTurn, string? next, string? runNext, bool pin = true)
    {
        var top = RunningTop(next is { Length: > 0 });
        if (pin && ImGui.GetCursorPosY() < top)
        {
            ImGui.SetCursorPosY(top);
        }
        var w = ImGui.GetContentRegionAvail().X;
        var p = ImGui.GetCursorScreenPos();
        var dl = ImGui.GetWindowDrawList();
        var tone = yourTurn ? Warn : Accent;
        var count = steps > 0 ? $"{System.Math.Clamp(step, 1, steps)} of {steps}" : "";
        float nameH;
        using (Fonts.PushStrong())
        {
            nameH = ImGui.GetTextLineHeight();
            float countW;
            using (Fonts.PushMono())
            {
                countW = count.Length == 0 ? 0f : ImGui.CalcTextSize(count).X;
                if (count.Length > 0)
                {
                    dl.AddText(new Vector2(p.X + w - countW, p.Y + (nameH - ImGui.GetTextLineHeight()) * 0.5f), Fade(Muted), count);
                }
            }
            dl.AddCircleFilled(new Vector2(p.X + S(4), p.Y + nameH * 0.5f), S(4), Fade(tone));
            dl.AddText(new Vector2(p.X + S(14), p.Y), Fade(Fg), Ui.Fit(name, w - S(14) - countW - S(Space.Sm)));
        }
        var y = p.Y + nameH + S(Space.Xs);
        float smallH;
        using (Fonts.PushSmall())
        {
            smallH = ImGui.GetTextLineHeight();
            dl.AddText(new Vector2(p.X, y), Fade(yourTurn ? Warn : Muted), Ui.Fit(stepText ?? "", w));
        }
        y += smallH + S(Space.Sm);
        var fill = steps > 0 ? System.Math.Clamp((step - 1) / (float)steps, 0f, 1f) : 0f;
        dl.AddRectFilled(new Vector2(p.X, y), new Vector2(p.X + w, y + S(4)), Fade(Inset), S(2));
        if (fill > 0)
        {
            dl.AddRectFilled(new Vector2(p.X, y), new Vector2(p.X + w * fill, y + S(4)), Fade(tone), S(2));
        }
        y += S(4) + S(Space.Sm);
        var click = RunClick.None;
        if (next is { Length: > 0 })
        {
            using (Fonts.PushSmall())
            {
                var xW = ImGui.CalcTextSize("×").X;
                dl.AddText(new Vector2(p.X, y), Fade(Muted), Ui.Fit(next, w - xW - S(Space.Sm)));
                ImGui.SetCursorScreenPos(new Vector2(p.X + w - xW, y));
                if (Ui.TextButton(id + "-drop", "×"))
                {
                    click = RunClick.RemoveNext;
                }
                if (ImGui.IsItemHovered())
                {
                    ImGui.SetTooltip("Remove it from the queue");
                }
                y += ImGui.GetTextLineHeight() + S(Space.Sm);
            }
        }
        ImGui.SetCursorScreenPos(new Vector2(p.X, y));
        if (runNext is { Length: > 0 })
        {
            var half = (w - S(Space.Sm)) / 2;
            if (Ui.Button(Ui.Fit(runNext, half - S(28)) + id + "-next", width: half))
            {
                click = RunClick.RunNext;
            }
            ImGui.SameLine(0, S(Space.Sm));
            if (Ui.DangerButton("Stop" + id, half))
            {
                click = RunClick.Stop;
            }
            return click;
        }
        return Ui.DangerButton("Stop" + id, w) ? RunClick.Stop : click;
    }

    private static System.IDisposable ImRaii_Disabled(bool disabled) => Dalamud.Interface.Utility.Raii.ImRaii.Disabled(disabled);
}
