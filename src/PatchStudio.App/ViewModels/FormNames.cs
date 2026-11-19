// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Patching;
using PatchStudio.ViewModels.Traits;

namespace PatchStudio.ViewModels;

internal static class FormNames
{
    /// <returns>Each form's name as the record panel shows it; its FormKey when the modlist has no such record.</returns>
    public static Func<FormKey, string> Of(ProjectSession session, IEnumerable<FormKey> forms)
    {
        var names = session.Records.ResolveAmong(forms, session.Records.Kinds)
            .ToDictionary(r => r.Key, r => session.Catalog(r.Value.Kind).Find(r.Key) is { } summary ? LinkChoice.Of(summary) : r.Key.ToString());
        return form => names.GetValueOrDefault(form) ?? form.ToString();
    }
}
