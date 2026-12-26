using System.Text;

namespace DriverTests.AnsiHandling;

public class DoubleUnderlineTests
{
    [Theory]
    [InlineData (TextStyle.None, TextStyle.DoubleUnderline, true, "\x1b[4:2m")]
    [InlineData (TextStyle.Underline, TextStyle.DoubleUnderline, true, "\x1b[4:2m")]
    [InlineData (TextStyle.DoubleUnderline, TextStyle.Underline, true, "\x1b[4m")]
    [InlineData (TextStyle.DoubleUnderline, TextStyle.None, true, "\x1b[24m")]
    [InlineData (TextStyle.None, TextStyle.DoubleUnderline, false, "\x1b[4m")]
    [InlineData (TextStyle.Underline, TextStyle.DoubleUnderline, false, "")]
    [InlineData (TextStyle.DoubleUnderline | TextStyle.Underline, TextStyle.Underline, true, "\x1b[4m")]
    [InlineData (TextStyle.DoubleUnderline | TextStyle.Bold, TextStyle.Italic, true, "\x1b[22;3;24m")]
    public void StyleTransitions (TextStyle previous, TextStyle next, bool supported, string expected)
    {
        StringBuilder output = new ();
        EscSeqUtils.CSI_AppendTextStyleChange (output, previous, next, supported);
        Assert.Equal (expected, output.ToString ());
        Assert.Equal (expected, EscSeqUtils.CSI_BuildTextStyleChange (previous, next, supported));
    }

    [Theory]
    [InlineData ("xterm-kitty", null, null, true)]
    [InlineData (null, "kitty", null, true)]
    [InlineData (null, "ghostty", null, true)]
    [InlineData (null, null, "session", true)]
    [InlineData ("xterm-256color", null, null, false)]
    [InlineData ("screen-256color", "kitty", "session", false)]
    public void DetectSupport (string? term, string? program, string? session, bool expected)
    {
        Assert.Equal (expected, EscSeqUtils.SupportsDoubleUnderline (term, program, session));
    }
}
