// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using PatchStudio.Core.Presets;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Settings;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Traits;
using Shouldly;

namespace PatchStudio.Tests.Traits;

/// <summary>Presets set common keywords at once across vocabularies: picked by name, made by the user, kept for every project.</summary>
public sealed class PresetTests
{
    private static readonly FakePatcher Outfit = new(
        "outfit",
        [
            new FakeTrait("AND_ArmorTop", _ => []), new FakeTrait("AND_Bra", _ => []), new FakeTrait("SLA_Brabikini", _ => []),
            new FakeTrait("CoveredNipples", _ => [], exclusiveGroup: "nipples"), new FakeTrait("ExposedNipples", _ => [], exclusiveGroup: "nipples"),
        ]);

    [Fact]
    public Task TheBraPresetTakesOffTheTopTheProjectPutOnAndPutsOnEveryInstalledBraAndCoversTheNipples() => Headless.Run(async () =>
    {
        using var panel = await TraitsWindow.Show([Outfit], applied: ["outfit:AND_ArmorTop"]).ConfigureAwait(true);
        var presets = panel.Traits.Presets;
        await Ui.Until(() => TraitTree.Row(panel.Traits, "AND_Bra") is not null, "the Traits").ConfigureAwait(true);

        presets.Picked = presets.Choices.Single(c => c.Label == Strings.PresetBra);
        await Ui.Until(() => panel.Acted.Count > 0, "the preset applied").ConfigureAwait(true);

        panel.Acted.Select(a => a switch
        {
            ApplyTrait apply => $"+{apply.Trait}",
            RemoveTrait remove => $"-{remove.Trait}",
            _ => a.ToString(),
        }).ShouldBe(["-outfit:AND_ArmorTop", "+outfit:AND_Bra", "+outfit:SLA_Brabikini", "+outfit:CoveredNipples"], ignoreOrder: true);
        presets.Picked.ShouldBeNull();
    });

    [Fact]
    public Task APresetMadeFromTheSelectionSetsWhatEveryRecordHasAndLeavesTheRestAlone() => Headless.Run(async () =>
    {
        var bra = new FakePatcher("outfit", [new FakeTrait("AND_Bra", _ => [], present: _ => true), new FakeTrait("SLA_Brabikini", _ => [], present: _ => true), new FakeTrait("AND_ArmorTop", _ => [])]);
        using var panel = await TraitsWindow.Show([bra]).ConfigureAwait(true);
        await Ui.Until(() => TraitTree.Row(panel.Traits, "AND_Bra") is not null, "the Traits").ConfigureAwait(true);
        PresetEditorViewModel? editor = null;
        using var handler = panel.Traits.Presets.ShowEditor.RegisterHandler(context =>
        {
            editor = context.Input;
            context.SetOutput(System.Reactive.Unit.Default);
        });
        await panel.Traits.Presets.Edit.Execute().ToTask().ConfigureAwait(true);

        await editor!.FromSelection.Execute().ToTask().ConfigureAwait(true);

        editor.Selected!.Settings.ShouldBe(new Dictionary<string, string> { ["bra"] = "bra" });
        editor.Groups.Single(g => g.Id == "bra").Chosen.Label.ShouldBe(PresetText.State("bra"));
        editor.Groups.Single(g => g.Id == "top").Chosen.Label.ShouldBe(Strings.PresetLeave);
        editor.Name = "Just a bra";
        editor.Groups.Single(g => g.Id == "top").Chosen = editor.Groups.Single(g => g.Id == "top").Options.Single(o => o.State == PresetGroup.None);
        await editor.Save.Execute().ToTask().ConfigureAwait(true);
        var mine = panel.Traits.Presets.Choices[^1];
        mine.Label.ShouldBe("Just a bra");
        mine.Settings.ShouldBe(new Dictionary<string, string> { ["bra"] = "bra", ["top"] = PresetGroup.None }, ignoreOrder: true);
        editor.Dispose();
    });

    [Fact]
    public void UserPresetsAreKeptInTheirFileRenamedInPlaceAndDeleted()
    {
        var path = Path.Combine(Path.GetTempPath(), "patchstudio-presets-" + Guid.NewGuid().ToString("N"), "presets.xml");
        var store = UserPresets.Load(path);
        store.Save(new Preset("One", new Dictionary<string, string> { ["bra"] = "bra" }));
        store.Save(new Preset("Two", new Dictionary<string, string> { ["shoes"] = "heels" }));

        store.Save(new Preset("First", new Dictionary<string, string> { ["bra"] = PresetGroup.None }), "One");

        UserPresets.Load(path).All.Select(p => (p.Id, string.Join(",", p.Settings.Select(s => $"{s.Key}={s.Value}")))).ShouldBe([("First", "bra=none"), ("Two", "shoes=heels")]);
        store.Delete("First");
        UserPresets.Load(path).All.Select(p => p.Id).ShouldBe(["Two"]);
    }

    [Fact]
    public void EveryShippedPresetGroupAndStateHasTextOfItsOwn()
    {
        var catalog = PresetCatalog.Shipped;
        catalog.Groups.Where(g => PresetText.Group(g.Id) == g.Id).Select(g => g.Id).ShouldBeEmpty();
        catalog.Groups.SelectMany(g => g.States).Where(s => PresetText.State(s.Id) == s.Id).Select(s => s.Id).ShouldBeEmpty();
        catalog.Presets.Where(p => PresetText.Preset(p.Id) == p.Id).Select(p => p.Id).ShouldBeEmpty();
    }

    [Fact]
    public Task TheShortcutListsThePresetsOfTheTraitsTabShown() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Plate");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Traits is not null, "the project").ConfigureAwait(true);

        await project.OpenPresets.Execute().ToTask().ConfigureAwait(true);

        project.Traits!.Presets.IsOpen.ShouldBeTrue();
    });
}
