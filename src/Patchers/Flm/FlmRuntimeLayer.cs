// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Flm;

/// <summary>The forms FormList Manipulator adds to form lists from the configs installed.</summary>
/// <remarks>Forms are looked up, by editor ID among others, only when a form list is first expanded, and collections' members then
/// worked out from every record of their types as KID leaves them. The lists added to and copied hold what the plugins, the project and
/// earlier frameworks leave in them.</remarks>
public sealed class FlmRuntimeLayer : IRuntimeLayer
{
    private readonly FlmConfig _config;
    private readonly Lazy<(FlmCollections Collections, FlmMembership Membership, IReadOnlyList<Rule> Rules)> _resolved;
    // collections' members may differ whenever any record's Edits change
    private readonly RuntimeRead<IReadOnlyDictionary<FormKey, RuntimeEdit[]>> _added;

    internal FlmRuntimeLayer(FlmConfig config, IModlistContext modlist)
    {
        _config = config;
        _resolved = new(() => Resolve(config, modlist));
        var copies = FlmRules.CopiesLists(config);
        _added = new(records =>
        {
            var (collections, membership, rules) = _resolved.Value;
            if (copies && records is not null)
            {
                rules = FlmRules.Resolve(config, collections, modlist, records);
            }
            return FlmSimulation.Run(rules, modlist, records is null ? new Dictionary<string, IReadOnlyList<FormKey>>() : membership.Members(records), records);
        });
        Info = FlmFramework.Identity.Layer(
            new HashSet<Type> { typeof(AddToFormList) },
            new RuntimeStage(ExtenderMessage.SkseDataLoaded, "FormListManipulator.dll", "po3_KeywordItemDistributor.dll"),
            Strings.LayerDescription,
            config.Collections.Select(c => FlmFormTypes.RecordType(c.FormType)!).Append("FormList").ToHashSet(StringComparer.Ordinal),
            new HashSet<string>(StringComparer.Ordinal) { "FormList" },
            new HashSet<string>(StringComparer.Ordinal) { "FormList" });
    }

    public RuntimeLayerInfo Info { get; }

    public IReadOnlyList<UnreadLines> Problems => _config.Problems;

    /// <summary>The installed configs as rules, in the order FLM applies them, a list copied as the plugins leave it.</summary>
    public IReadOnlyList<Rule> Rules => _resolved.Value.Rules;

    public void Connect(IRuntimeRecords records) => _added.Connect(records);

    public IEnumerable<RuntimeEdit> Expand(IRecordContext record) =>
        record.RecordType == "FormList" && _config.Entries.Count > 0 && _added.Value.TryGetValue(record.FormKey, out var added) ? added : [];

    // FLM adds only to form lists
    public bool ExpandsAsBefore(IRuntimeLayer before, IRecordContext record, RuntimeOutcome expanded) => record.RecordType != "FormList";

    // additions never override one another
    public IEnumerable<RuleMatch> Matches(IRecordContext record) =>
        Expand(record).GroupBy(e => e.Source).Select(g => new RuleMatch(g.Key, [.. g.Select(e => new MatchedChange(e.Edit.Change))]));

    private static (FlmCollections, FlmMembership, IReadOnlyList<Rule>) Resolve(FlmConfig config, IModlistContext modlist)
    {
        var collections = FlmCollections.Resolve(config.Collections, modlist);
        return (collections, FlmMembership.For(modlist, collections), FlmRules.Resolve(config, collections, modlist));
    }
}
