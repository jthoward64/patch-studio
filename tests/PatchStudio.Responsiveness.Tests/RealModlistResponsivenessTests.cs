// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Reactive;
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Discovery;
using PatchStudio.Core.Modlists.Storage;
using PatchStudio.Core.Patchers;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.Export;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Projects.Filters;
using PatchStudio.Views;
using PatchStudio.Views.Export;

namespace PatchStudio.Responsiveness.Tests;

/// <summary>
/// A modlist found on this computer opened in the app's main window and worked through as a user would, timing how
/// long each step takes to show its result and every time the UI thread stops answering for longer than
/// <see cref="Threshold"/>. Runs only when <c>PATCHSTUDIO_RESPONSIVENESS_MODLIST</c> names the modlist and
/// <c>PATCHSTUDIO_RESPONSIVENESS</c> a folder for its report; <c>PATCHSTUDIO_RESPONSIVENESS_PROJECT</c> names a project
/// file to open, a copy of it, instead of a new project; <c>PATCHSTUDIO_RESPONSIVENESS_ALLTYPES</c> set to 0 leaves out listing all types;
/// <c>PATCHSTUDIO_RESPONSIVENESS_HEAP</c> set to 1 reads the live heap after each step, collecting fully, so its times are not comparable, and
/// with it <c>PATCHSTUDIO_RESPONSIVENESS_GCDUMPS</c> names steps after which <c>PATCHSTUDIO_GCDUMP_TOOL</c> (dotnet-gcdump) writes a gcdump;
/// <c>PATCHSTUDIO_RESPONSIVENESS_SPLIT</c> set to 1 ends the run after selecting one record again with what the heap gives back as parts of the
/// project are let go, in <c>heap-split.txt</c>;
/// <c>PATCHSTUDIO_RESPONSIVENESS_MESH_SHAPE</c> set to 1 measures armor mesh shape, as the
/// setting does. Reads, never writes the modlist or the project.
/// </summary>
public sealed class RealModlistResponsivenessTests
{
    private static readonly TimeSpan Threshold = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan Settle = TimeSpan.FromSeconds(1);

    // a Trait ticked or unticked on one record, until the project is changed and the window takes input again
    private static readonly TimeSpan Toggle = TimeSpan.FromMilliseconds(100);
    private const int ToggleTries = 3;

    private const int RecipeRows = 500;

    [Fact]
    public Task AModlistIsWorkedThroughWithTheUiThreadWatched() => Headless.Run(async () =>
    {
        var name = Environment.GetEnvironmentVariable("PATCHSTUDIO_RESPONSIVENESS_MODLIST");
        var folder = Environment.GetEnvironmentVariable("PATCHSTUDIO_RESPONSIVENESS");
        Assert.SkipWhen(string.IsNullOrEmpty(name) || string.IsNullOrEmpty(folder), "PATCHSTUDIO_RESPONSIVENESS_MODLIST and PATCHSTUDIO_RESPONSIVENESS name no modlist and report folder");
        var modlist = ModlistDiscovery.Find().Single(m => ModlistNames.Of(m) == name);
        var project = Environment.GetEnvironmentVariable("PATCHSTUDIO_RESPONSIVENESS_PROJECT") is { Length: > 0 } file ? file : null;
        Directory.CreateDirectory(folder!);

        using var steps = new Steps(Threshold, Patience, Settle, Environment.GetEnvironmentVariable("PATCHSTUDIO_RESPONSIVENESS_HEAP") == "1");
        string? failure = null;
        try
        {
            await WorkThrough(modlist, project, steps).ConfigureAwait(true);
            if (steps.Missed.Count > 0)
            {
                throw new TimeoutException(string.Join("; ", steps.Missed));
            }
        }
        catch (Exception e)
        {
            failure = $"{steps.Current}: {e.Message}";
            throw;
        }
        finally
        {
            var report = steps.Report(ModlistNames.Of(modlist), failure);
            await File.WriteAllTextAsync(Path.Combine(folder!, ModlistNames.Of(modlist) + ".txt"), report, CancellationToken.None).ConfigureAwait(true);
            TestContext.Current.SendDiagnosticMessage(report);
        }
    });

