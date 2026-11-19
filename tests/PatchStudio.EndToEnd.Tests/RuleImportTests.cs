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

public sealed class RuleImportTests
{
    private const string Armor = "SKSE/Plugins/SkyPatcher/armor/Tweaks/vendor.ini";

    [Fact]
    public void AnImportedFileBecomesTheProjectsRulesAndItsFrameworkStopsRunningItInTheEditorUntilUndone()
    {
        using var game = new SkyrimMo2("ArmorLight", "VendorItemArmor", "TweaksOwnKeyword");
        var (light, vendor, own) = (game.Keyword("ArmorLight"), game.Keyword("VendorItemArmor"), game.Keyword("TweaksOwnKeyword"));
        var leather = game.Mod("Armory").Armors.AddNew("Leather");
        leather.Keywords = [new FormLink<IKeywordGetter>(light)];
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        game.Files("Tweaks", Armor, $"filterByKeywords=Skyrim.esm|{light.ID:X}:keywordsToAdd=Skyrim.esm|{vendor.ID:X},Skyrim.esm|{own.ID:X}\n");
        game.Files("Chances", "Chance_KID.ini", $"Keyword = VendorItemArmor|Armor|0x{light.ID:X}~Skyrim.esm|NONE|50\n");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));
        var context = session.Contexts(session.Records.Kind("Armor"), session.Records.Catalog(session.Records.Kind("Armor")).Records).Single();
        var added = new AddKeyword(new KeywordForm(vendor));

        var files = session.RuleFiles();
        var tweaks = files.Single(f => f.Path.EndsWith("vendor.ini", StringComparison.OrdinalIgnoreCase));
        tweaks.Framework.ShouldBe("SkyPatcher");
        tweaks.Mod.ShouldBe("Tweaks");
        tweaks.Unimportable.ShouldBeNull();
        session.EditsOf(tweaks).ShouldBe(2);
        files.Single(f => f.Path.EndsWith("Chance_KID.ini", StringComparison.OrdinalIgnoreCase)).Unimportable.ShouldNotBeNull().ShouldContain("chance", Case.Sensitive);
        var ownAdded = new AddKeyword(new KeywordForm(own));
        session.Baseline(context).Select(e => e.Edit.Change).ShouldContain(added);

        var actions = session.ImportActions([tweaks]);
        var replay = session.Do(actions);

        actions.OfType<AddRule>().ShouldHaveSingleItem().Rule.Changes.ShouldBe([new HasTrait("vanilla:VendorItemArmor"), ownAdded]);
        replay.Edits.Select(e => e.Edit).ShouldBe([new Edit(leather.FormKey, added), new Edit(leather.FormKey, ownAdded)], ignoreOrder: true);
        replay.Edits.Select(e => e.Origin).OfType<ProjectOrigin>().ShouldAllBe(o => o.Rule.Source == tweaks.Rules.Single().Source);
        replay.Traits[leather.FormKey].Keys.ShouldBe(["vanilla:VendorItemArmor"]);
        session.Baseline(context).Where(e => e.Origin is RuntimeOrigin { Framework: "SkyPatcher" }).ShouldBeEmpty();
        session.RuleFiles().ShouldNotContain(f => f.Path == tweaks.Path);

        session.Undo().Edits.ShouldBeEmpty();
        session.Baseline(context).Where(e => e.Origin is RuntimeOrigin { Framework: "SkyPatcher" }).Select(e => e.Edit.Change).ShouldBe([added, ownAdded], ignoreOrder: true);
    }
}
