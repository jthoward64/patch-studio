// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.Core.Modlists.Discovery;
using PatchStudio.Core.Modlists.Storage;
using PatchStudio.Core.Patchers;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.NpcAppearance;
using PatchStudio.ViewModels.Projects.Filters;
using PatchStudio.Views;

namespace PatchStudio.Responsiveness.Tests;

/// <summary>
/// The panels added since the second performance pass on a real modlist: health checks on open and after edits, the Poor Fit filter across an
/// edit, Create Outfits, a scattered selection and the NPC Appearance list. Runs only when <c>PATCHSTUDIO_RESPONSIVENESS_NEWER</c> names the
/// modlist and <c>PATCHSTUDIO_RESPONSIVENESS</c> a folder for its report. Reads, never writes the modlist.
/// </summary>
public sealed class NewerPanelsResponsivenessTests
{
    private static readonly TimeSpan Quiet = TimeSpan.FromSeconds(1.5);

    [Fact]
    public Task NewerPanelsAreWorkedThrough() => Headless.Run(async () =>
    {
        var name = Environment.GetEnvironmentVariable("PATCHSTUDIO_RESPONSIVENESS_NEWER");
        var folder = Environment.GetEnvironmentVariable("PATCHSTUDIO_RESPONSIVENESS");
        Assert.SkipWhen(string.IsNullOrEmpty(name) || string.IsNullOrEmpty(folder), "PATCHSTUDIO_RESPONSIVENESS_NEWER and PATCHSTUDIO_RESPONSIVENESS name no modlist and report folder");
        var modlist = ModlistDiscovery.Find().Single(m => ModlistNames.Of(m) == name);
        Directory.CreateDirectory(folder!);
        using var steps = new Steps(TimeSpan.FromMilliseconds(50), TimeSpan.FromMinutes(10), TimeSpan.FromSeconds(1), heap: false);
        List<string> notes = [];
        string? failure = null;
        try
        {
            await WorkThrough(modlist, steps, notes).ConfigureAwait(true);
        }
        catch (Exception e)
        {
            failure = $"{steps.Current}: {e.Message}";
            throw;
        }
        finally
        {
            var report = steps.Report(ModlistNames.Of(modlist), failure);
            await File.WriteAllTextAsync(Path.Combine(folder!, ModlistNames.Of(modlist) + " newer.txt"), report + "\n" + string.Join("\n", notes), CancellationToken.None).ConfigureAwait(true);
        }
    });

    private static async Task WorkThrough(Core.Modlists.Modlist modlist, Steps steps, List<string> notes)
    {
        var config = Directory.CreateTempSubdirectory("patchstudio-newer-").FullName;
        try
        {
            await File.WriteAllTextAsync(
                Path.Combine(config, "settings.xml"),
                """<settings version="0" xmlns="urn:patchstudio:settings"><patchers /><meshShape enabled="true" /></settings>""",
                CancellationToken.None).ConfigureAwait(true);
            var modlists = Path.Combine(config, "modlists.xml");
            ModlistStore.Save(modlists, new StoredModlists([], [], ReadOnly: false));
            var data = new UserData(modlists, Path.Combine(config, "settings.xml"), Path.Combine(config, "gui.xml"), () => [modlist]);
            var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), data);
            var window = new MainWindow { ViewModel = main, Width = 1600, Height = 1000 };
            window.Show();
            await Ui.Until(() => window.IsLoaded, "the main window to load").ConfigureAwait(true);
            main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
            main.AskToSave.RegisterHandler(context => context.SetOutput(false));
            main.PickNewProjectFolder.RegisterHandler(context => context.SetOutput(Path.Combine(config, "project")));

