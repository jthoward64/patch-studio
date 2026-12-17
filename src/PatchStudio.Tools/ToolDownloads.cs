// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Formats.Tar;
using System.IO.Compression;
using System.Security.Cryptography;

namespace PatchStudio.Tools;

/// <summary>Downloads programs and keeps them, each version in a folder of its own.</summary>
/// <param name="http">Fetches them.</param>
/// <param name="folder">Where they are kept.</param>
public sealed class ToolDownloads(HttpClient http, string folder)
{
    /// <summary>Where they are kept for the user: <c>$XDG_DATA_HOME/PatchStudio/tools</c> (<c>~/.local/share</c> by default), or the local application data folder on Windows.</summary>
    public static string Root => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PatchStudio", "tools");

    /// <summary>Downloads a program, unless it was before.</summary>
    /// <param name="tool">The program.</param>
    /// <param name="progress">Told how much of it is here, from 0 to 1.</param>
    /// <param name="cancel">Stops it, leaving nothing behind.</param>
    /// <returns>The file that starts it.</returns>
    /// <exception cref="HttpRequestException">It could not be fetched.</exception>
    /// <exception cref="IOException">It could not be kept.</exception>
    /// <exception cref="InvalidDataException">What came is not the file expected.</exception>
    public async Task<string> GetAsync(ToolDownload tool, IProgress<double>? progress = null, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(tool);
        var kept = Path.Combine(folder, tool.Name, tool.Version);
        if (Find(kept, tool) is { } there)
        {
            return there;
        }
        // beside where it ends up, so that it can be moved there whole
        var work = Path.Combine(folder, tool.Name, $".{Guid.NewGuid():N}");
        Directory.CreateDirectory(work);
        try
        {
            var archive = Path.Combine(work, "archive");
            await FetchAsync(tool, archive, progress, cancel).ConfigureAwait(false);
            var unpacked = Path.Combine(work, "files");
            Directory.CreateDirectory(unpacked);
            await UnpackAsync(tool, archive, unpacked, cancel).ConfigureAwait(false);
            if (Find(unpacked, tool) is not { } program)
            {
                throw new InvalidDataException($"{tool.Program} is not in {tool.File}");
            }
            if (Directory.Exists(kept))
            {
                Directory.Delete(kept, recursive: true);
            }
            if (!OperatingSystem.IsWindows())
            {
                // a .zip made on Windows does not say it is a program
                File.SetUnixFileMode(program, File.GetUnixFileMode(program) | UnixFileMode.UserExecute);
            }
            Directory.Move(unpacked, kept);
            return Find(kept, tool)!;
        }
        finally
        {
            Directory.Delete(work, recursive: true);
        }
    }

    private async Task FetchAsync(ToolDownload tool, string archive, IProgress<double>? progress, CancellationToken cancel)
    {
        using var response = await http.GetAsync(tool.File, HttpCompletionOption.ResponseHeadersRead, cancel).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var body = await response.Content.ReadAsStreamAsync(cancel).ConfigureAwait(false);
        await using var reading = body.ConfigureAwait(false);
        var file = File.Create(archive);
        await using var writing = file.ConfigureAwait(false);
        var buffer = new byte[1 << 17];
        var (length, told) = (0L, 0L);
        while (await body.ReadAsync(buffer, cancel).ConfigureAwait(false) is var read and > 0)
        {
            length += read;
            if (length > tool.Size)
            {
                break;
            }
            hash.AppendData(buffer, 0, read);
            await file.WriteAsync(buffer.AsMemory(0, read), cancel).ConfigureAwait(false);
            if (length - told > tool.Size / 200)
            {
                told = length;
                progress?.Report((double)length / tool.Size);
            }
        }
        if (length != tool.Size || Convert.ToHexStringLower(hash.GetHashAndReset()) != tool.Sha256)
        {
            throw new InvalidDataException($"{tool.File} is not the file expected");
        }
        progress?.Report(1);
    }

    private static async Task UnpackAsync(ToolDownload tool, string archive, string into, CancellationToken cancel)
    {
        if (tool.File.AbsolutePath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
        {
            await ZipFile.ExtractToDirectoryAsync(archive, into, cancel).ConfigureAwait(false);
            return;
        }
        var packed = File.OpenRead(archive);
        await using var closing = packed.ConfigureAwait(false);
        var tar = new ZstandardStream(packed, CompressionMode.Decompress);
        await using var reading = tar.ConfigureAwait(false);
        await TarFile.ExtractToDirectoryAsync(tar, into, overwriteFiles: false, cancel).ConfigureAwait(false);
    }

    // an archive can hold it in a folder, and other files of its name further in
    private static string? Find(string folder, ToolDownload tool) => Directory.Exists(folder)
        ? Directory.EnumerateFiles(folder, tool.Program, SearchOption.AllDirectories).MinBy(f => f.Count(c => c == Path.DirectorySeparatorChar)) : null;
}
