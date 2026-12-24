// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

/// <summary>The Outfit view's reset, taking records' outfit keywords back to the load order's.</summary>
public sealed class OutfitResetTests
{
    private static readonly FormKey ArmorTop = new(ModKey.FromFileName("Advanced Nudity Detection.esp"), 0x82A);

    [Fact]
    public void ResettingTakesBackTheProjectsOutfitKeywordsOnTheRecordsAloneAndLeavesItsOtherEdits()
    {
        using var game = new SkyrimMo2();
        OutfitFrameworks.Load(game, "ANDD Female");
        var armory = game.Mod("Armory");
        var top = armory.Armors.AddNew("Top");
        top.Keywords = [new FormLink<IKeywordGetter>(ArmorTop)];
        var other = armory.Armors.AddNew("Other");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
        session.Do([new ApplyTrait("outfit:AND_Bra", [top.FormKey, other.FormKey]), new RemoveTrait("outfit:AND_ArmorTop", [top.FormKey])]);
        session.Do([new AddRule(new Edit(top.FormKey, new SetName("Renamed")))]);
        var armor = session.Records.Kind("Armor");
        Present(session, top.FormKey).ShouldBe(["outfit:AND_Bra"]);

        var records = session.Contexts(armor, [.. session.Records.Catalog(armor).Records.Where(r => r.FormKey == top.FormKey)]);
        session.Edit(p => OutfitReset.Of(session, p, records, new HashSet<string> { "outfit:AND_Bra", "outfit:AND_ArmorTop" }).Apply(p));

        Present(session, top.FormKey).ShouldBe(["outfit:AND_ArmorTop"]);
        Present(session, other.FormKey).ShouldBe(["outfit:AND_Bra"]);
        session.Replay.Edits.Select(e => e.Edit).ShouldContain(new Edit(top.FormKey, new SetName("Renamed")));
        session.Undo();
        Present(session, top.FormKey).ShouldBe(["outfit:AND_Bra"]);
    }

    // the outfit Traits the record has once the project's edits apply
    private static string[] Present(ProjectSession session, FormKey record)
    {
        var armor = session.Records.Kind("Armor");
        var context = session.Contexts(armor, [.. session.Records.Catalog(armor).Records.Where(r => r.FormKey == record)]).Single();
        return [.. TraitStates.For(session.Patchers, session.Replay, [context], session.Modlist, session.Baseline, TestContext.Current.CancellationToken)
            .Where(s => s.Trait.QualifiedName.StartsWith("outfit:AND_", StringComparison.Ordinal) && s.PresentOnAll).Select(s => s.Trait.QualifiedName).Order(StringComparer.Ordinal)];
    }
}
