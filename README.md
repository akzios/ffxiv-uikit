# ffxiv-uikit

**Prism**, the shared UI kit for the Noetic family of FFXIV (Dalamud) plugins (Foresight, Flux, Ledger): a dark,
minimal look with one accent color, built on Dalamud's ImGui bindings. Namespace `Noetic.Prism`, DLL `Prism.dll`,
next to `Noetic.Foresight` / `Foresight.dll` and `Noetic.Flux` / `Flux.dll`.

Design rules (what to use where): [`DESIGN.md`](DESIGN.md).

## What's inside

| File | What it gives you |
|---|---|
| `src/Theme.cs` | Design tokens (surfaces, text, status colors), the spacing scale (`Space`: 4, 8, 12, 16, 24), semantic `Tone`s, color themes (`AccentTheme`: Blurple, Steel blue, Pastel pink, Emerald; `Theme.Choices` lists them, Teal is retired) and `StyleScope`, which applies the look to a window. |
| `src/Fonts.cs` | Inter, Space Grotesk and IBM Plex Mono as Dalamud font handles (`Fonts.PushBody()`, `PushHeading()`, `PushMono()`, `PushMonoLarge()`, ...). |
| `src/Ui.cs` | Components: page header, section labels, `Gap`, toolbar helpers (`ControlHeight`, `ToolbarSummary`, `TextButton`, `SwitchLabel`), settings rows, toggles, sliders, segmented controls, buttons (incl. `DangerButton`), filter chips, chip buttons and toggle chips, pills, image chips, dropdowns and menu rows, dividers, collapsible sections, theme picker, `Fit`. |
| `src/Card.cs` | `Card` (the one container, with an optional title row and action), `StatCard` (label, big mono value, unit, lines, progress) and `StatCard.DrawCompact` (a small tile for panels) and `Callout` (info / warn / danger box). |
| `src/Badges.cs` | `Badge` (tinted status pill, or `Badge.DrawAt` with the draw list) and `Badge.Dot` (status dot). |
| `src/KeyValue.cs` | Label / value lists for detail panels and diagnostics. |
| `src/DataTable.cs` | Virtualized sortable selectable table for long lists, with an in-table empty state; `TableStyle`, the shared header look. Cell helpers: `Text`, `RightText`, `GilText` / `GilRightText`, and `CheckCell` (a tick box for picking several rows: the caller toggles its selection from the clicked row). |
| `src/SimpleTable.cs` | Small static tables inside panels and tooltips, same look as `DataTable`. |
| `src/Charts.cs` | `Sparkline`, `PairedBars`, `StackedArea`, `RangeChart`, `TimeLine`, `CellTrend`, `ScoreBar`, `Columns` (one column per attempt, one highlighted), `Cells` (a strip of tone cells), `Meter` and legend items, drawn with the draw list in kit tokens. |
| `src/Gil.cs` | Gil amounts with the game's gil coin (icon 65002): `Gil.Format` / `Compact` / `Color` (sign and color rules: U+2212 and Danger for negatives, `+` and Safe for signed positives), `Gil.Draw` (inline), `Gil.DrawAt` / `DrawRight` (draw list), `Gil.Width` / `UnitWidth` for exact alignment. Table cells: `DataTable.GilText` / `GilRightText`, `SimpleTable.GilText`; `KeyValue.GilRow`; `StatCard.Draw(..., gil: true)` and `DrawCompact(..., gil: true)`. Falls back to the word "gil" without a texture provider. |
| `src/ContextMenu.cs` | Right-click menus: `ContextMenu.Open` / `OpenOnItem`, `Begin(id, title)`, `Item(id, icon, label, current, enabled, why)` (closes on pick; disabled rows say why on hover), `Section(label)`. With `DataTable.RightClicked` for row menus. |
| `src/AppBar.cs` | The app bar that replaces a title bar: `AppBar.Begin` / `End`, `Brand` (lines up with the rail; mark only when the rail is closed), `Search` (one large borderless field with an accent ring while typing), `Ghost` buttons (dot, round avatar, mono figures, chevron) and `Status` (a tone dot, a label and an optional Stop; returns `StatusClick`). |
| `src/Rail.cs` | The left navigation rail: `Rail.Begin` / `End`, `Group` (label, or a thin divider when closed), `Item` (icon, name, count badge; closed: icon only, name in a tooltip, badge as a dot) and `Handle` (the round chevron on the rail's edge that opens and closes it). `Rail.Width(collapsed)`. |
| `src/Figures.cs` | `PageHead.Draw(title, subtitle, figures)`: the page header with up to four `Figure` tiles (label, mono value, gil coin, a caption that says how fresh or how sure; `Text: true` for a word value). `PageHead.Tile` alone. |
| `src/Lists.cs` | `ListRow.Draw` (icon, title over a muted line, up to two right-aligned figures, each optionally a `RowFigure` with a caption under it, and an optional status badge; `ListRow.Glyph`, `ListRow.Tag` and `ListRow.Avatar` icons), `SectionList.Draw` (two-line sections, for Settings), `Disclosure.Draw` (a collapsible group header), `PanelHead.Draw` (the top of a detail panel), `Strip.Draw` (a tinted strip that links elsewhere), `Facts` (labelled rows in a panel), `BarRow` (a selectable ranking row: name, bar, value, note) and `RowLook` (the shared hover and selected look). |
| `src/ActionFooter.cs` | The foot of a detail panel: up to two plain secondary buttons in one row, a "Needs: ..." line with a tone dot, then the panel's one primary button (or a plain one with `plain: true`), full width and pinned to the bottom. Disabled, it says why on hover. While a job runs, `Running` draws the run strip in its place (name and count, step, bar, Stop; a queue's "Next" line and "Run next"). |
| `src/Progress.cs` | `Progress.Bar` (thin rounded bar), `Progress.Reach` (how far something got: a bar with a best/target tick and labels under it), `Scrubber` (a seek bar with marks for playback) and `Progress.Step` (done, current, next, skipped, failed). |
| `src/Activity.cs` | `Activity.Draw` (a running job: name, elapsed, bar, steps, Stop, recent results) and `DrawIdle`; `FloatingBar.Draw` (the small bar left on screen while the main window steps aside: tone icon, title, detail, progress, buttons). |
| `src/Toasts.cs` | `Toasts`: messages in a window's bottom-right corner, newest on top, three at most; done and info fade after 6 s, warnings after 10 s, problems stay. `Push(tone, title, body, actions)`, `PushUndo(title, body, undo)`, `Draw()` at the end of the window, `History` (last 20). |
| `src/Kit.cs` | `Kit.Init(pluginInterface, textures)`: call once at plugin start. `textures` (an `ITextureProvider`) is optional; it enables game icons such as the gil coin. |
| `fonts/` | The typefaces and their SIL Open Font License files. |

