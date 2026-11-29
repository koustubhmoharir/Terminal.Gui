// Claude - Haiku 5.5

using System.IO.Abstractions.TestingHelpers;
using System.Reflection;

namespace UnitTests.Views;

public class FileDialogSelectionMemoryTests
{
    [Fact]
    public void Right_ThenLeft_KeepsSelectedFolderAndScrollPosition ()
    {
        VirtualTimeProvider time = new ();
        using IApplication app = Application.Create (time);
        app.Init (DriverRegistry.Names.ANSI);

        using FileDialog dialog = CreateHostLikeDialog (app, CreateTree (), "/root");
        FocusTable (dialog);
        PressKey (app, Key.CursorDown, 25);

        int viewportYBefore = GetTableView (dialog).Viewport.Y;
        Assert.True (viewportYBefore > 0);

        app.InjectKey (Key.CursorRight);
        Assert.Equal ("/root/d25", dialog.Path);

        app.InjectKey (Key.CursorLeft);

        Assert.Equal ("/root", dialog.Path);
        Assert.Equal ("d25", SelectedName (dialog));
        Assert.Equal (viewportYBefore, GetTableView (dialog).Viewport.Y);
    }

    [Fact]
    public void Right_IntoFolder_SelectChild_Left_Right_SelectsChildAgain ()
    {
        VirtualTimeProvider time = new ();
        using IApplication app = Application.Create (time);
        app.Init (DriverRegistry.Names.ANSI);

        using FileDialog dialog = CreateHostLikeDialog (app, CreateTree (), "/root");
        FocusTable (dialog);
        PressKey (app, Key.CursorDown, 25);

        app.InjectKey (Key.CursorRight);
        PressKey (app, Key.CursorDown, 3);
        Assert.Equal ("c03", SelectedName (dialog));

        app.InjectKey (Key.CursorLeft);
        Assert.Equal ("d25", SelectedName (dialog));

        app.InjectKey (Key.CursorRight);

        Assert.Equal ("/root/d25", dialog.Path);
        Assert.Equal ("c03", SelectedName (dialog));
    }

    [Fact]
    public void AltLeft_Back_AfterEntering_ReturnsWithSelectionKept ()
    {
        VirtualTimeProvider time = new ();
        using IApplication app = Application.Create (time);
        app.Init (DriverRegistry.Names.ANSI);

        using FileDialog dialog = CreateHostLikeDialog (app, CreateTree (), "/root");
        FocusTable (dialog);
        PressKey (app, Key.CursorDown, 25);

        app.InjectKey (Key.CursorRight);
        Assert.Equal ("/root/d25", dialog.Path);

        app.InjectKey (Key.CursorLeft.WithAlt);

        Assert.Equal ("/root", dialog.Path);
        Assert.Equal ("d25", SelectedName (dialog));
    }

    [Fact]
    public void Left_FromStartFolder_SelectsFolderJustLeft_InParent ()
    {
        VirtualTimeProvider time = new ();
        using IApplication app = Application.Create (time);
        app.Init (DriverRegistry.Names.ANSI);

        using FileDialog dialog = CreateHostLikeDialog (app, CreateTree (), "/root/d25");
        FocusTable (dialog);

        app.InjectKey (Key.CursorLeft);

        Assert.Equal ("/root", dialog.Path);
        Assert.Equal ("d25", SelectedName (dialog));
    }

    [Fact]
    public void Right_Left_WithParentEntryShown_SelectsFolderJustLeft_NotParentEntry ()
    {
        VirtualTimeProvider time = new ();
        using IApplication app = Application.Create (time);
        app.Init (DriverRegistry.Names.ANSI);

        // Defaults: the parent entry (..) is shown at row 0
        using FileDialog dialog = CreateDialog (app, CreateTree (), "/root", null);
        FocusTable (dialog);
        PressKey (app, Key.CursorDown, 26);
        Assert.Equal ("d25", SelectedName (dialog));

        app.InjectKey (Key.CursorRight);
        app.InjectKey (Key.CursorLeft);

        Assert.Equal ("/root", dialog.Path);
        Assert.Equal ("d25", SelectedName (dialog));
    }

