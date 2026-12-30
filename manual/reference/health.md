# Health Checks

**Health Checks** looks over your project and modlist for things which may go wrong in game, such as plugins the game
cannot load, NPCs with dark faces and layers that are out of date. Open it with **View > Health Checks** or the icon at
the bottom right of the window. The icon shows how serious the worst finding is.

Each check lists its findings, grouped by kind. Select one to read about it. Some have a button which helps fix it, such
as **Open Record** or **Move Layer**. **Select Records** selects the records it is about. **Copy List** copies what is
listed.

Some findings list what is wrong with each record under its name, such as the items a leveled list is missing and the
plugin that added them. **Installed Rules** lists every rule it is about under the reason, with its file, line number
and text. Click an arrow to hide or show these.

## Compare Versions

Click **Compare Versions** beside a record to see what each plugin does to it. You can also right-click a record in the
record list. The window has a row for each field and a column for each plugin in load order, much like xEdit, and
scrolls sideways when there are many plugins. Your project's layers have columns after the plugins.

A value is bold where a plugin or layer changes it, and red if a later one changes it again. If a
[Merged Lists](tools.md#merged-lists) or [Restored Fields](tools.md#restored-fields) layer would change the record and
your project does not have one yet, a **Merge Preview** or **Restore Preview** column at the end shows what the record
would become with it.

A mark beside a layer in the [Layers](layers.md) panel means there are findings about it. Click it to list only those,
and **Show All** to see the rest again.

## Automatic Checks

These checks run when you open a project, and run again if something changes.

| Check | What it looks for |
| --- | --- |
| **Plugins** | enabled plugins the game cannot load, such as those missing a master, and how many plugin slots you have used |
| **Archives** | archives the game does not load |
| **Script Extender** | DLL plugins which need the script extender or Address Library when it is not installed, or which are for a different version of the game |
| **Installed Frameworks** | rules for a framework you do not have installed, and frameworks installed without any rules |
| **Installed Rules** | rules which are invalid, skipped or random, or which PatchStudio does not support |
| **Leveled List and Inventory Conflicts** | leveled lists, containers and NPC inventories which lose the changes of one plugin because another overrides them |
| **Reverted Changes** | changes one plugin made which a later plugin reverts to the base game's value |
| **BodySlide Outfits** | outfits whose meshes have not been built |
| **Out-of-Date Layers** | layers which need to be built again |
| **Tool Layers** | tool layers with an order or settings which cause them to miss the output of another tool |
| **Outdated Behavior Files** | behavior files you generated outside PatchStudio, such as with Pandora, before behavior patches were installed or removed |
| **Output Load Order** | plugins which load after your project's plugin and may override it |
| **Layers**, **Rules**, **Records** | problems in your project, such as changes which cannot be exported or rules which no longer match any records |
| **Patchers** | patchers which failed to load |
| **Antivirus** | Microsoft Defender slowing down the tools |
| **Scripts** | scripts for a different version of the game, or which are known to break saving (Fallout 4) |
| **Loose Files** | previs and animation files which should be packed in an archive (Fallout 4) |

PatchStudio can fix **Leveled List and Inventory Conflicts** with a [Merged Lists](tools.md#merged-lists) layer, and
**Reverted Changes** with a [Restored Fields](tools.md#restored-fields) layer.

## Checks You Start

Checks which take long to run only do so when you click **Run**. Some also have **Run Full**, which is complete but
slower.

| Check | What it looks for |
| --- | --- |
| **Unresolved References** | records which reference records missing from your load order |
| **Light Plugins** | light plugins with form IDs outside the ESL range, and full plugins which can be ESL-flagged |
| **Dirty Edits** | plugins with deleted records or records identical to master (ITMs) |
| **Dark Face Bug** | NPCs with a dark face in game, because their FaceGen does not match their record |
| **Poor Fit** | armor the body clips through |
| **Voice Lines** | dialogue lines without a voice file |
| **Materials and Textures** | materials and textures which can crash the game or not show (Fallout 4) |
| **Precombines and Previs** | plugins which break cells' precombined meshes or previs, or turn them off (Fallout 4) |

## Hide Findings

| Item | What it does |
| --- | --- |
| **Acknowledge** | hides a finding until what it is about changes |
| **Acknowledge All** | does the same for a whole check or kind |
| **Ignore This Kind** | hides every finding of the kind for good, new ones too |
| **Ignore This Check** | does the same for the whole check |

The ignore items are in the right-click menu. To see hidden findings, turn on **Acknowledged** at the top, where
**Problems**, **Warnings** and **Information** also choose what is listed. **Unacknowledge** and **Stop Ignoring** bring
a finding back.
