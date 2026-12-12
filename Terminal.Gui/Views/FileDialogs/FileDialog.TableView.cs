using System.IO.Abstractions;

namespace Terminal.Gui.Views;

public partial class FileDialog
{
    private void TableViewHandleCommandNotBound (object? sender, CommandEventArgs e)
    {
        if (e.Context!.Command != Command.Context)
        {
            return;
        }

        if (e.Context.Binding is MouseBinding { MouseEvent: { Flags: MouseFlags.RightButtonClicked } mouse })
        {
            Point? clickedCell = _tableView.ScreenToCell (mouse.Position!.Value.X, mouse.Position!.Value.Y, out int? clickedCol);

            if (clickedCol is { })
            {
                // right click in a header
                ShowHeaderContextMenu (clickedCol.Value, mouse);
            }
            else if (clickedCell is { })
            {
                // right click in rest of table
                ShowCellContextMenu (clickedCell, mouse);
            }
        }

        if (e.Context.Binding is not KeyBinding)
        {
            return;
        }

        List<MenuItem> items = [new MenuItem (Strings.fdCtxNew, string.Empty, New),
                                new MenuItem (Strings.fdCtxRename, string.Empty, () => Rename (App)),
                                new MenuItem (Strings.fdCtxDelete, string.Empty, Delete)];
        items.AddRange (BrowserMenuItems.Select (create => create ()));
        PopoverMenu contextMenu = new (items);

        // Registering with the PopoverManager will ensure that the context menu is closed when the view is no longer focused
        // and the context menu is disposed when it is closed.
        App!.Popovers?.Register (contextMenu);

        Point pos = new (_tableView.FrameToScreen ().X + 15, _tableView.FrameToScreen ().Y + (_tableView.Value?.SelectedCell.Y ?? 0) + _tableView.GetHeaderHeight ());
        contextMenu.MakeVisible (pos);
    }

    /// <inheritdoc/>
    protected override bool OnDrawingContent (DrawContext? context)
    {
        if (string.IsNullOrWhiteSpace (_feedback))
        {
            return true;
        }

        int feedbackWidth = _feedback.GetColumns ();
        int feedbackPadLeft = (Viewport.Width - feedbackWidth) / 2 - 1;

        feedbackPadLeft = Math.Min (Viewport.Width, feedbackPadLeft);
        feedbackPadLeft = Math.Max (0, feedbackPadLeft);

        int feedbackPadRight = Viewport.Width - (feedbackPadLeft + feedbackWidth + 2);
        feedbackPadRight = Math.Min (Viewport.Width, feedbackPadRight);
        feedbackPadRight = Math.Max (0, feedbackPadRight);

        Move (0, Viewport.Height / 2);

        SetAttribute (new Attribute (Color.Red, GetAttributeForRole (VisualRole.Normal).Background));
        AddStr (new string (' ', feedbackPadLeft));
        AddStr (_feedback);
        AddStr (new string (' ', feedbackPadRight));

        return true;
    }

    internal void ApplySort ()
    {
        FileSystemInfoStats [] stats = State?.Children ?? [];

        // This portion is never reordered (always .. at top then folders)
        IOrderedEnumerable<FileSystemInfoStats> forcedOrder = stats.OrderByDescending (f => f.IsParent).ThenBy (f => f.IsDir ? -1 : 100);

        // This portion is flexible based on the column clicked (e.g. alphabetical)
        IOrderedEnumerable<FileSystemInfoStats> ordered = _currentSortIsAsc
                                                              ? forcedOrder.ThenBy (f => FileDialogTableSource.GetRawColumnValue (_currentSortColumn, f))
                                                              : forcedOrder.ThenByDescending (f => FileDialogTableSource.GetRawColumnValue (_currentSortColumn,
                                                                                                  f));

        State?.Children = ordered.ToArray ();

        _tableView.Update ();
    }

    internal void SortColumn (int col, bool isAsc)
    {
        string? selectedName = GetSelectedName ();

        // set a sort order
        _currentSortColumn = col;
        _currentSortIsAsc = isAsc;

        ApplySort ();
        ReselectByName (selectedName);
    }

