// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.NpcAppearance;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.NpcAppearance;
using Shouldly;

namespace PatchStudio.Tests.NpcAppearance;

/// <summary>The main window while an NPC Appearance layer is active: the NPCs a modlist gives more than one face, choosing among them, and building the layer.</summary>
public sealed class NpcWorkspaceTests
{
    private static readonly ModKey FaceA = ModKey.FromFileName("FaceA.esp");
    private static readonly ModKey FaceB = ModKey.FromFileName("FaceB.esp");

    [Fact]
    public Task FacesAreListedChosenBuiltChosenForEveryNpcOfAModAndTheirModsSet() => Headless.Run(async () =>
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "nothing mounts the data folder yet");
        using var game = new SkyrimMo2();
        var (lydia, faendal) = Npcs(game);
        using var project = ProjectSetup.Open(game.Write());
        using var making = project.BuiltMod.NewMod.RegisterHandler(context => context.SetOutput(true));
        bool? answer = null;
        List<Confirmation> asked = [];
        using var asking = project.AskChooseFaces.RegisterHandler(context =>
        {
            asked.Add(context.Input);
            context.SetOutput(answer);
        });
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        await project.Layers.AddNpcAppearance.Execute().ToTask().ConfigureAwait(true);
        var list = project.Workspaces!.Current.List.ShouldBeOfType<NpcListViewModel>();
        var editor = project.Workspaces.Current.Editor.ShouldBeOfType<NpcAppearanceEditorViewModel>();
        await Ui.Until(() => list.Rows.Count > 0, "the NPCs read").ConfigureAwait(true);
        NpcFaceChoices Faces() => project.Session!.Project.Layers.Single(l => l.Faces is not null).Faces!;
        LayerRow? Found() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().SingleOrDefault(r => r.IsNpcAppearance);
        Task Tagged(string? tag) => Ui.Until(() => Found()?.Build is { } build && build.Tag == tag, $"the tag {tag}", () => $"{Found()?.Build}; {string.Join("; ", project.Problems)}");
        NpcOptionRow Option(string plugin) => editor.Options.Rows.Single(r => r.Plugins == plugin);

        list.Rows.Select(r => r.EditorId).ShouldBe(["Faendal", "Lydia"]);
        list.Filters.Remove(list.Filters.Chips.Single(c => c.Kind == NpcFilterKinds.Faces));
        list.Rows.Select(r => r.EditorId).ShouldBe(["Camilla", "Faendal", "Lydia"]);

        list.Selected = list.Rows.Single(r => r.EditorId == "Lydia");
        editor.Options.Rows.Select(r => (r.Plugins, r.IsChosen, r.IsLoadOrders)).ShouldBe([("Skyrim.esm", false, false), ("FaceA.esp", false, false), ("FaceB.esp", false, true)]);
        (Option("FaceA.esp").FaceGen, Option("FaceA.esp").Changes).ShouldBe((Strings.NpcFaceGenOwn, "Height"));
        await editor.Options.Choose.Execute(Option("FaceA.esp")).ToTask().ConfigureAwait(true);
        await Ui.Until(() => list.Selected!.Chosen == "FaceA.esp", "Lydia's face").ConfigureAwait(true);
        Faces().Chosen[lydia].Plugin.ShouldBe(FaceA);
        editor.Options.Rows.Select(r => r.IsChosen).ShouldBe([false, true, false]);

        await Tagged(Strings.LayerNotBuilt).ConfigureAwait(true);
        await project.Layers.Build.Execute(Found()!).ToTask().ConfigureAwait(true);
        await Tagged(null).ConfigureAwait(true);
        (await File.ReadAllTextAsync(game.Tree.Path("MO2/mods/Test/" + FaceGen(lydia))).ConfigureAwait(true)).ShouldBe("lydia");
        project.Problems.ShouldBeEmpty();
        (editor.EditsOfLayer, editor.Tab) = (true, NpcAppearanceEditorViewModel.EditsTab);
        await Ui.Until(() => editor.Edits.Rows.Count > 0, "the layer's Edits").ConfigureAwait(true);
        editor.Edits.Rows.Select(r => r.Summary.FormKey).Distinct().ShouldBe([lydia]);

