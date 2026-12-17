// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Formats.Tar;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using PatchStudio.Tools;

namespace PatchStudio.Tests.Support;

/// <summary>A site that offers one archive of a program.</summary>
public sealed class FakeDownload : HttpMessageHandler
{
    private readonly byte[] _archive;

    /// <param name="extension">The archive's kind: <c>.zip</c> or <c>.tar.zst</c>.</param>
    /// <param name="files">Its files.</param>
    public FakeDownload(string extension, params (string Path, string Text)[] files)
    {
        ArgumentNullException.ThrowIfNull(files);
        using var made = new MemoryStream();
        if (extension == ".zip")
        {
            using var zip = new ZipArchive(made, ZipArchiveMode.Create, leaveOpen: true);
            foreach (var (path, text) in files)
            {
                using var entry = new StreamWriter(zip.CreateEntry(path).Open());
                entry.Write(text);
            }
        }
        else
        {
            using var packed = new ZstandardStream(made, CompressionMode.Compress, leaveOpen: true);
            using var tar = new TarWriter(packed);
            foreach (var (path, text) in files)
            {
                tar.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, path)
                {
                    DataStream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(text)),
                    Mode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute,
                });
            }
        }
        _archive = made.ToArray();
        Tool = new("Tool", "1.0", new("https://example.test/tool" + extension), _archive.Length, Convert.ToHexStringLower(SHA256.HashData(_archive)), "Tool.exe");
    }

    public ToolDownload Tool { get; }

    /// <summary>How often it was asked for.</summary>
    public int Asked { get; private set; }

    /// <summary>What it answers with.</summary>
    public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

    /// <summary>Holds the answer back until it is done.</summary>
    public Task Ready { get; set; } = Task.CompletedTask;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Asked++;
        await Ready.WaitAsync(cancellationToken).ConfigureAwait(false);
        return new(Status) { Content = new ByteArrayContent(_archive) };
    }
}
