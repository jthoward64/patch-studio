// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using PatchStudio.Core.Logging;
using Shouldly;

namespace PatchStudio.Core.Tests.Logging;

public sealed class OpenStageLogTests
{
    [Fact]
    public void EachStepIsPassedOnAndLoggedWithHowLongItTookOnceTheNextStartsThenTheWholeOpen()
    {
        using var output = new StringWriter();
        using var provider = new TextWriterLoggerProvider(output);
        using var factory = LoggerFactory.Create(b => b.SetMinimumLevel(LogLevel.Debug).AddProvider(provider));
        var told = new List<OpenStage>();
        var stages = new OpenStageLog(new Progress(told), factory.CreateLogger("Opening"));

        stages.Report(OpenStage.ScanningFiles);
        stages.Report(OpenStage.Replaying);
        stages.Done();

        told.ShouldBe([OpenStage.ScanningFiles, OpenStage.Replaying]);
        provider.Flush();
        var lines = output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        lines.Length.ShouldBe(3);
        lines[0].ShouldMatch(@" dbug Opening: ScanningFiles took \d+ ms$");
        lines[1].ShouldMatch(@" dbug Opening: Replaying took \d+ ms$");
        lines[2].ShouldMatch(@" info Opening: Opened the project in \d+ ms$");
    }

    private sealed class Progress(List<OpenStage> told) : IProgress<OpenStage>
    {
        public void Report(OpenStage value) => told.Add(value);
    }
}
