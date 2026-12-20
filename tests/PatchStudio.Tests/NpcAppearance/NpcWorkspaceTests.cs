// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.NpcAppearance;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Workspaces;
using PatchStudio.Views.NpcAppearance;
using Shouldly;

namespace PatchStudio.Tests.NpcAppearance;

/// <summary>The main window while an NPC Appearance layer is active: the modlist's NPCs, choosing among their faces or another NPC's, what building would
/// warn about, and building the layer.</summary>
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
        // Lydia's FaceGen mesh does not read; Faendal has none
        await Ui.Until(() => list.Rows.Single(r => r.EditorId == "Lydia").FaceGenMismatch, "Lydia's FaceGen flag").ConfigureAwait(true);
        list.Rows.Single(r => r.EditorId == "Lydia").Flags.ShouldContain(NpcFlag.FaceGen);
        list.Rows.Where(r => r.FaceGenMismatch).Select(r => r.EditorId).ShouldBe(["Lydia"]);
        await project.CarryOut.Execute(new Contract.Health.OpenNpcAppearance(Found()!.Id, [lydia])).ToTask().ConfigureAwait(true);
        list.Filters.Chips.ShouldContain(c => c.Values.Contains(NpcFilterKinds.FaceGen));
        (list.Rows.Select(r => r.EditorId).Single(), list.Selected?.EditorId).ShouldBe(("Lydia", "Lydia"));
        list.Filters.Remove(list.Filters.Chips.Single(c => c.Values.Contains(NpcFilterKinds.FaceGen)));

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
    public Task AnotherNpcsFaceIsPickedWithItsRaceAskedThenListedWarnedAboutAndBuilt() => Headless.Run(async () =>
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "nothing mounts the data folder yet");
        using var game = new SkyrimMo2();
        var (_, faendal) = Npcs(game);
        var preset = game.Master.Npcs.AddNew("Preset");
        preset.Race.SetTo(game.Master.Races.AddNew("ImperialRace"));
        using var project = ProjectSetup.Open(game.Write());
        using var making = project.BuiltMod.NewMod.RegisterHandler(context => context.SetOutput(true));
        List<NpcDonorRow> offered = [];
        using var picking = project.AskFaceFrom.RegisterHandler(context =>
        {
            offered.AddRange(context.Input.Rows);
            context.Input.Narrow("faendal facea");
            context.SetOutput(context.Input.Rows.Single().Face);
        });
        List<Confirmation> asked = [];
        using var asking = project.AskChooseFaces.RegisterHandler(context =>
        {
            asked.Add(context.Input);
            context.SetOutput(true);
        });
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        await project.Layers.AddNpcAppearance.Execute().ToTask().ConfigureAwait(true);
        var list = project.Workspaces!.Current.List.ShouldBeOfType<NpcListViewModel>();
        var editor = project.Workspaces.Current.Editor.ShouldBeOfType<NpcAppearanceEditorViewModel>();
        await Ui.Until(() => list.Rows.Count > 0, "the NPCs read").ConfigureAwait(true);
        NpcFaceChoices Faces() => project.Session!.Project.Layers.Single(l => l.Faces is not null).Faces!;
        LayerRow Found() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().Single(r => r.IsNpcAppearance);

        list.Rows.ShouldNotContain(r => r.EditorId == "Preset");
        var facesChip = list.Filters.Chips.Single(c => c.Kind == NpcFilterKinds.Faces);
        var hasFaces = facesChip.Values[0];
        list.Filters.Remove(facesChip);
        list.Selected = list.Rows.Single(r => r.EditorId == "Preset");
        await editor.Options.ChooseFromAnother.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => Faces().Chosen.ContainsKey(preset.FormKey), "the Preset's face").ConfigureAwait(true);

        offered.ShouldNotContain(r => r.Face.Npc == preset.FormKey);
        offered.Where(r => r.EditorId == "Faendal").Select(r => r.Plugin).ShouldBe(["Skyrim.esm", "FaceA.esp"], ignoreOrder: true);
        var question = asked.Single();
        (question.Title, question.Confirm).ShouldBe((Formats.Format(Formats.NpcFaceFromRaceTitle, "Faendal"), Strings.NpcFaceFromTakeRace));
        question.Other.ShouldNotBeNull().ShouldContain("ImperialRace");
        Faces().Chosen[preset.FormKey].ShouldBe(new NpcFaceChoice(FaceA) { Donor = faendal, TakesRace = true });

        list.Filters.Add(hasFaces);
        var row = list.Rows.Single(r => r.EditorId == "Preset");
        row.Chosen.ShouldBe(Formats.Format(Formats.NpcChosenFrom, "Faendal", "FaceA.esp"));
        list.Selected = row;
        var borrowed = editor.Options.Rows[0];
        (borrowed.Plugins, borrowed.IsChosen).ShouldBe((Formats.Format(Formats.NpcChosenFrom, "Faendal", "FaceA.esp"), true));
        borrowed.Notes.ShouldContain("NordRace");
        editor.Options.Rows.Skip(1).ShouldAllBe(r => !r.IsChosen);

        // FaceA ships no FaceGen for Faendal
        await Ui.Until(() => row.HasWarnings, "the Preset's warning").ConfigureAwait(true);
        row.Warnings.Single().ShouldContain("Preset");
        row.Flags.ShouldContain(NpcFlag.Warning);
        list.Rows.ShouldNotContain(r => r.HasWarnings && r != row);

        var faceA = editor.Mods.Rows.Single(r => r.Name == "FaceA");
        (faceA.Npcs, faceA.HasWarnings).ShouldBe((3, false));
        faceA.Fields.Single(f => f.Name == "HeadParts").IsTaken = false;
        await Ui.Until(() => faceA.Warnings.SequenceEqual([Strings.NpcHeadPartsLeftOut]), "FaceA's head parts warning").ConfigureAwait(true);

        await project.Layers.Build.Execute(Found()).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Found().Build is { Tag: null }, "the layer built", () => $"{Found().Build}").ConfigureAwait(true);
        (editor.EditsOfLayer, editor.Tab) = (true, NpcAppearanceEditorViewModel.EditsTab);
        await Ui.Until(() => editor.Edits.Rows.Any(r => r.Summary.FormKey == preset.FormKey), "the Preset's Edits").ConfigureAwait(true);
    });

    [Fact]
    public Task AnNpcFocusesItsWinningHeadAndAPickedFaceItsOwnFromItsModUntilAnotherNpcIs() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var (lydia, _) = Npcs(game);
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        await project.Layers.AddNpcAppearance.Execute().ToTask().ConfigureAwait(true);
        var workspace = project.Workspaces!.Current;
        var list = workspace.List.ShouldBeOfType<NpcListViewModel>();
        var editor = workspace.Editor.ShouldBeOfType<NpcAppearanceEditorViewModel>();
        await Ui.Until(() => list.Rows.Count > 0, "the NPCs read").ConfigureAwait(true);
        List<ISubject> focuses = [];
        using var following = workspace.Focuses.Subscribe(focuses.Add);
        static bool IsLydias(ModelFile head, FormKey npc) => head.Part == ModelPart.Head && head.Path.EndsWith($"{npc.ID:X8}.nif", StringComparison.OrdinalIgnoreCase);

        list.Selected = list.Rows.Single(r => r.EditorId == "Lydia");
        var winner = workspace.Focused.ShouldBeOfType<RecordSubject>();
        var winning = (await winner.MeshesAsync().ConfigureAwait(true)).ShouldHaveSingleItem();
        (IsLydias(winning, lydia), winning.Mod).ShouldBe((true, null));

        editor.Options.Selected = editor.Options.Rows.Single(r => r.Plugins == "FaceA.esp");
        var picked = workspace.Focused.ShouldBeOfType<NpcOptionSubject>();
        focuses[^1].Key.ShouldBe(picked.Key);
        var head = (await picked.MeshesAsync().ConfigureAwait(true)).ShouldHaveSingleItem();
        (IsLydias(head, lydia), head.Mod).ShouldBe((true, "FaceA"));

        await editor.Options.Choose.Execute(editor.Options.Picked).ToTask().ConfigureAwait(true);
        await Ui.Until(() => list.Selected!.Chosen == "FaceA.esp", "Lydia's face").ConfigureAwait(true);
        workspace.Focused.ShouldNotBeNull().Key.ShouldBe(picked.Key);

        list.Selected = list.Rows.Single(r => r.EditorId == "Faendal");
        workspace.Focused.ShouldBeOfType<RecordSubject>();
        focuses[^1].ShouldBeOfType<RecordSubject>();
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

        var picked = 0;
        using var picking = project.AskFaceFrom.RegisterHandler(context =>
        {
            var picker = new NpcDonorWindow(context.Input);
            picker.Show();
            context.Input.Selected = context.Input.Rows[0];
            picked = context.Input.Rows.Count;
            picker.Close();
            context.SetOutput(null);
        });
        await editor.Options.ChooseFromAnother.Execute().ToTask().ConfigureAwait(true);
        picked.ShouldBeGreaterThan(0);

        errors.Logged.ShouldBeEmpty();
        window.Close();
    });

    internal static (FormKey Lydia, FormKey Faendal) Npcs(SkyrimMo2 game)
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
