// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Export;

/// <summary>The plugin the ESP writer writes, converted to Spriggit's text by the user's Spriggit CLI.</summary>
/// <param name="plugin">Writes the plugin.</param>
/// <param name="release">The game, for Spriggit's translation package.</param>
/// <param name="cli">Finds the CLI when the export runs; null when it is not installed.</param>
public sealed class SpriggitWriter(EspWriter plugin, GameRelease release, Func<SpriggitCli?> cli) : IWriter
{
    public const string Id = "spriggit";

    public WriterInfo Info { get; } = new(Id, Id, CreatesRecords: true);

    public bool CanExpress(Edit edit, IRecordContext target) => plugin.CanExpress(edit, target);

    public WriteResult Write(WriteRequest request)
    {
        if (cli() is not { } spriggit)
        {
            return new WriteResult([], [new SpriggitMissing()]);
        }
        // beside the output, so the text moves into place on the same filesystem
        var staging = Directory.CreateDirectory(Path.Combine(request.OutputDirectory, $".patchstudio-spriggit-{Guid.NewGuid():N}")).FullName;
        try
        {
            var written = plugin.Write(request with { OutputDirectory = staging });
            var files = new List<string>();
            var problems = new List<Problem>(written.Problems);
            // serialize into a fresh folder, then replace the earlier one, so text for records the project dropped goes too
            foreach (var file in written.Files)
            {
                var text = Path.Combine(staging, "text", file);
                if (spriggit.Serialize(Path.Combine(staging, file), text, release) is { } failed)
                {
                    problems.Add(failed);
                }
                else if (!ExportedMods.ClearWay(request.OutputDirectory, file))
                {
                    problems.Add(new NotOurs(file));
                }
                else
                {
                    var folder = Path.Combine(request.OutputDirectory, file);
                    Directory.Move(text, folder);
                    files.AddRange(Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(request.OutputDirectory, f)));
                }
            }
            return new WriteResult(files, problems);
        }
        finally
        {
            Directory.Delete(staging, recursive: true);
        }
    }
}
