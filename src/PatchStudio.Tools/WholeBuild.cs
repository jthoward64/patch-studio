// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.Tools;

/// <summary>What the exported mod has of a layer whose files count only together (<see cref="RulesLayer.BuildsWhole"/>).</summary>
/// <param name="Files">How many files its run gave.</param>
/// <param name="Edited">One of them changed since; null for none.</param>
/// <param name="Broken">Whether one of them is gone.</param>
public sealed record WholeBuild(int Files, string? Edited, bool Broken)
{
    /// <param name="session">The project.</param>
    /// <param name="layer">The layer.</param>
    /// <returns>Null while the mod has nothing of its run.</returns>
    public static WholeBuild? Of(ProjectSession session, RulesLayer layer)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(layer);
        var part = session.BuiltFolder is { } folder ? new BuiltMod(folder).Parts.GetValueOrDefault(BuiltPart.KeyOf(layer.Id)) : null;
        if (layer.Run is not { } run || part is null || part.Recipe != run.Built)
        {
            return null;
        }
        var files = part.Files.AsParallel().Select(f => (Path: f.Key, File: f.Value, Real: Path.Combine(session.BuiltFolder!, f.Key)))
            .Select(f => (f.Path, There: File.Exists(f.Real), Same: f.File.Is(f.Real))).ToList();
        return new(part.Files.Count, files.Where(f => f.There && !f.Same).Select(f => f.Path).Min(StringComparer.Ordinal), files.Exists(f => !f.There));
    }
}
