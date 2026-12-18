// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;

namespace PatchStudio.Core.Patching;

/// <summary>The modlist one run's Recipes are asked through, gathering what they read of it: the types of the records read, files and folder listings.</summary>
/// <param name="modlist">The modlist as the run's Recipes see it.</param>
internal sealed class InputRecorder(IModlistContext modlist) : ForwardedModlist(modlist)
{
    private readonly ConcurrentDictionary<string, byte> _types = new(StringComparer.Ordinal);

    public IEnumerable<string> Types => _types.Keys;

    public FileReads Read { get; } = new();

    /// <summary>Counts a type as read, such as that of a record asked about.</summary>
    public void Type(string recordType) => _types.TryAdd(recordType, 0);

    public override IRecordContext? Record(FormKey form, string recordType)
    {
        Type(recordType);
        return Inner.Record(form, recordType);
    }

    public override IReadOnlyList<FormKey> Made(string recordType)
    {
        Type(recordType);
        return Inner.Made(recordType);
    }

    public override IReadOnlyList<FormKey>? FormsOf(string recordType)
    {
        Type(recordType);
        return Inner.FormsOf(recordType);
    }

    public override IReadOnlyDictionary<FormKey, IReadOnlySet<ModKey>>? KeywordsUsedOn(string recordType)
    {
        Type(recordType);
        return Inner.KeywordsUsedOn(recordType);
    }

    public override int? QuestsPointingAt(FormKey form)
    {
        Type("Quest");
        return Inner.QuestsPointingAt(form);
    }

    public override bool FileExists(string path)
    {
        Read.File(path);
        return Inner.FileExists(path);
    }

    public override Stream? OpenFile(string path)
    {
        Read.File(path);
        return Inner.OpenFile(path);
    }

    public override InstalledFile? Installed(string path)
    {
        Read.File(path);
        return Inner.Installed(path);
    }

    public override IEnumerable<string> FilesUnder(string folder, bool nested = true)
    {
        Read.Listing(folder, nested);
        return Inner.FilesUnder(folder, nested);
    }
}