## Use it in a plugin

1. Add the repo as a submodule: `git submodule add https://github.com/akzios/ffxiv-uikit.git ffxiv-uikit`
2. Import it in the plugin's `.csproj`: `<Import Project="..\ffxiv-uikit\Prism.props" />`
   The sources compile into the plugin's own DLL, and the font licenses are copied to `licenses/`.
3. At startup:
   ```csharp
   Noetic.Prism.Kit.Init(pluginInterface, textureProvider); // the texture provider is optional (gil coin)
   Noetic.Prism.Fonts.Instance = new Noetic.Prism.Fonts(pluginInterface.UiBuilder.FontAtlas);
   Noetic.Prism.Theme.Apply(config.Theme); // the user's chosen color theme
   ```
4. Draw a window with the look:
   ```csharp
   using var style = new Noetic.Prism.StyleScope();
   using var font = Noetic.Prism.Fonts.PushBody();
   Noetic.Prism.Ui.Toggle("##x", ref enabled);
   ```

### One plugin, several projects

When a plugin is built from more than one project that all draw with the kit, they must share one copy of it (one
font atlas, one theme). Instead of importing `Prism.props` in each, reference the kit as a library from each project:

```xml
<ProjectReference Include="..\ffxiv-uikit\Prism.csproj" />
```

`Prism.dll` then ships next to the plugin. A single-project plugin keeps importing `Prism.props`.

The kit uses `unsafe` code (`Ui.SpinningIconButton`), so the plugin needs `AllowUnsafeBlocks` (Dalamud.NET.Sdk turns
it on).