    private string AspectGetter (object o)
    {
        var fsi = (IFileSystemInfo)o;

        if (o is IDirectoryInfo dir && _treeRoots.TryGetValue (dir, out string? getter))
        {
            // Directory has a special name e.g. 'Pictures'
            return getter;
        }

        return (Style.IconProvider.GetIconWithOptionalSpace (fsi) + fsi.Name).Trim ();
    }

    private void TableViewOnAccepted (object? sender, CommandEventArgs e)
    {
        // A double click on a header or on empty space below the rows is not a row activation
        if (e.Context?.Binding is MouseBinding { MouseEvent.Position: { } position } && _tableView.ScreenToCell (position.X, position.Y) is null)
        {
            return;
        }

        if (TryAcceptMulti ())
        {
            return;
        }

        if (TryEnterSelectedDirectory ())
        {
            //if (d == State?.Directory || d.FullName == State?.Directory.FullName)
            //{
            //    FinishAccept ();
            //}

            return;
        }

        // An empty directory (e.g. with ShowParentEntry off) has no row to accept
        if (_tableView.Value is null || _tableView.Table?.Rows == 0)
        {
            return;
        }

        FileSystemInfoStats stats = RowToStats (_tableView.Value.SelectedCell.Y);

        if (stats.FileSystemInfo is IFileInfo f)
        {
            Accept (f);
        }
    }

    private void ClearFeedback () => _feedback = null;

    private Scheme ColorGetter (CellColorGetterArgs args)
    {
        bool isSelectedRow = IsSelectionGutterRow (args.RowIndex);
        Color? customForeground = GetCellForeground (args.ColIdex, args.RowIndex);

        if (!Style.UseColors && customForeground is null && !isSelectedRow)
        {
            return args.RowScheme;
        }

        Color foreground = customForeground ?? GetAttributeForRole (VisualRole.Normal).Foreground;

        // With the default (no stripes) the dialog's normal background is used; with stripes the row's background is used
        // so that the stripe shows through
        Color background = Style.AlternateRowBackground is null ? GetAttributeForRole (VisualRole.Normal).Background : args.RowScheme.Normal.Background;

        // The selected row of the gutter look keeps its own colours, in bold, instead of the selection colours
        if (isSelectedRow)
        {
            Attribute selectedRowAttribute = new (foreground, background, TextStyle.Bold);

            return new Scheme
            {
                Normal = selectedRowAttribute,
                HotNormal = selectedRowAttribute,
                Focus = selectedRowAttribute,
                HotFocus = selectedRowAttribute,
                Active = selectedRowAttribute,
                HotActive = selectedRowAttribute,
                Disabled = args.RowScheme.Disabled
            };
        }

        // TODO: Add some kind of cache for this
        return new Scheme
        {
            Normal = new Attribute (foreground, background),
            HotNormal = new Attribute (foreground, background),
            Focus = args.RowScheme.Focus,
            HotFocus = args.RowScheme.HotFocus,
            Active = args.RowScheme.Active,
            HotActive = args.RowScheme.HotActive,
            Disabled = args.RowScheme.Disabled
        };
    }

    // Returns null (the table's normal scheme) unless stripes are on and the row is odd (index 1, 3, 5, ...), or the row is
    // the selected row of the selection gutter look. The scheme of an odd row keeps the table's foreground and selection
    // colours and only changes the background. The selected row of the gutter look has no selection colours, so the table
    // does not paint it with them.
    private Scheme? GetAlternateRowScheme (RowColorGetterArgs args)
    {
        bool isSelectedRow = IsSelectionGutterRow (args.RowIndex);
        bool isStripedRow = Style.AlternateRowBackground is not null && args.RowIndex % 2 == 1;

        if (!isStripedRow && !isSelectedRow)
        {
            return null;
        }

        Scheme baseScheme = _tableView.GetScheme ();
        Color? stripe = isStripedRow ? Style.AlternateRowBackground : null;

        Attribute Striped (Attribute attribute) => stripe is { } background ? WithBackground (attribute, background) : attribute;

        Attribute rowNormal = Striped (baseScheme.Normal);
        Attribute rowHotNormal = Striped (baseScheme.HotNormal);

        return new Scheme
        {
            Normal = rowNormal,
            HotNormal = rowHotNormal,
            Focus = isSelectedRow ? rowNormal : baseScheme.Focus,
            HotFocus = isSelectedRow ? rowHotNormal : baseScheme.HotFocus,
            Active = isSelectedRow ? rowNormal : baseScheme.Active,
            HotActive = isSelectedRow ? rowHotNormal : baseScheme.HotActive,
            Disabled = Striped (baseScheme.Disabled)
        };
    }

