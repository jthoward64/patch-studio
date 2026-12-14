// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>What reading a section's rules needs.</summary>
/// <param name="RecordType">The signature of the records the section sorts, or <see cref="CsPath.AnyType"/>.</param>
/// <param name="Settings">Its plugin's settings by name; null for a mod's own rule file, which has none to read.</param>
/// <param name="Targets">Where the records actions name are found.</param>
internal sealed record CsReading(string RecordType, IReadOnlyDictionary<string, CsSetting>? Settings, CsTargets Targets)
{
    /// <summary>The signatures of the records the section may sort.</summary>
    public IEnumerable<string> Signatures => RecordType == CsPath.AnyType ? CsRecordTypes.All : [RecordType];
}
