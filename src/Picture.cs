using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Textures.TextureWraps;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

// Draws a picture (game art, a map crop, an icon) into a rectangle on the screen.
public delegate void PictureDrawer(ImDrawListPtr dl, Vector2 min, Vector2 max);

public enum Fit
{
    Cover,   // fills the box, cropping what overflows (banners, maps)
    Contain, // fits inside the box, keeping all of it (guide art, icons)
}

// Pictures: game art drawn with rounded corners, a fade into the surface below, a tag on top, a map pin. The plugin owns
// the textures (Dalamud's texture provider); the kit only places them.
public static class Picture
{
    // A game texture by icon id (an item or job icon, a duty or quest banner, a mount's guide art) as a drawer. Nothing
    // is drawn but the placeholder while it loads, or when the plugin gave Kit.Init no texture provider. `dim` draws
    // it faded: something not yours yet, or a later step.
    public static PictureDrawer Game(uint iconId, Fit fit = Fit.Cover, float rounding = 0f, float trim = 0f, float zoom = 1f, Vector2? focus = null,
        bool dim = false) => (dl, min, max) =>
    {
        Draw(dl, Wrap(iconId), min, max, rounding, fit, trim, zoom, focus, dim ? Dimmed : 0xFFFFFFFF);
    };

    // A game texture covering its box with a slow drift (a gentle zoom and pan over most of a minute, there and back):
    // a page's backdrop (BannerHead). Still when motion is off.
    public static PictureDrawer Drifting(uint iconId, float rounding = 0f, float trim = 0.01f, Vector2? focus = null) => (dl, min, max) =>
    {
        var t = Motion.Enabled ? 0.5f - 0.5f * MathF.Cos((float)(ImGui.GetTime() * MathF.Tau / 48.0)) : 0f;
        var f = focus ?? new Vector2(0.5f, 0.5f);
        Draw(dl, Wrap(iconId), min, max, rounding, Fit.Cover, trim, 1.02f + 0.05f * t, new Vector2(f.X + 0.04f * t, f.Y));
    };

    // Something with no wide picture of its own, filling a wide box the way a banner would: its icon (`icon`, drawn
    // `iconSize` px square, unscaled) floating gently on a soft glow in `glow` over the Nav ground, a shadow under it.
    // `x` and `y` place it (0..1 across and down the box). `dim` softens the glow and shadow (known only within a window
    // of time; pass the icon dimmed too). `rounding` (scaled) rounds the ground. Still when motion is off.
    public static PictureDrawer Floating(PictureDrawer icon, uint glow, float iconSize = 56f, float x = 0.5f, float y = 0.55f, bool dim = false,
        float rounding = 0f) =>
        (dl, min, max) =>
        {
            var w = max.X - min.X;
            var h = max.Y - min.Y;
            dl.AddRectFilled(min, max, Fade(Nav), rounding);
            var c = new Vector2(min.X + w * x, min.Y + h * y);
            var a = dim ? 0.5f : 1f;
            Gradient.Radial(dl, c, new Vector2(MathF.Max(w * 0.55f, h), h),
                [new Gradient.Stop(0f, Fade(WithAlpha(glow, 0.32f * a))), new Gradient.Stop(0.72f, Fade(WithAlpha(glow, 0f))), new Gradient.Stop(1f, Fade(WithAlpha(glow, 0f)))]);
            var bob = Motion.Enabled ? (MathF.Cos((float)(ImGui.GetTime() * MathF.Tau / 6.0)) - 1f) * S(2.5f) : 0f;
            var half = new Vector2(S(iconSize) * 0.5f);
            var at = c + new Vector2(0, bob);
            Gradient.Shadow(dl, c - half * 0.7f + new Vector2(0, half.Y * 0.6f), c + half * 0.7f + new Vector2(0, half.Y * 0.6f), half.X,
                Fade(Rgb(0x000000, 0.4f * a)), S(16));
            icon(dl, at - half, at + half);
        };

    // A game texture placed in its box at `width` x `height` (unscaled, fitted whole), its middle at `x` and `y` (0..1),
    // turned `degrees` (a card laid down at a slant), bobbing gently. `cutout` for art with no ground of its own (an
    // accessory, a mount): a soft shadow on the floor under it; else a card's shadow under its edges. Still when motion
    // is off. Draws nothing while it loads.
    public static PictureDrawer Placed(uint iconId, float width, float height, float degrees = 0f, bool cutout = false, float rounding = 0f,
        float x = 0.5f, float y = 0.5f, bool bob = true) => (dl, min, max) =>
    {
        var wrap = Wrap(iconId);
        if (wrap is null || wrap.Width == 0 || wrap.Height == 0)
        {
            return;
        }
        var box = new Vector2(S(width), S(height));
        var s = MathF.Min(box.X / wrap.Width, box.Y / wrap.Height);
        var size = new Vector2(wrap.Width, wrap.Height) * s;
        var dy = bob && Motion.Enabled ? (MathF.Cos((float)(ImGui.GetTime() * MathF.Tau / 6.0)) - 1f) * S(2) : 0f;
        var c = new Vector2(min.X + (max.X - min.X) * x, min.Y + (max.Y - min.Y) * y + dy);
        var half = size * 0.5f;
        if (cutout)
        {
            var foot = c + new Vector2(0, half.Y * 0.75f - dy);
            Gradient.Shadow(dl, foot - new Vector2(half.X * 0.6f, S(4)), foot + new Vector2(half.X * 0.6f, S(4)), S(8), Fade(Rgb(0x000000, 0.45f)), S(14));
        }
        else
        {
            Gradient.Shadow(dl, c - half * 0.92f, c + half * 0.92f, S(rounding), Fade(Rgb(0x000000, 0.55f)), S(14), new Vector2(0, S(8)));
        }
        Turned(dl, wrap, c, size, degrees, S(rounding));
    };

