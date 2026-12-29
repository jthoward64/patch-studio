// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.BodySlide;

/// <summary>Which of the outfits that write one file is wanted, each part narrowing what the one before leaves.</summary>
/// <param name="Body">Only those for this body, and only files with one; null for any.</param>
/// <param name="Physics">Of a mod's outfits, those with physics or those without, where they differ in it; null for either.</param>
/// <param name="ModOrder">Of several left, those of the mod that wins over the others.</param>
public sealed record TieRule(BodyType? Body, bool? Physics, bool ModOrder);
