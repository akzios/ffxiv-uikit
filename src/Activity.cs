using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

// One step of a job, for Activity.Draw.
public readonly record struct ActivityStep(StepState State, string Label, string? Trailing = null);

// A button on a FloatingBar. Style: plain, primary (accent fill) or danger (tinted).
public enum BarButtonStyle
{
    Plain,
    Primary,
    Danger,
}

public readonly record struct BarButton(string Label, BarButtonStyle Style = BarButtonStyle.Plain);

// The activity panel opened from the app bar's status chip while a job runs: its name and elapsed time, a progress
// bar, its steps, then Stop. Under it, the recent results (toast history). Draw it inside a popup.
public static class Activity
{
    public static float Width => S(360);

    // Returns true when Stop is clicked. `steps` may be a window of the job's steps (done, current, a few next).
    public static bool Draw(string title, string? elapsed, float fraction, IReadOnlyList<ActivityStep> steps,
        IReadOnlyList<(Tone Tone, string Title, string? Body, DateTime At)>? recent = null)
    {
        var w = Width;
        ImGui.Dummy(new Vector2(w, 0));
        var p = ImGui.GetCursorScreenPos();
        using (Fonts.PushStrong())
        {
            Ui.Text(Ui.Fit(title, w - S(80)), Fg);
        }
        if (elapsed is { Length: > 0 })
        {
            using (Fonts.PushSmall())
            {
                Ui.DrawTextRight(ImGui.GetWindowDrawList(), p.X + w, p.Y + S(2), elapsed, Muted);
            }
        }
        Ui.Gap(Space.Sm);
        Progress.Bar(fraction, w);
        Ui.Gap(Space.Sm);
        foreach (var s in steps)
        {
            Progress.Step(s.State, s.Label, s.Trailing);
        }
        Ui.Gap(Space.Sm);
        var stop = false;
        var bw = Ui.ButtonWidth("Stop");
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + w - bw);
        if (Ui.DangerButton("Stop##activity-stop"))
        {
            stop = true;
        }
        DrawRecent(recent, w);
        return stop;
    }

    // The recent results alone (nothing running): "Nothing running" and the history.
    public static void DrawIdle(IReadOnlyList<(Tone Tone, string Title, string? Body, DateTime At)>? recent)
    {
        var w = Width;
        ImGui.Dummy(new Vector2(w, 0));
        using (Fonts.PushStrong())
        {
            Ui.Text("Nothing running", Fg);
        }
        using (Fonts.PushSmall())
        {
            Ui.Text("Actions you start show their steps here.", Muted);
        }
        DrawRecent(recent, w);
    }

    private static void DrawRecent(IReadOnlyList<(Tone Tone, string Title, string? Body, DateTime At)>? recent, float w)
    {
        if (recent is not { Count: > 0 })
        {
            return;
        }
        Ui.Divider(Space.Md, width: w);
        using (Fonts.PushSmallStrong())
        {
            Ui.Text("RECENT", Muted);
        }
        Ui.Gap(Space.Xs);
        var shown = 0;
        foreach (var r in recent)
        {
            if (shown++ == 8)
            {
                break;
            }
            var p = ImGui.GetCursorScreenPos();
            var lh = ImGui.GetTextLineHeight();
            var dl = ImGui.GetWindowDrawList();
            dl.AddCircleFilled(new Vector2(p.X + S(4), p.Y + lh * 0.5f), S(3.5f), Fade(ToneColor(r.Tone)));
            var age = Age(r.At);
            float ageW;
            using (Fonts.PushSmall())
            {
                ageW = ImGui.CalcTextSize(age).X;
                Ui.DrawTextRight(dl, p.X + w, p.Y + (lh - ImGui.GetTextLineHeight()) * 0.5f, age, Muted);
            }
            dl.AddText(new Vector2(p.X + S(16), p.Y), Fade(Fg), Ui.Fit(r.Title, w - S(16) - ageW - S(Space.Sm)));
            ImGui.Dummy(new Vector2(w, lh + S(Space.Xs)));
        }
    }

    private static string Age(DateTime at)
    {
        var a = DateTime.UtcNow - at;
        return a.TotalMinutes < 1 ? "just now" : a.TotalHours < 1 ? $"{a.TotalMinutes:0} min" : $"{a.TotalHours:0} h";
    }
}

// A small floating bar for when the main window steps aside (a game window must be visible): an icon in a tone, a
// title and a detail on one line, an optional progress bar, then buttons on the right. Draw it as the whole content of
// a small auto-resizing window. Returns the index of the clicked button, or -1.
public static class FloatingBar
{
    public static float Width => S(320);

    public static int Draw(Tone tone, string title, string? detail, float? fraction, params BarButton[] buttons)
    {
        var w = Width;
        var p = ImGui.GetCursorScreenPos();
        var dl = ImGui.GetWindowDrawList();
        var lh = ImGui.GetTextLineHeight();
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            var glyph = (tone switch
            {
                Tone.Warn => FontAwesomeIcon.ExclamationCircle,
                Tone.Danger => FontAwesomeIcon.ExclamationTriangle,
                Tone.Safe => FontAwesomeIcon.Check,
                _ => FontAwesomeIcon.CircleNotch,
            }).ToIconString();
            var scale = 0.8f;
            var gs = ImGui.CalcTextSize(glyph) * scale;
            dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * scale, new Vector2(p.X, p.Y + (lh - gs.Y) * 0.5f), Fade(ToneColor(tone)), glyph);
        }
        var x = p.X + S(20);
        float detailW = 0;
        if (detail is { Length: > 0 })
        {
            using (Fonts.PushSmall())
            {
                detailW = MathF.Min(ImGui.CalcTextSize(detail).X, w * 0.45f);
                Ui.DrawTextRight(dl, p.X + w, p.Y + (lh - ImGui.GetTextLineHeight()) * 0.5f, Ui.Fit(detail, detailW), Muted);
            }
        }
        using (Fonts.PushStrong())
        {
            dl.AddText(new Vector2(x, p.Y), Fade(Fg), Ui.Fit(title, w - (x - p.X) - detailW - S(Space.Sm)));
        }
        ImGui.Dummy(new Vector2(w, lh));
        if (fraction is { } f)
        {
            Ui.Gap(Space.Sm);
            Progress.Bar(f, w);
        }
        var clicked = -1;
        if (buttons.Length > 0)
        {
            Ui.Gap(Space.Sm);
            float total = 0;
            foreach (var b in buttons)
            {
                total += Ui.ButtonWidth(b.Label) + S(Space.Sm);
            }
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + MathF.Max(0, w - total + S(Space.Sm)));
            for (var i = 0; i < buttons.Length; i++)
            {
                if (i > 0)
                {
                    ImGui.SameLine(0, S(Space.Sm));
                }
                var b = buttons[i];
                var hit = b.Style switch
                {
                    BarButtonStyle.Primary => Ui.Button($"{b.Label}##bar-{i}", primary: true),
                    BarButtonStyle.Danger => Ui.DangerButton($"{b.Label}##bar-{i}"),
                    _ => Ui.Button($"{b.Label}##bar-{i}"),
                };
                if (hit)
                {
                    clicked = i;
                }
            }
        }
        return clicked;
    }
}
