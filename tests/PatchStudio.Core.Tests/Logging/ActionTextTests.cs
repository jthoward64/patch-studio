// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Logging;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Logging;

public sealed class ActionTextTests
{
    private static readonly FormKey Plate = FormKey.Factory("000800:Armory.esp");
    private static readonly FormKey Helm = FormKey.Factory("000801:Armory.esp");

    [Fact]
    public void EachActionIsALineNamingWhatItDoesAndToWhat()
    {
        var rule = new Rule(new FormIs(Plate), [new SetName("Plate"), new AddKeyword(new RuntimeKeyword("ArmorHeavy"))]);

        ActionText.Of(new ApplyTrait("vanilla:ArmorHeavy", [Plate], "vanilla:Armor")).ShouldBe("apply Trait vanilla:ArmorHeavy of vanilla:Armor to [000800:Armory.esp]");
        ActionText.Of(new RemoveTrait("vanilla:ArmorHeavy", [Plate, Helm])).ShouldBe("remove Trait vanilla:ArmorHeavy from 2 records");
        ActionText.Of(new AddRule(rule)).ShouldBe("add rule on [000800:Armory.esp] doing SetName, AddKeyword");
        ActionText.Of(new ReplaceRule(rule with { Filter = new HasKeyword(new RuntimeKeyword("ArmorLight")) }, [rule, rule])).ShouldBe("replace rule by HasKeyword doing SetName, AddKeyword with 2 rules");
        ActionText.Of(new CreateRecord("Location", Helm, "LocArmory")).ShouldBe("create Location LocArmory [000801:Armory.esp]");
        ActionText.Of(new IgnoreRuleFiles(["a_KID.ini", "b_KID.ini"])).ShouldBe("take in the rules of 2 files");
    }

    [Fact]
    public void AStepListsItsFirstFewActionsThenHowManyMore()
    {
        IReadOnlyList<ProjectAction> step = [.. Enumerable.Range(0, 7).Select(i => new RemoveTrait($"r{i}", [Plate]))];

        ActionText.Of(step).ShouldBe(string.Join("; ", Enumerable.Range(0, 5).Select(i => $"remove Trait r{i} from [000800:Armory.esp]")) + "; and 2 more");
    }
}
