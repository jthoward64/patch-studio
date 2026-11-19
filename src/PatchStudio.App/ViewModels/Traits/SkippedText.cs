// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Traits;

/// <summary>What to say of records a change made by hand was left out on.</summary>
internal static class SkippedText
{
    // how many skipped records are named before saying how many more there are
    private const int Named = 10;

    /// <param name="step">The change.</param>
    /// <param name="name">A record's name, as the user knows it.</param>
    /// <returns>How many were left out, for the section, and which, for the part changed; both null when none were.</returns>
    public static (string? Message, string? On) Of(ManualEditStep step, Func<FormKey, string> name)
    {
        if (step.Skipped.Count == 0)
        {
            return (null, null);
        }
        var named = string.Join(", ", step.Skipped.Take(Named).Select(name));
        var on = step.Skipped.Count > Named ? Formats.Format(Formats.EditSkippedMore, named, step.Skipped.Count - Named) : named;
        return (Formats.Format(Formats.EditSkipped, step.Skipped.Count), Formats.Format(Formats.EditSkippedOn, on));
    }
}
