// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Reactive;
using PatchStudio.Core.Projects;
using PatchStudio.PgPatcher;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

using PatchStudio.ViewModels.Tools;
namespace PatchStudio.ViewModels.PgPatcher;

/// <summary>Sets how a PGPatcher layer patches meshes: its switches, the meshes it takes, and the mods it treats otherwise than the mod order.</summary>
internal sealed class PgPatcherViewModel : ReactiveObject
{
    /// <summary>How the window was left.</summary>
    public SaveChoice Saving { get; init; } = new(adding: false);

    private readonly IReadOnlyList<string> _mods;

    /// <param name="mods">The modlist's mods.</param>
    /// <param name="patching">How it patches so far.</param>
    public PgPatcherViewModel(IEnumerable<string> mods, MeshPatching patching)
    {
        // one the modlist no longer has stays as it was picked
        _mods = [.. mods.Concat(patching.Mods.SelectMany(m => new[] { m.Mod, m.Other }).OfType<string>()).Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.CurrentCultureIgnoreCase)];
        MeshOptionRow Row(MeshOption option, string name, string? tip = null) => new(option, name, tip, patching.IsOn(option));
        Options =
        [
            Row(MeshOption.Parallax, Strings.PgPatcherParallax),
            Row(MeshOption.ComplexMaterial, Strings.PgPatcherComplexMaterial),
            Row(MeshOption.ParallaxToComplexMaterial, Strings.PgPatcherUpgrade, Strings.PgPatcherUpgradeTip),
            Row(MeshOption.TruePbr, Strings.PgPatcherTruePbr),
            Row(MeshOption.DisablePrePatchedMaterials, Strings.PgPatcherDisablePrePatched, Strings.PgPatcherDisablePrePatchedTip),
            Row(MeshOption.FixMeshLighting, Strings.PgPatcherFixLighting, Strings.PgPatcherFixLightingTip),
            Row(MeshOption.FixSubsurfaceScattering, Strings.PgPatcherFixSubsurface, Strings.PgPatcherFixSubsurfaceTip),
            Row(MeshOption.HairFlowMap, Strings.PgPatcherHairFlow),
            Row(MeshOption.RecalculateBounds, Strings.PgPatcherBounds, Strings.PgPatcherBoundsTip),
        ];
        foreach (var row in Options)
        {
            row.PropertyChanged += (_, _) => Follow();
        }
        Follow();
        (Only, Never) = (string.Join('\n', patching.Only ?? []), string.Join('\n', patching.Never ?? MeshDefaults.Never));
        foreach (var placed in patching.Mods)
        {
            Place(placed);
        }
        AddMod = ReactiveCommand.Create(() => Place(null));
        Check();
    }

    public IReadOnlyList<MeshOptionRow> Options { get; }

    /// <summary>The only meshes patched, one a line; every mesh when empty.</summary>
    public string Only
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    /// <summary>The meshes never patched, one a line.</summary>
    public string Never
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public ObservableCollection<PlacedModRow> Mods { get; } = [];

    public ReactiveCommand<Unit, Unit> AddMod { get; }

    /// <summary>Why it cannot be used as it stands; null when it can.</summary>
    public string? Problem
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(CanSave));
        }
    }

    public bool CanSave => Problem is null;

    /// <summary>What it comes to, with anything set as PGPatcher has it left to PGPatcher.</summary>
    public MeshPatching Patching
    {
        get
        {
            var (only, never) = (Lines(Only), Lines(Never));
            return new()
            {
                Options = Options.Where(o => o.IsOn != MeshDefaults.On.Contains(o.Option)).ToDictionary(o => o.Option, o => o.IsOn),
                Only = only.Count == 0 ? null : only,
                Never = never.SequenceEqual(MeshDefaults.Never) ? null : never,
                Mods = [.. Mods.Select(m => m.Placed).OfType<PlacedMod>()],
            };
        }
    }

    private static List<string> Lines(string text) =>
        [.. text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.OrdinalIgnoreCase)];

    private void Follow()
    {
        bool On(MeshOption option) => Options.First(o => o.Option == option).IsOn;
        Options.First(o => o.Option == MeshOption.ParallaxToComplexMaterial).IsEnabled = On(MeshOption.Parallax) && On(MeshOption.ComplexMaterial);
    }

    private void Place(PlacedMod? placed)
    {
        var row = new PlacedModRow(_mods, placed, r =>
        {
            Mods.Remove(r);
            Check();
        });
        row.PropertyChanged += (_, _) => Check();
        Mods.Add(row);
        Check();
    }

    private void Check() =>
        Problem = Mods.Any(m => m.Placed is null) ? Strings.PgPatcherModIncomplete
            : Mods.GroupBy(m => m.Mod, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1) is { } twice ? Formats.Format(Formats.PgPatcherModTwice, twice.Key)
            : null;
}
