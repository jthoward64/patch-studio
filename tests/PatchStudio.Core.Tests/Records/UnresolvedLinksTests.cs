// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Records;

public sealed class UnresolvedLinksTests
{
    [Fact]
    public void AWinningRecordsLinkToAFormItsPluginLacksIsUnresolvedButNotOneToARecordOfATypeTheIndexDidNotReadAnEngineFormOrNone()
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var gone = new FormKey(game.Master.ModKey, 0xABC);
        var plain = game.Mod("Armory").Armors.AddNew("Plain");
        var engine = new FormKey(game.Master.ModKey, 0x14);
        var none = new FormKey(plain.FormKey.ModKey, 0xFFFFFF);
        plain.Keywords = [game.Keyword("ArmorHeavy").ToLink<IKeywordGetter>(), gone.ToLink<IKeywordGetter>(), engine.ToLink<IKeywordGetter>(), none.ToLink<IKeywordGetter>()];
        var modlist = game.Write();
        var data = GameData.Load(modlist.Open().Source);
        var resolver = new RecordResolver(data, RecordKinds.For(data.Source.Release));
        UnresolvedLink[] expected = [new(plain.FormKey, "Armor", gone)];

        using (var every = LinkIndexCache.Get(data, [.. resolver.Kinds, .. resolver.PlacedKinds], null))
        {
            every.Unseen.ShouldBe([gone, engine, none], ignoreOrder: true);
            UnresolvedLinks.Of(data, every).ShouldBe(expected);
        }
        using (var armorOnly = LinkIndexCache.Get(data, [resolver.Kind("Armor")], null))
        {
            armorOnly.Unseen.ShouldBe([game.Keyword("ArmorHeavy"), gone, engine, none], ignoreOrder: true);
            UnresolvedLinks.Of(data, armorOnly).ShouldBe(expected);
        }
        SkyrimMo2.Open(modlist, Project.Of([])).Modlist.UnresolvedLinks().ShouldBe(expected);
    }
}
