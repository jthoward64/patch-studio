// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Export;

/// <summary>The plugin the ESP writer writes, converted to Spriggit's text by the user's Spriggit CLI.</summary>
/// <param name="plugin">Writes the plugin.</param>
/// <param name="release">The game, for Spriggit's translation package.</param>
/// <param name="cli">Finds the CLI when the export runs; null when it is not installed.</param>
public sealed class SpriggitWriter(EspWriter plugin, GameRelease release, Func<SpriggitCli?> cli) : IPlacingWriter
{
    public const string Id = "spriggit";

    public WriterInfo Info { get; } = new(Id, Id, CreatesRecords: true);

    public bool CanExpress(Edit edit, IRecordContext target) => plugin.CanExpress(edit, target);

    public WriteResult Write(WriteRequest request) => Place(request).Result;

    public (WriteResult Result, IdRegistry Placed) Place(WriteRequest request)
    {
        if (cli() is not { } spriggit)
        {
            return (new WriteResult([], [new SpriggitMissing()]), IdRegistry.Empty);
        }
        var written = new MemoryFiles();
        var (plugins, placed) = plugin.Place(request with { Output = written });
        // the CLI reads and writes files, so it alone works in a temporary folder
        var staging = Directory.CreateTempSubdirectory("patchstudio-spriggit-").FullName;
        try
        {
            var files = new List<string>();
            var problems = new List<Problem>(plugins.Problems);
            foreach (var file in plugins.Files)
            {
                var (binary, text) = (Path.Combine(staging, file), Path.Combine(staging, "text", file));
                File.WriteAllBytes(binary, written.Read(file)!);
                if (spriggit.Serialize(binary, text, release) is { } failed)
                {
                    problems.Add(failed);
                    continue;
                }
                foreach (var (path, bytes) in Projects.LayerFiles.Read(text))
                {
                    var at = file + "/" + path;
                    request.Output.Write(at, bytes);
                    files.Add(at);
                }
            }
            return (new WriteResult(files, problems), placed);
        }
        finally
        {
            Directory.Delete(staging, recursive: true);
        }
    }
}
