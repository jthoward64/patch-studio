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
    /// <exception cref="ProblemException">A file a layer holds is gone or changed, as <see cref="LayerFiles.Open"/> tells; the zip is as it was.</exception>
    public static void Export(Project project, string zip)
    {
        ArgumentNullException.ThrowIfNull(project);
        using var held = LayerHolds.Of(project);
        var folder = Directory.CreateTempSubdirectory("patchstudio-archive-").FullName;
        try
        {
            ProjectFolder.Write(folder, project with { Saved = new SavedFiles() }, files: false);
            AtomicFile.Write(zip, stream =>
            {
                using var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true);
                foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
                {
                    using var content = File.OpenRead(file);
                    archive.Add(Path.GetRelativePath(folder, file).Replace('\\', '/'), content);
                }
                foreach (var (name, held, files) in project.Layers.DistinctBy(LayerXml.ContentHash).SelectMany(l => l.Held.Select(h => (LayerXml.ContentHash(l), h.Name, h.Files))))
                {
                    foreach (var (path, file) in files.List)
                    {
                        using var content = files.Open(path).Unwrap();
                        archive.Add($"{ProjectFolder.RunsFolder}/{name}/{held}/{path}", content, file.Written);
                    }
                }
            });
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>Unpacks the zip into the folder, which must be new or empty, and opens the project there.</summary>
    /// <returns>A problem when the zip holds no project this version can read; <see cref="NotEmpty"/> when the folder holds anything. The folder is
    /// then as it was, as it is when this throws.</returns>
    public static Result<LoadedProject> Import(string zip, string folder)
    {
        if (!ProjectFolder.Fresh(folder))
        {
            return new NotEmpty(folder);
        }
        var existed = Directory.Exists(folder);
        var opened = false;
        try
        {
            ZipFile.ExtractToDirectory(zip, folder);
            var loaded = ProjectFolder.Load(folder);
            opened = loaded.Problem is null;
            return loaded;
        }
        catch (InvalidDataException e)
        {
            return new NotWellFormed(zip, e.Message);
        }
        finally
        {
            if (!opened)
            {
                Empty(folder, existed);
            }
        }
    }

    // the folder's parent may not be writable, so the zip is not unpacked beside it and moved in
    private static void Empty(string folder, bool existed)
    {
        if (!Directory.Exists(folder))
        {
            return;
        }
        if (!existed)
        {
            Directory.Delete(folder, recursive: true);
            return;
        }
        foreach (var file in Directory.EnumerateFiles(folder))
        {
            File.Delete(file);
        }
        foreach (var inner in Directory.EnumerateDirectories(folder))
        {
            Directory.Delete(inner, recursive: true);
        }
    }

    /// <summary>The project a zip holds, read without keeping it anywhere, such as to bring some of its layers into another.</summary>
    /// <param name="zip">The zip.</param>
    /// <param name="root">Where the files its layers hold are put, which go with the process unless <see cref="LayerHolds"/> are taken and released
    /// first.</param>
    /// <returns>A problem when the zip holds no project this version can read.</returns>
    public static Result<LoadedProject> Read(string zip, string root)
    {
        using var staging = new StagingFolder(root);
        // layers of the same content share its folder
        Dictionary<string, LayerFolder> moved = [];
        LayerFiles Moved(LayerFiles files)
        {
            if (files.Content is not LayerFolder folder)
            {
                return files;
            }
            if (!moved.TryGetValue(folder.Location, out var own))
            {
                moved[folder.Location] = own = LayerFolder.Of(folder.Location, root);
            }
            return new LayerFiles(files.List, own);
        }
        return Import(zip, Path.Combine(staging.Path, "project")).Map(loaded => loaded with
        {
            Project = loaded.Project with { Layers = [.. loaded.Project.Layers.Select(l => l with { Files = Moved(l.Files), State = Moved(l.State) })] },
        });
    }
}
