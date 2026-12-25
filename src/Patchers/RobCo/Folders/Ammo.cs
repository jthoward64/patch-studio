// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo.Folders;

/// <summary>object_ammos.cpp: named ammo outright, then a scan by weight and name; keyword filters are never read.</summary>
internal sealed class Ammo : RobCoFolder
{
    public override string Name => "ammo";

    public override string Switch => "iEnableAmmoPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["Ammunition"];

    public override string Filter => "filterByAmmos";

    public override IEnumerable<Rule> Read(RobCoLineReader line)
    {
        var text = line.Text;
        var lessThan = text.Value("filterByWeightLessThan");
        var named = line.Listed(Filter);
        var nameAll = text.List("filterByNameContainsAnd");
        var nameAny = text.List("filterByNameContainsOr");
        // an absent weight filter reads as "none", never empty, so a line without filters matches no ammo (object_ammos.cpp:160)
        var everything = !named && nameAll.Count == 0 && nameAny.Count == 0 && lessThan is { Length: 0 };
        var scan = named && nameAll.Count > 0 && nameAny.Count > 0
            ? null
            : line.Scan(
                RecordTypes,
                [WeightBelow(lessThan), NameGroup(nameAll, nameAny)],
                everything,
                [new AnyOf([.. text.List("filterByNameContainsExclude").Select(Contains)])]);
        return One(line.NamedOrScan(RecordTypes, Filter, scan),
        [
            .. line.Set("attackDamage", RecordField.Damage, CNumbers.Stof),
            .. line.Add("attackDamageToAdd", RecordField.Damage, CNumbers.Stof),
            .. line.Multiply("attackDamageMult", RecordField.Damage, CNumbers.Stof),
            .. line.Set("value", RecordField.Value, CNumbers.Stod, (int.MinValue, int.MaxValue)),
            .. line.Multiply("valueMult", RecordField.Value, CNumbers.Stod, (int.MinValue, int.MaxValue)),
            .. line.UnmodelledActions("ammoCategory"),
            // object_ammos.cpp:310-322
            .. RobCoLinks.Read(line, "setNewProjectile", RecordLink.Projectile, empties: false),
            .. line.AddKeywords("keywordsToAdd"),
            .. line.UnmodelledActions("addToFormList"),
            .. line.Name(),
            .. line.Set("weight", RecordField.Weight, CNumbers.Stof),
        ]);
    }

    private static RuleFilter? WeightBelow(string? value) => value switch
    {
        null or "" => null,
        _ when CNumbers.Stof(value).Value is { } limit => new Negated(new InRange(RecordField.Weight, limit, null)),
        _ => new FrameworkFilter(RobCoFramework.Id, "filterByWeightLessThan", value),
    };

    private static RuleFilter? NameGroup(IReadOnlyList<string> all, IReadOnlyList<string> any) =>
        all.Count == 0 && any.Count == 0
            ? null
            : RuleFilters.All(all.Count > 0 ? new AllOf([.. all.Select(Contains)]) : null, any.Count > 0 ? new AnyOf([.. any.Select(Contains)]) : null);

    private static RuleFilter Contains(string text) => new TextMatches(TextSource.Name, TextMatch.Contains, text, TextCase.AsciiInsensitive);
}
