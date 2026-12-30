// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Dsd;

/// <summary>A line DSD applies to a form.</summary>
/// <param name="Form">The form it changes.</param>
/// <param name="Type">Its type.</param>
/// <param name="Change">What it does.</param>
/// <param name="Source">The line.</param>
/// <param name="Folder">The plugin folder its file is in, as named on disk.</param>
internal sealed record DsdEntry(FormKey Form, DsdType Type, Change Change, RuleSource Source, string Folder)
{
    /// <summary>The line's rule: its form, of its type's record type, gets the change.</summary>
    public Rule Rule => new(new AllOf([new RecordTypeIs(Type.RecordType), new FormIs(Form)]), [Change], Source);
}

/// <summary>A line DSD keeps, and the lines of its key it read after it and so drops.</summary>
/// <param name="Entry">The line kept.</param>
/// <param name="Dropped">The lines dropped for it.</param>
/// <param name="Decided">False when DSD keeps another line for the same text too and applies both in an order it does not fix.</param>
internal sealed record DsdStanding(DsdEntry Entry, IReadOnlyList<DsdEntry> Dropped, bool Decided);

/// <summary>
/// The JSON files DSD 1.4.3 reads, as it reads them (Manager.cpp parseTranslationFiles): loose files ending <c>.json</c> directly in a folder named for
/// an active plugin, or <c>overwrite</c>, under <see cref="DsdFramework.Folder"/>; <c>overwrite</c> first, then folders from the last plugin loaded to the
/// first, each folder's files from the last name to the first, each file's lines from the last to the first. A line keeps its key unless one read before
/// it took the key (processEntry).
/// </summary>
internal sealed class DsdRules
{
    private readonly ProblemLog _problems = new();
    private readonly List<LineRead> _read = [];
    private readonly Dictionary<object, LineRead> _keys = [];

    private DsdRules()
    {
    }

    /// <summary>Every line that changes a form, in the order it applies: by when its type applies in game, then the last read first.</summary>
    public IReadOnlyList<DsdEntry> Entries { get; private set; } = [];

    /// <summary>The lines kept for each form, in the order they apply.</summary>
    public IReadOnlyDictionary<FormKey, IReadOnlyList<DsdStanding>> Standing { get; private set; } = new Dictionary<FormKey, IReadOnlyList<DsdStanding>>();

    public IReadOnlyList<UnreadLines> Problems => _problems.Lines;

    /// <summary>The files read, as data folder paths, in the order DSD reads them.</summary>
    public IReadOnlyList<string> Files { get; private set; } = [];

    /// <summary>The record types of the forms the lines change.</summary>
    public IReadOnlySet<string> Types => field ??= Entries.Select(e => e.Type.RecordType).ToHashSet(StringComparer.Ordinal);

    /// <summary>Where DSD reads files: under its folder, a picked file without one going to <c>overwrite</c>.</summary>
    public static RuleFilePlaces Places { get; } = new([DsdFramework.Folder], [$"{DsdFramework.Folder}/{DsdFramework.Overwrite}"]);

