// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using PatchStudio.Core.Projects;
using PatchStudio.ViewModels.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.NpcAppearance;

/// <summary>What an NPC Appearance layer chose: the focused NPC's faces, its Edits or the layer's, and how each face mod is taken.</summary>
internal sealed class NpcAppearanceEditorViewModel : ReactiveObject, IDisposable
{
    public const int EditsTab = 1;

    /// <param name="change">Changes the layer's choices, as one undo step.</param>
    /// <param name="forAll">Chooses an option's mod for every NPC it gives a face.</param>
    /// <param name="borrow">Asks which other NPC's face an NPC takes, and gives it that.</param>
    /// <param name="edits">Makes the Edits list, given whether its tab is the one shown.</param>
    /// <param name="readOnly">Whether the layer cannot be changed.</param>
    public NpcAppearanceEditorViewModel(
        Action<Func<NpcFaceChoices, NpcFaceChoices>> change, Action<NpcOptionRow> forAll, Action<NpcRow> borrow, Func<IObservable<bool>, EditsViewModel> edits, bool readOnly)
    {
        Options = new(change, forAll, borrow, readOnly);
        Mods = new((mod, c) => change(f => f with { Mods = new Dictionary<string, FaceModSettings>(f.Mods, StringComparer.OrdinalIgnoreCase) { [mod] = c(f.SettingsOf(mod)) } }), readOnly);
        Edits = edits(this.WhenAnyValue(e => e.Tab).Select(t => t == EditsTab));
    }

    public NpcOptionsViewModel Options { get; }

    /// <summary>The Edits of the focused NPC or of the layer.</summary>
    public EditsViewModel Edits { get; }

    public NpcModsViewModel Mods { get; }

    /// <summary>The tab shown.</summary>
    public int Tab
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether the Edits tab shows the whole layer's rather than the focused NPC's.</summary>
    public bool EditsOfLayer
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public void Dispose()
    {
        Options.Dispose();
        Edits.Dispose();
    }
}
