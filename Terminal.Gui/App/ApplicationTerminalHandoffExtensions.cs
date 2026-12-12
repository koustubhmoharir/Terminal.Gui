namespace Terminal.Gui.App;

internal interface ITerminalHandoffCoordinator
{
    IDisposable ReleaseTerminal (IApplication app);
}

/// <summary>Temporarily releases the terminal for a foreground program.</summary>
public static class ApplicationTerminalHandoffExtensions
{
    /// <summary>
    /// Releases the terminal until the returned lease is disposed. Call and dispose on the
    /// application thread, and do not pump the application loop while the lease is held.
    /// Unsupported drivers and redirected terminals throw before granting ownership.
    /// </summary>
    public static IDisposable ReleaseTerminal (this IApplication app)
    {
        ArgumentNullException.ThrowIfNull (app);
        if (app is not ApplicationImpl { Coordinator: ITerminalHandoffCoordinator coordinator })
        {
            throw new NotSupportedException ("This application does not support terminal handoff.");
        }
        return coordinator.ReleaseTerminal (app);
    }
}
