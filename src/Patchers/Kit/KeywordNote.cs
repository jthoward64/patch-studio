// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kit;

/// <summary>What a keyword is called and means, where its editor ID does not say.</summary>
/// <param name="Name">Shown in place of the name taken from the editor ID; null to keep that.</param>
/// <param name="Description">What the keyword marks.</param>
public sealed record KeywordNote(string? Name, string Description);
