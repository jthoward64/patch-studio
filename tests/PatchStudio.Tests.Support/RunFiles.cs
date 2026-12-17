// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using PatchStudio.Core.Export;
using PatchStudio.Core.Projects;

namespace PatchStudio.Tests.Support;

/// <summary>The files of layers a run made.</summary>
public static class RunFiles
{
    /// <summary>Files as a run leaves them, taken into a layer's folder of their own.</summary>
    /// <param name="root">Where layers' folders are made.</param>
    /// <param name="files">Each file's path in the data folder and text.</param>
    public static LayerFiles Made(string root, params (string Path, string Text)[] files)
    {
        var folder = LayerFolder.In(root);
        var written = folder.Beside("written");
        Dictionary<string, WrittenFile> paths = [];
        foreach (var (path, text) in files)
        {
            paths[path] = new WrittenFile(Path.Combine(written, paths.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            File.WriteAllText(paths[path].Real, text);
        }
        return LayerFiles.Take(paths, written, folder);
    }

    /// <summary>What a run writing the files gives a new layer.</summary>
    public static GeneratedStep Step(LayerFiles files) =>
        new("Tool", EspWriter.Id, new LayerRun("x:tool", "1", new Dictionary<string, object>(), DateTimeOffset.UnixEpoch), []) { Files = files };

    /// <summary>Every file's text by its path.</summary>
    public static IReadOnlyDictionary<string, string> Texts(this LayerFiles files) => files.List.Keys.ToDictionary(p => p, p =>
    {
        using var reader = new StreamReader(files.Open(p).Unwrap(), Encoding.UTF8);
        return reader.ReadToEnd();
    });
}
