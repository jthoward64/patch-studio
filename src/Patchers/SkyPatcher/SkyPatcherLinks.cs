// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.SkyPatcher;

/// <summary>Keys that set a field holding one form, read as <see cref="SetLink"/>.</summary>
internal static class SkyPatcherLinks
{
    /// <summary>
    /// <c>null</c> empties the field and a form of the type sets it (cell.cpp:521-545, location.cpp:326-335); any
    /// other form, or none, does nothing.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="key">The key setting the field.</param>
    /// <param name="link">The field.</param>
    /// <param name="empties">Whether <c>null</c> is known to empty the field; when not, such a line is carried as written.</param>
    public static IEnumerable<Change> Read(SkyPatcherLineReader line, string key, RecordLink link, bool empties = true)
    {
        if (line.Text.Value(key) is not { } value)
        {
            return [];
        }
        if (IsNull(value))
        {
            return empties ? [new SetLink(link, null)] : [new FrameworkAction(SkyPatcherLineReader.Framework, key, value)];
        }
        if (!value.Contains('|', StringComparison.Ordinal))
        {
            // an editor ID resolves through the game's editor ID map, which the load order does not show
            return [new FrameworkAction(SkyPatcherLineReader.Framework, key, value)];
        }
        if (SkyPatcherForms.Resolve(value, line.Modlist) is not { } form)
        {
            return [];
        }
        return (RecordLinks.Takes(link) is { } type ? line.Modlist.IsRecordType(form, type) : null) switch
        {
            true => [new SetLink(link, form)],
            false => [],
            null => [new FrameworkAction(SkyPatcherLineReader.Framework, key, value)],
        };
    }

    // utility.cpp:288-291, on a value already trimmed
    private static bool IsNull(string value) => value.Equals("null", StringComparison.OrdinalIgnoreCase);
}