    [Fact]
    public void Left_WhenRememberedEntryWasRemoved_SelectsRowAtSameIndex ()
    {
        VirtualTimeProvider time = new ();
        using IApplication app = Application.Create (time);
        app.Init (DriverRegistry.Names.ANSI);

        MockFileSystem fileSystem = CreateTree ();
        using FileDialog dialog = CreateHostLikeDialog (app, fileSystem, "/root");
        FocusTable (dialog);
        PressKey (app, Key.CursorDown, 25);

        app.InjectKey (Key.CursorRight);
        Assert.Equal ("/root/d25", dialog.Path);

        // d25 is removed while away, so d26 moves up to the remembered index 25
        fileSystem.Directory.Delete ("/root/d25", true);

        app.InjectKey (Key.CursorLeft);

        Assert.Equal ("/root", dialog.Path);
        Assert.Equal ("d26", SelectedName (dialog));
    }

    [Fact]
    public void TypeFilterChange_KeepsSelectedEntry_WhenStillListed ()
    {
        VirtualTimeProvider time = new ();
        using IApplication app = Application.Create (time);
        app.Init (DriverRegistry.Names.ANSI);

        using FileDialog dialog = CreateHostLikeDialog (app, CreateTree (), "/root");
        FocusTable (dialog);
        PressKey (app, Key.CursorDown, 25);
        Assert.Equal ("d25", SelectedName (dialog));

        // Folders are listed under every filter
        DropDownList filter = GetField<DropDownList> (dialog, "_typeFilterDropDown");
        filter.Value = dialog.AllowedTypes [1].ToString ();

        Assert.Equal ("d25", SelectedName (dialog));
    }

    [Fact]
    public void TypeFilterChange_SelectsFirstRow_WhenSelectedEntryIsNoLongerListed ()
    {
        VirtualTimeProvider time = new ();
        using IApplication app = Application.Create (time);
        app.Init (DriverRegistry.Names.ANSI);

        using FileDialog dialog = CreateHostLikeDialog (app, CreateTree (), "/root");
        FocusTable (dialog);

        // a.txt is the last listed row under the Text filter (folders, then files)
        PressKey (app, Key.CursorDown, GetState (dialog)!.Children.Length - 1);
        Assert.Equal ("a.txt", SelectedName (dialog));

        DropDownList filter = GetField<DropDownList> (dialog, "_typeFilterDropDown");
        filter.Value = dialog.AllowedTypes [1].ToString ();

        Assert.Equal ("d00", SelectedName (dialog));
    }

    [Fact]
    public void HeaderSort_KeepsSelectedEntry_WhenStillListed ()
    {
        VirtualTimeProvider time = new ();
        using IApplication app = Application.Create (time);
        app.Init (DriverRegistry.Names.ANSI);

        using FileDialog dialog = CreateHostLikeDialog (app, CreateTree (), "/root");
        FocusTable (dialog);
        PressKey (app, Key.CursorDown, 25);

        // Clicking the Name header twice sorts the folders descending by name
        InvokeSortColumn (dialog, 0);
        InvokeSortColumn (dialog, 0);

        Assert.Equal ("d25", SelectedName (dialog));
    }

    [Fact]
    public void EmptyFolder_NavigationDoesNotThrow_AndRemembersSelection ()
    {
        VirtualTimeProvider time = new ();
        using IApplication app = Application.Create (time);
        app.Init (DriverRegistry.Names.ANSI);

        using FileDialog dialog = CreateHostLikeDialog (app, CreateTree (), "/root");
        FocusTable (dialog);
        PressKey (app, Key.CursorDown, 40);
        Assert.Equal ("empty", SelectedName (dialog));

        app.InjectKey (Key.CursorRight);
        Assert.Equal ("/root/empty", dialog.Path);
        Assert.Null (SelectedName (dialog));

        app.InjectKey (Key.CursorRight);
        app.InjectKey (Key.CursorLeft);

        Assert.Equal ("/root", dialog.Path);
        Assert.Equal ("empty", SelectedName (dialog));
    }

