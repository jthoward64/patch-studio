# Vanilla

The game's own keywords, such as weight class, slot, weapon type and vendor.

For Skyrim's Survival Mode, armor made of a material the game mostly counts as warm is suggested **Warm**, and so are hooded
robes. A **Mesh Shape** run also suggests **Cold** for body armor that leaves the arms bare. The game's own choices are not
always consistent, so look through the Cold ones before you keep them.

Skyrim arrows, keys, scrolls, soul gems, spell tomes, potions, poisons and food that have no vendor keyword at all are suggested
the one merchants look for. Items that have another one are left alone, because a mod usually means it. Food whose name says
raw or uncooked is suggested Raw Food. A potion with no value, no weight and no keywords is usually a mod's menu or control
item, so it gets none.

Misc items without one are harder to tell apart by their data, so a model trained on the base game's and open mods' items
reads their name, editor ID, mesh, value, weight, how often they are placed and how many quests use them. It suggests a gem,
ore, hide, animal part, tool, fate card or clutter keyword only where it is at least 90% sure, and the reason says how sure.

[!INCLUDE [Reference](generated/vanilla.md)]
