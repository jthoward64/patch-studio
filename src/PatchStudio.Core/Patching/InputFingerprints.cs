// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Security.Cryptography;
using System.Text;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Caching;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>Fingerprints of what runs read, as the modlist and the project's Edits stand.</summary>
/// <param name="modlist">The modlist.</param>
/// <param name="known">The record as the load order leaves it; null when the modlist lacks it.</param>
/// <param name="edits">The project's Edits on a record, from the layers that count.</param>
internal sealed class InputFingerprints(ModlistContext modlist, Func<FormKey, IRecordContext?> known, Func<FormKey, IEnumerable<AppliedEdit>> edits)
{
    /// <summary>The record's winning plugin, that plugin's stamp and the project's Edits on it; empty when the modlist lacks it.</summary>
    public string Form(FormKey form)
    {
        if (known(form) is not { } record)
        {
            return "";
        }
        var stamp = modlist.Data.Stamp(record.Plugin.FileName)?.Stamp is { } at ? $"{at.Length}:{at.Ticks}" : "";
        var changes = string.Join('\n', edits(form).Select(e => ChangeXml.ToXml(e.Edit.Change).ToString(System.Xml.Linq.SaveOptions.DisableFormatting)));
        return $"{record.Plugin}|{stamp}|{Hash(changes)}";
    }

    /// <summary>The file's mod and stamp; empty when absent.</summary>
    public string File(string path) =>
        modlist.Data.Stamp(path) is { Stamp: { } at } ? $"{modlist.ModOf(path)}|{at.Length}|{at.Ticks}" : modlist.Data.TryGet(path, out _) ? $"{modlist.ModOf(path)}|archived" : "";

    /// <summary>A hash of what the folder holds.</summary>
    public string Listing(string folder) => Hash(string.Join('\n', modlist.Data.FilesUnder(folder).Order(StringComparer.OrdinalIgnoreCase)));

    /// <summary>A hash of the load order and its plugins' stamps.</summary>
    public string LoadOrder() => Hash(LoadOrderStamp.Of(modlist.Data, 0) ?? string.Join('\n', modlist.LoadOrder));

    /// <summary>Inputs of reading only these files, such as an import's.</summary>
    public RunInputs OfFiles(IEnumerable<string> paths) =>
        RunInputs.None with { Files = paths.Distinct(StringComparer.OrdinalIgnoreCase).ToDictionary(p => p, File, StringComparer.OrdinalIgnoreCase) };

    /// <summary>What the recorder saw, each input with its fingerprint now.</summary>
    public RunInputs Of(InputRecorder recorder)
    {
        var reads = recorder.Reads.Values.ToList();
        var forms = reads.SelectMany(r => r.Forms).Distinct().ToDictionary(f => f, Form);
        var files = reads.SelectMany(r => r.Files).Distinct(StringComparer.OrdinalIgnoreCase).ToDictionary(f => f, File, StringComparer.OrdinalIgnoreCase);
        var listings = reads.SelectMany(r => r.Listings).Distinct(StringComparer.OrdinalIgnoreCase).ToDictionary(f => f, Listing, StringComparer.OrdinalIgnoreCase);
        return new RunInputs(
            forms, files, listings, reads.Any(r => r.LoadOrder) ? LoadOrder() : null,
            reads.ToDictionary(r => r.Record, r => new AskedInputs(
                [.. r.Forms.OrderBy(f => f.ToString(), StringComparer.Ordinal)], [.. r.Files.Order(StringComparer.OrdinalIgnoreCase)],
                [.. r.Listings.Order(StringComparer.OrdinalIgnoreCase)], r.LoadOrder)));
    }

    private static string Hash(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..16];
}
