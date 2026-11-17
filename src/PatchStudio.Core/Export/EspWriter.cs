// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Aspects;
using Mutagen.Bethesda.Plugins.Binary.Parameters;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Strings;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Modlists.LoadOrder;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Export;

/// <summary>Writes Edits as overrides in a plugin of their own.</summary>
/// <param name="release">The game the plugin is for.</param>
/// <param name="loadOrder">Orders the plugin's masters.</param>
/// <param name="language">The language names are written in.</param>
public sealed class EspWriter(GameRelease release, PluginLoadOrder loadOrder, Language language) : IWriter
{
    public const string Id = "esp";

    private readonly IRecordMutator _mutator = release.ToCategory() switch
    {
        GameCategory.Skyrim => new SkyrimRecordMutator(),
        GameCategory.Fallout4 => new Fallout4RecordMutator(),
        var other => throw new NotSupportedException($"Unsupported game: {other}"),
    };

    public WriterInfo Info { get; } = new(Id, "Plugin", "An ESP overriding each changed record.");

    public bool CanExpress(Edit edit, IRecordContext target) => edit switch
    {
        AddKeyword or RemoveKeyword => target.Record is IKeywordedGetter,
        SetName or AddNameTag => target.Record is INamedGetter,
        SetField set => _mutator.CanSet(target.Record, set.Field),
        DistributeItem => _mutator.CanDistributeTo(target.Record),
        AddToFormList => _mutator.IsFormList(target.Record),
        _ => throw new UnreachableException(),
    };

    public WriteResult Write(WriteRequest request)
    {
        var fileName = request.Name + ".esp";
        var patch = ModFactory.Activator(ModKey.FromFileName(fileName), release);
        var keywords = new KeywordResolver(request.Modlist, editorId => _mutator.DefineKeyword(patch, editorId));
        var problems = new List<string>();
        foreach (var edits in request.Edits.GroupBy(e => e.Target))
        {
            if (!request.Records.TryGetValue(edits.Key, out var target))
            {
                problems.Add($"{edits.Key}: record not found");
                continue;
            }
            var record = (IMajorRecord)target.Record.DeepCopy();
            Apply(record, target, [.. edits], keywords);
            if (patch.TryGetTopLevelGroup(record.GetType()) is not { } group)
            {
                problems.Add($"{edits.Key}: {target.RecordType} records cannot be overridden from a plugin");
                continue;
            }
            group.AddUntyped(record);
        }

        Directory.CreateDirectory(request.OutputDirectory);
        patch.WriteToBinary(Path.Combine(request.OutputDirectory, fileName), new BinaryWriteParameters
        {
            MastersListOrdering = new MastersListOrderingByLoadOrder(loadOrder.Active.Select(p => p.ModKey)),
            TargetLanguageOverride = language,
        });
        return new WriteResult([fileName], problems);
    }

    private void Apply(IMajorRecord record, IRecordContext target, IReadOnlyList<Edit> edits, KeywordResolver keywords)
    {
        var effective = EffectiveRecord.Of(target, edits);
        if (record is IKeywordedGetter)
        {
            var wanted = effective.Keywords.Select(keywords.Resolve).ToHashSet();
            foreach (var removed in target.Keywords.Where(k => !wanted.Contains(k)))
            {
                KeywordLists.Remove(record, removed);
            }
            foreach (var added in wanted.Where(k => !target.Keywords.Contains(k)))
            {
                KeywordLists.Add(record, added);
            }
        }
        if (record is INamed named && effective.Name != target.Name)
        {
            named.Name = effective.Name;
        }
        foreach (var (field, value) in effective.Fields)
        {
            _mutator.Set(record, field, value);
        }
        foreach (var edit in edits)
        {
            switch (edit)
            {
                case DistributeItem item:
                    _mutator.Distribute(record, item.Item, item.Level, item.Count);
                    break;
                case AddToFormList add:
                    _mutator.AddToFormList(record, add.Item);
                    break;
                default:
                    break;
            }
        }
    }
}
