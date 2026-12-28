// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Noggog;
using PatchStudio.Contract;

namespace PatchStudio.Core.Records.Previs;

/// <summary>The faults in cells' precombined meshes, as PJM's previs checker states the game's behaviour (FO4Check_PreVisbines.pas V4.9i, lines
/// 1036-1318 and 1420-1627), with its defaults: the first fault of a reference or object, one per cell, kind and plugin, none the game's own plugins cause.
/// What the game turns off follows its code instead (1402f1370, 140509350), and whose meshes are installed the mods giving them.</summary>
internal static class PrevisRules
{
    private const float Displacement = 5f;
    private const float Angle = 0.1f * MathF.PI / 180f;
    private const float Hidden = -10000f;
    private const int GridSize = 4096;

    public static IReadOnlyList<PrevisFault> Of(PrevisLoad load)
    {
        ArgumentNullException.ThrowIfNull(load);
        var cells = load.Cells.ToDictionary(c => c.Cell);
        return
        [
            .. load.Cells.SelectMany(c => Cell(load, cells, c).Concat(Meshes(load, c))).Concat(PrevisTomeRules.Of(load))
                .Where(f => !load.Game.Contains(f.Blamed))
                .DistinctBy(f => (f.Cell, f.Subject ?? f.Cell, f.Subject is null ? f.Kind : default))
                .DistinctBy(f => (f.Cell, f.Kind, f.Blamed)),
            .. PrevisUncombined.Of(load),
        ];
    }

    private static IEnumerable<PrevisFault> Cell(PrevisLoad load, Dictionary<FormKey, PrevisCell> cells, PrevisCell cell)
    {
        var winner = cell.Versions[^1];
        PrevisFault Fault(PrevisFaultKind kind, ModKey blamed, FormKey? subject = null) => new(cell.Cell, kind, blamed, subject);
        if (load.Plugins.GetValueOrDefault(cell.Cell.ModKey)?.Light is true)
        {
            if (winner.Pcmb != 0 && winner.References.Count > 0)
            {
                yield return Fault(PrevisFaultKind.LightPlugin, cell.Cell.ModKey);
            }
            yield break;
        }
        if (winner.NoPreVis && Culprit(cell, v => v.Visi != 0 && !v.NoPreVis) is { } turnedOff)
        {
            yield return Fault(PrevisFaultKind.PrevisTurnedOff, turnedOff);
        }
        if (!winner.NoPreVis && winner.Visi != 0)
        {
            var combined = winner.References.Select(r => r.Reference).ToHashSet();
            foreach (var reference in winner.Previs.Where(r => !combined.Contains(r) && load.Deleted.ContainsKey(r)))
            {
                yield return Fault(PrevisFaultKind.DeletedInPrevis, load.Deleted[reference], reference);
            }
        }
        if (winner.References.Count == 0)
        {
            foreach (var fault in Removed(cell))
            {
                yield return fault;
            }
            yield break;
        }
        if (winner.Pcmb == 0)
        {
            if (Culprit(cell, v => v.Pcmb != 0) is { } undated)
            {
                yield return Fault(PrevisFaultKind.PrecombinesUndated, undated);
            }
            yield break;
        }
        var modelChanged = false;
        foreach (var (reference, _) in winner.References)
        {
            if (!load.References.TryGetValue(reference, out var versions) || load.Game.Contains(versions[^1].Plugin))
            {
                continue;
            }
            if (Reference(load, cells, cell, reference, versions) is { } kind)
            {
                yield return Fault(kind, versions.Count == 1 ? winner.Plugin : versions[^1].Plugin, reference);
            }
            if (!modelChanged && ModelChanged(load, versions[^1].Base, winner.Pcmb) is { } changer)
            {
                modelChanged = true;
                yield return Fault(PrevisFaultKind.ModelChanged, changer, versions[^1].Base);
            }
        }
        if (cell.World is not null && cell.Versions.LastOrDefault(v => v.Land is not null) is { Land: { } land } holder
            && holder.Plugin == winner.Plugin && Fresh(land.Date, winner.Pcmb))
        {
            yield return Fault(PrevisFaultKind.TurnedOffByGame, holder.Plugin, land.Record);
        }
    }

    // the plugin just above the highest whole version below the winner that passes, the winner when that is the one just below
    private static ModKey? Culprit(PrevisCell cell, Func<PrevisCellVersion, bool> had)
    {
        var above = cell.Versions[^1];
        foreach (var version in Below(cell))
        {
            if (had(version))
            {
                return above.Plugin;
            }
            above = version;
        }
        return null;
    }

    private static IEnumerable<PrevisCellVersion> Below(PrevisCell cell) => cell.Versions.Take(cell.Versions.Count - 1).Reverse().Where(v => !v.Partial);

