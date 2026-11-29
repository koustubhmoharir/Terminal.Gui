// Claude - Haiku 5.5

using System.IO.Abstractions.TestingHelpers;
using System.Reflection;

namespace UnitTests.Views;

public class FileDialogStyleOptionsTests : TestDriverBase
{
    [Fact]
    public void Defaults_KeepNavigationParentTreeAndStripesAsBefore ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = new ();
        fileSystem.AddFile ("/test-dir/a.txt", new MockFileData ("a"));
        fileSystem.AddFile ("/test-dir/b.txt", new MockFileData ("b"));

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");

        Assert.True (dialog.Style.ShowNavigationButtons);
        Assert.True (dialog.Style.ShowParentEntry);
        Assert.True (dialog.Style.ShowTreeToggle);
        Assert.Null (dialog.Style.AlternateRowBackground);

        Assert.True (GetField<Button> (dialog, "_btnUp").Visible);
        Assert.NotNull (GetField<Button> (dialog, "_btnTreeToggle").SuperView);
        Assert.True (dialog.State!.Children [0].IsParent);

        // No stripes: the two file rows share a background
        TableView tableView = GetField<TableView> (dialog, "_tableView");
        Cell [,] contents = Render (driver, dialog, tableView);
        Color? first = Background (contents, "a.txt");
        Color? second = Background (contents, "b.txt");

