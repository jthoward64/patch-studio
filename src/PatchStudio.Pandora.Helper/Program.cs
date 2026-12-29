// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using NLog;
using NLog.Config;
using NLog.Filters;
using NLog.Targets;
using Pandora.API.Patch;
using Pandora.Core.Paths.Abstractions;
using Pandora.Skyrim;
using Pandora.Skyrim.Hkx.Packfile;
using PatchStudio.Pandora;
using PatchStudio.Pandora.Helper;

// <data folder> <output folder> <file listing the patches' info files in order> <file for what goes wrong>; says on the standard output how it goes; exits with 0 when it wrote the output
if (args is not [var data, var output, var list, var log])
{
    return 2;
}
const string Layout = "${message}${onexception: ${exception:format=Message}}";
using var problems = new FileTarget("problems") { FileName = log, Layout = Layout };
using var console = new ConsoleTarget("console") { Layout = Layout };
var logging = new LoggingConfiguration();
logging.AddRule(LogLevel.Info, LogLevel.Fatal, console);
logging.AddRule(LogLevel.Error, LogLevel.Fatal, problems);
// what it skips as it is there already is no problem, nor is a folder of animations without a list
logging.AddRule(new LoggingRule("*", LogLevel.Warn, LogLevel.Warn, problems) { FilterDefaultAction = FilterResult.Ignore, Filters = { new WhenMethodFilter(said => said.FormattedMessage is var text && text.Contains("FAILED", StringComparison.Ordinal) && !text.StartsWith("FNIS Parser > Scan", StringComparison.Ordinal) && !text.StartsWith("FNIS Parser > Process", StringComparison.Ordinal) ? FilterResult.Log : FilterResult.Ignore) } });
LogManager.Configuration = logging;
var logger = LogManager.GetLogger("helper");

try
{
    var paths = new RunPaths(data, output, Path.Combine(AppContext.BaseDirectory, "pandora"));
    PackFile.TemplateRootPath = paths.TemplateFolder.FullName;
    List<IModInfo> patches = [];
    foreach (var info in await File.ReadAllLinesAsync(list))
    {
        try
        {
            var patch = PatchInfo.Read(new FileInfo(info));
            (patch.Active, patch.Priority) = (true, (uint)patches.Count + 1);
            patches.Add(patch);
            logger.Info(CultureInfo.InvariantCulture, "Patch {0}: {1} {2}", patch.Priority, patch.Name, patch.Version);
        }
        catch (Exception e) when (e is IOException or InvalidOperationException or ArgumentException or FormatException)
        {
            logger.Error(CultureInfo.InvariantCulture, "{0}: {1}", Path.GetFileName(Path.GetDirectoryName(info)), (e.InnerException ?? e).Message);
        }
    }

    await using var services = new ServiceCollection().AddSingleton<IEnginePathsFacade>(paths).AddSkyrimPatchServices().BuildServiceProvider();
    await using var scope = services.CreateAsyncScope();
    var patcher = scope.ServiceProvider.GetRequiredService<SkyrimPatcher>();
    await patcher.PreloadAsync();
    patcher.SetTarget(patches);
    var done = await patcher.UpdateAsync() && await patcher.RunAsync();
    LogManager.Shutdown();
    return done ? 0 : 1;
}
catch (Exception e)
{
    logger.Fatal(e, "Pandora stopped:");
    throw;
}