    private static IEnumerable<PrevisFault> Removed(PrevisCell cell)
    {
        var winner = cell.Versions[^1];
        var bleeds = !winner.HasXcri && winner.Pcmb != 0;
        var looking = bleeds;
        var without = winner;
        foreach (var version in Below(cell))
        {
            var count = version.HasXcri ? version.References.Count : 0;
            if (version.HasXcri)
            {
                if (version.Pcmb != 0 && count > 0)
                {
                    yield return new(cell.Cell, PrevisFaultKind.PrecombinesRemoved, without.Plugin);
                    looking = false;
                    break;
                }
                if (looking)
                {
                    looking = false;
                    bleeds = count > 0;
                }
            }
            if (count == 0)
            {
                without = version;
            }
        }
        if (bleeds && !looking)
        {
            yield return new(cell.Cell, PrevisFaultKind.ReferencesFromBelow, winner.Plugin);
        }
    }

    private static PrevisFaultKind? Reference(
        PrevisLoad load, Dictionary<FormKey, PrevisCell> cells, PrevisCell cell, FormKey reference, IReadOnlyList<PrevisReferenceVersion> versions)
    {
        var pcmb = cell.Versions[^1].Pcmb;
        var interior = cell.World is null;
        var (master, winner) = (versions[0], versions[^1]);
        var combinable = load.Combinable.Contains(winner.Base) && (winner.Ties & ~master.Ties) == 0;
        if (winner.Home == cell.Cell && TurnsOff(load, cell, reference, winner))
        {
            return PrevisFaultKind.TurnedOffByGame;
        }
        if (versions.Count == 1)
        {
            return winner.Deleted || winner.Disabled ? PrevisFaultKind.StillDrawn
                : winner.Home != cell.Cell && (interior || !winner.Persistent) ? PrevisFaultKind.Moved
                : !combinable ? PrevisFaultKind.NotCombinable
                : winner.Date > pcmb ? PrevisFaultKind.Outdated
                : null;
        }
        if (winner.Home != cell.Cell)
        {
            var home = cells.GetValueOrDefault(winner.Home);
            return winner.Deleted || winner.Disabled ? PrevisFaultKind.StillDrawn
                : !combinable ? PrevisFaultKind.NotCombinable
                : interior || home?.World is null || home.World != cell.World ? PrevisFaultKind.Moved
                : InGrid(winner.Position, cell.Grid)
                    ? Same(master, winner) ? null : !winner.Persistent || Fresh(winner.Date, pcmb) ? PrevisFaultKind.Moved : null
                : winner.Persistent ? master.Persistent ? null : PrevisFaultKind.Moved
                : PrevisFaultKind.Moved;
        }
        if (Fresh(winner.Date, pcmb))
        {
            return (!load.SameAsMaster(reference, winner.Plugin) || master.Date > pcmb) && (winner.Date != 0 || winner.Deleted) ? PrevisFaultKind.Outdated : null;
        }
        return winner.Deleted || winner.Disabled ? PrevisFaultKind.StillDrawn : !combinable ? PrevisFaultKind.NotCombinable : null;
    }

    // the game reads a plugin's references after its cell record (140573210), which brings back what an earlier one cleared, but
    // masters' temporary references in interiors after every cell record (1404d45d0, 1404d4830)
    private static bool TurnsOff(PrevisLoad load, PrevisCell cell, FormKey reference, PrevisReferenceVersion winner) =>
        cell.Cell.ModKey == reference.ModKey && Fresh(winner.Date, cell.Versions[^1].Pcmb)
        && (winner.Plugin == cell.Versions[^1].Plugin || (cell.World is null && load.Plugins.GetValueOrDefault(winner.Plugin)?.Master is true));

    private static ModKey? ModelChanged(PrevisLoad load, FormKey baseObject, ushort pcmb) =>
        load.Bases.TryGetValue(baseObject, out var versions) && versions.Count > 1 && versions[^1] is var winner && Fresh(winner.Date, pcmb)
        && !string.Equals(winner.Model, versions[0].Model, StringComparison.OrdinalIgnoreCase)
            ? (ModKey?)winner.Plugin
            : null;