    // Up to three game icons fanned out like cards in a hand, each `size` px (unscaled): the first, the newest, raised in
    // the middle and in front, the others turned out to either side. For things that are only icons (achievements).
    public static PictureDrawer Fan(System.Collections.Generic.IReadOnlyList<uint> iconIds, float size = 50f, float spread = 12f, float rounding = 9f)
        => (dl, min, max) =>
    {
        var n = Math.Min(3, iconIds.Count);
        if (n == 0)
        {
            return;
        }
        var c = (min + max) * 0.5f;
        var side = S(size);
        var step = side - S(18);
        // back to front: the sides, then the middle
        int[] order = n switch { 1 => [0], 2 => [1, 0], _ => [1, 2, 0] };
        foreach (var i in order)
        {
            var slot = n == 1 ? 0 : n == 2 ? (i == 0 ? -0.5f : 0.5f) : i == 0 ? 0f : i == 1 ? -1f : 1f;
            var at = c + new Vector2(slot * step, i == 0 ? -S(6) : S(4));
            var half = new Vector2(side * 0.5f);
            Gradient.Shadow(dl, at - half * 0.9f, at + half * 0.9f, S(rounding), Fade(Rgb(0x000000, 0.6f)), S(12), new Vector2(0, S(6)));
            if (Wrap(iconIds[i]) is { } wrap)
            {
                Turned(dl, wrap, at, new Vector2(side), slot * spread, S(rounding));
            }
        }
    };

    // A small square picture for a list row: `icon` (`iconSize` px, unscaled) on a soft glow in `glow` over the Nav
    // ground, with a thin edge; `dashed` edge for something known only within a window of time.
    public static PictureDrawer OnGlow(PictureDrawer icon, uint glow, float iconSize = 34f, bool dashed = false, float rounding = 10f) => (dl, min, max) =>
    {
        var r = S(rounding);
        var c = (min + max) * 0.5f;
        dl.AddRectFilled(min, max, Fade(Nav), r);
        Gradient.Radial(dl, c + new Vector2(0, (max.Y - min.Y) * 0.05f), (max - min) * 0.7f,
            [new Gradient.Stop(0f, Fade(WithAlpha(glow, 0.3f))), new Gradient.Stop(1f, Fade(WithAlpha(glow, 0f)))]);
        if (dashed)
        {
            Ui.DrawDashedRect(dl, min, max, Stroke2, r);
        }
        else
        {
            dl.AddRect(min, max, Fade(Stroke2), r);
        }
        var half = new Vector2(S(iconSize) * 0.5f);
        icon(dl, c - half, c + half);
    };

