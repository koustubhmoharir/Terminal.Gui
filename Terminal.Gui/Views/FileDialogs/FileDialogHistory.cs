using System.IO.Abstractions;

namespace Terminal.Gui.Views;

internal class FileDialogHistory (FileDialog dlg)
{
    private readonly Stack<FileDialogState> _back = new ();
    private readonly Stack<FileDialogState> _forward = new ();

    internal IReadOnlyList<FileDialogHistoryEntry> CaptureBack () => _back.Select (s => new FileDialogHistoryEntry (s.Directory.FullName, s.Path)).ToArray ();
    internal IReadOnlyList<FileDialogHistoryEntry> CaptureForward () => _forward.Select (s => new FileDialogHistoryEntry (s.Directory.FullName, s.Path)).ToArray ();

    internal void Restore (IReadOnlyList<FileDialogHistoryEntry> back, IReadOnlyList<FileDialogHistoryEntry> forward, Func<FileDialogHistoryEntry, FileDialogState> create)
    {
        _back.Clear ();
        _forward.Clear ();
        foreach (FileDialogHistoryEntry item in back.Reverse ()) _back.Push (create (item));
        foreach (FileDialogHistoryEntry item in forward.Reverse ()) _forward.Push (create (item));
    }

    public bool Back ()
    {
        IDirectoryInfo? goTo = null;
        string? restorePath = null;

        if (CanBack ())
        {
            FileDialogState backTo = _back.Pop ();
            goTo = backTo.Directory;
            restorePath = backTo.Path;
        }
        else if (CanUp ())
        {
            goTo = dlg.State?.Directory.Parent;
        }

        // nowhere to go
        if (goTo is null)
        {
            return false;
        }

        _forward.Push (dlg.State ?? throw new InvalidOperationException ());
        // The selection and scroll offset of the folder come from the dialog's folder memory
        dlg.PushState (goTo, false, true, false, restorePath);

        return true;
    }

    internal bool CanBack () => _back.Count > 0;
    internal bool CanForward () => _forward.Count > 0;
    internal bool CanUp () => dlg.State?.Directory.Parent != null;
    internal void ClearForward () => _forward.Clear ();

    internal bool Forward ()
    {
        if (_forward.Count <= 0)
        {
            return false;
        }
        dlg.PushState (_forward.Pop ().Directory, true, true, false);

        return true;
    }

    internal void Push (FileDialogState? state, bool clearForward)
    {
        if (state is null)
        {
            return;
        }

        // if changing to a new directory push onto the Back history
        if (_back.Count != 0 && _back.Peek ().Directory.FullName == state.Directory.FullName)
        {
            return;
        }
        _back.Push (state);

        if (clearForward)
        {
            ClearForward ();
        }
    }

    internal bool Up ()
    {
        IDirectoryInfo? parent = dlg.State?.Directory.Parent;

        if (parent is null)
        {
            return false;
        }
        // Records the folder being left (so Back returns to it) and clears Forward, like any other navigation
        dlg.PushState (parent, true);

        return true;
    }
}
