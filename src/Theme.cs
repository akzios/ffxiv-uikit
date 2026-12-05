using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace Noetic.Prism;

// Color themes. Add new ones at the end (the value is stored in plugin configs); never remove one, retire it instead.
public enum AccentTheme
{
    Blurple,
    Teal, // retired in v0.17.0 (too close to Emerald): kept so stored values keep their meaning; applies as Emerald
    Blue,
    Pink,
    Emerald, // the redesign's accent (back in v0.3.0, after the v0.2.0 removal; a new value)
}

// The spacing scale, in unscaled px. Every gap, padding and inset uses one of these, always through Theme.S().
//   Xs 4: tight pairs (title and caption, icon and label nudges)   Sm 8: between controls, below a toolbar
//   Md 12: between a card title and its content                    Lg 16: between page blocks, card padding (x)
//   Xl 24: between unrelated groups
public static class Space
{
    public const float Xs = 4f;
    public const float Sm = 8f;
    public const float Md = 12f;
    public const float Lg = 16f;
    public const float Xl = 24f;

    // inside cards, callouts and panels: 16 horizontal, 14 vertical
    public const float CardX = 16f;
    public const float CardY = 14f;
}

// Semantic tones for badges, callouts and status dots. State only, never decoration.
public enum Tone
{
    Neutral,
    Accent,
    Info,
    Safe,
    Warn,
    Danger,
}

// Design tokens: dark surfaces with one accent color from the chosen theme. All colors are ImGui ABGR.
public static class Theme
{
    public static uint Rgb(uint rgb, float alpha = 1f)
    {
        var r = (rgb >> 16) & 0xFF;
        var g = (rgb >> 8) & 0xFF;
        var b = rgb & 0xFF;
        var a = (uint)Math.Clamp(MathF.Round(alpha * 255f), 0f, 255f);
        return (a << 24) | (b << 16) | (g << 8) | r;
    }

    // surfaces
    public static readonly uint Window = Rgb(0x0e141b);
    public static readonly uint Nav = Rgb(0x0b1016);
    public static readonly uint Inset = Rgb(0x070a0f);      // search box, segmented track
    public static readonly uint Frame = Rgb(0x161d26);
    public static readonly uint FrameHover = Rgb(0x1c2530);
    public static readonly uint FrameActive = Rgb(0x222d3a);
    public static readonly uint Popup = Rgb(0x121922);
    public static readonly uint HoverFill = Rgb(0xffffff, 0.05f);
    public static readonly uint Stroke = Rgb(0xffffff, 0.08f);
    public static readonly uint Stroke2 = Rgb(0xffffff, 0.16f);
    public static readonly uint CardBorder = Rgb(0xffffff, 0.06f); // a card's edge at rest

    // text
    public static readonly uint Fg = Rgb(0xe8edf3);
    public static readonly uint Muted = Rgb(0x8d99a8);
    public static readonly uint Fg2 = Rgb(0xc4ccd6); // secondary text a step brighter than Muted (a reason, a rail label)
    public static readonly uint Faint = Rgb(0x5b6775);

    // accent: set by the chosen color theme; see Apply
    public static AccentTheme Current { get; private set; } = AccentTheme.Blurple;
    public static uint Accent { get; private set; }      // fills: toggles, primary buttons, active nav, bars
    public static uint AccentHover { get; private set; }
    public static uint AccentInk { get; private set; }   // text on an accent fill
    public static uint AccentSoft { get; private set; }  // tinted backgrounds
    public static uint AccentText { get; private set; }  // accent-colored text and thin lines on dark surfaces
    public static uint AccentTextRgb { get; private set; } // same, as 0xRRGGBB (for the radar color settings)
    public static uint AccentDeep { get; private set; }  // the accent's deep end: the foot of a bar or fill gradient
    public static uint AccentGlint { get; private set; } // the accent turned a little toward violet and lighter: the far end of a primary fill

    static Theme() => Apply(AccentTheme.Blurple);

    // The themes a player can pick, in picker order (retired ones left out).
    public static readonly IReadOnlyList<AccentTheme> Choices = [AccentTheme.Blurple, AccentTheme.Blue, AccentTheme.Pink, AccentTheme.Emerald];

    // A retired theme's replacement; any other theme is itself.
    public static AccentTheme Resolve(AccentTheme t) => t == AccentTheme.Teal ? AccentTheme.Emerald : t;

    // Palette per theme: primary, hover/gradient end, ink on primary, text on dark.
    public static (uint Primary, uint Hover, uint Ink, uint Text) Palette(AccentTheme t) => Resolve(t) switch
    {
        AccentTheme.Blue => (0x7f9cc6, 0xa9c0e0, 0x0b1220, 0xa9c0e0),
        AccentTheme.Pink => (0xf49ac1, 0xffc0da, 0x2a0f1c, 0xf49ac1),
        AccentTheme.Emerald => (0x34d399, 0x6ee7b7, 0x05261b, 0x6ee7b7),
        _ => (0x5865f2, 0x949bff, 0xffffff, 0x949bff),
    };

