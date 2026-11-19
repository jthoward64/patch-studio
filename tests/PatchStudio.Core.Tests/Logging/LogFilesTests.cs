// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using PatchStudio.Core.Logging;
using Shouldly;

namespace PatchStudio.Core.Tests.Logging;

public sealed partial class LogFilesTests
{
    private static readonly DateTime Noon = new(2026, 11, 19, 12, 0, 0, DateTimeKind.Local);

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("0", false)]
    [InlineData("false", false)]
    [InlineData("yes", false)]
    [InlineData("1", true)]
    [InlineData("true", true)]
    [InlineData("True", true)]
    public void OnlyOneOrTrueTurnsTheFileOn(string? value, bool expected) => LogFiles.Enabled(value).ShouldBe(expected);

    [Fact]
    public void EachRunWritesItsOwnFileThatLatestLinksTo()
    {
        using var tree = new TempTree();
        var folder = tree.Path("logs");

        var (writer, path) = LogFiles.Open(folder, Noon, 42);
        using (var provider = new TextWriterLoggerProvider(writer, owned: true))
        using (var factory = LoggerFactory.Create(b => b.AddProvider(provider)))
        {
            var log = factory.CreateLogger("Test");
            Opened(log, "Diaries");
        }

        Path.GetFileName(path).ShouldBe("2026-11-19_12-00-00_42.log");
        File.ReadAllText(path).ShouldContain("info Test: Opened Diaries");
        var latest = new FileInfo(Path.Combine(folder, LogFiles.Latest));
        if (!OperatingSystem.IsWindows())
        {
            latest.LinkTarget.ShouldBe(Path.GetFileName(path));
        }
    }

    [Fact]
    public void OnlyTheNewestRunsAreKeptAndLatestMovesToTheNewOne()
    {
        using var tree = new TempTree();
        var folder = tree.Path("logs");
        for (var i = 0; i < LogFiles.Kept + 3; i++)
        {
            LogFiles.Open(folder, Noon.AddMinutes(i), 7).Writer.Dispose();
        }

        var newest = LogFiles.Open(folder, Noon.AddDays(1), 7);
        newest.Writer.Dispose();

        var runs = Directory.GetFiles(folder, "*.log").Select(Path.GetFileName).Where(n => n != LogFiles.Latest).Order(StringComparer.Ordinal).ToList();
        runs.Count.ShouldBe(LogFiles.Kept);
        runs[^1].ShouldBe(Path.GetFileName(newest.Path));
        runs[0].ShouldBe("2026-11-19_12-04-00_7.log");
        if (!OperatingSystem.IsWindows())
        {
            new FileInfo(Path.Combine(folder, LogFiles.Latest)).LinkTarget.ShouldBe(Path.GetFileName(newest.Path));
        }
    }

    [Fact]
    public void ALineLoggedOnceTheOwnedFileIsClosedIsDropped()
    {
        using var tree = new TempTree();
        var (writer, path) = LogFiles.Open(tree.Path("logs"), Noon, 1);
        var provider = new TextWriterLoggerProvider(writer, owned: true);
        var log = provider.CreateLogger("Test");
        Opened(log, "before");

        provider.Dispose();

        Should.NotThrow(() => Opened(log, "after"));
        File.ReadAllText(path).ShouldContain("Opened before");
        File.ReadAllText(path).ShouldNotContain("Opened after");
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Opened {Name}")]
    private static partial void Opened(ILogger logger, string name);
}
