// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.BodySlide;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.BodySlide;

/// <summary>The helper that outfits to look at are built in, kept running between them.</summary>
public sealed class OutfitPreviewTests : IDisposable
{
    private static readonly string[] Names = ["One", "Crash", "Hang", "Last"];

    private readonly BodySlideMods _mods = new();
    private readonly string _starts;
    private readonly string _helper;

    public OutfitPreviewTests()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "the helper is a shell script");
        _starts = _mods.Tree.Path("starts");
        // tells why it did not build, so it needs to write no mesh
        _helper = _mods.Tree.File("helper", $"""
            #!/bin/sh
            echo x >> "{_starts}"
            while read -r asked; do
              echo "start 0"
              case "$asked" in
                *'"Name":"Crash"'*) exit 139 ;;
                *'"Name":"Hang"'*) echo x > "{_starts}.hung"; exec sleep 60 ;;
              esac
              echo "failed 0 for a reason"
              case "$asked" in *'"Name":"Last"'*) exit 0 ;; esac
            done
            """);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(_helper, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
        _mods.Mesh("Shape/shape.nif", []);
        _mods.Sets("Mod", "a.osp", string.Concat(Names.Select(n => BodySlideMods.RealSet(n, n, ""))));
    }

    private int Starts => File.ReadAllLines(_starts).Length;

    public void Dispose() => _mods.Dispose();

    [Fact]
    public void OneHelperBuildsThemAllUntilItEndsAndAnotherTakesOver()
    {
        using var preview = new OutfitPreview(() => _mods.Tree.Dir("cache"), _helper);

        Reason(preview, "One").ShouldBe("for a reason");
        Reason(preview, "Last").ShouldBe("for a reason");
        Starts.ShouldBe(1);
        // it ended in between, which is not this one's fault
        Reason(preview, "One").ShouldBe("for a reason");
        Starts.ShouldBe(2);
        // tried in one of its own before it is blamed
        Reason(preview, "Crash").ShouldBe("BodySlide's code stopped on it");
        Starts.ShouldBe(3);
        Reason(preview, "One").ShouldBe("for a reason");
        Starts.ShouldBe(4);
        Directory.EnumerateFileSystemEntries(_mods.Tree.Path("cache/previews")).ShouldBeEmpty();
    }

    [Fact]
    public async Task StoppingEndsWhatIsBeingBuiltAndOnlyDisposingKeepsTheNextFromStarting()
    {
        using var preview = new OutfitPreview(() => _mods.Tree.Dir("cache"), _helper);
        var build = Build("Hang");
        var data = _mods.Load();
        var hanging = Task.Run(() => preview.Build(data, build), TestContext.Current.CancellationToken);
        while (!File.Exists($"{_starts}.hung"))
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }

        preview.Stop();

        await Should.ThrowAsync<OperationCanceledException>(hanging.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken));
        Reason(preview, "One").ShouldBe("for a reason");
        preview.Dispose();
        Should.Throw<OperationCanceledException>(() => preview.Build(data, Build("One")));
        Starts.ShouldBe(2);
    }

    [Fact]
    public void AHelperThatDoesNotStartOrRunIsTold()
    {
        using var missing = new OutfitPreview(() => _mods.Tree.Dir("cache"), _mods.Tree.Path("gone"));
        Reason(missing, "One").ShouldNotBeEmpty();
        File.WriteAllText(_helper, "#!/bin/sh\necho no runtime >&2\nexit 1\n");
        using var broken = new OutfitPreview(() => _mods.Tree.Dir("cache"), _helper);
        Reason(broken, "One").ShouldBe("no runtime");
    }

    private string Reason(OutfitPreview preview, string name) => Should.Throw<ProblemException>(() => preview.Build(_mods.Load(), Build(name))).Problem.ShouldBeOfType<Failed>().Message;

    private OutfitBuild Build(string name) => new("l", _mods.Read().Find(new OutfitId("a.osp", name))!, Preset.None, false, new Dictionary<string, bool>());
}