    // A texture drawn `size` around `center`, turned `degrees`; rounded corners only when it isn't turned.
    private static void Turned(ImDrawListPtr dl, IDalamudTextureWrap wrap, Vector2 center, Vector2 size, float degrees, float rounding)
    {
        var half = size * 0.5f;
        if (MathF.Abs(degrees) < 0.01f)
        {
            dl.AddImageRounded(wrap.Handle, center - half, center + half, Vector2.Zero, Vector2.One, Fade(0xFFFFFFFF), rounding);
            return;
        }
        var a = degrees * MathF.PI / 180f;
        var (sin, cos) = MathF.SinCos(a);
        Vector2 Rot(float x, float y) => center + new Vector2(x * cos - y * sin, x * sin + y * cos);
        dl.AddImageQuad(wrap.Handle, Rot(-half.X, -half.Y), Rot(half.X, -half.Y), Rot(half.X, half.Y), Rot(-half.X, half.Y),
            new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1), Fade(0xFFFFFFFF));
    }

    // The tint for a dimmed picture: about 40 % strong and a little darker.
    public static readonly uint Dimmed = Rgb(0xb8bcc2, 0.42f);

    // The loaded texture of a game icon, or null while it loads.
    public static IDalamudTextureWrap? Wrap(uint iconId)
    {
        if (iconId == 0 || Kit.Textures is not { } textures)
        {
            return null;
        }
        return textures.TryGetFromGameIcon(new Dalamud.Interface.Textures.GameIconLookup(iconId), out var tex) && tex.TryGetWrap(out var wrap, out _)
            ? wrap : null;
    }

    // An icon drawer (a list row's square) from a picture drawer.
    public static IconDrawer AsIcon(PictureDrawer picture) => (dl, pos, size) => picture(dl, pos, pos + new Vector2(size, size));

    // A panel's picture header, drawn edge to edge across the top of the card it is the first thing in: the picture
    // (`height` px) fading into the card below it, and a tag on it ("Alliance raid", "This week"). The cursor moves to
    // just under the picture, less `overlap` so a title can sit on the fade.
    public static void Header(string id, float height, PictureDrawer? picture, string? tag = null, float overlap = 0f)
    {
        var win = ImGui.GetWindowPos();
        // where content starts on screen (inside the padding, scrolled). The window's own padding comes from it, not
        // from the style: Card.Begin pops its padding after BeginChild, so style.WindowPadding is the parent's.
        var start = win + ImGui.GetCursorStartPos();
        var padX = start.X - win.X + ImGui.GetScrollX();
        // the right edge stops at a vertical scrollbar (the content region's right end plus the padding), or the
        // picture covers it
        var w = ImGui.GetWindowContentRegionMax().X + padX;
        // a lift card moves its content up by its lift (the cursor starts above the padding): the picture rises with
        // the card's box; a scrolled body scrolls it away with the rest
        var scroll = ImGui.GetScrollY();
        var lift = Math.Clamp(ImGui.GetCursorScreenPos().Y - start.Y, -S(Card.LiftOffset + 1), 0f);
        var appear = Motion.Appear(id + "##in");
        var min = new Vector2(win.X, win.Y - scroll + lift);
        var max = min + new Vector2(w, S(height));
        var dl = ImGui.GetWindowDrawList();
        // not clipped to the padding, but never past the window (a scrolled picture must not draw above it)
        dl.PushClipRect(new Vector2(min.X, MathF.Max(min.Y, win.Y + lift)), new Vector2(max.X, MathF.Min(max.Y, win.Y + ImGui.GetWindowHeight())), false);
        var r = S(Card.Radius);
        if (picture is not null)
        {
            picture(dl, min, max);
            if (appear < 1f)
            {
                dl.AddRectFilled(min, max, Fade(WithAlpha(Frame, 1f - appear)));
            }
        }
        else
        {
            Placeholder(dl, min, max, r, ImDrawFlags.RoundCornersTop);
        }
        // the picture's own rounding (pass Card.Radius) shapes the top corners; the fade hides the bottom ones
        FadeBottom(dl, min, max, Frame, 0.35f);
        if (tag is { Length: > 0 })
        {
            Tag(dl, min + new Vector2(padX, S(Space.Md + 2)), tag, maxWidth: w - padX * 2);
        }
        dl.PopClipRect();
        var y = S(height) - S(overlap);
        ImGui.SetCursorScreenPos(new Vector2(start.X, min.Y + y));
        ImGui.Dummy(new Vector2(1, 0));
    }

    // A panel's showcase: the thing's art (contained, floating gently, on a soft glow in `glow`), centered, with a small
    // caps caption under it ("Mount", "This week").
    public static void Showcase(string id, float artSize, PictureDrawer? art, uint glow, string? caption = null)
    {
        var w = ImGui.GetContentRegionAvail().X;
        var p = ImGui.GetCursorScreenPos();
        var dl = ImGui.GetWindowDrawList();
        var size = S(artSize);
        float capH = 0;
        if (caption is { Length: > 0 })
        {
            using (Fonts.PushSmallStrong())
            {
                capH = ImGui.GetTextLineHeight() + S(Space.Sm);
            }
        }
        var h = size + S(Space.Lg) + capH;
        var c = new Vector2(p.X + w * 0.5f, p.Y + S(Space.Sm) + size * 0.5f);
        var reach = MathF.Max(size * 1.1f, S(110));
        Gradient.Radial(dl, c, new Vector2(reach * 1.4f, reach), [new Gradient.Stop(0f, Fade(WithAlpha(glow, 0.22f))), new Gradient.Stop(1f, Fade(WithAlpha(glow, 0f)))]);
        var appear = Motion.Appear(id + "##in");
        var bob = Motion.Enabled ? MathF.Sin((float)(ImGui.GetTime() * 1.05)) * S(3) : 0f;
        var scale = 0.85f + 0.15f * appear;
        var half = new Vector2(size, size) * 0.5f * scale;
        var at = c + new Vector2(0, bob);
        Gradient.Shadow(dl, at - half * 0.7f + new Vector2(0, half.Y * 0.6f), at + half * 0.7f + new Vector2(0, half.Y * 0.6f), half.X, Fade(Rgb(0x000000, 0.35f * appear)), S(16));
        if (art is not null)
        {
            art(dl, at - half, at + half);
        }
        else
        {
            Placeholder(dl, at - half, at + half, S(12));
        }
        if (capH > 0)
        {
            using (Fonts.PushSmallStrong())
            {
                var text = caption!.ToUpperInvariant();
                var ts = ImGui.CalcTextSize(text);
                dl.AddText(new Vector2(p.X + (w - ts.X) * 0.5f, p.Y + S(Space.Sm) + size + S(Space.Sm)), Fade(Muted), text);
            }
        }
        ImGui.Dummy(new Vector2(w, h));
    }


    // `wrap` into [min, max]. Cover crops around `focus` (0..1 in the texture); `trim` drops a border baked into the art
    // (a fraction of each side, e.g. 0.01 for the white edge on quest and duty banners); `zoom` > 1 crops closer.
    public static void Draw(ImDrawListPtr dl, IDalamudTextureWrap? wrap, Vector2 min, Vector2 max, float rounding = 0f, Fit fit = Fit.Cover,
        float trim = 0f, float zoom = 1f, Vector2? focus = null, uint tint = 0xFFFFFFFF, ImDrawFlags corners = ImDrawFlags.RoundCornersAll)
    {
        if (wrap is null || wrap.Width == 0 || wrap.Height == 0)
        {
            Placeholder(dl, min, max, rounding, corners);
            return;
        }
        var uv0 = new Vector2(trim, trim);
        var uv1 = new Vector2(1f - trim, 1f - trim);
        var box = max - min;
        var tex = new Vector2(wrap.Width, wrap.Height) * (uv1 - uv0);
        if (fit == Fit.Contain)
        {
            var s = MathF.Min(box.X / tex.X, box.Y / tex.Y);
            var size = tex * s;
            var at = min + (box - size) * 0.5f;
            dl.AddImageRounded(wrap.Handle, at, at + size, uv0, uv1, Fade(tint), rounding, corners);
            return;
        }
        // cover: the part of the texture with the box's aspect, `zoom` times smaller, centered on `focus`
        var aspectBox = box.X / MathF.Max(1f, box.Y);
        var aspectTex = tex.X / MathF.Max(1f, tex.Y);
        var span = (uv1 - uv0) / MathF.Max(1f, zoom);
        if (aspectTex > aspectBox)
        {
            span.X *= aspectBox / aspectTex;
        }
        else
        {
            span.Y *= aspectTex / aspectBox;
        }
        var f = focus ?? new Vector2(0.5f, 0.5f);
        var c = uv0 + (uv1 - uv0) * f;
        var a = Vector2.Clamp(c - span * 0.5f, uv0, uv1 - span);
        dl.AddImageRounded(wrap.Handle, min, max, a, a + span, Fade(tint), rounding, corners);
    }

    // A texture region (uv0..uv1 already chosen by the caller, e.g. a map crop) with rounded corners.
    public static void Region(ImDrawListPtr dl, IDalamudTextureWrap? wrap, Vector2 min, Vector2 max, Vector2 uv0, Vector2 uv1, float rounding = 0f,
        ImDrawFlags corners = ImDrawFlags.RoundCornersAll)
    {
        if (wrap is null)
        {
            Placeholder(dl, min, max, rounding, corners);
            return;
        }
        dl.AddImageRounded(wrap.Handle, min, max, uv0, uv1, Fade(0xFFFFFFFF), rounding, corners);
    }

    // While a texture loads, or when there is none: the inset surface with a faint picture glyph.
    public static void Placeholder(ImDrawListPtr dl, Vector2 min, Vector2 max, float rounding = 0f, ImDrawFlags corners = ImDrawFlags.RoundCornersAll)
    {
        dl.AddRectFilled(min, max, Fade(Inset), rounding, corners);
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            var glyph = FontAwesomeIcon.Image.ToIconString();
            var gs = ImGui.CalcTextSize(glyph);
            if (gs.X < max.X - min.X && gs.Y < max.Y - min.Y)
            {
                dl.AddText((min + max - gs) * 0.5f, Fade(Faint), glyph);
            }
        }
    }

    // A fade from clear (at `from`, 0..1 down the box) into `color` at the bottom: art melting into the card below it.
    public static void FadeBottom(ImDrawListPtr dl, Vector2 min, Vector2 max, uint color, float from = 0.45f)
    {
        var top = min.Y + (max.Y - min.Y) * from;
        Gradient.Vertical(dl, new Vector2(min.X, top), max, Fade(WithAlpha(color, 0f)), Fade(color));
    }

    // A small dark pill laid on a picture ("Trial", "Solution Nine · 8.7, 13.5"). Returns its width. `maxWidth` (scaled,
    // 0 = none) ends a tag too long for its picture in "…", so it never runs past the picture's edge.
    public static float Tag(ImDrawListPtr dl, Vector2 at, string text, bool alignRight = false, bool alignBottom = false, float maxWidth = 0f)
    {
        using (Fonts.PushSmallStrong())
        {
            if (maxWidth > 0)
            {
                text = Ui.Fit(text, MathF.Max(0f, maxWidth - S(20)));
            }
            var ts = ImGui.CalcTextSize(text);
            var size = new Vector2(ts.X + S(20), ts.Y + S(8));
            var p = new Vector2(alignRight ? at.X - size.X : at.X, alignBottom ? at.Y - size.Y : at.Y);
            dl.AddRectFilled(p, p + size, Fade(Rgb(0x080c12, 0.78f)), size.Y * 0.5f);
            dl.AddText(p + new Vector2(S(10), S(4)), Fade(Fg), text);
            return size.X;
        }
    }

    // A place marker: a Warn-colored dot with a ring that pulses outward (still when motion is reduced).
    public static void Pin(ImDrawListPtr dl, Vector2 at, uint color = 0)
    {
        var c = color == 0 ? Warn : color;
        var t = Motion.Pulse();
        if (Motion.Enabled)
        {
            dl.AddCircle(at, S(7) + S(10) * t, Fade(WithAlpha(c, 1f - t)), 0, S(2));
        }
        dl.AddCircleFilled(at, S(9.5f), Fade(Rgb(0x0b1016, 0.8f)));
        dl.AddCircleFilled(at, S(7), Fade(c));
    }
}

