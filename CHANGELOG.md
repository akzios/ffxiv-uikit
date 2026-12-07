# Changelog

The kit is consumed as a git submodule pinned to a commit or a release tag.

## Unreleased

## v0.37.0 (2026-12-07)

- `Shelf`: a group's shelf: a picture column (the group's art on a glow in its tint, fading into the card), the group's
  name, a caption and a figure on one line, then its cells side by side in equal columns: a one-line name, a Mono count
  with a note ("+4") and a percentage over a meter, or a dashed note for what can't be read yet. Cells lift on hover;
  the shelf rises in. `ShelfCell` describes a cell; `Shelf.MinHeight` the least height it needs.
- `Picture.Placed`: a game texture fitted into a box at a size, turned a few degrees (a card laid down), bobbing gently,
  with a floor shadow (`cutout` art) or a card's shadow.
- `Picture.Fan`: up to three icons fanned out like cards in a hand, the newest raised in the middle.
- `Picture.OnGlow`: a small square picture for a row: an icon on a glow in its tint, with a solid or dashed edge.
- `PictureRow.Pill`: a row with a square picture, the title with a state pill at the end of its line, and a muted line
  under it that wraps to two lines.
- `PictureRow.Draw` takes `rightMono` (a time on the right in Mono). `Figure` takes a `Tooltip`, shown on hover in
  `PageHead`.

## v0.36.0 (2026-12-07)

- `PictureCard.Meter`: a card for something worked toward: the picture fading into the card with a tag and an
  optional state pill on it, then the title, one muted line and a meter with its figure. Lifts on hover, rises in.
- `Picture.Floating`: an icon floating gently on a soft glow over the Nav ground, filling a wide box the way a banner
  would (placed with `x` and `y`, softer when `dim`, rounded ground).
- `Timeline.Month`, `Timeline.PictureRow`, `Timeline.Milestone`, `Timeline.Near` and `Timeline.Dot`: a picture
  timeline (a month heading with a rule; rows with a wide picture, dashed for a window; a milestone as a card with its
  banner; a short "around this moment" list), the rail's dot shaped by how sure the time is and coloured by kind.
- `StoryHead` and `HeadPill`: an entry's head on its own page: its picture across a wide panel with pills, the title
  and when in Mono; the edge dashed (a window of time) or dotted (a date from elsewhere).
- `PictureRow.Draw` takes an optional thumbnail size, row height, divider, and a colour and tooltip for the right text.
- `FilmTile.Draw` takes an optional edge colour and a Mono line.
- `Badge.Draw(text, color)`: a badge in an app's own tint. `Ui.DrawDottedRect`: a dotted rounded outline.

## v0.35.0 (2026-12-07)

- `BannerHead`: a page head drawn on a picture: the picture covers a wide rounded panel, darkened from the left and the
  foot; a tag, an avatar, the title and one line; up to two figures on glass at the right that open something.
- `FilmTile`: a picture tile for a strip ("Lately"): a wide rounded picture, a title and one muted line; dashed for
  something known only within a window of time. Lifts on hover.
- `Picture.Drifting`: a game texture covering its box with a slow zoom and pan, still when motion is off.
- `PageHead.Tile` takes an optional surface and edge colour (glass on a picture).

## v0.34.0 (2026-12-07)

- `AreaCard`: a card that opens one area of a home page: a picture header with a tag (and an optional overlay), the
  title with a figure, a meter of one or more `MeterPart`s (with an optional legend), a few `AreaFact`s and the way in
  at its foot. Lifts on hover, rises in.
- `AreaStrip`: the same as a wide strip: a picture on the left, a title and caption, a row of short bars (one per
  thing, each with its tooltip) with a note, and the way in on the right.

## v0.33.0 (2026-12-07)

