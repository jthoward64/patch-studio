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
    /// <param name="recordType">The type of form the field takes.</param>
    public static IEnumerable<Change> Read(SkyPatcherLineReader line, string key, RecordLink link, string recordType)
    {
        if (line.Text.Value(key) is not { } value)
        {
            return [];
        }
        if (IsNull(value))
        {
            return [new SetLink(link, null)];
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
        return line.Modlist.IsRecordType(form, recordType) switch
        {
            true => [new SetLink(link, form)],
            false => [],
            null => [new FrameworkAction(SkyPatcherLineReader.Framework, key, value)],
        };
    }

    // utility.cpp:288-291, on a value already trimmed
    private static bool IsNull(string value) => value.Equals("null", StringComparison.OrdinalIgnoreCase);
}
