// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Patching;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class StandingProblemEqualityTests
{
    private static readonly ModKey Plugin = ModKey.FromFileName("A.esp");

    private static readonly Func<Problem>[] Problems =
    [
        () => new PluginsAfterProject(Plugin, [ModKey.FromFileName("B.esp")]),
        () => new LayerCannotExpress("L", new WriterInfo("w", "W"), [new Edit(new FormKey(Plugin, 0x800), new SetName("X"))]),
        () => new PrecombinedEdits([new FormKey(Plugin, 0x800)], 1),
        () => new CellsSkipped("L", [new FormKey(Plugin, 0x800)], [Plugin]),
        () => new WrittenFilesDiffer("L", ["a.ini"]),
        () => new LayerSupersedes("L", [new Superseded(SupersededKind.Plugin, "B.esp", SupersededReason.Imported)], 3),
    ];

    [Fact]
    public void AProblemReadTwiceIsTheSameUnlessItsRuleDiffers()
    {
        foreach (var make in Problems)
        {
            make().ShouldBe(make());
            make().GetHashCode().ShouldBe(make().GetHashCode());
            (make() with { Rule = new Rule(new FormIs(new FormKey(Plugin, 0x800)), [new SetName("X")]) }).ShouldNotBe(make());
        }
    }
}