// A card with a picture on top: a source (the duty with its banner, a trader with a map crop), a step, a place. The
// picture fades into the card; a tag sits on it; under it a title with an optional badge on the right and one muted line.
// Lifts on hover; selected draws the accent edge. Returns true when clicked.
public static class PictureCard
{
    public static float Height(float pictureHeight) => pictureHeight + S(Space.Md) * 2 + S(40);

    public static bool Draw(string id, Vector2 size, float pictureHeight, PictureDrawer? picture, string? tag, string title, string? line,
        string? badge = null, Tone badgeTone = Tone.Neutral, bool selected = false, bool badgeDashed = false)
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
        var appear = Motion.Appear(id + "##in");
        var min = p - new Vector2(0, S(Card.LiftOffset + 1) * t - (1f - appear) * S(Motion.EnterOffset));
        var max = min + size;
        var r = S(Card.Radius + 4);
        if (t > 0.01f)
        {
            Gradient.Shadow(dl, min, max, r, Fade(Rgb(0x000000, 0.4f * t)), S(18), new Vector2(0, S(9) * t));
        }
        dl.AddRectFilled(min, max, Fade(Window), r);

        var picMax = new Vector2(max.X, min.Y + pictureHeight);
        if (picture is not null)
        {
            dl.PushClipRect(min, picMax, true);
            picture(dl, min, picMax);
            dl.PopClipRect();
        }
        else
        {
            Picture.Placeholder(dl, min, picMax, r, ImDrawFlags.RoundCornersTop);
        }
        Picture.FadeBottom(dl, min, picMax, Window, 0.5f);
        if (tag is { Length: > 0 })
        {
            Picture.Tag(dl, min + new Vector2(S(Space.Md), S(Space.Md)), tag, maxWidth: size.X - S(Space.Md) * 2);
        }

