using System.IO.Abstractions;

namespace Terminal.Gui.Views;

public partial class FileDialog
{
    // Paths and entry names are compared case-insensitively on Windows only (the same rule the file system uses)
    private static readonly StringComparer _pathComparer = OperatingSystem.IsWindows () ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    // Keyed by the normalised full path of a folder that was left during this dialog's lifetime
    private readonly Dictionary<string, FolderViewMemory> _folderViewMemory = new (_pathComparer);

    /// <summary>What the dialog remembers about a folder it has left: the name of the selected entry (null for none or the parent entry), its row and the scroll offset.</summary>
    private sealed record FolderViewMemory (string? Name, int Index, int ViewportY);

    private static string FolderKey (IDirectoryInfo dir) => System.IO.Path.TrimEndingDirectorySeparator (dir.FullName);

    private static bool IsParentFolder (IDirectoryInfo folder, IDirectoryInfo candidateChild) =>
        candidateChild.Parent is { } parent && _pathComparer.Equals (FolderKey (parent), FolderKey (folder));

    // Records the selection and scroll offset of the folder that is about to be left (State, before it changes)
    private void RememberFolderView ()
    {
        if (State is null or SearchState)
        {
            return;
        }

        int row = _tableView.Value?.SelectedCell.Y ?? 0;

        _folderViewMemory [FolderKey (State.Directory)] = new (GetSelectedName (), Math.Max (row, 0), _tableView.Viewport.Y);
    }

    // Name of the selected entry; null when nothing is selected or the parent entry (..) is selected
    private string? GetSelectedName ()
    {
        if (State is null || _tableView.Value is null)
        {
            return null;
        }

        int row = _tableView.Value.SelectedCell.Y;

        if (row < 0 || row >= State.Children.Length || State.Children [row].IsParent)
        {
            return null;
        }

        return State.Children [row].FileSystemInfo?.Name;
    }

    // Row of the entry called name (never the parent entry) or, when there is none, the row at index clamped to the last row
    private int FindRow (string? name, int index)
    {
        FileSystemInfoStats [] children = State?.Children ?? [];

        if (name is { })
        {
            int found = Array.FindIndex (children, c => !c.IsParent && c.FileSystemInfo is { } fsi && _pathComparer.Equals (fsi.Name, name));

            if (found >= 0)
            {
                return found;
            }
        }

        return Math.Clamp (index, 0, Math.Max (children.Length - 1, 0));
    }

    // Selects the row for name (or index) and sets the scroll offset, then makes the selected row visible
    private void ApplySelection (string? name, int index, int viewportY)
    {
        // An empty folder has no row to select: the table has already cleared its selection when it was set
        if (State is null || State.Children.Length == 0)
        {
            _tableView.Viewport = _tableView.Viewport with { X = 0, Y = 0 };

            return;
        }

        _tableView.SetSelection (0, FindRow (name, index), false);
        _tableView.Viewport = _tableView.Viewport with { X = 0, Y = viewportY };
        _tableView.EnsureValidScrollOffsets ();
        _tableView.EnsureCursorIsVisible ();
    }

    // Shows the table for the folder that is now shown: the remembered entry and scroll offset, the folder just left
    // when going up to its parent, or the top of the list
    private void ShowFolderView (FileDialogState shown, IDirectoryInfo? left)
    {
        if (shown is SearchState)
        {
            ApplySelection (null, 0, 0);

            return;
        }

        if (_folderViewMemory.TryGetValue (FolderKey (shown.Directory), out FolderViewMemory? memory))
        {
            ApplySelection (memory.Name, memory.Index, memory.ViewportY);

            return;
        }

        if (left is { } && IsParentFolder (shown.Directory, left))
        {
            ApplySelection (left.Name, 0, 0);

            return;
        }

        ApplySelection (null, 0, 0);
    }

    // Selects the entry called name, keeping the scroll offset (used after the list was re-sorted or re-filtered)
    private void ReselectByName (string? name)
    {
        if (State is null || State.Children.Length == 0)
        {
            return;
        }

        _tableView.SetSelection (0, FindRow (name, 0), false);
        _tableView.EnsureCursorIsVisible ();
    }
}