In CI, check out submodules (`actions/checkout` with `submodules: true`).

## Components added for list pages

- `Ui.Pill(id, label, count, style)` and `Ui.PillWidth`: a ControlHeight toggle or tag pill with an optional mono count.
  `PillStyle`: `Plain` (on the window), `Raised` (inside a card), `Selected` (the active toggle), `Marked` (Raised with
  an accent outline), `Ghost` (solid outline, an "add" action), `Dashed` (dashed outline, an optional setting).
  `Ui.DrawDashedPill` draws just the dashed outline.
- `Ui.ImageChip(id, label, drawImage, removeTooltip)` and `Ui.ImageChipWidth`: a pill with an image (drawn by your
  callback), a label and a remove x on hover; returns a `ChipAction` (None, Open, Remove). For "recently viewed" rows.
- `Ui.SpinningIconButton(id, icon, spinning)`: an `IconButton` whose glyph turns while a refresh runs. An overload takes a size, for a small one inline with a line of text.
- `Ui.HintButton(label, width)`: a Button-sized, warning-tinted and outlined button that names what to do first ("Go to a summoning bell") in place of an action that cannot run yet; never a faded control.
- `Ui.BeginDropdown(id, preview, width, minSize, maxSize, strong, flags)` / `Ui.EndDropdown()`: a ControlHeight combo
  whose popup you fill yourself, with `Ui.MenuRow(id, icon, label, count, current)` (a menu entry with a count) and
  `Ui.MenuRow(id, icon, label, ref value)` (a toggle entry with a check mark).
- `Ui.ConfirmRow(id, confirm, cancel, danger, enabled, why)`: a popup's or callout's closing row, right-aligned: the
  cancel as text, then the confirm (accent, or danger when it destroys something). Returns 1, -1 or 0.
- `Ui.IconChip(id, icon, count, on, tooltip)` and `Ui.ChipDivider()`: a filter chip with an icon and a count (named on
  hover) in a run of filters, and the thin rule between groups of them.
- `Ui.Divider(above, below, width)`: a Stroke line between groups, with Space gaps around it.
- `Ui.DrawTextRight(dl, right, y, text, color)`: right-aligned text in custom-drawn rows.
- `Badge.DrawAt(dl, pos, text, tone, limit, roomy)` and `Badge.HeightAt(roomy)`: a badge drawn with the draw list inside
  custom-drawn rows; returns where the next one starts.
- `StatCard.DrawCompact(size, label, value, unit, progress, progressColor, note, valueColor)`: a small stat tile for
  panels (regular mono value, a bar or a note).
- `Charts.RangeChart` (evenly spaced low / mid / high ranges with a dashed reference line and a hover tooltip),
  `Charts.TimeLine` (a time-scaled line with a dashed reference, for tooltips), `Charts.CellTrend` (a trend line
  drawn into a table cell without an item) and `Charts.ScoreBar` (label, bar and value on one line).

## Rules

- No plugin-specific code here (no logos, settings data or game logic). Each plugin keeps its own.
- Add new color themes at the end of `AccentTheme`: plugins store the value in their configs. Never remove one: retire it
  (leave the value, map it in `Theme.Resolve`, leave it out of `Theme.Choices`).

## Control rules

- Every control on a toolbar or title row is `Ui.ControlHeight` tall, whatever font is pushed: `Button`,
  `DangerButton`, `IconButton(id, icon)` (square), `SearchBox`, `Combo`, `MultiSelect`, `Segmented`, `FilterChip`,
  `TextButton`, `SwitchLabel`. Text after a control uses `AlignToControl`; a caption that starts a row uses `RowLabel`.
- `SmallButton` (`SmallButtonHeight`) is only for inline actions inside a panel, such as a row of links.
- One `primary` button per view or dialog, for its main action. Other actions are plain `Button`s, link-like ones
  `TextButton`s, destructive ones `DangerButton`s.
- Gaps come from `Space`: `Sm` between related controls, `Lg` between groups and between cards.

## License

MIT for the code. The fonts are under the SIL Open Font License 1.1 (see `fonts/OFL-*.txt`).
