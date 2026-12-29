// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Tools;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.DynDolod;

/// <summary>Sets how a lodlite layer makes distant terrain, objects and trees.</summary>
internal sealed class LodliteViewModel : ReactiveObject
{
    /// <summary>How the window was left.</summary>
    public SaveChoice Saving { get; init; } = new(adding: false);

    /// <param name="worlds">The worlds that can have it.</param>
    /// <param name="settings">What the layer sets so far.</param>
    /// <param name="warning">What is wrong with lodlite's plugin in the modlist; null for nothing.</param>
    public LodliteViewModel(IReadOnlyList<string> worlds, LodliteSettings settings, string? warning = null)
    {
        Warning = warning;
        Worlds = new(worlds, Strings.WorldsAll, worlds, settings.Worlds);
        (Terrain, VertexColors, Trees, Generated, Atlas, Stitched, Map, Seasons, LargeReferences) =
            (settings.Terrain, settings.VertexColors, settings.Trees, settings.Generated, settings.Atlas, settings.Stitched, settings.Map, settings.Seasons, settings.LargeReferences);
        TreeSize = NumberChoice.Nearest(TreeSizes, settings.TreeSize);
    }

    public string? Warning { get; }

    /// <summary>The worlds, without which nothing is made.</summary>
    public WorldChoice Worlds { get; }

    public bool Terrain
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public bool VertexColors
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public bool Trees
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public IReadOnlyList<NumberChoice> TreeSizes { get; } = [.. LodliteSettings.TreeSizes.Select(s => new NumberChoice(s, s.ToString(CultureInfo.CurrentCulture)))];

    public NumberChoice TreeSize
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public bool Generated
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public bool Atlas
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public bool Stitched
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public bool Map
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public bool Seasons
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public bool LargeReferences
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public LodliteSettings Settings => new()
    {
        Worlds = Worlds.Custom,
        Terrain = Terrain,
        VertexColors = VertexColors,
        Trees = Trees,
        TreeSize = (int)TreeSize.Value,
        Generated = Generated,
        Atlas = Atlas,
        Stitched = Stitched,
        Map = Map,
        Seasons = Seasons,
        LargeReferences = LargeReferences,
    };
}
