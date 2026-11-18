// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Traits;

namespace PatchStudio.Tests.Projects;

public sealed class ReferencesViewModelTests
{
    [Fact]
    public Task AReadThatFailsSaysWhyInPlaceAndTheNextTargetIsStillRead() => Headless.Run(async () =>
    {
        var failing = new TraitsTarget(null, []);
        var fine = new TraitsTarget(null, []);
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
}