        var pad = S(Space.Md + 2);
        var y = picMax.Y + S(Space.Md);
        var right = max.X - pad;
        if (badge is { Length: > 0 })
        {
            float bw;
            using (Fonts.PushSmallStrong())
            {
                bw = ImGui.CalcTextSize(badge).X + S(16);
            }
            if (badgeDashed)
            {
                Badge.DrawDashedAt(dl, new Vector2(right - bw, y), badge, roomy: true);
            }
            else
            {
                Badge.DrawAt(dl, new Vector2(right - bw, y), badge, badgeTone, roomy: true);
            }
            right -= bw + S(Space.Sm);
        }
        using (Fonts.PushStrong())
        {
            dl.AddText(new Vector2(min.X + pad, y + S(1)), Fade(Fg), Ui.Fit(title, right - min.X - pad));
            y += ImGui.GetTextLineHeight() + S(Space.Xs);
        }
        if (line is { Length: > 0 })
        {
            using (Fonts.PushSmall())
            {
                dl.AddText(new Vector2(min.X + pad, y), Fade(Muted), Ui.Fit(line, max.X - min.X - pad * 2));
            }
        }

        if (selected)
        {
            dl.AddRect(min, max, Fade(Accent), r, ImDrawFlags.None, S(1.5f));
            dl.AddRect(min - new Vector2(S(3)), max + new Vector2(S(3)), Fade(WithAlpha(Accent, 0.18f)), r + S(3), ImDrawFlags.None, S(3));
        }
        else
        {
            dl.AddRect(min, max, Fade(t > 0.01f ? WithAlpha(AccentText, 0.25f * t + 0.0f) : Stroke), r);
        }
        return clicked;
    }

    // A card for something worked toward (a goal): the picture on top (`pictureHeight` px, unscaled) fading into the
    // card, a tag on it at the left and a state pill at the right (only when there is a state to say: "ready"); at the
    // foot the title, one muted line, and a meter (`fill` 0..1, in `fillColor` or the accent) with its figure ("2/4").
    // Lifts on hover; selected draws the accent edge. Rises in. Returns true when clicked.
    public static bool Meter(string id, Vector2 size, float pictureHeight, PictureDrawer? picture, string? tag, string? pill, Tone pillTone,
        string title, string? line, float fill, string? figure, bool selected = false, uint fillColor = 0)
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
        var appear = Motion.Appear(id + "##in");
        var min = p - new Vector2(0, S(3) * t - (1f - appear) * S(Motion.EnterOffset));
        var max = min + size;
        var r = S(Card.Radius + 6);
        if (t > 0.01f)
        {
            Gradient.Shadow(dl, min, max, r, Fade(Rgb(0x000000, 0.45f * t)), S(18), new Vector2(0, S(10) * t));
        }
        dl.AddRectFilled(min, max, Fade(Frame), r);

        var picMax = new Vector2(max.X, min.Y + S(pictureHeight));
        dl.AddRectFilled(min, picMax, Fade(Nav), r, ImDrawFlags.RoundCornersTop);
        if (picture is not null)
        {
            dl.PushClipRect(min, picMax, true);
            picture(dl, min, picMax);
            dl.PopClipRect();
        }
        else
        {
            Picture.Placeholder(dl, min, picMax, r, ImDrawFlags.RoundCornersTop);
        }
        Picture.FadeBottom(dl, min, picMax, Frame, 0.35f);
        var pillW = 0f;
        if (pill is { Length: > 0 })
        {
            using (Fonts.PushSmallStrong())
            {
                pillW = ImGui.CalcTextSize(pill).X + S(16);
            }
            Badge.DrawAt(dl, new Vector2(max.X - S(Space.Md) - pillW, min.Y + S(Space.Sm + 2)), pill, pillTone, roomy: true);
        }
        if (tag is { Length: > 0 })
        {
            Picture.Tag(dl, min + new Vector2(S(Space.Md + 2), S(Space.Md)), tag, maxWidth: size.X - S(Space.Md + 2) * 2 - (pillW > 0 ? pillW + S(Space.Sm) : 0));
        }

        // the body sits on the card's foot: title, line, meter
        var pad = S(Space.Lg + 2);
        var textW = size.X - pad * 2;
        float strongH, smallH, monoH;
        using (Fonts.PushStrong())
        {
            strongH = ImGui.GetTextLineHeight();
        }
        using (Fonts.PushSmall())
        {
            smallH = ImGui.GetTextLineHeight();
        }
        using (Fonts.PushMono())
        {
            monoH = ImGui.GetTextLineHeight();
        }
        var gap = S(7);
        var hasLine = line is { Length: > 0 };
        var y = max.Y - S(Space.Md + 2) - monoH - gap - (hasLine ? smallH + gap : 0) - strongH;
        using (Fonts.PushStrong())
        {
            dl.AddText(new Vector2(min.X + pad, y), Fade(Fg), Ui.Fit(title, textW));
        }
        y += strongH + gap;
        if (hasLine)
        {
            using (Fonts.PushSmall())
            {
                dl.AddText(new Vector2(min.X + pad, y), Fade(Muted), Ui.Fit(line!, textW));
            }
            y += smallH + gap;
        }
        Charts.DrawMeterValue(dl, new Vector2(min.X + pad, y), textW, fill, fillColor == 0 ? Accent : fillColor, figure ?? "", Fg);

        if (selected)
        {
            dl.AddRect(min, max, Fade(Accent), r, ImDrawFlags.None, S(1.5f));
            dl.AddRect(min - new Vector2(S(3)), max + new Vector2(S(3)), Fade(WithAlpha(Accent, 0.18f)), r + S(3), ImDrawFlags.None, S(3));
        }
        else
        {
            dl.AddRect(min, max, Fade(t > 0.01f ? WithAlpha(AccentText, 0.24f * t) : CardBorder), r);
        }
        return clicked;
    }
}

