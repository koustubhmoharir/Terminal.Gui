// Claude - Haiku 5.5

using System.IO.Abstractions.TestingHelpers;
using System.Reflection;

namespace UnitTests.Views;

public class FileDialogTypeFilterTests
{
    [Fact]
    public void TypeFilter_ChoosingEntry_ChangesWhichFilesAreListed ()
    {
        VirtualTimeProvider time = new ();
        using IApplication app = Application.Create (time);
        app.Init (DriverRegistry.Names.ANSI);

        MockFileSystem fileSystem = new ();
        fileSystem.AddFile ("/test-dir/a.json", new MockFileData ("{}"));
        fileSystem.AddFile ("/test-dir/b.txt", new MockFileData ("text"));

        using FileDialog dialog = new TestableFileDialog (fileSystem)
        {
            OpenMode = OpenMode.File,
            AllowedTypes = [new AllowedType ("Config", ".json"), new AllowedTypeAny ()]
        };
        dialog.Path = "/test-dir";

        app.Begin (dialog);

        DropDownList filter = GetField<DropDownList> (dialog, "_typeFilterDropDown");

        // The first entry is the initial filter: only the JSON file is listed
        Assert.Equal (["a.json"], ListedNames (dialog));

        filter.Value = dialog.AllowedTypes [1].ToString ();

        Assert.Equal (dialog.AllowedTypes [1], dialog.CurrentFilter);
        Assert.Equal (["a.json", "b.txt"], ListedNames (dialog));

        filter.Value = dialog.AllowedTypes [0].ToString ();

        Assert.Equal (dialog.AllowedTypes [0], dialog.CurrentFilter);
        Assert.Equal (["a.json"], ListedNames (dialog));
    }

    private static string [] ListedNames (FileDialog dialog) => dialog.State!.Children
                                                                      .Where (c => !c.IsParent)
                                                                      .Select (c => c.Name)
                                                                      .OrderBy (n => n, StringComparer.Ordinal)
                                                                      .ToArray ();

    private static T GetField<T> (FileDialog dialog, string name) where T : class
    {
        FieldInfo? field = typeof (FileDialog).GetField (name, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull (field);

        return Assert.IsType<T> (field!.GetValue (dialog));
    }

    private sealed class TestableFileDialog (MockFileSystem fileSystem) : FileDialog (fileSystem);
}
