# FallUI Item Sorter (FIS)

Item name tags that FallUI sorts and displays by.

Where no Complex Sorter rule tags an item, PatchStudio's own rules can. Armor and weapons are tagged by the slots they take,
their keywords and their armor rating. A food item with no value, weight or keywords is a menu entry rather than something
to eat (mods use them for hotkeys and settings), so it is tagged a device. Other food and misc items are read by a model
trained on the base game's and open mods' items, which looks at the name, editor ID, mesh, value, weight, effects, how often
an item is placed, how many quests use it and how many of its plugin's other items look like it. It suggests a tag only
where it is at least 80% sure, and the reason says how sure.

[!INCLUDE [Reference](generated/fis.md)]
