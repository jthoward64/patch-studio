// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Spid;

/// <summary>The keywords and items Spell Perk Item Distributor gives NPCs from the _DISTR.ini files installed.</summary>
/// <remarks>SPID patches an actor's base when the actor loads, so what is decided per actor (chance, actor and location filters, count
/// ranges, skills, the leveled and dead traits) is not simulated; the other types it distributes are carried as written.</remarks>
public sealed class SpidRuntimeLayer : IRuntimeLayer
{
    private static readonly FormKey Player = new(ModKey.FromFileName("Skyrim.esm"), 0x000007);

    private readonly SpidConfig _config;
    private readonly IModlistContext _modlist;
    private readonly bool _editorIds;
    private readonly Lazy<SpidPlan> _plan;
    private readonly Lock _gate = new();
    private IRuntimeRecords? _records;
    private (long Version, SpidMatcher Matcher)? _matcher;

    internal SpidRuntimeLayer(SpidConfig config, IModlistContext modlist)
    {
        _config = config;
        _modlist = modlist;
        _editorIds = modlist.FileExists("SKSE/Plugins/po3_Tweaks.dll");
        _plan = new(() => SpidPlan.Make(config, modlist));
    }

    public RuntimeLayerInfo Info { get; } = new(
        "Spell Perk Item Distributor (SPID)", new HashSet<Type> { typeof(AddKeyword), typeof(DistributeItem) },
        new RuntimeStage(ExtenderMessage.SkseActorLoad, "po3_SpellPerkItemDistributor.dll"),
        "Keywords and items Spell Perk Item Distributor gives NPCs from the _DISTR.ini files installed", new HashSet<string>(StringComparer.Ordinal) { "Race" });

    public IReadOnlyList<string> Problems => _config.Problems;

    /// <summary>The installed entries as rules, in the order SPID distributes them.</summary>
    internal IReadOnlyList<Rule> Rules => _plan.Value.Rules;

    public void Connect(IRuntimeRecords records) => _records = records;

    public IEnumerable<RuntimeEdit> Expand(IRecordContext record)
    {
        if (record.RecordType != "Npc" || _config.Entries.Count == 0 || record.FormKey == Player || record.Record.IsDeleted)
        {
            return [];
        }
        var plan = _plan.Value;
        var run = new RuleRun(record, _modlist);
        var npc = Matcher().For(run.Current);
        // each keyword is the NPC's at once, so later keyword lines and the item lines see it
        foreach (var node in plan.Keywords)
        {
            if (npc.HasKeyword(node.EditorId) || Excluded(plan, npc, node.Keyword))
            {
                continue;
            }
            if (node.Lines.FirstOrDefault(l => npc.Matches(l) == true) is { } line)
            {
                run.Apply([line.Change], line.Entry.Source);
                npc.Gained(node.EditorId);
            }
        }
        foreach (var line in plan.Items.Where(l => npc.Matches(l) == true))
        {
            run.Apply([line.Change], line.Entry.Source);
        }
        return [.. run.Edits()];
    }

    // a keyword is skipped when the NPC has another form of a group holding it
    private bool Excluded(SpidPlan plan, SpidNpc npc, KeywordRef keyword) =>
        keyword is KeywordForm form && plan.Partners.TryGetValue(form.FormKey, out var partners)
        && partners.Any(m => _modlist.KeywordEditorId(m) is { } id ? npc.HasKeyword(id) : npc.Has(m) == true);

    // races as the frameworks before SPID leave them, read again when any record's Edits change
    private SpidMatcher Matcher()
    {
        var version = _records?.Version ?? 0;
        lock (_gate)
        {
            if (_matcher is not { } cached || cached.Version != version)
            {
                var races = _records?.All("Race").ToDictionary(r => r.FormKey) ?? [];
                _matcher = cached = (version, new SpidMatcher(_modlist, races, _editorIds));
            }
            return cached.Matcher;
        }
    }
}
