using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

// A link under a toast's text ("Show listings", "Try again"). Clicking it runs OnClick and closes the toast.
public sealed record ToastAction(string Label, Action OnClick);

// Which bottom corner of the window toasts stack in. Bottom-left by default: panels keep their buttons on the right
// (ActionFooter, PanelHead actions), so a toast there would sit over them.
public enum ToastCorner
{
    BottomLeft,
    BottomRight,
}

// Short messages inside a window: bottom-left (see ToastCorner), newest on top, at most three shown. Done and info fade after 6 s,
// warnings after 10 s; problems (Danger) stay until closed. Push from any code on the framework thread; call Draw once
// at the end of the window's Draw so they sit over the page.
public sealed class Toasts
{
    private const int MaxShown = 3;
    private const float Width = 340f;

    private sealed record Entry(long Id, Tone Tone, string Title, string? Body, ToastAction[] Actions, DateTime At);

    private readonly List<Entry> _entries = [];
    private readonly List<Entry> _history = [];
    private long _next;

    // The last 20 toasts, newest first (for an activity panel).
    public IReadOnlyList<(Tone Tone, string Title, string? Body, DateTime At)> History
    {
        get
        {
            var list = new List<(Tone, string, string?, DateTime)>();
            for (var i = _history.Count - 1; i >= 0; i--)
            {
                var e = _history[i];
                list.Add((e.Tone, e.Title, e.Body, e.At));
            }
            return list;
        }
    }

    // A removal that already happened, with Undo: "Stopped watching Phoenix Down" [Undo]. The pattern for anything
    // the player can take back (a rule, a saved item, a dismissed suggestion) instead of asking first.
    public void PushUndo(string title, string? body, Action undo) => Push(Tone.Safe, title, body, new ToastAction("Undo", undo));

    public void Push(Tone tone, string title, string? body = null, params ToastAction[] actions)
    {
        var e = new Entry(_next++, tone, title, body, actions, DateTime.UtcNow);
        _entries.Add(e);
        _history.Add(e);
        if (_history.Count > 20)
        {
            _history.RemoveAt(0);
        }
    }

    private static TimeSpan? Life(Tone tone) => tone switch
    {
        Tone.Danger => null,
        Tone.Warn => TimeSpan.FromSeconds(10),
        _ => TimeSpan.FromSeconds(6),
    };

    // Draws the stack in a bottom corner of the current window, `margin` from its edges. leftInset: room to keep clear
    // on the left (a rail), in pixels already scaled; the left corner starts after it.
    public void Draw(float margin = 20f, ToastCorner corner = ToastCorner.BottomLeft, float leftInset = 0f)
    {
        var now = DateTime.UtcNow;
        _entries.RemoveAll(e => Life(e.Tone) is { } life && now - e.At > life);
        if (_entries.Count == 0)
        {
            return;
        }
        var winMin = ImGui.GetWindowPos();
        var winSize = ImGui.GetWindowSize();
        var w = S(Width);
        var y = winMin.Y + winSize.Y - S(margin);
        var back = ImGui.GetCursorScreenPos();
        var shown = 0;
        for (var i = _entries.Count - 1; i >= 0 && shown < MaxShown; i--, shown++)
        {
            var e = _entries[i];
            var h = Height(e, w);
            y -= h;
            var x = corner == ToastCorner.BottomLeft ? winMin.X + leftInset + S(margin) : winMin.X + winSize.X - S(margin) - w;
            if (DrawOne(e, new Vector2(x, y), new Vector2(w, h)))
            {
                _entries.Remove(e);
            }
            y -= S(Space.Sm);
        }
        ImGui.SetCursorScreenPos(back);
    }

    private static float Height(Entry e, float w)
    {
        var textW = w - S(Space.Md) * 2 - S(28) - S(Space.Md) - S(18);
        float h = S(Space.Md) * 2;
        using (Fonts.PushStrong())
        {
            h += ImGui.GetTextLineHeight();
        }
        if (e.Body is { Length: > 0 })
        {
            using (Fonts.PushSmall())
            {
                h += ImGui.CalcTextSize(e.Body, false, textW).Y + S(2);
            }
        }
        if (e.Actions.Length > 0)
        {
            using (Fonts.PushSmallStrong())
            {
                h += ImGui.GetTextLineHeight() + S(6);
            }
        }
        return MathF.Max(h, S(28) + S(Space.Md) * 2);
    }

