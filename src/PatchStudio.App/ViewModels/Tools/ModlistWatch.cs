// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using PatchStudio.Core;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.ViewModels.Tools;

/// <summary>Moves the project to the modlist as it is now before a run, when it is no longer as the project was opened on, and tells what changed.</summary>
/// <param name="session">The open project; null while it opens.</param>
/// <param name="now">Where the modlist's files are now.</param>
/// <param name="take">Puts the session opened on the modlist read again in place of the project's, or closes it when it cannot.</param>
/// <param name="notice">Tells the user.</param>
internal sealed class ModlistWatch(Func<ProjectSession?> session, Func<DataSource> now, Func<ModlistSwitch, Task> take, Interaction<NoticeList, System.Reactive.Unit> notice)
{
    /// <returns>Whether the run goes on: false when the modlist changed and cannot be used, the project left as it was.</returns>
    /// <param name="work">The run.</param>
    [SuppressMessage("Design", "CA1031", Justification = "Whatever keeps the changed modlist from being read leaves the project on the one it has, and is told")]
    public async Task<bool> FollowAsync(ToolWork work)
    {
        work.Say(Strings.ModlistChecking);
        NoticeList told;
        var usable = true;
        try
        {
            if (await PrepareAsync(work).ConfigureAwait(true) is not { } found)
            {
                return true;
            }
            told = new NoticeList(Strings.ModlistChangedTitle, Strings.ModlistChangedIntro, Lines(found));
            await take(found).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception e)
        {
            (told, usable) = (new NoticeList(Strings.ModlistRefusedTitle, Strings.ModlistRefusedIntro, [ProblemText.Of(e)]), false);
        }
        work.Say(null);
        await notice.Handle(told).ConfigureAwait(true);
        return usable;
    }

    /// <summary>As <see cref="FollowAsync"/>, for a run that reads only records: the modlist is read again only when a plugin's file changed.</summary>
    /// <param name="work">The run.</param>
    public async Task<bool> FollowPluginsAsync(ToolWork work) =>
        session() is not { } open || !await Task.Run(() => open.PluginsChanged, work.Cancel).ConfigureAwait(true) || await FollowAsync(work).ConfigureAwait(true);

    private Task<ModlistSwitch?> PrepareAsync(ToolWork work)
    {
        var open = session() ?? throw new OperationCanceledException();
        var reading = true;
        var progress = new Progress<OpenStage>(stage =>
        {
            if (reading)
            {
                work.Say(OpenStages.Text(stage));
            }
        });
        return PreparedAsync();

        async Task<ModlistSwitch?> PreparedAsync()
        {
            try
            {
                return await Task.Run(() => ModlistSwitch.Prepare(open, now, progress, work.Cancel), work.Cancel).ConfigureAwait(true);
            }
            finally
            {
                reading = false;
            }
        }
    }

    private static IReadOnlyList<string> Lines(ModlistSwitch found) =>
    [
        .. found.Changes.Mods.Select(m => Formats.Format(Formats.ModlistChangedMod, m)),
        .. found.Changes.ModsMoved ? [Strings.ModlistChangedModOrder] : Array.Empty<string>(),
        .. found.Changes.Plugins.Select(p => Formats.Format(Formats.ModlistChangedPlugin, p.FileName.String)),
        .. found.Changes.PluginsMoved ? [Strings.ModlistChangedLoadOrder] : Array.Empty<string>(),
        .. found.Changes.Files.Count > 0 ? [Formats.Format(Formats.ModlistChangedFiles, found.Changes.Files.Count)] : Array.Empty<string>(),
        .. found.Gone.Count > 0 ? [Formats.Format(Formats.ModlistChangedGone, found.Gone.Count)] : Array.Empty<string>(),
    ];
}
