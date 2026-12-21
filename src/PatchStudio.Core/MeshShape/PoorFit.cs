// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Frozen;
using System.Numerics;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.MeshShape;

/// <summary>Armor the naked body shows through, as where it was made for another body. Armor drawing skin of its own, or on the head alone, is left out.</summary>
public static class PoorFit
{
    /// <summary>The share of the skin around the cloth that shows through it, above which an armor fits poorly.</summary>
    private const double Limit = .05;

    // how far skin sticks out past the cloth to show through it, rather than flicker at it
    private const float Past = .6f;

    // points of skin around the cloth fewer than which say nothing, and points through it fewer than which are a prop's
    private const int Fewest = 100;
    private const int FewestThrough = 45;

    private const float Slice = 2;

    // either game's slot for effects, as a critical hit's skeleton
    private const int Effects = 61;

    private static readonly MaleFemaleGender[] Sexes = [MaleFemaleGender.Female, MaleFemaleGender.Male];

    private static readonly BodyPart[] Parts = [.. Enum.GetValues<BodyPart>().Where(p => p != BodyPart.Foot)];

    // straight out from just inside the skin: what is met first, then what is met past the skin
    private static readonly IReadOnlyList<MeshShapeCheck> Checks =
        [.. Parts.SelectMany(p => new[] { 0, .001f }.Select(past => new MeshShapeCheck(new SeenSkin(p), new Aim(Elevation: 90), new Cone(), MinDistance: 0, MaxDistance: 15, PastSkin: past)))];

    private static readonly IReadOnlyList<MeshShapeCheck> NoChecks = [];
    private static readonly IReadOnlyList<object> OwnSkin = [new Measured("own skin")];
    private static readonly IReadOnlyList<object> ShownThrough = [new Measured("poor fit")];

    /// <returns>Those of the armors that fit a wearer of that sex poorly, as the project leaves them; one whose meshes cannot be read is left out.</returns>
    /// <param name="session">The project.</param>
    /// <param name="kind">The armors' type.</param>
    /// <param name="records">The armors.</param>
    /// <param name="sex">Whose meshes.</param>
    /// <param name="cancel">Stops measuring; what was measured by then is kept for the next ask.</param>
    public static IReadOnlySet<FormKey> Among(ProjectSession session, RecordKind kind, IReadOnlyList<RecordSummary> records, MaleFemaleGender sex, CancellationToken cancel) =>
        session.Modlist.MeshShape is { } meshShape
            ? RecordsInParallel.Of(session.Effective(session.Contexts(kind, records), cancel), cancel)
                .Where(r => Share(session, meshShape, r, sex) > Limit).Select(r => r.FormKey).ToHashSet()
            : FrozenSet<FormKey>.Empty;

    /// <returns>Every armor that fits a wearer of either sex poorly, as the project leaves them, women's first; null when mesh shape is not measured.</returns>
    /// <param name="session">The project.</param>
    /// <param name="cancel">Stops measuring.</param>
    public static IReadOnlyList<PoorFitArmor>? All(ProjectSession session, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (session.Modlist.MeshShape is not { } meshShape || session.Records.FindKind("Armor") is not { } kind)
        {
            return null;
        }
        var records = session.Effective(session.Contexts(kind, session.Catalog(kind).Records), cancel);
        return [.. RecordsInParallel.Of(records, cancel)
            .SelectMany(r => Sexes.Where(sex => Share(session, meshShape, r, sex) > Limit).Select(sex => Found(session, r, sex)))
            .OrderBy(a => a.Sex == MaleFemaleGender.Male).ThenBy(a => a.Armor.ToString(), StringComparer.Ordinal)];
    }

