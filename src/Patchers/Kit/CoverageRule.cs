// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Patchers.Kit;

/// <summary>A keyword an armor's coverage implies when every term holds.</summary>
/// <param name="Keyword">The keyword's editor ID.</param>
/// <param name="Sex">Whose meshes are measured.</param>
/// <param name="Terms">What must hold.</param>
/// <param name="Requires">Keywords of which the record must already carry one; empty when none are needed.</param>
/// <param name="Reported">Measured and given in the reason, but not required, such as the other leg's.</param>
public sealed record CoverageRule(string Keyword, MaleFemaleGender Sex, IReadOnlyList<CoverageTerm> Terms, IReadOnlyList<string>? Requires = null, IReadOnlyList<CoverageTerm>? Reported = null);
