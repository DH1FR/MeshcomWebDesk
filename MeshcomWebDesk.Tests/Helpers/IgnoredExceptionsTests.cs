using MeshcomWebDesk.Helpers;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace MeshcomWebDesk.Tests.Helpers;

public class IgnoredExceptionsTests
{
    private sealed class CapturingLogger : ILogger
    {
        public List<(LogLevel Level, string Message, Exception? Exception)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Entries.Add((logLevel, formatter(state, exception), exception));
    }

    public static TheoryData<Exception> DisconnectExceptions => new()
    {
        new ObjectDisposedException("circuit"),
        new OperationCanceledException(),
        new TaskCanceledException(),
        new JSDisconnectedException("browser gone"),
    };

    public static TheoryData<Exception> RealErrors => new()
    {
        new NullReferenceException("boom"),
        new InvalidOperationException("bad state"),
        new ArgumentException("wrong"),
        new JSException("js failed"),
    };

    [Theory]
    [MemberData(nameof(DisconnectExceptions))]
    public void Disconnect_exceptions_are_recognised(Exception ex) => Assert.True(IgnoredExceptions.IsDisconnect(ex));

    [Theory]
    [MemberData(nameof(RealErrors))]
    public void Other_exceptions_are_not_disconnects(Exception ex) => Assert.False(IgnoredExceptions.IsDisconnect(ex));

    [Theory]
    [MemberData(nameof(DisconnectExceptions))]
    public void A_disconnect_is_not_logged_as_a_warning(Exception ex)
    {
        var log = new CapturingLogger();

        IgnoredExceptions.Log(log, ex, "OnChatChanged");

        Assert.DoesNotContain(log.Entries, e => e.Level >= LogLevel.Warning);
    }

    [Theory]
    [MemberData(nameof(RealErrors))]
    public void A_real_error_is_logged_as_a_warning_with_place_type_and_message(Exception ex)
    {
        var log = new CapturingLogger();

        IgnoredExceptions.Log(log, ex, "OnChatChanged");

        var warning = Assert.Single(log.Entries, e => e.Level == LogLevel.Warning);
        Assert.Contains("OnChatChanged", warning.Message);
        Assert.Contains(ex.GetType().Name, warning.Message);
        Assert.Contains(ex.Message, warning.Message);
        Assert.Null(warning.Exception);   // the warning is one line; the stack trace goes to debug
    }

    [Fact]
    public void The_stack_trace_of_a_real_error_is_kept_at_debug_level()
    {
        var log = new CapturingLogger();
        var ex = new NullReferenceException("boom");

        IgnoredExceptions.Log(log, ex, "OnChatChanged");

        Assert.Contains(log.Entries, e => e.Level == LogLevel.Debug && ReferenceEquals(e.Exception, ex));
    }
}
