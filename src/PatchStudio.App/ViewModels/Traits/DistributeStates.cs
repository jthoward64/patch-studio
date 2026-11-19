// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Traits;

internal static class DistributeStates
{
    /// <summary>Where the records are given by the project's rules and where records of their type can go.</summary>
    public static DistributeState Of(ProjectSession session, RecordKind kind, IReadOnlyList<IRecordContext> records)
    {
        var places = Distributables.Places(session.Modlist.Release, kind);
        if (places.Count == 0)
        {
            return DistributeState.None;
        }
        var keys = records.Select(r => r.FormKey).ToList();
        var given = Distributions.Of(ProjectReplay.Rules(session.Project.Actions), keys.ToHashSet());
        var forms = given.Select(g => g.Target.Group?.Form ?? g.Target.Into!.Value).Distinct().ToList();
        var names = FormNames.Of(session, forms);
        var types = session.Records.ResolveAmong(forms, session.Records.Kinds).ToDictionary(r => r.Key, r => r.Value.Kind.Name);
        var game = session.Modlist.Release.ToCategory();
        return new DistributeState(kind.Name, keys, places, given, t => DistributeText.Target(t, names, f => types.GetValueOrDefault(f), game));
    }
}
