// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <param name="Name">Unique within the patcher; qualified as <c>patcherId:name</c> elsewhere.</param>
/// <param name="DisplayName">What the user sees.</param>
/// <param name="Description">What applying it means.</param>
/// <param name="Category">Groups Traits in the UI, such as a slot or a material.</param>
/// <param name="ExclusiveGroup">Traits sharing a group exclude each other on one record.</param>
/// <param name="Icon">Shown beside its name.</param>
/// <param name="Group">The framework or mod it serves, by short name such as <c>SLA</c>, which exports keep apart; null for its patcher's.</param>
/// <param name="GroupName">The full name of <paramref name="Group"/>, shown where it is not an identifier; null when <paramref name="Group"/> is not short.</param>
/// <param name="Section">Divides its <paramref name="Category"/> into named parts, such as a garment or a body area; null for none.</param>
/// <param name="Missing">The mod it needs that the load order lacks, by name, offered as <see cref="IModlistContext.OffersMissing"/> asks; null when installed.</param>
/// <param name="Region">The part of the body its <paramref name="Section"/> belongs to, such as the top, which groups sections of a category; null for none.</param>
public sealed record TraitInfo(
    string Name, string DisplayName, string? Description = null, string? Category = null, string? ExclusiveGroup = null, PreviewIcon? Icon = null,
    string? Group = null, string? Missing = null, string? GroupName = null, string? Section = null, string? Region = null);
