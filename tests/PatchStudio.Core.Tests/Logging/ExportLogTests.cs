// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Export;
using Shouldly;

namespace PatchStudio.Core.Tests.Logging;

[Collection(GlobalLog.Name)]
public sealed class ExportLogTests
{
    [Fact]
    public void AFewExportProblemsAreLoggedEachAndManyAsACountOfEachKind()
    {
        static string Exported(int problems) => GlobalLog.Capture(() => Exporter.Export(
            new ExportPlan([], [], [], []) { Notes = [.. Enumerable.Range(1, problems).Select(i => new PatcherText($"note {i}"))] },
            new Dictionary<Mutagen.Bethesda.Plugins.FormKey, IRecordContext>(), null!, "out", "Mine", groupOf: null)).Logged;

        var few = Exported(2);
        few.Split('\n').Count(l => l.Contains("Export problem: PatcherText", StringComparison.Ordinal)).ShouldBe(2);
        few.ShouldContain("Text = note 2");

        var many = Exported(7);
        many.ShouldContain("Export problems: 7 PatcherText");
        many.ShouldNotContain("note 1");
    }
}