    private static PoorFitArmor Found(ProjectSession session, IRecordContext record, MaleFemaleGender sex)
    {
        var worn = ModelAssets.Worn(session, record);
        List<string> Of(MaleFemaleGender wearer) => [.. worn.Where(f => f.Sex == wearer).Select(f => DataPath.Normalize(f.Path)).Distinct(StringComparer.OrdinalIgnoreCase)];
        var meshes = Of(sex);
        var theirs = Of(sex == MaleFemaleGender.Female ? MaleFemaleGender.Male : MaleFemaleGender.Female).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var mod = meshes.Select(m => session.Records.Data.TryGet(m, out var file) ? file.Installed.Layer.Name : null).FirstOrDefault(m => m is not null);
        return new(record.FormKey, sex, mod ?? record.FormKey.ModKey.FileName, meshes, [.. meshes.Where(theirs.Contains)]);
    }

    /// <returns>The share of the skin around the cloth that shows through it; null for no meshes for that sex, ones that cannot be read, ones drawing skin of their own, or armor on the head alone.</returns>
    /// <param name="session">The project.</param>
    /// <param name="meshShape">The project's mesh shape.</param>
    /// <param name="record">The armor.</param>
    /// <param name="sex">Whose meshes.</param>
    public static double? Share(ProjectSession session, IMeshShape meshShape, IRecordContext record, MaleFemaleGender sex)
    {
        if (record.BipedSlots is not { } slots || slots.All(s => s == Effects || HeadSlots(session).Contains(s)))
        {
            return null;
        }
        try
        {
            return meshShape.Measure(record, sex, NoChecks, OwnSkin, _ => [DrawsSkin(session, record, sex) ? 1 : 0]) is [0]
                ? meshShape.Measure(record, sex, Checks, ShownThrough, results => [Through(results)])?[0]
                : null;
        }
        catch (ProblemException e) when (e.Problem is UnreadableFile)
        {
            return null;
        }
    }

    private static IReadOnlySet<int> HeadSlots(ProjectSession session) =>
        BipedSlotGroups.For(session.Modlist.Release).Single(g => g.Kind == SlotGroupKind.Head).Slots;

    private static bool DrawsSkin(ProjectSession session, IRecordContext record, MaleFemaleGender sex) =>
        ModelAssets.Worn(session, record).Where(f => f.Sex == sex).SelectMany(f => ModelAssets.Geometry(session, f, null, [])).Any(p => p.Shape.Skin && p.Shape.Drawn);

    // a hem tucked into the body puts cloth under the skin too, so skin counts as through the cloth only where cloth lies over most of it around there
    private static double Through(IReadOnlyList<MeshShapeResult> results)
    {
        Dictionary<(char Limb, bool Left, int At), (int Over, int Through)> slices = [];
        for (var i = 0; i < Parts.Length; i++)
        {
            foreach (var (first, past) in (results[i * 2].Hits ?? []).Zip(results[(i * 2) + 1].Hits ?? []))
            {
                if (first.Skin is not { } skin)
                {
                    continue;
                }
                var over = past.Drawn >= skin - .01f;
                if (over || first.Drawn < skin - Past)
                {
                    var slice = SliceOf(Parts[i], first.Ray.Origin + (first.Ray.Direction * skin));
                    var (above, through) = slices.GetValueOrDefault(slice);
                    slices[slice] = over ? (above + 1, through) : (above, through + 1);
                }
            }
        }
        var covered = slices.Values.Sum(s => s.Over);
        var shown = slices.Values.Where(s => s.Over > 0 && s.Over >= s.Through).Sum(s => s.Through);
        return covered + shown >= Fewest && shown >= FewestThrough ? (double)shown / (covered + shown) : 0;
    }

    // across an arm, which is held out, and by height elsewhere
    private static (char Limb, bool Left, int At) SliceOf(BodyPart part, Vector3 at) => part switch
    {
        BodyPart.UpperArm or BodyPart.Forearm => ('a', at.X < 0, (int)MathF.Floor(MathF.Abs(at.X) / Slice)),
        BodyPart.Thigh or BodyPart.Calf => ('l', at.X < 0, (int)MathF.Floor(at.Z / Slice)),
        _ => ('t', false, (int)MathF.Floor(at.Z / Slice)),
    };

    private sealed record Measured(string Of);
}
