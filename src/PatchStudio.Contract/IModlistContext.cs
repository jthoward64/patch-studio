// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract;

/// <summary>The modlist a patcher is opened for: its game, load order and data folder.</summary>
public interface IModlistContext
{
    /// <summary>The game.</summary>
    GameRelease Release { get; }

    /// <summary>The game's language as its INIs name it (<c>General/sLanguage</c>), <c>ENGLISH</c> when they name none; interface
    /// translation files are named after it.</summary>
    string Language { get; }

    /// <summary>The active plugins, in load order.</summary>
    IReadOnlyList<ModKey> LoadOrder { get; }

    /// <summary>Every plugin the load order lists, in its order, enabled or not, each with its masters and why it cannot load if it cannot.</summary>
    IReadOnlyList<ListedPlugin> Plugins => [];

    /// <summary>The runtime frameworks the patchers reproduce, one per DLL, and what is installed for each.</summary>
    IReadOnlyList<RuntimeFramework> RuntimeFrameworks => [];

    /// <summary>The names of the files in the game's folder, beside its executable, such as a script extender's loader, with those mods put there.</summary>
    IReadOnlyList<string> GameFolderFiles => [];

    /// <summary>The version of the game's executable; null when it cannot be read.</summary>
    Version? GameVersion => null;

    /// <summary>The game's script extender; null when PatchStudio knows none for the game.</summary>
    ScriptExtender? ScriptExtender => null;

    /// <summary>The version of the script extender's loader in the game folder; null when it is missing or its version cannot be read.</summary>
    Version? ExtenderVersion => null;

    /// <summary>The loose DLLs in the script extender's plugin folder that export its plugin functions.</summary>
    IReadOnlyList<ExtenderPlugin> ExtenderPlugins => [];

    /// <summary>What programs run outside PatchStudio last ran with, for those whose output in an enabled mod records it.</summary>
    IReadOnlyList<OutsideRun> OutsideRuns => [];

    /// <summary>The archives in the data folder, loaded and not.</summary>
    ArchiveListing Archives => new([], []);

    /// <summary>Every link of the load order's winning records to a form no active plugin gives, by record and then form; reads every plugin's
    /// records, so it is slow the first time on a modlist.</summary>
    IReadOnlyList<UnresolvedLink> UnresolvedLinks() => [];

    /// <summary>Each active plugin's new records, in load order; reads every plugin's records, so it is slow the first time on a modlist.</summary>
    IReadOnlyList<NewForms> NewForms() => [];

    /// <summary>The records of their masters that active plugins mark deleted, in load order; read with <see cref="NewForms"/>.</summary>
    IReadOnlyList<DeletedRecord> DeletedRecords() => [];

    /// <summary>The navmeshes among <see cref="DeletedRecords"/> that no later plugin brings back, except those the game's own plugins delete; when there
    /// is one, reads what <see cref="UnresolvedLinks"/> does.</summary>
    IReadOnlyList<DeletedNavmesh> DeletedNavmeshes() => [];

    /// <summary>The leveled lists, containers and NPC inventories whose merge over the plugins overriding them differs from the winner's, by type and
    /// then record; reads every plugin's records, so it is slow the first time on a modlist.</summary>
    IReadOnlyList<MergedList> MergedLists() => [];

    /// <summary>The records whose winning override puts back fields lower plugins changed on purpose, by record; reads every plugin's records of the
    /// types checked, so it is slow the first time on a modlist.</summary>
    IReadOnlyList<RegressedRecord> Regressions() => [];

    /// <summary>The faults in Fallout 4 cells' precombined meshes, by cell; reads every cell and combined reference of every plugin, so it is slow the first
    /// time on a modlist. Faults a game plugin causes are left out.</summary>
    IReadOnlyList<PrevisFault> PrevisFaults() => [];

    /// <summary>The NPCs whose winning FaceGen mesh lacks a head part their winning record gives them, by NPC; reads every NPC's mesh, so it is slow
    /// the first time on a modlist.</summary>
    FaceGenReading FaceGen() => new([], []);

    /// <summary>The lines actors speak that no mod or loaded archive gives a sound file for; works out who speaks every line of the load order, so it
    /// is slow the first time on a modlist.</summary>
    VoiceReading VoiceLines() => VoiceReading.None;

    /// <summary>BodySlide's outfits as built into the modlist outside any project; null when the host does not read BodySlide. Reads every slider set,
    /// so it is slow the first time on a modlist.</summary>
    BodySlideBuilds? BodySlideBuilds() => null;

    /// <summary>The records active plugins carry unchanged from a master, in load order.</summary>
    /// <param name="full">Compare each with the last of the plugin's masters that has it; otherwise only with the plugin that adds it, which is quicker but also finds records that undo a later master's change.</param>
    IReadOnlyList<IdenticalRecord> IdenticalRecords(bool full) => [];

