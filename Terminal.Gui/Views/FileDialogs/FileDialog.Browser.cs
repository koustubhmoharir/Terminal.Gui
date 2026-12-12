namespace Terminal.Gui.Views;

public partial class FileDialog
{
    private FileDialogBrowserState? _pendingBrowserState;
    private FileDialogFolderView? _pendingSearchSelection;

    /// <summary>Additional commands shown in the file list context menu.</summary>
    public IList<Func<MenuItem>> BrowserMenuItems { get; } = new List<Func<MenuItem>> ();

    private bool RejectFileOperation (string operation, string path)
    {
        string? message = FileOperationGuard?.Invoke (operation, path);
        if (message is null)
        {
            return false;
        }
        _feedback = message;
        SetNeedsDraw ();
        return true;
    }

    /// <summary>File to reveal when the dialog initializes.</summary>
    public string? InitialRevealPath { get; set; }

    /// <summary>Fallback directory used if the saved directory and its ancestors cannot be read.</summary>
    public string? BrowserFallbackDirectory { get; set; }

    private bool CanBrowse (string path)
    {
        try
        {
            if (!_fileSystem!.Directory.Exists (path))
            {
                return false;
            }
            using var entries = _fileSystem.Directory.EnumerateFileSystemEntries (path).GetEnumerator ();
            entries.MoveNext ();
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return false;
        }
    }

    /// <summary>The directory currently displayed by the browser.</summary>
    public string? BrowserDirectory => State?.Directory.FullName;

    /// <summary>The selected entry, if any.</summary>
    public string? BrowserSelectedPath => State is { } && _tableView.Value is { } selection
        && selection.SelectedCell.Y >= 0 && selection.SelectedCell.Y < State.Children.Length
        ? State.Children [selection.SelectedCell.Y].FileSystemInfo?.FullName : null;

    /// <summary>Displays the browser's context commands at the current selection.</summary>
    public void ShowBrowserMenu ()
    {
        List<MenuItem> items = [new MenuItem (Strings.fdCtxNew, string.Empty, New),
                                new MenuItem (Strings.fdCtxRename, string.Empty, () => Rename (App)),
                                new MenuItem (Strings.fdCtxDelete, string.Empty, Delete)];
        items.AddRange (BrowserMenuItems.Select (create => create ()));
        PopoverMenu menu = new (items);
        App?.Popovers?.Register (menu);
        menu.MakeVisible (new Point (_tableView.FrameToScreen ().X, _tableView.FrameToScreen ().Y));
    }

    /// <summary>Optional guard for rename and delete. Return a message to reject the operation.</summary>
    public Func<string, string, string?>? FileOperationGuard { get; set; }

    /// <summary>Captures plain data. This also cancels any outstanding search.</summary>
    public FileDialogBrowserState CaptureBrowserState ()
    {
        string directory = State?.Directory.FullName ?? Path;
        FileDialogFolderView current = new (directory, GetSelectedName (), Math.Max (_tableView.Value?.SelectedCell.Y ?? 0, 0), _tableView.Viewport.Y);
        List<FileDialogFolderView> folders = _folderViewMemory.Select (p => new FileDialogFolderView (p.Key, p.Value.Name, p.Value.Index, p.Value.ViewportY)).ToList ();
        if (State is not SearchState)
        {
            folders.RemoveAll (f => _pathComparer.Equals (f.Directory, directory));
            folders.Add (current);
        }
        string focus = _tbFind.HasFocus ? "search" : _tbPath.HasFocus ? "path" : _typeFilterDropDown?.HasFocus == true ? "filter" : "list";
        FileDialogBrowserState result = new (directory, Path, _tbFind.Text, Math.Max (0, AllowedTypes.IndexOf (CurrentFilter!)), _currentSortColumn, _currentSortIsAsc, focus, folders, _history.CaptureBack (), _history.CaptureForward (), current);
        CancelSearch ();
        return result;
    }

