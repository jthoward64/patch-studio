// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Flm;

/// <summary>The forms FormList Manipulator adds to form lists from the configs installed.</summary>
/// <remarks>Forms are looked up, by editor ID among others, only when a form list is first expanded, and collections' members then
/// worked out from every record of their types as KID leaves them. The lists' contents are those plugins leave; additions to them by
/// the project or by earlier frameworks are not seen.</remarks>
public sealed class FlmRuntimeLayer : IRuntimeLayer
{
    private readonly FlmConfig _config;
    private readonly IModlistContext _modlist;
    private readonly Lazy<(FlmMembership Membership, IReadOnlyList<Rule> Rules)> _resolved;
    private readonly Lock _gate = new();
    private IRuntimeRecords? _records;
    private (long Version, IReadOnlyDictionary<FormKey, RuntimeEdit[]> Added)? _added;

    internal FlmRuntimeLayer(FlmConfig config, IModlistContext modlist)
    {
        _config = config;
        _modlist = modlist;
        _resolved = new(() => Resolve(config, modlist));
        Info = new(
            "FormList Manipulator (FLM)", new HashSet<Type> { typeof(AddToFormList) },
            new RuntimeStage(ExtenderMessage.SkseDataLoaded, "FormListManipulator.dll", "po3_KeywordItemDistributor.dll"),
            "Forms FormList Manipulator adds to form lists from the _FLM.ini files installed",
            config.Collections.Select(c => FlmFormTypes.RecordType(c.FormType)!).ToHashSet(StringComparer.Ordinal));
    }

    public RuntimeLayerInfo Info { get; }

    public IReadOnlyList<string> Problems => _config.Problems;

    public IReadOnlySet<string> ProblemFiles => _config.ProblemFiles;

    /// <summary>The installed configs as rules, in the order FLM applies them.</summary>
    public IReadOnlyList<Rule> Rules => _resolved.Value.Rules;

    public void Connect(IRuntimeRecords records) => _records = records;

    public IEnumerable<RuntimeEdit> Expand(IRecordContext record) =>
        record.RecordType == "FormList" && _config.Entries.Count > 0 && Added().TryGetValue(record.FormKey, out var added) ? added : [];

    // additions never override one another
    public IEnumerable<RuleMatch> Matches(IRecordContext record) =>
        Expand(record).GroupBy(e => e.Source).Select(g => new RuleMatch(g.Key, [.. g.Select(e => new MatchedChange(e.Edit.Change))]));

    private static (FlmMembership, IReadOnlyList<Rule>) Resolve(FlmConfig config, IModlistContext modlist)
    {
        var collections = FlmCollections.Resolve(config.Collections, modlist);
        return (new FlmMembership(collections), FlmRules.Resolve(config, collections, modlist));
    }

    // worked out again when any record's Edits change, since collections' members may then differ
    private IReadOnlyDictionary<FormKey, RuntimeEdit[]> Added()
    {
        var version = _records?.Version ?? 0;
        lock (_gate)
        {
            if (_added is not { } cached || cached.Version != version)
            {
                var (membership, rules) = _resolved.Value;
                var members = _records is null ? new Dictionary<string, IReadOnlyList<FormKey>>() : membership.Members(_records);
                _added = cached = (version, FlmSimulation.Run(rules, _modlist, members));
            }
            return cached.Added;
        }
    }
}
