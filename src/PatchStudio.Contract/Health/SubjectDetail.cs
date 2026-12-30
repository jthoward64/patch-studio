// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract.Health;

/// <summary>What is wrong with one thing a finding is about, listed under it.</summary>
/// <param name="About">One of the finding's subjects.</param>
public closed record SubjectDetail(Subject About);

/// <summary>A form another plugin adds that the record lacks.</summary>
/// <param name="About">The record.</param>
/// <param name="Form">The form.</param>
/// <param name="Plugin">The plugin adding it.</param>
public sealed record EntryDropped(Subject About, FormKey Form, ModKey Plugin) : SubjectDetail(About);

/// <summary>A form another plugin takes out that the record still has.</summary>
/// <param name="About">The record.</param>
/// <param name="Form">The form.</param>
/// <param name="Plugin">The plugin taking it out.</param>
public sealed record EntryKept(Subject About, FormKey Form, ModKey Plugin) : SubjectDetail(About);

/// <summary>The record has the forms it should, with other levels, counts or list settings.</summary>
/// <param name="About">The record.</param>
public sealed record EntriesDiffer(Subject About) : SubjectDetail(About);

/// <summary>A field put back to the base game's value.</summary>
/// <param name="About">The record.</param>
/// <param name="Field">The field.</param>
public sealed record FieldReverted(Subject About, RegressedField Field) : SubjectDetail(About);

/// <summary>A form the record links to that no active plugin gives.</summary>
/// <param name="About">The record.</param>
/// <param name="Target">The form.</param>
public sealed record TargetMissing(Subject About, FormKey Target) : SubjectDetail(About);