    /// <summary>Restores browser data when the dialog initializes, re-enumerating the directory.</summary>
    public void RestoreBrowserState (FileDialogBrowserState state) => _pendingBrowserState = state ?? throw new ArgumentNullException (nameof (state));

    private void ApplyBrowserState (FileDialogBrowserState state)
    {
        _currentSortColumn = Math.Clamp (state.SortColumn, 0, 3);
        _currentSortIsAsc = state.SortAscending;
        if (state.FilterIndex >= 0 && state.FilterIndex < AllowedTypes.Count && _typeFilterDropDown is { })
            _typeFilterDropDown.Value = AllowedTypes [state.FilterIndex].ToString () ?? string.Empty;
        _history.Restore (state.Back, state.Forward, item => new FileDialogState (StringToDirectoryInfo (item.Directory), this, true) { Path = item.Path });
        var dir = StringToDirectoryInfo (state.Directory);
        while (!CanBrowse (dir.FullName) && dir.Parent is { })
        {
            dir = dir.Parent;
        }
        if (!CanBrowse (dir.FullName) && BrowserFallbackDirectory is { })
            dir = StringToDirectoryInfo (BrowserFallbackDirectory);
        PushState (new FileDialogState (dir, this), false, true, false);

        // After PushState, which remembers the folder the dialog loaded first (the current directory) with its first row selected
        _folderViewMemory.Clear ();

        foreach (FileDialogFolderView folder in state.Folders)
        {
            _folderViewMemory [System.IO.Path.TrimEndingDirectorySeparator (folder.Directory)] = new FolderViewMemory (folder.Name, folder.Index, folder.ViewportY);
        }

        bool restoredDirectory = _pathComparer.Equals (dir.FullName, state.Directory);
        if (restoredDirectory && state.Focus == "path")
        {
            Path = state.Path;
        }

        if (state.Search.Length > 0)
        {
            _pendingSearchSelection = state.Current;
            _tbFind.Text = state.Search;
        }
        else
        {
            ApplySelection (state.Current.Name, state.Current.Index, state.Current.ViewportY);
            if (state.Focus != "path" && State?.Children.Length > 0 && _tableView.Value is { } selected
                && !State.Children [selected.SelectedCell.Y].IsParent)
                ShowSelectedPath (State.Children [selected.SelectedCell.Y].FileSystemInfo);
        }
        switch (state.Focus)
        {
            case "search": _tbFind.SetFocus (); break;
            case "path": _tbPath.SetFocus (); break;
            case "filter": _typeFilterDropDown?.SetFocus (); break;
            default: _tableView.SetFocus (); break;
        }
        UpdateNavigationVisibility ();
        if (!restoredDirectory)
            _feedback = $"{state.Directory} is unavailable; showing {dir.FullName}.";
    }

    /// <summary>Refreshes the listing, retaining the current selection.</summary>
    public void RefreshBrowser ()
    {
        string? name = GetSelectedName ();
        int row = _tableView.Value?.SelectedCell.Y ?? 0, y = _tableView.Viewport.Y;
        if (State is SearchState search)
        {
            _pendingSearchSelection = new FileDialogFolderView (search.Directory.FullName, name, row, y);
            PushState (new SearchState (search.Directory, this, _tbFind.Text), false, true, false);
        }
        else if (State is { })
        {
            RefreshState ();
            ApplySelection (name, row, y);
        }
    }

    /// <summary>Navigates to a file's folder and selects it.</summary>
    public void RevealBrowserFile (string path)
    {
        string? folder = System.IO.Path.GetDirectoryName (System.IO.Path.GetFullPath (path));
        if (folder is null)
        {
            return;
        }
        if (_tbFind.Text.Length > 0)
        {
            _tbFind.Text = string.Empty;
        }
        PushState (StringToDirectoryInfo (folder), true);
        ApplySelection (System.IO.Path.GetFileName (path), 0, 0);
        if (State?.Children.Length > 0 && _tableView.Value is { } selected)
            ShowSelectedPath (State.Children [selected.SelectedCell.Y].FileSystemInfo);
    }
}