    private string GetProposedNewSortOrder (int clickedCol, out bool isAsc)
    {
        // work out new sort order
        if (_currentSortColumn == clickedCol && _currentSortIsAsc)
        {
            isAsc = false;

            return string.Format (Strings.fdCtxSortDesc, GetColumnName (clickedCol));
        }

        isAsc = true;

        return string.Format (Strings.fdCtxSortAsc, GetColumnName (clickedCol));
    }

    // The header text of a column without the blank gutter in front of the Filename header
    private string GetColumnName (int col) => _tableView.Table!.ColumnNames [col].TrimStart ();

    // Header text is drawn bold in the table's normal colours whether or not the table has focus, so it
    // does not look like the selected row when the table is focused. Style.HeaderBackground, when set, replaces the background.
    private Scheme HeaderColorGetter (HeaderColorGetterArgs args)
    {
        Attribute normal = args.RowScheme.Normal;
        Color background = Style.HeaderBackground ?? normal.Background;
        Attribute bold = new (normal.Foreground, background, normal.Style | TextStyle.Bold);

        return new Scheme
        {
            Normal = bold,
            Focus = bold,
            HotFocus = bold
        };
    }

    private static Attribute WithBackground (Attribute attribute, Color background) => new (attribute.Foreground, background, attribute.Style);

    private void HideColumn (int clickedCol)
    {
        ColumnStyle style = _tableView.Style.GetOrCreateColumnStyle (clickedCol);
        style.Visible = false;
        _tableView.Update ();
    }

    private FileSystemInfoStats RowToStats (int rowIndex) => State?.Children [rowIndex]!;

    private void ShowCellContextMenu (Point? clickedCell, Mouse e)
    {
        if (clickedCell is null)
        {
            return;
        }

        List<MenuItem> items = [new MenuItem (Strings.fdCtxNew, string.Empty, New),
                                new MenuItem (Strings.fdCtxRename, string.Empty, () => Rename (App)),
                                new MenuItem (Strings.fdCtxDelete, string.Empty, Delete)];
        items.AddRange (BrowserMenuItems.Select (create => create ()));
        PopoverMenu contextMenu = new (items);

        _tableView.SetSelection (clickedCell.Value.X, clickedCell.Value.Y, false);

        // Registering with the PopoverManager will ensure that the context menu is closed when the view is no longer focused
        // and the context menu is disposed when it is closed.
        App!.Popovers?.Register (contextMenu);

        contextMenu.MakeVisible (e.ScreenPosition);
    }

    private void ShowHeaderContextMenu (int clickedCol, Mouse e)
    {
        string sort = GetProposedNewSortOrder (clickedCol, out bool isAsc);

        PopoverMenu contextMenu = new ([
                                           new MenuItem (string.Format (Strings.fdCtxHide, StripArrows (GetColumnName (clickedCol))),
                                                         string.Empty,
                                                         () => HideColumn (clickedCol)),
                                           new MenuItem (StripArrows (sort), string.Empty, () => SortColumn (clickedCol, isAsc))
                                       ]);

        // Registering with the PopoverManager will ensure that the context menu is closed when the view is no longer focused
        // and the context menu is disposed when it is closed.
        App!.Popovers?.Register (contextMenu);

        contextMenu.MakeVisible (e.ScreenPosition);
    }

    private void SortColumn (int clickedCol)
    {
        string? selectedName = GetSelectedName ();

        GetProposedNewSortOrder (clickedCol, out bool isAsc);
        SortColumn (clickedCol, isAsc);

        _tableView.Table = new FileDialogTableSource (this, State, Style, _currentSortColumn, _currentSortIsAsc);

        // Setting the table selects the first row, so the selected entry is found again in the sorted list
        ReselectByName (selectedName);
    }

    private static string StripArrows (string columnName) => columnName.Replace (" (▼)", string.Empty).Replace (" (▲)", string.Empty);