    public static DsdRules Read(IModlistContext modlist)
    {
        var rules = new DsdRules();
        if (DebugInfo(modlist))
        {
            rules._problems.Add(UnreadReason.Unsupported(Strings.ProblemDebugInfo), new RuleSource(DsdFramework.Ini, 0));
            return rules;
        }
        var merged = modlist.FileExists("SKSE/Plugins/MergeMapper.dll");
        var order = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var plugin in modlist.LoadOrder)
        {
            order.TryAdd(plugin.FileName, order.Count);
        }
        order.TryAdd(DsdFramework.Overwrite, order.Count);
        var files = modlist.FilesUnder(DsdFramework.Folder)
            .Select(f => (Path: f, Parts: f.Replace('\\', '/')[(DsdFramework.Folder.Length + 1)..].Split('/')))
            .Where(f => f.Parts.Length == 2 && order.ContainsKey(f.Parts[0]) && Json(f.Parts[1]) && modlist.IsLoose(f.Path))
            .OrderByDescending(f => order[f.Parts[0]])
            .ThenByDescending(f => f.Parts[1], StringComparer.Ordinal)
            .ToList();
        rules.Files = [.. files.Select(f => f.Path)];
        foreach (var (path, parts) in files)
        {
            foreach (var line in rules.Lines(modlist, path).Reverse())
            {
                rules.Take(modlist, line, path, parts[0], merged);
            }
        }
        rules.Settle(modlist);
        return rules;
    }

    // std::filesystem::path::extension, lowered: from the name's last dot, unless that dot starts the name
    private static bool Json(string name) => name.LastIndexOf('.', StringComparison.Ordinal) is var dot and > 0 && name[dot..].Equals(".json", StringComparison.OrdinalIgnoreCase);

    private IReadOnlyList<DsdLine> Lines(IModlistContext modlist, string path)
    {
        using var stream = modlist.OpenFile(path);
        if (stream is null)
        {
            return [];
        }
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        var bytes = copy.ToArray();
        if (DsdLine.Marked(bytes))
        {
            _problems.Add(UnreadReason.Unsupported(Strings.ProblemByteOrderMark), new RuleSource(path, 0));
            return [];
        }
        try
        {
            return DsdLine.Read(bytes);
        }
        catch (JsonException e)
        {
            _problems.Add(UnreadReason.Skipped(Strings.FormatProblemUnreadable(e.Message)), new RuleSource(path, 0));
            return [];
        }
    }

    private void Take(IModlistContext modlist, DsdLine line, string path, string folder, bool merged)
    {
        var source = new RuleSource(path, line.Line);
        // Manager.cpp extractFormIDAndPlugin
        if (DsdTypes.Of(line.Type) is not { } type || line.FormId.Split('|') is not [var id, var plugin] || plugin.Length == 0)
        {
            return;
        }
        if (FormId(id) is not { } raw)
        {
            _problems.Add(UnreadReason.Failing(Strings.ProblemFormId), source);
            return;
        }
        if (raw == 0)
        {
            return;
        }
        if (modlist.ActivePlugin(plugin) is not { } key)
        {
            if (merged)
            {
                _problems.Add(UnreadReason.Unsupported(Strings.ProblemMerged), source);
            }
            return;
        }
        if (line.Index > int.MaxValue && (type.Indexed || type.Name == "INFO NAM1"))
        {
            _problems.Add(UnreadReason.Unsupported(Strings.ProblemIndex), source);
            return;
        }
        var form = new FormKey(key, raw & (key.Type == ModType.Light ? 0xFFFu : 0xFFFFFFu));
        var read = new LineRead(line, type, form, line.Index, source, folder, _read.Count);
        _read.Add(read);
        if (type.Store == DsdStore.Legacy)
        {
            _problems.Add(UnreadReason.Unsupported(Strings.ProblemQuestLog), source);
            if (line.Original is not null)
            {
                return;
            }
        }
        var (stored, looked) = Keys(read);
        if (_keys.TryGetValue(looked, out var first))
        {
            read.KeptBy = first;
        }
        else
        {
            _keys.TryAdd(stored, read);
        }
    }

    // the key a line is kept under and the key that finds one kept before it: for the const store the line's kind and the index kept with it, which is
    // the line's own only for indexed kinds, found by the line's index; for the runtime stores the form, with the response number for INFO NAM1
    private static (object Stored, object Looked) Keys(LineRead read) => read.Type.Store switch
    {
        DsdStore.Const => ((read.Form, read.Type.Kind, read.Type.Indexed ? read.Index : null), (read.Form, read.Type.Kind, read.Index)),
        DsdStore.Runtime1 => ((read.Form, 1), (read.Form, 1)),
        _ => Same((read.Form, 2, read.Type.Name is "INFO NAM1" or "QUST CNAM" ? read.Index ?? 0 : 0u)),
    };

    private static (object, object) Same(object key) => (key, key);

    private void Settle(IModlistContext modlist)
    {
        var settings = new Dictionary<string, FormKey?>(StringComparer.OrdinalIgnoreCase);
        // a game setting is set by its name (Manager.cpp setGameSettingString), the form only keying the line
        FormKey? Target(LineRead read) =>
            read.Type.Name != "GMST DATA" ? read.Form
            : read.Line.EditorId is { } name ? settings.TryGetValue(name, out var known) ? known : settings[name] = Setting(modlist, name)
            : null;
        DsdEntry? Entry(LineRead read) =>
            read.Type.Store != DsdStore.Legacy && read.Type.Change(read.Line.Text, read.Index is <= int.MaxValue and var index ? (int)index : null) is { } change && Target(read) is { } form
                ? new DsdEntry(form, read.Type, change, read.Source, read.Folder)
                : null;
        static IOrderedEnumerable<LineRead> Applied(IEnumerable<LineRead> reads) => reads.OrderBy(r => r.Type.Phase).ThenByDescending(r => r.Order);

        var kept = _read.Where(r => r.KeptBy is null).ToList();
        // the const store keeps every line of a kind without an index that was written with an index, and game setting lines of other forms naming one
        // setting, applying them in no set order
        var unordered = kept.Where(r => r.Type.Store == DsdStore.Const && !r.Type.Indexed).GroupBy(r => (Form: Target(r) ?? r.Form, r.Type.Kind))
            .Where(g => g.Select(r => r.Line.Text).Distinct(StringComparer.Ordinal).Count() > 1).SelectMany(g => g).ToHashSet();
        foreach (var read in Applied(unordered))
        {
            _problems.Add(UnreadReason.Unsupported(Strings.ProblemUnordered), read.Source);
        }
        var dropped = _read.Where(r => r.KeptBy is not null).ToLookup(r => r.KeptBy!);
        Entries = [.. Applied(_read).Select(Entry).OfType<DsdEntry>()];
        Standing = Applied(kept)
            .Select(r => (Entry: Entry(r), Read: r))
            .Where(r => r.Entry is not null)
            .GroupBy(r => r.Entry!.Form)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<DsdStanding>)[.. g.Select(r => new DsdStanding(r.Entry!, [.. Applied(dropped[r.Read]).Select(Entry).OfType<DsdEntry>()], !unordered.Contains(r.Read)))]);
    }

    // the last text game setting of the name the game meets
    private static FormKey? Setting(IModlistContext modlist, string name) =>
        modlist.FormsNamed(name).LastOrDefault(f => modlist.IsRecordType(f, "GameSettingString") != false) is { IsNull: false } form ? form : null;

    // Utils.cpp convertToFormID: without an x, eight digits lose their load order byte, or all but the last three after FE; then std::stoul
    private static uint? FormId(string text)
    {
        if (!text.Contains('x', StringComparison.OrdinalIgnoreCase))
        {
            text = text.Length == 8 ? "0x" + (text.StartsWith("FE", StringComparison.Ordinal) ? text[5..] : text[2..]) : "0x" + text;
        }
        return CNumbers.Stoul(text, 16) is { Value: { } value } ? (uint)value : null;
    }

    // only a loose file is read (Manager.cpp LoadINI)
    private static bool DebugInfo(IModlistContext modlist) =>
        modlist.IsLoose(DsdFramework.Ini) && SimpleIniBool.Read(IniValues.Open(modlist, DsdFramework.Ini)?.Get("Debug", "EnableDebugInfo"), fallback: false);

    // a line read, in the order read, and the line read before it that took its key
    private sealed record LineRead(DsdLine Line, DsdType Type, FormKey Form, uint? Index, RuleSource Source, string Folder, int Order)
    {
        public LineRead? KeptBy { get; set; }
    }
}