    [Fact]
    public Task AllTypesIsListedAndItsFiltersOpen() => Headless.Run(async () =>
    {
        var name = Environment.GetEnvironmentVariable("PATCHSTUDIO_ALLTYPES_MODLIST");
        Assert.SkipWhen(string.IsNullOrEmpty(name), "PATCHSTUDIO_ALLTYPES_MODLIST names no modlist");
        var modlist = ModlistDiscovery.Find().Single(m => ModlistNames.Of(m) == name);
        var config = Directory.CreateTempSubdirectory("patchstudio-alltypes-").FullName;
        try
        {
            var modlists = Path.Combine(config, "modlists.xml");
            ModlistStore.Save(modlists, new StoredModlists([], [], ReadOnly: false));
            var main = new MainWindowViewModel(
                PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), new UserData(modlists, Path.Combine(config, "settings.xml"), Path.Combine(config, "gui.xml"), () => [modlist]));
            var window = new MainWindow { ViewModel = main, Width = 1600, Height = 1000 };
            window.Show();
            await Ui.Until(() => window.IsLoaded, "the main window to load").ConfigureAwait(true);
            main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
            main.PickNewProjectFolder.RegisterHandler(context => context.SetOutput(Path.Combine(config, "project")));
            main.AskToSave.RegisterHandler(context => context.SetOutput(false));
            var clock = System.Diagnostics.Stopwatch.StartNew();
            main.NewProject.Execute().Subscribe();
            await Until(() => main.Project is { Session: not null, Records.Kinds.Count: > 0 }, "open project").ConfigureAwait(true);
            var records = main.Project!.Records!;
            await Until(() => records is { Status: null, Rows.Count: > 0 } && records.ListSettled, "list armor", () => records.Kind ??= records.Kinds.Single(k => k.Name == "Armor")).ConfigureAwait(true);
            var every = records.Kinds.Single(k => k.IsAll);
            await Until(() => records is { Status: null, Rows.Count: > 100000 } && records.Kind == every, "list all types", () => records.Kind = every).ConfigureAwait(true);
            var session = main.Project.Session!;
            var catalog = session.Catalog(every);
            var facets = FilterFacets.For(new ProjectQueries(() => Task.FromResult(session)).Filters(meshShape: false), SlotNames.For(session.Modlist.Release), Core.Records.BipedSlotGroups.For(session.Modlist.Release));
            var scope = new FilterScope(catalog, 1, 1, true, [.. records.Rows]);
            foreach (var kind in FilterKinds.All.Where(k => facets.TryGetValue(k, out var f) && !f.Costly && k.AppliesTo(catalog)))
            {
                Task<Facet>? reading = null;
                await Until(() => reading!.IsCompleted, $"  read {kind.Id}", () => reading = facets[kind].Read(scope)).ConfigureAwait(true);
            }
            await Until(() => records.Filters.Reads is { Listed.Kind.IsAll: true } reads && reads.Kinds.ContainsKey(FilterKinds.Named), "open filters", () => records.FiltersOpen = true)
                .ConfigureAwait(true);
            await Until(() => records.ListSettled, "list settled").ConfigureAwait(true);
            HashSet<string>? taken = [];
            foreach (var types in session.Patchers.Traits.Select(t => t.Trait.RecordTypes).Concat(session.Patchers.RuntimeLayers.Select(l => l.Info.Types)))
            {
                if (types is null)
                {
                    taken = null;
                    break;
                }
                taken.UnionWith(types);
            }
            var full = taken is null ? "any type" : string.Join(", ", catalog.Records.GroupBy(catalog.KindOf).Where(g => taken.Contains(g.Key.Name)).OrderByDescending(g => g.Count()).Select(g => $"{g.Key.Name} {g.Count()}"));
            Console.WriteLine($"full path: {full}");
            TestContext.Current.SendDiagnosticMessage($"full path: {full}");
            await Until(() => records.Filters.Reads.Kinds.ContainsKey(FilterKinds.Keyword), "open keywords", () =>
            {
                records.Filters.Flyout.Selected = records.Filters.Flyout.Entries.FirstOrDefault(e => e.Kinds.Contains(FilterKinds.Keyword));
            }).ConfigureAwait(true);
            window.Close();
            main.Project.Dispose();

            async Task Until(Func<bool> done, string what, Action? act = null)
            {
                var step = System.Diagnostics.Stopwatch.StartNew();
                act?.Invoke();
                while (!done() && step.Elapsed < TimeSpan.FromMinutes(3))
                {
                    await Task.Delay(50, CancellationToken.None).ConfigureAwait(true);
                }
                var line = $"{what}: {step.ElapsedMilliseconds} ms{(done() ? "" : " (gave up)")}, {clock.ElapsedMilliseconds} ms in";
                Console.WriteLine(line);
                TestContext.Current.SendDiagnosticMessage(line);
            }
        }
        finally
        {
            Directory.Delete(config, recursive: true);
        }
    });

    private static async Task WorkThrough(Modlist modlist, string? projectFile, Steps steps)
    {
        var config = Directory.CreateTempSubdirectory("patchstudio-responsiveness-").FullName;
        try
        {
            string? copy = null;
            if (projectFile is not null)
            {
                copy = Path.Combine(config, Path.GetFileName(projectFile));
                File.Copy(projectFile, copy);
            }
            if (Environment.GetEnvironmentVariable("PATCHSTUDIO_RESPONSIVENESS_MESH_SHAPE") == "1")
            {
                await File.WriteAllTextAsync(
                    Path.Combine(config, "settings.xml"),
                    """<settings version="0" xmlns="urn:patchstudio:settings"><patchers /><meshShape enabled="true" /></settings>""",
                    CancellationToken.None).ConfigureAwait(true);
            }
            var modlists = Path.Combine(config, "modlists.xml");
            ModlistStore.Save(modlists, new StoredModlists([], [], ReadOnly: false));
            var data = new UserData(modlists, Path.Combine(config, "settings.xml"), Path.Combine(config, "gui.xml"), () => [modlist]);
            var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), data);
            var window = new MainWindow { ViewModel = main, Width = 1600, Height = 1000 };
            window.Show();
            await Ui.Until(() => window.IsLoaded, "the main window to load").ConfigureAwait(true);
            // registered after the window's own, which it registers once loaded, so these answer instead of its dialogs
            main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
            main.AskToSave.RegisterHandler(context => context.SetOutput(false));
            main.PickNewProjectFolder.RegisterHandler(context => context.SetOutput(Path.Combine(config, "project")));
            main.PickProjectToOpen.RegisterHandler(context => context.SetOutput(copy));
            ExportViewModel? export = null;
            var closeExport = new TaskCompletionSource();
            var shown = new TaskCompletionSource<ExportViewModel>();
            main.ShowExport.RegisterHandler(async context =>
            {
                var dialog = new ExportWindow { ViewModel = context.Input };
                export = context.Input;
                dialog.Show(window);
                shown.TrySetResult(context.Input);
                await closeExport.Task.ConfigureAwait(true);
                dialog.Close();
                context.SetOutput(Unit.Default);
            });

            string? thrown = null;
            using var failing = main.OpenProject.ThrownExceptions.Merge(main.NewProject.ThrownExceptions).Subscribe(e => thrown = e.ToString());
            await steps.Run("open project", () => (copy is null ? main.NewProject : main.OpenProject).Execute().Subscribe(), () =>
                main.Project is { Session: not null, Records.Kinds.Count: > 0 },
                () => thrown ?? (main.Project is not { } opened ? "no project" : $"error {opened.Error}, session {opened.Session is not null}")).ConfigureAwait(true);
            var project = main.Project!;
            var records = project.Records!;
            // a project opened from a file lists no type until one is picked
            await steps.Run("list armor", () => records.Kind ??= records.Kinds.Single(k => k.Name == "Armor"), () =>
                records is { Status: null, Rows.Count: > 0 } && window.GetVisualDescendants().OfType<DataGridRow>().Any()).ConfigureAwait(true);
            var traits = project.Traits!;
            var armor = records.Kind!;
            var all = records.Rows.Count;

            foreach (var count in new[] { 1, 2, 3, 100 })
            {
                await steps.Run($"select {count}", () => Select(records, records.Rows.Take(count)), () => Shows(traits.Summary, count)).ConfigureAwait(true);
            }
            await steps.Run($"select all {all}", () => Select(records, records.Rows), () => Shows(traits.Summary, all)).ConfigureAwait(true);
            await steps.Run("select 1 again", () => Select(records, records.Rows.Skip(all / 2).Take(1)), () => Shows(traits.Summary, 1)).ConfigureAwait(true);
            if (Environment.GetEnvironmentVariable("PATCHSTUDIO_RESPONSIVENESS_SPLIT") == "1")
            {
                await File.WriteAllTextAsync(Path.Combine(Environment.GetEnvironmentVariable("PATCHSTUDIO_RESPONSIVENESS")!, "heap-split.txt"), HeapSplit.Of(project), CancellationToken.None)
                    .ConfigureAwait(true);
                return;
            }

            var biggest = records.Rows.GroupBy(r => r.Record.Origin).MaxBy(g => g.Count())!.Key;
            var session = project.Session!;
            var catalog = session.Catalog(armor);
            Task<Core.Patching.RecordFacts>? facts = null;
            await steps.Run("read every record's keywords, Traits and frameworks", () => facts = Task.Run(() => session.FactsOn(armor, catalog.Records)), () => facts!.IsCompleted)
                .ConfigureAwait(true);
            var facets = FilterFacets.For(new ProjectQueries(() => Task.FromResult(session)).Filters(meshShape: false), SlotNames.For(session.Modlist.Release), Core.Records.BipedSlotGroups.For(session.Modlist.Release));
            var scope = new FilterScope(catalog, 1, 1, true, [.. records.Rows]);
            Task<Facet[]>? read = null;
            await steps.Run("read every filter's facets", () => read = Task.WhenAll(facets.Where(f => f.Key.AppliesTo(catalog)).Select(f => f.Value.Read(scope))), () => read!.IsCompleted)
                .ConfigureAwait(true);
            var kinds = facets.Keys.Where(k => k.AppliesTo(catalog)).ToList();
            Task<IReadOnlyDictionary<(FilterKind Kind, object Key), FacetCount>>? counting = null;
            await steps.Run("count every filter value", () => counting = Task.Run(() => FacetCounts.Of(scope.Rows, kinds.Zip(read!.Result).ToDictionary(p => p.First, p => p.Second), [])),
                () => counting!.IsCompleted).ConfigureAwait(true);
            await steps.Run("show the Filters flyout's sections", () => records.FiltersOpen = true, () => records.Filters.Flyout.Sections.Any(s => s.Kind == FilterKinds.Plugin && s.HasValues))
                .ConfigureAwait(true);
            await steps.Run("open the Filters flyout's keywords", () => OpenKeywords(records), () => KeywordsRead(records)).ConfigureAwait(true);
            var plugin = records.Filters.OffersOf(FilterKinds.Plugin).Single(p => Equals(p.Key, biggest));
            var keyword = records.Filters.OffersOf(FilterKinds.Keyword).MaxBy(o => records.Filters.CountOf(o).Left)!;
            await steps.Run("include one plugin from Filters", () => records.Filters.Set(plugin, FacetState.Include), () => records.Rows.Count < all).ConfigureAwait(true);
            await steps.Run("exclude the most held keyword from Filters", () => records.Filters.Set(keyword, FacetState.Exclude), () => records.Filters.Chips.Count == 2 && records.Rows.Count < all)
                .ConfigureAwait(true);
            await steps.Run("clear every filter", () => records.Filters.ClearAll.Execute().Subscribe(), () => records.Rows.Count == all).ConfigureAwait(true);
            records.FiltersOpen = false;
            if (Environment.GetEnvironmentVariable("PATCHSTUDIO_RESPONSIVENESS_ALLTYPES") != "0")
            {
                await AllTypesFilters(records, steps).ConfigureAwait(true);
            }
            await steps.Run("armor again", () => records.Kind = armor, () => records is { Status: null } && records.Rows.Count == all).ConfigureAwait(true);
            await steps.Run("search", () => records.Search = "iron", () => records.Rows.Count < all).ConfigureAwait(true);
            // as typed, so filters are suggested, those costly to read too
            records.Suggestions.Focused = true;
            await steps.Run("suggest filters for a search", () => records.Search = "iro", () => records.Suggestions.IsOpen && !records.Suggestions.Rows.OfType<SuggestedNote>().Any()).ConfigureAwait(true);
            await steps.Run("  and for another letter", () => records.Search = "iron", () => records.Suggestions.IsOpen).ConfigureAwait(true);
            records.Suggestions.Focused = false;
            await steps.Run("clear search", () => records.Search = "", () => records.Rows.Count == all).ConfigureAwait(true);
            await steps.Run("stack same meshes", () => records.StackSameMeshes = true, () => records.Rows.Count < all).ConfigureAwait(true);
            await steps.Run("unstack", () => records.StackSameMeshes = false, () => records.Rows.Count == all).ConfigureAwait(true);

            var trait = project.Session!.Patchers.Traits.First(t => t.Patcher.Id == "vanilla").QualifiedName;
            var hundred = records.Rows.Take(100).Select(r => r.Record.FormKey).ToList();
            await steps.Run("apply a Trait to 100", () => project.Act.Execute([new ApplyTrait(trait, hundred)]).Subscribe(), () => project.IsDirty && records.ListSettled).ConfigureAwait(true);
            await steps.Run("export plan shown", () => main.Export.Execute().Subscribe(), () => export is { Plan.Lines.Count: > 0 }, () => export is null ? "no export dialog" : "no plan yet").ConfigureAwait(true);
            closeExport.SetResult();
            await steps.Run("undo", () => project.Undo.Execute().Subscribe(), () => !project.IsDirty && records.ListSettled).ConfigureAwait(true);

            var untouched = records.Rows.First(r => !r.Edited);
            await steps.Run("select an unchanged armor", () => Select(records, [untouched]), () => Shows(traits.Summary, 1)).ConfigureAwait(true);
            await steps.Gated(
                "apply a Trait to 1", () => project.Act.Execute([new ApplyTrait(trait, [untouched.Record.FormKey])]).Subscribe(),
                () => untouched.Edited && !project.Busy!.Working && records.ListSettled,
                () => steps.Run("undo to try again", () => project.Undo.Execute().Subscribe(), () => !untouched.Edited && !project.Busy!.Working && records.ListSettled),
                Toggle, ToggleTries).ConfigureAwait(true);
            await steps.Gated(
                "take the Trait off 1", () => project.Act.Execute([new RemoveTrait(trait, [untouched.Record.FormKey])]).Subscribe(),
                () => !untouched.Edited && !project.Busy!.Working && records.ListSettled,
                () => steps.Run("undo to try again", () => project.Undo.Execute().Subscribe(), () => untouched.Edited && !project.Busy!.Working && records.ListSettled),
                Toggle, ToggleTries).ConfigureAwait(true);

            await KidEdits(project, records, steps).ConfigureAwait(true);
            await ProjectSteps.FrameworkEdits(project, records, steps).ConfigureAwait(true);
            await Recipes(project, records, steps).ConfigureAwait(true);
            await ProjectSteps.EveryRecord(project, records, steps, trait).ConfigureAwait(true);
            await ProjectSteps.LayerPanel(project, records, steps).ConfigureAwait(true);
            await ProjectSteps.Save(main, project, records, steps, trait).ConfigureAwait(true);
            await ProjectSteps.Preview(project, records, steps, trait, async () =>
            {
                (closeExport, shown) = (new TaskCompletionSource(), new TaskCompletionSource<ExportViewModel>());
                main.Export.Execute().Subscribe();
                return await shown.Task.ConfigureAwait(true);
            }).ConfigureAwait(true);
            closeExport.SetResult();

            var weapon = records.Kinds.Single(k => k.Name == "Weapon");
            await steps.Run("switch to weapons", () => records.Kind = weapon, () => records is { Status: null, Rows.Count: > 0 } && records.Rows[0].Record.FormKey != hundred[0]).ConfigureAwait(true);
            await steps.Run("back to armor", () => records.Kind = armor, () => records is { Status: null } && records.Rows.Count == all).ConfigureAwait(true);

            window.Close();
            project.Dispose();
        }
        finally
        {
            Directory.Delete(config, recursive: true);
        }
    }

    // Filters clicked as the user does under All types: right after the list shows, then once the list has settled, each noted for a trace to bracket
    private static async Task AllTypesFilters(RecordListViewModel records, Steps steps)
    {
        var log = Path.Combine(Environment.GetEnvironmentVariable("PATCHSTUDIO_RESPONSIVENESS")!, "alltypes.txt");
        Task Note(string text) =>
            File.AppendAllTextAsync(log, $"{DateTime.Now:HH:mm:ss.fff} {text}{Environment.NewLine}", CancellationToken.None);
        var every = records.Kinds.Single(k => k.IsAll);
        var (clock, disk) = (System.Diagnostics.Stopwatch.StartNew(), DiskRead());
        await steps.Run("list all types", () => records.Kind = every, () => records is { Status: null, Rows.Count: > 0 } && records.Kind == every).ConfigureAwait(true);
        await Note($"listed all types: {records.Rows.Count} rows, {clock.ElapsedMilliseconds} ms, {(DiskRead() - disk) >> 20} MB from disk").ConfigureAwait(true);
        await ClickFilters(records, steps, Note, "right after listing").ConfigureAwait(true);
        (clock, disk) = (System.Diagnostics.Stopwatch.StartNew(), DiskRead());
        while (!records.ListSettled && clock.Elapsed < TimeSpan.FromMinutes(20))
        {
            await Task.Delay(1000, CancellationToken.None).ConfigureAwait(true);
        }
        await Note($"list settled: {records.ListSettled}, after {clock.ElapsedMilliseconds} ms, {(DiskRead() - disk) >> 20} MB from disk").ConfigureAwait(true);
        if (records.ListSettled)
        {
            await ClickFilters(records, steps, Note, "once settled").ConfigureAwait(true);
        }
    }

    // the Filters button opened until the kinds cheap to read are counted, then its keywords opened until they and the Traits are read, then closed
    private static async Task ClickFilters(RecordListViewModel records, Steps steps, Func<string, Task> note, string when)
    {
        await note($"filters clicked: {when}").ConfigureAwait(true);
        var (clock, disk) = (System.Diagnostics.Stopwatch.StartNew(), DiskRead());
        await steps.Run(
            $"all types: Filters clicked {when}", () => records.FiltersOpen = true,
            () => records.Filters.Reads is { Listed.Kind.IsAll: true } reads && reads.Kinds.ContainsKey(FilterKinds.Named)).ConfigureAwait(true);
        await note($"filters ready: {when}, {clock.ElapsedMilliseconds} ms, {(DiskRead() - disk) >> 20} MB from disk, sections {string.Join(",", records.Filters.Flyout.Sections.Select(s => s.Kind.Id).Distinct())}")
            .ConfigureAwait(true);
        await note($"keywords opened: {when}").ConfigureAwait(true);
        (clock, disk) = (System.Diagnostics.Stopwatch.StartNew(), DiskRead());
        await steps.Run($"all types: keywords opened {when}", () => OpenKeywords(records), () => KeywordsRead(records)).ConfigureAwait(true);
        await note($"keywords ready: {when}, {clock.ElapsedMilliseconds} ms, {(DiskRead() - disk) >> 20} MB from disk").ConfigureAwait(true);
        records.FiltersOpen = false;
    }

    private static void OpenKeywords(RecordListViewModel records) =>
        records.Filters.Flyout.Selected = records.Filters.Flyout.Entries.FirstOrDefault(e => e.Kinds.Contains(FilterKinds.Keyword));

    private static bool KeywordsRead(RecordListViewModel records) =>
        records.Filters.Reads.Kinds.ContainsKey(FilterKinds.Keyword) && records.Filters.Reads.Kinds.ContainsKey(FilterKinds.Trait);

    // bytes this process has had read from disk, mapped files included
    private static long DiskRead() => long.Parse(File.ReadLines("/proc/self/io").Single(l => l.StartsWith("read_bytes:", StringComparison.Ordinal))[11..].Trim(), CultureInfo.InvariantCulture);

    // two edits in a KID layer with nothing listed between, then what every armor's frameworks do read as the Filters or an export reads it,
    // each undone after
    private static async Task KidEdits(ProjectViewModel project, RecordListViewModel records, Steps steps)
    {
        var session = project.Session!;
        var armor = records.Kind!;
        List<RecordRowViewModel> picked = [.. records.Rows.Where(r => !r.Edited).Take(2)];
        var contexts = session.Contexts(armor, [.. picked.Select(r => r.Record)]);
        // a Trait KID can write: one adding only keywords to both
        var trait = session.Patchers.Traits.FirstOrDefault(t =>
        {
            try
            {
                return contexts.All(c => t.Trait.AppliesTo(c) && !t.Trait.IsPresent(c) && t.Trait.Expand(c).ToList() is [_, ..] edits
                    && edits.All(e => e.Change is Contract.Edits.AddKeyword));
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                return false;
            }
        });
        if (trait is null || picked.Count < 2 || session.Writers.All(w => w.Info.Id != "kid"))
        {
            return;
        }
        var (undos, layers) = (session.Actions.Count, session.Project.Layers.Count);
        bool Settled() => !project.Busy!.Working && records.ListSettled && session.Settled().IsCompleted;
        Task? adding = null;
        await steps.Run("add a KID layer", () => adding = project.Layers.Add.Execute(new LayerTarget("kid", "kid")).ToTask(),
            () => adding is { IsCompleted: true } && Settled()).ConfigureAwait(true);
        foreach (var (row, step) in picked.Zip(["apply a Trait to 1 in a KID layer", "apply it to another in the KID layer"]))
        {
            await steps.Run(step, () => project.Act.Execute([new ApplyTrait(trait.QualifiedName, [row.Record.FormKey])]).Subscribe(), () => row.Edited && Settled())
                .ConfigureAwait(true);
        }
        Task<RecordFacts>? facts = null;
        await steps.Run("read every armor's frameworks after two KID edits", () => facts = Task.Run(() => session.FactsOn(armor, session.Catalog(armor).Records)),
            () => facts!.IsCompleted).ConfigureAwait(true);
        await steps.Run("  and again, nothing changed", () => facts = Task.Run(() => session.FactsOn(armor, session.Catalog(armor).Records)), () => facts!.IsCompleted)
            .ConfigureAwait(true);
        // the layer added is undone too
        while (session.Actions.Count > undos || session.Project.Layers.Count > layers)
        {
            var left = (session.Actions.Count, session.Project.Layers.Count);
            await steps.Run("  undo them", () => project.Undo.Execute().Subscribe(), () => (session.Actions.Count, session.Project.Layers.Count) != left && Settled())
                .ConfigureAwait(true);
        }
    }

    // Apply Suggestions, then each run type with its defaults, on armors spread over the list, each undone after
    private static async Task Recipes(ProjectViewModel project, RecordListViewModel records, Steps steps)
    {
        var type = RecipeRunType.SuggestionsId;
        using var asking = project.AskRunRecipes.RegisterHandler(context =>
        {
            context.Input.Selected = context.Input.Types.Single(t => t.Id == type);
            context.SetOutput(true);
        });
        using var results = project.ShowRunResult.RegisterHandler(context => context.SetOutput(false));
        using var below = project.AskBuildBelow.RegisterHandler(context => context.SetOutput(false));
        using var notices = project.ShowNotice.RegisterHandler(context => context.SetOutput(Unit.Default));
        // follow-on passes skipped, no other layer offered, a rerun kept
        using var followOns = project.AskFollowOns.RegisterHandler(context => context.SetOutput(false));
        using var offers = project.AskLayer.RegisterHandler(context => context.SetOutput(false));
        using var keeping = project.AskRerunKeep.RegisterHandler(context => context.SetOutput(true));
        var count = Math.Min(RecipeRows, records.Rows.Count);
        List<RecordRowViewModel> spread = [.. Enumerable.Range(0, count).Select(i => records.Rows[i * records.Rows.Count / count])];
        // the first run that makes a layer is run again
        var reran = false;
        foreach (var id in RecipeRunType.Of(project.Session!.Patchers).Where(t => t.AppliesTo("Armor")).Select(t => t.Id))
        {
            type = id;
            var before = project.Session!.Actions.Count;
            Task? running = null;
            await steps.Run(
                $"run {id} on {count}", () => running = project.RunRecipesFor.Execute(spread).ToTask(),
                () => running is { IsCompleted: true } && !project.Busy!.Working && records.ListSettled, () => project.Busy!.Shown?.Text ?? "not done").ConfigureAwait(true);
            await running!.ConfigureAwait(true);
            // undo steps to take back: the run's, and the rerun's, which replaces the layer's content without adding actions
            var taken = project.Session!.Actions.Count > before ? 1 : 0;
            if (!reran && project.Layers.Sections.SelectMany(LayerRows).FirstOrDefault(r => r.Run is not null && r.CanBuild) is { } made)
            {
                reran = true;
                await steps.Run(
                    $"rerun {id} on {count}", () => running = project.Layers.Build.Execute(made).ToTask(),
                    () => running is { IsCompleted: true } && !project.Busy!.Working && records.ListSettled, () => project.Busy!.Shown?.Text ?? "not done")
                    .ConfigureAwait(true);
                await running!.ConfigureAwait(true);
                taken++;
            }
            for (var i = 0; i < taken; i++)
            {
                var replay = project.Session!.Replay;
                await steps.Run("  undo them", () => project.Undo.Execute().Subscribe(), () => !ReferenceEquals(project.Session.Replay, replay) && !project.Busy!.Working && records.ListSettled)
                    .ConfigureAwait(true);
            }
        }
    }

    private static IEnumerable<LayerRow> LayerRows(LayerTreeRow row) => row is LayerRow layer ? [layer] : row.Children.SelectMany(LayerRows);

    private static void Select(RecordListViewModel records, IEnumerable<RecordRowViewModel> rows)
    {
        List<RecordRowViewModel> picked = [.. rows];
        records.SelectedRows = picked;
        records.Selected = picked[0];
    }

    private static bool Shows(string? summary, int selected) => summary == Formats.Format(Formats.TraitsSelection, selected);
}
