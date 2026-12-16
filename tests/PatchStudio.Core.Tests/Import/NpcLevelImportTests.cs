// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Export;
using PatchStudio.Core.Import;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Games;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using Shouldly;

using PatchStudio.Core.Tests.Export;

namespace PatchStudio.Core.Tests.Import;

public sealed class NpcLevelImportTests
{
    [Fact]
    public void AnImportedNpcLevelIsWrittenByThePluginOneFollowingThePlayersIncluded()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var bandit = master.Npcs.AddNew("Bandit");
        bandit.Configuration.Level = new PcLevelMult { LevelMult = 1 };
        var guard = master.Npcs.AddNew("Guard");
        guard.Configuration.Level = new NpcLevel { Level = 5 };
        var mine = new SkyrimMod(ModKey.FromFileName("Mine.esp"), SkyrimRelease.SkyrimSE);
        mine.Npcs.GetOrAddAsOverride(bandit).Configuration.Level = new NpcLevel { Level = 20 };
        mine.Npcs.GetOrAddAsOverride(guard).Configuration.Level = new NpcLevel { Level = 30 };

        using var importing = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        Write(importing, master, $"{mods}/Base/Base.esm");
        Write(importing, mine, $"{mods}/Mine/Mine.esp");
        importing.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n*Mine.esp\n");
        var imported = EspImporter.Import(new RecordResolver(GameData.Load(TestAmethyst.Profile(importing, "+Mine\n+Base\n")), RecordKinds.For(GameRelease.SkyrimSE)), mine.ModKey, Project.Of([]));
        Edit[] edits = [.. imported.Actions.Cast<AddRule>().Select(a => new Edit(((FormIs)a.Rule.Filter).Form, a.Rule.Changes.Single()))];
        edits.ShouldBe([new Edit(bandit.FormKey, new SetField(RecordField.Level, 20)), new Edit(guard.FormKey, new SetField(RecordField.Level, 30))], ignoreOrder: true);

        using var exporting = new TempTree();
        Write(exporting, master, "game/Data/Base.esm");
        exporting.File("plugins.txt", "*Base.esm\n");
        var data = GameData.Load(DataSource.FromGameData(GameRelease.SkyrimSE, exporting.Path("game"), exporting.Path("plugins.txt")));
        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.SkyrimSE));
        var modlist = new ModlistContext(data, resolver.Catalog(resolver.Kind("Keyword")));
        var records = resolver.Resolve(edits.Select(e => e.Target), [])
            .ToDictionary(r => r.Key, r => (IRecordContext)modlist.ContextOf(r.Value.Record, r.Value.Kind, r.Value.Plugin));
        var plan = ExportPlan.For([(new EspWriter(GameRelease.SkyrimSE, data.LoadOrder, GameLanguage.Of(data.Source)), [.. edits.Select(AppliedEdit.Manual)])], records);
        plan.Unexpressed.ShouldBeEmpty();
        ExportedTo.Folder(plan, records, modlist, exporting.Path("out"), _ => "Levels").Problems.ShouldBeEmpty();

        using var patch = SkyrimMod.CreateFromBinaryOverlay(exporting.Path("out/Levels.esp"), SkyrimRelease.SkyrimSE);
        patch.Npcs.ToDictionary(n => n.FormKey, n => ((INpcLevelGetter)n.Configuration.Level).Level)
            .ShouldBe(new Dictionary<FormKey, short> { [bandit.FormKey] = 20, [guard.FormKey] = 30 });
    }

    private static void Write(TempTree tree, SkyrimMod mod, string path)
    {
        tree.Dir(Path.GetDirectoryName(path)!);
        mod.WriteToBinary(tree.Path(path));
    }
}
