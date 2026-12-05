using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

// A virtualized, sortable, selectable table for large lists. Only visible rows are drawn (ImGuiListClipper), the sorted
// order is cached and recomputed only when the rows or the sort column change, and the whole row is one click target.
// Look: the shared quiet header (see TableStyle), no row lines or striping, 8 px cell padding, rows separated by height
// alone, hover and selection shown by a tint and an accent bar on the left edge.
//
// Usage: create once (not per frame) with column definitions; call Draw each frame with the current rows (pass the same
// list instance while the data is unchanged, so the sort cache holds). Cells draw through the helpers below (Text,
// RightText, CenterLine) so content is vertically centred and numbers are right-aligned in Mono.
public sealed class DataTable<T> where T : class
{
    public sealed record Column(
        string Header,
        Action<T> Draw,
        Comparison<T>? Compare = null,
        float Width = 0f,              // unscaled px; 0 = stretch
        bool DefaultSort = false,
        bool DefaultDescending = false,
        bool AlignRight = false,       // numbers: header label aligned with right-aligned values
        string? Tip = null)            // what the column means, shown when its header is hovered
    {
        internal string Label { get; } = Header.ToUpperInvariant();
    }

    public const float MainRowHeight = 48f;    // main page tables (icon, name over a muted line)
    public const float CompactRowHeight = 28f; // lists inside panels

    private readonly string _id;
    private readonly Column[] _columns;
    private IReadOnlyList<T>? _source;
    private T[] _sorted = [];
    private int _sortColumn = -1;
    private bool _descending;

    public float RowHeight { get; init; } = MainRowHeight; // unscaled

    // A panel behind the table (Frame fill, thin outline, 12 px corners, 6 px inside), as the page lists in the redesign.
    // Default: on for main tables, off for compact tables inside panels.
    public bool? Framed { get; init; }

    // Optional filter row under the header (column filters, as in Inventory Tools): called once per column with the
    // column index, the cursor at the cell's top-left. The row stays visible while scrolling and when nothing matches,
    // so a filter can always be cleared.
    public Action<int>? FilterCell { get; init; }

    public float FilterRowHeight { get; init; } = MainRowHeight; // unscaled

    public DataTable(string id, params Column[] columns)
    {
        _id = id;
        _columns = columns;
        for (var i = 0; i < columns.Length; i++)
        {
            if (columns[i].DefaultSort)
            {
                _sortColumn = i;
                _descending = columns[i].DefaultDescending;
            }
        }
    }

    // Draws the table filling `size` (0 = available space). Returns the row clicked this frame, if any. With no rows the
    // header stays and `emptyTitle` / `emptyBody` are shown centred in the table area.
    // The row right-clicked during the last Draw (null when none): open a context menu for it.
    public T? RightClicked { get; private set; }

