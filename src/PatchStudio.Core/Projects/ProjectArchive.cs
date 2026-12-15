// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;
using PatchStudio.Core.Documents;

namespace PatchStudio.Core.Projects;

/// <summary>A project folder packed as one zip, to pass on; it is only ever unpacked into a new folder.</summary>
public static class ProjectArchive
{
    public const string Extension = ".patchstudio.zip";

    /// <summary>Writes the project as a zip holding its folder's files.</summary>
    public static void Export(Project project, string zip)
    {
        var folder = Directory.CreateTempSubdirectory("patchstudio-archive-").FullName;
        try
        {
            ProjectFolder.Save(folder, project);
            AtomicFile.Write(zip, stream => ZipFile.CreateFromDirectory(folder, stream));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>Unpacks the zip into the folder, which must be new or empty, and opens the project there.</summary>
    /// <returns>A problem when the zip holds no project this version can read; <see cref="NotEmpty"/> when the folder holds anything.</returns>
    public static Result<LoadedProject> Import(string zip, string folder)
    {
        if (Directory.Exists(folder) && Directory.EnumerateFileSystemEntries(folder).Any())
        {
            return new NotEmpty(folder);
        }
        try
        {
            ZipFile.ExtractToDirectory(zip, folder);
        }
        catch (InvalidDataException e)
        {
            return new NotWellFormed(zip, e.Message);
        }
        return ProjectFolder.Load(folder);
    }

    /// <summary>The project a zip holds, read without keeping it anywhere, such as to bring some of its layers into another.</summary>
    /// <returns>A problem when the zip holds no project this version can read.</returns>
    public static Result<LoadedProject> Read(string zip)
    {
        var folder = Directory.CreateTempSubdirectory("patchstudio-archive-").FullName;
        try
        {
            return Import(zip, folder);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
