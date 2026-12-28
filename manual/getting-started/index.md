# What Is PatchStudio

PatchStudio is a graphical patch editor for Skyrim Special Edition and Fallout 4. It is used to make changes to the
items and other records in your load order, such as adding keywords to armor or sorting weapons into categories, and
save them as a plugin or as configuration files for frameworks like KID, SPID, SkyPatcher and RobCo Patcher.

It is meant for interactive changes, letting you see what affects the record and how it will end up. You can browse and
search every record in your load order, view its 3D model and textures, see how things like item sorters will treat it,
and check which mods already change it. Instead of looking up keywords and writing rules yourself, you can use a
dedicated panel to edit Traits, which describe what the item is. PatchStudio adds the keywords and rules that go with
them. You can do this for one record or for a whole selection.

![Three pieces of Fallout 4 armor selected, with an item sorter tag being chosen and the outfit shown in 3D](../images/overview.webp)

## Recipes

Recipes apply Traits or more granular changes automatically, based on things like the name of an item, the keywords it
already has, or the model's mesh. Each run is kept in its own layer, which can be run again, disabled or deleted without
affecting your other changes, PatchStudio can even tell you when you might need to re-run a layer.

## Patchers

Support for individual mods and frameworks is provided by patchers, which are separate modules that can be enabled or
disabled. Most functionality in PatchStudio is a patcher under the hood, including Traits, Recipes, previews and output
formats. For example, the SkyUI patcher shows how an item will appear in the inventory, and the High Heels System
patcher lets you easily tag shoes as heels (see [Patchers](../patchers/index.md)).

## Tools and Health Checks

PatchStudio can run BodySlide, PGPatcher, Pandora, xLODGen, DynDOLOD and other tools on your modlist. The output of each
tool is kept in a layer, and PatchStudio tells you when a layer needs to be built again (see [Update Outdated
Layers](../how-to/update-layers.md)).

[Health Checks](../reference/health.md) report problems in the modlist, such as plugins that cannot load or NPCs with
dark faces, and can fix some of them.

## Modlists, Projects and Layers

PatchStudio loads modlists from Mod Organizer 2, Amethyst or Vortex, or from the game's `Data` folder and `plugins.txt`,
and can load metadata from each manager if configured (e.g. to see the name of the mod as it shows in your mod manager
instead of just a plugin name).

When you open PatchStudio, you can create a project on top of a modlist, which will hold all the edits you make, and can
be exported to one of a number of different formats, including an ESP, spriggit YAML, or Robco/SkyPatcher/etc ini files.

All changes in a project are organized into layers like an image editor, isolating and organizing your changes so you
can easily break up a complex patch into multiple independently editable and removable units.

![The Layers panel, with a KID layer active above the project's plugin layer](../images/layers.webp)

## PatchStudio, Synthesis, and Complex Item Sorter

PatchStudio is additionally capable of loading almost any Synthesis patcher (and in fact uses Synthesis's same framework
under the hood) and integrating it as a layer in your project. Likewise many Complex Item Sorter configurations are
supported (assuming you have said configurations installed), and can be added as layers.

## Is this a replacement for xEdit or the Creation Kit?

Absolutely not! xEdit and the Creation Kit are far more capable tools than PatchStudio, focusing more on creating mods
than just authoring patches for them. PatchStudio on the other hand is designed to be a swiss army knife (an apt though
overused term) of patch authoring. Though it is capable of adding new records and arbitrary edits like xEdit is, it is
in no way the intended use, nor is there any support for any kind of cell editing, serious NPC work, etc.

## Next Steps

To get started, [install PatchStudio](install.md) and then [make your first patch](first-patch.md).