    // Returns true when the toast is closed (its x or an action).
    private static bool DrawOne(Entry e, Vector2 pos, Vector2 size)
    {
        ImGui.SetCursorScreenPos(pos);
        var closed = false;
        using (ImRaii.PushStyle(ImGuiStyleVar.WindowPadding, Vector2.Zero))
        using (var child = ImRaii.Child($"##toast-{e.Id}", size, false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoBackground))
        {
            if (!child)
            {
                return false;
            }
            var dl = ImGui.GetWindowDrawList();
            var border = e.Tone == Tone.Danger ? WithAlpha(Danger, 0.35f) : Stroke;
            dl.AddRectFilled(pos + new Vector2(0, S(6)), pos + size + new Vector2(0, S(6)), Fade(0x50000000), S(12));
            dl.AddRectFilled(pos, pos + size, Fade(Popup), S(12));
            dl.AddRect(pos, pos + size, Fade(border), S(12));

            var pad = S(Space.Md);
            var icon = S(28);
            var ip = pos + new Vector2(pad, pad);
            dl.AddRectFilled(ip, ip + new Vector2(icon, icon), Fade(ToneFill(e.Tone)), S(8));
            using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
            {
                var glyph = (e.Tone switch
                {
                    Tone.Safe or Tone.Accent => FontAwesomeIcon.Check,
                    Tone.Warn => FontAwesomeIcon.ExclamationCircle,
                    Tone.Danger => FontAwesomeIcon.ExclamationTriangle,
                    _ => FontAwesomeIcon.InfoCircle,
                }).ToIconString();
                var scale = 0.8f;
                var gs = ImGui.CalcTextSize(glyph) * scale;
                dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * scale, ip + (new Vector2(icon, icon) - gs) * 0.5f, Fade(ToneColor(e.Tone)), glyph);
            }

            // close
            var xs = S(18);
            var xp = pos + new Vector2(size.X - pad - xs, pad);
            ImGui.SetCursorScreenPos(xp);
            if (ImGui.InvisibleButton("##close", new Vector2(xs, xs)))
            {
                closed = true;
            }
            var xh = ImGui.IsItemHovered();
            using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
            {
                var glyph = FontAwesomeIcon.Times.ToIconString();
                var scale = 0.7f;
                var gs = ImGui.CalcTextSize(glyph) * scale;
                dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * scale, xp + (new Vector2(xs, xs) - gs) * 0.5f, Fade(xh ? Fg : Muted), glyph);
            }

            var tx = ip.X + icon + pad;
            var textW = xp.X - S(Space.Sm) - tx;
            var ty = pos.Y + pad;
            using (Fonts.PushStrong())
            {
                dl.AddText(new Vector2(tx, ty), Fade(Fg), Ui.Fit(e.Title, textW));
                ty += ImGui.GetTextLineHeight();
            }
            if (e.Body is { Length: > 0 } body)
            {
                using (Fonts.PushSmall())
                {
                    ImGui.SetCursorScreenPos(new Vector2(tx, ty + S(2)));
                    using (ImRaii.PushColor(ImGuiCol.Text, Muted))
                    using (ImRaii.TextWrapPos(tx - pos.X + textW))
                    {
                        ImGui.TextUnformatted(body);
                    }
                    ty += ImGui.CalcTextSize(body, false, textW).Y + S(2);
                }
            }
            if (e.Actions.Length > 0)
            {
                var ax = tx;
                ty += S(6);
                using (Fonts.PushSmallStrong())
                {
                    for (var k = 0; k < e.Actions.Length; k++)
                    {
                        var a = e.Actions[k];
                        var asz = ImGui.CalcTextSize(a.Label);
                        ImGui.SetCursorScreenPos(new Vector2(ax, ty));
                        if (ImGui.InvisibleButton($"##a{k}", asz))
                        {
                            a.OnClick();
                            closed = true;
                        }
                        var hovered = ImGui.IsItemHovered();
                        if (hovered)
                        {
                            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                        }
                        var color = k == 0 ? (e.Tone == Tone.Danger ? Danger : AccentText) : (hovered ? Fg : Muted);
                        dl.AddText(new Vector2(ax, ty), Fade(color), a.Label);
                        ax += asz.X + S(Space.Lg);
                    }
                }
            }
        }
        return closed;
    }
}
