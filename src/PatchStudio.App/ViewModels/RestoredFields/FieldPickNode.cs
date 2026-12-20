// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Health;
using PatchStudio.Core.Records.Regressions;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Health;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.RestoredFields;

/// <summary>One field of one record a winning plugin puts back.</summary>
/// <param name="candidate">The field.</param>
/// <param name="on">Whether it starts given back.</param>
/// <param name="changed">Told whether it is given back each time that changes.</param>
internal sealed class FieldPickNode(RestoreCandidate candidate, bool on, Action<bool> changed) : PickNode
{
    private bool _on = on;

    public RestoreCandidate Candidate => candidate;

    public override string Label { get; } = RestoredFieldText.Label(candidate);

    /// <summary>The winner's value.</summary>
    public string Now { get; } = Formats.Format(Formats.RestoredFieldsNow, RestoredFieldText.Value(candidate.Now));

    /// <summary>The value given back, and the plugin that set it.</summary>
    public string Restored { get; } = Formats.Format(Formats.RestoredFieldsFrom, RestoredFieldText.Value(candidate.Restored), candidate.Setter.FileName.String);

    /// <summary>Warning for a field whose setter carries Wrye Bash's tag for it, information for any other.</summary>
    public string Glyph { get; } = HealthGlyph.Of(candidate.Tagged ? HealthLevel.Warning : HealthLevel.Info);

    public string Tip { get; } = candidate.Tagged ? Strings.RestoredFieldsTaggedTip : Strings.RestoredFieldsUntaggedTip;

    public override bool? IsOn
    {
        get => _on;
        set
        {
            if (value is not { } now || now == _on)
            {
                return;
            }
            _on = now;
            this.RaisePropertyChanged();
            changed(now);
            Parent?.FieldChanged();
        }
    }
}
