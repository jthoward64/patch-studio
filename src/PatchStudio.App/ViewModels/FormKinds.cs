// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;

namespace PatchStudio.ViewModels;

internal static class FormKinds
{
    /// <returns>The type of each form found in the modlist or created by the project; one found in neither is left out.</returns>
    public static Dictionary<FormKey, RecordKind> Of(ProjectSession session, IReadOnlyCollection<FormKey> forms)
    {
        var kinds = session.Records.ResolveAmong(forms, session.Records.Kinds).ToDictionary(r => r.Key, r => r.Value.Kind);
        foreach (var created in ProjectRecords.Created(session.Project.Actions).Where(c => forms.Contains(c.Record)))
        {
            if (session.Records.FindKind(created.RecordType) is { } kind)
            {
                kinds.TryAdd(created.Record, kind);
            }
        }
        return kinds;
    }
}
