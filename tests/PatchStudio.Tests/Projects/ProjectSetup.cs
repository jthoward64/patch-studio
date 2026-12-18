// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Settings;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Projects;

internal static class ProjectSetup
{
    /// <summary>A new project over the modlist, as the app opens one, with every built patcher unless given others, layouts in a folder of its own, and male meshes previewed first.</summary>
    /// <param name="modlist">The modlist.</param>
    /// <param name="layouts">The layouts folder; a new one when null.</param>
    /// <param name="options">How the session opens; the default when null.</param>
    /// <param name="kind">The record type picked once the project offers its types, as a user picks one; null to pick none.</param>
    /// <param name="patchers">The patchers; every built one when null.</param>
    /// <param name="readOnly">Whether the project is open read-only.</param>
    /// <param name="filters">The saved filters; none, in a new file, when null.</param>
    /// <param name="presets">The user's presets; none, in a new file, when null.</param>
    /// <param name="path">The project's folder; a new one when null.</param>
    /// <param name="leftOff">Where the user left off in each project; a new folder when null.</param>
    /// <param name="runs">What each type of Recipe run was last run with; none, in a new file, when null.</param>
    /// <param name="project">The project; a new one when null.</param>
    public static ProjectViewModel Open(
        Modlist modlist, string? layouts = null, SessionOptions? options = null, string? kind = "Armor", IReadOnlyList<IPatcher>? patchers = null, bool readOnly = false,
        SavedFilters? filters = null, UserPresets? presets = null, string? path = null, LeftOffFiles? leftOff = null,
        RunSettings? runs = null, Project? project = null)
    {
        options ??= SessionOptions.Default;
        var opened = new ProjectViewModel(
            path ?? Path.Combine(Path.GetTempPath(), "patchstudio-project-" + Guid.NewGuid().ToString("N")), project ?? Project.New("Test", ModlistIdentity.Of(modlist, modlist.Source.ReadGame()!.Value, "Test")), readOnly, modlist, patchers ?? BuiltPatchers.All,
            options with { Layers = options.Layers ?? Path.Combine(Path.GetTempPath(), "patchstudio-layers-" + Guid.NewGuid().ToString("N")) },
            new LayoutLibrary(layouts ?? Path.Combine(Path.GetTempPath(), "patchstudio-layouts-" + Guid.NewGuid().ToString("N"))),
            filters ?? SavedFilters.Load(Path.Combine(Path.GetTempPath(), "patchstudio-filters-" + Guid.NewGuid().ToString("N"), "filters.xml")),
            presets ?? UserPresets.Load(Path.Combine(Path.GetTempPath(), "patchstudio-presets-" + Guid.NewGuid().ToString("N"), "presets.xml")),
            runs ?? RunSettings.Load(Path.Combine(Path.GetTempPath(), "patchstudio-runs-" + Guid.NewGuid().ToString("N"), "runs.xml")),
            leftOff ?? new LeftOffFiles(Path.Combine(Path.GetTempPath(), "patchstudio-leftoff-" + Guid.NewGuid().ToString("N"))),
            () => MaleFemaleGender.Male);
        opened.ShowRunResult.RegisterHandler(context => context.SetOutput(false));
        opened.AskFollowOns.RegisterHandler(context => context.SetOutput(true));
        opened.AskRerunKeep.RegisterHandler(context => context.SetOutput(true));
        opened.ShowNotice.RegisterHandler(context => context.SetOutput(System.Reactive.Unit.Default));
        if (kind is not null)
        {
            PickKind(opened, kind);
        }
        return opened;
    }

    /// <summary>Picks a record type once the project offers its types, as a user picks one, unless one is picked by then.</summary>
    public static void PickKind(ProjectViewModel project, string kind = "Armor")
    {
        if (project.Records is { } records)
        {
            records.WhenAnyValue(r => r.Kinds).Where(k => k.Count > 0).Take(1)
                .Subscribe(kinds => records.Kind ??= kinds.FirstOrDefault(k => k.Name == kind));
        }
    }

    /// <summary>Selects rows as the record grid does on a click, the first focused.</summary>
    public static void Select(ProjectViewModel project, params RecordRowViewModel[] rows)
    {
        project.Records!.SelectedRows = rows;
        project.Records.Selected = rows[0];
    }

    /// <summary>Answers the Run Recipes dialog with Apply Suggestions on its defaults until disposed.</summary>
    public static IDisposable AcceptingSuggestions(ProjectViewModel project) =>
        project.AskRunRecipes.RegisterHandler(context =>
        {
            context.Input.Selected.Id.ShouldBe(RecipeRunType.SuggestionsId);
            context.SetOutput(true);
        });

    /// <summary>Runs Apply Suggestions on its defaults on the rows, through the Run Recipes dialog.</summary>
    public static async Task ApplySuggestions(ProjectViewModel project, IReadOnlyList<RecordRowViewModel> rows)
    {
        using var asked = AcceptingSuggestions(project);
        await project.RunRecipesFor.Execute(rows).ToTask().ConfigureAwait(true);
    }

    /// <returns>The names of the rows the list shows, in order.</returns>
    public static IReadOnlyList<string> Listed(ProjectViewModel project) => [.. project.Records!.Rows.Select(r => r.Name)];
}
