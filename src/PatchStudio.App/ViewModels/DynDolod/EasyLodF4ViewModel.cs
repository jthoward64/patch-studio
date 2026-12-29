// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Tools;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.DynDolod;

/// <summary>Sets how an EasyLODF4 layer makes distant terrain, objects and grass.</summary>
internal sealed class EasyLodF4ViewModel : ReactiveObject
{
    /// <summary>How the window was left.</summary>
    public SaveChoice Saving { get; init; } = new(adding: false);

    /// <param name="worlds">The worlds that can have it.</param>
    /// <param name="settings">What the layer sets so far.</param>
    /// <param name="saves">The folder the game's saves are in; null when it is not known.</param>
    public EasyLodF4ViewModel(IReadOnlyList<string> worlds, EasyLodF4Settings settings, string? saves = null)
    {
        SavesFolder = Path.GetDirectoryName(settings.Save) ?? saves;
        Worlds = new(worlds, Strings.WorldsAll, worlds, settings.Worlds);
        Worlds.PropertyChanged += (_, _) => this.RaisePropertyChanged(nameof(CanSave));
        (Terrain, Objects, Generated, Grass, Carpet, Debris, Settlements, Save) =
            (settings.Terrain, settings.Objects, settings.Generated, settings.Grass, settings.GrassCarpet, settings.GrassDebris, settings.Settlements, settings.Save);
        Detail = NumberChoice.Nearest(Details, (int)settings.Detail);
        TextureSize = NumberChoice.Nearest(TextureSizes, settings.TextureSize);
        Density = NumberChoice.Nearest(Densities, settings.GrassSpacing);
        Thickness = NumberChoice.Nearest(Thicknesses, settings.GrassFullness);
        Height = NumberChoice.Nearest(Heights, settings.GrassHeight);
    }

    public WorldChoice Worlds { get; }

    public bool Terrain
    {
        get;
        set => Set(ref field, value);
    }

    public bool Objects
    {
        get;
        set => Set(ref field, value);
    }

    public bool Generated
    {
        get;
        set => Set(ref field, value);
    }

    public IReadOnlyList<NumberChoice> Details { get; } =
    [
        new((int)GeneratedDetail.Normal, Strings.EasyLodF4Normal), new((int)GeneratedDetail.High, Strings.LodHigh),
        new((int)GeneratedDetail.Ultra, Strings.EasyLodF4Ultra), new((int)GeneratedDetail.Maximum, Strings.EasyLodF4Maximum),
    ];

    public NumberChoice Detail
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public IReadOnlyList<NumberChoice> TextureSizes { get; } =
        [.. EasyLodF4Settings.TextureSizes.Select(s => new NumberChoice(s, s == 0 ? Strings.EasyLodF4Off : s.ToString(CultureInfo.CurrentCulture)))];

    public NumberChoice TextureSize
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public bool Grass
    {
        get;
        set => Set(ref field, value);
    }

    public IReadOnlyList<NumberChoice> Densities { get; } =
    [
        .. EasyLodF4Settings.GrassSpacings.Zip(
            [Strings.EasyLodF4DensityLowest, Strings.EasyLodF4DensityLow, Strings.EasyLodF4DensityNormal, Strings.EasyLodF4DensityHigh, Strings.EasyLodF4DensityHighest],
            (spacing, name) => new NumberChoice(spacing, name)),
    ];

    public NumberChoice Density
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public IReadOnlyList<NumberChoice> Thicknesses { get; } = [.. EasyLodF4Settings.GrassFullnesses.Select(Times)];

    public NumberChoice Thickness
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public IReadOnlyList<NumberChoice> Heights { get; } = [.. EasyLodF4Settings.GrassHeights.Select(Times)];

    public NumberChoice Height
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public bool Carpet
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public bool Debris
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public bool Settlements
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The save it follows; null for none.</summary>
    public string? Save
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(SaveName));
            this.RaisePropertyChanged(nameof(HasSave));
        }
    }

    public string SaveName => Save is { } save ? Path.GetFileNameWithoutExtension(save) : Strings.EasyLodF4SaveNone;

    public bool HasSave => Save is not null;

    /// <summary>The folder a save is first looked for in; null when none is known.</summary>
    public string? SavesFolder { get; }

    /// <summary>Whether objects without LOD get some, which their detail is for.</summary>
    public bool Generates => Objects && Generated;

    /// <summary>Whether grass is made, which is drawn with the objects.</summary>
    public bool Grows => Objects && Grass;

    /// <summary>Whether it makes anything.</summary>
    public bool CanSave => (Terrain || Objects) && Worlds.HasAny;

    public EasyLodF4Settings Settings => new()
    {
        Worlds = Worlds.Custom,
        Terrain = Terrain,
        Objects = Objects,
        Generated = Generated,
        Detail = (GeneratedDetail)(int)Detail.Value,
        TextureSize = (int)TextureSize.Value,
        Grass = Grass,
        GrassSpacing = (int)Density.Value,
        GrassFullness = Thickness.Value,
        GrassHeight = Height.Value,
        GrassCarpet = Carpet,
        GrassDebris = Debris,
        Save = Save,
        Settlements = Settlements,
    };

    private static NumberChoice Times(double times) => new(times, times.ToString(CultureInfo.CurrentCulture) + "\u00d7");

    private void Set(ref bool field, bool value)
    {
        this.RaiseAndSetIfChanged(ref field, value);
        this.RaisePropertyChanged(nameof(Generates));
        this.RaisePropertyChanged(nameof(Grows));
        this.RaisePropertyChanged(nameof(CanSave));
    }
}
