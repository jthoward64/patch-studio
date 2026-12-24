# Health Checks

**Health Checks** looks over your project and modlist for things which may go wrong in game, such as plugins the game
cannot load, NPCs with dark faces and layers that are out of date. Open it with **View > Health Checks** or the icon at
the bottom right of the window, which shows the worst of what was found.

Each check lists its findings, grouped by kind. Select one to read about it. Some have a button which helps fix it, such
as **Open Record** or **Move Layer**, and **Select Records** selects the records it is about. **Copy List** copies what
is listed.

A mark beside a layer in the [Layers](layers.md) panel means there are findings about it. Click it to list only those,
and **Show All** to see the rest again.

## Checks You Start

Checks which take long to run only do so when you click **Run**. Some also have **Run Full**, which is complete but
slower.

| Check | What it looks for |
| --- | --- |
| **Links** | winning records that link to records no active plugin has |
| **Light Plugins** | light plugins with form IDs they cannot hold, and full plugins which could be light |
| **Dirty Edits** | plugins which delete records of their masters or carry them unchanged |
| **NPC Faces** | NPCs the game draws with a dark face |
| **Poor Fit** | armor the naked body shows through |
| **Voice Lines** | spoken lines without a voice file |
| **Materials and Textures** | materials and textures which can crash the game or not show (Fallout 4) |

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
