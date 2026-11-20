// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo.Folders;

/// <summary>object_omod.cpp: the given filters joined by <c>filterConnection</c>, OR by default; none given matches every mod.</summary>
internal sealed partial class ObjectModification : RobCoFolder
{
    private static readonly Dictionary<string, string> FormTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["weapon"] = "WeaponModification",
        ["armor"] = "ArmorModification",
        ["npc"] = "NpcModification",
    };

    public override string Name => "objectModification";

    public override string Switch => "iEnableObjectModificationPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["ArmorModification", "WeaponModification", "NpcModification", "ObjectModification"];

    public override string Filter => "filterByOMod";

    public override IEnumerable<Rule> Read(RobCoLineReader line)
    {
        var text = line.Text;
        // an unknown form type skips the line (object_omod.cpp:60-70)
        if (Types(text) is not { } types)
        {
            return [];
        }
        var nameAll = text.List("filterByNameContainsAnd");
        var nameAny = text.List("filterByNameContainsOr");
        var positive = new[]
        {
            line.Listed(Filter) ? line.Named(Filter) : null,
            nameAll.Count > 0 ? new AllOf([.. nameAll.Select(Contains)]) : null,
            nameAny.Count > 0 ? new AnyOf([.. nameAny.Select(Contains)]) : null,
            line.UnmodelledFilter("filterByPropertiesAnd"),
            line.UnmodelledFilter("filterByPropertiesOr"),
            line.UnmodelledFilter("filterByForms"),
            line.Listed("filterByAttachPoint") ? line.LinksTo("filterByAttachPoint", RecordLink.AttachPoint) : null,
        }.OfType<RuleFilter>().ToList();
        // the last comma-separated item of filterConnection decides
        var and = text.Value("filterConnection")?.Split(',')[^1].Trim().Equals("and", StringComparison.OrdinalIgnoreCase) == true;
        RuleFilter found = positive.Count == 0 ? new AllOf([]) : and ? new AllOf(positive) : new AnyOf(positive);
        var excluded = new[]
        {
            line.Named("filterByOModExcluded"),
            new AnyOf([.. text.List("filterByNameContainsExclude").Select(Contains)]),
            line.UnmodelledFilter("filterByPropertiesExclude"),
        };
        var scan = line.Scan(types, [found], false, excluded);
        var (byTarget, others) = RobCoObjectModProperties.Read(line);
        return
        [
            .. One(scan,
            [
                .. line.UnmodelledActions("changeOModPropertiesFloat", "changeOModPropertiesVP"),
                .. Swaps(line),
                .. line.UnmodelledActions("removeOModPropertiesVP", "removeOModProperties"),
                .. others,
                .. line.Name(caseSensitive: true),
                .. line.UnmodelledActions("changeOModFunctionType"),
                .. line.AttachParentSlots(),
                .. RobCoLinks.Read(line, "setAttachPoint", RecordLink.AttachPoint, keywordType: "AttachPoint"),
            ]),
            // property names resolve by the mod's target, and an NPC's have no keywords (utility.cpp:136-138)
            .. byTarget.Where(t => t.Value.Count > 0).SelectMany(t => One(RuleFilters.All(scan, RuleFilters.Types([t.Key])), t.Value)),
        ];
    }

    private IReadOnlyList<string>? Types(RobCoText text) =>
        text.Squeezed("filterByFormType") is not { } formType ? RecordTypes
        : FormTypes.TryGetValue(formType, out var type) ? [type]
        : null;

    // changeOModPropertiesForm=Plugin|ID=Plugin|ID, the regex's groups resolved untrimmed (object_omod.cpp:273-292, 1420-1460)
    private static IEnumerable<Change> Swaps(RobCoLineReader line) =>
        line.Text.Raw("changeOModPropertiesForm") is { } raw
            ? FormSwaps().Matches(raw)
                .Select(m => (From: RobCoForms.Resolve(m.Groups[1].Value, line.Modlist), To: RobCoForms.Resolve(m.Groups[2].Value, line.Modlist)))
                .Where(s => s.From is not null && s.To is not null)
                .Select(s => (Change)new SwapObjectModPropertyForm(s.From!.Value, s.To!.Value))
            : [];

    [GeneratedRegex(@"([^,]+[ ]*[|][ ]*[a-zA-Z0-9]{1,8})\s*=\s*([^,]+[ ]*[|][ ]*[a-zA-Z0-9]{1,8})", RegexOptions.IgnoreCase)]
    private static partial Regex FormSwaps();

    private static RuleFilter Contains(string text) => new TextMatches(TextSource.Name, TextMatch.Contains, text, TextCase.AsciiInsensitive);
}
