// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Games.Fallout4;

internal static class Fallout4RecordCopy
{
    /// <summary>A record's own fields, without the records nested in it: a cell's placed references, navmeshes and landscape, a worldspace's cells, a quest's dialog, scenes and branches, a topic's responses.</summary>
    public static IMajorRecordGetter WithoutChildren(IMajorRecordGetter record) => record switch
    {
        ICellGetter cell => cell.DeepCopy(CellMask),
        IWorldspaceGetter world => world.DeepCopy(WorldspaceMask),
        IQuestGetter quest => quest.DeepCopy(QuestMask),
        IDialogTopicGetter topic => topic.DeepCopy(TopicMask),
        _ => record.DeepCopy(),
    };

    // a null sub-mask copies the child; onOverall false leaves it null
    private static readonly Cell.TranslationMask CellMask = new(defaultOn: true)
    {
        Persistent = false,
        Temporary = false,
        NavigationMeshes = new(false, false),
        Landscape = new(false, false),
    };

    private static readonly Worldspace.TranslationMask WorldspaceMask = new(defaultOn: true)
    {
        TopCell = new(false, false),
        SubCells = new(false, false),
    };

    private static readonly Quest.TranslationMask QuestMask = new(defaultOn: true)
    {
        DialogTopics = new(false, false),
        Scenes = new(false, false),
        DialogBranches = new(false, false),
    };

    private static readonly DialogTopic.TranslationMask TopicMask = new(defaultOn: true)
    {
        Responses = new(false, false),
    };
}
