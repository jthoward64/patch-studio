// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Patchers;

/// <summary>What an open patcher reads in game and writes on export, as its runtime layers and writers describe themselves.</summary>
internal static class PatcherParts
{
    /// <returns>A line for each layer and then each writer with a description, naming it; none when the patcher is not open.</returns>
    public static IReadOnlyList<string> Of(PatcherSessions open, string patcher) =>
    [
        .. open.Sessions.Where(s => s.Patcher.Id == patcher).SelectMany(s =>
            s.Session.RuntimeLayers.Select(l => (l.Info.Name, l.Info.Description))
                .Concat(s.Session.Writers.Select(w => (Name: WriterText.Name(w.Info), w.Info.Description))))
            .Where(p => p.Description is not null)
            .Select(p => Formats.Format(Formats.PatcherPart, p.Name, p.Description)),
    ];
}