    // Navigation keys: Backspace / Alt+Left = back, Shift+Backspace / Alt+Right = forward,
    // Left / Alt+Up = up to parent, Right = enter the selected directory (file rows fall through to the TableView).
    // TODO: Port this to use key bindings
    private bool TableView_KeyDown (Key keyEvent)
    {
        switch (keyEvent.KeyCode)
        {
            case KeyCode.Backspace:
            case KeyCode.AltMask | KeyCode.CursorLeft: return _history.Back ();

            case KeyCode.ShiftMask | KeyCode.Backspace:
            case KeyCode.AltMask | KeyCode.CursorRight: return _history.Forward ();

            case KeyCode.CursorLeft:
            case KeyCode.AltMask | KeyCode.CursorUp:
                _history.Up ();

                return true;

            case KeyCode.CursorRight: return TryEnterSelectedDirectory ();

            case KeyCode.Delete:
                Delete ();

                return true;

            case KeyCode.CtrlMask | KeyCode.R:
                Rename (App);

                return true;

            case KeyCode.CtrlMask | KeyCode.N:
                New ();

                return true;

            default: return false;
        }
    }

    private void TableViewOnMouseEvent (object? sender, Mouse mouse)
    {
        // The wheel scrolls the viewport and leaves the selection where it is (TableView would move the selection instead)
        if (TryScrollTableByWheel (mouse))
        {
            mouse.Handled = true;

            return;
        }

        if (!mouse.Flags.FastHasFlags (MouseFlags.LeftButtonClicked) || mouse.Position is not { } position)
        {
            return;
        }

        // Only a click on a header sorts; clicks on rows fall through to the TableView (selection)
        Point? cell = _tableView.ScreenToCell (position.X, position.Y, out int? clickedCol);

        if (cell is not null || clickedCol is null)
        {
            return;
        }

        SortColumn (clickedCol.Value);
        mouse.Handled = true;
    }

    // Scrolls the table's viewport by WheelRowsPerNotch rows per wheel notch, clamped to the content. Horizontal wheel is not handled here.
    private bool TryScrollTableByWheel (Mouse mouse)
    {
        if (mouse.Flags.FastHasFlags (MouseFlags.WheeledDown))
        {
            ScrollTableViewport (WheelRowsPerNotch);

            return true;
        }

        if (mouse.Flags.FastHasFlags (MouseFlags.WheeledUp))
        {
            ScrollTableViewport (-WheelRowsPerNotch);

            return true;
        }

        return false;
    }

    private void ScrollTableViewport (int rows)
    {
        int maxY = _tableView.MaxViewPort ().Y;
        int y = Math.Clamp (_tableView.Viewport.Y + rows, 0, maxY);

        _tableView.Viewport = _tableView.Viewport with { Y = y };
    }

    // BUGBUG: See https://github.com/tui-cs/Terminal.Gui/issues/5087#issuecomment-4328093883
    private void TableViewOnValueChanged (object? sender, ValueChangedEventArgs<TableSelection?> e)
    {
        if (_pushingState || !_tableView.HasFocus || _tableView.Value is null || _tableView.Table?.Rows == 0)
        {
            return;
        }

        if (_tableView.MultiSelect && _tableView.MultiSelectedRegions.Any ())
        {
            return;
        }

        FileSystemInfoStats stats = RowToStats (_tableView.Value.SelectedCell.Y);

        IFileSystemInfo? dest = stats.IsParent ? State!.Directory : stats.FileSystemInfo;

        try
        {
            _pushingState = true;

            SetPathToSelectedObject (dest);
            _tbPath.Autocomplete?.ClearSuggestions ();
        }
        finally
        {
            _pushingState = false;
        }
    }

    /// <summary>
    /// If the selected row is a directory (including the parent <c>..</c> row), enters it and returns <see langword="true"/>.
    /// Otherwise (file row, no selection or empty table) returns <see langword="false"/>.
    /// </summary>
    private bool TryEnterSelectedDirectory ()
    {
        if (_tableView.Value is null || _tableView.Table?.Rows == 0)
        {
            return false;
        }

        FileSystemInfoStats stats = RowToStats (_tableView.Value.SelectedCell.Y);

        if (stats.FileSystemInfo is not IDirectoryInfo d)
        {
            return false;
        }

        PushState (d, true);

        return true;
    }

    private void WriteStateToTableView ()
    {
        _tableView.Table = new FileDialogTableSource (this, State, Style, _currentSortColumn, _currentSortIsAsc);

        ApplySort ();
        _tableView.Update ();
    }
}
