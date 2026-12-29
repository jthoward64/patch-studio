// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Synthesis;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.Synthesis;

/// <summary>Repositories checked out with the git on the path.</summary>
public sealed class GitCheckoutTests : IDisposable
{
    private readonly TempTree _tree = new();

    public GitCheckoutTests()
    {
        Assert.SkipWhen(ProgramPath.Find("git") is null, "It takes git.");
        Git("init", "--quiet", "--initial-branch=main");
        Commit("one");
    }

    private string Repository => _tree.Dir("repository");

    private string Cache => _tree.Path("cache/git");

    public void Dispose() => _tree.Dispose();

    [Fact]
    public void ANewCommitAndAnotherDefaultBranchAreFollowed()
    {
        var log = new ToolLog();
        var (folder, first) = Fetch(Repository, log);
        log.Lines[0].ShouldStartWith($"git clone --quiet -- {Repository} ");
        log.Lines.ShouldContain("git checkout --quiet --force origin/HEAD");
        File.ReadAllText(Path.Combine(folder, "file")).ShouldBe("one");
        Commit("two");
        var (_, second) = Fetch(Repository);
        (second == first, File.ReadAllText(Path.Combine(folder, "file"))).ShouldBe((false, "two"));

        // the branch before stays
        Git("checkout", "--quiet", "-b", "next");
        Commit("three");

        var (_, third) = Fetch(Repository);
        File.ReadAllText(Path.Combine(folder, "file")).ShouldBe("three");
        third.Length.ShouldBe(40);
        GitCheckout.Fetched(Repository, Cache).ShouldBe(third);
        Directory.EnumerateFileSystemEntries(Cache).ShouldBe([folder]);
    }

    [Fact]
    public void ACloneThatStoppedPartWayIsMadeAgain()
    {
        var (folder, commit) = Fetch(Repository);
        Directory.Delete(Path.Combine(folder, ".git", "refs"), recursive: true);
        File.Delete(Path.Combine(folder, ".git", "packed-refs"));

        Fetch(Repository).ShouldBe((folder, commit));
    }

    [Theory]
    [InlineData("--bare", "'--bare'")]
    [InlineData("http://127.0.0.1:1/a.git", "'http'")]
    public void ARepositoryIsNeverReadAsAnOptionNorFetchedOverAnUnsafeProtocol(string repository, string said)
    {
        Should.Throw<PatcherBuildException>(() => Fetch(repository)).Output.ShouldContain(said);

        Directory.EnumerateFileSystemEntries(Cache).ShouldBeEmpty();
    }

    private (string Folder, string Commit) Fetch(string repository, ToolLog? log = null) => GitCheckout.Fetch(repository, null, Cache, log, TestContext.Current.CancellationToken);

    private void Commit(string content)
    {
        File.WriteAllText(Path.Combine(Repository, "file"), content);
        Git("add", "file");
        Git("-c", "user.name=Test", "-c", "user.email=test@example.test", "-c", "commit.gpgsign=false", "commit", "--quiet", "-m", content);
    }

    private void Git(params string[] arguments) =>
        ToolProcess.Run(new ToolCommand("git", arguments, Repository), cancel: TestContext.Current.CancellationToken).Exit.ShouldBe(0);
}
