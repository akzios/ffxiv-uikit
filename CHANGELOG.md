# Changelog

The kit is consumed as a git submodule pinned to a commit or a release tag.

## Unreleased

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
