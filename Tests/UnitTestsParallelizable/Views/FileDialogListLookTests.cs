// Claude - Haiku 5.5

using System.IO.Abstractions.TestingHelpers;
using System.Reflection;

namespace UnitTests.Views;

public class FileDialogListLookTests : TestDriverBase
{
    // Claude - Haiku 5.5
    [Fact]
    public void MouseWheelDown_TwoNotches_ScrollsViewportByThreeRowsEach_AndKeepsSelection ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = CreateManyFiles (60);

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");
        TableView tableView = GetTableView (dialog);
        Render (driver, dialog, tableView);
        int selectedRow = tableView.Value!.SelectedCell.Y;

        tableView.NewMouseEvent (new Mouse { Position = new Point (1, 2), Flags = MouseFlags.WheeledDown });
        tableView.NewMouseEvent (new Mouse { Position = new Point (1, 2), Flags = MouseFlags.WheeledDown });

        Assert.Equal (6, tableView.Viewport.Y);
        Assert.Equal (selectedRow, tableView.Value!.SelectedCell.Y);

        // The viewport is not snapped back to the selection on the next draw
        Render (driver, dialog, tableView);
        Assert.Equal (6, tableView.Viewport.Y);
    }

    // Claude - Haiku 5.5
    [Fact]
    public void MouseWheelDown_PastTheEnd_StopsAtTheLastPage ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = CreateManyFiles (60);

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");
        TableView tableView = GetTableView (dialog);
        Render (driver, dialog, tableView);

        for (int i = 0; i < 100; i++)
        {
            tableView.NewMouseEvent (new Mouse { Position = new Point (1, 2), Flags = MouseFlags.WheeledDown });
        }

        // Header (1 row) plus 61 rows (the 60 files and the parent row) fill the viewport to its last row
        Assert.Equal (tableView.Table!.Rows + 1 - tableView.Viewport.Height, tableView.Viewport.Y);
        Assert.Equal (tableView.MaxViewPort ().Y, tableView.Viewport.Y);
    }

    // Claude - Haiku 5.5
    [Fact]
    public void MouseWheelUp_ScrollsBackToTheTop ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = CreateManyFiles (60);

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");
        TableView tableView = GetTableView (dialog);
        Render (driver, dialog, tableView);

        for (int i = 0; i < 4; i++)
        {
            tableView.NewMouseEvent (new Mouse { Position = new Point (1, 2), Flags = MouseFlags.WheeledDown });
        }

        Assert.True (tableView.Viewport.Y > 0);

        for (int i = 0; i < 100; i++)
        {
            tableView.NewMouseEvent (new Mouse { Position = new Point (1, 2), Flags = MouseFlags.WheeledUp });
        }

        Assert.Equal (0, tableView.Viewport.Y);
    }

    // Claude - Haiku 5.5
    [Fact]
    public void ColorTypeOnly_True_ColoursOnlyTheTypeColumn ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = new ();
        fileSystem.AddFile ("/test-dir/file.txt", new MockFileData ("contents"));

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");
        dialog.Style.UseColors = true;
        dialog.Style.ColorTypeOnly = true;
        dialog.Style.ColorProvider.ExtensionToColor [".txt"] = Color.Red;
        TableView tableView = GetTableView (dialog);
        Cell [,] contents = Render (driver, dialog, tableView);

        (int row, int col) = FindText (contents, "file.txt")!.Value;
        Color normal = tableView.GetScheme ().Normal.Foreground;

        // The name and the Size column keep the normal foreground
        Assert.Equal (normal, contents [row, col].Attribute!.Value.Foreground);

        // Only the Type column (the last one) is red: the extension's own colour
        (int typeRow, int typeCol) = FindText (contents, ".txt", col + "file.txt".Length)!.Value;
        Assert.Equal (row, typeRow);

        List<Cell> redCells = CellsRightOfName (contents, row, col + "file.txt".Length).Where (c => c.Attribute!.Value.Foreground == Color.Red).ToList ();
        Assert.Equal (".txt".Length, redCells.Count);

        for (int i = 0; i < ".txt".Length; i++)
        {
            Assert.Equal (Color.Red, contents [typeRow, typeCol + i].Attribute!.Value.Foreground);
        }
    }

    // Claude - Haiku 5.5
    [Fact]
    public void ColorTypeOnly_ExtensionWithoutColour_TypeColumnLooksAsWithoutTheOption ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = new ();
        fileSystem.AddFile ("/test-dir/file.xyz", new MockFileData ("contents"));

        Attribute? Rendered (bool typeOnly)
        {
            using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");
            dialog.Style.UseColors = true;
            dialog.Style.ColorTypeOnly = typeOnly;
            TableView tableView = GetTableView (dialog);
            Cell [,] contents = Render (driver, dialog, tableView);
            (int row, int col) = FindText (contents, "file.xyz")!.Value;
            (int typeRow, int typeCol) = FindText (contents, ".xyz", col + "file.xyz".Length)!.Value;
            Assert.Equal (row, typeRow);

            return contents [typeRow, typeCol].Attribute;
        }

        Assert.Equal (Rendered (false), Rendered (true));
    }

    // Claude - Haiku 5.5
    [Fact]
    public void ColorTypeOnly_True_ModifiedColumnKeepsRecentlyModifiedForeground ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = new ();
        fileSystem.AddFile ("/test-dir/file.txt", new MockFileData ("contents"));
        fileSystem.File.SetLastWriteTime ("/test-dir/file.txt", new DateTime (2026, 1, 9, 0, 0, 0));

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");
        dialog.Style.UseColors = true;
        dialog.Style.ColorTypeOnly = true;
        dialog.Style.DateFormat = "yyyy-MM-dd";
        dialog.Style.RecentlyModifiedForeground = Color.Yellow;
        dialog.Clock = () => new DateTime (2026, 1, 9, 12, 0, 0);
        TableView tableView = GetTableView (dialog);
        Cell [,] contents = Render (driver, dialog, tableView);

        (int row, int col) = FindText (contents, "2026-01-09")!.Value;

        Assert.Equal (Color.Yellow, contents [row, col].Attribute!.Value.Foreground);
    }

    // Claude - Haiku 5.5
    [Theory]
    [InlineData (true)]
    [InlineData (false)]
    public void FilenameForeground_ColoursFilesAndFolders_AndNothingElse (bool useColors)
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = new ();
        fileSystem.AddFile ("/test-dir/file.txt", new MockFileData ("contents"));
        fileSystem.AddDirectory ("/test-dir/folder");

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");
        dialog.Style.UseColors = useColors;
        dialog.Style.ColorTypeOnly = true;
        dialog.Style.FilenameForeground = Color.Blue;
        TableView tableView = GetTableView (dialog);
        Cell [,] contents = Render (driver, dialog, tableView);

        (int fileRow, int fileCol) = FindText (contents, "file.txt")!.Value;
        (int folderRow, int folderCol) = FindText (contents, "folder")!.Value;

        Assert.Equal (Color.Blue, contents [fileRow, fileCol].Attribute!.Value.Foreground);
        Assert.Equal (Color.Blue, contents [folderRow, folderCol].Attribute!.Value.Foreground);

        // The columns right of the name are not blue
        Assert.All (CellsRightOfName (contents, fileRow, fileCol + "file.txt".Length), c => Assert.NotEqual (Color.Blue, c.Attribute!.Value.Foreground));
    }

    // Claude - Haiku 5.5
    [Fact]
    public void Defaults_ColourEveryColumn ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = new ();
        fileSystem.AddFile ("/test-dir/file.txt", new MockFileData ("contents"));

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");
        dialog.Style.UseColors = true;
        dialog.Style.ColorProvider.FilenameToColor ["file.txt"] = Color.Red;
        TableView tableView = GetTableView (dialog);
        Cell [,] contents = Render (driver, dialog, tableView);

        (int row, int col) = FindText (contents, "file.txt")!.Value;
        List<Cell> otherColumns = CellsRightOfName (contents, row, col + "file.txt".Length);

        Assert.Contains (otherColumns, c => c.Attribute!.Value.Foreground == Color.Red);
    }

    // Claude - Haiku 5.5
    [Theory]
    [InlineData (-1.0, true)]
    [InlineData (0.5, true)]
    [InlineData (3.0, false)]
    public void GetRecentlyModifiedForeground_OneDayOrLess_UsesTheColour (double ageDays, bool expectRecent)
    {
        DateTime now = new (2026, 1, 10, 12, 0, 0);
        Color normal = new (0, 0, 0);
        Color recent = new (255, 255, 0);

        Color result = FileDialog.GetRecentlyModifiedForeground (now.AddDays (-ageDays), now, normal, recent);

        if (expectRecent)
        {
            Assert.Equal (recent, result);
        }
        else
        {
            Assert.NotEqual (recent, result);
        }
    }

    // Claude - Haiku 5.5
    [Fact]
    public void GetRecentlyModifiedForeground_WithinAWeek_BlendsTwoThirdsOfTheWay ()
    {
        DateTime now = new (2026, 1, 20);
        Color normal = new (0, 0, 0);
        Color recent = new (255, 255, 0);

        Color result = FileDialog.GetRecentlyModifiedForeground (now.AddDays (-3), now, normal, recent);

        Assert.Equal (new Color (170, 170, 0), result);
    }

    // Claude - Haiku 5.5
    [Fact]
    public void GetRecentlyModifiedForeground_WithinAMonth_BlendsOneThirdOfTheWay_AndOlderUsesNormal ()
    {
        DateTime now = new (2026, 3, 1);
        Color normal = new (0, 0, 0);
        Color recent = new (255, 255, 0);

        Assert.Equal (new Color (85, 85, 0), FileDialog.GetRecentlyModifiedForeground (now.AddDays (-14), now, normal, recent));
        Assert.Equal (normal, FileDialog.GetRecentlyModifiedForeground (now.AddDays (-60), now, normal, recent));
        Assert.Equal (normal, FileDialog.GetRecentlyModifiedForeground (null, now, normal, recent));
    }

    // Claude - Haiku 5.5
    [Fact]
    public void RecentlyModifiedForeground_AppliesWithoutUseColors ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = new ();
        fileSystem.AddFile ("/test-dir/file.txt", new MockFileData ("contents"));
        fileSystem.File.SetLastWriteTime ("/test-dir/file.txt", new DateTime (2026, 1, 9, 0, 0, 0));

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");
        dialog.Style.UseColors = false;
        dialog.Style.DateFormat = "yyyy-MM-dd";
        dialog.Style.RecentlyModifiedForeground = Color.Yellow;
        dialog.Clock = () => new DateTime (2026, 1, 9, 12, 0, 0);
        TableView tableView = GetTableView (dialog);
        Cell [,] contents = Render (driver, dialog, tableView);

        (int row, int col) = FindText (contents, "2026-01-09")!.Value;

        Assert.Equal (Color.Yellow, contents [row, col].Attribute!.Value.Foreground);
    }

    // Claude - Haiku 5.5
    [Fact]
    public void SelectionGutter_SelectedRowMarkUsesNormalAttribute_WhenTableIsFocused ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = CreateNamedFiles ("a.txt", "b.txt", "c.txt");

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");
        dialog.Style.SelectionGutter = true;
        TableView tableView = GetTableView (dialog);
        tableView.SetSelection (0, 2, false);
        tableView.SetFocus ();
        Cell [,] contents = Render (driver, dialog, tableView);

        (int row, int col) = FindText (contents, "b.txt")!.Value;

        Assert.Equal (">", contents [row, col - 2].Grapheme);
        Assert.Equal (" ", contents [row, col - 1].Grapheme);
        Assert.Equal (tableView.GetScheme ().Normal, contents [row, col - 2].Attribute);
        Assert.Equal (tableView.GetScheme ().Normal, contents [row, col - 1].Attribute);
    }

    // Claude - Haiku 5.5
    [Fact]
    public void SelectionGutter_SelectedRowMarkIsOnTheStripe_WhenTheRowIsStriped ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = CreateNamedFiles ("a.txt", "b.txt", "c.txt");

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");
        dialog.Style.SelectionGutter = true;
        dialog.Style.AlternateRowBackground = Color.DarkGray;
        TableView tableView = GetTableView (dialog);

        // Row 1 (a.txt) is a striped row
        tableView.SetSelection (0, 1, false);
        tableView.SetFocus ();
        Cell [,] contents = Render (driver, dialog, tableView);

        (int row, int col) = FindText (contents, "a.txt")!.Value;

        Assert.Equal (">", contents [row, col - 2].Grapheme);
        Assert.Equal (Color.DarkGray, contents [row, col - 2].Attribute!.Value.Background);
        Assert.Equal (Color.DarkGray, contents [row, col - 1].Attribute!.Value.Background);
        Assert.Equal (tableView.GetScheme ().Normal.Foreground, contents [row, col - 2].Attribute!.Value.Foreground);
    }

    // Claude - Haiku 5.5
    [Fact]
    public void SelectedFilenameAttribute_Focused_NameTextOnlyUsesIt ()
    {
        Attribute selected = new (Color.Black, Color.Blue, TextStyle.Bold);
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = CreateNamedFiles ("a.txt", "b.txt", "c.txt");

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");
        dialog.Style.SelectionGutter = true;
        dialog.Style.SelectedFilenameAttribute = selected;
        TableView tableView = GetTableView (dialog);
        tableView.SetSelection (0, 2, false);
        tableView.SetFocus ();
        Cell [,] contents = Render (driver, dialog, tableView);

        (int row, int col) = FindText (contents, "b.txt")!.Value;

        for (int i = 0; i < "b.txt".Length; i++)
        {
            Assert.Equal (selected, contents [row, col + i].Attribute);
        }

        // Neither the gutter nor the column's padding is part of the block
        Assert.NotEqual (selected, contents [row, col - 1].Attribute);
        Assert.NotEqual (selected, contents [row, col - 2].Attribute);
        Assert.NotEqual (selected, contents [row, col + "b.txt".Length].Attribute);

        // Other rows are not
        (int otherRow, int otherCol) = FindText (contents, "a.txt")!.Value;
        Assert.NotEqual (selected, contents [otherRow, otherCol].Attribute);
    }

    // Claude - Haiku 5.5
    [Fact]
    public void SelectedFilenameAttribute_NotFocused_NameKeepsItsOwnColourInBold ()
    {
        Attribute selected = new (Color.Black, Color.Blue, TextStyle.Bold);
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = CreateNamedFiles ("a.txt", "b.txt", "c.txt");

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");
        dialog.Style.SelectionGutter = true;
        dialog.Style.FilenameForeground = Color.Red;
        dialog.Style.SelectedFilenameAttribute = selected;
        TableView tableView = GetTableView (dialog);
        tableView.SetSelection (0, 2, false);
        Assert.False (tableView.HasFocus);
        Cell [,] contents = Render (driver, dialog, tableView);

        (int row, int col) = FindText (contents, "b.txt")!.Value;
        Attribute name = contents [row, col].Attribute!.Value;

        Assert.Equal (Color.Red, name.Foreground);
        Assert.True (name.Style.HasFlag (TextStyle.Bold));
        Assert.NotEqual (selected, contents [row, col].Attribute);
    }

    // Claude - Haiku 5.5
    [Fact]
    public void SelectedFilenameAttribute_NotSet_FocusedNameIsAsBefore ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = CreateNamedFiles ("a.txt", "b.txt", "c.txt");

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");
        dialog.Style.SelectionGutter = true;
        dialog.Style.FilenameForeground = Color.Red;
        TableView tableView = GetTableView (dialog);
        tableView.SetSelection (0, 2, false);
        tableView.SetFocus ();
        Cell [,] contents = Render (driver, dialog, tableView);

        (int row, int col) = FindText (contents, "b.txt")!.Value;
        Attribute name = contents [row, col].Attribute!.Value;

        Assert.Equal (Color.Red, name.Foreground);
        Assert.True (name.Style.HasFlag (TextStyle.Bold));
    }

    // Claude - Haiku 5.5
    [Fact]
    public void SelectedFilenameAttribute_StripedRow_PaddingKeepsTheStripe_AndTypeColourStaysBold ()
    {
        Attribute selected = new (Color.Black, Color.Blue, TextStyle.Bold);
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = CreateNamedFiles ("a.txt", "b.txt", "c.txt");

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");
        dialog.Style.SelectionGutter = true;
        dialog.Style.UseColors = true;
        dialog.Style.ColorTypeOnly = true;
        dialog.Style.ColorProvider.ExtensionToColor [".txt"] = Color.Red;
        dialog.Style.AlternateRowBackground = Color.DarkGray;
        dialog.Style.SelectedFilenameAttribute = selected;
        TableView tableView = GetTableView (dialog);

        // Row 1 (a.txt) is a striped row
        tableView.SetSelection (0, 1, false);
        tableView.SetFocus ();
        Cell [,] contents = Render (driver, dialog, tableView);

        (int row, int col) = FindText (contents, "a.txt")!.Value;

        Assert.Equal (selected, contents [row, col].Attribute);
        Assert.Equal (selected, contents [row, col + "a.txt".Length - 1].Attribute);
        Assert.Equal (Color.DarkGray, contents [row, col + "a.txt".Length].Attribute!.Value.Background);

        (int typeRow, int typeCol) = FindText (contents, ".txt", col + "a.txt".Length)!.Value;
        Assert.Equal (row, typeRow);
        Assert.Equal (Color.Red, contents [typeRow, typeCol].Attribute!.Value.Foreground);
        Assert.True (contents [typeRow, typeCol].Attribute!.Value.Style.HasFlag (TextStyle.Bold));
    }

    // Claude - Haiku 5.5
    [Fact]
    public void SelectedFilenameAttribute_TruncatedName_CoversTheShownTextOnly ()
    {
        Attribute selected = new (Color.Black, Color.Blue, TextStyle.Bold);
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = CreateNamedFiles ("averyveryverylongfilename.txt");

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");
        dialog.Style.SelectionGutter = true;
        dialog.Style.SelectedFilenameAttribute = selected;
        dialog.Style.TableStyle!.GetOrCreateColumnStyle (0).MaxWidth = 12;
        TableView tableView = GetTableView (dialog);
        tableView.SetSelection (0, 1, false);
        tableView.SetFocus ();
        Cell [,] contents = Render (driver, dialog, tableView);

        (int row, int col) = FindText (contents, "averyvery")!.Value;

        // The shown text is cut with the indicator, and all of it (but nothing after it) is in the block
        int end = col;

        while (contents [row, end].Attribute == selected)
        {
            end++;
        }

        string shown = string.Concat (Enumerable.Range (col, end - col).Select (c => contents [row, c].Grapheme));
        Assert.StartsWith ("averyvery", shown);
        Assert.EndsWith ("…", shown);
        Assert.NotEqual (selected, contents [row, end].Attribute);
        Assert.NotEqual (selected, contents [row, col - 1].Attribute);
    }

    // Claude - Haiku 5.5
    [Fact]
    public void SelectedFilenameAttribute_ScrolledRight_CoversTheVisiblePartOfTheName ()
    {
        Attribute selected = new (Color.Black, Color.Blue, TextStyle.Bold);
        IDriver driver = CreateTestDriver (40, 30);
        MockFileSystem fileSystem = CreateNamedFiles ("abcdefgh.txt");

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");
        dialog.Style.SelectionGutter = true;
        dialog.Style.SelectedFilenameAttribute = selected;
        TableView tableView = GetTableView (dialog);
        tableView.SetSelection (0, 1, false);
        tableView.SetFocus ();
        Render (driver, dialog, tableView);

        // Scroll so that the gutter and "ab" are out of view
        tableView.Viewport = tableView.Viewport with { X = 4 };
        Cell [,] contents = Render (driver, dialog, tableView);

        (int row, int col) = FindText (contents, "cdefgh.txt")!.Value;
        Assert.Equal (tableView.ViewportToScreen (Point.Empty).X, col);

        for (int i = 0; i < "cdefgh.txt".Length; i++)
        {
            Assert.Equal (selected, contents [row, col + i].Attribute);
        }

        Assert.NotEqual (selected, contents [row, col + "cdefgh.txt".Length].Attribute);
    }

    // Claude - Haiku 5.5
    [Fact]
    public void SelectedFilenameAttribute_WideGlyphsInTheName_AreInTheBlock ()
    {
        Attribute selected = new (Color.Black, Color.Blue, TextStyle.Bold);
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = CreateNamedFiles ("世界.txt");

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");
        dialog.Style.SelectionGutter = true;
        dialog.Style.SelectedFilenameAttribute = selected;
        TableView tableView = GetTableView (dialog);
        tableView.SetSelection (0, 1, false);
        tableView.SetFocus ();
        Cell [,] contents = Render (driver, dialog, tableView);

        // "世界" takes four columns before ".txt"
        (int row, int dot) = FindText (contents, ".txt")!.Value;
        Assert.Equal ("界", contents [row, dot - 2].Grapheme);

        for (int c = dot - 4; c < dot + ".txt".Length; c++)
        {
            Assert.Equal (selected, contents [row, c].Attribute);
        }

        Assert.NotEqual (selected, contents [row, dot - 5].Attribute);
        Assert.NotEqual (selected, contents [row, dot + ".txt".Length].Attribute);
    }

    // Claude - Haiku 5.5
    [Fact]
    public void SelectionGutter_SelectedRowMarkUsesNormalAttribute_WhenTableIsNotFocused ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = CreateNamedFiles ("a.txt", "b.txt", "c.txt");

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");
        dialog.Style.SelectionGutter = true;
        TableView tableView = GetTableView (dialog);
        tableView.SetSelection (0, 2, false);
        Assert.False (tableView.HasFocus);
        Cell [,] contents = Render (driver, dialog, tableView);

        (int row, int col) = FindText (contents, "b.txt")!.Value;

        Assert.Equal (">", contents [row, col - 2].Grapheme);
        Assert.Equal (tableView.GetScheme ().Normal, contents [row, col - 2].Attribute);
        Assert.NotEqual (tableView.GetScheme ().Focus, contents [row, col - 2].Attribute);
    }

    // Claude - Haiku 5.5
    [Fact]
    public void SelectionGutter_OtherRowsHaveBlankGutter ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = CreateNamedFiles ("a.txt", "b.txt", "c.txt");

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");
        dialog.Style.SelectionGutter = true;
        TableView tableView = GetTableView (dialog);
        tableView.SetSelection (0, 2, false);
        Cell [,] contents = Render (driver, dialog, tableView);

        (int row, int col) = FindText (contents, "a.txt")!.Value;

        Assert.Equal (" ", contents [row, col - 2].Grapheme);
        Assert.Equal (" ", contents [row, col - 1].Grapheme);
    }

    // Claude - Haiku 5.5
    [Fact]
    public void SelectionGutter_SelectedRowKeepsFileColourAndIsBold ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = CreateNamedFiles ("a.txt", "b.txt", "c.txt");

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");
        dialog.Style.SelectionGutter = true;
        dialog.Style.UseColors = true;
        dialog.Style.ColorProvider.FilenameToColor ["b.txt"] = Color.Red;
        TableView tableView = GetTableView (dialog);
        tableView.SetSelection (0, 2, false);
        tableView.SetFocus ();
        Cell [,] contents = Render (driver, dialog, tableView);

        (int row, int col) = FindText (contents, "b.txt")!.Value;
        Attribute? name = contents [row, col].Attribute;

        Assert.Equal (Color.Red, name!.Value.Foreground);
        Assert.True (name.Value.Style.HasFlag (TextStyle.Bold));
        Assert.NotEqual (tableView.GetScheme ().Focus, name);
    }

    // Claude - Haiku 5.5
    [Fact]
    public void SelectionGutter_FilenameHeaderIsAlignedWithNames ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = CreateNamedFiles ("a.txt", "b.txt", "c.txt");

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");
        dialog.Style.SelectionGutter = true;
        TableView tableView = GetTableView (dialog);
        Cell [,] contents = Render (driver, dialog, tableView);

        (int headerRow, int headerCol) = FindText (contents, "Filename")!.Value;
        (int nameRow, int nameCol) = FindText (contents, "a.txt")!.Value;

        Assert.Equal (nameCol, headerCol);
        Assert.NotEqual (headerRow, nameRow);
    }

    // Claude - Haiku 5.5
    [Fact]
    public void SelectionGutter_TypingALetter_SelectsTheMatchingName ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = CreateNamedFiles ("a.txt", "b.txt", "c.txt");

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");
        dialog.Style.SelectionGutter = true;
        TableView tableView = GetTableView (dialog);
        tableView.SetFocus ();
        Render (driver, dialog, tableView);

        tableView.NewKeyDownEvent (Key.C);

        Assert.Equal ("c.txt", dialog.State!.Children [tableView.Value!.SelectedCell.Y].FileSystemInfo!.Name);
    }

    // Claude - Haiku 5.5
    [Fact]
    public void SelectionGutter_HeaderClickOnGutterArea_SortsByName ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = CreateNamedFiles ("a.txt", "b.txt", "c.txt");

        using FileDialog dialog = CreateDialog (driver, fileSystem, "/test-dir");
        dialog.Style.SelectionGutter = true;
        TableView tableView = GetTableView (dialog);
        Render (driver, dialog, tableView);

        Point header = FindHeaderPoint (tableView, 0);

        // Names are sorted ascending by default, so the first click on the header sorts them descending
        tableView.NewMouseEvent (new Mouse { Position = header, Flags = MouseFlags.LeftButtonClicked });

        Assert.Contains ("▼", tableView.Table!.ColumnNames [0]);
        Assert.StartsWith ("  ", tableView.Table!.ColumnNames [0]);
    }

    private static MockFileSystem CreateManyFiles (int count)
    {
        MockFileSystem fileSystem = new ();

        for (int i = 0; i < count; i++)
        {
            fileSystem.AddFile ($"/test-dir/file{i:D3}.txt", new MockFileData ("x"));
        }

        return fileSystem;
    }

    private static MockFileSystem CreateNamedFiles (params string [] names)
    {
        MockFileSystem fileSystem = new ();

        foreach (string name in names)
        {
            fileSystem.AddFile ($"/test-dir/{name}", new MockFileData ("x"));
        }

        return fileSystem;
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

    // The cells of a row to the right of a column, that show text (the cells after the name text)
    private static List<Cell> CellsRightOfName (Cell [,] contents, int row, int fromCol)
    {
        List<Cell> cells = [];

        for (int c = fromCol; c < contents.GetLength (1); c++)
        {
            if (contents [row, c].Grapheme.Trim ().Length > 0)
            {
                cells.Add (contents [row, c]);
            }
        }

        return cells;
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

    private static (int Row, int Col)? FindText (Cell [,] contents, string text, int fromCol = 0)
    {
        int rows = contents.GetLength (0);
        int cols = contents.GetLength (1);

        for (int r = 0; r < rows; r++)
        {
            for (int c = fromCol; c + text.Length <= cols; c++)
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
