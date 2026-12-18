// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract.Health;

/// <summary>Something a finding is about.</summary>
public closed record Subject;

/// <param name="Plugin">The plugin.</param>
public sealed record PluginSubject(ModKey Plugin) : Subject;

/// <param name="Record">The record.</param>
/// <param name="RecordType">Its type's name, as <see cref="IRecordContext.RecordType"/> gives it.</param>
public sealed record RecordSubject(FormKey Record, string RecordType) : Subject;

/// <param name="Path">Relative to the data folder.</param>
public sealed record FileSubject(string Path) : Subject;

/// <param name="Name">The mod's name in the mod manager.</param>
public sealed record ModSubject(string Name) : Subject;

/// <param name="Layer">The project's layer, by its ID.</param>
public sealed record LayerSubject(string Layer) : Subject;
