using System;
using System.Globalization;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Textures.TextureWraps;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

// Gil amounts as the game shows them: the figure, then the gil coin sized to the text line and centred on it.
//
// Sign and color rules (the long overloads apply them; string overloads take the text and color as given):
//   - plain amounts (balances, prices, totals): no sign, the caller's color (default Fg);
//   - signed amounts (flows such as income, net, profit): "+" in Safe when positive, "0" in the caller's color;
//   - any negative amount: the real minus sign U+2212 in Danger.
//
// The coin is the game's own icon (Item #1 "Gil", icon 65002), read through Kit.Init's ITextureProvider and looked up
// once per frame. Without a texture provider, or when the icon fails to load, the word "gil" in Muted takes its place;
// while it is still loading the coin's space is kept, so right-aligned columns do not jump.
//
//   Gil.Draw(12_500);                         // inline, like Ui.Text; works after SameLine
//   Gil.Draw(net, signed: true);              // +1,200 in Safe, −300 in Danger
//   Gil.DrawRight(dl, right, y, Gil.Format(v), Fg); // custom-drawn rows
//   table.GilRightText(r.Price);              // DataTable / SimpleTable cells
public static class Gil
{
    public const uint IconId = 65002;
    public const string Minus = "−";
    private const string FallbackWord = "gil";

    private enum IconState { Ready, Loading, Unavailable }

    private static ISharedImmediateTexture? _shared;
    private static int _frame = -1;
    private static IconState _state = IconState.Unavailable;
    private static IDalamudTextureWrap? _wrap;

    // ---------- text ----------

    // "", "+" or the minus sign for `amount`; "+" only when `signed`.
    public static string Sign(long amount, bool signed = false) => amount < 0 ? Minus : signed && amount > 0 ? "+" : "";

    // 1,234,567 (current culture group separators); −1,234 when negative; +1,234 when signed and positive.
    public static string Format(long amount, bool signed = false)
        => Sign(amount, signed) + Magnitude(amount).ToString("N0", CultureInfo.CurrentCulture);

    // 980 / 3,980 / 90.7k / 1.25M / 1.2B, with the same sign rules as Format: for tiles and summaries where the exact
    // figure is in a tooltip.
    public static string Compact(long amount, bool signed = false)
    {
        var a = Magnitude(amount);
        var digits = a >= 1_000_000_000 ? $"{a / 1e9:0.##}B"
            : a >= 1_000_000 ? $"{a / 1e6:0.##}M"
            : a >= 10_000 ? $"{a / 1e3:0.#}k"
            : a.ToString("N0", CultureInfo.CurrentCulture);
        return Sign(amount, signed) + digits;
    }

    // The color for `amount` under the rules above; `color` (0 = Fg) for plain and zero amounts.
    public static uint Color(long amount, bool signed = false, uint color = 0)
        => amount < 0 ? Danger : signed && amount > 0 ? Safe : color == 0 ? Fg : color;

    private static ulong Magnitude(long v) => v < 0 ? (ulong)(-(v + 1)) + 1UL : (ulong)v;

    // ---------- sizes (current font) ----------

    // Side of the coin: one text line of the current font.
    public static float IconSize => MathF.Round(ImGui.GetTextLineHeight());

    // Room between the figure and the coin.
    public static float IconGap => MathF.Round(S(3));

    // Width of what follows a figure: the gap and the coin, or a space and "gil" when the coin is unavailable.
    public static float UnitWidth
        => Icon(out _) == IconState.Unavailable ? ImGui.CalcTextSize(" " + FallbackWord).X : IconGap + IconSize;

    // Width of `text` followed by the coin, for exact right alignment.
    public static float Width(string text) => ImGui.CalcTextSize(text).X + UnitWidth;

    public static float Width(long amount, bool signed = false) => Width(Format(amount, signed));

    // ---------- draw-list variants ----------

