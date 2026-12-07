# Prism design language

How a plugin built on Prism places and styles things, so the same kind of thing looks and sits the same on every
page and in every plugin. Each rule names the kit call that draws it. A plugin keeps its own page list and wording in
its own design notes; everything here is shared.

Sources: the ui-ux-pro-max guidelines (`primary-action`, `undo-support`, `confirmation-dialogs`,
`destructive-emphasis`, `input-affordance`, `truncation-strategy`, `color-not-decorative-only`, `chip-reflow`,
`spacing-scale`, `font-scale`, `number-tabular`, `scroll-behavior`) applied to an in-game ImGui window.

## 1. Page anatomy

A page is: `PageHead` (title, one line, up to four `Figure` tiles), one toolbar row, then a list on the left and a
detail panel on the right. Navigation is a `Rail` with groups; settings sit at its foot.

## 2. Button kinds

| Kind | Kit call | Looks | Use for | Never for |
|---|---|---|---|---|
| Primary | `ActionFooter.Draw` (panel), `Ui.Button(primary: true)` (popup) | accent fill, sheen | the one main thing to do in that view | a second action in the same view |
| Plain | `Ui.Button` | frame fill, thin edge | secondary actions in a panel or popup | the main action |
| Text | `Ui.TextButton` | muted text, Fg on hover | Cancel, Dismiss, Clear, inline navigation | anything that changes data or the game |
| Danger | `Ui.DangerButton` | danger tint and edge | Stop, and the confirm of a destructive question | starting a destructive action (that button is plain; the question is danger) |
| Hint | `Ui.HintButton` | warning tint and edge | in place of an action that cannot run yet, naming what to do first | a faded, disabled control |
| Small | `Ui.SmallButton` | small, accent text, thin edge | an inline action in a run of small text (Retry under an error) | toolbars and footers |
| Chip | `Ui.ChipButton`, `Ui.ToggleChip`, `Ui.Pill`, `Ui.IconChip` | pill | toolbar: page-wide actions, on/off options, filters | panel actions |
| Icon | `Ui.IconButton` | glyph | close (X), clear a sort, refresh; always with a tooltip | an action that has no common icon |

One primary per view. A popup's primary is the popup's view; the panel behind it keeps its own. Every control that
can be clicked looks clickable: a fill and an edge, never bare text that turns out to be a button (Text buttons are
the one exception and only for cancel-like and navigation actions).

## 3. Where actions live

| Place | What goes there |
|---|---|
| Page toolbar | the view switch, the filters, the sort, then one page-wide action (see 4) |
| List row | select (`ListRow`); its item actions in the right-click menu (`ContextMenu`) |
| Panel head | `PanelHead`: icon, title, one line; close X on the right when the panel can close |
| Panel body | facts (`KeyValue`, `Facts`), inline links (Text or Small buttons) |
| Panel footer | `ActionFooter`: what the action needs, then the primary; at most two Plain buttons in one row above it; anything more goes in the row's right-click menu |
| Popup footer | `Ui.ConfirmRow`: right-aligned Cancel (Text) then the confirm (primary, or Danger when it destroys something) |
| Tiles and figures | value, label, one caption; never buttons inside a tile (the tile's actions are the panel footer's) |

## 4. Filters and toolbars

| What the control chooses | Kit call |
|---|---|
| Which view of the page (tabs) | `Ui.Segmented` |
| One of a few values, with how many each holds ("All 12", "Sell 4") | `Ui.Pill` with a count, the current one `PillStyle.Selected` |
| Several of a few values that combine (roles, kinds), with "All" to clear | `Ui.Pill("All", count, Selected when none)` then `Ui.IconChip` or `Ui.Pill` per value, groups split by `Ui.ChipDivider` |
| One of many values (a character, a category) | `Ui.BeginDropdown` with `Ui.MenuRow` entries |
| An on/off option ("Only stale", "Hits first") | `Ui.ToggleChip` |
| Sort | a dropdown, with an X `IconButton` to clear it |

Order on the row: view switch, filters, options, sort, then the page action on the right. A run of filters wraps to a
second row rather than clipping. Never show an on/off state as text inside a pill ("· on"): use a ToggleChip.

## 5. Removing and destroying

