// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using PatchStudio.Core.Export;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Projects;

/// <summary>A layer as large as tools make them, through everything done to one.</summary>
public sealed class LargeLayerTests(ITestOutputHelper output)
{
    // LAYER_FILES names an empty folder with room for three times LAYER_FILES_GB, 4 when not given; cap the memory with DOTNET_GCHeapHardLimit
    [Fact]
    public void EighteenThousandFilesOfSeveralGigabytesAreTakenSavedUndoneComparedPreviewedAndExportedInLittleMemory()
    {
        var root = Environment.GetEnvironmentVariable("LAYER_FILES");
        Assert.SkipWhen(string.IsNullOrEmpty(root), "LAYER_FILES is not set");
        const int Count = 18_000;
        var gigabytes = int.Parse(Environment.GetEnvironmentVariable("LAYER_FILES_GB") ?? "4", System.Globalization.CultureInfo.InvariantCulture);
        var content = new byte[(int)(gigabytes * (1L << 30) / Count)];
        System.Security.Cryptography.RandomNumberGenerator.Fill(content);
        LayerFiles Made(int seed)
        {
            var folder = LayerFolder.In(Path.Combine(root, "layers"));
            var written = folder.Beside("written");
            Dictionary<string, WrittenFile> files = [];
            for (var i = 0; i < Count; i++)
            {
                (content[0], content[1], content[2]) = ((byte)i, (byte)(i >> 8), (byte)seed);
                var path = Path.Combine(written, i.ToString(System.Globalization.CultureInfo.InvariantCulture));
                File.WriteAllBytes(path, content);
                files[$"meshes/tool/{i / 100}/{i}.nif"] = new WrittenFile(path);
            }
            return Timed("take", () => LayerFiles.Take(files, written, folder, TestContext.Current.CancellationToken));
        }
        using var tree = new TempTree();
        var session = LayerFilesTests.Open(tree, Path.Combine(root, "layers"));
        var (project, exported) = (Path.Combine(root, "project"), Path.Combine(root, "out"));

        var first = Made(1);
        session.Generate("t", RunFiles.Step(first));
        Timed("save", () => ProjectFolder.Create(project, session.Project));
        var second = Made(2);
        Timed("rerun", () => session.Rerun("t", RunFiles.Step(second)));
        Timed("compare", () => first.Equals(second)).ShouldBeFalse();
        Timed("undo", () => session.Undo());
        Timed("redo", () => session.Redo());
        Timed("save again", () => ProjectFolder.Save(project, session.Project));
        Timed("load", () => ProjectFolder.Load(project).Unwrap().Project.SameAs(session.Project)).ShouldBeTrue();
        Timed("preview", () => ExportPreview.Of(session, ExportFormat.Plugin).Files.Count).ShouldBe(Count + 1);
        Timed("export", () => session.ExportAs(ExportFormat.Plugin, exported, "Out")).Problems.ShouldBeEmpty();
        Timed("export again", () => session.ExportAs(ExportFormat.Plugin, exported, "Out")).Problems.ShouldBeEmpty();
        Timed("close", session.Close);

        Directory.EnumerateFiles(exported, "*.nif", SearchOption.AllDirectories).Count().ShouldBe(Count);
    }

    private void Timed(string step, Action run) => Timed(step, () =>
    {
        run();
        return 0;
    });

    private T Timed<T>(string step, Func<T> run)
    {
        var watch = Stopwatch.StartNew();
        var result = run();
        using var process = Process.GetCurrentProcess();
        output.WriteLine($"{step}: {watch.ElapsedMilliseconds} ms, {GC.GetTotalMemory(forceFullCollection: false) >> 20} MB managed, {process.PeakWorkingSet64 >> 20} MB peak");
        return result;
    }
}
