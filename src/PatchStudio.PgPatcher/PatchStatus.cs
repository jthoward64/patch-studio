// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.BodySlide;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.PgPatcher;

/// <summary>How a PGPatcher layer stands; whether the modlist or the records it read changed is told by its staleness.</summary>
/// <param name="Built">Whether the mod holds what its records go with.</param>
/// <param name="Files">How many files that is.</param>
/// <param name="Edited">A file of it something else changed; null when there is none.</param>
/// <param name="Broken">Whether files of it are gone.</param>
/// <param name="Settings">Whether the layer asks for something else since.</param>
/// <param name="Outfits">Whether outfits below it changed since.</param>
/// <param name="Hidden">Whether a BodySlide layer is above it, whose meshes it does not see.</param>
public sealed record PatchStatus(bool Built, int Files, string? Edited, bool Broken, bool Settings, bool Outfits, bool Hidden)
{
    /// <summary>The setting of a run that keeps what the layer asked for.</summary>
    internal const string Asked = "patching";

    /// <summary>The setting of a run that keeps what the outfits below came to.</summary>
    internal const string Below = "outfits";

    /// <param name="session">The project.</param>
    /// <param name="layer">A PGPatcher layer of it.</param>
    /// <param name="bodySlide">What builds outfits; null when it is not found.</param>
    public static PatchStatus Of(ProjectSession session, RulesLayer layer, BodySlideProgram? bodySlide)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(layer);
        var hidden = session.Project.Enabled(session.LayerOrder).SkipWhile(l => l.Id != layer.Id).Any(l => l.Outfits is not null);
        var part = session.BuiltFolder is { } folder ? new BuiltMod(folder).Parts.GetValueOrDefault(BuiltPart.KeyOf(layer.Id)) : null;
        if (layer.Run is not { } run || part is null || part.Recipe != run.Built)
        {
            return new(false, 0, null, false, false, false, hidden);
        }
        var files = part.Files.AsParallel().Select(f => (Path: f.Key, File: f.Value, Real: Path.Combine(session.BuiltFolder!, f.Key))).Select(f => (f.Path, There: File.Exists(f.Real), Same: f.File.Is(f.Real))).ToList();
        return new(
            true,
            part.Files.Count,
            files.Where(f => f.There && !f.Same).Select(f => f.Path).Min(StringComparer.Ordinal),
            files.Exists(f => !f.There),
            (run.Settings.GetValueOrDefault(Asked) as string) != PrintOf(layer.Patching ?? MeshPatching.Default),
            (run.Settings.GetValueOrDefault(Below) as string) != OutfitsBelow.Of(session, layer.Id, bodySlide?.Version() ?? "").Print,
            hidden);
    }

    /// <summary>Tells one way of patching from another.</summary>
    internal static string PrintOf(MeshPatching patching) => string.Join('\n',
    [
        .. Enum.GetValues<MeshOption>().Where(patching.IsOn).Select(o => o.ToString()),
        .. (patching.Only ?? []).Select(m => $"only|{m}"),
        .. (patching.Never ?? MeshDefaults.Never).Select(m => $"never|{m}"),
        .. patching.Mods.Select(m => $"{m.Place}|{m.Mod}|{m.Other}"),
    ]);
}
