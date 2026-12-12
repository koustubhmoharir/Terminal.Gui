namespace Terminal.Gui.Views;

public partial class FileDialog
{
    /// <summary>The blank gutter text in front of each Filename cell when <see cref="FileDialogStyle.SelectionGutter"/> is set.</summary>
    internal const string SelectionGutterBlank = "  ";

    /// <summary>The mark drawn in the gutter of the selected row.</summary>
    internal const string SelectionGutterMark = "> ";

    // Rows the table scrolls per mouse wheel notch
    private const int WheelRowsPerNotch = 3;

    private const int NameColumn = 0;
    private const int ModifiedColumn = 2;
    private const int TypeColumn = 3;

    // Ages (in days) at which the Modified colour fades, see FileDialogStyle.RecentlyModifiedForeground
    private const int RecentlyModifiedDays = 1;
    private const int RecentlyModifiedWeekDays = 7;
    private const int RecentlyModifiedMonthDays = 30;

    /// <summary>Gets or sets the clock used to age the entries for <see cref="FileDialogStyle.RecentlyModifiedForeground"/>. Tests replace it.</summary>
    internal Func<DateTime> Clock { get; set; } = () => DateTime.Now;

    /// <summary>
    ///     Returns the foreground for the Modified column of an entry written at <paramref name="lastWriteTime"/>, blending from
    ///     <paramref name="normal"/> toward <paramref name="recent"/> by the age of the entry at <paramref name="now"/>.
    /// </summary>
    internal static Color GetRecentlyModifiedForeground (DateTime? lastWriteTime, DateTime now, Color normal, Color recent)
    {
        if (lastWriteTime is null)
        {
            return normal;
        }

        TimeSpan age = now - lastWriteTime.Value;

        // A future write time has a negative age, which counts as recent
        if (age <= TimeSpan.FromDays (RecentlyModifiedDays))
        {
            return recent;
        }

        if (age <= TimeSpan.FromDays (RecentlyModifiedWeekDays))
        {
            return BlendColor (normal, recent, 2.0 / 3.0);
        }

        if (age <= TimeSpan.FromDays (RecentlyModifiedMonthDays))
        {
            return BlendColor (normal, recent, 1.0 / 3.0);
        }

        return normal;
    }

    /// <summary>Returns the colour <paramref name="amount"/> of the way (0 to 1) from <paramref name="from"/> to <paramref name="to"/>, per RGB channel.</summary>
    internal static Color BlendColor (Color from, Color to, double amount)
    {
        return new Color (MixChannel (from.R, to.R, amount), MixChannel (from.G, to.G, amount), MixChannel (from.B, to.B, amount));
    }

    private static int MixChannel (byte from, byte to, double amount) => (int)Math.Round (from + ((to - from) * amount));

    // True for the table's selected row when the gutter look is on: that row is drawn in its own colours, not the selection colours
    private bool IsSelectionGutterRow (int row)
    {
        if (!Style.SelectionGutter)
        {
            return false;
        }

        return _tableView.Value is { } selection && selection.SelectedCell.Y == row;
    }

    private Color? GetCellForeground (int col, int row)
    {
        FileSystemInfoStats stats = RowToStats (row);

        if (col == ModifiedColumn && Style.RecentlyModifiedForeground is { } recent)
        {
            DateTime? lastWrite = stats.IsParent ? null : stats.LastWriteTime;

            return GetRecentlyModifiedForeground (lastWrite, Clock (), GetAttributeForRole (VisualRole.Normal).Foreground, recent);
        }

        // The name colour is not the file type colour, so it does not depend on UseColors
        if (col == NameColumn && Style.FilenameForeground is { } filename)
        {
            return filename;
        }

        if (!Style.UseColors || (Style.ColorTypeOnly && col != TypeColumn))
        {
            return null;
        }

        return Style.ColorProvider.GetColor (stats.FileSystemInfo!);
    }

