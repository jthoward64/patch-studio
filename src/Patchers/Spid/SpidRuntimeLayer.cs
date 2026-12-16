// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Spid;

/// <summary>The keywords and items Spell Perk Item Distributor gives NPCs from the _DISTR.ini files installed.</summary>
/// <remarks>SPID patches an actor's base when the actor loads, so what is decided per actor (chance, actor and location filters, count
/// ranges, skills and actor values, the leveled and dead traits) is not simulated; the other types it distributes are carried as written.</remarks>
public sealed class SpidRuntimeLayer : RuleRunLayer
{
    private readonly SpidConfig _config;
    private readonly IModlistContext _modlist;
    private readonly Lazy<SpidPlan> _plan;
    // races as the frameworks before SPID leave them
    private readonly RuntimeRead<SpidMatcher> _matcher;

    internal SpidRuntimeLayer(SpidConfig config, IModlistContext modlist)
    {
        _config = config;
        _modlist = modlist;
        _plan = new(() => SpidPlan.Make(config, modlist));
        _matcher = new(records => new SpidMatcher(modlist, records?.All("Race").ToDictionary(r => r.FormKey) ?? [], config.Game, records));
        Info = SpidFramework.Identity.Layer(
            new HashSet<Type> { typeof(AddKeyword), typeof(DistributeItem), typeof(AddEntry), typeof(SetLink) },
            config.Game.Stage, Strings.LayerDescription, new HashSet<string>(StringComparer.Ordinal) { "Race", "FormList" }, new HashSet<string>(StringComparer.Ordinal) { "Npc" },
            new HashSet<string>(StringComparer.Ordinal) { "Npc" });
    }

    public override RuntimeLayerInfo Info { get; }

    public override IReadOnlyList<string> Problems => _config.Problems;

    public override IReadOnlySet<string> ProblemFiles => _config.ProblemFiles;

    /// <summary>The installed entries as rules, in the order SPID distributes them.</summary>
    public override IReadOnlyList<Rule> Rules => _plan.Value.Rules;

    /// <summary>The factions, races and classes of each entry's form filters and the keywords its string filters name, excluded ones left out.</summary>
    public override IEnumerable<NpcGroup> NpcGroups => _plan.Value.Resolved.SelectMany(r => Groups(r).Distinct());

    private IEnumerable<NpcGroup> Groups(SpidResolved resolved)
    {
        foreach (var form in resolved.All.Concat(resolved.Match))
        {
            if (Enum.TryParse<NpcGroupKind>(form.Type, out var kind) && kind != NpcGroupKind.Keyword)
            {
                yield return new NpcGroup(kind, form.Form);
            }
        }
        foreach (var text in resolved.Entry.Strings.All.Concat(resolved.Entry.Strings.Match))
        {
            if (_modlist.FindKeyword(text) is { } keyword)
            {
                yield return new NpcGroup(NpcGroupKind.Keyword, keyword);
            }
        }
    }

    public override void Connect(IRuntimeRecords records) => _matcher.Connect(records);

    protected override bool Leaves(string recordType) => recordType != "Npc";

    protected override RuleRun? Run(IRecordContext record)
    {
        if (record.RecordType != "Npc" || _config.Entries.Count == 0 || record.FormKey == _config.Game.Player || record.Record.IsDeleted)
        {
            return null;
        }
        var plan = _plan.Value;
        var run = new RuleRun(record, _modlist);
        var npc = _matcher.Value.For(run.Current);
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
        foreach (var (type, lines) in plan.ByType)
        {
            foreach (var line in Passing(type, lines, npc, plan, _config.Game))
            {
                run.Apply([line.Change], line.Entry.Source);
            }
            npc.Changed();
        }
        return run;
    }

    // items and packages: every passing line; skin and outfits: the first passing line that changes it, an outfit only on an NPC with one
    // where the build asks that; the rest: the first passing line for each form the NPC lacks (Distribute.h:50-161)
    private static List<SpidResolved> Passing(SpidType type, IReadOnlyList<SpidResolved> lines, SpidNpc npc, SpidPlan plan, SpidGame game)
    {
        List<SpidResolved> passing = [];
        var decided = new HashSet<Change>();
        foreach (var line in lines)
        {
            if (type is SpidType.Skin or SpidType.SleepOutfit or SpidType.Outfit)
            {
                if (type == SpidType.Outfit && game.OutfitNeedsDefault && npc.Holds(new SetLink(RecordLink.DefaultOutfit, null)))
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
}
