// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

public sealed class FlmCollectionEndToEndTests
{
    [Fact]
    public void AnFlmCollectionTakesTheRecordsKidAndTheProjectGiveItsKeywordsAndFollowsTheProjectsChanges()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var marked = master.Keywords.AddNew("Marked");
        master.Keywords.AddNew("KwA");
        var picked = master.Keywords.AddNew("KwP");
        var cuirass = master.Armors.AddNew("Cuirass");
        cuirass.Keywords = [marked.ToLink()];
        master.Armors.AddNew("Boots").Keywords = [picked.ToLink()];
        var list = master.FormLists.AddNew("PS_List");
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{mods}/Rules/A_KID.ini", "Keyword = KwA|Armor|Marked");
        tree.File($"{mods}/Rules/A_FLM.ini", "Collection = Chosen|armor|KwA,KwP\nFormList = PS_List|#Chosen");
        tree.File($"{mods}/Rules/SKSE/Plugins/po3_Tweaks.dll", "");
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var session = new ProjectSession(GameData.Load(TestAmethyst.Profile(tree, "+Rules\n+Base\n")), Project.Of([]), tree.Path("project"), BuiltPatchers.All);
        var lists = session.Records.Kind("FormList");
        var context = session.Contexts(lists, session.Records.Catalog(lists).Records).Single(c => c.FormKey == list.FormKey);
        IEnumerable<FormKey> Added() => session.Baseline(context).Select(e => e.Edit.Change).OfType<AddToFormList>().Select(a => a.Item);

        Added().ShouldBeEmpty();
        session.Do([new AddRule(new Edit(cuirass.FormKey, new AddKeyword(new KeywordForm(picked.FormKey))))]);
        Added().ShouldBe([cuirass.FormKey]);
        session.Undo();
        Added().ShouldBeEmpty();
    }
}
