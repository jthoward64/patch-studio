// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Inspection;

namespace PatchStudio.ViewModels.Inspection;

/// <summary>Shows one record's fields with their effective values and what set each, and each layer's value on request, filtered.</summary>
internal sealed class InspectorViewModel() : RecordRowsViewModel<InspectorRowViewModel>(s => s.InspectAsync())
{
    protected override InspectorRowViewModel Row(InspectedField field, int depth, IReadOnlyList<string> layers, bool expanded, Action toggle) =>
        InspectorRowViewModel.Of(field, depth, layers, expanded, toggle);

    protected override IEnumerable<InspectorRowViewModel> Under(InspectedField field, int depth, IReadOnlyList<string> layers) =>
        Enumerable.Range(0, layers.Count).Select(i => InspectorRowViewModel.Layer(field, i, depth, layers));
}
