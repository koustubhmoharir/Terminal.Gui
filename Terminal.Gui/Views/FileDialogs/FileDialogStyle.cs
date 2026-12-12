using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO.Abstractions;

namespace Terminal.Gui.Views;

/// <summary>Stores style settings for <see cref="FileDialog"/>.</summary>
public class FileDialogStyle
{
    private readonly IFileSystem? _fileSystem;

    /// <summary>Creates a new instance of the <see cref="FileDialogStyle"/> class.</summary>
    public FileDialogStyle (IFileSystem? fileSystem)
    {
        _fileSystem = fileSystem;

        TreeRootGetter = DefaultTreeRootGetter;

        DateFormat = CultureInfo.CurrentCulture.DateTimeFormat.SortableDateTimePattern;
    }

    /// <summary>Gets or sets the text on the 'Cancel' button.</summary>
    public string CancelButtonText { get; set; } = Strings.btnCancel;

    /// <summary>
    ///     Gets or sets the background colour of odd rows (row index 1, 3, 5, ...) of the files table, so the rows are
    ///     striped. Even rows keep the table's normal background. Defaults to <see langword="null"/> (no stripes).
    /// </summary>
    /// <remarks>Set before the dialog is shown.</remarks>
    public Color? AlternateRowBackground { get; set; }

    /// <summary>
    ///     Gets or sets the background colour of the column header text of the files table. The header text keeps the
    ///     table's normal foreground and is bold, whether or not the table has focus. Defaults to <see langword="null"/>,
    ///     which uses the table's normal background.
    /// </summary>
    /// <remarks>Set before the dialog is shown.</remarks>
    public Color? HeaderBackground { get; set; }

    /// <summary>
    ///     Gets or sets whether the file type colour (see <see cref="ColorProvider"/>) applies only to the Type column.
    ///     When <see langword="true"/> the Filename and Size columns use the table's normal foreground (the Filename column
    ///     can take <see cref="FilenameForeground"/> instead), on the row's background, so stripes still show. The Modified
    ///     column keeps <see cref="RecentlyModifiedForeground"/>. Defaults to <see langword="false"/>.
    /// </summary>
    /// <remarks>Only has an effect when <see cref="UseColors"/> is <see langword="true"/>. Set before the dialog is shown.</remarks>
    public bool ColorTypeOnly { get; set; }

    /// <summary>
    ///     Gets or sets the foreground colour of every name in the Filename column, files and folders alike. It takes the
    ///     place of the file type colour (see <see cref="ColorProvider"/>) in that column, whether or not
    ///     <see cref="UseColors"/> is set. Defaults to <see langword="null"/>, which colours names as
    ///     <see cref="UseColors"/> says.
    /// </summary>
    /// <remarks>Set before the dialog is shown.</remarks>
    public Color? FilenameForeground { get; set; }

    /// <summary>
    ///     Gets or sets the attribute of the selected row's name (with its icon) while the files table has focus and
    ///     <see cref="SelectionGutter"/> is set, so the name can show on its own colour with contrasting text. The gutter and
    ///     the rest of the column are not drawn with it. Defaults to <see langword="null"/>, which draws the selected name
    ///     as <see cref="SelectionGutter"/> says: in its own colours, bold.
    /// </summary>
    /// <remarks>Set before the dialog is shown.</remarks>
    public Attribute? SelectedFilenameAttribute { get; set; }

    /// <summary>
    ///     Gets or sets the class that is responsible for determining which color to use to represent files and
    ///     directories when <see cref="UseColors"/> is <see langword="true"/>.
    /// </summary>
    public FileSystemColorProvider ColorProvider { get; set; } = new ();

    /// <summary>
    ///     Gets or sets the culture to use (e.g. for number formatting). Defaults to
    ///     <see cref="CultureInfo.CurrentUICulture"/>.
    /// </summary>
    public CultureInfo Culture { get; set; } = CultureInfo.CurrentUICulture;

    /// <summary>
    ///     Gets or sets the format to use for date/times in the Modified column. Defaults to
    ///     <see cref="DateTimeFormatInfo.SortableDateTimePattern"/> of the <see cref="CultureInfo.CurrentCulture"/>
    /// </summary>
    public string DateFormat { get; set; }

    /// <summary>
    ///     Gets or sets the default value to use for <see cref="UseColors"/>. This can be populated from .tui config
    ///     files via <see cref="TuiConfigurationBuilder"/>
    /// </summary>
    public static bool DefaultUseColors
    {
        get => FileDialogStyleSettings.Defaults.DefaultUseColors;
        set => FileDialogStyleSettings.Defaults.DefaultUseColors = value;
    }

    /// <summary>
    ///     Gets or sets the default value to use for <see cref="UseUnicodeCharacters"/>. This can be populated from .tui
    ///     config files via <see cref="TuiConfigurationBuilder"/>
    /// </summary>
    public static bool DefaultUseUnicodeCharacters
    {
        get => FileDialogStyleSettings.Defaults.DefaultUseUnicodeCharacters;
        set => FileDialogStyleSettings.Defaults.DefaultUseUnicodeCharacters = value;
    }

