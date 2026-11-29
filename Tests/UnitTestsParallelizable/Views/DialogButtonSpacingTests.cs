// Claude - Haiku 5.5

using System.IO.Abstractions.TestingHelpers;
using System.Reflection;
using System.Text;

namespace UnitTests.Views;

/// <summary>
///     Tests for the space between Dialog buttons. The Aligner adds a space between buttons only when the button row has
///     room for it, so a dialog sized to its content relies on <see cref="Dialog{TResult}"/> to add the gap columns.
/// </summary>
public class DialogButtonSpacingTests : TestDriverBase
{
    [Fact]
    public void Buttons_Without_Shadow_Get_One_Space_Between_Each_When_Dialog_Is_Sized_To_Content ()
    {
        IDriver driver = CreateTestDriver (80, 25);
        Dialog dialog = new () { Driver = driver, ShadowStyle = null };
        Button cancel = CreateButton ("Cancel");
        Button discard = CreateButton ("Discard");
        Button save = CreateButton ("Save");

        dialog.AddButton (cancel);
        dialog.AddButton (discard);
        dialog.AddButton (save);
        dialog.Layout ();

        Assert.Equal (cancel.Frame.X + cancel.Frame.Width + 1, discard.Frame.X);
        Assert.Equal (discard.Frame.X + discard.Frame.Width + 1, save.Frame.X);

        // The dialog grows by the two gap columns and is exactly as wide as the buttons and the border
        int buttonsWidth = cancel.Frame.Width + discard.Frame.Width + save.Frame.Width + 2;
        Assert.Equal (buttonsWidth + 2, dialog.Frame.Width);

        dialog.Dispose ();
    }

    [Fact]
    public void Buttons_Without_Shadow_Render_With_One_Space_Between_Each ()
    {
        IDriver driver = CreateTestDriver (80, 25);
        Dialog dialog = new () { Driver = driver, ShadowStyle = null };

        dialog.AddButton (CreateButton ("Cancel"));
        dialog.AddButton (CreateButton ("Discard"));
        dialog.AddButton (CreateButton ("Save"));
        dialog.Layout ();
        dialog.Draw ();

        Assert.Contains ("⟦ Cancel ⟧ ⟦ Discard ⟧ ⟦► Save ◄⟧", ReadScreenRows (driver));

        dialog.Dispose ();
    }

    [Fact]
    public void Buttons_With_Shadow_Keep_Their_Frame_Layout_And_Get_No_Extra_Gap ()
    {
        IDriver driver = CreateTestDriver (80, 25);
        Dialog dialog = new () { Driver = driver, ShadowStyle = null };
        Button cancel = CreateButton ("Cancel", ShadowStyles.Opaque);
        Button discard = CreateButton ("Discard", ShadowStyles.Opaque);
        Button save = CreateButton ("Save", ShadowStyles.Opaque);

        dialog.AddButton (cancel);
        dialog.AddButton (discard);
        dialog.AddButton (save);
        dialog.Layout ();

        // With shadows, each button's frame ends where the next begins: the shadow column is the gap
        Assert.Equal (cancel.Frame.X + cancel.Frame.Width, discard.Frame.X);
        Assert.Equal (discard.Frame.X + discard.Frame.Width, save.Frame.X);

        // The dialog is as wide as the buttons, with no gap columns added
        int buttonsWidth = cancel.Frame.Width + discard.Frame.Width + save.Frame.Width;
        Assert.Equal (buttonsWidth + 2, dialog.Frame.Width);

        dialog.Dispose ();
    }

    [Fact]
    public void Changing_Shadow_After_AddButton_Updates_Dialog_Width ()
    {
        IDriver driver = CreateTestDriver (80, 25);
        Dialog dialog = new () { Driver = driver, ShadowStyle = null };
        Button cancel = CreateButton ("Cancel");
        Button save = CreateButton ("Save");

        dialog.AddButton (cancel);
        dialog.AddButton (save);
        dialog.Layout ();

        // Cancel has no shadow, so the gap between the buttons is a column of the minimum width
        Assert.Equal (cancel.Frame.Width + save.Frame.Width + 1, GetMinimumButtonsWidth (dialog));

        // Giving Cancel a shadow makes its shadow column the gap, so the minimum width loses the gap column
        cancel.ShadowStyle = ShadowStyles.Opaque;
        dialog.Layout ();

        Assert.Equal (cancel.Frame.Width + save.Frame.Width, GetMinimumButtonsWidth (dialog));

        dialog.Dispose ();
    }

    [Fact]
    public void FileDialog_Without_Shadow_And_Tree_Toggle_Hidden_Gets_Space_Between_Cancel_And_Ok ()
    {
        IDriver driver = CreateTestDriver (100, 30);
        MockFileSystem fileSystem = new ();
        fileSystem.AddFile ("/test-dir/file.txt", new MockFileData ("x"));

        using FileDialog dialog = CreateFileDialog (driver, fileSystem);

        // Buttons are set through the Buttons collection after construction, so no process-wide setting changes
        foreach (Button button in dialog.Buttons)
        {
            button.ShadowStyle = null;
        }

        DropDownList filter = GetField<DropDownList> (dialog, "_typeFilterDropDown");
        filter.ShadowStyle = null;

        Button cancel = GetField<Button> (dialog, "_btnCancel");
        Button ok = GetField<Button> (dialog, "_btnOk");

        dialog.Layout ();

        Assert.Equal (cancel.Frame.X + cancel.Frame.Width + 1, ok.Frame.X);
        Assert.True (filter.Frame.X < cancel.Frame.X);
    }

    private static int GetMinimumButtonsWidth (Dialog dialog)
    {
        FieldInfo? field = typeof (Dialog<int>).GetField ("_minimumButtonsSize", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull (field);

        return ((Size)field!.GetValue (dialog)!).Width;
    }

    private static Button CreateButton (string title, ShadowStyles? shadow = null)
    {
        return new ()
        {
            Title = title,
            ShadowStyle = shadow
        };
    }

    private static FileDialog CreateFileDialog (IDriver driver, MockFileSystem fileSystem)
    {
        FileDialog dialog = new TestableFileDialog (fileSystem) { Driver = driver };
        dialog.Style.ShowTreeToggle = false;
        dialog.AllowedTypes = [new AllowedType ("Text", ".txt")];
        dialog.Path = "/test-dir";
        dialog.BeginInit ();
        dialog.EndInit ();
        dialog.Layout ();

        return dialog;
    }

    private static string ReadScreenRows (IDriver driver)
    {
        Cell [,] contents = driver.Contents!;
        StringBuilder text = new ();

        for (int row = 0; row < contents.GetLength (0); row++)
        {
            for (int col = 0; col < contents.GetLength (1); col++)
            {
                text.Append (contents [row, col].Grapheme);
            }

            text.Append ('\n');
        }

        return text.ToString ();
    }

    private static T GetField<T> (FileDialog dialog, string name) where T : class
    {
        FieldInfo? field = typeof (FileDialog).GetField (name, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull (field);

        return Assert.IsAssignableFrom<T> (field!.GetValue (dialog));
    }

    private sealed class TestableFileDialog (MockFileSystem fileSystem) : FileDialog (fileSystem);
}
