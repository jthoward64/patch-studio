// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class RuleOverridesTests
{
    private static readonly FormKey Rags = FormKey.Factory("000800:Skyrim.esm");
    private static readonly FormKey Robes = FormKey.Factory("000801:Skyrim.esm");
    private static readonly FormKey Sword = FormKey.Factory("000802:Skyrim.esm");

    [Fact]
    public void ALaterRulesChangeToAPartOverridesEarlierOnesWhereverTheyComeFromButAdditionsAndUndecidedRulesOverrideNothing()
    {
        var (a, b, c) = (new RuleSource("a.ini", 1), new RuleSource("b.ini", 1), new RuleSource("c.ini", 1));
        RecordRule[] rules =
        [
            new(null, null, null, [new(new SetLink(RecordLink.DefaultOutfit, Rags))]),
            new("A", "Mod", a, [new(new SetLink(RecordLink.DefaultOutfit, Robes)), new(new DistributeItem(Sword))]),
            new("B", "Mod", b, [new(new DistributeItem(Sword)), new(new AddEntry(RecordList.Perks, Sword, 1))]),
            new("C", "Mod", c, [new(new SetLink(RecordLink.DefaultOutfit, Rags)), new(new RemoveEntry(RecordList.Perks, Sword))], Decided: false),
        ];

        var marked = RuleOverrides.Mark(rules, r => r.Source, r => r.Decided, r => r.Changes, (r, changes) => r with { Changes = changes });

        marked.Select(r => r.Changes.Select(m => m.OverriddenBy).ToList()).ShouldBe(
        [
            [a],
            [null, null],
            [null, null],
            [null, null],
        ]);
    }
}
