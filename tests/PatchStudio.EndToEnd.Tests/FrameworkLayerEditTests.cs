// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

/// <summary>What the runtime frameworks do to records once an edit in a framework layer has them read its rules again.</summary>
public sealed class FrameworkLayerEditTests
{
    [Fact]
    public async Task AfterEditsInAKidLayerEveryRecordShowsWhatASessionOpenedOnTheProjectAfreshShows()
    {
        using var game = new SkyrimMo2();
        OutfitFrameworks.Load(game, "ANDD Female");
        var armory = game.Mod("Armory");
        List<FormKey> armors = [];
        foreach (var (id, name) in new[] { ("IronHelmet", "Iron Helmet"), ("SteelBikini", "Steel Bikini"), ("LeatherBoots", "Leather Boots"), ("IronBikini", "Iron Bikini") })
        {
            var armor = armory.Armors.AddNew(id);
            armor.Name = name;
            armors.Add(armor.FormKey);
        }
        var swimwear = armory.FormLists.AddNew("PS_Swimwear");
        game.Files("Rules", "Rules_KID.ini", "Keyword = PS_Swim|Armor|*bikini\nKeyword = PS_Wet|Armor|PS_Swim\nKeyword = PS_Dressed|Armor|AND_Bra\nKeyword = PS_Swim|Armor|AND_Bra\n");
        game.Files("Tweaks", "SKSE/Plugins/po3_Tweaks.dll", []);
        game.Files("Rules", "Rules_FLM.ini", "Collection = Wet|Armor|PS_Wet\nFormList = PS_Swimwear|#Wet\n");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]), SessionOptions.Default);
        session.IntoNewLayer("kid");
        await session.Settled().ConfigureAwait(true);
        var kinds = new[] { session.Records.Kind("Armor"), session.Records.Kind("FormList") };
        // every record asked after each change, as the record list asks again, so the next change has what it worked out to keep
        Shown(session, kinds);

        session.Do([new ApplyTrait("outfit:AND_Bra", [armors[0], armors[2]])]);
        await session.Settled().ConfigureAwait(true);
        Shown(session, kinds);
        session.Do([new RemoveTrait("outfit:AND_Bra", [armors[2]])]);
        await session.Settled().ConfigureAwait(true);

        var fresh = SkyrimMo2.Open(modlist, session.Project, SessionOptions.Default);
        await fresh.Settled().ConfigureAwait(true);
        var shown = Shown(session, kinds);
        shown.ShouldBe(Shown(fresh, kinds));
        shown[armors[0]].ShouldContain("PS_Dressed");
        shown.Values.Count(v => v.Contains("AddToFormList", StringComparison.Ordinal)).ShouldBe(1);
        // the bra the KID layer gives the helmet makes it swimwear for FLM; the boots it took back from are not
        shown[swimwear.FormKey].ShouldContain(armors[0].ToString());
        shown[swimwear.FormKey].ShouldNotContain(armors[2].ToString());
    }

    // every record's runtime Edits through every framework, each with the framework and line it comes from
    private static Dictionary<FormKey, string> Shown(ProjectSession session, IEnumerable<Core.Records.RecordKind> kinds) =>
        kinds.SelectMany(k => session.Contexts(k, session.Records.Catalog(k).Records))
            .ToDictionary(r => r.FormKey, r => string.Join('\n', session.Baseline(r).Select(e => $"{e.Edit} {Line(e.Origin)}")));

    private static string Line(EditOrigin origin) => origin switch
    {
        RuntimeOrigin runtime => $"{runtime.Framework} {runtime.Rule}",
        LayerOrigin layer => $"{layer.Layer} {layer.Runtime.Framework} {layer.Runtime.Rule}",
        _ => origin.ToString(),
    };
}
