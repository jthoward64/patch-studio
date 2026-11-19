// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Import;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>What taking installed rules into a project would do, over the records as the load order leaves them.</summary>
/// <param name="records">The session's records.</param>
/// <param name="modlist">The modlist.</param>
/// <param name="patchers">The patchers opened now.</param>
internal sealed class RuleIntake(SessionRecords records, ModlistContext modlist, Func<PatcherSessions> patchers)
{
    /// <summary>The actions taking the files in, an added keyword that a Trait adds alone on every record its rule matches becoming that Trait.</summary>
    public IReadOnlyList<ProjectAction> ImportActions(IReadOnlyList<RuleFile> files)
    {
        var promotion = new TraitPromotion(patchers());
        records.Resolve(files.SelectMany(f => f.Rules).SelectMany(r => RuleScope.Forms(r.Filter) ?? Enumerable.Empty<FormKey>()));
        return RuleImport.Actions(files, rule => promotion.Promote(rule, Matched(rule)));
    }

    /// <summary>How many records the rule matches as the load order leaves them.</summary>
    public int Matching(Rule rule)
    {
        records.Resolve(RuleScope.Forms(rule.Filter) ?? Enumerable.Empty<FormKey>());
        return Matched(rule).Count;
    }

    /// <summary>How many Edits the file's rules make on the modlist as the project's own rules.</summary>
    public int EditsOf(RuleFile file)
    {
        var actions = file.Rules.Select(r => (ProjectAction)new AddRule(r)).ToList();
        records.Resolve(actions.SelectMany(ActionTargets.Of));
        return ProjectReplay.Replay(actions, patchers(), records.Known, modlist, records.Of).Edits.Count;
    }

    // the records a rule matches as the load order leaves them
    private List<IRecordContext> Matched(Rule rule)
    {
        var match = rule.Filter.Compile(modlist);
        bool Matches(IRecordContext r) => match(EffectiveContext.From(r, modlist)) == true;
        if (RuleScope.Forms(rule.Filter) is { } forms)
        {
            return [.. forms.Select(records.Known).OfType<IRecordContext>().Where(Matches)];
        }
        return [.. (RuleScope.RecordTypes(rule.Filter) ?? new HashSet<string>()).SelectMany(records.Of).Where(Matches)];
    }
}
