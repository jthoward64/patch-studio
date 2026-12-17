// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.ViewModels.BodySlide;

/// <summary>Where the user moved sliders that the project does not have yet, so a drag is one undo step.</summary>
internal sealed class SliderDraft
{
    private Dictionary<string, SliderValue> _moved = [with(StringComparer.Ordinal)];
    // handed to the project, which has not shown them yet
    private Dictionary<string, SliderValue> _sent = [with(StringComparer.Ordinal)];

    public bool IsEmpty => _moved.Count == 0;

    public void Move(string slider, SliderValue value) => _moved[slider] = value.Over(_moved.GetValueOrDefault(slider));

    /// <returns>The moves since the last time, for the project.</returns>
    public IReadOnlyDictionary<string, SliderValue> Send()
    {
        var sent = _moved;
        _sent = With(_sent, sent);
        _moved = [with(StringComparer.Ordinal)];
        return sent;
    }

    /// <summary>Forgets what was handed to the project, as it shows what it made of it.</summary>
    public void Settle() => _sent = [with(StringComparer.Ordinal)];

    /// <returns>The settings with every move.</returns>
    public OutfitSettings Over(OutfitSettings settings) =>
        _moved.Count + _sent.Count == 0 ? settings : settings with { Sliders = With(With(settings.Sliders, _sent), _moved) };

    /// <returns>The values with others over them.</returns>
    public static Dictionary<string, SliderValue> With(IReadOnlyDictionary<string, SliderValue> values, IReadOnlyDictionary<string, SliderValue> over)
    {
        var all = new Dictionary<string, SliderValue>(values, StringComparer.Ordinal);
        foreach (var (name, value) in over)
        {
            all[name] = value.Over(all.GetValueOrDefault(name));
        }
        return all;
    }
}
