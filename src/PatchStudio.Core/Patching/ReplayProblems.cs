// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Core.Patching;

/// <param name="Recipe">Its qualified name.</param>
public sealed record RecipeMissing(string Recipe) : Problem;

/// <param name="Trait">Its qualified name.</param>
public sealed record TraitMissing(string Trait) : Problem;

/// <summary>A record the project names that the modlist no longer has.</summary>
public sealed record RecordGone(FormKey Record) : Problem;

/// <summary>A rule that names no records or record types, so it is left out.</summary>
public sealed record RuleWithoutTargets : Problem;

/// <summary>A record the project created whose type cannot stand in a plugin of its own.</summary>
/// <param name="Record">The record.</param>
/// <param name="EditorId">The editor ID the user gave it.</param>
/// <param name="RecordType">As <see cref="IRecordContext.RecordType"/> names it.</param>
public sealed record CannotCreate(FormKey Record, string? EditorId, string RecordType) : Problem;
