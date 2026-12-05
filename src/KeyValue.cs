using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

// A label / value list for detail panels and diagnostics: the label left in Muted, the value right-aligned in Fg (or
// a given color), optionally in Mono for numbers. Rows are 28 px apart, like SimpleTable rows; a value too long for
// the row is shortened and shown in full on hover.
//
//   KeyValue.Begin();
//   KeyValue.Row("Schema", "v12");
//   KeyValue.Row("Gil", gil.ToString("N0"), mono: true);
//   KeyValue.End();
public static class KeyValue
{
    public const float RowHeight = 28f;

    private static float _maxWidth;

    // Starts a list. `maxWidth` (unscaled, 0 = full width) keeps label and value close together on wide pages.
    public static void Begin(float maxWidth = 0f)
    {
        _maxWidth = maxWidth > 0 ? S(maxWidth) : 0f;
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(ImGui.GetStyle().ItemSpacing.X, 0));
    }

    // Restores the spacing; the next item follows with the normal ItemSpacing.
    public static void End()
    {
        ImGui.PopStyleVar();
        ImGui.Dummy(Vector2.Zero);
    }

    // `dot` (a color, 0 for none) puts a status dot before the label: a check that passed (Accent) or didn't (Warn).
    public static void Row(string label, string value, uint color = 0, bool mono = false, string? tooltip = null, uint dot = 0)
        => Draw(label, value, color, mono, tooltip, gil: false, dot);

    // A row whose value is a gil amount in Mono with the coin after it (see Gil for the sign and color rules).
    public static void GilRow(string label, long amount, uint color = 0, bool signed = false, string? tooltip = null)
        => Draw(label, Gil.Format(amount, signed), Gil.Color(amount, signed, color), true, tooltip, gil: true, 0);

    // The same with preformatted text (e.g. Gil.Compact) in the color given.
    public static void GilRow(string label, string text, uint color = 0, string? tooltip = null)
        => Draw(label, text, color, true, tooltip, gil: true, 0);

    private static void Draw(string label, string value, uint color, bool mono, string? tooltip, bool gil, uint dot)
    {
        var p = ImGui.GetCursorScreenPos();
        var w = ImGui.GetContentRegionAvail().X;
        if (_maxWidth > 0)
        {
            w = MathF.Min(w, _maxWidth);
        }
        var h = S(RowHeight);
        ImGui.Dummy(new Vector2(w, h));
        var hovered = ImGui.IsItemHovered();
        var dl = ImGui.GetWindowDrawList();

        var lx = p.X;
        if (dot != 0)
        {
            dl.AddCircleFilled(new Vector2(lx + S(4), p.Y + h * 0.5f), S(4), Fade(dot));
            lx += S(8) + S(Space.Sm);
        }
        var labelW = lx - p.X + ImGui.CalcTextSize(label).X;
        dl.AddText(new Vector2(lx, p.Y + (h - ImGui.GetTextLineHeight()) * 0.5f), Fade(Muted), label);

        string shown;
        using (mono ? Fonts.PushMono() : null)
        {
            var unitW = gil ? Gil.UnitWidth : 0f;
            shown = Ui.Fit(value, MathF.Max(0f, w - labelW - S(Space.Lg) - unitW));
            var vs = ImGui.CalcTextSize(shown);
            var at = new Vector2(p.X + w - vs.X - unitW, p.Y + (h - vs.Y) * 0.5f);
            if (gil)
            {
                Gil.DrawAt(dl, at, shown, color == 0 ? Fg : color);
            }
            else
            {
                dl.AddText(at, Fade(color == 0 ? Fg : color), shown);
            }
        }

        var tip = tooltip ?? (ReferenceEquals(shown, value) ? null : value);
        if (hovered && tip is { Length: > 0 })
        {
            using var font = Fonts.PushBody();
            using var tt = ImRaii.Tooltip();
            using var wrap = ImRaii.TextWrapPos(S(420));
            ImGui.TextUnformatted(tip);
        }
    }
}