    /// <summary>
    ///     Gets or sets error message when user <see cref="OpenMode"/> is <see cref="OpenMode.File"/> and user enters the
    ///     name of an existing directory (File system cannot have a folder with the same name as a file).
    /// </summary>
    public string DirectoryAlreadyExistsFeedback { get; set; } = Strings.fdDirectoryAlreadyExistsFeedback;

    /// <summary>
    ///     Gets or sets error message when user selects a directory that does not exist and <see cref="OpenMode"/> is
    ///     <see cref="OpenMode.Directory"/> and <see cref="FileDialog.MustExist"/> is <see langword="true"/>.
    /// </summary>
    public string DirectoryMustExistFeedback { get; set; } = Strings.fdDirectoryMustExistFeedback;

    /// <summary>
    ///     Gets or sets error message when user <see cref="OpenMode"/> is <see cref="OpenMode.Directory"/> and user
    ///     enters the name of an existing file (File system cannot have a folder with the same name as a file).
    /// </summary>
    public string FileAlreadyExistsFeedback { get; set; } = Strings.fdFileAlreadyExistsFeedback;

    /// <summary>
    ///     Gets or sets error message when user selects a file that does not exist and <see cref="OpenMode"/> is
    ///     <see cref="OpenMode.File"/> and <see cref="FileDialog.MustExist"/> is <see langword="true"/>.
    /// </summary>
    public string FileMustExistFeedback { get; set; } = Strings.fdFileMustExistFeedback;

    /// <summary>Gets or sets the header text displayed in the Filename column of the files table.</summary>
    public string FilenameColumnName { get; set; } = Strings.fdFilename;

    /// <summary>
    ///     Gets or sets error message when user selects a file/dir that does not exist and <see cref="OpenMode"/> is
    ///     <see cref="OpenMode.Mixed"/> and <see cref="FileDialog.MustExist"/> is <see langword="true"/>.
    /// </summary>
    public string FileOrDirectoryMustExistFeedback { get; set; } = Strings.fdFileOrDirectoryMustExistFeedback;

    /// <summary>Gets or sets the class responsible for determining which symbol to use to represent files and directories.</summary>
    /// <remarks>
    ///     To supply custom icons without a Nerd Font, assign a <see cref="FileSystemIconProvider"/> subclass that overrides
    ///     <see cref="FileSystemIconProvider.GetIcon"/> or <see cref="FileSystemIconProvider.GetIconWithOptionalSpace"/>.
    ///     Configure the provider before showing the dialog.
    /// </remarks>
    public FileSystemIconProvider IconProvider { get; set; } = new ();

    /// <summary>Gets or sets the header text displayed in the Modified column of the files table.</summary>
    public string ModifiedColumnName { get; set; } = Strings.fdModified;

    /// <summary>
    ///     Gets or sets a line of key hints shown at the bottom of the dialog, above the buttons. Empty (the default)
    ///     shows no line.
    /// </summary>
    public string KeyHints { get; set; } = string.Empty;

    /// <summary>Gets or sets the text on the 'Ok' button.  Typically, you may want to change this to "Open" or "Save" etc.</summary>
    public string OkButtonText { get; set; } = Strings.btnOk;

    /// <summary>Gets or sets the text displayed in the 'Path' text box when user has not supplied any input yet.</summary>
    public string PathCaption { get; set; } = Strings.fdPathCaption;

    /// <summary>Gets or sets the text displayed in the 'Search' text box when user has not supplied any input yet.</summary>
    public string SearchCaption { get; set; } = Strings.fdSearchCaption;

    /// <summary>
    ///     Gets or sets whether a two-column gutter is shown at the left of each row of the files table, before the Filename
    ///     text. The selected row shows <c>"&gt; "</c> in the gutter and is drawn in its own colours (not the selection
    ///     colours) and bold. Defaults to <see langword="false"/>.
    /// </summary>
    /// <remarks>
    ///     The gutter mark is painted over the blank gutter cells after the table is drawn, in the normal colours of the
    ///     row (on the stripe, when there is one), whether or not the table has focus. Set before the dialog is shown.
    ///     See <see cref="SelectedFilenameAttribute"/> for the selected name.
    /// </remarks>
    public bool SelectionGutter { get; set; }

    /// <summary>Gets or sets the header text displayed in the Size column of the files table.</summary>
    public string SizeColumnName { get; set; } = Strings.fdSize;

    /// <summary>Gets the style settings for the table of files (in currently selected directory).</summary>
    public TableStyle? TableStyle { get; internal set; }

    /// <summary>
    ///     Gets or Sets the method for getting the root tree objects that are displayed in the collapse-able tree in the
    ///     <see cref="FileDialog"/>.  Defaults to all accessible <see cref="System.Environment.GetLogicalDrives"/> and unique
    ///     <see cref="Environment.SpecialFolder"/>.
    /// </summary>
    /// <remarks>Must be configured before showing the dialog.</remarks>
    public Func<Dictionary<IDirectoryInfo, string>> TreeRootGetter { get; set; }

