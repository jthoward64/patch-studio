// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Synthesis;
using Shouldly;

namespace PatchStudio.Core.Tests.Synthesis;

/// <summary>A Synthesis patcher built from source, run in process on a modlist, its output a generated layer.</summary>
public sealed class SynthesisRunTests
{
    [Fact]
    public void APatcherBuiltAgainstTheHostsVersionsRunsInProcessAndItsOutputBecomesALayerWhoseCreatedRecordsKeepTheirFormKeysOnARerun()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("IronCuirass");
        (cuirass.Name, cuirass.Weight, cuirass.EnchantmentAmount) = ("Iron Cuirass", 10, 1);
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var data = GameData.Load(TestAmethyst.Profile(tree, "+Base\n"));
        var session = new ProjectSession(data, Project.New("P", null), []);

        var built = PatcherBuild.Build(Fixture(), "SynthesisFixture.csproj", tree.Path("builds"), TestContext.Current.CancellationToken);
        PatcherBuild.Build(Fixture(), "SynthesisFixture.csproj", tree.Path("builds"), TestContext.Current.CancellationToken).ShouldBe(built);
        (IReadOnlyList<ProjectAction> Actions, IReadOnlyList<Mutagen.Bethesda.Plugins.Records.IMajorRecordGetter> Stored) RunOnce(string folder, IReadOnlyDictionary<string, FormKey> kept)
        {
            using var patcher = PatcherAssembly.Load(built);
            patcher.SettingsTypes.ShouldHaveSingleItem().Name.ShouldBe("Settings");
            patcher.Settle(type =>
            {
                var settings = System.Activator.CreateInstance(type)!;
                type.GetProperty("Factor")!.SetValue(settings, 3f);
                return settings;
            });
            using var output = SynthesisRun.Run(patcher, data, tree.Path(folder), kept, new HashSet<uint>(), TestContext.Current.CancellationToken);
            return SynthesisContent.Of(output, GameRelease.SkyrimSE);
        }

        var (actions, stored) = RunOnce("run1", new Dictionary<string, FormKey>());

        var created = actions.OfType<CreateRecord>().ShouldHaveSingleItem();
        (created.RecordType, created.EditorId, created.Record.ModKey).ShouldBe(("Keyword", "FixtureKeyword", ProjectRecords.Plugin));
        actions.OfType<AddRule>().SelectMany(a => a.Rule.Changes).ShouldContain(new SetField(RecordField.Weight, 30));
        actions.OfType<AddRule>().SelectMany(a => a.Rule.Changes).ShouldContain(new CarryField("", "EnchantmentAmount"));
        stored.Select(r => r.FormKey).ShouldContain(cuirass.FormKey);
        var run = new LayerRun("synthesis:fixture", "1", new Dictionary<string, object>(), DateTimeOffset.UnixEpoch);
        session.Generate("s", new GeneratedStep("Fixture", EspWriter.Id, run, actions) { Carried = stored });
        session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out");
        using (var written = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE))
        {
            var armor = written.Armors.Single();
            (armor.Weight, armor.EnchantmentAmount, armor.Name?.String).ShouldBe((30f, (ushort)9, "Iron Cuirass"));
            written.Keywords.ShouldHaveSingleItem().EditorID.ShouldBe("FixtureKeyword");
        }

        var kept = session.Project.Layers.Single(l => l.Id == "s").Created.ToDictionary(c => c.EditorId, c => c.Record);
        RunOnce("run2", kept).Actions.OfType<CreateRecord>().ShouldHaveSingleItem().Record.ShouldBe(created.Record);
    }

    // the fixture patcher's source, as a git checkout would have it
    private static string Fixture()
    {
        var at = new DirectoryInfo(AppContext.BaseDirectory);
        while (at is not null && !Directory.Exists(Path.Combine(at.FullName, "tests", "fixtures", "SynthesisFixture")))
        {
            at = at.Parent;
        }
        return Path.Combine(at.ShouldNotBeNull().FullName, "tests", "fixtures", "SynthesisFixture");
    }
}