        Assert.Equal (first, second);
    }

    [Fact]
    public void ShowNavigationButtons_False_HidesButtons_AndTableStartsBelowPathField ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = new ();
        fileSystem.AddFile ("/test-dir/sub/file.txt", new MockFileData ("x"));

        // Back is only visible once there is history, which is when the navigation row is occupied
        using FileDialog withNav = CreateDialog (driver, fileSystem, "/test-dir");
        withNav.PushState (fileSystem.DirectoryInfo.New ("/test-dir/sub"), true);
        int headerWithNav = FindRow (RenderDialog (driver, withNav), "Filename");

        // A separate driver so the second render does not show stale cells from the first
        IDriver driverWithoutNav = CreateTestDriver (100, 30);
        using FileDialog withoutNav = CreateDialog (driverWithoutNav, fileSystem, "/test-dir", d => d.Style.ShowNavigationButtons = false);
        withoutNav.PushState (fileSystem.DirectoryInfo.New ("/test-dir/sub"), true);
        TextField path = GetField<TextField> (withoutNav, "_tbPath");
        View container = GetField<View> (withoutNav, "_tableViewContainer");
        int headerWithout = FindRow (RenderDialog (driverWithoutNav, withoutNav), "Filename");

        Assert.False (GetField<Button> (withoutNav, "_btnUp").Visible);
        Assert.False (GetField<Button> (withoutNav, "_btnBack").Visible);
        Assert.False (GetField<Button> (withoutNav, "_btnForward").Visible);

        // The row the buttons occupied is gone, but one blank row separates the path field from the table container
        Assert.Equal (path.Frame.Bottom + 1, container.Frame.Y);

        // The header is higher than when the navigation row is shown
        Assert.True (headerWithout < headerWithNav);
    }

    [Fact]
    public void ShowNavigationButtons_False_KeepsUpAndBackShortcuts ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = new ();
        fileSystem.AddFile ("/test-dir/sub/file.txt", new MockFileData ("x"));

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir/sub", d => d.Style.ShowNavigationButtons = false);
        TableView tableView = GetField<TableView> (dialog, "_tableView");

        tableView.NewKeyDownEvent (new Key (KeyCode.AltMask | KeyCode.CursorUp));
        Assert.Equal ("/test-dir", dialog.State!.Directory.FullName);

        tableView.NewKeyDownEvent (new Key (KeyCode.Backspace));
        Assert.Equal ("/test-dir/sub", dialog.State!.Directory.FullName);
    }

    [Fact]
    public void ShowParentEntry_False_OmitsParentRow ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = new ();
        fileSystem.AddFile ("/test-dir/sub/file.txt", new MockFileData ("x"));

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir/sub", d => d.Style.ShowParentEntry = false);

        Assert.DoesNotContain (dialog.State!.Children, c => c.IsParent);
        Assert.Equal ("file.txt", dialog.State.Children [0].Name);
        Assert.Equal (1, GetField<TableView> (dialog, "_tableView").Table!.Rows);
    }

    [Fact]
    public void ShowParentEntry_False_EmptyDirectory_KeysAndClicksDoNotThrow ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = new ();
        fileSystem.AddDirectory ("/test-dir/empty");

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir/empty", d => d.Style.ShowParentEntry = false);
        TableView tableView = GetField<TableView> (dialog, "_tableView");
        Render (driver, dialog, tableView);

        Assert.Equal (0, tableView.Table!.Rows);

        Exception? error = Record.Exception (() =>
                                             {
                                                 tableView.NewKeyDownEvent (Key.Enter);
                                                 tableView.NewKeyDownEvent (Key.Delete);
                                                 tableView.NewKeyDownEvent (new Key (KeyCode.CtrlMask | KeyCode.R));
                                                 tableView.NewKeyDownEvent (new Key (KeyCode.CursorRight));
                                                 tableView.NewKeyDownEvent (new Key (KeyCode.A));
                                                 tableView.NewMouseEvent (new Mouse { Position = new Point (0, 2), Flags = MouseFlags.RightButtonClicked });
                                             });

        Assert.Null (error);
        Assert.Null (dialog.Result);
        Assert.Equal ("/test-dir/empty", dialog.State!.Directory.FullName);
    }

    [Fact]
    public void ShowTreeToggle_False_RemovesTreeButton_FromButtonRow ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = new ();
        fileSystem.AddFile ("/test-dir/file.txt", new MockFileData ("x"));

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir", d => d.Style.ShowTreeToggle = false);
        Button tree = GetField<Button> (dialog, "_btnTreeToggle");
        Button cancel = GetField<Button> (dialog, "_btnCancel");
        Button ok = GetField<Button> (dialog, "_btnOk");

        Assert.Null (tree.SuperView);
        Assert.Null (FindText (RenderDialog (driver, dialog), "Tree"));
        Assert.True (cancel.SuperView is { });
        Assert.True (ok.SuperView is { });
    }

    [Fact]
    public void ShowTreeToggle_False_TypeFilter_IsOnButtonRowAtLeft_AndReachableByTab ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = new ();
        fileSystem.AddFile ("/test-dir/file.txt", new MockFileData ("x"));

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir", d =>
                                                                                  {
                                                                                      d.Style.ShowTreeToggle = false;
                                                                                      d.AllowedTypes = [new AllowedType ("Text", ".txt")];
                                                                                  });
        DropDownList filter = GetField<DropDownList> (dialog, "_typeFilterDropDown")!;
        Button cancel = GetField<Button> (dialog, "_btnCancel");
        Button ok = GetField<Button> (dialog, "_btnOk");

        RenderDialog (driver, dialog);

        Assert.True (filter.Visible);
        Assert.Equal (cancel.SuperView, filter.SuperView);
        Assert.Equal (cancel.FrameToScreen ().Y, filter.FrameToScreen ().Y);
        Assert.Equal (ok.FrameToScreen ().Y, filter.FrameToScreen ().Y);
        Assert.True (filter.FrameToScreen ().X < cancel.FrameToScreen ().X);

        // The filter is a tab stop in the button row's focus chain, and it comes before Cancel and OK
        View [] buttonRowChain = cancel.SuperView!.GetFocusChain (NavigationDirection.Forward, TabBehavior.TabStop);

        Assert.Contains (filter, buttonRowChain);
        Assert.Equal (filter, buttonRowChain [0]);
    }

    // Claude - Haiku 5.5
    [Fact]
    public void ShowTreeToggle_False_NoSplitterBorder_TableStartsAtPathBoxX ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = new ();
        fileSystem.AddFile ("/test-dir/file.txt", new MockFileData ("x"));

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir", d => d.Style.ShowTreeToggle = false);
        TextField path = GetField<TextField> (dialog, "_tbPath");
        View container = GetField<View> (dialog, "_tableViewContainer");
        TableView tableView = GetField<TableView> (dialog, "_tableView");

        Cell [,] contents = RenderDialog (driver, dialog);

        Assert.Equal (0, container.Border.Thickness.Left);
        Assert.Equal (path.FrameToScreen ().X, tableView.FrameToScreen ().X);
        Assert.Null (FindText (contents, "┆"));
    }

    // Claude - Haiku 5.5
    [Fact]
    public void ShowTreeToggle_True_SplitterBorder_IsDrawnLeftOfTable ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = new ();
        fileSystem.AddFile ("/test-dir/file.txt", new MockFileData ("x"));

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");
        View container = GetField<View> (dialog, "_tableViewContainer");

        Cell [,] contents = RenderDialog (driver, dialog);

        Assert.Equal (1, container.Border.Thickness.Left);
        Assert.NotNull (FindText (contents, "┆"));
    }

    [Fact]
    public void ShowTreeToggle_True_TypeFilter_StaysOnNavigationRowAtRight ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = new ();
        fileSystem.AddFile ("/test-dir/file.txt", new MockFileData ("x"));

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir", d => d.AllowedTypes = [new AllowedType ("Text", ".txt")]);
        DropDownList filter = GetField<DropDownList> (dialog, "_typeFilterDropDown")!;
        Button up = GetField<Button> (dialog, "_btnUp");

        RenderDialog (driver, dialog);

        Assert.Equal (dialog, filter.SuperView);
        Assert.Equal (up.Frame.Y, filter.Frame.Y);
    }


    [Fact]
    public void AlternateRowBackground_StripesOddRows_EvenRowsKeepNormal ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = new ();
        fileSystem.AddFile ("/test-dir/a.txt", new MockFileData ("a"));
        fileSystem.AddFile ("/test-dir/b.txt", new MockFileData ("b"));
        fileSystem.AddFile ("/test-dir/c.txt", new MockFileData ("c"));

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir", d => d.Style.AlternateRowBackground = Color.Red);
        TableView tableView = GetField<TableView> (dialog, "_tableView");

        // Rows: 0 = .., 1 = a.txt, 2 = b.txt, 3 = c.txt
        Cell [,] contents = Render (driver, dialog, tableView);

        Assert.Equal (Color.Red, Background (contents, "a.txt"));
        Assert.NotEqual (Color.Red, Background (contents, "b.txt"));
        Assert.Equal (Color.Red, Background (contents, "c.txt"));
        Assert.NotEqual (Color.Red, Background (contents, ".."));
    }

    [Fact]
    public void AlternateRowBackground_SelectedOddRow_UsesSelectionAttribute ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = new ();
        fileSystem.AddFile ("/test-dir/a.txt", new MockFileData ("a"));
        fileSystem.AddFile ("/test-dir/b.txt", new MockFileData ("b"));

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir", d => d.Style.AlternateRowBackground = Color.Red);
        TableView tableView = GetField<TableView> (dialog, "_tableView");
        tableView.SetFocus ();
        tableView.SetSelection (0, 1, false);

        Cell [,] contents = Render (driver, dialog, tableView);
        (int row, int col) = FindText (contents, "a.txt")!.Value;

        Assert.Equal (tableView.GetScheme ().Focus, contents [row, col].Attribute);
    }

    [Fact]
    public void AlternateRowBackground_WithColors_OddRowKeepsFileForeground ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = new ();
        fileSystem.AddFile ("/test-dir/a.txt", new MockFileData ("a"));
        fileSystem.AddFile ("/test-dir/b.txt", new MockFileData ("b"));

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir", d =>
                                                                             {
                                                                                 d.Style.UseColors = true;
                                                                                 d.Style.AlternateRowBackground = Color.Red;
                                                                             });
        TableView tableView = GetField<TableView> (dialog, "_tableView");

        Cell [,] contents = Render (driver, dialog, tableView);

        Assert.Equal (Color.Red, Background (contents, "a.txt"));
        Assert.NotEqual (Color.Red, Background (contents, "b.txt"));
    }

    private static FileDialog CreateDialog (IDriver driver, MockFileSystem fileSystem, string path, Action<FileDialog>? configure = null)
    {
        FileDialog dialog = new TestableFileDialog (fileSystem) { Driver = driver };
        configure?.Invoke (dialog);
        dialog.Path = path;
        dialog.BeginInit ();
        dialog.EndInit ();
        dialog.Layout ();

        return dialog;
    }

    private static Cell [,] Render (IDriver driver, FileDialog dialog, TableView tableView)
    {
        dialog.Layout ();
        tableView.SetClipToScreen ();
        tableView.Draw ();

        return driver.Contents!;
    }

    private static Cell [,] RenderDialog (IDriver driver, FileDialog dialog)
    {
        dialog.Layout ();
        dialog.Draw ();

        return driver.Contents!;
    }

    private static T GetField<T> (FileDialog dialog, string name) where T : class
    {
        FieldInfo? field = typeof (FileDialog).GetField (name, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull (field);

        return Assert.IsAssignableFrom<T> (field!.GetValue (dialog));
    }

    private static Color? Background (Cell [,] contents, string text)
    {
        (int row, int col)? found = FindText (contents, text);
        Assert.NotNull (found);

        return contents [found!.Value.row, found.Value.col].Attribute?.Background;
    }

    private static int FindRow (Cell [,] contents, string text)
    {
        (int row, int _)? found = FindText (contents, text);
        Assert.NotNull (found);

        return found!.Value.row;
    }

    private static (int Row, int Col)? FindText (Cell [,] contents, string text)
    {
        int rows = contents.GetLength (0);
        int cols = contents.GetLength (1);

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c + text.Length <= cols; c++)
            {
                if (MatchesAt (contents, r, c, text))
                {
                    return (r, c);
                }
            }
        }

        return null;
    }

    private static bool MatchesAt (Cell [,] contents, int row, int col, string text)
    {
        for (int i = 0; i < text.Length; i++)
        {
            if (contents [row, col + i].Grapheme != text [i].ToString ())
            {
                return false;
            }
        }

        return true;
    }

    private sealed class TestableFileDialog (MockFileSystem fileSystem) : FileDialog (fileSystem);
}