        // FaceB gives only Lydia a face, and she has FaceA's
        answer = false;
        await editor.Options.ChooseForAll.Execute(Option("FaceB.esp")).ToTask().ConfigureAwait(true);
        asked.Single().Text.ShouldBe(Formats.Format(Formats.NpcChooseAllText, "FaceB", 1, 1));
        Faces().Chosen[lydia].Plugin.ShouldBe(FaceA);
        answer = true;
        await editor.Options.ChooseForAll.Execute(Option("FaceB.esp")).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Faces().Chosen[lydia].Plugin == FaceB, "FaceB for Lydia").ConfigureAwait(true);
        await Ui.Until(() => Found()!.IsStale, "the layer out of date").ConfigureAwait(true);

        list.Selected = list.Rows.Single(r => r.EditorId == "Faendal");
        answer = false;
        await editor.Options.ChooseForAll.Execute(Option("FaceA.esp")).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Faces().Chosen.ContainsKey(faendal), "FaceA for Faendal").ConfigureAwait(true);
        (Faces().Chosen[lydia].Plugin, Faces().Chosen[faendal].Plugin).ShouldBe((FaceB, FaceA));
        var before = Faces();
        answer = null;
        await editor.Options.ChooseForAll.Execute(Option("FaceA.esp")).ToTask().ConfigureAwait(true);
        (asked.Count, Faces()).ShouldBe((4, before));

        var faceA = editor.Mods.Rows.Single(r => r.Name == "FaceA");
        (faceA.Npcs, editor.Mods.Rows.Single(r => r.Name == "FaceB").Npcs).ShouldBe((2, 1));
        editor.Mods.Rows.ShouldNotContain(r => r.Name == "Fixes");
        faceA.KeepAsMaster = true;
        await Ui.Until(() => faceA.KeepAsMaster, "FaceA kept as a master").ConfigureAwait(true);
        faceA.Fields.Single(f => f.Name == "Height").IsTaken = false;
        await Ui.Until(() => !faceA.Fields.Single(f => f.Name == "Height").IsTaken, "FaceA's height left out").ConfigureAwait(true);
        Faces().SettingsOf("FaceA").ShouldBe(new FaceModSettings { KeepAsMaster = true, Removed = new HashSet<string>(StringComparer.Ordinal) { "Height" } });
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        (faceA.KeepAsMaster, faceA.Fields.Single(f => f.Name == "Height").IsTaken).ShouldBe((true, true));
    });

    [Fact]
    public Task TheListAndEveryTabBindWithoutErrors() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        using var game = new SkyrimMo2();
        Npcs(game);
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        await project.Layers.AddNpcAppearance.Execute().ToTask().ConfigureAwait(true);
        var list = project.Workspaces!.Current.List.ShouldBeOfType<NpcListViewModel>();
        var editor = project.Workspaces.Current.Editor.ShouldBeOfType<NpcAppearanceEditorViewModel>();
        await Ui.Until(() => list.Rows.Count > 0, "the NPCs read").ConfigureAwait(true);
        var window = new Window { Content = new DockPanel { Children = { new NpcListView { DataContext = list, Width = 400 }, new NpcAppearanceEditorView { DataContext = editor } } } };
        window.Show();

        list.Selected = list.Rows[^1];
        editor.Mods.Selected = editor.Mods.Rows[0];
        for (var tab = 2; tab >= 0; tab--)
        {
            editor.Tab = tab;
            await Ui.Until(() => window.IsVisible, "the tab").ConfigureAwait(true);
        }

        errors.Logged.ShouldBeEmpty();
        window.Close();
    });

    private static (FormKey Lydia, FormKey Faendal) Npcs(SkyrimMo2 game)
    {
        var race = game.Master.Races.AddNew("NordRace");
        Npc Person(string editorId)
        {
            var npc = game.Master.Npcs.AddNew(editorId);
            npc.Race.SetTo(race);
            npc.Height = 1f;
            return npc;
        }
        var (lydia, faendal, camilla) = (Person("Lydia"), Person("Faendal"), Person("Camilla"));
        var faceA = game.Mod("FaceA");
        faceA.Npcs.GetOrAddAsOverride(lydia).Height = 1.05f;
        faceA.Npcs.GetOrAddAsOverride(faendal).Height = 1.1f;
        game.Files("FaceA", FaceGen(lydia.FormKey), "lydia");
        game.Mod("FaceB").Npcs.GetOrAddAsOverride(lydia).Height = 0.95f;
        var fixes = game.Mod("Fixes");
        fixes.Npcs.GetOrAddAsOverride(camilla).HeadParts.Add(fixes.HeadParts.AddNew("CamillaEyes"));
        return (lydia.FormKey, faendal.FormKey);
    }

    private static string FaceGen(FormKey npc) => $"meshes/actors/character/facegendata/facegeom/Skyrim.esm/{npc.ID:X8}.nif";
}
