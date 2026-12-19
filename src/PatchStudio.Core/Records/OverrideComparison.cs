// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Records;

/// <summary>Whether two versions of a record are the same, apart from how and by which version of the editor they were saved.</summary>
internal sealed class OverrideComparison
{
    private readonly MajorRecord.TranslationMask _mask;
    private readonly int _compressed;

    private OverrideComparison(MajorRecord.TranslationMask mask, int compressed)
    {
        _mask = mask;
        _compressed = compressed;
    }

    public static OverrideComparison For(GameRelease release) => release.ToCategory() switch
    {
        GameCategory.Skyrim => new(
            new SkyrimMajorRecord.TranslationMask(defaultOn: true)
            {
                MajorRecordFlagsRaw = false,
                VersionControl = false,
                FormVersion = false,
                Version2 = false,
                SkyrimMajorRecordFlags = false,
            },
            (int)SkyrimMajorRecord.SkyrimMajorRecordFlag.Compressed),
        GameCategory.Fallout4 => new(
            new Fallout4MajorRecord.TranslationMask(defaultOn: true)
            {
                MajorRecordFlagsRaw = false,
                VersionControl = false,
                FormVersion = false,
                Version2 = false,
                Fallout4MajorRecordFlags = false,
            },
            (int)Fallout4MajorRecord.Fallout4MajorRecordFlag.Compressed),
        _ => throw new NotSupportedException(release.ToString()),
    };

    public bool Same(IMajorRecordGetter a, IMajorRecordGetter b) =>
        ((a.MajorRecordFlagsRaw ^ b.MajorRecordFlagsRaw) & ~_compressed) == 0 && MajorRecordMixIn.Equals(a, b, _mask);
}
