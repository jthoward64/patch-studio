// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.ViewModels.Tools;

/// <summary>Tells, before a tool runs, that the modlist is no longer as the project was opened on; the same changes once.</summary>
/// <param name="now">Where the modlist's files are now.</param>
/// <param name="notice">Tells the user.</param>
internal sealed class ModlistWatch(Func<DataSource> now, Interaction<NoticeList, System.Reactive.Unit> notice)
{
    private IReadOnlyList<string> _told = [];

    /// <param name="session">The project.</param>
    /// <param name="name">What the tool is called.</param>
    /// <param name="work">The run.</param>
    public async Task TellAsync(ProjectSession session, string name, ToolWork work)
    {
        work.Say(Strings.ModlistChecking);
        var lines = await Task.Run(() => Lines(session.ChangesIn(now())), work.Cancel).ConfigureAwait(true);
        var told = lines.SequenceEqual(_told, StringComparer.Ordinal);
        _told = lines;
        if (lines.Count > 0 && !told)
        {
            work.Say(null);
            await notice.Handle(new NoticeList(Strings.ModlistChangedTitle, Formats.Format(Formats.ModlistChangedIntro, name), lines)).ConfigureAwait(true);
        }
    }

    private static IReadOnlyList<string> Lines(ModlistChanges changes) =>
    [
        .. changes.Mods.Select(m => Formats.Format(Formats.ModlistChangedMod, m)),
        .. changes.ModsMoved ? [Strings.ModlistChangedModOrder] : Array.Empty<string>(),
        .. changes.Plugins.Select(p => Formats.Format(Formats.ModlistChangedPlugin, p.FileName.String)),
        .. changes.PluginsMoved ? [Strings.ModlistChangedLoadOrder] : Array.Empty<string>(),
        .. changes.Files.Count > 0 ? [Formats.Format(Formats.ModlistChangedFiles, changes.Files.Count)] : Array.Empty<string>(),
    ];
}
