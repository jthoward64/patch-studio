# Voice Silent Lines

Some Fallout 4 mods add dialogue without voice files. PatchStudio can use
[xVASynth](https://www.nexusmods.com/skyrimspecialedition/mods/44184) to generate them, and LipGenerator to add lip
sync.

## Before You Start

- Install xVASynth and the Fallout 4 voices you want to use.
- To add lip sync, install the [Creation Kit](https://store.steampowered.com/app/1946160/). LipGenerator comes with it.
- On Linux, install the `org.winehq.Wine` Flatpak.
- Close xVASynth if it is open. PatchStudio cannot use it while it is running.

## Generate the Voice Files

1. In the **Layers** panel, click **Run Tool** and choose **xVASynth…**. If PatchStudio cannot find it, choose your
   `xVASynth.exe`.
2. Under **Lines**, tick the plugins you want to generate voices for.
3. Under **Voices**, choose an xVASynth voice for each voice type. If xVASynth has no voice with the same name, PatchStudio
   picks a similar one and marks it **Suggested stand-in**. Choose **Silent** to skip a voice type.
4. Under **Options**, change any of the settings below.
5. Check the number of **Voice files** at the bottom of the window, then click **Add and Build**.

![The Voice Lines window on its Voices tab, with a stand-in suggested for one voice type](../images/voice-lines.webp)

| Option | What it does |
| --- | --- |
| **The player's lines** | generates the player's lines for a female player, a male player or both; they are skipped by default |
| **Lines many voice types can say** | uses one female and one male voice for generic lines, or **Each voice type's own voice** to generate every version |
| **"Many" means more than** | how many voice types a line needs to count as generic |
| **Length of speech** | how slowly the lines are spoken; 2 takes twice as long as 1 |

**Each voice type's own voice** can generate a very large number of files.

## Add Lip Sync

1. Make sure the xVASynth layer is active, then click **Run Tool** and choose **LipGenerator…**. If PatchStudio cannot find
   it, choose the `LipGenerator.exe` in your Creation Kit folder. Do not move it out of that folder.
2. Tick **This project's xVASynth layers**. You can also tick other mods which have voice files without lip sync.
3. Click **Add and Build**.

> [!TIP]
> Lip sync for `.fuz` voice files is stored in the same file as the sound, so your mod will contain a copy of the original
> sound. Check the author's permissions before you share it.

## Change the Lines or Voices

Right-click the layer, choose **Voice Lines…** or **Lip Data…** and change the settings. Then right-click it again and
choose **Build**.

If a layer is marked **Voices missing**, one of its voices is not installed, or a voice type has no voice chosen. Hover
over the marker to see which.
