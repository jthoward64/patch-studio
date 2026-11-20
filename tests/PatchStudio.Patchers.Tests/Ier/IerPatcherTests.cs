// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging.Abstractions;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Layout;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Ier;

public sealed class IerPatcherTests
{
    private const string Dll = "SKSE/Plugins/po3_ItemEquipRestrictor.dll";

    private readonly SkyrimMod _mod = new(ModKey.FromFileName("Mod.esp"), SkyrimRelease.SkyrimSE);

    [Fact]
    public void OffersEachKindWithEachFlagAndItsNegationAndEveryOtherRestrictKeywordAPluginDefines()
    {
        var female = _mod.Keywords.AddNew("RestrictEquip:Female");
        _mod.Keywords.AddNew("RestrictEquip:Level(10)+Player,!ActorTypeVampire,Smithing(50):DebuffPerk");
        _mod.Keywords.AddNew("RestrictEquipment");
        var armor = _mod.Armors.AddNew("Armor");
        armor.Keywords = [female.ToLink()];
        var book = _mod.Books.AddNew("Book");
        var spell = _mod.Spells.AddNew("Spell");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _mod);
        modlist.Binary[Dll] = [];

        var session = BuiltPatchers.Open("ier", modlist);
        var traits = session.Traits;

        traits.Count.ShouldBe(31);
        string[] sections = ["Female", "Male", "Player", "NPC", "In combat"];
        string[] flags = ["Female", "Male", "Player", "NPC", "Combat"];
        LayoutText.Of(session.Layout.ShouldBeOfType<TraitSection>().Children[0]).ShouldBe(
            $"Section(Who can equip it)[{string.Join(" ", sections.Zip(flags, (s, f) => $"Select({s}:RestrictEquip:{f},RestrictEquip:!{f})"))} "
            + "Checks(:RestrictEquip:Level(10)+Player,!ActorTypeVampire,Smithing(50):DebuffPerk)]");
        var notFemale = traits.Single(t => t.Info.Name == "RestrictEquip:!Female");
        notFemale.Info.DisplayName.ShouldBe("not female");
        notFemale.Info.Description.ShouldBe("Item Equip Restrictor lets only an actor that is not female equip it (RestrictEquip:!Female)");
        notFemale.Info.ExclusiveGroup.ShouldBe("RestrictEquip:Female");
        notFemale.Expand(modlist.Context(armor)).Select(e => e.Change).ShouldBe(
            [new RemoveKeyword(new KeywordForm(female.FormKey)), new AddKeyword(new RuntimeKeyword("RestrictEquip:!Female"))]);
        traits.Single(t => t.Info.Name == "RestrictEquip:Female").IsPresent(modlist.Context(armor)).ShouldBeTrue();
        var complex = traits[^1];
        complex.Info.Description.ShouldBe(
            "Item Equip Restrictor lets only an actor that is level 10 or higher and the player or not with ActorTypeVampire or at 50 or higher in Smithing equip it; "
            + "the player still can, and gets DebuffPerk (RestrictEquip:Level(10)+Player,!ActorTypeVampire,Smithing(50):DebuffPerk)");
        complex.Info.ExclusiveGroup.ShouldBeNull();
        notFemale.AppliesTo(modlist.Context(armor)).ShouldBeTrue();
        notFemale.AppliesTo(modlist.Context(book)).ShouldBeFalse();
        traits.Single(t => t.Info.Name == "RestrictPickUp:Player").AppliesTo(modlist.Context(book)).ShouldBeTrue();
        traits.Single(t => t.Info.Name == "RestrictCast:NPC").AppliesTo(modlist.Context(spell)).ShouldBeTrue();
        traits.Single(t => t.Info.Name == "RestrictCast:NPC").AppliesTo(modlist.Context(armor)).ShouldBeFalse();

        var kid = BuiltPatchers.Open("kid", modlist).Writers.ShouldHaveSingleItem();
        kid.CanExpress(notFemale.Expand(modlist.Context(armor)).Last(), modlist.Context(armor)).ShouldBeTrue();
    }

    [Fact]
    public void DoesNotOpenWithoutItsDll()
    {
        var opening = BuiltPatchers.Get("ier").Open(new TestModlist(GameRelease.SkyrimSE, _mod), NullLogger.Instance);

        opening.Session.ShouldBeNull();
        opening.Reason.ShouldNotBeNull().ShouldContain("Item Equip Restrictor");
    }
}