    public T? Draw(IReadOnlyList<T> rows, T? selected, Vector2 size = default, string? emptyTitle = null, string? emptyBody = null)
    {
        RightClicked = default;
        var empty = rows.Count == 0;
        var flags = ImGuiTableFlags.Sortable | ImGuiTableFlags.SizingStretchProp | ImGuiTableFlags.PadOuterX
            | (empty ? ImGuiTableFlags.None : ImGuiTableFlags.ScrollY);
        var start = ImGui.GetCursorScreenPos();
        var avail = ImGui.GetContentRegionAvail();
        var outer = new Vector2(size.X > 0 ? size.X : avail.X, size.Y > 0 ? size.Y : avail.Y);
        if (Framed ?? RowHeight > CompactRowHeight)
        {
            var dl = ImGui.GetWindowDrawList();
            dl.AddRectFilled(start, start + outer, Fade(Frame), S(12));
            dl.AddRect(start, start + outer, Fade(Stroke), S(12));
            var inset = S(6);
            ImGui.SetCursorScreenPos(start + new Vector2(inset, inset));
            outer -= new Vector2(inset * 2, inset * 2);
            start += new Vector2(inset, inset);
        }
        using (ImRaii.PushStyle(ImGuiStyleVar.CellPadding, TableStyle.CellPadding))
        {
            if (!ImGui.BeginTable(_id, _columns.Length, flags, empty ? new Vector2(outer.X, 0) : outer))
            {
                return null;
            }
        }

        if (!empty)
        {
            ImGui.TableSetupScrollFreeze(0, FilterCell is null ? 1 : 2);
        }
        for (var i = 0; i < _columns.Length; i++)
        {
            var c = _columns[i];
            var colFlags = c.Width > 0 ? ImGuiTableColumnFlags.WidthFixed : ImGuiTableColumnFlags.WidthStretch;
            if (c.Compare is null)
            {
                colFlags |= ImGuiTableColumnFlags.NoSort;
            }
            if (c.DefaultSort)
            {
                colFlags |= ImGuiTableColumnFlags.DefaultSort | (c.DefaultDescending ? ImGuiTableColumnFlags.PreferSortDescending : 0);
            }
            ImGui.TableSetupColumn(c.Header, colFlags, c.Width > 0 ? S(c.Width) : 0f, (uint)i);
        }
        DrawHeader();
        if (FilterCell is { } filter)
        {
            ImGui.TableNextRow(ImGuiTableRowFlags.None, S(FilterRowHeight));
            for (var i = 0; i < _columns.Length; i++)
            {
                if (ImGui.TableSetColumnIndex(i))
                {
                    filter(i);
                }
            }
        }

        var specs = ImGui.TableGetSortSpecs();
        var resort = !ReferenceEquals(rows, _source);
        if (!specs.IsNull && specs.SpecsDirty)
        {
            if (specs.SpecsCount > 0)
            {
                _sortColumn = specs.Specs.ColumnIndex;
                _descending = specs.Specs.SortDirection == ImGuiSortDirection.Descending;
            }
            specs.SpecsDirty = false;
            resort = true;
        }
        if (resort)
        {
            _source = rows;
            _sorted = Sort(rows);
        }

        if (empty)
        {
            ImGui.EndTable();
            if (emptyTitle is not null)
            {
                var used = ImGui.GetCursorScreenPos().Y - start.Y;
                using var area = ImRaii.Child($"{_id}-empty", new Vector2(outer.X, MathF.Max(S(Space.Xl) * 4, outer.Y - used)), false, ImGuiWindowFlags.NoScrollbar);
                if (area)
                {
                    Ui.EmptyState(emptyTitle, emptyBody ?? "");
                }
            }
            return null;
        }

        T? clicked = null;
        var rowH = S(RowHeight);
        var clipper = new ImGuiListClipper();
        clipper.Begin(_sorted.Length, rowH);
        while (clipper.Step())
        {
            for (var i = clipper.DisplayStart; i < clipper.DisplayEnd; i++)
            {
                var row = _sorted[i];
                ImGui.TableNextRow(ImGuiTableRowFlags.None, rowH);
                ImGui.TableNextColumn();
                var cell = ImGui.GetCursorPos();
                var isSelected = ReferenceEquals(row, selected);
                bool pressed;
                using (ImRaii.PushColor(ImGuiCol.Header, 0u).Push(ImGuiCol.HeaderHovered, 0u).Push(ImGuiCol.HeaderActive, 0u))
                {
                    pressed = ImGui.Selectable($"##{_id}-{i}", isSelected, ImGuiSelectableFlags.SpanAllColumns | ImGuiSelectableFlags.AllowItemOverlap, new Vector2(0, rowH));
                }
                if (pressed)
                {
                    clicked = row;
                }
                if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
                {
                    RightClicked = row;
                }
                // Row highlight (RowLook): a rounded soft fill, with a thin accent outline when selected.
                var hovered = ImGui.IsItemHovered();
                if (isSelected || hovered)
                {
                    var min = ImGui.GetItemRectMin();
                    var max = ImGui.GetItemRectMax();
                    var dl = ImGui.GetWindowDrawList();
                    // clip to the scrolling rows: never over the header (or filter) rows a scrolled-away row slides under
                    var top = ImGui.GetWindowPos().Y + S(TableStyle.HeaderHeight) + (FilterCell is null ? 0 : S(FilterRowHeight));
                    var bottom = ImGui.GetWindowPos().Y + ImGui.GetWindowHeight();
                    dl.PushClipRect(new Vector2(min.X - S(2), MathF.Max(top, min.Y - S(2))), new Vector2(max.X + S(2), MathF.Min(bottom, max.Y + S(2))), false);
                    if (isSelected)
                    {
                        RowLook.Selected(dl, min, max);
                    }
                    else
                    {
                        RowLook.Hovered(dl, min, max);
                    }
                    dl.PopClipRect();
                }
                for (var c = 0; c < _columns.Length; c++)
                {
                    if (c > 0)
                    {
                        ImGui.TableNextColumn();
                        cell = ImGui.GetCursorPos();
                    }
                    ImGui.SetCursorPos(cell);
                    _columns[c].Draw(row);
                }
            }
        }
        clipper.End();
        ImGui.EndTable();
        return clicked;
    }

