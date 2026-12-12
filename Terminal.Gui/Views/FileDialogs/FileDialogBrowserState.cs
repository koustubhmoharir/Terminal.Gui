namespace Terminal.Gui.Views;

/// <summary>Plain, session-owned state for restoring a file browser.</summary>
public sealed record FileDialogBrowserState (
    string Directory, string Path, string Search, int FilterIndex, int SortColumn, bool SortAscending,
    string Focus, IReadOnlyList<FileDialogFolderView> Folders,
    IReadOnlyList<FileDialogHistoryEntry> Back, IReadOnlyList<FileDialogHistoryEntry> Forward,
    FileDialogFolderView Current);

/// <summary>A folder's selection and viewport.</summary>
public sealed record FileDialogFolderView (string Directory, string? Name, int Index, int ViewportY);

/// <summary>A navigation history entry.</summary>
public sealed record FileDialogHistoryEntry (string Directory, string Path);