- `PageNav.Draw(id, back, trail, title, out crumb, ...)`: a page two levels down shows its trail ("‹ Collections / Mounts /
  Wings of Ruin"); the root stays the chip, each middle level is a quiet text crumb that returns `PageNavClick.Crumb`.
- `MeterCard`: a card that opens a list and says how far along it is (icon tile, name and percentage, a thin meter, a
  count and a note); lifts on hover, rises in.
- `Ui.MenuHeading(label)`: a small uppercase group heading inside a dropdown or popup menu.

## v0.32.0 (2026-12-06)

- `LinkRow.Draw(..., removable)`: `false` for a link the player can open but not remove (no × on hover).

## v0.31.1 (2026-12-06)

- `BeginDropdown` with an `icon`: the picture is 20 px, 12 px in from the edge and 8 px before the label (it was up to
  28 px at 6 px, so it crowded the edge); with `width` 0 the chip fits its contents (`DropdownWidth(preview, strong)`).

## v0.31.0 (2026-12-06)

- `LinkRow.Draw`: a saved link as a row (tinted icon, name over its site in mono, an external-link mark, a × on
  hover); returns `LinkRowClick.Open`, `Remove` or `None`.
- `LeadButton.Draw`: a plain 34 px button that leads somewhere ("Video guides ›"), its icon in its own color.

## v0.30.0 (2026-12-06)

- `Badge.DrawAt(dl, p, text, uint color, ...)`: a badge in an app's own tint (fill at 16 %), for source tags.

## v0.29.0 (2026-12-06)

- `PageHead.Draw` overloads with a `BadgeSpec status`: a state pill leading the muted line under the title, centred
  with it (a duty page's "Unlocked · not cleared" before "Savage · Endwalker · level 90"). Existing overloads unchanged.
- `Progress.Node`: one step of a short vertical path, a 28 px round mark (done, current breathing, locked, unknown
  dashed) on a rail, with a title and a muted line.

## v0.28.0 (2026-12-06)

Layout fixes from a sweep of the picture parts, and two optional parameters. Nothing existing changes signature.

- `Picture.Header` scrolls with its card (it ignored the scroll, so a scrolling panel couldn't scroll), takes its
  padding from the card itself, stops at a scrollbar, and rises with a card that lifts on hover.
- `Picture.Tag(..., maxWidth)`: a tag too long for its picture ends in "…" (`Header` and `PictureCard` pass it).
- `PageHead.Draw` with a picture keeps the picture inside the head instead of hanging over what follows.
- `ListRow.Draw(..., lineFill)` puts the bar under the second line whenever the row has one, clear of a caption.
- `Ui.RequirementChip` wraps against the space left (works in table cells and columns) and ends a chip too wide for the
  line in "…", with the whole text on hover.
- `Ui.Wrapped(..., wrapWidth)`: wraps that far from the cursor, for text in a column laid out by hand.

## v0.27.2 (2026-12-06)

Fix: `Ui.BeginDropdown(..., icon:)` drew its picture at 20 px, too small for a game icon to read as one tile. It now
fills the control's height (20 to 28 px), centred on the label.

## v0.27.1 (2026-12-06)

Fix: `Ui.Button(label, icon, ...)` showed a label's `##id` part and ran past a fixed `width`. It now hides the `##`
part, ends a label too long for the button in "…" with the whole label on hover, and `ButtonWidth(label, icon)`
measures the visible part only.

## v0.27.0 (2026-12-06)

Additive: pictures. Plugins that show game art (banners, guide art, icons, map crops) draw it with kit parts instead of
by hand. Nothing existing changes look; new parameters are optional and trail.

- `Picture`: `Picture.Draw` (cover or contain, trim, zoom, focus, tint, rounded corners), `Picture.Game(iconId, ...)`
  and `Picture.Wrap` (a game icon through `Kit.Textures`), `Picture.Region` (a part of a texture, for map crops),
  `Picture.Pin`, `Picture.Placeholder`, `Picture.FadeBottom`, `Picture.Tag`, `Picture.Dimmed`, and
  `Picture.AsIcon` (a picture where an `IconDrawer` is asked for). `PictureDrawer` is the picture delegate.
- `Picture.Header(id, height, picture, tag)`: a banner edge to edge at the top of a card, fading into it, with a tag.
- `Picture.Showcase(id, artSize, art, glow, caption)`: a picture floating on a soft radial glow, with a caption.
- `PictureCard.Draw(...)`: a card with a picture on top, a title, one line and a badge.
- `Hero.Begin(id, size, art, glow, artSize)`: a page's hero card with its art on the right.
- `PictureRow.Draw(id, selected, state, thumb, title, sub, right)`: a step row with a marker and a banner thumb.
- `TileRow.Draw(id, picture, title, line, badge, ...)`: a small picture tile with a title, one line and a badge.
- `ListRow.Draw(...)` takes `picture` (in place of the icon, any width), `pictureDashed`, `pictureDim`, and
  `lineFill` / `lineFillColor` (a thin progress bar under the text).
- `PageHead.Draw(picture, width, height, title, subtitle, figures)`: a wide picture before the title (a banner).
- `Ui.MenuRow(id, IconDrawer, label, count, current)`, and `Ui.BeginDropdown(..., icon:)`: menus with pictures.
- `Ui.TextCentered(text, heading, color)`, `Ui.RequirementChip(text, met, tooltip)` (a check when met, dashed when
  unknown), and `Badge.Centered(BadgeSpec[])` (a centred row of badges with tooltips).
- `DESIGN.md` §7c: pictures.

## v0.26.0 (2026-12-05)

One look change: toasts stack in the window's bottom-left corner by default, not the bottom-right. Panels keep their
buttons on the right (`ActionFooter`, `PanelHead` actions), and a toast there could cover them.

- `Toasts.Draw(margin, corner, leftInset)`: `ToastCorner.BottomLeft` (default) or `BottomRight`; `leftInset` keeps a
  rail clear (pass `Rail.Width(collapsed)`).

## v0.25.0 (2026-12-05)

Additive: the rest of what Prospect drew itself.

- `ColumnRow.Begin(id, height, selected, dragging, grip, rule, enabled)`: the shell of a selectable row whose columns
  the caller draws (the click target, the hand or move cursor, the dragged / selected / fading hover look, an optional
  drag grip as its own item). Returns `RowHit` (Min, Max, Clicked, Hovered, Active, OnGrip, GripPressed).
  `ColumnRow.Header(params HeaderLabel[])`: small caps labels placed at the rows' column positions.
- `LineRow.Draw(...)` takes `strong` (a to-do title), `reserve` (room for a control the caller draws at the right),
  `lead` / `leadWidth` (a time column), `dot` (an activity dot), `sub` (a second line), `fill` / `fillColor` (a share
  meter under the title) and `hoverable`.
- `DESIGN.md` §7: column rows.

## v0.24.0 (2026-12-05)

Additive: parts Prospect drew itself, moved into the kit so plugins don't hand-draw them. One look change: every tick
box is the same now (the tick is drawn as two strokes at any size; `DataTable.CheckCell` uses it).

- `Ui.DrawCheckAt(dl, p, size, on, hovered, enabled)`: the tick box for rows that lay themselves out.
  `Ui.CheckTile(id, size, title, value, note, ref on, badge, badgeTone)`: a tile to tick (a job to include in a run).
- `LineRow.Draw(icon, title, trail, cells, height, iconSize, rule, titleColor)` with `LineCell(Text, Color, Width,
  Small, Left)`: a dense row inside a card (a rule, an icon, a title, figures in fixed columns). Returns hover.
- `Well.Begin(padX, padY)`: an Inset box that sizes to its content; `Width` is the room inside it.
- `PanelHead.Draw(..., subColor, action, actionTip, badge, badgeTone, iconSize)`: a side action ("Remove") or a state
  badge on the right; returns true when the action is clicked.
- `GroupHead.Draw(icon, title, sub, gil, trailing)`: the head of a group in a list, with a summary on the right.
- `ListRow.GameIcon(iconId, hq)`: a game icon as an IconDrawer, from `Kit.Textures`.
- `ContextMenu.Choice(id, icon, title, sub, current)`: a 44 px menu row with a second line and a check when current.
- `Charts.DrawMeterValue(...)`: a meter with its figure on the same line; `Charts.DrawMeterUnder(...)`: a label and
  figure over a meter. `Charts.TrendMark(dl, center, up, color)`: a rise or fall triangle.
  `Charts.Sparkline(..., reference)`: a faint dashed line at a usual value.
- `StatCard.DrawStat(size, label, value)`: a small centred Inset tile for a row of stats.
- `Ui.Pill(..., dot)`: a status dot before the label. `Ui.Button(label, icon, ...)` / `ButtonWidth(label, icon)`: an
  icon before the label. `Ui.KeyCapAt(dl, p, text)`: a short code on an Inset key cap.
- `KeyValue.Row(..., dot)`: a status dot before the label.
- `DataTable.Column(..., Tip)`: a header tooltip. `DataTable.TwoLineCell(icon, title, sub, ...)`: an icon and a name
  over a muted line in a cell.
- `DESIGN.md` §7: line rows, one tick box, panel heads, wells.

## v0.23.1 (2026-12-05)

A fix: a card's glow and edge are no longer cut short at its sides. A child window clips half its padding in from
each side, so the hero glow (brightest at the left edge) stopped in a hard line and the faint edge lost its sides;
`Card.Begin` now draws them over the card's whole box.

## v0.23.0 (2026-12-05)

Cards get a faint edge, the hero glow turns round, and parts plugins drew themselves. Look changes: every card has a
1 px edge at rest (`Theme.CardBorder`, 6% white; a lift card blends it to the accent on hover), and `Card.Begin(...,
glow: true)` draws two round glows in place of the square corner fade.

- `Gradient.Radial(dl, center, radii, stops)`: a radial glow like CSS radial-gradient, exact along every ray; clipped by
  the draw list (a glow from a page's top edge). `Gradient.CornerRadial(dl, min, max, corner, radii, stops, rounding)`:
  the same from a corner of a rounded box, trimmed to its rounding. `Gradient.ShadeRadial(...)`: recolor any shape
  radially, as `Shade` does along a line.
- `Gradient.Axis(min, max, degrees)` and `Gradient.Rect(dl, min, max, degrees, stops, ...)`: a fill along a CSS angle
  (135: top-left to bottom-right). `Gradient.Bar(dl, min, max, stops, top, bottom)`: a chart bar with different top and
  foot radii (5 px / 2 px).
- `Card.Glow(dl, min, max)`: the hero glow on its own: the accent from the top-left, a faint safe green from the
  bottom-right.
- `Theme.AccentGlint` / `Theme.Glint(theme)`: the accent turned toward violet and lighter, the far end of a primary
  fill (Blurple's is #7b6cf6). `Theme.ToneText(tone)`: a tone's lighter tint for text and icons on its fill (danger
  #f7a08f, warn #f5c37a, safe #6ee7b7, info #9ccaff). `Theme.CardBorder`.
- `Ui.ActionTile(id, icon, label, size, primary, enabled, why)`: an icon over a short label, the primary one on the
  accent's diagonal fill (quick actions under a summary). `Ui.DropdownChip(id, label, tooltip)` with
  `DropdownChipWidth` / `DropdownChipHeight`: a compact picker beside a title. `Ui.Link(id, label)`: an accent text
  link. `Ui.DrawSpans(dl, pos, width, spans)`: one line in several colors. `Ui.WrapLines` is public.
- `PageHead.Draw(title, subtitle, actionSize, action, figures)`: a control right after the title, centred on its line.

## v0.22.0 (2026-12-05)

One motion change, additive in its signatures: bars move instead of jumping.

- `Progress.Bar(..., id)` and `Progress.Reach(..., id)`: the fill grows in the first time the bar is shown, then moves
  from its last value when the value changes (`Motion.Fill`). Without an `id` a bar is keyed by its window and its order
  there in the frame; pass one where bars come and go (a filtered list).
- `Charts.ScoreBar`: the same, keyed by its window and its label.
- "Reduce motion" (Motion.Enabled off) draws every bar at its value at once, as before.

## v0.21.0 (2026-12-05)

Additive: the parts Horizon's design canvas called for, so plugins don't draw them themselves.

- `ListRow.Glyph(glyph, uint color)`: a row icon in any color (a plugin's kind tints); `ListRow.Unread(glyph)`: a
  dashed, unfilled icon for something not read yet.
- `ListRow.Draw(..., badgeDashed)`, `Badge.Dashed(text)`, `Badge.DrawDashedAt(...)`: the dashed badge for unknowns.
  `Badge.Pop(id, text, tone)`: a badge that pops in once (a new unlock).
- `RowFigure(..., Fill)`: a row figure with a progress bar on its second line, moving from its last value.
- `Progress.Step(state, label, trailing, note)` and `StepState.Unknown` (a dashed ring).
- `Figure(..., Icon, Fill)`: a page-head tile with a small icon before its label and a bar beside its value.
- `Charts.Ring(id, fill, center, caption, radius, thickness)` / `RingSize`: a completion ring, shaded, flat Safe when
  complete. `Charts.Columns(..., glow)`: the highlighted column glows. `Charts.ScoreBar(..., color)`: a flat status
  color; the line brightens on hover. `Charts.Cells(..., faintNeutral)`: Neutral cells as faint empty squares.
- `Timeline.Row(...)` and `TimelineNode`: a timeline row with a day column, a rail and a node shaped by how sure the
  time is.
- `Motion.Rise(id, index)`: rows rising into place when a page opens. `Ui.Skeleton(size)`: a loading placeholder.
- `AppBar.Status(..., pulse)`: the dot breathes while reading live. `Rail.Item(..., badgeTip)`: what a badge counts.
- `SectionList.Draw(..., icons)`: an icon per section. `Ui.DrawDashedRect(...)`. `Theme.Fg2`: secondary text a step
  brighter than Muted (the rail's labels now use it).
- `DESIGN.md` §7: kind tints, dashed unknowns, steps with a note, timelines, rows rising in, skeletons; §7b: figures
  with an icon and a share, the ring.

## v0.20.0 (2026-12-04)

Accent fills shade, and two parts that plugins drew themselves. One look change: accent bars, meters and columns now
shade along the accent's ramp.

- `Gradient.Fill(dl, min, max, color, rounding, corners, brightness)`: a bar's fill, AccentDeep where it starts to
  AccentText at its tip. `Gradient.Column(...)`: a column's fill, AccentText at its top to AccentDeep at its foot. Any
  color but the accent (status and role colors) stays flat; `brightness` scales either (1.25: hovered).
- `Progress.Bar`, `Progress.Reach`, `Scrubber`, `Charts.Meter` / `DrawMeter`, `Charts.ScoreBar` and the run strip's
  bar (`ActionFooter.Running`) fill with `Gradient.Fill`; `Charts.Columns` and the time-line bars with
  `Gradient.Column`. A hovered column in `Charts.Columns` brightens 1.25x.
- `Charts.DrawSplit(dl, p, width, height, parts)`: one bar split by share, a (value, color) per part, 2 px apart.
- `RowLook.Dragged(dl, min, max)`: a row being dragged to reorder, lifted on a soft drop shadow with an accent tint and edge.


## v0.19.0 (2026-12-04)

Additive: the accent's deep end, brightness, and menus that fit their rows and scroll.

- `Theme.AccentDeep` (and `Theme.Deep(theme)`): a darker, as saturated accent per theme, for the foot of a bar or fill
  gradient (`AccentText → Accent → AccentDeep`). Blurple's is #3b45b8.
- `Theme.Brighten(color, factor)`: scale a color's brightness, alpha kept (a hovered bar: 1.25, like CSS brightness()).
- `ContextMenu.Begin(..., maxWidth, maxHeight)`: the menu grows to fit its rows up to `maxWidth`; past `maxHeight` it
  scrolls and opens on its current row. `ContextMenu.Item(..., count)`: a muted count on the right.
- `Ui.MenuRow` asks for the width its label and count need (`Ui.MenuRowWidth`), so a menu fits its longest row; a
  label still too long ends in "…" in place of being clipped.

## v0.18.0 (2026-12-04)

Additive: multi-stop gradients on any shape, soft shadows, and cards that lift on hover.

- `Gradient.Stop(At, Color)` and `Gradient.Shade(dl, firstVertex, from, to, stops)`: recolor whatever was drawn since a
  vertex with a linear gradient through any number of stops (each vertex keeps its alpha). `Gradient.At(stops, t)`.
- `Gradient.Rect(dl, min, max, stops, rounding, corners, horizontal)`: a rounded box through stops (chart bars).
- `Gradient.Arc(dl, center, radius, a0, a1, thickness, stops, direction, roundCaps)`: a shaded arc stroke with
  rounded ends (progress and grade rings).
- `Gradient.Shadow(dl, min, max, rounding, color, blur, offset)`: a soft drop shadow or glow under a box.
- `Theme.Mix(a, b, t)`: blend two colors (a deeper accent: `Mix(Accent, Rgb(0), 0.33f)`).
- `Card.Begin(..., lift: true)`: the card rises `Card.LiftOffset` px on hover with an accent edge and a drop shadow,
  for cards that open something.

## v0.17.0 (2026-12-04)

Teal is retired: it sat too close to Emerald.

- `AccentTheme.Teal` stays (stored values keep their meaning) but applies as Emerald: `Theme.Apply(Teal)` sets Emerald
  and `Theme.Current` reads Emerald. `Theme.ThemePicker` no longer offers it.
- `Theme.Choices`: the themes a player can pick, in picker order. `Theme.Resolve(theme)`: a retired theme's replacement.

## v0.16.0 (2026-12-03)

Additive: a tooltip per option on segmented controls.

- `Ui.Segmented(id, ref index, options, badges, tips)`: optional `tips`, one per option, shown when hovering that
  option (what choosing it does); `null` entries show none.

## v0.15.0 (2026-12-03)

Additive: the footer while a job runs, and its queue.

- `ActionFooter.Running(id, name, step, steps, stepText, yourTurn, pin)` (with `RunningHeight` / `RunningTop`): the
  footer while a job runs, the same on every panel: a tone dot, the name and "3 of 5", the step (warning-tinted on the
  player's turn), a bar, Stop. `pin: false` draws it where the cursor is (above a run's item list).
- `ActionFooter.Running(..., next, runNext)` returns `RunClick` (Stop, RunNext, RemoveNext): a "Next: ..." line with an
  x to drop it, and "Run next" beside Stop; `RunningHeightWith(next)` / `RunningTop(next)`.
- `DESIGN.md` §5b "Running a job": one strip on every panel, results as toasts, the queue, and stuck jobs.

## v0.14.0 (2026-12-03)

Additive except one look change: plain, danger and small buttons now draw a thin edge.

- `DESIGN.md`: the kit's design language (button kinds, where actions live, filters and toolbars, removing and
  destroying, words, lists and states, content layout), each rule with the kit call that draws it.
- `Ui.Button` (plain), `Ui.DangerButton` and `Ui.SmallButton` have a thin edge (Stroke2; the danger color for
  DangerButton), so a secondary action reads as a button next to text. The primary keeps its fill and sheen.
- `ListRow.Draw(..., figures, badge, badgeTone, height)`: up to two right-hand figures, each a mono value (with the
  gil coin when `Gil`) over an optional caption (`RowFigure`); `height` for a shorter row inside a card.
- `ActionFooter.Draw(id, label, secondary, ...)` and `Ui.ConfirmRow`: a footer with up to two plain secondaries above the primary;
  a popup's closing row.
- `Ui.IconChip` and `Ui.ChipDivider`: icon filters with a count, and the thin rule between groups.
- `ActionFooter.Draw(..., plain: true)`: the footer's button as a plain one, for an action that only opens a
  question (the destructive confirm is asked in Danger there).
- `Toasts.PushUndo(title, body, undo)`: a done toast with an Undo link, for removals that can be taken back.

## v0.13.0 (2026-12-02)

- `Ui.EmptyState(title, body, icon, action)`: a glyph in a soft accent circle, every line centered (the text wraps at
  420 px), and an optional button for what to do next; returns true when it is clicked. It fades in. The two-argument
  form now centers every wrapped line too (before, the text could wrap into a narrow left-aligned column).

## v0.12.0 (2026-12-02)

Additive: motion and gradients.

- `Motion`: `Appear(id, delay, duration)` (0..1, eased, once each time an id comes into view; an id not drawn for
  half a second starts over), `Count(id, value)` (headline numbers counting up), `Follow(id, target)` (hover and
  selection), `Pulse()` (something live). Tokens `Fast` 160 ms, `Enter` 360 ms, `Fill` 600 ms, `CountUp` 900 ms,
  `StaggerCards` 60 ms, `StaggerBars` 28 ms. `Motion.Enabled = false` (the host's "Reduce motion") puts everything at
  its end state. `Ease.OutCubic`, `Ease.InOutCubic`.
- `Gradient`: `Vertical`, `Horizontal`, `FadeDown`, `CornerGlow`, `EdgeLine`, `Sheen`. Each fades a color to itself at
  zero alpha, so fades never darken through black.
- `Card.Begin` cards fade in and their content rises into place when they appear (cards drawn in one frame follow
  each other by 60 ms), and their top edge is lit with the accent. New `glow: true` for a page's hero card.
- `Ui.Button(primary: true)` (and so `ActionFooter`) has a light sheen toward its right end.
- `ListRow` hover fades in and out; `RowLook.Hovered(dl, min, max, amount)`.

## v0.11.0 (2026-12-02)

Breaking: the kit is now **Prism**, one product under the Noetic umbrella like Foresight and Flux.

- Namespace `Noetic` → `Noetic.Prism`. Plugins whose own namespace is `Noetic.<Plugin>` no longer see the kit through
  the parent namespace: add `using Noetic.Prism;` (and `using static Noetic.Prism.Theme;` where `Theme` members were
  used unqualified).
- `Noetic.props` → `Prism.props`, `Noetic.csproj` → `Prism.csproj`, `Noetic.dll` → `Prism.dll`.
- Embedded fonts are named `Noetic.Prism.Fonts.*`; font handles `Prism Inter`, `Prism Plex Mono`, `Prism Space Grotesk`.

## v0.10.0 (2026-12-01)

Additive.

- `SectionList.Group(id, name, sub, open)`: a section that opens into entries of its own ("Display" over Radar, HUD, ...),
  with a chevron; `SectionList.Child(id, name, selected, on, state)`: one indented entry with a status dot and a short
  state ("On", "Off").
- `PreviewFrame.Begin(id, size, caption, off)` / `End(area)`: a stand-in for the game screen to sketch a preview of
  something drawn in game; when off, the sketch is faded with a note.

## v0.9.0 (2026-11-30)

Additive.

- `Ui.Spinner(size, color)`: a turning cog, for anything that is loading.
- `Ui.LoadingText(text, color)`: a small cog, then the line ("Fetching prices…").
- `Ui.LoadingState(title, body)`: `EmptyState` for a view that is still loading, with a cog above the title.

## v0.8.0 (2026-11-30)

Additive.

- `PageNav.Draw(id, back, title, previous, next, action)`: the strip above an opened page ("‹ Back / where you are",
  previous / next in the list it came from, the page's one action), all chips of `Ui.ControlHeight`; returns the
  `PageNavClick` that was clicked.

## v0.7.0 (2026-11-30)

Additive.

- `Noetic.csproj`: the kit as a library (`Noetic.dll`) for a plugin built from several projects that must share one
  copy of the kit (one font atlas, one theme). Single-project plugins keep importing `Noetic.props`.
- `ListRow.Tag(text, tone)`: a short tinted label as a row's icon ("WIPE", "DRG"), shrunk to fit.
- `ListRow.Draw(..., badge, badgeTone)`: a status pill just left of the row's figures (a grade, a state).

## v0.6.0 (2026-11-30)

- `PageHead.Draw(icon, title, subtitle, figures)`: an optional 44 px picture before the title (a page showing one item).

## v0.5.0 (2026-11-30)

- `Ui.ChipButton(id, label, icon)`: a quiet chip that opens something (a rules popup, a menu), the dropdown chip's look
  without the chevron, with an optional icon.

## v0.4.0 (2026-11-30)

Parts for review and progress pages (Foresight's redesign). Additive: nothing changes for existing callers.

- `Figure(..., Text: true)`: a word value ("Not yet", a mechanic's name) in the strong body font, on the figures' baseline.
- `Progress.Reach`: a 6 px bar with an optional best/target tick and left, at and right labels under it.
- `BarRow`: a selectable ranking row (name, bar, mono value, muted note) with the shared row look.
- `Charts.Columns`: one column per item with one highlighted, per-column colors, axis and under-column labels, hover
  tooltips.
- `Charts.Cells`: a strip of equal tone-colored cells with hover tooltips.
- `Scrubber` and `ScrubMark`: a seek bar for playback (click or drag to seek) with mechanic ticks and stronger marks
  (deaths) that name themselves on hover.

## v0.3.0 (2026-11-30)

Breaking: `Ui.NavGroup` and `Ui.NavItem` are removed; use `Rail.Group` and `Rail.Item`.

- Colors follow the redesign: softer status colors (Danger `#f2836b`, Warn `#f5b454`, Safe `#34d399`, Info
  `#7ab8ff`) and the rail/app bar surface `Nav` `#0b1016`. The `Emerald` accent theme is back as a new value at
  the end of `AccentTheme` (configs that stored the old Emerald value still read back as unknown).
- `Ui.Segmented`: as tall as every toolbar control, a raised selected pill (lighter grey, thin outline, soft shadow)
  with white text, optional count badges. `Ui.BeginDropdown`: a quiet chip sized to its preview. New `Ui.ToggleChip`.
- `DataTable`: 48 px main rows on a framed card, rounded hover and selected rows (`RowLook`), no left accent bar.

- New shell and page parts for the redesign (one frame on every page: app bar, rail, page header with figures, list
  on the left and a detail panel with one primary button on the right):
  - `AppBar`: brand, large search, ghost buttons, status chip with Stop.
  - `Rail`: collapsible navigation with groups, count badges and an edge handle.
  - `PageHead` and `Figure`: the page header with up to four figure tiles.
  - `ListRow`, `SectionList`, `Disclosure`, `PanelHead`, `Strip`, `Facts`, `RowLook`: list rows, settings sections and
    their collapsible group header, detail panel header, the tinted link strip, labelled fact rows, the shared row look.
  - `ActionFooter`: the needs line and the one primary button at the foot of a panel.
  - `Progress`, `Activity`, `FloatingBar`: progress bars, step lists, the activity panel, the step-aside bar.
  - `Toasts`: in-window messages with actions and a history.

- `DataTable.CheckCell(on, enabled)`: a tick box in a cell for tables where rows are picked several at a time.
- `Ui.BeginRows(id, controlWidth)`: an optional wider control column, so a row with several controls is not clipped.

## v0.2.0 (2026-11-29)

- Removed the Emerald accent theme. A config that saved it reads back as an unknown value: map it to a theme of
  your choice at load (`Enum.IsDefined`).

## v0.1.0 (2026-11-29)

First tagged release.

- Theme tokens, spacing scale, `Tone`, accent themes and `StyleScope`; Inter, Space Grotesk and IBM Plex Mono fonts
  (glyphs include the minus sign U+2212).
- Controls: page header, toolbar helpers, buttons (`Button`, `DangerButton`, `HintButton`, `TextButton`,
  `SmallButton`, `IconButton`, `SpinningIconButton` with an optional size), toggles, sliders, segmented controls,
  search box, filter chips, pills, image chips, dropdowns with menu rows, dividers, sidebar navigation, theme picker.
- Containers and data: `Card`, `StatCard` (incl. compact tiles), `Callout`, `Badge`, `KeyValue`, `SimpleTable`,
  `DataTable` (virtualized, sortable, filter row, `RightClicked`), `ContextMenu`.
- Charts: `Sparkline`, `PairedBars`, `StackedArea`, `RangeChart`, `TimeLine`, `CellTrend`, `ScoreBar`, `Meter`.
- `Gil`: amounts with the game's gil coin, sign and color rules, width helpers; gil cells for tables, `KeyValue` and
  `StatCard`.
- Fixes: `Divider` keeps the requested distance above and below (small gaps no longer overlap the next row).
- `Kit.Init(pluginInterface, textures)`: the texture provider is optional (enables game icons such as the gil coin).
