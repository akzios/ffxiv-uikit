using System.Numerics;
using Dalamud.Bindings.ImGui;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

// The foot of a detail panel: what the one action needs (a dot in its tone and one short line, e.g. "Needs: you at a
// summoning bell"), then the panel's single primary button, full width. Pinned to the bottom of the current child
// window; content above should stop at ActionFooter.Top().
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

    // Draws the footer. `enabled` false greys the button and shows `why` on hover. Returns true when clicked.
    public static bool Draw(string id, string label, bool enabled = true, string? needs = null, Tone needsTone = Tone.Warn, string? why = null)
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
            clicked = Ui.Button(label + id, primary: true, width: w);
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

    private static System.IDisposable ImRaii_Disabled(bool disabled) => Dalamud.Interface.Utility.Raii.ImRaii.Disabled(disabled);
}
