// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class ProblemRowsTests
{
    private static readonly FormKey Gone = FormKey.Factory("00521B:Skyrim.esm");
    private static readonly RuleSource Source = new("SKSE/Plugins/SkyPatcher/npc/Armory.ini", 33);

    [Fact]
    public void AProblemWithAnInstalledRuleShowsItsLineAndFile()
    {
        var rule = new Rule(new FormIs(Gone), [new SetName("X")], Source);

        var row = ProblemRows.Of(new RecordGone(Gone) { Rule = rule }, s => s == Source ? "filterByNpcs=Skyrim.esm|0300521B" : "", p => p == Source.Path ? "/data/Armory.ini" : null);

        row.ShouldBe(new ProblemRowViewModel(
            $"Record {Gone}: no longer in the modlist, so the project's changes to it are skipped", rule, "SKSE/Plugins/SkyPatcher/npc/Armory.ini:33", "filterByNpcs=Skyrim.esm|0300521B", "/data/Armory.ini"));
        row.Removing.ShouldBe([new RemoveRule(rule)]);
    }

    [Fact]
    public void AProblemWithTheProjectsOwnRuleTakesItBackButHasNoLine()
    {
        var rule = new Rule(new FormIs(Gone), [new SetName("X")]);

        var row = ProblemRows.Of(new RecordGone(Gone) { Rule = rule }, _ => throw new InvalidOperationException("no line to read"), _ => throw new InvalidOperationException("no file"));

        row.ShouldBe(new ProblemRowViewModel($"Record {Gone}: no longer in the modlist, so the project's changes to it are skipped", rule));
        row.Removing.ShouldBe([new RemoveRule(rule)]);
    }

    [Fact]
    public void AProblemWithNoRuleIsItsTextAlone()
    {
        var row = ProblemRows.Of(new TraitMissing("removed:trait"), _ => "", _ => null);

        row.ShouldBe(new ProblemRowViewModel(Resources.ProblemText.Of(new TraitMissing("removed:trait"))));
        row.Removing.ShouldBeNull();
    }
}
