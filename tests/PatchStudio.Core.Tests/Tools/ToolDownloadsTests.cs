// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Net;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.Tools;

public sealed class ToolDownloadsTests : IDisposable
{
    private readonly TempTree _tree = new();

    public void Dispose() => _tree.Dispose();

    [Theory]
    [InlineData(".zip")]
    [InlineData(".tar.zst")]
    public async Task AProgramIsUnpackedOnceAndStartedByTheFileNearestTheTop(string extension)
    {
        using var site = new FakeDownload(extension, ("app/shared/bin/Tool.exe", "inner"), ("app/Tool.exe", "outer"), ("app/data.txt", "data"));
        using var http = new HttpClient(site);
        var downloads = new ToolDownloads(http, _tree.Path("tools"));

        var program = await downloads.GetAsync(site.Tool, cancel: TestContext.Current.CancellationToken);

        program.ShouldBe(_tree.Path("tools/Tool/1.0/app/Tool.exe"));
        (await File.ReadAllTextAsync(program, TestContext.Current.CancellationToken)).ShouldBe("outer");
        if (!OperatingSystem.IsWindows() && extension == ".tar.zst")
        {
            File.GetUnixFileMode(program).HasFlag(UnixFileMode.UserExecute).ShouldBeTrue();
        }
        (await downloads.GetAsync(site.Tool, cancel: TestContext.Current.CancellationToken)).ShouldBe(program);
        site.Asked.ShouldBe(1);
        Kept().ShouldBe(["1.0"]);
    }

    [Fact]
    public async Task NothingIsKeptOfAnotherFileAnArchiveWithoutTheProgramOrARefusal()
    {
        using var site = new FakeDownload(".zip", ("Tool.exe", "x"));
        using var http = new HttpClient(site);
        var downloads = new ToolDownloads(http, _tree.Path("tools"));
        Task<string> Get(ToolDownload tool) => downloads.GetAsync(tool, cancel: TestContext.Current.CancellationToken);

        await Should.ThrowAsync<InvalidDataException>(() => Get(site.Tool with { Sha256 = new('0', 64) }));
        await Should.ThrowAsync<InvalidDataException>(() => Get(site.Tool with { Size = site.Tool.Size - 1 }));
        await Should.ThrowAsync<InvalidDataException>(() => Get(site.Tool with { Size = site.Tool.Size + 1 }));
        await Should.ThrowAsync<InvalidDataException>(() => Get(site.Tool with { Program = "Other.exe" }));
        site.Status = HttpStatusCode.NotFound;
        await Should.ThrowAsync<HttpRequestException>(() => Get(site.Tool));

        Kept().ShouldBeEmpty();
    }

    private IEnumerable<string?> Kept() => Directory.EnumerateFileSystemEntries(_tree.Path("tools/Tool")).Select(Path.GetFileName);
}
