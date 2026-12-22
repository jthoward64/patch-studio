// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Health;

/// <summary>The app's own health checks of a modlist and its project.</summary>
public sealed class HealthPatcher() : GamePatcher("health", Strings.PatcherName, GameCategory.Skyrim, GameCategory.Fallout4)
{
    protected override PatcherOpening OpenFor(IModlistContext modlist, ILogger log) => PatcherOpening.Opened(new PatcherSession([], healthChecks: [new PluginsCheck(), new ArchivesCheck(), new InstalledFrameworksCheck(), new ExtenderCheck(), new LightPluginsCheck(), new LinksCheck(), new DirtyEditsCheck(), new StaleLayersCheck(), new OutsideRunsCheck(), new ToolLayersCheck(), new MergedListsCheck(), new RegressionsCheck(), new FaceGenCheck(), new BodySlideCheck(), new PoorFitCheck(), new DefenderCheck(), .. modlist.Release.ToCategory() == GameCategory.Fallout4 ? Fallout4() : Skyrim(), .. ProjectProblemsCheck.All()]));

    private static IEnumerable<IHealthCheck> Skyrim() => [new VoiceLinesCheck()];

    private static IEnumerable<IHealthCheck> Fallout4() => [new ScriptsCheck(), new LooseFilesCheck(), new AssetsCheck()];
}