    // Draws the coin (or "gil") for a text line of the current font whose top-left is `pos`. Returns its width.
    public static float DrawUnitAt(ImDrawListPtr dl, Vector2 pos)
    {
        switch (Icon(out var wrap))
        {
            case IconState.Ready:
            {
                var size = IconSize;
                var at = new Vector2(pos.X + IconGap, MathF.Round(pos.Y + (ImGui.GetTextLineHeight() - size) * 0.5f));
                dl.AddImage(wrap!.Handle, at, at + new Vector2(size, size), Vector2.Zero, Vector2.One, Fade(0xFFFFFFFFu));
                return IconGap + size;
            }
            case IconState.Loading:
                return IconGap + IconSize;
            default:
            {
                var word = " " + FallbackWord;
                dl.AddText(pos, Fade(Muted), word);
                return ImGui.CalcTextSize(word).X;
            }
        }
    }

    // Draws `text` then the coin, top-left at `pos`, in the current font. Returns the total width.
    public static float DrawAt(ImDrawListPtr dl, Vector2 pos, string text, uint color)
    {
        dl.AddText(pos, Fade(color), text);
        var w = ImGui.CalcTextSize(text).X;
        return w + DrawUnitAt(dl, new Vector2(pos.X + w, pos.Y));
    }

    public static float DrawAt(ImDrawListPtr dl, Vector2 pos, long amount, bool signed = false, uint color = 0)
        => DrawAt(dl, pos, Format(amount, signed), Color(amount, signed, color));

    // Draws `text` and the coin with the coin's right edge at `right`, top at `y` (like Ui.DrawTextRight).
    public static void DrawRight(ImDrawListPtr dl, float right, float y, string text, uint color)
        => DrawAt(dl, new Vector2(right - Width(text), y), text, color);

    public static void DrawRight(ImDrawListPtr dl, float right, float y, long amount, bool signed = false, uint color = 0)
        => DrawRight(dl, right, y, Format(amount, signed), Color(amount, signed, color));

    // ---------- widgets ----------

    // `text` and the coin at the cursor as one item (hover it for a tooltip), like Ui.Text; usable after SameLine.
    public static void Draw(string text, uint color)
    {
        ImGui.BeginGroup();
        Ui.Text(text, color);
        var min = ImGui.GetItemRectMin();
        var w = ImGui.CalcTextSize(text).X;
        ImGui.SameLine(0, 0);
        var unit = DrawUnitAt(ImGui.GetWindowDrawList(), new Vector2(min.X + w, min.Y));
        ImGui.Dummy(new Vector2(unit, ImGui.GetTextLineHeight()));
        ImGui.EndGroup();
    }

    public static void Draw(long amount, bool signed = false, uint color = 0)
        => Draw(Format(amount, signed), Color(amount, signed, color));

    // Just the coin at the cursor, sized to the current text line (e.g. before an input field).
    public static void DrawIcon()
    {
        var p = ImGui.GetCursorScreenPos();
        var size = IconSize;
        if (Icon(out var wrap) == IconState.Unavailable)
        {
            Ui.Text(FallbackWord, Muted);
            return;
        }
        if (wrap is not null)
        {
            ImGui.GetWindowDrawList().AddImage(wrap.Handle, p, p + new Vector2(size, size), Vector2.Zero, Vector2.One, Fade(0xFFFFFFFFu));
        }
        ImGui.Dummy(new Vector2(size, size));
    }

    // The coin texture for this frame (one lookup per frame, the wrap is never kept across frames).
    private static IconState Icon(out IDalamudTextureWrap? wrap)
    {
        var frame = ImGui.GetFrameCount();
        if (frame != _frame)
        {
            _frame = frame;
            _wrap = null;
            _state = IconState.Unavailable;
            if (Kit.Textures is { } textures)
            {
                try
                {
                    _shared ??= textures.GetFromGameIcon(new GameIconLookup(IconId));
                    _state = _shared.TryGetWrap(out var w, out var error) && w is not null ? IconState.Ready
                        : error is null ? IconState.Loading : IconState.Unavailable;
                    _wrap = _state == IconState.Ready ? w : null;
                }
                catch (Exception)
                {
                    _state = IconState.Unavailable;
                }
            }
        }
        wrap = _wrap;
        return _state;
    }
}