    // A theme's deep accent (0xRRGGBB): darker than the primary, as saturated, for the foot of a gradient
    // (AccentText → Accent → AccentDeep, top to bottom).
    public static uint Deep(AccentTheme t) => Resolve(t) switch
    {
        AccentTheme.Blue => 0x56719c,
        AccentTheme.Pink => 0xc2608f,
        AccentTheme.Emerald => 0x1f8a63,
        _ => 0x3b45b8,
    };

    // A theme's glint (0xRRGGBB): the primary turned 12 degrees and a little lighter, the far end of a primary
    // button's diagonal fill (Accent → AccentGlint at 135 degrees). Blurple's is #7b6cf6.
    public static uint Glint(AccentTheme t) => Resolve(t) switch
    {
        AccentTheme.Blue => 0x8d9acc,
        AccentTheme.Pink => 0xf6acbe,
        AccentTheme.Emerald => 0x45d7bf,
        _ => 0x7b6cf6,
    };

    // Brightness scaled by `factor` (1.25: a hovered bar; CSS brightness()), alpha kept.
    public static uint Brighten(uint color, float factor)
    {
        uint Ch(int shift) => (uint)Math.Clamp(MathF.Round(((color >> shift) & 0xFF) * factor), 0f, 255f) << shift;
        return Ch(0) | Ch(8) | Ch(16) | (color & 0xFF000000u);
    }

    public static void Apply(AccentTheme t)
    {
        t = Resolve(t);
        var (primary, hover, ink, text) = Palette(t);
        Current = t;
        Accent = Rgb(primary);
        AccentHover = Rgb(hover);
        AccentInk = Rgb(ink);
        AccentSoft = Rgb(primary, 0.14f);
        AccentText = Rgb(text);
        AccentTextRgb = text;
        AccentDeep = Rgb(Deep(t));
        AccentGlint = Rgb(Glint(t));
    }

    // status colors (the redesign's softer set): coral, amber, emerald, soft blue
    public static readonly uint Danger = Rgb(0xf2836b);
    public static readonly uint Warn = Rgb(0xf5b454);
    public static readonly uint Safe = Rgb(0x34d399);
    public static readonly uint Info = Rgb(0x7ab8ff);

    // controls
    public static readonly uint Track = Rgb(0x2b333d);
    public static readonly uint TrackHover = Rgb(0x343d48);
    public static readonly uint Knob = Rgb(0xaeb7c2);

    // Text color of a tone (badge text, callout icon, dots).
    public static uint ToneColor(Tone tone) => tone switch
    {
        Tone.Accent => AccentText,
        Tone.Info => Info,
        Tone.Safe => Safe,
        Tone.Warn => Warn,
        Tone.Danger => Danger,
        _ => Muted,
    };

    // A tone's lighter tint, for text and icons on its ToneFill (a note's kind, a trend pill, a medal): easier to read
    // than ToneColor on a tinted ground. The accent's is AccentText.
    public static uint ToneText(Tone tone) => tone switch
    {
        Tone.Accent => AccentText,
        Tone.Info => Rgb(0x9ccaff),
        Tone.Safe => Rgb(0x6ee7b7),
        Tone.Warn => Rgb(0xf5c37a),
        Tone.Danger => Rgb(0xf7a08f),
        _ => Muted,
    };

    // Tinted background of a tone (badges, callouts).
    public static uint ToneFill(Tone tone, float alpha = 0.14f) => tone switch
    {
        Tone.Accent => WithAlpha(Accent, alpha),
        Tone.Neutral => Rgb(0xffffff, alpha * 0.5f),
        _ => WithAlpha(ToneColor(tone), alpha),
    };

    public static float S(float v) => v * ImGuiHelpers.GlobalScale;

    // Same color with its alpha multiplied by `alpha` (0..1).
    public static uint WithAlpha(uint color, float alpha)
    {
        var a = (uint)Math.Clamp(((color >> 24) & 0xFF) * alpha, 0f, 255f);
        return (color & 0x00FFFFFFu) | (a << 24);
    }

    // `a` blended toward `b` by `t` (0..1), every channel including alpha. Mix(Accent, Rgb(0), 0.33f): a deeper accent.
    public static uint Mix(uint a, uint b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        uint Ch(int shift) => (uint)MathF.Round(((a >> shift) & 0xFF) + ((((b >> shift) & 0xFF) - (float)((a >> shift) & 0xFF)) * t)) << shift;
        return Ch(0) | Ch(8) | Ch(16) | Ch(24);
    }

    // Applies the current ImGui style alpha (reduced inside BeginDisabled) to a raw draw-list color.
    public static uint Fade(uint color)
    {
        var alpha = ImGui.GetStyle().Alpha;
        if (alpha >= 1f)
        {
            return color;
        }
        var a = (uint)(((color >> 24) & 0xFF) * alpha);
        return (color & 0x00FFFFFFu) | (a << 24);
    }
}

// Pushes the kit look for one window's contents. Dispose to pop everything that was pushed.
public sealed class StyleScope : IDisposable
{
    private int _colors;
    private int _vars;

