using System;
using System.Collections.Generic;
using Dalamud.Bindings.ImGui;

namespace Noetic.Prism;

// Rows rising into place when a page opens: 10 px up and faded in, `index` × 40 ms after the first (the row order).
// Wrap a row: using (Motion.Rise($"##rise{id}", i)) { ListRow.Draw(...); }. The layout doesn't move: the row is drawn
// lower and the cursor put back.
public readonly struct RiseScope : IDisposable
{
    private readonly float _dy;

    internal RiseScope(float dy) => _dy = dy;

    public void Dispose()
    {
        ImGui.PopStyleVar();
        ImGui.SetCursorPosY(ImGui.GetCursorPosY() - _dy);
    }
}

// Easing curves: t in 0..1.
public static class Ease
{
    public static float OutCubic(float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        var u = 1f - t;
        return 1f - u * u * u;
    }

    public static float InOutCubic(float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return t < 0.5f ? 4f * t * t * t : 1f - MathF.Pow(-2f * t + 2f, 3f) / 2f;
    }
}

// Motion for immediate-mode UI. Motion explains a change: something arrived (Appear), filled (a bar drawn with Appear),
// counted up (Count), followed a state (Follow: hover, selection) or is live (Pulse). An Appear plays once each time
// its id comes into view: an id not drawn for half a second starts over, so it replays when a page is opened again but
// not every frame. Ids are scoped like ImGui ids (the current ID stack). With Enabled off (the host's "Reduce motion"),
// everything is at its end state.
//
//   var e = Motion.Appear("##bar3", delay: 3 * Motion.StaggerBars, duration: Motion.Fill);
//   dl.AddRectFilled(new(x, bottom - h * e), new(x + w, bottom), color);
public static class Motion
{
    // durations, in seconds
    public const float Fast = 0.16f;   // hover, press, selection
    public const float Enter = 0.36f;  // cards and panels arriving
    public const float Fill = 0.6f;    // bars, rings, chart lines
    public const float CountUp = 0.9f; // headline numbers
    public const float StaggerCards = 0.06f;
    public const float StaggerBars = 0.028f;
    public const float EnterOffset = 8f; // how far content rises while it appears (unscaled px)

    private const double ForgetAfter = 0.5;

    public static bool Enabled { get; set; } = true;

    private sealed class Track
    {
        public double First;
        public double Last;
        public float From;
        public float Target;
        public float Value;
        public double Since;
    }

    private static readonly Dictionary<uint, Track> Tracks = [];
    private static double _lastPrune;

    private static double Now => ImGui.GetTime();

    private static Track Get(string id, float initial = 0f)
    {
        var key = ImGui.GetID(id);
        var now = Now;
        if (!Tracks.TryGetValue(key, out var t) || now - t.Last > ForgetAfter)
        {
            Tracks[key] = t = new() { First = now, From = initial, Target = initial, Value = initial, Since = now };
        }
        t.Last = now;
        if (now - _lastPrune > 10)
        {
            _lastPrune = now;
            List<uint> stale = [];
            foreach (var (k, v) in Tracks)
            {
                if (now - v.Last > 5)
                {
                    stale.Add(k);
                }
            }
            foreach (var k in stale)
            {
                Tracks.Remove(k);
            }
        }
        return t;
    }

    // 0..1, eased out, from the first frame `id` is drawn (after `delay` seconds) over `duration` seconds.
    public static float Appear(string id, float delay = 0f, float duration = Enter)
    {
        if (!Enabled)
        {
            return 1f;
        }
        var t = Get(id);
        return Ease.OutCubic((float)((Now - t.First - delay) / Math.Max(0.001f, duration)));
    }

    // A row rising into place (see RiseScope): 10 px and a fade, `index` × 40 ms after the first row (capped at 12).
    public static RiseScope Rise(string id, int index)
    {
        var t = Appear(id + "##rise", 0.06f + Math.Min(index, 12) * 0.04f);
        var dy = Theme.S(10) * (1 - t);
        ImGui.PushStyleVar(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * (0.001f + 0.999f * t));
        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + dy);
        return new RiseScope(dy);
    }

    // `value` counted up from 0 when `id` appears (headline numbers only: two or three on a page).
    public static float Count(string id, float value, float delay = 0f) => value * Appear(id, delay, CountUp);

    // Follows `target` over `duration`, eased out, restarting from where it is whenever the target changes.
    public static float Follow(string id, float target, float duration = Fast)
    {
        if (!Enabled)
        {
            return target;
        }
        var t = Get(id, target);
        var now = Now;
        if (t.Target != target)
        {
            t.From = t.Value;
            t.Target = target;
            t.Since = now;
        }
        t.Value = t.From + (t.Target - t.From) * Ease.OutCubic((float)((now - t.Since) / Math.Max(0.001f, duration)));
        return t.Value;
    }

    // 0..1 repeating every `period` seconds, for something live (a recording dot). 0 with motion off.
    public static float Pulse(float period = 1.8f) => Enabled ? (float)(Now % period / period) : 0f;
}
