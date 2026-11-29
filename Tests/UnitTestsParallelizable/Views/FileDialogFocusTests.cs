// Claude - Haiku 5.5

using System.IO.Abstractions.TestingHelpers;
using System.Reflection;

namespace UnitTests.Views;

public class FileDialogFocusTests
{
    private static readonly string [] TabOrderAfterPath = ["_tableView", "_tbFind", "_typeFilterDropDown", "_btnCancel", "_btnOk", "_tbPath"];
    private static readonly string [] BackTabOrderFromPath = ["_btnOk", "_btnCancel", "_typeFilterDropDown", "_tbFind", "_tableView", "_tbPath"];

    [Fact]
    public void ForwardTab_TwoCycles_VisitsPathListFindFilterCancelOpenInOrder ()
    {
        VirtualTimeProvider time = new ();
        using IApplication app = Application.Create (time);
        app.Init (DriverRegistry.Names.ANSI);

        using FileDialog dialog = CreateHostLikeDialog (app);

        Assert.Equal ("_tbPath", FocusName (dialog));

        for (int cycle = 0; cycle < 2; cycle++)
        {
            foreach (string expected in TabOrderAfterPath)
            {
                app.InjectKey (Key.Tab);

                Assert.Equal (expected, FocusName (dialog));
            }
        }
    }

    [Fact]
    public void BackTab_TwoCycles_VisitsPathOpenCancelFilterFindListInReverseOrder ()
    {
        VirtualTimeProvider time = new ();
        using IApplication app = Application.Create (time);
        app.Init (DriverRegistry.Names.ANSI);

        using FileDialog dialog = CreateHostLikeDialog (app);

        Assert.Equal ("_tbPath", FocusName (dialog));

        for (int cycle = 0; cycle < 2; cycle++)
        {
            foreach (string expected in BackTabOrderFromPath)
            {
                app.InjectKey (Key.Tab.WithShift);

                Assert.Equal (expected, FocusName (dialog));
            }
        }
    }

    [Fact]
    public void Down_InFind_KeepsFocusInFind_AndFilterValueUnchanged ()
    {
        VirtualTimeProvider time = new ();
        using IApplication app = Application.Create (time);
        app.Init (DriverRegistry.Names.ANSI);

        using FileDialog dialog = CreateHostLikeDialog (app);
        DropDownList filter = GetField<DropDownList> (dialog, "_typeFilterDropDown");
        string initialValue = filter.Value!.ToString ()!;

        app.InjectKey (Key.Tab);
        app.InjectKey (Key.Tab);
        Assert.Equal ("_tbFind", FocusName (dialog));

        app.InjectKey (Key.CursorDown);
        app.InjectKey (Key.CursorDown);

        Assert.Equal ("_tbFind", FocusName (dialog));
        Assert.Equal (initialValue, filter.Value!.ToString ());
    }

    [Fact]
    public void Up_InFind_FocusesList ()
    {
        VirtualTimeProvider time = new ();
        using IApplication app = Application.Create (time);
        app.Init (DriverRegistry.Names.ANSI);

        using FileDialog dialog = CreateHostLikeDialog (app);

        app.InjectKey (Key.Tab);
        app.InjectKey (Key.Tab);
        Assert.Equal ("_tbFind", FocusName (dialog));

        app.InjectKey (Key.CursorUp);

        Assert.Equal ("_tableView", FocusName (dialog));
    }

    [Fact]
    public void Left_FromCancel_DoesNotFocusFilter ()
    {
        VirtualTimeProvider time = new ();
        using IApplication app = Application.Create (time);
        app.Init (DriverRegistry.Names.ANSI);

        using FileDialog dialog = CreateHostLikeDialog (app);

        for (int i = 0; i < 4; i++)
        {
            app.InjectKey (Key.Tab);
        }

        Assert.Equal ("_btnCancel", FocusName (dialog));

        app.InjectKey (Key.CursorLeft);

        Assert.NotEqual ("_typeFilterDropDown", FocusName (dialog));
    }

    // Builds a dialog configured like the host: no navigation row, no parent entry, no tree toggle, a type filter on the
    // button row, and started (Begin) on the given application.
    private static FileDialog CreateHostLikeDialog (IApplication app)
    {
        MockFileSystem fileSystem = new ();
        fileSystem.AddFile ("/test-dir/file.txt", new MockFileData ("x"));
        fileSystem.AddFile ("/test-dir/notes.md", new MockFileData ("x"));

        FileDialog dialog = new TestableFileDialog (fileSystem)
        {
            OpenMode = OpenMode.File,
            AllowedTypes = [new AllowedType ("Text", ".txt"), new AllowedType ("Markdown", ".md")]
        };

        dialog.Style.ShowNavigationButtons = false;
        dialog.Style.ShowParentEntry = false;
        dialog.Style.ShowTreeToggle = false;
        dialog.Path = "/test-dir";

        app.Begin (dialog);

        return dialog;
    }

    // The name of the field holding the view that has focus, or null when no known view has focus
    private static string? FocusName (FileDialog dialog)
    {
        View? focused = dialog.MostFocused;

        foreach (string name in TabOrderAfterPath.Append ("_btnUp"))
        {
            if (ReferenceEquals (focused, GetFieldOrNull (dialog, name)))
            {
                return name;
            }
        }

        return null;
    }

    private static View? GetFieldOrNull (FileDialog dialog, string name)
    {
        FieldInfo? field = typeof (FileDialog).GetField (name, BindingFlags.Instance | BindingFlags.NonPublic);

        return field?.GetValue (dialog) as View;
    }

    private static T GetField<T> (FileDialog dialog, string name) where T : class
    {
        FieldInfo? field = typeof (FileDialog).GetField (name, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull (field);

        return Assert.IsType<T> (field!.GetValue (dialog));
    }

    private sealed class TestableFileDialog (MockFileSystem fileSystem) : FileDialog (fileSystem);
}
