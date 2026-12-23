// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.VoiceSynth;
using Shouldly;

namespace PatchStudio.Core.Tests.VoiceSynth;

/// <summary>Which installed voice is suggested for a voice type, by its name or by who has it.</summary>
public sealed class VoiceSuggestionsTests : IDisposable
{
    private readonly SilentModlist _modlist = new();

    public void Dispose() => _modlist.Dispose();

    [Fact]
    public void AVoiceTypeGetsTheVoiceOfItsNameHoweverItIsWrittenAndOneWithNoneAVoiceOfItsSexAndRace()
    {
        _modlist.Add("Preston", "NPCMPrestonGarvey", "Bob");
        _modlist.Add("Guard", "GuardMaleDiamondCity01", "Bob");
        _modlist.Add("Grandma", "FemaleOldKindly", "Ann");
        _modlist.Add("MissGhoul", "MyModGhoulLady", "Hancock");
        _modlist.Add("Sue", "MyModSue", "Ann");
        _modlist.Add("Sam", "MyModSam", "Bob");
        var suggest = Suggest("Preston", "MaleGuardDiamondCity01", "MaleGuardDiamondCity02", "FemaleOld", "MaleGhoul", "FemaleBoston", "MaleBoston", "Nate", "Nora", "Piper");

        Shown(suggest, "NPCMPrestonGarvey").ShouldBe("Preston own");
        Shown(suggest, "GuardMaleDiamondCity01").ShouldBe("MaleGuardDiamondCity01 own");
        Shown(suggest, "FemaleOldKindly").ShouldBe("FemaleOld");
        Shown(suggest, "npcfpiper").ShouldBe("Piper own");
        Shown(suggest, "PlayerVoiceMale01").ShouldBe("Nate own");
        Shown(suggest, "PlayerVoiceFemale01").ShouldBe("Nora own");
        Shown(suggest, "MyModGhoulLady").ShouldBe("MaleGhoul");
        Shown(suggest, "MyModSue").ShouldBe("FemaleBoston");
        Shown(suggest, "MyModSam").ShouldBe("MaleBoston");
        (suggest.Shared(female: true)?.Name, suggest.Shared(female: false)?.Name).ShouldBe(("FemaleBoston", "MaleBoston"));
    }

    [Fact]
    public void WithNoVoiceOfItsRaceItGetsOneOfItsSexAndWithNoneOfThatNone()
    {
        var suggest = Suggest("MaleBoston");

        Shown(suggest, "MaleGhoul").ShouldBe("MaleBoston");
        Shown(suggest, "FemaleBoston").ShouldBeNull();
        Shown(suggest, "NoSuchVoice").ShouldBeNull();
        suggest.Shared(female: true).ShouldBeNull();
    }

    private static string? Shown(VoiceSuggestions suggest, string type) => suggest.For(type) is { } voice ? voice.Voice.Name + (voice.IsOwn ? " own" : "") : null;

    private VoiceSuggestions Suggest(params string[] voices)
    {
        _ = _modlist.Says("Talk.esp", "Hi", "Bob");
        var session = new ProjectSession(GameData.Load(_modlist.Write().Open().Source), new Project("P", null, [], []), _modlist.Tree.Path("project"), []);
        return new(ModlistVoices.Of(session.Records), [.. voices.Select(v => new SynthVoice("f4_" + v, v, "xVAPitch", v))]);
    }
}