    // The quiet header (TableStyle) plus a small accent arrow on the sorted column. ImGui's own header cell still
    // handles clicks and sorting; its label and arrow are hidden.
    private void DrawHeader()
    {
        var headerH = S(TableStyle.HeaderHeight);
        ImGui.TableNextRow(ImGuiTableRowFlags.Headers, headerH);
        for (var i = 0; i < _columns.Length; i++)
        {
            if (!ImGui.TableSetColumnIndex(i))
            {
                continue;
            }
            var c = _columns[i];
            var cellMin = ImGui.GetCursorScreenPos();
            var cellW = ImGui.GetContentRegionAvail().X;
            using (ImRaii.PushColor(ImGuiCol.Text, 0u)
                .Push(ImGuiCol.TableHeaderBg, 0u)
                .Push(ImGuiCol.HeaderHovered, HoverFill)
                .Push(ImGuiCol.HeaderActive, HoverFill))
            {
                ImGui.TableHeader($"##{_id}-h{i}");
            }
            var hovered = ImGui.IsItemHovered();
            if (hovered && c.Tip is { Length: > 0 })
            {
                Ui.Tooltip(c.Tip);
            }
            var sorted = i == _sortColumn && c.Compare is not null;
            var label = TableStyle.HeaderCell(c.Label, c.AlignRight, cellMin, cellW, headerH, sorted || hovered ? Fg : Muted);
            if (sorted)
            {
                var arrow = (_descending ? FontAwesomeIcon.ArrowDown : FontAwesomeIcon.ArrowUp).ToIconString();
                using (Kit.PluginInterface.UiBuilder.IconFontFixedWidthHandle.Push())
                {
                    var font = ImGui.GetFont();
                    var size = ImGui.GetFontSize() * 0.8f;
                    var arrowW = ImGui.CalcTextSize(arrow).X * 0.8f;
                    var gap = S(Space.Xs);
                    var ax = c.AlignRight ? label.X - gap - arrowW : label.Y + gap;
                    var ay = cellMin.Y + (headerH - size) * 0.5f;
                    ImGui.GetWindowDrawList().AddText(font, size, new Vector2(ax, ay), Fade(AccentText), arrow);
                }
            }
        }
    }