    // Builds a dialog configured like the host: no navigation row, no parent entry, no tree toggle
    private static FileDialog CreateHostLikeDialog (IApplication app, MockFileSystem fileSystem, string path) =>
        CreateDialog (app, fileSystem, path, dialog =>
                                             {
                                                 dialog.Style.ShowNavigationButtons = false;
                                                 dialog.Style.ShowParentEntry = false;
                                                 dialog.Style.ShowTreeToggle = false;
                                             });

    // Configures the dialog before it begins, so the style applies to the first listing
    private static FileDialog CreateDialog (IApplication app, MockFileSystem fileSystem, string path, Action<FileDialog>? configure)
    {
        FileDialog dialog = new TestableFileDialog (fileSystem)
        {
            OpenMode = OpenMode.File,
            AllowedTypes = [new AllowedType ("Text", ".txt"), new AllowedType ("Markdown", ".md")]
        };
        configure?.Invoke (dialog);
        dialog.Path = path;
        app.Begin (dialog);

        return dialog;
    }

    // /root with 40 folders d00..d39 (d25 has children c00..c05), an empty folder, a.txt and b.md
    private static MockFileSystem CreateTree ()
    {
        MockFileSystem fileSystem = new ();
        fileSystem.AddDirectory ("/root");

        for (int i = 0; i < 40; i++)
        {
            fileSystem.AddDirectory ($"/root/d{i:00}");
        }

        for (int i = 0; i < 6; i++)
        {
            fileSystem.AddDirectory ($"/root/d25/c{i:00}");
        }

        fileSystem.AddDirectory ("/root/empty");
        fileSystem.AddFile ("/root/a.txt", new MockFileData ("a"));
        fileSystem.AddFile ("/root/b.md", new MockFileData ("b"));

        return fileSystem;
    }

    // Gives the table focus so that the key presses reach its navigation
    private static void FocusTable (FileDialog dialog) => GetTableView (dialog).SetFocus ();

    private static void PressKey (IApplication app, Key key, int times)
    {
        for (int i = 0; i < times; i++)
        {
            app.InjectKey (key);
        }
    }

    private static TableView GetTableView (FileDialog dialog) => GetField<TableView> (dialog, "_tableView");

    private static FileDialogState? GetState (FileDialog dialog)
    {
        PropertyInfo? property = typeof (FileDialog).GetProperty ("State", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull (property);

        return (FileDialogState?)property!.GetValue (dialog);
    }

    // Name of the entry in the selected row of the table (null when nothing is selected)
    private static string? SelectedName (FileDialog dialog)
    {
        TableView table = GetTableView (dialog);

        if (table.Value is null)
        {
            return null;
        }

        FileDialogState state = GetState (dialog)!;

        return state.Children [table.Value.SelectedCell.Y].FileSystemInfo!.Name;
    }

    // Calls the private SortColumn (int) that a click on a header runs
    private static void InvokeSortColumn (FileDialog dialog, int column)
    {
        MethodInfo? method = typeof (FileDialog).GetMethod ("SortColumn", BindingFlags.Instance | BindingFlags.NonPublic, [typeof (int)]);
        Assert.NotNull (method);

        method!.Invoke (dialog, [column]);
    }

    private static T GetField<T> (FileDialog dialog, string name) where T : class
    {
        FieldInfo? field = typeof (FileDialog).GetField (name, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull (field);

        return Assert.IsAssignableFrom<T> (field!.GetValue (dialog));
    }

    private sealed class TestableFileDialog (MockFileSystem fileSystem) : FileDialog (fileSystem);
}
