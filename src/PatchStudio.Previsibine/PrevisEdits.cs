// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;
using PatchStudio.Tools;

namespace PatchStudio.Previsibine;

/// <summary>What previsibine says of the cells it built, as a layer's Edits: each cell's combined meshes, physics references, cluster and dates.</summary>
public static class PrevisEdits
{
    // the game skips an empty XPRI and keeps an earlier plugin's (1402762b0); this marker, in a cell of its own, is never drawn
    private static readonly FormKey NoPhysics = new(ModKey.FromFileName("Fallout4.esm"), 0x1C26C2);

    /// <param name="numbers">What the run's form ids are numbered by.</param>
    /// <param name="built">The cells the run built, in its order.</param>
    /// <param name="output">What it says of each.</param>
    /// <param name="day">When it was built, stamped as PCMB and VISI.</param>
    /// <param name="listed">The cells whose previs lists references in a plugin the layer loads over.</param>
    /// <exception cref="ArgumentException">The output is not of those cells.</exception>
    public static ToolRecords Of(PrevisNumbers numbers, IReadOnlyList<FormKey> built, IReadOnlyList<PrevisCellRecords> output, DateOnly day,
        IReadOnlySet<FormKey> listed)
    {
        ArgumentNullException.ThrowIfNull(numbers);
        ArgumentNullException.ThrowIfNull(built);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(listed);
        if (built.Count != output.Count || built.Zip(output).Any(p => numbers.Of(p.First) != p.Second.FormId))
        {
            throw new ArgumentException("the output is not of the cells built", nameof(output));
        }
        var stamp = PrevisStamp.Of(day);
        List<ProjectAction> actions = [];
        List<IMajorRecordGetter> stored = [];
        foreach (var (key, made) in built.Zip(output))
        {
            var cell = new Cell(key, Fallout4Release.Fallout4);
            List<string> fields = [];
            if (made.Combined is { } meshes)
            {
                cell.PreCombinedFilesTimestamp = stamp;
                cell.CombinedMeshes = [.. meshes.Select(m => m.Key)];
                cell.CombinedMeshReferences = [.. meshes.SelectMany(m => m.Refs.Select(r => new CellCombinedMeshReference { Reference = new FormLink<IPlacedThingGetter>(numbers.Key(r)), CombinedMesh = m.Key }))];
                fields.AddRange([nameof(Cell.PreCombinedFilesTimestamp), nameof(Cell.CombinedMeshes), nameof(Cell.CombinedMeshReferences)]);
            }
            if (made.Physics is { } physics)
            {
                cell.PreVisFilesTimestamp = stamp;
                var references = physics.Count == 0 && listed.Contains(key) ? [NoPhysics] : physics.Select(numbers.Key);
                cell.PhysicsReferences = [.. references.Select(k => new FormLink<IPlacedThingGetter>(k))];
                fields.AddRange([nameof(Cell.PreVisFilesTimestamp), nameof(Cell.PhysicsReferences)]);
            }
            if (made.InTomeOf is { } centre)
            {
                cell.InPreVisFileOf.SetTo(numbers.Key(centre));
                fields.Add(nameof(Cell.InPreVisFileOf));
            }
            if (fields.Count > 0)
            {
                actions.Add(new AddRule(new Rule(new FormIs(key), [.. fields.Select(f => new CarryField(f))])));
                stored.Add(cell);
            }
        }
        return new ToolRecords(actions, stored);
    }
}
