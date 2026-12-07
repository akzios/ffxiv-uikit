using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

// A card that opens a list and says how far along it is: an icon tile on the left; the name with its percentage on the
// right; a thin meter in the icon's color; a mono count ("233 / 412") and a short note ("+4 this month") under it.
// It lifts on hover and rises in when it first shows. A full meter's percentage turns Safe. Draw-list only, one fixed
// size, so a grid of them lines up; `Height` is the size it is made for.
//
//   if (MeterCard.Draw("##kind-mounts", new Vector2(w, MeterCard.Height), icon, "Mounts", 233f / 412, "56%", "233 / 412",
//       "+4 this month", Look.Sky, noteColor: Safe)) { open the list }
public static class MeterCard
{
    public static float Height => S(72);

    public static bool Draw(string id, Vector2 size, IconDrawer icon, string title, float fraction, string percent, string count, string? note = null,
        uint color = 0, uint noteColor = 0, int index = 0)
    {
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, size);
        var hovered = ImGui.IsItemHovered();
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
        var dl = ImGui.GetWindowDrawList();
        var t = Motion.Follow(id + "##lift", hovered ? 1f : 0f);
        var appear = Motion.Appear(id + "##in", MathF.Min(index, 12) * 0.035f);
        var min = p - new Vector2(0, S(Card.LiftOffset + 1) * t - (1f - appear) * S(Motion.EnterOffset));
        var max = min + size;
        var r = S(Card.Radius + 4);
        var tint = color == 0 ? Accent : color;
        if (t > 0.01f)
        {
            Gradient.Shadow(dl, min, max, r, Fade(Rgb(0x000000, 0.4f * t)), S(16), new Vector2(0, S(8) * t));
        }
        dl.AddRectFilled(min, max, Fade(Frame), r);
        dl.AddRect(min, max, Fade(Mix(CardBorder, WithAlpha(AccentText, 0.28f), t)), r);

        var padX = S(Space.Md + 2);
        var tile = S(36);
        var tp = new Vector2(min.X + padX, min.Y + (size.Y - tile) * 0.5f);
        icon(dl, tp, tile);

        var x = tp.X + tile + S(Space.Md);
        var right = max.X - padX;
        var w = right - x;
        float line;
        using (Fonts.PushSmall())
        {
            line = ImGui.GetTextLineHeight();
        }
        float titleH;
        using (Fonts.PushStrong())
        {
            titleH = ImGui.GetTextLineHeight();
        }
        var barH = S(4);
        var gap = S(6);
        var y = min.Y + (size.Y - (titleH + gap + barH + gap + line)) * 0.5f;

        float pw;
        using (Fonts.PushMono())
        {
            pw = ImGui.CalcTextSize(percent).X;
            dl.AddText(new Vector2(right - pw, y + (titleH - ImGui.GetTextLineHeight()) * 0.5f), Fade(fraction >= 1f ? Safe : Rgb(0xc4ccd6)), percent);
        }
        using (Fonts.PushStrong())
        {
            dl.AddText(new Vector2(x, y), Fade(Fg), Ui.Fit(title, w - pw - S(Space.Sm)));
        }
        y += titleH + gap;

        var f = Motion.Follow(id + "##fill", Math.Clamp(fraction, 0f, 1f), Motion.Fill) * appear;
        dl.AddRectFilled(new Vector2(x, y), new Vector2(right, y + barH), Fade(Track), barH * 0.5f);
        if (f > 0)
        {
            Gradient.Fill(dl, new Vector2(x, y), new Vector2(x + MathF.Max(barH, w * f), y + barH), tint, barH * 0.5f);
        }
        y += barH + gap;

        using (Fonts.PushSmall())
        {
            float nw = 0;
            if (note is { Length: > 0 })
            {
                nw = ImGui.CalcTextSize(note).X;
                dl.AddText(new Vector2(right - nw, y), Fade(noteColor == 0 ? AccentText : noteColor), note);
            }
            dl.AddText(new Vector2(x, y), Fade(Muted), Ui.Fit(count, w - nw - S(Space.Sm)));
        }
        return clicked;
    }
}
