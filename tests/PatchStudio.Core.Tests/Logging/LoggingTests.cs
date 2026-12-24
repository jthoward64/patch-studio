// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using PatchStudio.Core.Logging;
using Shouldly;

namespace PatchStudio.Core.Tests.Logging;

public sealed partial class LoggingTests
{
    [Theory]
    [InlineData(null, true, LogLevel.Debug)]
    [InlineData(null, false, LogLevel.None)]
    [InlineData("", false, LogLevel.None)]
    [InlineData("trace", false, LogLevel.Trace)]
    [InlineData("WARNING", true, LogLevel.Warning)]
    [InlineData("none", true, LogLevel.None)]
    [InlineData("loud", false, LogLevel.None)]
    [InlineData("42", true, LogLevel.Debug)]
    public void TheVariableNamesTheLevelElseDebugBuildsLogDebugAndReleaseBuildsNothing(string? value, bool debugBuild, LogLevel expected) =>
        LogLevels.From(value, debugBuild).ShouldBe(expected);

    [Fact]
    public void EachEntryIsOneLineOfTimeLevelCategoryAndMessageWithItsExceptionAfter()
    {
        using var output = new StringWriter();
        using (var provider = new TextWriterLoggerProvider(output))
        using (var factory = LoggerFactory.Create(b => b.SetMinimumLevel(LogLevel.Information).AddProvider(provider)))
        {
            var log = factory.CreateLogger("Patching.Replay");
            Hidden(log);
            Replayed(log, 3);
            Failed(log, new InvalidOperationException("broken"));
        }

        var lines = output.ToString().Split(Environment.NewLine);
        lines[0].ShouldMatch(@"^\d\d:\d\d:\d\d\.\d{3} info Patching\.Replay: Replayed 3 actions$");
        lines[1].ShouldMatch(@"^\d\d:\d\d:\d\d\.\d{3} warn Patching\.Replay: A patcher failed$");
        lines[2].ShouldBe("System.InvalidOperationException: broken");
    }

    [Fact]
    public async Task ALogWhoseFileFailsStillCloses()
    {
#pragma warning disable CA2000 // disposed on another thread below
        var sink = new LogSink(new StreamWriter(new Full()) { AutoFlush = true }, owned: true);
#pragma warning restore CA2000
        sink.WriteLine("first", now: true);
        sink.WriteLine("second");

        var closing = Task.Run(sink.Dispose, TestContext.Current.CancellationToken);

        (await Task.WhenAny(closing, Task.Delay(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken))).ShouldBe(closing);
        await closing.ConfigureAwait(true);
    }

    // a file on a disk with no room left
    private sealed class Full : MemoryStream
    {
        public override void Write(byte[] buffer, int offset, int count) => throw new IOException("disk full");

        public override void Write(ReadOnlySpan<byte> buffer) => throw new IOException("disk full");
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "not shown")]
    private static partial void Hidden(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Replayed {Count} actions")]
    private static partial void Replayed(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Warning, Message = "A patcher failed")]
    private static partial void Failed(ILogger logger, Exception exception);
}
