// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.Tools;

/// <summary>What a run's programs say, kept as it comes.</summary>
public sealed class ToolLogTests
{
    [Fact]
    public void ItKeepsTheNewestLinesAndTellsOfEachAsItComes()
    {
        var log = new ToolLog();
        var told = 0;
        log.Added += (_, _) => told++;

        foreach (var i in Enumerable.Range(0, ToolLog.Kept + 2))
        {
            log.Add($"line {i}");
        }

        told.ShouldBe(ToolLog.Kept + 2);
        log.Lines.Count.ShouldBe(ToolLog.Kept);
        (log.Lines[0], log.Lines[^1]).ShouldBe(("line 2", $"line {ToolLog.Kept + 1}"));
    }

    [Fact]
    public void AFolderIsNamedOnceWithoutItsLastSeparator()
    {
        var log = new ToolLog();

        log.Name(@"Z:\run\data\", ToolFolder.Data);
        log.Name(@"Z:\run\data", ToolFolder.Data);
        log.Name("/run/out/", ToolFolder.Output);
        log.Name("/", ToolFolder.Temp);

        log.Folders.ShouldBe([(@"Z:\run\data", ToolFolder.Data), ("/run/out", ToolFolder.Output)]);
    }

    [Fact]
    public void WhatAProgramPrintsGoesToTheLogButNotWhatItIsAnsweredOn()
    {
        using var tree = new TempTree();
        var printed = new ToolLog();
        ToolProcess.Run(new ToolCommand(Sh.Program, ["-c", "echo out; echo err >&2"], tree.Root), log: printed, cancel: TestContext.Current.CancellationToken);
        printed.Lines.Order(StringComparer.Ordinal).ShouldBe(["err", "out"]);

        var answered = new ToolLog();
        ToolProcess.Run(
            new ToolCommand(Sh.Program, ["-c", "echo ask; read -r said; echo \"got $said\" >&2"], tree.Root),
            answer: line => line == "ask" ? "yes" : null,
            log: answered,
            cancel: TestContext.Current.CancellationToken);
        answered.Lines.ShouldBe(["got yes"]);
    }
}
