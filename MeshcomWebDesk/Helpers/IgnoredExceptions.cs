using Microsoft.JSInterop;

namespace MeshcomWebDesk.Helpers;

/// <summary>
/// For the places that must not let an exception escape (<c>async void</c> event handlers of a page, fire-and-forget
/// JS calls) but should not hide a real bug either: an exception that only means "the browser tab / circuit is gone"
/// is dropped quietly, anything else is written to the log.
/// </summary>
public static class IgnoredExceptions
{
    /// <summary>
    /// True for the exceptions that appear when the page was closed while the work was still running:
    /// a disposed component or renderer, a cancelled task, a JS call to a browser that has disconnected.
    /// </summary>
    public static bool IsDisconnect(Exception ex) =>
        ex is ObjectDisposedException or OperationCanceledException or JSDisconnectedException;

    /// <summary>
    /// Logs <paramref name="ex"/> unless it is a plain disconnect. Unexpected exceptions get a one-line warning
    /// (type and message); the full exception with its stack trace is written at debug level.
    /// </summary>
    /// <param name="where">Name of the method that swallowed the exception, for the log line.</param>
    public static void Log(ILogger logger, Exception ex, string where)
    {
        if (IsDisconnect(ex))
        {
            logger.LogDebug("{Where}: ignored {Type} (page closed)", where, ex.GetType().Name);
            return;
        }
        logger.LogWarning("{Where}: ignored unexpected {Type}: {Message}", where, ex.GetType().Name, ex.Message);
        logger.LogDebug(ex, "{Where}: stack trace of the ignored exception", where);
    }
}