// A page's hero: a wide panel with the item's art on the left (contained, floating gently, on a soft glow in `glow`)
// and the caller's content to its right. Dispose to close it.
//
//   using (Hero.Begin("##hero", new Vector2(w, S(272)), art, Look.Peach)) { ...title, badges, figures... }
public static class Hero
{
    public static Scope Begin(string id, Vector2 size, PictureDrawer? art, uint glow, float artSize = 0f)
    {
        var p = ImGui.GetCursorScreenPos();
        var w = size.X > 0 ? size.X : ImGui.GetContentRegionAvail().X;
        var h = size.Y;
        var dl = ImGui.GetWindowDrawList();
        var appear = Motion.Appear(id + "##in");
        var r = S(Card.Radius + 8);
        var min = p + new Vector2(0, (1f - appear) * S(Motion.EnterOffset));
        var max = min + new Vector2(w, h);
        dl.AddRectFilled(min, max, Fade(Popup), r);
        dl.PushClipRect(min, max, true);
        var artBox = artSize > 0 ? artSize : h - S(Space.Lg) * 2;
        var artCenter = min + new Vector2(S(Space.Lg) + artBox * 0.5f, h * 0.5f);
        Gradient.CornerGlow(dl, min, max, Fade(WithAlpha(glow, 0.22f)), r, 0.55f);
        dl.PopClipRect();
        dl.AddRect(min, max, Fade(Stroke), r);
        if (art is not null)
        {
            var bob = Motion.Enabled ? MathF.Sin((float)(ImGui.GetTime() * 1.05)) * S(4) : 0f;
            var a0 = artCenter - new Vector2(artBox * 0.5f, artBox * 0.5f - bob);
            art(dl, a0, a0 + new Vector2(artBox, artBox));
        }
        ImGui.Dummy(new Vector2(w, h));
        var after = ImGui.GetCursorScreenPos();
        // content: a group to the right of the art, vertically centered by the caller
        ImGui.SetCursorScreenPos(new Vector2(min.X + S(Space.Lg) + artBox + S(Space.Xl + 4), min.Y + S(Space.Lg)));
        ImGui.BeginGroup();
        return new Scope(after);
    }

    public readonly struct Scope(Vector2 after) : IDisposable
    {
        public void Dispose()
        {
            ImGui.EndGroup();
            ImGui.SetCursorScreenPos(after);
            ImGui.Dummy(Vector2.Zero);
        }
    }
}

// A row with a wide thumbnail (a quest banner, a duty banner): a step marker, the picture, a title over a muted line.
// Later steps draw their picture dimmed. Hover and selection use RowLook. Returns true when clicked.
public static class PictureRow
{
    public static float Height => S(52);

