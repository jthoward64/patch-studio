// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Hhs;

/// <summary>How far HHS raises whoever wears an armor.</summary>
internal sealed class HeelHeightTrait(IModlistContext modlist) : IValueTrait
{
    public const string Name = "HeelHeight";

    public TraitInfo Info { get; } = new(Name, Strings.TraitHeelHeight, Strings.TraitHeelHeightDescription, Group: "HHS", GroupName: HhsFramework.Identity.Name);

    public IReadOnlySet<string>? RecordTypes => ItemTypes.Armor;

    public TraitValueKind Kind => TraitValueKind.Number;

    public bool AppliesTo(IRecordContext record) => record.RecordType == "Armor" && HhsArmors.Addons(record, modlist).Any(a => a.Meshes.Count > 0);

    // an armor nothing gives a height reads 0
    public TraitValue? Held(IRecordContext record) => record.Field(RecordField.HeelHeight) is { } height and not 0 ? TraitValue.Of(height) : null;

    public ITrait? SetTo(TraitValue value) => value is NumberValue { Value: var height } && double.IsFinite(height) ? new Set(this, Floats.Shortest((float)height)) : null;

    private sealed class Set(HeelHeightTrait trait, double height) : ITrait
    {
        private readonly SetField _change = new(RecordField.HeelHeight, height);

        public TraitInfo Info => trait.Info;

        public IReadOnlySet<string>? RecordTypes => trait.RecordTypes;

        public bool AppliesTo(IRecordContext record) => trait.AppliesTo(record);

        public bool IsPresent(IRecordContext record) => record.Field(RecordField.HeelHeight) == height;

        public IEnumerable<Edit> Expand(IRecordContext record) => [new Edit(record.FormKey, _change)];
    }
}