    public StyleScope(bool zeroWindowPadding = false)
    {
        Color(ImGuiCol.WindowBg, Theme.Window);
        Color(ImGuiCol.ChildBg, 0u);
        Color(ImGuiCol.PopupBg, Theme.Popup);
        Color(ImGuiCol.Border, Theme.Stroke);
        Color(ImGuiCol.BorderShadow, 0u);
        Color(ImGuiCol.Text, Theme.Fg);
        Color(ImGuiCol.TextDisabled, Theme.Faint);
        Color(ImGuiCol.TitleBg, Theme.Nav);
        Color(ImGuiCol.TitleBgActive, Theme.Nav);
        Color(ImGuiCol.TitleBgCollapsed, Theme.Nav);
        Color(ImGuiCol.FrameBg, Theme.Frame);
        Color(ImGuiCol.FrameBgHovered, Theme.FrameHover);
        Color(ImGuiCol.FrameBgActive, Theme.FrameActive);
        Color(ImGuiCol.Button, Theme.Frame);
        Color(ImGuiCol.ButtonHovered, Theme.FrameHover);
        Color(ImGuiCol.ButtonActive, Theme.FrameActive);
        Color(ImGuiCol.Header, Theme.Frame);
        Color(ImGuiCol.HeaderHovered, Theme.FrameHover);
        Color(ImGuiCol.HeaderActive, Theme.FrameActive);
        Color(ImGuiCol.CheckMark, Theme.Accent);
        Color(ImGuiCol.SliderGrab, Theme.Accent);
        Color(ImGuiCol.SliderGrabActive, Theme.AccentHover);
        Color(ImGuiCol.Separator, Theme.Stroke);
        Color(ImGuiCol.SeparatorHovered, Theme.Stroke2);
        Color(ImGuiCol.SeparatorActive, Theme.Accent);
        Color(ImGuiCol.ScrollbarBg, 0u);
        Color(ImGuiCol.ScrollbarGrab, Theme.Track);
        Color(ImGuiCol.ScrollbarGrabHovered, Theme.TrackHover);
        Color(ImGuiCol.ScrollbarGrabActive, Theme.Knob);
        Color(ImGuiCol.TableBorderLight, Theme.Stroke);
        Color(ImGuiCol.TableBorderStrong, Theme.Stroke);
        Color(ImGuiCol.TableRowBg, 0u);
        Color(ImGuiCol.TableRowBgAlt, 0u); // no zebra striping anywhere
        Color(ImGuiCol.TableHeaderBg, Theme.Frame);
        Color(ImGuiCol.Tab, Theme.Frame);
        Color(ImGuiCol.TabHovered, Theme.FrameHover);
        Color(ImGuiCol.TabActive, Theme.FrameActive);
        Color(ImGuiCol.ResizeGrip, 0u);
        Color(ImGuiCol.ResizeGripHovered, Theme.Stroke2);
        Color(ImGuiCol.ResizeGripActive, Theme.Accent);
        Color(ImGuiCol.TextSelectedBg, Theme.AccentSoft);
        Color(ImGuiCol.NavHighlight, Theme.Accent);

        Var(ImGuiStyleVar.WindowRounding, Theme.S(12f));
        Var(ImGuiStyleVar.ChildRounding, Theme.S(10f));
        Var(ImGuiStyleVar.FrameRounding, Theme.S(8f));
        Var(ImGuiStyleVar.PopupRounding, Theme.S(10f));
        Var(ImGuiStyleVar.GrabRounding, Theme.S(8f));
        Var(ImGuiStyleVar.ScrollbarRounding, Theme.S(8f));
        Var(ImGuiStyleVar.TabRounding, Theme.S(8f));
        Var(ImGuiStyleVar.WindowBorderSize, 1f);
        Var(ImGuiStyleVar.FrameBorderSize, 0f);
        Var(ImGuiStyleVar.ScrollbarSize, Theme.S(10f));
        Var(ImGuiStyleVar.GrabMinSize, Theme.S(12f));
        Var(ImGuiStyleVar.FramePadding, new Vector2(Theme.S(10f), Theme.S(6f)));
        Var(ImGuiStyleVar.ItemSpacing, new Vector2(Theme.S(8f), Theme.S(8f)));
        Var(ImGuiStyleVar.WindowPadding, zeroWindowPadding ? Vector2.Zero : new Vector2(Theme.S(16f), Theme.S(14f)));
    }

    private void Color(ImGuiCol idx, uint col)
    {
        ImGui.PushStyleColor(idx, col);
        ++_colors;
    }

    private void Var(ImGuiStyleVar idx, float v)
    {
        ImGui.PushStyleVar(idx, v);
        ++_vars;
    }

    private void Var(ImGuiStyleVar idx, Vector2 v)
    {
        ImGui.PushStyleVar(idx, v);
        ++_vars;
    }

    public void Dispose()
    {
        if (_vars > 0)
        {
            ImGui.PopStyleVar(_vars);
            _vars = 0;
        }
        if (_colors > 0)
        {
            ImGui.PopStyleColor(_colors);
            _colors = 0;
        }
    }
}
