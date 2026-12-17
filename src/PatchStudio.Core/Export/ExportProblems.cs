// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Export;

/// <summary>Edits on a record the load order no longer has.</summary>
public sealed record RecordNotFound(FormKey Record) : Problem;

/// <summary>Edits on a record of a type a plugin cannot override.</summary>
/// <param name="Record">The record.</param>
/// <param name="RecordType">As <see cref="IRecordContext.RecordType"/> names it.</param>
public sealed record CannotOverride(FormKey Record, string RecordType) : Problem;

/// <summary>A link to a record the project created that is not there, so the link is cleared.</summary>
public sealed record LinkCleared(FormKey Record) : Problem;

/// <summary>Output that would replace a file or folder PatchStudio did not write, so it is not written.</summary>
/// <param name="Path">Relative to the output folder.</param>
public sealed record NotOurs(string Path) : Problem;

/// <summary>A folder export refused because the folder holds files no export wrote, as <see cref="Modlists.ExportedMods.Foreign"/> tells.</summary>
/// <param name="Folder">The folder.</param>
public sealed record ForeignFolder(string Folder) : Problem;

/// <summary>A plugin that could not be written as Spriggit text, so it is left out.</summary>
/// <param name="Plugin">Its file name.</param>
/// <param name="Error">Why.</param>
public sealed record SpriggitFailed(string Plugin, string Error) : Problem;

/// <summary>An Edit the export leaves out, and why.</summary>
public sealed record Unexpressible(Edit Edit, UnexpressedCause Cause) : Problem;

/// <summary>An Edit on or naming a record the project creates, which only a plugin export writes.</summary>
public sealed record NeedsPlugin(Edit Edit) : Problem;

/// <summary>A problem a writer reported.</summary>
public sealed record FromWriter(WriterInfo Writer, Problem Problem) : Problem;

/// <summary>A writer that threw.</summary>
/// <param name="Writer">The writer.</param>
/// <param name="Error">What it threw.</param>
public sealed record WriterFailed(WriterInfo Writer, Problem Error) : Problem;
