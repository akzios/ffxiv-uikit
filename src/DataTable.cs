using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using static Noetic.Theme;

namespace Noetic;

// A virtualized, sortable, selectable table for large lists. Only visible rows are drawn (ImGuiListClipper), the sorted
// order is cached and recomputed only when the rows or the sort column change, and the whole row is one click target.
//
// Usage: create once (not per frame) with column definitions; call Draw each frame with the current rows (pass the same
// list instance while the data is unchanged, so the sort cache holds).
public sealed class DataTable<T> where T : class
{
    public sealed record Column(
        string Header,
        Action<T> Draw,
        Comparison<T>? Compare = null,
        float Width = 0f,              // unscaled px; 0 = stretch
        bool DefaultSort = false,
        bool DefaultDescending = false);

    private readonly string _id;
    private readonly Column[] _columns;
    private IReadOnlyList<T>? _source;
    private T[] _sorted = [];
    private int _sortColumn = -1;
    private bool _descending;

    public float RowHeight { get; init; } = 34f; // unscaled

    // Horizontal lines between rows. Off gives a cleaner list where rows are separated by spacing and the hover bar.
    public bool RowLines { get; init; } = true;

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

    // Draws the table filling `size` (0 = available space). Returns the row clicked this frame, if any.
    public T? Draw(IReadOnlyList<T> rows, T? selected, Vector2 size = default)
    {
        var flags = ImGuiTableFlags.ScrollY | ImGuiTableFlags.Sortable | ImGuiTableFlags.SizingStretchProp | ImGuiTableFlags.PadOuterX
            | (RowLines ? ImGuiTableFlags.BordersInnerH | ImGuiTableFlags.RowBg : ImGuiTableFlags.None);
        if (!ImGui.BeginTable(_id, _columns.Length, flags, size))
        {
            return null;
        }

        ImGui.TableSetupScrollFreeze(0, 1);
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
        using (Fonts.PushSmallStrong())
        {
            ImGui.TableHeadersRow();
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
                var start = ImGui.GetCursorPos();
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
                // Row highlight: a tinted fill plus an accent bar on the left edge (stronger when selected).
                var hovered = ImGui.IsItemHovered();
                if (isSelected || hovered)
                {
                    ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg1, isSelected ? AccentSoft : HoverFill);
                    var min = ImGui.GetItemRectMin();
                    ImGui.GetWindowDrawList().AddRectFilled(min, min + new Vector2(S(3), rowH), isSelected ? Accent : WithAlpha(Accent, 0.55f), S(2));
                }
                for (var c = 0; c < _columns.Length; c++)
                {
                    if (c > 0)
                    {
                        ImGui.TableNextColumn();
                        start = ImGui.GetCursorPos();
                    }
                    ImGui.SetCursorPos(start);
                    _columns[c].Draw(row);
                }
            }
        }
        clipper.End();
        ImGui.EndTable();
        return clicked;
    }

    // Vertically centers the next single line of content in a row of the table's height. Call at the start of a cell.
    public void CenterLine(float contentHeight = 0f)
    {
        var h = contentHeight > 0 ? contentHeight : ImGui.GetTextLineHeight();
        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + MathF.Max(0f, (S(RowHeight) - h) * 0.5f));
    }

    // Right-aligns a single line of text in the current cell.
    public void RightText(string text, uint color)
    {
        CenterLine();
        var w = ImGui.CalcTextSize(text).X;
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + MathF.Max(0f, ImGui.GetContentRegionAvail().X - w));
        Ui.Text(text, color);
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
