# Modlists

A modlist tells PatchStudio which mods and plugins to read. They are managed under **Settings > Configure PatchStudio…
> Modlists**, and [Add a Modlist](../how-to/add-a-modlist.md) shows how to make one.

The ones PatchStudio found by itself are listed alongside your own. You can search the list, and star a modlist to keep
it at the top.

| Source | What you point it at |
| --- | --- |
| **Mod Organizer 2** | the instance's `ModOrganizer.ini` and a profile |
| **Amethyst** | the staging folder and a profile |
| **Vortex** | the game, its folder and `plugins.txt` |
| **Game data** | the game, its folder and `plugins.txt` |

**Vortex** and **Game data** can also take an **INI folder**, and **Vortex** a **Wine prefix**.

Below the fields is the list of the modlist's mods, with their versions and Nexus IDs. Tick **Exclude** to leave a mod
out. Excluding a mod also removes any plugins which depend on it, and these are named under the list.
