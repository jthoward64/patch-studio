// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Tools;

/// <summary>Finds the mod a project's built files go into, asking the user before one is made.</summary>
/// <param name="problems">Shows what went wrong.</param>
internal sealed class BuiltModFolder(Action<string[]> problems)
{
    /// <summary>Asks for a folder for the built files; null when the user does not go on.</summary>
    public Interaction<Unit, string?> Folder { get; } = new();

    /// <summary>Asks whether to make a mod for the built files.</summary>
    public Interaction<Confirmation, bool> NewMod { get; } = new();

    /// <returns>The mod's folder; null when the user does not go on.</returns>
    public async Task<string?> FindAsync(ProjectSession open)
    {
        if (open.BuiltFolder is { } folder)
        {
            return folder;
        }
        if (open.Records.Data.Source.ModsDirectory is not { } mods)
        {
            if (await Folder.Handle(Unit.Default).ConfigureAwait(true) is not { } picked)
            {
                return null;
            }
            if (Takes(picked, open.Project.Id))
            {
                return picked;
            }
            problems([ProblemText.Of(new ForeignFolder(picked))]);
            return null;
        }
        var name = open.Installed is { Mods: [var installed, ..] } ? installed : FileNames.Safe(open.Project.Name);
        var mod = Enumerable.Range(2, int.MaxValue - 2).Select(i => $"{name} {i}").Prepend(name).First(n => Takes(Path.Combine(mods, n), open.Project.Id));
        var target = Path.Combine(mods, mod);
        return ExportedMods.ProjectOf(target) == open.Project.Id
            || await NewMod.AskAsync(new Confirmation(
                Strings.BuiltModTitle, Formats.Format(Formats.BuiltModIntro, mod, mods), Strings.BuiltModConfirm)).ConfigureAwait(true)
            ? target
            : null;
    }

    // neither someone else's files nor another project's
    private static bool Takes(string folder, Guid project) => !ExportedMods.Foreign(folder) && (ExportedMods.ProjectOf(folder) ?? project) == project;
}
