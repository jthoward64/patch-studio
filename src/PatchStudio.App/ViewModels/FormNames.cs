// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Patching;
using PatchStudio.ViewModels.Traits;

namespace PatchStudio.ViewModels;

internal static class FormNames
{
    /// <returns>Each form's name as the record panel shows it; its FormKey when neither the modlist nor the project has such a record.</returns>
    public static Func<FormKey, string> Of(ProjectSession session, IEnumerable<FormKey> forms)
    {
        var names = FormKinds.Of(session, [.. forms])
            .ToDictionary(r => r.Key, r => session.Catalog(r.Value).Find(r.Key) is { } summary ? LinkChoice.Of(summary) : r.Key.ToString());
        return form => names.GetValueOrDefault(form) ?? form.ToString();
    }
}
