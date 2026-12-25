// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>misc.cpp: the legacy filters with alternate textures.</summary>
internal sealed class Misc : ScanFolder
{
    public override string Name => "misc";

    public override string Switch => "iEnableMiscPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["MiscItem"];

    public override string Filter => "filterByMiscs";

    protected override IEnumerable<(bool Given, RuleFilter? Group)> OwnGroups(SkyPatcherLineReader line) => [Given(line.ListFilter("filterByAlternateTextures"))];

    protected override IEnumerable<Change> Actions(SkyPatcherLineReader line) =>
    [
        .. line.Set("weight", RecordField.Weight, CNumbers.Stof),
        .. line.Set("value", RecordField.Value, CNumbers.Stoi),
        .. line.Multiply("weightMult", RecordField.Weight, CNumbers.Stof),
        .. line.Multiply("valueMult", RecordField.Value, CNumbers.Stod, SkyPatcherValues.Value),
        .. line.ValueActions("pickUpSound", "putDownSound"),
        .. line.AddKeywords(),
        .. line.RemoveKeywords(),
        .. line.Name(),
        .. line.ValueActions("model", "alternateTexturesClear"),
        .. line.ListActions(Bounds.AlternateTextures),
    ];
}
