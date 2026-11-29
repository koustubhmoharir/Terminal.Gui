// Claude - Haiku 5.5

using System.IO.Abstractions.TestingHelpers;
using System.Reflection;

namespace UnitTests.Views;

public class FileDialogHeaderTests : TestDriverBase
{
    [Fact]
    public void HeaderText_HasSameAttribute_WhetherTableIsFocusedOrNot ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = new ();
        fileSystem.AddFile ("/test-dir/file.txt", new MockFileData ("contents"));

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");
        TableView tableView = GetTableView (dialog);
        tableView.SetSelection (0, 1, false);

        Assert.False (tableView.HasFocus);
        Cell [,] unfocused = Render (driver, dialog, tableView);
        (int headerRow, int headerCol) = FindText (unfocused, "Size")!.Value;
        Attribute? unfocusedHeader = unfocused [headerRow, headerCol].Attribute;

        tableView.SetFocus ();
        Assert.True (tableView.HasFocus);
        Cell [,] focused = Render (driver, dialog, tableView);
        (headerRow, headerCol) = FindText (focused, "Size")!.Value;
        (int selectedRow, int selectedCol) = FindText (focused, "file.txt")!.Value;

        Attribute? focusedHeader = focused [headerRow, headerCol].Attribute;
        Attribute? selectedRowAttribute = focused [selectedRow, selectedCol].Attribute;

        Assert.Equal (unfocusedHeader, focusedHeader);
        Assert.NotEqual (selectedRowAttribute, focusedHeader);
    }

    // Claude - Haiku 5.5
    [Fact]
    public void HeaderBackground_IsUsedForHeaderText_WhetherTableIsFocusedOrNot ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = new ();
        fileSystem.AddFile ("/test-dir/file.txt", new MockFileData ("contents"));

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");
        dialog.Style.HeaderBackground = Color.Blue;
        TableView tableView = GetTableView (dialog);
        tableView.SetSelection (0, 1, false);

        Assert.False (tableView.HasFocus);
        Cell [,] unfocused = Render (driver, dialog, tableView);
        (int headerRow, int headerCol) = FindText (unfocused, "Size")!.Value;
        Attribute? unfocusedHeader = unfocused [headerRow, headerCol].Attribute;

        tableView.SetFocus ();
        Assert.True (tableView.HasFocus);
        Cell [,] focused = Render (driver, dialog, tableView);
        (headerRow, headerCol) = FindText (focused, "Size")!.Value;
        (int selectedRow, int selectedCol) = FindText (focused, "file.txt")!.Value;

        Attribute? focusedHeader = focused [headerRow, headerCol].Attribute;
        Attribute? selectedRowAttribute = focused [selectedRow, selectedCol].Attribute;

        Assert.Equal (Color.Blue, unfocusedHeader!.Value.Background);
        Assert.Equal (Color.Blue, focusedHeader!.Value.Background);
        Assert.NotEqual (Color.Blue, selectedRowAttribute!.Value.Background);
    }

    [Fact]
    public void LeftClickOnSizeHeader_SortsBySize_AndSecondClickReverses ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = new ();
        fileSystem.AddFile ("/test-dir/big.txt", new MockFileData (new string ('x', 1000)));
        fileSystem.AddFile ("/test-dir/small.txt", new MockFileData ("x"));

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");
        TableView tableView = GetTableView (dialog);
        Render (driver, dialog, tableView);

        Point header = FindHeaderPoint (tableView, 1);

        tableView.NewMouseEvent (new Mouse { Position = header, Flags = MouseFlags.LeftButtonClicked });

        Assert.Contains ("▲", tableView.Table!.ColumnNames [1]);

        tableView.NewMouseEvent (new Mouse { Position = header, Flags = MouseFlags.LeftButtonClicked });

        Assert.Contains ("▼", tableView.Table!.ColumnNames [1]);
    }

    [Fact]
    public void DoubleClickOnHeader_DoesNotChangeDirectory ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = new ();
        fileSystem.AddDirectory ("/test-dir/sub-dir");

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir/sub-dir");
        TableView tableView = GetTableView (dialog);
        Render (driver, dialog, tableView);

        Point header = FindHeaderPoint (tableView, 0);

        tableView.NewMouseEvent (new Mouse { Position = header, Flags = MouseFlags.LeftButtonDoubleClicked });

        Assert.Equal ("/test-dir/sub-dir", dialog.State!.Directory.FullName);
    }

    [Fact]
    public void DoubleClickOnDirectoryRow_EntersDirectory ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = new ();
        fileSystem.AddDirectory ("/test-dir/sub-dir");

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");
        TableView tableView = GetTableView (dialog);
        Render (driver, dialog, tableView);

        // Row 0 is the parent (..), row 1 is sub-dir
        Point row = FindRowPoint (tableView, 1);

        tableView.NewMouseEvent (new Mouse { Position = row, Flags = MouseFlags.LeftButtonClicked });
        tableView.NewMouseEvent (new Mouse { Position = row, Flags = MouseFlags.LeftButtonDoubleClicked });

        Assert.Equal ("/test-dir/sub-dir", dialog.State!.Directory.FullName);
    }

    private static FileDialog CreateDialog (IDriver driver, MockFileSystem fileSystem, string path)
    {
        FileDialog dialog = new TestableFileDialog (fileSystem) { Driver = driver };
        dialog.PushState (fileSystem.DirectoryInfo.New (path), false);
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

    private static TableView GetTableView (FileDialog dialog)
    {
        FieldInfo? tableViewField = typeof (FileDialog).GetField ("_tableView", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull (tableViewField);

        return Assert.IsType<TableView> (tableViewField!.GetValue (dialog));
    }

    private static Point FindHeaderPoint (TableView tableView, int column)
    {
        for (int y = 0; y < tableView.Viewport.Height; y++)
        {
            for (int x = 0; x < tableView.Viewport.Width; x++)
            {
                Point? cell = tableView.ScreenToCell (x, y, out int? headerIfAny);

                if (cell is null && headerIfAny == column)
                {
                    return new Point (x, y);
                }
            }
        }

        throw new InvalidOperationException ($"No header point found for column {column}");
    }

    private static Point FindRowPoint (TableView tableView, int row)
    {
        for (int y = 0; y < tableView.Viewport.Height; y++)
        {
            for (int x = 0; x < tableView.Viewport.Width; x++)
            {
                Point? cell = tableView.ScreenToCell (x, y, out _);

                if (cell is { } c && c.Y == row)
                {
                    return new Point (x, y);
                }
            }
        }

        throw new InvalidOperationException ($"No point found for row {row}");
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
