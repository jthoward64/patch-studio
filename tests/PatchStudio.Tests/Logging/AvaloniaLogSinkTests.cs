// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Logging;
using Microsoft.Extensions.Logging;
using PatchStudio.Logging;
using Shouldly;

namespace PatchStudio.Tests.Logging;

[Collection(GlobalLog.Name)]
public sealed class AvaloniaLogSinkTests
{
    [Theory]
    [InlineData(LogEventLevel.Verbose, LogLevel.Trace)]
    [InlineData(LogEventLevel.Debug, LogLevel.Trace)]
    [InlineData(LogEventLevel.Information, LogLevel.Debug)]
    [InlineData(LogEventLevel.Warning, LogLevel.Warning)]
    [InlineData(LogEventLevel.Error, LogLevel.Error)]
    [InlineData(LogEventLevel.Fatal, LogLevel.Critical)]
    public void AvaloniaLevelsBelowWarningsAreLoggedALevelLower(LogEventLevel avalonia, LogLevel expected) =>
        AvaloniaLogSink.Level(avalonia).ShouldBe(expected);

    [Theory]
    [InlineData("Error in binding to {Target}.{Property}: {Message}", new object?[] { "TextBlock", "Text", "gone" }, "Error in binding to TextBlock.Text: gone")]
    [InlineData("{A} and {B}", new object?[] { 1 }, "1 and {B}")]
    [InlineData("no values", new object?[] { 1 }, "no values")]
    [InlineData("{Null}", new object?[] { null }, "")]
    public void PlaceholdersAreFilledInOrder(string template, object?[] values, string expected) =>
        AvaloniaLogSink.Fill(template, values).ShouldBe(expected);

    [Fact]
    public Task ABindingThatFindsNothingIsLoggedAsAWarningOfAvalonia() => Headless.Run(async () =>
    {
        var previous = Logger.Sink;
        Logger.Sink = new AvaloniaLogSink();
        try
        {
            using var log = LogCapture.Start();
            var text = new TextBlock { DataContext = new object(), [!TextBlock.TextProperty] = new ReflectionBinding("NotThere") };
            var window = new Window { Content = text };
            window.Show();

            await Ui.Until(() => log.Text.Contains("NotThere", StringComparison.Ordinal), "the binding warning logged").ConfigureAwait(true);
            window.Close();
            log.Text.ShouldMatch(@"warn Avalonia\.Binding: TextBlock: .*NotThere");
        }
        finally
        {
            Logger.Sink = previous;
        }
    });
}
