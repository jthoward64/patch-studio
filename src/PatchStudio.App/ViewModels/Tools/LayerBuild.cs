// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Tools;

/// <summary>How the files a program builds for a layer stand, worded for its row.</summary>
/// <param name="Detail">How much is built; null when nothing is.</param>
/// <param name="Tag">What is not as it should be; null when nothing is.</param>
/// <param name="Reasons">More on that.</param>
internal sealed record LayerBuild(string? Detail, string? Tag, string? Reasons)
{
    /// <summary>Whether building it again is called for: built files edited by hand, or voices to install or choose, alone are not a reason.</summary>
    public bool Needed => Tag is not null && Tag != Strings.ToolEdited && Tag != Strings.SynthVoicesMissing;

    /// <param name="detail">As <see cref="Detail"/>.</param>
    /// <param name="wrong">What can be wrong, the worst first: whether it is, its tag and why.</param>
    public static LayerBuild Of(string? detail, IEnumerable<(bool Holds, string Tag, string? Reason)> wrong)
    {
        var found = wrong.Where(w => w.Holds).ToList();
        var reasons = found.Select(w => w.Reason).OfType<string>().ToList();
        return new(detail, found.Count > 0 ? found[0].Tag : null, reasons.Count > 0 ? string.Join('\n', reasons) : null);
    }
}