    /// <summary>Whether the plugin is in the active load order.</summary>
    bool IsActive(ModKey plugin);

    /// <returns>The active plugin with this file name, in any case; null when none is.</returns>
    ModKey? ActivePlugin(string fileName);

    /// <summary>The keyword with this editor ID that wins the load order, if any.</summary>
    FormKey? FindKeyword(string editorId);

    /// <summary>The keyword's editor ID, if the load order defines it.</summary>
    string? KeywordEditorId(FormKey keyword);

    /// <summary>Every keyword in the load order with an editor ID.</summary>
    IEnumerable<FormKey> Keywords { get; }

    /// <param name="path">Relative to the data folder, either separator, any case.</param>
    bool FileExists(string path);

    /// <summary>Whether the file at the path is loose rather than in an archive, for frameworks that read only loose files.</summary>
    /// <param name="path">Relative to the data folder, either separator, any case.</param>
    bool IsLoose(string path);

    /// <summary>Whether the user picked the file to be read, so a framework reads it even where its name would have it skipped, such as a file
    /// named for a plugin not loaded.</summary>
    /// <param name="path">Relative to the data folder, either separator, any case.</param>
    bool IsPicked(string path) => false;

    /// <param name="path">Relative to the data folder, either separator, any case.</param>
    /// <returns>The mod giving the winning file or the archive holding it; null when no mod does, as for the game's own.</returns>
    string? ModOf(string path) => null;

    /// <param name="path">Relative to the data folder, either separator, any case.</param>
    /// <returns>The winning file's CRC-32; null when there is none.</returns>
    uint? Checksum(string path) => null;

    /// <summary>The file version a loose DLL or program carries.</summary>
    /// <param name="path">Relative to the data folder, either separator, any case.</param>
    /// <returns>Null when there is no such loose file, and where its version cannot be read.</returns>
    Version? FileVersion(string path) => null;

    /// <summary>The faults in the materials and textures mods give, by file; reads each of them, so it is slow the first time on a modlist.</summary>
    IReadOnlyList<AssetFault> AssetFaults() => [];

    /// <param name="path">Relative to the data folder, either separator, any case.</param>
    /// <returns>The winning loose or archived file; null when there is none.</returns>
    Stream? OpenFile(string path);

    /// <summary>The installed file at the path, to key what is read from it; null when the modlist installs none there, as for a file a project's
    /// layer gives.</summary>
    /// <param name="path">Relative to the data folder, either separator, any case.</param>
    InstalledFile? Installed(string path) => null;

    /// <summary>Paths of the files under a folder of the data folder; an empty folder is the data folder.</summary>
    /// <param name="folder">Relative to the data folder, either separator, any case.</param>
    /// <param name="nested">Whether files in the folders under it count too, at any depth.</param>
    IEnumerable<string> FilesUnder(string folder, bool nested = true);

    /// <summary>
    /// Paths of the files under a folder of the <c>Edit Scripts</c> folder of the xEdit the mod manager runs for the game, at any depth, such as
    /// tools' own rule files; none where the host knows of no xEdit.
    /// </summary>
    /// <param name="folder">Relative to <c>Edit Scripts</c>, either separator, any case; empty for all of it.</param>
    IEnumerable<string> EditScriptFiles(string folder) => [];

    /// <param name="path">Relative to <c>Edit Scripts</c>, as <see cref="EditScriptFiles"/> gives it.</param>
    /// <returns>The file; null when there is none.</returns>
    Stream? OpenEditScript(string path) => null;

    /// <summary>
    /// Whether to offer Traits for mods the load order lacks, where a patcher knows their records without them and its editor stays useful;
    /// such Traits name the mod in <see cref="TraitInfo.Missing"/>.
    /// </summary>
    bool OffersMissing => false;

    /// <summary>The shape of armor meshes on the body; null where the host does not measure it.</summary>
    MeshShape.IMeshShape? MeshShape => null;

    /// <summary>The value of a mesh's float extra data of a name, in any case, on the first node below its root that carries one, its root's
    /// children and theirs depth first, as HHS reads its height.</summary>
    /// <param name="mesh">Relative to the data folder.</param>
    /// <param name="name">The extra data's name, such as <c>HHS</c>.</param>
    /// <returns>Null when the mesh has none, is missing or does not parse, and where the host cannot tell.</returns>
    float? MeshFloat(string mesh, string name) => null;

    /// <summary>
    /// The keywords the load order's winning records of a type use, each with the plugins those records come from; read once when
    /// first asked. A record uses the keywords it carries; a Fallout 4 object mod for the type uses the keywords it targets.
    /// </summary>
    /// <param name="recordType">A record type's name, such as <c>Armor</c>.</param>
    /// <returns>Null where the host does not offer it or cannot read the type's records.</returns>
    IReadOnlyDictionary<FormKey, IReadOnlySet<ModKey>>? KeywordsUsedOn(string recordType) => null;