    // Vertically centres the next single line of content (or one of `contentHeight`) in a row. Call at the start of a cell.
    public void CenterLine(float contentHeight = 0f)
    {
        var h = contentHeight > 0 ? contentHeight : ImGui.GetTextLineHeight();
        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + MathF.Max(0f, (S(RowHeight) - h) * 0.5f));
    }

    // An item-like cell: an optional icon (iconSize unscaled px) and a name over a muted line, centred in the row and
    // shortened to the cell. Main tables use it for their first column (MainRowHeight: "icon, name over a muted line").
    public void TwoLineCell(IconDrawer? icon, string title, string? sub, uint titleColor = 0, uint subColor = 0, float iconSize = 24f)
    {
        var top = ImGui.GetCursorScreenPos();
        var rowH = S(RowHeight);
        var x = top.X;
        if (icon is not null)
        {
            var size = S(iconSize);
            icon(ImGui.GetWindowDrawList(), new Vector2(x, top.Y + (rowH - size) * 0.5f), size);
            x += size + S(Space.Sm);
        }
        var w = top.X + ImGui.GetContentRegionAvail().X - x;
        float smallH = 0;
        if (sub is { Length: > 0 })
        {
            using (Fonts.PushSmall())
            {
                smallH = ImGui.GetTextLineHeight() + S(1);
            }
        }
        var lh = ImGui.GetTextLineHeight();
        var textTop = top.Y + (rowH - lh - smallH) * 0.5f;
        ImGui.SetCursorScreenPos(new Vector2(x, textTop));
        Ui.Text(Ui.Fit(title, w), titleColor == 0 ? Fg : titleColor);
        if (sub is { Length: > 0 })
        {
            ImGui.SetCursorScreenPos(new Vector2(x, textTop + lh + S(1)));
            using (Fonts.PushSmall())
            {
                Ui.Text(Ui.Fit(sub, w), subColor == 0 ? Muted : subColor);
            }
        }
    }

    // One line of text in the current cell, vertically centred and shortened with an ellipsis when it does not fit.
    public void Text(string text, uint color, bool mono = false)
    {
        using (mono ? Fonts.PushMono() : null)
        {
            CenterLine();
            Ui.Text(Ui.Fit(text, ImGui.GetContentRegionAvail().X), color);
        }
    }

    // Right-aligns a single line of text in the current cell (numbers: pass mono).
    public void RightText(string text, uint color, bool mono = false)
    {
        using (mono ? Fonts.PushMono() : null)
        {
            CenterLine();
            var w = ImGui.CalcTextSize(text).X;
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + MathF.Max(0f, ImGui.GetContentRegionAvail().X - w));
            Ui.Text(text, color);
        }
    }

    // A tick box in the current cell, for tables where rows are picked several at a time: an accent square with a check
    // when on, an outline when off, faded when the row cannot be picked. Drawing only: the caller toggles its own
    // selection from the row Draw returns as clicked (the whole row is the click target).
    public void CheckCell(bool on, bool enabled = true)
    {
        var box = S(16);
        CenterLine(box);
        var p = ImGui.GetCursorScreenPos() + new Vector2(S(Space.Xs), 0f);
        Ui.DrawCheckAt(ImGui.GetWindowDrawList(), p, box, on, enabled: enabled);
        ImGui.Dummy(new Vector2(box + S(Space.Xs), box));
    }

    // A gil amount and the coin in the current cell, vertically centred (see Gil for the sign and color rules).
    public void GilText(long amount, uint color = 0, bool signed = false, bool mono = true)
        => GilText(Gil.Format(amount, signed), Gil.Color(amount, signed, color), mono);

    public void GilText(string text, uint color, bool mono = true)
    {
        using (mono ? Fonts.PushMono() : null)
        {
            CenterLine();
            Gil.Draw(text, color);
        }
    }

    // A gil amount and the coin right-aligned in the current cell: the coins of a column line up at the right edge.
    public void GilRightText(long amount, uint color = 0, bool signed = false, bool mono = true)
        => GilRightText(Gil.Format(amount, signed), Gil.Color(amount, signed, color), mono);

    public void GilRightText(string text, uint color, bool mono = true)
    {
        using (mono ? Fonts.PushMono() : null)
        {
            CenterLine();
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + MathF.Max(0f, ImGui.GetContentRegionAvail().X - Gil.Width(text)));
            Gil.Draw(text, color);
        }
    }

    private T[] Sort(IReadOnlyList<T> rows)
    {
        if (_sortColumn < 0 || _sortColumn >= _columns.Length || _columns[_sortColumn].Compare is not { } compare)
        {
            return rows.ToArray();
        }
        var comparer = Comparer<T>.Create(_descending ? (a, b) => compare(b, a) : compare);
        return rows.OrderBy(r => r, comparer).ToArray(); // stable
    }
}

// Shared look of every table in the kit: cell padding and the quiet header (small uppercase muted labels, one thin
// rule below, no band).
public static class TableStyle
{
    public const float HeaderHeight = 32f; // unscaled

    public static Vector2 CellPadding => new(S(Space.Sm), 0f);

    // Draws a header label in a cell starting at `cellMin` and the rule under the header row. Returns the label's
    // horizontal extent (X = left, Y = right) so a sort arrow can sit beside it.
    public static Vector2 HeaderCell(string upperLabel, bool alignRight, Vector2 cellMin, float cellW, float headerH, uint color)
    {
        var dl = ImGui.GetWindowDrawList();
        float x, w;
        using (Fonts.PushSmallStrong())
        {
            var size = ImGui.CalcTextSize(upperLabel);
            w = size.X;
            x = alignRight ? cellMin.X + cellW - size.X : cellMin.X;
            dl.AddText(new Vector2(x, cellMin.Y + (headerH - size.Y) * 0.5f), Fade(color), upperLabel);
        }
        // the rule, drawn per cell (padding included) so it runs edge to edge across columns
        var pad = CellPadding.X; // the table keeps its own padding; the style value is popped after BeginTable
        var lineY = cellMin.Y + headerH - S(1);
        dl.AddLine(new Vector2(cellMin.X - pad, lineY), new Vector2(cellMin.X + cellW + pad, lineY), Fade(Stroke));
        return new Vector2(x, x + w);
    }
}
