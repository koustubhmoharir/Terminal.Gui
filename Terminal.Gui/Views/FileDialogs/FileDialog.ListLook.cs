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

        if (!Style.UseColors || (Style.ColorFilenameOnly && col != NameColumn))
        {
            return null;
        }

        return Style.ColorProvider.GetColor (stats.FileSystemInfo!);
    }

    // Paints the gutter mark over the blank gutter cells of the selected row, after the table has drawn its rows
    private void PaintSelectionGutter ()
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

        Attribute attribute = _tableView.HasFocus ? _tableView.GetScheme ().Focus : GetSelectedRowNormal (row);
        _tableView.SetAttribute (attribute);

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
    }

    // The normal colours of the row's background, used for the gutter mark when the table does not have focus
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
