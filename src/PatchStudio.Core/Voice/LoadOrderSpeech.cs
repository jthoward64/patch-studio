// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Games;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Reading;

namespace PatchStudio.Core.Voice;

/// <summary>What a load order's plugins have to say.</summary>
internal sealed class LoadOrderSpeech : IDisposable
{
    private readonly List<IModDisposeGetter> _opened = [];
    private readonly HashSet<ModKey> _unreadable = [];

    public LoadOrderSpeech(GameData data)
    {
        var reader = new PluginReader(data);
        try
        {
            foreach (var plugin in data.LoadOrder.Active)
            {
                if (Untrusted.Run(() => reader.Open(plugin.ModKey)).TryGet(out var mod, out _))
                {
                    _opened.Add(mod);
                }
                else
                {
                    _ = _unreadable.Add(plugin.ModKey);
                }
            }
            Speech = KnownGames.For(data.Source.Release).VoiceLines.Read(_opened);
        }
        catch
        {
            Close();
            throw;
        }
        Unreadable = [.. data.LoadOrder.Active.Select(p => p.ModKey).Where(_unreadable.Contains)];
    }

    public Speech Speech { get; }

    /// <summary>The plugins read, in load order.</summary>
    public IReadOnlyList<IModDisposeGetter> Plugins => _opened;

    /// <summary>The plugins that could not be read, in load order.</summary>
    public IReadOnlyList<ModKey> Unreadable { get; }

    public void Dispose()
    {
        Speech.Dispose();
        Close();
    }

    private void Close() => _opened.ForEach(m => m.Dispose());
}
