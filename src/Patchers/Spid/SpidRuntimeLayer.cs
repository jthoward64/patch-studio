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
        _editorIds = modlist.FileExists(Po3Tweaks.Path);
        _plan = new(() => SpidPlan.Make(config, modlist));
    }

    public RuntimeLayerInfo Info { get; } = new(
        "Spell Perk Item Distributor (SPID)", new HashSet<Type> { typeof(AddKeyword), typeof(DistributeItem), typeof(AddEntry), typeof(SetLink) },
        new RuntimeStage(ExtenderMessage.SkseActorLoad, "po3_SpellPerkItemDistributor.dll"),
        "Keywords and items Spell Perk Item Distributor gives NPCs from the _DISTR.ini files installed", new HashSet<string>(StringComparer.Ordinal) { "Race" });

    public IReadOnlyList<string> Problems => _config.Problems;

    public IReadOnlySet<string> ProblemFiles => _config.ProblemFiles;

    /// <summary>The installed entries as rules, in the order SPID distributes them.</summary>
    public IReadOnlyList<Rule> Rules => _plan.Value.Rules;

    public void Connect(IRuntimeRecords records) => _records = records;

    public IEnumerable<RuntimeEdit> Expand(IRecordContext record) => Run(record)?.Edits() ?? [];

    public IEnumerable<RuleMatch> Matches(IRecordContext record) => Run(record)?.Matches ?? [];

    private RuleRun? Run(IRecordContext record)
    {
        if (record.RecordType != "Npc" || _config.Entries.Count == 0 || record.FormKey == Player || record.Record.IsDeleted)
        {
            return null;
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
        // each type's lines see the NPC as the types before leave it, and its results apply after them all
        foreach (var lines in plan.Resolved.Where(r => r.Change is not (AddKeyword or FrameworkAction)).GroupBy(r => r.Type).OrderBy(g => g.Key))
        {
            foreach (var line in Passing(lines.Key, [.. lines], npc, plan))
            {
                run.Apply([line.Change], line.Entry.Source);
            }
            npc.Changed();
        }
        return run;
    }

    // items and packages: every passing line; skin and outfits: the first passing line that changes it, an outfit only on an NPC with
    // one; the rest: the first passing line for each form the NPC lacks (Distribute.h:50-161)
    private static List<SpidResolved> Passing(SpidType type, List<SpidResolved> lines, SpidNpc npc, SpidPlan plan)
    {
        List<SpidResolved> passing = [];
        var decided = new HashSet<Change>();
        foreach (var line in lines)
        {
            if (type is SpidType.Skin or SpidType.SleepOutfit or SpidType.Outfit)
            {
                if (type == SpidType.Outfit && npc.Holds(new SetLink(RecordLink.DefaultOutfit, null)))
                {
                    return [];
                }
                if (!npc.Holds(line.Change) && npc.Matches(line) == true)
                {
                    return [line];
                }
                continue;
            }
            if (type is not (SpidType.Item or SpidType.Package) && (decided.Contains(line.Change) || npc.Holds(line.Change) || Excluded(plan, npc, line.Change)))
            {
                continue;
            }
            if (npc.Matches(line) == true)
            {
                passing.Add(line);
                decided.Add(line.Change);
            }
        }
        return passing;
    }

    // a form is skipped when the NPC has another form of a group holding it
    private static bool Excluded(SpidPlan plan, SpidNpc npc, Change change) =>
        change is AddEntry add && plan.Partners.TryGetValue(add.Form, out var partners) && partners.Any(m => npc.Has(m) == true);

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
