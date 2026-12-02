using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using static Noetic.Prism.Theme;

namespace Noetic.Prism;

// A lightweight table for small static lists inside panels and tooltips (a few to a few dozen rows): the same header,
// cell padding and no-lines look as DataTable, 28 px rows, every cell vertically centred, numbers right-aligned in
// Mono. Not sortable or selectable; for long or interactive lists use DataTable. Does not nest.
//
//   private static readonly SimpleTable.Column[] Cols = [new("Place"), new("Qty", 56, AlignRight: true)];
//   if (SimpleTable.Begin("##where", Cols))
//   {
//       foreach (var l in locations)
//       {
//           SimpleTable.Row();
//           SimpleTable.Text(l.Label, Fg);
//           SimpleTable.Text(l.Quantity.ToString("N0"), Fg, mono: true);
//       }
//       SimpleTable.End();
//   }
public static class SimpleTable
{
    public sealed record Column(string Header, float Width = 0f, bool AlignRight = false)
    {
        internal string Label { get; } = Header.ToUpperInvariant();
    }

    public const float RowHeight = 28f;

    private static Column[] _columns = [];
    private static float _rowH;

    // Opens the table. With every column at a fixed width the table is as wide as its columns (works in tooltips);
    // otherwise it fills the available width. Call End only when this returns true.
    public static bool Begin(string id, Column[] columns, bool header = true, float rowHeight = RowHeight)
    {
        var stretch = false;
        foreach (var c in columns)
        {
            stretch |= c.Width <= 0;
        }
        var flags = ImGuiTableFlags.NoSavedSettings | ImGuiTableFlags.PadOuterX
            | (stretch ? ImGuiTableFlags.SizingStretchProp : ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.NoHostExtendX);
        using (ImRaii.PushStyle(ImGuiStyleVar.CellPadding, TableStyle.CellPadding))
        {
            if (!ImGui.BeginTable(id, columns.Length, flags))
            {
                return false;
            }
        }
        _columns = columns;
        _rowH = rowHeight;
        foreach (var c in columns)
        {
            ImGui.TableSetupColumn(c.Header, c.Width > 0 ? ImGuiTableColumnFlags.WidthFixed : ImGuiTableColumnFlags.WidthStretch, c.Width > 0 ? S(c.Width) : 0f);
        }
        if (header)
        {
            var headerH = S(MathF.Min(TableStyle.HeaderHeight, rowHeight));
            ImGui.TableNextRow(ImGuiTableRowFlags.None, headerH);
            for (var i = 0; i < columns.Length; i++)
            {
                if (ImGui.TableSetColumnIndex(i))
                {
                    TableStyle.HeaderCell(columns[i].Label, columns[i].AlignRight, ImGui.GetCursorScreenPos(), ImGui.GetContentRegionAvail().X, headerH, Muted);
                }
            }
        }
        return true;
    }

    public static void Row() => ImGui.TableNextRow(ImGuiTableRowFlags.None, S(_rowH));

    // Moves to the next cell and vertically centres content of `contentHeight` (0 = one text line) in the row.
    public static void Cell(float contentHeight = 0f)
    {
        ImGui.TableNextColumn();
        CenterLine(contentHeight);
    }

    // Vertically centres content of `contentHeight` (0 = one text line) from the top of the current cell.
    public static void CenterLine(float contentHeight = 0f)
    {
        var h = contentHeight > 0 ? contentHeight : ImGui.GetTextLineHeight();
        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + MathF.Max(0f, (S(_rowH) - h) * 0.5f));
    }

    // The next cell as one line of text: centred vertically, right-aligned when the column is, shortened to fit.
    public static void Text(string text, uint color, bool mono = false)
    {
        ImGui.TableNextColumn();
        var index = ImGui.TableGetColumnIndex();
        var right = index >= 0 && index < _columns.Length && _columns[index].AlignRight;
        string shown;
        using (mono ? Fonts.PushMono() : null)
        {
            CenterLine();
            var avail = ImGui.GetContentRegionAvail().X;
            shown = Ui.Fit(text, avail);
            if (right)
            {
                ImGui.SetCursorPosX(ImGui.GetCursorPosX() + MathF.Max(0f, avail - ImGui.CalcTextSize(shown).X));
            }
            Ui.Text(shown, color);
        }
        if (!ReferenceEquals(shown, text))
        {
            Ui.Tooltip(text); // shortened: the full text on hover
        }
    }

    // The next cell as a gil amount and the coin (see Gil for the sign and color rules): centred vertically,
    // right-aligned when the column is.
    public static void GilText(long amount, uint color = 0, bool signed = false, bool mono = true)
        => GilText(Gil.Format(amount, signed), Gil.Color(amount, signed, color), mono);

    public static void GilText(string text, uint color, bool mono = true)
    {
        ImGui.TableNextColumn();
        var index = ImGui.TableGetColumnIndex();
        var right = index >= 0 && index < _columns.Length && _columns[index].AlignRight;
        string shown;
        using (mono ? Fonts.PushMono() : null)
        {
            CenterLine();
            var avail = ImGui.GetContentRegionAvail().X;
            shown = Ui.Fit(text, MathF.Max(0f, avail - Gil.UnitWidth));
            if (right)
            {
                ImGui.SetCursorPosX(ImGui.GetCursorPosX() + MathF.Max(0f, avail - Gil.Width(shown)));
            }
            Gil.Draw(shown, color);
        }
        if (!ReferenceEquals(shown, text))
        {
            Ui.Tooltip(text);
        }
    }

    public static void End() => ImGui.EndTable();
}