    // Paints the gutter mark, and the selected name when the table has focus, over the cells of the selected row, after the
    // table has drawn its rows
    private void PaintSelectedRow ()
    {
        if (!Style.SelectionGutter || _tableView.Value is not { } selection || _tableView.Table is null || _tableView.Table.Rows == 0)
        {
            return;
        }

        if (_tableView.Style.GetColumnStyleIfAny (NameColumn) is { Visible: false })
        {
            return;
        }

        int row = selection.SelectedCell.Y;

        // Rows start below the header; the Name column starts at content X 0
        int line = _tableView.GetHeaderHeightIfAny () + row - _tableView.Viewport.Y;

        if (line < 0 || line >= _tableView.Viewport.Height)
        {
            return;
        }

        // The mark never takes the selection colours: it is drawn in the row's normal colours, focused or not
        _tableView.SetAttribute (GetSelectedRowNormal (row));

        int startCol = -_tableView.Viewport.X;

        for (int i = 0; i < SelectionGutterMark.Length; i++)
        {
            int col = startCol + i;

            if (col < 0 || col >= _tableView.Viewport.Width)
            {
                continue;
            }

            _tableView.AddStr (col, line, SelectionGutterMark [i].ToString ());
        }

        PaintSelectedFilename (row, line);
    }

    // Paints the name text (with its icon) of the selected row in Style.SelectedFilenameAttribute while the table has focus. The
    // gutter and the column's padding keep the colours the table gave them. The text is what the table drew, cut as it cuts it.
    private void PaintSelectedFilename (int row, int line)
    {
        if (!_tableView.HasFocus || Style.SelectedFilenameAttribute is not { } attribute)
        {
            return;
        }

        string shown = GetShownName (row, line);

        if (shown.Length <= SelectionGutterBlank.Length)
        {
            return;
        }

        _tableView.SetAttribute (attribute);

        int col = -_tableView.Viewport.X + SelectionGutterBlank.Length;

        foreach (string grapheme in GraphemeHelper.GetGraphemes (shown [SelectionGutterBlank.Length..]))
        {
            int width = grapheme.GetColumns ();

            // A glyph that is scrolled out of the viewport, or only partly in it, is left as the table drew it
            if (col >= 0 && col + width <= _tableView.Viewport.Width)
            {
                _tableView.AddStr (col, line, grapheme);
            }

            col += width;
        }
    }

    // The text of the selected row's Filename cell as the table draws it: the gutter and the name, cut to the column width the way
    // TableView.TruncateOrPad cuts it (by grapheme, with the column's truncation indicator), and without the padding.
    private string GetShownName (int row, int line)
    {
        string text = _tableView.Table! [row, NameColumn].ToString () ?? string.Empty;
        int cellWidth = GetNameCellWidth (line);

        if (text.GetColumns () < cellWidth)
        {
            return text;
        }

        string indicator = _tableView.Style.GetColumnStyleIfAny (NameColumn)?.TruncationIndicator ?? string.Empty;
        int indicatorWidth = indicator.GetColumns ();
        int reserve = indicatorWidth > 0 && indicatorWidth < cellWidth - 1 ? indicatorWidth : 0;
        StringBuilder shown = new ();
        int remaining = cellWidth;

        foreach (string grapheme in GraphemeHelper.GetGraphemes (text))
        {
            int width = grapheme.GetColumns ();

            if (remaining - width - reserve <= 0)
            {
                break;
            }

            shown.Append (grapheme);
            remaining -= width;
        }

        return shown.Append (reserve > 0 ? indicator : string.Empty).ToString ();
    }

    // The width the table gives the Filename cell, including the column separator: where the next visible column starts
    private int GetNameCellWidth (int line)
    {
        int contentWidth = _tableView.GetContentSize ().Width;

        for (int x = 0; x < contentWidth; x++)
        {
            if (_tableView.ScreenToCell (x - _tableView.Viewport.X, line) is { } cell && cell.X != NameColumn)
            {
                return x;
            }
        }

        // The Filename column is the only visible one
        return contentWidth + 1;
    }

    // The normal colours of the row's background, used for the gutter mark
    private Attribute GetSelectedRowNormal (int row)
    {
        Scheme baseScheme = _tableView.GetScheme ();

        if (_tableView.Table is null)
        {
            return baseScheme.Normal;
        }

        Scheme rowScheme = GetAlternateRowScheme (new RowColorGetterArgs (_tableView.Table, row)) ?? baseScheme;

        return rowScheme.Normal;
    }
}