    // `thumbSize` (unscaled) changes the picture's box from 96 x 31; `height` (unscaled) the row's from 52. `rightColor`
    // colours the right-hand text ("you tick"), `rightTooltip` explains it on hover. `divider` draws a hairline on top
    // (a stepper's rows). `rightMono` sets the right-hand text in Mono (a time).
    public static bool Draw(string id, bool selected, StepState? state, PictureDrawer? thumb, string title, string? sub = null, string? right = null,
        Vector2? thumbSize = null, uint rightColor = 0, string? rightTooltip = null, float height = 0f, bool divider = false, bool rightMono = false)
    {
        var w = ImGui.GetContentRegionAvail().X;
        var h = height > 0 ? S(height) : Height;
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, new Vector2(w, h));
        var hovered = ImGui.IsItemHovered();
        var dl = ImGui.GetWindowDrawList();
        var hover = Motion.Follow(id + "##hover", hovered ? 1f : 0f);
        if (selected)
        {
            RowLook.Selected(dl, p, p + new Vector2(w, h));
        }
        else if (hover > 0.01f)
        {
            RowLook.Hovered(dl, p, p + new Vector2(w, h), hover);
        }
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
        if (divider)
        {
            dl.AddLine(p, p + new Vector2(w, 0), Fade(Rgb(0xffffff, 0.05f)));
        }
        var x = p.X + S(Space.Sm + 2);
        var cy = p.Y + h * 0.5f;
        if (state is { } s)
        {
            Marker(dl, new Vector2(x + S(11), cy), s);
            x += S(22) + S(Space.Md);
        }
        var tw = S(thumbSize?.X ?? 96);
        var th = S(thumbSize?.Y ?? 31);
        if (thumb is not null)
        {
            var t0 = new Vector2(x, cy - th * 0.5f);
            dl.PushClipRect(t0, t0 + new Vector2(tw, th), true);
            thumb(dl, t0, t0 + new Vector2(tw, th));
            dl.PopClipRect();
            if (state is StepState.Next)
            {
                dl.AddRectFilled(t0, t0 + new Vector2(tw, th), Fade(Rgb(0x0e141b, 0.55f)), S(7));
            }
            x += tw + S(Space.Md);
        }
        var rightEdge = p.X + w - S(Space.Md);
        if (right is { Length: > 0 })
        {
            using (rightMono ? Fonts.PushMono() : Fonts.PushSmall())
            {
                var rs = ImGui.CalcTextSize(right);
                var rp = new Vector2(rightEdge - rs.X, cy - ImGui.GetTextLineHeight() * 0.5f);
                dl.AddText(rp, Fade(rightColor == 0 ? Muted : rightColor), right);
                if (hovered && rightTooltip is { Length: > 0 } && ImGui.IsMouseHoveringRect(rp - new Vector2(S(4)), rp + rs + new Vector2(S(4))))
                {
                    Ui.Tooltip(rightTooltip);
                }
                rightEdge -= rs.X + S(Space.Md);
            }
        }
        var textW = MathF.Max(0, rightEdge - x);
        float bodyH = ImGui.GetTextLineHeight(), smallH;
        using (Fonts.PushSmall())
        {
            smallH = ImGui.GetTextLineHeight();
        }
        var hasSub = sub is { Length: > 0 };
        var top = p.Y + (h - bodyH - (hasSub ? smallH + S(2) : 0)) * 0.5f;
        dl.AddText(new Vector2(x, top), Fade(state is StepState.Next ? Fg2 : Fg), Ui.Fit(title, textW));
        if (hasSub)
        {
            using (Fonts.PushSmall())
            {
                dl.AddText(new Vector2(x, top + bodyH + S(2)), Fade(Muted), Ui.Fit(sub!, textW));
            }
        }
        return clicked;
    }

    // A row for something wanted: a square picture (`thumbSize`, unscaled), the title with a state pill at the end of its
    // line, and a muted line under it that wraps to two lines (where it comes from). Its height follows the text; the
    // hover moves it a little to the right. Returns true when clicked.
    public static bool Pill(string id, PictureDrawer? thumb, string title, string? pill, Tone tone, string? sub = null, float thumbSize = 44f)
    {
        var w = ImGui.GetContentRegionAvail().X;
        var pad = new Vector2(S(8), S(7));
        var ts = S(thumbSize);
        var x0 = pad.X + (thumb is null ? 0 : ts + S(12));
        var textW = MathF.Max(0, w - x0 - pad.X);
        float bodyH = ImGui.GetTextLineHeight(), smallH;
        System.Collections.Generic.List<string> lines = [];
        using (Fonts.PushSmall())
        {
            smallH = ImGui.GetTextLineHeight();
            if (sub is { Length: > 0 })
            {
                lines = Ui.WrapLines(sub, textW);
                if (lines.Count > 2)
                {
                    lines = [lines[0], Ui.Fit(string.Join(" ", lines.GetRange(1, lines.Count - 1)), textW)];
                }
            }
        }
        var pillH = pill is { Length: > 0 } ? Badge.HeightAt(true) : 0f;
        var lineH = MathF.Max(bodyH, pillH);
        var textH = lineH + (lines.Count > 0 ? S(3) + lines.Count * smallH : 0);
        var h = MathF.Max(ts, textH) + pad.Y * 2;
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, new Vector2(w, h));
        var hovered = ImGui.IsItemHovered();
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
        var dl = ImGui.GetWindowDrawList();
        var t = Motion.Follow(id + "##hover", hovered ? 1f : 0f);
        if (t > 0.01f)
        {
            dl.AddRectFilled(p, p + new Vector2(w, h), Fade(Rgb(0xffffff, 0.035f * t)), S(10));
        }
        var o = p + new Vector2(S(2) * t, 0);
        if (thumb is not null)
        {
            var t0 = o + new Vector2(pad.X, (h - ts) * 0.5f);
            dl.PushClipRect(t0, t0 + new Vector2(ts), true);
            thumb(dl, t0, t0 + new Vector2(ts));
            dl.PopClipRect();
        }
        var x = o.X + x0;
        var top = o.Y + (h - textH) * 0.5f;
        var right = o.X + w - pad.X;
        if (pill is { Length: > 0 })
        {
            float bw;
            using (Fonts.PushSmallStrong())
            {
                bw = ImGui.CalcTextSize(pill).X + S(16);
            }
            Badge.DrawAt(dl, new Vector2(right - bw, top + (lineH - pillH) * 0.5f), pill, tone, roomy: true);
            right -= bw + S(8);
        }
        dl.AddText(new Vector2(x, top + (lineH - bodyH) * 0.5f), Fade(Fg), Ui.Fit(title, MathF.Max(0, right - x)));
        using (Fonts.PushSmall())
        {
            for (var i = 0; i < lines.Count; i++)
            {
                dl.AddText(new Vector2(x, top + lineH + S(3) + i * smallH), Fade(Muted), lines[i]);
            }
        }
        return clicked;
    }

    // A round step marker: done (a check on Safe), current (the accent with a halo), next (an outline), unknown (dashed).
    public static void Marker(ImDrawListPtr dl, Vector2 c, StepState state)
    {
        var r = S(11);
        switch (state)
        {
            case StepState.Done:
                dl.AddCircleFilled(c, r, Fade(WithAlpha(Safe, 0.16f)));
                Glyph(dl, c, FontAwesomeIcon.Check, Safe);
                break;
            case StepState.Current:
                dl.AddCircleFilled(c, r + S(4), Fade(WithAlpha(Accent, 0.2f)));
                dl.AddCircleFilled(c, r, Fade(Accent));
                break;
            case StepState.Unknown:
                for (var i = 0; i < 12; i += 2)
                {
                    dl.PathArcTo(c, r, MathF.Tau * i / 12f, MathF.Tau * (i + 1) / 12f, 4);
                    dl.PathStroke(Fade(WithAlpha(Fg, 0.4f)), ImDrawFlags.None, S(1.5f));
                }
                break;
            case StepState.Failed:
                dl.AddCircleFilled(c, r, Fade(WithAlpha(Danger, 0.16f)));
                Glyph(dl, c, FontAwesomeIcon.Times, Danger);
                break;
            default:
                dl.AddCircle(c, r, Fade(Stroke2), 0, S(1));
                break;
        }
    }

    private static void Glyph(ImDrawListPtr dl, Vector2 c, FontAwesomeIcon glyph, uint color)
    {
        using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
        {
            var text = glyph.ToIconString();
            var scale = 0.7f;
            var gs = ImGui.CalcTextSize(text) * scale;
            dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * scale, c - gs * 0.5f, Fade(color), text);
        }
    }
}

