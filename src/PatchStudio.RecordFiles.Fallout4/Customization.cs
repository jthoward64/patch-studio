// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Serialization.Customizations;

namespace PatchStudio.RecordFiles.Fallout4;

/// <summary>A file per record, without the bookkeeping a record's content does not need.</summary>
public sealed class Customization : ICustomize
{
    public void Customize(ICustomizationBuilder builder) => builder.OmitLastModifiedData().OmitTimestampData().OmitUnknownGroupData().FilePerRecord();
}
