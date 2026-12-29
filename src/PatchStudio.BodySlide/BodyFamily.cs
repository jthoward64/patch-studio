// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using Mutagen.Bethesda;
using PatchStudio.Core.Projects;

namespace PatchStudio.BodySlide;

/// <summary>Bodies whose outfits share sliders, and so are told apart by what names them.</summary>
/// <param name="Marker">A slider nearly all their outfits have, and hardly any of other bodies.</param>
/// <param name="Bodies">Each with the words for it, one whose words can hold another's first.</param>
/// <param name="Otherwise">The body of an outfit nothing names, by its sliders.</param>
internal sealed partial record BodyFamily(string Marker, IReadOnlyList<(BodyType Body, Regex Words)> Bodies, Func<IReadOnlySet<string>, BodyType> Otherwise)
{
    private static readonly IReadOnlyList<BodyFamily> Skyrim =
    [
        new("VanillaSSELo", [(BodyType.ThreeBA, ThreeBA()), (BodyType.Cbbe, Cbbe())], s => s.Contains("LabiaTightUp") || s.Contains("Labiapuffyness") ? BodyType.ThreeBA : BodyType.Cbbe),
        new("UNP Low", [(BodyType.Bhunp, Bhunp()), (BodyType.Unp, Unp())], _ => BodyType.Unp),
        new("Weight 0 to 1", [(BodyType.Himbo, Himbo())], _ => BodyType.Himbo),
    ];

    private static readonly IReadOnlyList<BodyFamily> Fallout4 =
    [
        new("VanillaFo4", [(BodyType.Twb, Twb()), (BodyType.Cbbe, Cbbe())], _ => BodyType.Cbbe),
        new("SeveNBase Bombshell", [(BodyType.FusionGirl, FusionGirl())], _ => BodyType.FusionGirl),
        new("BTARYAYDA", [(BodyType.BodyTalk, BodyTalk())], _ => BodyType.BodyTalk),
    ];

    /// <summary>The body an outfit is made for.</summary>
    /// <param name="game">The game.</param>
    /// <param name="sliders">The names of the outfit's sliders.</param>
    /// <param name="names">What can name the body, the most telling first.</param>
    /// <returns>Null when nothing tells, or it is as much one as another.</returns>
    public static BodyType? BodyOf(GameCategory game, IReadOnlySet<string> sliders, IEnumerable<string> names)
    {
        var all = game == GameCategory.Skyrim ? Skyrim : Fallout4;
        var family = all.Where(f => sliders.Contains(f.Marker)).ToList() is [var only] ? only : null;
        foreach (var name in names)
        {
            var words = Separators().Replace(name, " ");
            var named = (family is null ? all : [family]).Select(f => f.Named(words)).OfType<BodyType>().ToList();
            if (named.Count > 0)
            {
                return named is [var body] ? body : null;
            }
        }
        return family?.Otherwise(sliders);
    }

    private BodyType? Named(string words) => Bodies.Where(b => b.Words.IsMatch(words)).Select(b => (BodyType?)b.Body).FirstOrDefault();

    [GeneratedRegex("[^a-zA-Z0-9]+")]
    private static partial Regex Separators();

    [GeneratedRegex(@"3ba|3bbb|\b3b\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ThreeBA();

    [GeneratedRegex("cbbe", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Cbbe();

    [GeneratedRegex("bhunp", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Bhunp();

    [GeneratedRegex(@"\bu?unp|unp[bc]?\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Unp();

    [GeneratedRegex("himbo", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Himbo();

    [GeneratedRegex(@"\btwb\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Twb();

    [GeneratedRegex(@"fusion ?girl|\bfg|fg\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex FusionGirl();

    [GeneratedRegex(@"body ?talk|\bbt\d?\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BodyTalk();
}