// A row on a soft tile (a way to get something, a requirement): a picture (a square icon, or a wide banner when
// `pictureWidth` is wider), a title over one muted line, and a state pill on the right. 56 px; brightens on hover.
// Returns true when clicked; ImGui.IsItemHovered() after the call is the row's hover (for a tooltip).
public static class TileRow
{
    public static float Height => S(56);

    public static bool Draw(string id, PictureDrawer? picture, string title, string? line = null, string? badge = null, Tone badgeTone = Tone.Neutral,
        bool badgeDashed = false, float pictureWidth = 40f, float pictureHeight = 40f, bool dim = false)
    {
        var w = ImGui.GetContentRegionAvail().X;
        var h = Height;
        var p = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, new Vector2(w, h));
        var hovered = ImGui.IsItemHovered();
        var dl = ImGui.GetWindowDrawList();
        var t = Motion.Follow(id + "##hover", hovered ? 1f : 0f);
        var r = S(12);
        dl.AddRectFilled(p, p + new Vector2(w, h), Fade(Rgb(0xffffff, 0.03f + 0.025f * t)), r);
        dl.AddRect(p, p + new Vector2(w, h), Fade(Rgb(0xffffff, 0.05f + 0.05f * t)), r);
        var pad = S(Space.Sm);
        var size = new Vector2(S(pictureWidth), S(pictureHeight));
        var pmin = new Vector2(p.X + pad, p.Y + (h - size.Y) * 0.5f);
        if (picture is not null)
        {
            dl.PushClipRect(pmin, pmin + size, true);
            picture(dl, pmin, pmin + size);
            dl.PopClipRect();
            if (dim)
            {
                dl.AddRectFilled(pmin, pmin + size, Fade(WithAlpha(Window, 0.5f)), S(8));
            }
        }
        var x = pmin.X + (picture is null ? 0 : size.X + S(Space.Md));
        var right = p.X + w - S(Space.Md);
        if (badge is { Length: > 0 })
        {
            float bw;
            using (Fonts.PushSmallStrong())
            {
                bw = ImGui.CalcTextSize(badge).X + S(16);
            }
            var bh = Badge.HeightAt(true);
            var at = new Vector2(right - bw, p.Y + (h - bh) * 0.5f);
            if (badgeDashed)
            {
                Badge.DrawDashedAt(dl, at, badge, roomy: true);
            }
            else
            {
                Badge.DrawAt(dl, at, badge, badgeTone, roomy: true);
            }
            right -= bw + S(Space.Md);
        }
        var textW = MathF.Max(0, right - x);
        float bodyH = ImGui.GetTextLineHeight(), smallH;
        using (Fonts.PushSmall())
        {
            smallH = ImGui.GetTextLineHeight();
        }
        var hasLine = line is { Length: > 0 };
        var top = p.Y + (h - bodyH - (hasLine ? smallH + S(2) : 0)) * 0.5f;
        dl.AddText(new Vector2(x, top), Fade(Fg), Ui.Fit(title, textW));
        if (hasLine)
        {
            using (Fonts.PushSmall())
            {
                dl.AddText(new Vector2(x, top + bodyH + S(2)), Fade(Muted), Ui.Fit(line!, textW));
            }
        }
        return clicked;
    }
}
