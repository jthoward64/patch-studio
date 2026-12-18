// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Tools;

namespace PatchStudio.Core.Tests.Tools;

/// <summary>Projects with a layer a shell tool made over a modlist of one mod, <c>Base</c>, whose plugin has boots.</summary>
internal static class ToolProjects
{
    internal const string Mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";

    internal static Project Ran(TempTree tree, ToolReads reads)
    {
        Plugin(tree, "Base.esm", "Boots");
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        tree.File($"{Mods}/Base/meshes/deep/a.nif", "a");
        tree.File($"{Mods}/Base/textures/a.dds", "a");
        tree.File($"{Mods}/Base/tool/settings.ini", "a");
        var session = Open(tree, Project.Of([]));
        var output = Run(session, reads, null);
        session.Generate("t", output.Step());
        return session.Project;
    }

    internal static ToolOutput Run(ProjectSession session, ToolReads reads, string? again, string script = "true") =>
        new ToolRunner(session, Path.Combine(Path.GetDirectoryName(session.LayerRoot)!, "cache")).Run(new ShellTool(script, reads: reads), again, cancel: TestContext.Current.CancellationToken);

    internal static void Generate(ProjectSession session, string id, LayerFiles files) => session.Generate(id, RunFiles.Step(files));

    internal static void Plugin(TempTree tree, string name, string boots)
    {
        var plugin = new SkyrimMod(ModKey.FromFileName(name), SkyrimRelease.SkyrimSE);
        plugin.Armors.Add(new Armor(new FormKey(plugin.ModKey, 0x800), SkyrimRelease.SkyrimSE) { EditorID = "Boots", Name = boots });
        tree.Dir($"{Mods}/Base");
        plugin.WriteToBinary(tree.Path($"{Mods}/Base/{name}"));
    }

    internal static ProjectSession Open(TempTree tree, Project project, Func<LayerRun, string?>? version = null) =>
        new(GameData.Load(TestAmethyst.Profile(tree, "+Base\n")), project, tree.Path("project"), [], options: SessionOptions.Default with { Tools = version is null ? null : _ => new LayerTool(version) });
}
