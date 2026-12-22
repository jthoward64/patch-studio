// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Hhs;

/// <summary>Suggests the height a woman's shoes are shaped for, where HHS lifts them to another.</summary>
/// <param name="meshShape">The host's mesh shape.</param>
/// <param name="modlist">The modlist.</param>
/// <param name="heights">The heights HHS gives meshes.</param>
/// <param name="writer">Whether a height can be written for an armor.</param>
internal sealed class HeelShapeRecipe(IMeshShape meshShape, IModlistContext modlist, Lazy<HhsHeights> heights, IWriter writer) : IRecipe
{
    // game units; a flat-soled boot reads up to 2 by its shape
    private const double Apart = 2, Flat = 2;

    private static readonly string Trait = $"{HhsFramework.Identity.Id}:{HeelHeightTrait.Name}";

    private static readonly IReadOnlyList<MeshShapeMeasure> Heels =
        [new HeelHeight(Regions.LeftHeel, BodyChecks.LeftUnderFoot), new HeelHeight(Regions.RightHeel, BodyChecks.RightUnderFoot)];

    private static readonly IReadOnlyList<MeshShapeCheck> Checks = [.. Heels.SelectMany(h => h.Checks).Distinct()];

    public RecipeInfo Info { get; } = new("heels", Strings.RecipeName, Strings.RecipeDescription);

    public RecipeType Type => RecipeTypes.MeshShape;

    public IReadOnlySet<string> RecordTypes => ItemTypes.Armor;

    public IReadOnlySet<string> Traits { get; } = new HashSet<string>(StringComparer.Ordinal) { Trait };

    public IReadOnlyDictionary<string, IReadOnlySet<MaleFemaleGender>> Measured { get; } =
        new Dictionary<string, IReadOnlySet<MaleFemaleGender>>(StringComparer.Ordinal) { [Trait] = new HashSet<MaleFemaleGender> { MaleFemaleGender.Female } };

    public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask)
    {
        if (!ask.Running || ask.Sex == MaleFemaleGender.Male || ask.Dismissed.Contains(Trait) || record.Field(RecordField.HeelHeight) is not { } lifted
            || !HhsArmors.Womens(record, modlist).Any(m => heights.Value.Of(m) is not null) || Shaped(record) is not { } shaped || Math.Abs(shaped - lifted) <= Apart)
        {
            return [];
        }
        var height = shaped < Flat ? 0 : Floats.Shortest((float)Math.Round(shaped, 1));
        var reason = height == 0 ? Strings.FormatReasonFlat(Units(lifted)) : Strings.FormatReasonHeels(Units(height), Units(lifted));
        return writer.CanExpress(new Edit(record.FormKey, new SetField(RecordField.HeelHeight, height)), record)
            ? [new Suggestion(Trait, reason, MaleFemaleGender.Female, Value: TraitValue.Of(height))]
            : [];
    }

    // the higher of the two shoes; null where neither sole can be read
    private double? Shaped(IRecordContext record) =>
        meshShape.Measure(record, MaleFemaleGender.Female, Checks, Heels, results =>
        {
            var byCheck = Checks.Zip(results).ToDictionary(p => p.First, p => p.Second);
            var readings = new MeshShapeReadings(check => byCheck[check]);
            return [.. Heels.Select(h => h.Value(readings))];
        })?.Max();

    private static string Units(double height) => height.ToString("0.##", CultureInfo.CurrentCulture);
}