            await steps.Run("open project", () => main.NewProject.Execute().Subscribe(), () => main.Project is { Session: not null, Records.Kinds.Count: > 0 }).ConfigureAwait(true);
            var project = main.Project!;
            var records = project.Records!;
            using var mods = project.BuiltMod.NewMod.RegisterHandler(context => context.SetOutput(false));
            // the offer's preselected layer, as its default button takes it
            using var layers = project.AskLayer.RegisterHandler(context => context.SetOutput(true));
            var (readings, lastReading) = (0, Stopwatch.StartNew());
            using var reading = project.Health.WhenAnyValue(h => h.Checks).Skip(1).Subscribe(_ => (readings, lastReading) = (readings + 1, Stopwatch.StartNew()));
            bool Settled() => !project.Busy!.Working && records.ListSettled && !records.Filters.Preparing && project.Session!.Settled().IsCompleted;
            bool HealthQuiet() => lastReading.Elapsed > Quiet;

            await steps.Run("health: first reading after open", () => { }, () => readings > 0 && project.Health.Checks.Count > 0).ConfigureAwait(true);
            await steps.Run("list armor", () => records.Kind ??= records.Kinds.Single(k => k.Name == "Armor"), () =>
                records is { Status: null, Rows.Count: > 0 } && window.GetVisualDescendants().OfType<DataGridRow>().Any()).ConfigureAwait(true);
            var traits = project.Traits!;
            var all = records.Rows.Count;
            var trait = project.Session!.Patchers.Traits.First(t => t.Patcher.Id == "vanilla").QualifiedName;
            var first = records.Rows[0].Record.FormKey;
            await steps.Run("health: wait for quiet", () => { }, () => Settled() && HealthQuiet()).ConfigureAwait(true);

            var before = readings;
            await steps.Run("health: one edit, until health is quiet (+1.5 s)", () => project.Act.Execute([new ApplyTrait(trait, [first])]).Subscribe(),
                () => Settled() && readings > before && HealthQuiet()).ConfigureAwait(true);
            notes.Add($"health readings after one edit: {readings - before}");
            before = readings;
            Task? burst = null;
            async Task Burst()
            {
                for (var i = 0; i < 5; i++)
                {
                    await project.Act.Execute([i % 2 == 0 ? new RemoveTrait(trait, [first]) : new ApplyTrait(trait, [first])]).ToTask().ConfigureAwait(true);
                }
            }
            await steps.Run("health: five edits back to back, until health is quiet (+1.5 s)", () => burst = Burst(),
                () => burst is { IsCompleted: true } && Settled() && readings > before && HealthQuiet()).ConfigureAwait(true);
            notes.Add($"health readings after five edits: {readings - before}");

            await steps.Run("open the Filters flyout", () => records.FiltersOpen = true, () => records.Filters.Flyout.Sections.Any(s => s.Kind == FilterKinds.Plugin && s.HasValues)).ConfigureAwait(true);
            var plugin = records.Filters.OffersOf(FilterKinds.Plugin).MaxBy(o => records.Filters.CountOf(o).Left)!;
            await steps.Run("include the biggest plugin", () => records.Filters.Set(plugin, FacetState.Include), () => Settled() && records.Rows.Count < all).ConfigureAwait(true);
            var listed = records.Rows.Count;
            notes.Add($"biggest plugin lists {listed} armors");
            var poorFits = records.Filters.OffersOf(FilterKinds.PoorFit);
            if (poorFits.Count == 0)
            {
                notes.Add("no Poor Fit offer: mesh shape not measured");
            }
            else
            {
                var poorFit = poorFits[0];
                await steps.Run($"Poor Fit chip on {listed} armors", () => records.Filters.Set(poorFit, FacetState.Include), () => Settled() && records.Status is null && records.Filters.Chips.Count == 2)
                    .ConfigureAwait(true);
                var fit = records.Rows.Count;
                notes.Add($"Poor Fit leaves {fit} of {listed}");
                var other = records.Rows.Count > 0 ? records.Rows[0].Record.FormKey : first;
                await steps.Run("an edit with the Poor Fit chip on", () => project.Act.Execute([new ApplyTrait(trait, [other])]).Subscribe(),
                    () => Settled() && records.Status is null && HealthQuiet()).ConfigureAwait(true);
                await steps.Run("its undo with the Poor Fit chip on", () => project.Undo.Execute().Subscribe(), () => Settled() && records.Status is null && HealthQuiet()).ConfigureAwait(true);
                await steps.Run("Poor Fit chip off", () => records.Filters.Set(poorFit, FacetState.Off), () => Settled() && records.Rows.Count == listed).ConfigureAwait(true);
            }

