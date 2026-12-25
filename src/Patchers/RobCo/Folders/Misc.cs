// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo.Folders;

/// <summary>object_misc.cpp: named items outright, then a scan by components and keywords; it never matches every item.</summary>
internal sealed class Misc : RobCoFolder
{
    public override string Name => "misc";

    public override string Switch => "iEnableMiscPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["MiscItem"];

    public override string Filter => "filterByMiscs";

    public override IEnumerable<Rule> Read(RobCoLineReader line)
    {
        // both component keys read as "none" when absent, so the scan always runs and match-all is unreachable (object_misc.cpp:73-75, 167-169)
        var scan = line.Scan(
            RecordTypes,
            [line.UnmodelledFilter("filterByHasComponent"), line.UnmodelledFilter("filterByHasNoComponent"), line.KeywordGroup("filterByKeywords", "filterByKeywordsOr")],
            false,
            [line.AnyKeyword("filterByKeywordsExcluded")]);
        return One(line.NamedOrScan(RecordTypes, Filter, scan),
        [
            .. line.Set("weight", RecordField.Weight, CNumbers.Stof),
            .. line.Multiply("weightMultiply", RecordField.Weight, CNumbers.Stof),
            .. line.Set("value", RecordField.Value, CNumbers.Stod, (int.MinValue, int.MaxValue)),
            .. line.Multiply("valueMult", RecordField.Value, CNumbers.Stod, (int.MinValue, int.MaxValue)),
            .. line.Name(),
            .. line.AddKeywords("keywordsToAdd"),
            .. line.RemoveKeywords("keywordsToRemove"),
        ]);
    }
}