    private static IEnumerable<PrevisFault> Meshes(PrevisLoad load, PrevisCell cell)
    {
        var winner = cell.Versions[^1];
        if (winner.Meshes.Count == 0)
        {
            yield break;
        }
        var fromGame = load.Game.Contains(cell.Cell.ModKey);
        HashSet<ModKey> owners = [];
        List<PrevisFault> elsewhere = [];
        List<PrevisFault> differing = [];
        foreach (var hash in winner.Meshes)
        {
            var path = PrevisMeshPath.Of(cell.Cell, hash);
            if (load.File(path) is not { } file)
            {
                if (!fromGame)
                {
                    yield return new(cell.Cell, PrevisFaultKind.MeshMissing, cell.Versions.First(v => v.Meshes.Contains(hash)).Plugin, Mesh: path);
                }
                continue;
            }
            if (MadeForOther(load, cell, hash, file.Folder) is { } blamed)
            {
                differing.Add(new(cell.Cell, PrevisFaultKind.ReferencesDiffer, blamed, Mesh: path));
            }
            if (file.Loose)
            {
                continue;
            }
            if (cell.Versions.LastOrDefault(v => file.Plugins.Contains(v.Plugin)) is not { } owner)
            {
                if (file.Plugins.Count > 0)
                {
                    elsewhere.Add(new(cell.Cell, PrevisFaultKind.MeshFromElsewhere, file.Plugins[^1], Mesh: path));
                }
                continue;
            }
            if (owner.Partial)
            {
                yield return new(cell.Cell, PrevisFaultKind.PartialMeshOwner, owner.Plugin, Mesh: path);
                yield break;
            }
            owners.Add(owner.Plugin);
        }
        var mixed = owners.Count + elsewhere.DistinctBy(f => f.Blamed).Count() > 1;
        if (fromGame || mixed)
        {
            foreach (var fault in elsewhere)
            {
                yield return fault;
            }
        }
        if (owners.Count > 1 && owners.Count(o => !load.Game.Contains(o)) > 1)
        {
            yield return new(cell.Cell, PrevisFaultKind.MeshesMixed, winner.Plugin);
        }
        if (!mixed)
        {
            foreach (var fault in differing)
            {
                yield return fault;
            }
        }
        if (owners.Count != 1 || elsewhere.Count > 0)
        {
            yield break;
        }
        var owning = cell.Versions.Last(v => v.Plugin == owners.Single());
        foreach (var (reference, _) in owning.References)
        {
            if (!load.References.TryGetValue(reference, out var versions) || versions.Count == 1)
            {
                continue;
            }
            var latest = versions[^1];
            if ((cell.World is not null && latest.Persistent) || latest.Deleted || latest.Home != cell.Cell || load.SameAsMaster(reference, latest.Plugin))
            {
                continue;
            }
            if (latest.Date > owning.Pcmb
                || (latest.Plugin != owning.Plugin && load.Plugins.GetValueOrDefault(owning.Plugin)?.Masters.Contains(latest.Plugin) is not true))
            {
                yield return new(cell.Cell, PrevisFaultKind.Outdated, latest.Plugin, reference);
            }
        }
    }

    // the plugin that first pairs the mesh as the winner does, when the version the installed file was made for pairs it with other references
    private static ModKey? MadeForOther(PrevisLoad load, PrevisCell cell, uint hash, string folder)
    {
        bool Gives(PrevisCellVersion version) => load.From(version.Plugin, folder);
        HashSet<FormKey> Paired(PrevisCellVersion version) => [.. version.References.Where(r => r.Mesh == hash).Select(r => r.Reference)];
        var winner = cell.Versions[^1];
        if (Gives(winner) || cell.Versions.LastOrDefault(v => Gives(v) && v.Meshes.Contains(hash)) is not { } maker)
        {
            return null;
        }
        var paired = Paired(winner);
        if (paired.SetEquals(Paired(maker)))
        {
            return null;
        }
        return (Below(cell).TakeWhile(v => paired.SetEquals(Paired(v))).LastOrDefault() ?? winner).Plugin;
    }

    /// <summary>Whether a record is undated or newer than what was built from it.</summary>
    internal static bool Fresh(ushort date, ushort built) => date == 0 || date > built;

    /// <summary>Whether a position is in an exterior cell.</summary>
    internal static bool InGrid(P3Float position, P2Int? grid) =>
        grid is { } g && (int)MathF.Floor(position.X / GridSize) == g.X && (int)MathF.Floor(position.Y / GridSize) == g.Y;

    private static bool Same(PrevisReferenceVersion a, PrevisReferenceVersion b) =>
        MathF.Abs(a.Scale - b.Scale) < 0.0001f
        && MathF.Abs(a.Position.X - b.Position.X) < Displacement && MathF.Abs(a.Position.Y - b.Position.Y) < Displacement
        && ((a.Position.Z <= Hidden && b.Position.Z <= Hidden) || MathF.Abs(a.Position.Z - b.Position.Z) < Displacement)
        && MathF.Abs(a.Rotation.X - b.Rotation.X) < Angle && MathF.Abs(a.Rotation.Y - b.Rotation.Y) < Angle && MathF.Abs(a.Rotation.Z - b.Rotation.Z) < Angle;
}