            var pieces = records.Rows.Take(400).ToList();
            var asked = false;
            using var outfits = project.AskCreateOutfits.RegisterHandler(context =>
            {
                asked = true;
                context.SetOutput(false);
            });
            await steps.Run($"Create Outfits on {pieces.Count} armors", () => project.CreateOutfits.Execute(pieces).Subscribe(), () => asked).ConfigureAwait(true);
            await steps.Run("clear every filter", () => records.Filters.ClearAll.Execute().Subscribe(), () => Settled() && records.Rows.Count == all).ConfigureAwait(true);

            var half = records.Rows.Where((_, i) => i % 2 == 0).ToList();
            await steps.Run($"select every other armor, {half.Count}", () =>
            {
                records.SelectedRows = half;
                records.Selected = half[0];
            }, () => traits.Summary == Formats.Format(Formats.TraitsSelection, half.Count)).ConfigureAwait(true);
            await steps.Run("select 1 again", () =>
            {
                records.SelectedRows = [records.Rows[1]];
                records.Selected = records.Rows[1];
            }, () => traits.Summary == Formats.Format(Formats.TraitsSelection, 1)).ConfigureAwait(true);

            await steps.Run("add an NPC Appearance layer", () => project.Layers.AddNpcAppearance.Execute().Subscribe(),
                () => project.Workspaces!.Current.List is NpcListViewModel { Rows.Count: > 0, Status: null }).ConfigureAwait(true);
            var npcs = (NpcListViewModel)project.Workspaces!.Current.List;
            var lastRows = Stopwatch.StartNew();
            using var changing = npcs.WhenAnyValue(l => l.Summary).Subscribe(_ => lastRows.Restart());
            bool NpcsQuiet() => lastRows.Elapsed > Quiet && HealthQuiet();
            var withFaces = npcs.Rows.Count;
            var facesChip = npcs.Filters.Chips.SingleOrDefault(c => c.Kind == NpcFilterKinds.Faces);
            if (facesChip is not null)
            {
                await steps.Run("NPCs: take off the faces chip", () => npcs.Filters.Remove(facesChip), () => npcs.Rows.Count > withFaces).ConfigureAwait(true);
            }
            var npcCount = npcs.Rows.Count;
            notes.Add($"NPC rows: {withFaces} with faces, {npcCount} in all");
            await steps.Run("NPCs: search", () => npcs.Search = "guard", () => npcs.Rows.Count < npcCount).ConfigureAwait(true);
            await steps.Run("NPCs: clear search", () => npcs.Search = "", () => npcs.Rows.Count == npcCount).ConfigureAwait(true);
            await steps.Run("NPCs: select one", () => npcs.Selected = npcs.Rows[npcs.Rows.Count / 2], () => NpcsQuiet()).ConfigureAwait(true);
            var actions = project.Session!.Actions.Count;
            Task? edit = null;
            bool Taken() => project.Session!.Actions.Count > actions;
            await steps.Run("NPCs shown: an armor edit, until quiet (+1.5 s)", () => edit = project.Act.Execute([new ApplyTrait(trait, [first])]).ToTask(),
                () => edit is { IsCompleted: true } && (!Taken() || (Settled() && NpcsQuiet()))).ConfigureAwait(true);
            if (!Taken())
            {
                notes.Add($"NPCs shown: the armor edit was not taken, active layer {project.Session!.Active?.Name ?? "none"}");
                return;
            }
            await steps.Run("NPCs shown: its undo, until quiet (+1.5 s)", () => project.Undo.Execute().Subscribe(), () => Settled() && NpcsQuiet()).ConfigureAwait(true);
        }
        finally
        {
            Directory.Delete(config, recursive: true);
        }
    }
}
