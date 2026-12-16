// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Export;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Resources;

internal static class WriterText
{
    /// <returns>The name of one of PatchStudio's own writers, or what a patcher calls its writer.</returns>
    public static string Name(WriterInfo writer) => writer.Id switch
    {
        EspWriter.Id => Strings.WriterPlugin,
        _ => writer.DisplayName,
    };

    /// <returns>The name of a layer target by its writer ID: the Plugin, an installed writer's name, else the ID itself.</returns>
    /// <param name="target">The writer ID.</param>
    /// <param name="writers">The installed writers.</param>
    public static string Target(string target, IEnumerable<IWriter> writers) =>
        target == EspWriter.Id ? Strings.WriterPlugin : writers.FirstOrDefault(w => w.Info.Id == target) is { } writer ? Name(writer.Info) : target;

    /// <returns>Every target a layer can have: the Plugin, then each installed writer.</returns>
    /// <param name="writers">The patchers' writers.</param>
    public static IReadOnlyList<LayerTarget> Targets(IEnumerable<IWriter> writers) =>
        [new(EspWriter.Id, Strings.WriterPlugin), .. writers.Where(w => w.Info.Id != EspWriter.Id).Select(w => new LayerTarget(w.Info.Id, Name(w.Info)))];
}
