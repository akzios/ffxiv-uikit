# ffxiv-uikit

**Noetic**, the shared UI kit for akzios FFXIV (Dalamud) plugins such as Foresight and Ledger: a dark, minimal look
with one accent color, built on Dalamud's ImGui bindings.

## What's inside

| File | What it gives you |
|---|---|
| `src/Theme.cs` | Design tokens (surfaces, text, status colors), the spacing scale (`Space`: 4, 8, 12, 16, 24), semantic `Tone`s, color themes (`AccentTheme`: Blurple, Teal, Steel blue, Pastel pink) and `StyleScope`, which applies the look to a window. |
| `src/Fonts.cs` | Inter, Space Grotesk and IBM Plex Mono as Dalamud font handles (`Fonts.PushBody()`, `PushHeading()`, `PushMono()`, `PushMonoLarge()`, ...). |
| `src/Ui.cs` | Components: page header, section labels, `Gap`, toolbar helpers (`ControlHeight`, `ToolbarSummary`, `TextButton`, `SwitchLabel`), settings rows, toggles, sliders, segmented controls, buttons (incl. `DangerButton`), filter chips, sidebar navigation, collapsible sections, theme picker, `Fit`. |
| `src/Card.cs` | `Card` (the one container, with an optional title row and action), `StatCard` (label, big mono value, unit, lines, progress) and `Callout` (info / warn / danger box). |
| `src/Badges.cs` | `Badge` (tinted status pill) and `Badge.Dot` (status dot). |
| `src/KeyValue.cs` | Label / value lists for detail panels and diagnostics. |
| `src/DataTable.cs` | Virtualized sortable selectable table for long lists, with an in-table empty state; `TableStyle`, the shared header look. |
| `src/SimpleTable.cs` | Small static tables inside panels and tooltips, same look as `DataTable`. |
| `src/Charts.cs` | `Sparkline`, `PairedBars`, `StackedArea`, `Meter` and legend items, drawn with the draw list in kit tokens. |
| `src/Kit.cs` | `Kit.Init(pluginInterface)`: call once at plugin start. |
| `fonts/` | The typefaces and their SIL Open Font License files. |

## Use it in a plugin

1. Add the repo as a submodule: `git submodule add https://github.com/akzios/ffxiv-uikit.git ffxiv-uikit`
2. Import it in the plugin's `.csproj`: `<Import Project="..\ffxiv-uikit\Noetic.props" />`
   The sources compile into the plugin's own DLL, and the font licenses are copied to `licenses/`.
3. At startup:
   ```csharp
   Noetic.Kit.Init(pluginInterface);
   Noetic.Fonts.Instance = new Noetic.Fonts(pluginInterface.UiBuilder.FontAtlas);
   Noetic.Theme.Apply(config.Theme); // the user's chosen color theme
   ```
4. Draw a window with the look:
   ```csharp
   using var style = new Noetic.StyleScope();
   using var font = Noetic.Fonts.PushBody();
   Noetic.Ui.Toggle("##x", ref enabled);
   ```

In CI, check out submodules (`actions/checkout` with `submodules: true`).

## Rules

- No plugin-specific code here (no logos, settings data or game logic). Each plugin keeps its own.
- Add new color themes at the end of `AccentTheme`: plugins store the value in their configs.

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
