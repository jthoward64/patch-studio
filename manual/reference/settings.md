# Settings

**Settings > Configure PatchStudio…** opens the settings. **Apply** saves your changes and keeps the window open, and
**Defaults** restores a page's defaults.

## General

You can have PatchStudio reopen your last project at startup, choose the default sex for 3D previews, set the language
and set how many undo steps are kept. **Turn on Sync when women's and men's keywords match** turns on **Sync** for you
in the [Outfit view](editor.md#outfit) when a record's keywords are the same for both.

PatchStudio caches things such as mesh shape measurements so that projects open faster. **Clear Caches** deletes them.

## Project

These settings belong to the open project.

| Setting | What it does |
| --- | --- |
| **Name** | the project's name |
| **File names** | the file name for each output type, where it should differ from the project's name |
| **Outfit prefix** | what new outfits' editor IDs start with |
| **IDs from 001** | lets new records use form IDs below 800 |
| **Load in editor** | whether installed patcher configs are read along with the plugins |
| **Cache build data** | keeps data from each build so that the next one only redoes what changed |
| **Reclaim IDs** | reuses the IDs of records you have removed |

The space this project's build data takes is shown next to **Cache build data**. Turning the setting off deletes the
data, and later builds may take longer.

> [!TIP]
> Reclaiming IDs can clash with a patch you have already released which uses them.

## Panel Layouts

Save the current arrangement of panels under a name, apply or delete a saved one and choose which is the default.

## Modlists

Add, change or remove modlists (see [Modlists](modlists.md)).

## Patchers

Lists the installed patchers, with why any are not used by the current modlist and any which failed to load. You can
turn off a patcher entirely, or only its **Suggestions**. Changes apply to projects you open afterwards.

**Mesh shape checks** measure armor from its meshes on the body. Large modlists need 5-10 GB of memory and some video
memory for this. **Traits for mods that aren't installed** lets you make patches for mods you don't have.
