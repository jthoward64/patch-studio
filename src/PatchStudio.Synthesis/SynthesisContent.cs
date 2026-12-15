// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Loqui;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Export;
using PatchStudio.Core.Import;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;

namespace PatchStudio.Synthesis;

/// <summary>What a patcher made, as a generated layer holds it: an Edit per change an Edit kind covers, every other field it changed carried, and the
/// records it created made by the project with their fields carried.</summary>
public static class SynthesisContent
{
    /// <param name="output">What the patcher made, and the records as it found them.</param>
    /// <param name="release">The game.</param>
    /// <returns>The actions, and the records the layer stores for its carried fields.</returns>
    public static (IReadOnlyList<ProjectAction> Actions, IReadOnlyList<IMajorRecordGetter> Stored) Of(SynthesisOutput output, GameRelease release)
    {
        var reader = RecordReaders.For(release);
        var mutator = RecordMutators.For(release);
        List<ProjectAction> actions = [];
        List<IMajorRecordGetter> stored = [];
        foreach (var record in output.Patch.EnumerateMajorRecords())
        {
            IReadOnlyList<string> fields;
            if (record.FormKey.ModKey == ProjectRecords.Plugin)
            {
                var type = LoquiRegistration.GetRegister(record.GetType())!.ClassType;
                actions.Add(new CreateRecord(type.Name, record.FormKey, record.EditorID ?? ""));
                fields = [.. FieldCopy.Differing(Blank(type, record.FormKey, release), record).Where(f => f != "EditorID")];
            }
            else if (output.Before(record.FormKey, record.Registration.GetterType) is { } before)
            {
                actions.AddRange(RecordDiff.Of(before, record, reader, mutator, out var notCovered).Select(e => new AddRule(e)));
                fields = [.. notCovered.Where(c => c.Kind == CarriedKind.Field && c.Field is not null).Select(c => c.Field!)];
            }
            else
            {
                continue;
            }
            if (fields.Count > 0)
            {
                actions.Add(new AddRule(new Rule(new FormIs(record.FormKey), [.. fields.Select(f => new CarryField("", f))])));
                stored.Add(record.DeepCopy());
            }
        }
        return (actions, stored);
    }

    // a record of the type as Mutagen makes a new one, the fields a created record carries being those it sets otherwise
    private static IMajorRecordGetter Blank(Type type, FormKey form, GameRelease release)
    {
        var made = type.GetConstructors().First(c => c.GetParameters() is [{ ParameterType: var key }, { ParameterType.IsEnum: true }] && key == typeof(FormKey));
        var releaseType = made.GetParameters()[1].ParameterType;
        return (IMajorRecordGetter)made.Invoke([form, Enum.Parse(releaseType, release.ToString())]);
    }
}
