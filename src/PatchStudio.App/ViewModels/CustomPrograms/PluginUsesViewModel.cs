// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ReactiveUI.Reactive;
using PatchStudio.Resources;
using PatchStudio.Tools;

namespace PatchStudio.ViewModels.CustomPrograms;

/// <summary>A plugin a program wrote, and what becomes of it.</summary>
internal sealed class PluginUseRow(string name, PluginUse use) : ReactiveObject
{
    public string Name => name;

    public bool IsRecords
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(IsFile));
        }
    } = use == PluginUse.Records;

    public bool IsFile
    {
        get => !IsRecords;
        set => IsRecords = !value;
    }
}

/// <summary>Asks what becomes of the plugins a program wrote.</summary>
/// <param name="program">The program's name.</param>
/// <param name="uses">The plugins, each with what is picked so far.</param>
internal sealed class PluginUsesViewModel(string program, IReadOnlyDictionary<string, PluginUse> uses)
{
    public string Intro { get; } = Formats.Format(Formats.PluginUsesIntro, program);

    public IReadOnlyList<PluginUseRow> Rows { get; } = [.. uses.Select(u => new PluginUseRow(u.Key, u.Value))];

    public IReadOnlyDictionary<string, PluginUse> Uses => Rows.ToDictionary(r => r.Name, r => r.IsRecords ? PluginUse.Records : PluginUse.File, StringComparer.OrdinalIgnoreCase);
}
