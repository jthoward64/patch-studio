# Import Changes

You don't have to start from nothing. A plugin or rule file you already have can be imported into a project, where each
import gets a layer of its own.

## Import a Plugin

1. Choose **File > Import > Plugin…**.
2. Pick a plugin from your load order and click **Import**.

The plugin's changes are compared with the record as it was before that plugin. Some changes cannot be edited in
PatchStudio. These are listed after the import and kept as they are.

## Import Rule Files

**File > Import** also has an entry for each patcher which reads rule files, such as KID or SkyPatcher. Choose one, tick
the files you want and click **Import**.

![The File menu open at Import, listing a plugin and the kinds of rule files](../images/import-menu.webp)

> [!TIP]
> The original files stay active, so if you import a patch from your game, its rules apply twice until you disable it

To import from a mod which is not in your modlist, choose **File > Import > Rules From a Folder…** and pick its folder,
laid out as it would be in the game's **Data** folder.

## Start a Project From Your Game

When you make a new project, choose **Import from game** under **Start with** to import every rule file PatchStudio
understands.

## Import From Another Project

**File > Import Layers From Zip…** brings chosen layers over from a project which was exported with **File > Export
Project as Zip…**.
