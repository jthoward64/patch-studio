// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Loqui;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;

namespace PatchStudio.Core.Import;

/// <summary>What a plugin's records give a generated layer: an Edit per change an Edit kind covers, every other field carried from a stored copy,
/// and the records it creates made by the project with their fields carried.</summary>
/// <param name="release">The game.</param>
public sealed class PluginContent(GameRelease release)
{
    private readonly IRecordReader _reader = RecordReaders.For(release);
    private readonly IRecordMutator _mutator = RecordMutators.For(release);
    private readonly List<ProjectAction> _actions = [];
    private readonly List<IMajorRecordGetter> _stored = [];
    private readonly List<(string RecordType, CarriedChange Change)> _uncovered = [];

    public IReadOnlyList<ProjectAction> Actions => _actions;

    /// <summary>The records the layer stores for its carried fields.</summary>
    public IReadOnlyList<IMajorRecordGetter> Stored => _stored;

    /// <summary>The changes neither an Edit nor a carried field brings in, each with its record's type.</summary>
    public IReadOnlyList<(string RecordType, CarriedChange Change)> Uncovered => _uncovered;

    /// <summary>A record the plugin makes; one under <see cref="ProjectRecords.Plugin"/> with nothing before it is created, others are diffed against
    /// <paramref name="before"/>.</summary>
    /// <param name="after">The plugin's record.</param>
    /// <param name="before">The record as it was before the plugin; null for one it creates.</param>
    /// <exception cref="Mutagen.Bethesda.Plugins.Exceptions.RecordException">Either record cannot be read in full.</exception>
    public void Add(IMajorRecordGetter after, IMajorRecordGetter? before)
    {
        ArgumentNullException.ThrowIfNull(after);
        var type = LoquiRegistration.GetRegister(after.GetType())!.ClassType;
        IReadOnlyList<string> fields;
        if (after.FormKey.ModKey == ProjectRecords.Plugin && before is null)
        {
            _actions.Add(new CreateRecord(type.Name, after.FormKey, after.EditorID ?? ""));
            fields = [.. FieldCopy.Differing(Blank(type, after.FormKey), after).Where(f => f != "EditorID")];
        }
        else if (before is not null)
        {
            var edits = RecordDiff.Of(before, after, _reader, _mutator, out var notCovered);
            _actions.AddRange(edits.Select(e => new AddRule(e)));
            fields = [.. notCovered.Where(c => c.Kind == CarriedKind.Field && c.Field is not null).Select(c => c.Field!)];
            _uncovered.AddRange(notCovered.Where(c => c.Kind != CarriedKind.Field).Select(c => (type.Name, c)));
        }
        else
        {
            return;
        }
        if (fields.Count > 0)
        {
            _actions.Add(new AddRule(new Rule(new FormIs(after.FormKey), [.. fields.Select(f => new CarryField(f))])));
            _stored.Add(after.DeepCopy());
        }
    }

    // a record of the type as Mutagen makes a new one, the fields a created record carries being those it sets otherwise
    private IMajorRecordGetter Blank(Type type, FormKey form)
    {
        var made = type.GetConstructors().First(c => c.GetParameters() is [{ ParameterType: var key }, { ParameterType.IsEnum: true }] && key == typeof(FormKey));
        var releaseType = made.GetParameters()[1].ParameterType;
        return (IMajorRecordGetter)made.Invoke([form, Enum.Parse(releaseType, release.ToString())]);
    }
}
