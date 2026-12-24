// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.RegularExpressions;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Modlists.Games;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Settings;

namespace PatchStudio.Tools;

/// <summary>Runs a program the user added: its windows open for the user, and what it wrote once it ends is the layer's.</summary>
/// <param name="program">The program.</param>
/// <param name="cache">The folder runs are made in, with what runs programs for Windows; goes with the tool.</param>
/// <param name="before">The settings of the layer's last run; null for a first one.</param>
/// <param name="last">Whether it finds what the layer holds from its last run, to go on with.</param>
/// <param name="ask">Asks what becomes of plugins it wrote, given what was chosen before; null to stop.</param>
/// <param name="done">Returns once the user says they are done; for a program that waits for Done, called once it ends.</param>
public sealed partial class CustomTool(
    CustomProgram program,
    ToolCache cache,
    IReadOnlyDictionary<string, object>? before,
    bool last,
    Func<IReadOnlyDictionary<string, PluginUse>, IReadOnlyDictionary<string, PluginUse>?> ask,
    Action done) : ITool, IDisposable
{
    private const string ProgramSetting = "program";
    private const string NameSetting = "name";
    private const string ArgumentsSetting = "arguments";
    private const string WaitSetting = "waitForDone";
    private const string PluginSetting = "plugin:";

    private readonly Dictionary<string, PluginUse> _uses = Uses(before);
    private (int Code, string Printed) _ended;

    /// <summary>What its layers name their generator by.</summary>
    public static string Made { get; } = ToolGenerator.Of(ToolKind.Custom);

    public string Name => program.Name;

    public string Generator => Made;

    public string Version => program.Version() ?? "";

    public ModlistShown Shown => last ? ModlistShown.BelowAndOwn : ModlistShown.Below;

    public bool ShowsRecords => true;

    public ToolReads Reads => ToolReads.Noted;

    public IReadOnlyDictionary<string, object> Settings => new Dictionary<string, object>(StringComparer.Ordinal)
    {
        [NameSetting] = program.Name,
        [ProgramSetting] = program.Path,
        [ArgumentsSetting] = program.Arguments,
        [WaitSetting] = program.WaitForDone ? "true" : "false",
    }.Concat(_uses.Select(u => KeyValuePair.Create(PluginSetting + u.Key, (object)u.Value.ToString()))).ToDictionary(StringComparer.Ordinal);

    /// <summary>Its exit code when that tells of an error, though it wrote files, which are kept; null otherwise.</summary>
    public int? Error { get; private set; }

    /// <summary>The program a layer was made by; null for a layer no such program made.</summary>
    public static CustomProgram? Of(LayerRun? run) => run is { Generator: var generator } && generator == Made
        ? new(run.Settings.GetValueOrDefault(NameSetting) as string ?? "", run.Settings.GetValueOrDefault(ProgramSetting) as string ?? "", run.Settings.GetValueOrDefault(ArgumentsSetting) as string ?? "",
            (run.Settings.GetValueOrDefault(WaitSetting) as string) == "true")
        : null;

    /// <exception cref="ToolFailedException">It cannot be started.</exception>
    public ToolRecords Run(ToolRun run)
    {
        ArgumentNullException.ThrowIfNull(run);
        var host = cache.Host;
        var data = run.Session.Records.Data;
        var folder = Path.GetDirectoryName(Path.GetFullPath(program.Path))!;
        if (!File.Exists(program.Path))
        {
            throw new ToolFailedException(ToolFailure.Gone, "", program.Path);
        }
        if (program.ForWindows)
        {
            host.Prepare(ProgramWindows.Drawn, cancel: run.Cancel);
        }
        var ini = Directory.CreateDirectory(Path.Combine(run.Folder, "ini")).FullName;
        ProgramIni.Write(data.Source, ini);
        var own = last ? run.Session.Project.Layers.FirstOrDefault(l => l.Id == run.Again)?.Files.List.Keys.Where(ToolReads.IsPlugin) ?? [] : [];
        var order = data.LoadOrder.Active.Select(p => p.ModKey.FileName.String).Concat(run.Plugins.Select(p => p.Name)).Concat(own).Distinct(StringComparer.OrdinalIgnoreCase);
        var plugins = Path.Combine(ini, "plugins.txt");
        File.WriteAllText(plugins, string.Concat(order.Select(p => $"*{p}\r\n")));
        if (program.ForWindows)
        {
            // where programs look that are not told
            var user = GameInfo.Of(data.Source.Release).UserFolder;
            CopyInto(ini, Path.Combine(host.Documents, "My Games", user));
            File.Copy(plugins, Path.Combine(Directory.CreateDirectory(Path.Combine(host.LocalAppData, user)).FullName, "plugins.txt"), overwrite: true);
            host.TellGame(user, host.PathOf(Path.GetDirectoryName(run.Data!)!), run.Cancel);
        }
        string Named(string path) => program.ForWindows ? host.PathOf(path) : path;
        var arguments = program.Split(new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["{data}"] = Named(run.Data!),
            ["{output}"] = Named(run.Output),
            ["{plugins}"] = Named(plugins),
            ["{ini}"] = Named(ini),
        });
        run.Log?.Name(Named(run.Data!), ToolFolder.Data);
        run.Log?.Name(Named(run.Output), ToolFolder.Output);
        run.Log?.Name(Named(ini), ToolFolder.Settings);
        run.Log?.Name(Named(folder), ToolFolder.Program);
        // it keeps settings and logs of its own beside itself
        _ended = ToolProcess.Run(
            program.ForWindows ? host.Command(Named(program.Path), arguments, folder, run.Output) : new ToolCommand(program.Path, arguments, folder), log: run.Log, cancel: run.Cancel);
        if (program.WaitForDone)
        {
            done();
        }
        return ToolRecords.None;
    }

    public ToolRecords Take(ToolRun run, IDictionary<string, WrittenFile> written)
    {
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(written);
        foreach (var kept in written.Keys.Where(k => OfXEdit().IsMatch(k)).ToList())
        {
            written.Remove(kept);
        }
        if (written.Count == 0)
        {
            throw _ended.Code == 0 ? new NothingMadeException("it wrote nothing", _ended.Printed) : new ToolFailedException(ToolFailure.ExitCode, _ended.Printed, _ended.Code.ToString(CultureInfo.InvariantCulture));
        }
        // hand work is not thrown away for it
        Error = _ended.Code == 0 ? null : _ended.Code;
        var shown = run.Plugins.ToDictionary(p => p.Name, p => p.Real, StringComparer.OrdinalIgnoreCase);
        var listed = run.Session.Records.Data.LoadOrder.Active.Select(p => p.ModKey.FileName.String).ToHashSet(StringComparer.OrdinalIgnoreCase);
        // one of the modlist's stays a plugin of its own, in its place
        var plugins = written.Keys.Where(p => ToolReads.IsPlugin(p) && !shown.ContainsKey(p) && !listed.Contains(p)).Order(StringComparer.OrdinalIgnoreCase).ToList();
        var release = run.Session.Modlist.Release;
        // the plugin of the layers below is there only while a program runs
        var bound = plugins.Where(p => Masters(p, written[p].Real, release).Any(shown.ContainsKey)).ToList();
        var asked = plugins.Except(bound).ToDictionary(p => p, p => _uses.GetValueOrDefault(p), StringComparer.OrdinalIgnoreCase);
        if (!asked.Keys.All(_uses.ContainsKey))
        {
            asked = new(ask(asked) ?? throw new OperationCanceledException(), StringComparer.OrdinalIgnoreCase);
        }
        foreach (var (plugin, use) in asked)
        {
            _uses[plugin] = use;
        }
        List<(string Name, string Real)> records = [.. plugins.Where(p => bound.Contains(p) || asked[p] == PluginUse.Records).Select(p => (p, written[p].Real))];
        foreach (var (name, real) in shown)
        {
            var changed = written.TryGetValue(name, out var left);
            if (changed || last)
            {
                records.Add((name, changed ? left!.Real : real));
            }
        }
        var made = PluginRecords.Of(
            run.Session, run.Again ?? "", records, run.Session.Records, run.Session.PluginBelow(run.Again), run.Session.PluginBelow(run.Again, own: last));
        foreach (var (name, _) in records)
        {
            written.Remove(name);
        }
        return made;
    }

    public void Dispose() => cache.Dispose();

    // copies of plugins and lists of references that xEdit keeps for itself in the data folder
    [GeneratedRegex("^[^/]*Edit (Backups|Cache)/", RegexOptions.IgnoreCase)]
    private static partial Regex OfXEdit();

    private static List<string> Masters(string name, string real, GameRelease release)
    {
        using var plugin = ModFactory.ImportGetter(new ModPath(ModKey.FromFileName(name), real), release);
        return [.. plugin.MasterReferences.Select(m => m.Master.FileName.String)];
    }

    // one that does not read is asked for again
    private static Dictionary<string, PluginUse> Uses(IReadOnlyDictionary<string, object>? settings)
    {
        var uses = new Dictionary<string, PluginUse>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, value) in settings ?? new Dictionary<string, object>())
        {
            if (name.StartsWith(PluginSetting, StringComparison.Ordinal) && Enum.TryParse<PluginUse>(value as string, out var use) && Enum.IsDefined(use))
            {
                uses[name[PluginSetting.Length..]] = use;
            }
        }
        return uses;
    }

    private static void CopyInto(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var file in Directory.EnumerateFiles(from, "*.ini"))
        {
            ProgramIni.Copy(file, Path.Combine(to, Path.GetFileName(file)));
        }
    }
}
