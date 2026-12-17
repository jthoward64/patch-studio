// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Patchers.Kit;

/// <summary>A keyword an armor's mesh shape implies when every term holds.</summary>
/// <param name="Keyword">The keyword's editor ID.</param>
/// <param name="Sex">Whose meshes are measured.</param>
/// <param name="Terms">What must hold.</param>
/// <param name="Requires">What the record must already be; null when anything will do.</param>
/// <param name="Reported">Measured and given in the reason, but not required, such as the other leg's.</param>
/// <param name="Outranked">Keywords that, holding for the same wearer, leave this one unsaid, as a curtain over trousers covers nothing they do not.</param>
public sealed record MeshShapeRule(string Keyword, MaleFemaleGender Sex, IReadOnlyList<MeshShapeTerm> Terms, RecordTest? Requires = null, IReadOnlyList<MeshShapeTerm>? Reported = null, IReadOnlyList<string>? Outranked = null);