    /// <summary>Gets the style settings for the collapse-able directory/places tree</summary>
    public TreeStyle? TreeStyle { get; internal set; }

    /// <summary>Gets or sets the header text displayed in the Type column of the files table.</summary>
    public string TypeColumnName { get; set; } = Strings.fdType;

    /// <summary>
    ///     Gets or Sets a value indicating whether different colors should be used for different file types/directories.
    ///     Defaults to false.
    /// </summary>
    public bool UseColors { get; set; } = DefaultUseColors;

    /// <summary>Gets or sets whether to use advanced unicode characters which might not be installed on all users computers.</summary>
    public bool UseUnicodeCharacters { get; set; } = DefaultUseUnicodeCharacters;

    /// <summary>
    ///     Gets or sets error message when user attempts to select a file type that is not one of
    ///     <see cref="FileDialog.AllowedTypes"/>
    /// </summary>
    public string WrongFileTypeFeedback { get; set; } = Strings.fdWrongFileTypeFeedback;

    /// <summary>
    ///     <para>
    ///         Gets or sets a flag that determines behaviour when opening (double click/enter) or selecting a
    ///         directory in a <see cref="FileDialog"/>.
    ///     </para>
    ///     <para>
    ///         If <see langword="false"/> (the default) then the <see cref="FileDialog.Path"/> is simply
    ///         updated to the new directory path.
    ///     </para>
    ///     <para>
    ///         If <see langword="true"/> then any typed or previously selected file
    ///         name is preserved (e.g. "c:/hello.csv" when opening "temp" becomes "c:/temp/hello.csv").
    ///     </para>
    /// </summary>
    public bool PreserveFilenameOnDirectoryChanges { get; set; }

    /// <summary>
    ///     Gets or sets the colour that the Modified column blends toward, by the age of each entry's last write: a
    ///     one-day-old or newer entry shows this colour, a seven-day-old entry two thirds of the way from the table's normal
    ///     foreground to it, a thirty-day-old entry one third of the way, and older entries the normal foreground.
    ///     Defaults to <see langword="null"/>, which turns this off.
    /// </summary>
    /// <remarks>Applies whether or not <see cref="UseColors"/> is <see langword="true"/>. Set before the dialog is shown.</remarks>
    public Color? RecentlyModifiedForeground { get; set; }

    /// <summary>
    ///     Gets or sets whether the Up (▲), Back (◄-) and Forward (-►) buttons are shown above the files table. Defaults to
    ///     <see langword="true"/>.
    /// </summary>
    /// <remarks>
    ///     When <see langword="false"/> the buttons are never shown and the row they occupy is removed, so the files table
    ///     starts directly below the path text box. The keyboard shortcuts for going up, back and forward still work.
    ///     Set before the dialog is shown.
    /// </remarks>
    public bool ShowNavigationButtons { get; set; } = true;

    /// <summary>
    ///     Gets or sets whether the ".." row that navigates to the parent directory is listed in the files table. Defaults
    ///     to <see langword="true"/>.
    /// </summary>
    /// <remarks>Set before the dialog is shown. A directory with no entries shows an empty table when this is <see langword="false"/>.</remarks>
    public bool ShowParentEntry { get; set; } = true;

    /// <summary>
    ///     Gets or sets whether the Tree toggle button is shown in the dialog's button row. Defaults to <see langword="true"/>.
    /// </summary>
    /// <remarks>
    ///     When <see langword="false"/> the Tree toggle button is not shown and the directory tree stays hidden. If
    ///     <see cref="FileDialog.AllowedTypes"/> is not empty the file type drop-down is shown at the left of the button row
    ///     instead. Set before the dialog is shown.
    /// </remarks>
    public bool ShowTreeToggle { get; set; } = true;

    private Dictionary<IDirectoryInfo, string> DefaultTreeRootGetter ()
    {
        if (_fileSystem is null)
        {
            return [];
        }
        Dictionary<IDirectoryInfo, string> roots = new ();

        try
        {
            foreach (string d in _fileSystem.Directory.GetLogicalDrives ())
            {
                IDirectoryInfo dir = _fileSystem.DirectoryInfo.New (d);

                roots.TryAdd (dir, d);
            }
        }
        catch (Exception)
        {
            // Cannot get the system disks, that's fine
        }

        try
        {
            foreach (Environment.SpecialFolder special in Enum.GetValues<Environment.SpecialFolder> ())
            {
                try
                {
                    string path = Environment.GetFolderPath (special);

                    if (string.IsNullOrWhiteSpace (path))
                    {
                        continue;
                    }

                    IDirectoryInfo dir = _fileSystem.DirectoryInfo.New (path);

                    if (!roots.ContainsKey (dir) && !roots.ContainsValue (special.ToString ()) && dir.Exists)
                    {
                        roots.Add (dir, special.ToString ());
                    }
                }
                catch (Exception)
                {
                    // Special file exists but contents are unreadable (permissions?)
                    // skip it anyway
                }
            }
        }
        catch (Exception)
        {
            // Cannot get the special files for this OS, oh well
        }

        return roots;
    }
}
