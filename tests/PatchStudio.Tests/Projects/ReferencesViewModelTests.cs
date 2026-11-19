// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Traits;

namespace PatchStudio.Tests.Projects;

public sealed class ReferencesViewModelTests
{
    [Fact]
    public Task AReadThatFailsSaysWhyInPlaceAndTheNextTargetIsStillRead() => Headless.Run(async () =>
    {
        var failing = new TraitsTarget([]);
        var fine = new TraitsTarget([]);
        using var references = new ReferencesViewModel(
            t => ReferenceEquals(t, failing) ? Task.FromException<IReadOnlyList<ReferenceRowViewModel>>(new InvalidOperationException("index gone")) : Task.FromResult<IReadOnlyList<ReferenceRowViewModel>>([]),
            (_, _) => Task.FromResult(0), _ => Task.FromResult<IReadOnlyList<LinkChoice>>([]), _ => { })
        {
            IsShown = true,
        };

        references.Show(failing);
        await Ui.Until(() => references.Status == "index gone", "the failure to show").ConfigureAwait(true);
        references.Show(fine);
        await Ui.Until(() => references.Status == Strings.ReferencesNone, "the next target to be read").ConfigureAwait(true);
    });

    [Fact]
    public Task OpeningReferencesInATabThatFailsSaysWhy() => Headless.Run(async () =>
    {
        var plugin = ModKey.FromFileName("Camp.esp");
        var row = new ReferenceRowViewModel(new IndexedReference(new FormKey(plugin, 0x900), new FormKey(plugin, 0x800), new FormKey(plugin, 0x700), "PlacedObject", [plugin]), "Tent", "Camp");
        using var references = new ReferencesViewModel(
            _ => Task.FromResult<IReadOnlyList<ReferenceRowViewModel>>([row]), (_, _) => Task.FromResult(0), _ => Task.FromResult<IReadOnlyList<LinkChoice>>([]),
            _ => throw new InvalidOperationException("no tab"))
        {
            IsShown = true,
        };
        references.Show(new TraitsTarget([]));
        await Ui.Until(() => references.Rows.Count == 1, "the reference to be listed").ConfigureAwait(true);
        references.SelectedRows = [row];

        references.Open.Run();

        await Ui.Until(() => references.Message == "no tab", "the failure to show").ConfigureAwait(true);
    });
}
