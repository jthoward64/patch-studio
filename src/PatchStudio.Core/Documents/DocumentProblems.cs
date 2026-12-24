// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Documents;

/// <param name="Path">The file.</param>
/// <param name="Message">What the XML reader says is wrong.</param>
public sealed record NotWellFormed(string Path, string Message) : Problem;

/// <param name="Path">The file.</param>
/// <param name="Expected">The root element this format has.</param>
/// <param name="Found">The file's root element.</param>
public sealed record WrongRoot(string Path, string Expected, string Found) : Problem;

/// <param name="Path">The file.</param>
public sealed record NoVersion(string Path) : Problem;

/// <param name="Path">The file.</param>
/// <param name="Line">The line of the first part that is wrong, from 1; 0 when not known.</param>
/// <param name="Column">Where on that line it starts, from 1.</param>
/// <param name="Message">What the schema validator says is wrong.</param>
public sealed record FailsSchema(string Path, int Line, int Column, string Message) : Problem;

/// <summary>A file a newer PatchStudio wrote, which this one does not overwrite.</summary>
/// <param name="Path">The file.</param>
public sealed record WrittenByNewer(string Path) : Problem;

/// <summary>A folder holding no project.</summary>
public sealed record NotAProject(string Path) : Problem;

/// <summary>A folder a project was to be written into holds other files.</summary>
public sealed record NotEmpty(string Path) : Problem;

/// <summary>A project's folder that no longer holds it, moved or deleted since it was opened.</summary>
public sealed record ProjectFolderGone(string Path) : Problem;

/// <summary>A project's file that something else, such as another window, has written since this session last read or wrote it.</summary>
/// <param name="Path">The first such file.</param>
public sealed record ProjectFilesChanged(string Path) : Problem;

/// <summary>A file that is the right format but missing or garbling part of its content.</summary>
/// <param name="Path">The file.</param>
/// <param name="Part">What could not be read.</param>
public sealed record UnreadablePart(string Path, DocumentPart Part) : Problem;

public enum DocumentPart
{
    ProjectModlist,
    ProjectAction,
    ProjectLayer,
    Modlist,
}