| What | Pattern | Kit call |
|---|---|---|
| Reversible removal of the plugin's own data | act at once, then a toast with **Undo** | `Toasts.PushUndo(title, body, undo)` |
| A game action that cannot be undone | a question that names the thing and the count, the confirm says what happens ("Discard 3 Phoenix Down") and the cancel says what stays ("Keep them") | `Ui.ConfirmRow(danger: true)` |
| Losing stored data | an inline danger `Callout` with what is lost and what is kept, then `ConfirmRow(danger: true)` | `Callout` |
| Stop a running action | Danger, the same label "Stop" everywhere | `Ui.DangerButton` |

No "Are you sure?", no two-click buttons.

## 5b. Running a job

One way to show work in progress, on every panel:

- **While a job runs** the panel's footer becomes the run strip (`ActionFooter.Running`): a tone dot, the job's name
  and "3 of 5", the current step (warning-tinted when it is the player's turn), a thin bar, then Stop (Danger). Only
  one job runs at a time, so a panel shows the strip for whichever job is running, not its own buttons.
- **A run with an item list** (reprice, list for sale) draws the strip above its list (`pin: false`), and keeps the
  list with each item's outcome when it ends.
- **When it ends** the footer comes back and the result is a toast (Done, or Danger "stopped at step N of M"). No result
  line on the page; recent results stay in the activity panel.
- **Ready** is said once, in the app's status ("Ready"); a footer that cannot run says what it needs.
- **Queue**: while a job runs, a panel may offer "Run next: <its action>" beside Stop; the strip shows "Next: ..." with
  an x to drop it (`ActionFooter.Running(..., next, runNext)` returns a `RunClick`). Stop empties the queue.
- **Stuck**: a step past its time limit stops the job; the app then closes what the job opened, unless the game is
  asking the player a question (or the player pressed Stop).

## 6. Words

One label per action, everywhere. Buttons say what happens ("Sell 3 through Culina"), not "OK" or "Submit".

## 7. Lists and states

- Selectable rows use `ListRow` (an icon, a title over one line, up to two figures each with a caption, one badge)
  or `DataTable` for tables. Selection and hover use `RowLook`. Rows that need columns of their own (a table-like
  row, a drag handle) still use `RowLook` for hover and selection.
- Long text ends in "…" with the full text on hover.
- Empty: `Ui.EmptyState` with what to do next; loading: `Ui.LoadingState`.
- Tones: Accent = the main action and counts; Safe = done, met; Warn = needs you; Danger = destructive, Stop,
  failed; Info = neutral status.
- Status color always comes with a word or an icon (a "target met" line, not a dot alone).
- **An icon's tint says what kind of thing it is, never its state.** A plugin keeps its kind colors in its own colors
  file and draws them with `ListRow.Glyph(glyph, color)`; the state is a word in the badge.
- **Unknown is dashed, never "not done".** Something the tool hasn't read or can't check gets a dashed badge
  (`Badge.Dashed`, `ListRow.Draw(..., badgeDashed: true)`), a dashed icon (`ListRow.Unread`) or a dashed step
  (`StepState.Unknown`). It never counts as missing.
- **A step can say where you are.** `Progress.Step(state, label, trailing, note)`: the note line under the label gives
  the value the step is measured against ("You're Carpenter 24 · read live").
- **Timelines say how sure they are.** `Timeline.Row`: a day column, a rail, and a node shaped by how the time is
  known (a dot seen happen, a dashed ring for a window, a square for "already there", dotted for imported); the badge
  says it in words too. A milestone row is tinted from the left.
- **Rows rise in when a page opens**, 40 ms apart (`Motion.Rise`); nothing else on a list moves on open.
- **Loading shows the shape of what's coming** (`Ui.Skeleton`), and only after about 300 ms.
- **Short lists inside a card are `LineRow`s**: a rule above, an icon, the title (and a muted trail), figures on the
  right in fixed columns (`LineCell`). They aren't selectable; hover shows a card or a tooltip.
- **Rows with columns of their own use `ColumnRow`**: the kit draws the shell (click, cursor, selected / hover /
  dragged look, a grip to drag by) and `ColumnRow.Header` over them; the plugin draws only what is in the columns.
- **One tick box everywhere**: `Ui.DrawCheckAt` (and `DataTable.CheckCell`, `Ui.CheckTile`, which use it). A plugin
  never draws its own.
- **A panel's head carries its one side action or its state**: `PanelHead.Draw(..., action:)` ("Remove", "Skip") or
  `badge:` (the thing's state), never both.
- **Facts under a head sit in a `Well`** (Inset, sizes to its content), as `KeyValue` rows; a check that passed or
  didn't gets a dot (`KeyValue.Row(..., dot:)`).

## 7b. Depth and fills

- **Accent fills shade toward their tip.** A bar, meter or progress fill in the accent runs from `AccentDeep` where it
  starts to `AccentText` at its tip (`Gradient.Fill`); a chart column is lit at its top and deep at its foot
  (`Gradient.Column`). The track stays flat. Status and role colors (Warn, Danger, a split bar's parts) stay flat, so
  the ramp always means the accent. Kit parts already do this: draw a bar with `Progress`, `Charts.Meter` /
  `DrawMeter`, `Charts.DrawSplit` or `Charts.Columns`, never by hand.
- **Bars move, they don't jump.** A bar grows in the first time it's shown and moves from its last value after that
  (`Progress.Bar`, `Progress.Reach`, `Charts.ScoreBar`, a row's `RowFigure.Fill`, `Charts.Ring`); give a bar an `id`
  where bars come and go.
- **A hovered column brightens** 1.25x (`brightness` on `Gradient.Fill` / `Column`, or `Theme.Brighten`).
- **What you drag lifts.** A row being dragged to reorder draws `RowLook.Dragged`: a soft drop shadow, an accent tint
  and edge. Nothing else in a list casts a shadow.
- **Cards lift only when they open something.** `Card.Begin(..., lift: true)` is for a card that is itself a link. A
  card holding rows and buttons stays put; its rows carry hover and selection (`RowLook`).
- **Colors come from the theme.** Blend with `Theme.Mix`, brighten with `Theme.Brighten`, deepen the accent with
  `AccentDeep`. No hand-written color math.
- **Figures can carry a picture and a share.** `Figure(..., Icon, Fill)`: a small icon before the label and a short bar
  beside the value; a list row's figure can be a bar too (`RowFigure(..., Fill)`). A completion ring is `Charts.Ring`.
- **Menus fit their rows.** `ContextMenu` and `Ui.MenuRow` grow to the longest row; give a long menu a `maxHeight` so it
  scrolls and opens on its current row; counts go in `count`, not in the label.

## 7c. Pictures

- **Show the thing, not a glyph for it.** When the game has a picture (a duty or quest banner, a mount's guide art, an
  item's icon, a map), rows, panels and cards show it: `ListRow.Draw(..., picture:)`, `PictureRow`, `TileRow`,
  `PictureCard`. A glyph (`ListRow.Glyph`) is for what has no picture.
- **A group of kinds is a shelf.** A home over many kinds shows one `Shelf` per group, always in the same order: the
  group's newest art on the left (`Picture.Placed` floating or laid down like a card, `Picture.Fan` for things that
  are only icons), then every kind's full name on one line, its count, a note and a meter. Never shorten a kind's name.
- **A selected thing leads with its picture.** A wide picture is a `Picture.Header` on top of the panel, fading into it,
  with its kind as the tag; a square one floats in a `Picture.Showcase`. The name follows in the heading font.
- **Faded means later, dashed means unknown.** A locked or not-yet picture is dimmed (`dim`, `pictureDim`); one the
  tool can't check also gets a dashed edge (`pictureDashed`). Neither ever means "not done".
- **A map is a crop with a pin**, drawn with `Picture.Region` and `Picture.Pin`; clicking it does what its button does.
- **Requirements are chips**: `Ui.RequirementChip` with a check when met, dashed when it can't be checked.

## 8. Content layout

1. **Grid.** Page head, one toolbar row, then the list (the rest of the width) and the panel (about 45% of the width, at most 500 px),
   16 px (`Space.Lg`) between them and between rows.
2. **Spacing.** Only the steps 4, 8, 12, 16, 24 (`Space.Xs` to `Space.Xl`), plus `Space.CardX` / `CardY` inside
   cards.
3. **Text.** Only the kit styles: Title and Heading (Space Grotesk), Body and Strong (Inter), Small and SmallStrong
   (labels, second lines), Mono and MonoLarge (numbers). Nothing smaller than Small.
4. **Numbers.** Mono, right-aligned in columns, formatted (9,500; 11.8M); gil with the coin (`Gil`).
5. **Scrolling.** One scroll per column: the list scrolls, the panel body scrolls above its fixed footer. A card
   inside a page does not scroll on its own; it shows what fits and links to the full list.
