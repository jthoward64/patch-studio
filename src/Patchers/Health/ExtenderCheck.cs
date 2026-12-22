// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Health;

/// <summary>DLL plugins installed without the script extender that loads them, or without one or an Address Library for the game's version.</summary>
internal sealed class ExtenderCheck : IHealthCheck
{
    public HealthCheckInfo Info { get; } = new("extender", Strings.CheckExtenderName, Strings.CheckExtenderDescription, Kinds: new Dictionary<string, string>
    {
        ["ExtenderMissing"] = Strings.KindExtenderMissing,
        ["ExtenderVersion"] = Strings.KindExtenderVersion,
        ["DllThirtyTwoBit"] = Strings.KindDllThirtyTwoBit,
        ["DllGameVersion"] = Strings.KindDllGameVersion,
        ["DllOlderStructures"] = Strings.KindDllOlderStructures,
        ["DllNewerStructures"] = Strings.KindDllNewerStructures,
        ["DllExtenderTooOld"] = Strings.KindDllExtenderTooOld,
        ["AddressLibraryMissing"] = Strings.KindAddressLibraryMissing,
    });

    public bool Live => true;

    public HealthResult Run(HealthAsk ask)
    {
        ArgumentNullException.ThrowIfNull(ask);
        if (ask.Modlist.ScriptExtender is not { } extender)
        {
            return HealthResult.Ok(Strings.CheckExtenderNone);
        }
        List<string> installed = [.. ask.Modlist.FilesUnder(extender.Plugins, nested: false).Select(Path.GetFileName).OfType<string>()];
        List<string> dlls = [.. installed.Where(f => f.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))];
        if (dlls.Count == 0)
        {
            return HealthResult.Ok(Strings.FormatCheckExtenderNoPlugins(extender.Plugins));
        }
        var game = ask.Modlist.GameVersion;
        var folder = ask.Modlist.GameFolderFiles.ToHashSet(StringComparer.OrdinalIgnoreCase);
        List<FileSubject> plugins = [.. dlls.Select(d => new FileSubject($"{extender.Plugins}/{d}"))];
        List<Finding> findings = [];
        if (!folder.Contains(extender.Loader))
        {
            findings.Add(new(HealthLevel.Problem, "ExtenderMissing", new PatcherText(Strings.FormatExtenderMissing(dlls.Count, extender.Plugins, extender.Name, extender.Loader)), [.. plugins]));
        }
        else if (game is not null && !folder.Contains(extender.Runtime(game)))
        {
            List<string> others = [.. folder.Where(f => f.StartsWith(extender.RuntimePrefix, StringComparison.OrdinalIgnoreCase) && f.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)).Order(StringComparer.OrdinalIgnoreCase)];
            findings.Add(new(HealthLevel.Problem, "ExtenderVersion", new PatcherText(Strings.FormatExtenderVersion(
                extender.Name, game.ToString(3), extender.Runtime(game), others.Count == 0 ? Strings.ExtenderNoRuntime : Punctuation.List(others))), [.. plugins]));
        }
        else if (game is not null)
        {
            findings.AddRange(ask.Modlist.ExtenderPlugins
                .Select(p => (Plugin: p, Issue: DllCompatibility.Of(p, ask.Modlist.Release, game, ask.Modlist.ExtenderVersion)))
                .Where(p => p.Issue is not null)
                .Select(p => new Finding(HealthLevel.Problem, $"Dll{p.Issue!.Problem}", new PatcherText(Problem(p.Plugin.Name, p.Issue, extender, game, ask.Modlist.ExtenderVersion)),
                    [new FileSubject($"{extender.Plugins}/{p.Plugin.Name}")])));
        }
        if (game is not null && !extender.AddressLibrary(game).Any(f => installed.Contains(f, StringComparer.OrdinalIgnoreCase)))
        {
            findings.Add(new(HealthLevel.Warning, "AddressLibraryMissing", new PatcherText(Strings.FormatAddressLibraryMissing(
                extender.Name, game.ToString(), extender.AddressLibrary(game).First(), extender.Plugins)), [.. plugins]));
        }
        var text = findings.Count > 0 ? Strings.FormatCheckExtenderFound(dlls.Count, extender.Plugins)
            : game is null ? Strings.FormatCheckExtenderInstalled(dlls.Count, extender.Plugins, extender.Name)
            : Strings.FormatCheckExtenderOk(dlls.Count, extender.Plugins, extender.Name, game.ToString(3));
        return new HealthResult(game is null ? Strings.FormatSentences(text, Strings.ExtenderVersionUnknown) : text, findings);
    }

    private static string Problem(string dll, DllIssue issue, ScriptExtender extender, Version game, Version? installed) => issue.Problem switch
    {
        DllProblem.ThirtyTwoBit => Strings.FormatDllThirtyTwoBit(dll, extender.Name),
        DllProblem.GameVersion when issue.Versions.Count == 0 => Strings.FormatDllGameVersion(dll, game.ToString(3), extender.Name),
        DllProblem.GameVersion => Strings.FormatDllGameVersions(dll, Punctuation.List([.. issue.Versions.Select(v => v.ToString(3))]), game.ToString(3), extender.Name),
        DllProblem.OlderStructures => Strings.FormatDllOlderStructures(dll, extender.Name, game.ToString(3)),
        DllProblem.NewerStructures => Strings.FormatDllNewerStructures(dll, extender.Name, game.ToString(3)),
        DllProblem.ExtenderTooOld => Strings.FormatDllExtenderTooOld(dll, extender.Name, issue.Versions[0].ToString(3), installed?.ToString(3)),
        _ => throw new ArgumentOutOfRangeException(nameof(issue), issue.Problem, null),
    };
}