    /// <summary>A Fallout 4 keyword's type as the game names it, such as <c>ModAssociation</c>; null for one without a type, and where the host cannot tell.</summary>
    string? KeywordType(FormKey keyword) => null;

    /// <summary>The game's own plugins: its implicit masters and the Creation Club plugins it lists; null where the host cannot tell.</summary>
    IReadOnlySet<ModKey>? GamePlugins => null;

    /// <summary>Whether a form is a record of a type in the load order.</summary>
    /// <param name="form">The form.</param>
    /// <param name="recordType">A record type's name, such as <c>Location</c>.</param>
    /// <returns>Null where the host cannot tell.</returns>
    bool? IsRecordType(FormKey form, string recordType) => null;

    /// <summary>
    /// Every form a record of which carries this editor ID, in any case, in the order the game meets them: by the load order position
    /// of the first record of each form carrying it, overrides included, whatever the winning record's editor ID. Cells, quests,
    /// worldspaces, dialogue, landscape, navigation meshes, scenes and placed references are not found.
    /// </summary>
    /// <remarks>The host reads every plugin's editor IDs on the first call. Which of them a framework finds is the game's matter.</remarks>
    /// <returns>Empty when no record carries it, and where the host cannot tell.</returns>
    IReadOnlyList<FormKey> FormsNamed(string editorId) => [];

    /// <summary>A record of a type as the load order leaves it, before any Edit or runtime layer; <see cref="RecipeAsk.Modlist"/> gives it as the record
    /// asked about sees it.</summary>
    /// <param name="form">The record.</param>
    /// <param name="recordType">Its type's name, such as <c>FormList</c>; a record of another type is not found.</param>
    /// <returns>Null when the load order has no such record, and where the host cannot tell.</returns>
    IRecordContext? Record(FormKey form, string recordType) => null;

    /// <summary>The forms a link holds across the load order's records of a type, before any Edit or runtime layer.</summary>
    /// <param name="recordType">The records' type's name, such as <c>ConstructibleObject</c>.</param>
    /// <param name="link">The link.</param>
    /// <remarks>The host reads every record of the type on the first call.</remarks>
    /// <returns>Null where the host cannot tell.</returns>
    IReadOnlySet<FormKey>? LinkValues(string recordType, Edits.RecordLink link) => null;

    /// <summary>The game's id for a Fallout 4 object mod property name, as <see cref="Edits.ObjectModProperty.Name"/> gives it.</summary>
    /// <param name="recordType">The mod's type: <c>WeaponModification</c>, <c>ArmorModification</c> or <c>NpcModification</c>.</param>
    /// <param name="name">The property's name.</param>
    /// <returns>Null for a name the mod type does not take, and where the host cannot tell.</returns>
    int? ObjectModPropertyId(string recordType, string name) => null;

    /// <summary>The load order's winning records of a type, before any Edit or runtime layer; null for a type the game does not list, and where the host cannot tell.</summary>
    IReadOnlyList<FormKey>? FormsOf(string recordType) => null;

    /// <summary>The records of a type the layers below the one asked about make, through <see cref="RecipeAsk.Modlist"/>; none otherwise.</summary>
    /// <remarks><see cref="Record"/> gives each as the record asked about sees it.</remarks>
    IReadOnlyList<FormKey> Made(string recordType) => [];

    /// <summary>The name of a Fallout 4 object mod property by the game's id.</summary>
    /// <returns>Null for an id the mod type does not have, and where the host cannot tell.</returns>
    string? ObjectModPropertyName(string recordType, int id) => null;

    /// <summary>The cell a placed reference is placed in, and that cell's worldspace.</summary>
    /// <remarks>The host reads every plugin's references on the first call.</remarks>
    /// <returns>Null for a form that is no placed reference, and where the host cannot tell.</returns>
    ReferencePlacement? Placement(FormKey reference) => null;

    /// <summary>How many references in the load order place a base object, before any Edit or runtime layer.</summary>
    /// <remarks>The host reads every plugin's references on the first call.</remarks>
    /// <returns>Null where the host cannot tell.</returns>
    int? TimesPlaced(FormKey baseObject) => null;

    /// <summary>
    /// How many quests point at a record, through any link a quest's winning record holds, such as an alias, a script property
    /// or a condition; a link to a placed reference points at the reference's base object. Before any Edit or runtime layer.
    /// </summary>
    /// <remarks>The host reads every winning quest on the first call.</remarks>
    /// <returns>Null where the host cannot tell.</returns>
    int? QuestsPointingAt(FormKey form) => null;
}
