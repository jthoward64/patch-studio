<!-- Written by manual/patchers.sh; edit the page which includes this instead -->

## Skyrim

### Traits

#### Weight class

Used by Juggernaut and Agile Defender (armor rating of Heavy and Light pieces), Well Fitted, Custom Fit, Conditioning and Unhindered. Mage Armor boosts flesh spells only when neither Heavy nor Light is worn. Clothing and Jewelry are unused by the base game. The trained skill depends on armor type, not this keyword.

One of: Clothing, Heavy, Jewelry, Light.

#### Slot

Body part of the piece. Determines available enchantments (for example, Fortify Carry Weight only on gauntlets, boots, rings and necklaces). Well Fitted and Custom Fit require a cuirass, helmet, gauntlets and boots. NPCs comment on nudity when nothing worn has Armor Cuirass or Clothing Body.

One of:

- Armor Boots
- Armor Cuirass
- Armor Gauntlets
- Armor Helmet
- Armor Shield
- Clothing Body
- Clothing Feet
- Clothing Hands
- Clothing Head

#### Armor material

Determines the smithing perk that doubles tempering (such as Steel Smithing) and the matching set for Well Fitted and Custom Fit. An item normally has only one material keyword.

<details>
<summary>One of these 43</summary>

- Bear Stormcloak
- Blades
- Daedric
- Dragonplate
- Dragonscale
- Dwarven
- Ebony
- Elven
- Elven Gilded
- Falmer
- Forsworn
- Glass
- Hide
- Imperial Heavy
- Imperial Light
- Imperial Studded
- Iron
- Iron Banded
- Leather
- MS02 Forsworn
- Orcish
- Penitus
- Scaled
- Steel
- Steel Plate
- Stormcloak
- Studded
- Thieves Guild
- Thieves Guild Leader
- Orcish Light
- Dawnguard
- Falmer Hardened
- Hunter
- Vampire
- Bonemold Heavy
- Bonemold Light
- Chitin Heavy
- Chitin Light
- Morag Tong
- Nordic Heavy
- Nordic Light
- Stalhrim Heavy
- Stalhrim Light

</details>

#### Clothing quality

Unused by the base game, but mods that judge how well dressed someone is may use these keywords.

One of: Poor, Rich.

#### Jewelry and accessories

Necklace, Ring and Circlet determine available enchantments, like slot keywords. Jewelry Expensive is unused by the base game.

Any of: Jewelry Expensive, Circlet, Necklace, Ring.

#### Weapon material

Determines the smithing perk that doubles tempering (such as Steel Smithing). Silver adds extra damage to undead and werewolves.

One of:

- Daedric
- Draugr
- Draugr Honed
- Dwarven
- Ebony
- Elven
- Falmer
- Falmer Honed
- Glass
- Imperial
- Iron
- Orcish
- Silver
- Steel
- Wood
- Dragonbone
- Nordic
- Stalhrim

#### Weapon type

Determines weapon perks: Bladesman (swords), Bone Breaker (maces), Hack and Slash (war axes), two-handed critical perks (greatswords, battleaxes, warhammers) and archery perks (bows). Also checked by some dialogue and kill moves. Animations and skill depend on the weapon's own type, not this keyword.

One of:

- Battleaxe
- Bound Arrow
- Bow
- Dagger
- Greatsword
- Mace
- Staff
- Sword
- War Axe
- Warhammer

#### Fists perk

Determines Fists of Steel's extra unarmed damage. Heavy gauntlets with none of these keywords get no bonus.

One of: Daedric, Dragonplate, Dwarven, Ebony, Iron, Orcish, Steel, Steel Plate.

#### Survival

Survival Mode treats Warm items as warmer and Cold items as colder.

One of: Cold, Warm.

Also any of: Body And Head.

#### Vendor

Many merchants buy only items with a vendor keyword on their list.

One of:

- Armor
- Clothing
- Jewelry
- Staff
- Weapon
- Arrow
- Raw
- Poison
- Potion
- Ingredient
- Recipe
- Scroll
- Spell Tome
- Soul Gem
- Key
- Animal Hide
- Animal Part
- Clutter
- Daedric Artifact
- Fireword
- Food
- Gem
- Ore Ingot
- Tool

Also any of: Book, No Sale.

#### Other

Any of: Daedric Artifact, Magic Disallow Enchanting.

#### Follower gift

Any of:

- Apothecary Special
- Blacksmith Special
- Child Special
- Fletcher Special
- Flower
- Priest Special
- Thief Special
- Universally Valuable
- Warrior Special
- Wizard Special

#### Hearthfire category

Any of: Building, Containers, Exterior, Furniture, Shelf, Smithing, Weapon Racks.

#### Location type

Used by quests, random encounters and dialogue to select locations, such as cleared dungeons for radiant quests or inns for bards. A wrong keyword can send quests to the wrong place.

<details>
<summary>Any of these 46</summary>

- Animal Den
- Bandit Camp
- Barracks
- Castle
- Cemetery
- City
- Clearable
- Dragon Lair
- Dragon Priest Lair
- Draugr Crypt
- Dungeon
- Dwarven Automatons
- Dwelling
- Falmer Hive
- Farm
- Forsworn Camp
- Giant Camp
- Guild
- Habitation
- Habitation Has Inn
- Hagraven Nest
- Hold
- Hold Capital
- Hold Major
- Hold Minor
- House
- Inn
- Jail
- Lumber Mill
- Military Camp
- Military Fort
- Mine
- Orc Stronghold
- Player House
- Settlement
- Ship
- Shipwreck
- Spriggan Grove
- Stewards Dwelling
- Store
- Temple
- Town
- Vampire Lair
- Warlock Lair
- Werebear Lair
- Werewolf Lair

</details>

#### Location set

Used by quests, random encounters and dialogue to select locations, such as cleared dungeons for radiant quests or inns for bards. A wrong keyword can send quests to the wrong place.

One of: Cave, Cave Ice, Dwarven Ruin, Military Camp, Military Fort, Nordic Ruin, Outdoor.

#### Actor type

Determines which spells, perks, kill moves and dialogue affect the actor, such as Turn Undead and silver weapons (Undead) and Banish (Daedra).

Any of:

- Animal
- Cow
- Creature
- DLC1 Boss
- Daedra
- Dragon
- Dwarven
- Familiar
- Ghost
- Giant
- Horse
- Mount
- NPC
- Prisoner
- Troll
- Undead
- Vampire Brute

#### Job

Checked by some dialogue and AI packages. Merchant and trainer roles are set by factions.

Any of:

- Apothecary
- Blacksmith
- Court Wizard
- Farmer
- Fletcher
- Hireling
- Hostler
- Housecarl
- Hunter
- Innkeeper
- Jarl
- Lumberjack
- Merchant
- Miner
- Minstrel
- Misc
- Orc Chief
- Orc Wise Woman
- Priest
- Spell Vendor
- Steward

#### Immunity

Protects the actor from one effect, such as paralysis, soul trap, reanimation, Disintegrate or decapitating kill moves.

Any of:

- Dragon Paired Kill
- Paralysis
- Strong Unrelenting Force
- Distintegrate
- Invisibility
- Reanimate
- No Decapitate
- No Detect Life
- No Soul Trap

#### Alchemy effect

<details>
<summary>Any of these 44</summary>

- Beneficial
- Damage Health
- Damage Magicka
- Damage Stamina
- Duration Based
- Fortify Alchemy
- Fortify Alteration
- Fortify Block
- Fortify Carry Weight
- Fortify Conjuration
- Fortify Destruction
- Fortify Enchanting
- Fortify Heal Rate
- Fortify Health
- Fortify Heavy Armor
- Fortify Illusion
- Fortify Light Armor
- Fortify Lockpicking
- Fortify Magicka
- Fortify Magicka Rate
- Fortify Marksman
- Fortify Mass
- Fortify One Handed
- Fortify Pick Pocket
- Fortify Restoration
- Fortify Smithing
- Fortify Sneak
- Fortify Speechcraft
- Fortify Stamina
- Fortify Stamina Rate
- Fortify Two Handed
- Harmful
- Resist Fire
- Resist Frost
- Resist Magic
- Resist Poison
- Resist Shock
- Restore Health
- Restore Magicka
- Restore Stamina
- Weakness Fire
- Weakness Frost
- Weakness Magic
- Weakness Shock

</details>

#### Enchantment effect

<details>
<summary>Any of these 36</summary>

- Fortify Alchemy
- Fortify Alteration
- Fortify Block
- Fortify Carry Weight
- Fortify Conjuration
- Fortify Destruction
- Fortify Enchanting
- Fortify Heal Rate
- Fortify Health
- Fortify Heavy Armor
- Fortify Illusion
- Fortify Light Armor
- Fortify Lockpicking
- Fortify Magicka
- Fortify Magicka Rate
- Fortify Marksman
- Fortify Mass
- Fortify One Handed
- Fortify Pick Pocket
- Fortify Restoration
- Fortify Smithing
- Fortify Sneak
- Fortify Speechcraft
- Fortify Stamina
- Fortify Stamina Rate
- Fortify Two Handed
- Resist Disease
- Resist Fire
- Resist Frost
- Resist Magic
- Resist Poison
- Resist Shock
- Weakness Fire
- Weakness Frost
- Weakness Magic
- Weakness Shock

</details>

#### Magic effect

Any of:

- Fire
- Frost
- Resist
- Shock
- Alteration
- Conjuration
- Destruction
- Illusion
- Restoration
- Familiar
- Fire
- Frost
- Shock
- Undead

#### Crafted at

Workbench keyword for the recipe. The recipe is listed only at workbenches with this keyword.

<details>
<summary>One of these 221</summary>

- BYOH Building Carpenter
- BYOH Building Drafting
- BYOH Building Interior Part001 Fireplace01
- BYOH Building Interior Part002 Dining Table Chairs01
- BYOH Building Interior Part003 Wall Shelvesx2 01
- BYOH Building Interior Part004 Table Square Chairs01
- BYOH Building Interior Part005 Table Square Chairs02
- BYOH Building Interior Part006 Chest01
- BYOH Building Interior Part007 Chest02
- BYOH Building Interior Part008 Display Table Low01
- BYOH Building Interior Part009 Alchemy Table01
- BYOH Building Interior Part010 Washbasin01
- BYOH Building Interior Part011 Table Round Chairs01
- BYOH Building Interior Part012 Table Square Chairs03
- BYOH Building Interior Part013 Shelf Tall01
- BYOH Building Interior Part014 Weapon Plaquex2 01
- BYOH Building Interior Part015 Desk01
- BYOH Building Interior Part016 Safe01
- BYOH Building Interior Part017 Anvil01
- BYOH Building Interior Part018 Wardrobe Small01
- BYOH Building Interior Part019 Display Wardrobe Small01
- BYOH Building Interior Part020 Cupboard01
- BYOH Building Interior Part021 Wall Shelvesx2 02
- BYOH Building Interior Part022 Wall Shelvesx4 01
- BYOH Building Interior Part023 Shelf Corner01
- BYOH Building Interior Part024 Weapon Plaque01
- BYOH Building Interior Part025 Wardrobe Small02
- BYOH Building Interior Part026 Shelf Tall02
- BYOH Building Interior Part027 Display Case01
- BYOH Building Interior Part028 Chair01
- BYOH Building Interior Part029 Chair02
- BYOH Building Interior Part030 Desk02
- BYOH Building Interior Part031 Display Case02
- BYOH Building Interior Part032 Wardrobe Tall01
- BYOH Building Interior Part033 Enchanting Table01
- BYOH Building Interior Part034 Weapon Plaque02
- BYOH Building Interior Part035 Shelf Corner02
- BYOH Building Interior Part036 Bed Single01
- BYOH Building Interior Part037 Bed Single02
- BYOH Building Interior Part038 Wall Shelvesx3
- BYOH Building Interior Part039 Display Shelf01
- BYOH Building Interior Part040 Cupboard02
- BYOH Building Interior Part041 Cupboard03
- BYOH Building Interior Part042 Dresser01
- BYOH Building Interior Part043 Shelf Tall Display Case01
- BYOH Building Interior Part044 Table End01
- BYOH Building Interior Part045 Bed Double01
- BYOH Building Interior Part046 Chest Long With Bed01
- BYOH Building Interior Part047 Wall Shelvesx4 02
- BYOH Building Interior Part048 Bookshelf01
- BYOH Building Interior Part049 Chair03
- BYOH Building Interior Part050 Wardrobe Tall02
- BYOH Building Interior Part051 Display Wardrobe Small02
- BYOH Building Interior Part052 Table Endx2 01
- BYOH Building Interior Part053 Wardrobe Tall03
- BYOH Building Interior Part054 Weapon Rack Single01
- BYOH Building Interior Part055 Display Table Low02
- BYOH Building Interior Part056 Shelf Tall05
- BYOH Building Interior Part057 Chandelier Large01
- BYOH Building Interior Part058 Chandelier Small01
- BYOH Building Interior Part059 Chandelier Small02
- BYOH Building Interior Part060 Mounted Head Elk Antlers01
- BYOH Building Interior Part061 Mounted Head Elk Male01
- BYOH Building Interior Part062 Mounted Head Goat01
- BYOH Building Interior Part063 Mounted Head Horker01
- BYOH Building Interior Part064 Mounted Head Sabre Cat01
- BYOH Building Interior Part065 Mounted Head Sabre Cat02
- BYOH Building Interior Part066 Mounted Head Wolf01
- BYOH Building Interior Part067 Mounted Head Wolf02
- BYOH Building Interior Part068 Mounted Mudcrab01
- BYOH Building Interior Part069 Mounted Slaughterfish01
- BYOH Building Interior Part070 Mounted Slaughterfish02
- BYOH Building Interior Part072 Barrels01
- BYOH Building Interior Part073 Barrels02
- BYOH Building Interior Part074 Chest03
- BYOH Building Interior Part075 Shelf Small01
- BYOH Building Interior Part076 Mounted Head Bear01
- BYOH Building Interior Part077 Wall Sconcex2 01
- BYOH Building Interior Part078 Table Benches Exterior01
- BYOH Building Interior Part079 Table Low Exterior01
- BYOH Building Interior Part080 Table Low Exterior02
- BYOH Building Interior Part081 Table Low Exterior03
- BYOH Building Interior Part082 Bench Exterior01
- BYOH Building Interior Part083 Bench Exterior02
- BYOH Building Interior Part084 Bench Exterior03
- BYOH Building Interior Part085 Washbasin Exterior01
- BYOH Building Interior Part087 Table Square Exterior01
- BYOH Building Interior Part088 Tanning Rack Exterior01
- BYOH Building Interior Part089 Archery Targetx2 Exterior01
- BYOH Building Interior Part090 Chest With Bed197
- BYOH Building Interior Part091 Chest With Bed198
- BYOH Building Interior Part092 Mounted Slaughterfish Fireplace01
- BYOH Building Interior Part093 Hanging Rack01
- BYOH Building Interior Part094 Bench01
- BYOH Building Interior Part095 Table Low01
- BYOH Building Interior Part096 Wall Sconcex2 02
- BYOH Building Interior Part097 Weapon Rackx2 01
- BYOH Building Interior Part098 Weapon Rackx2 02
- BYOH Building Interior Part099 Mounted Head Elk Male02
- BYOH Building Interior Part100 Table Low02
- BYOH Building Interior Part101 Firepit01
- BYOH Building Interior Part102 Trophy Base Small01
- BYOH Building Interior Part103 Trophy Base Small02
- BYOH Building Interior Part104 Trophy Base Small03
- BYOH Building Interior Part105 Trophy Base Small04
- BYOH Building Interior Part106 Trophy Base Large01
- BYOH Building Interior Part107 Trophy Base Large02
- BYOH Building Interior Part108 Trophy Base Large03
- BYOH Building Interior Part109 Cupboard04
- BYOH Building Interior Part110 Bookshelf02
- BYOH Building Interior Part111 Bookshelf03
- BYOH Building Interior Part112 Bookshelf04
- BYOH Building Interior Part113 Bookshelf Tall01
- BYOH Building Interior Part114 Bookshelf Tall02
- BYOH Building Interior Part115 Bookshelf Tall03
- BYOH Building Interior Part116 Bookshelf Tall04
- BYOH Building Interior Part117 Bookshelf Tall05
- BYOH Building Interior Part118 Wall Sconce01
- BYOH Building Interior Part119 Lamp Stand01
- BYOH Building Interior Part120 Brazier01
- BYOH Building Interior Part121 Brazier02
- BYOH Building Interior Part122 Weapon Rackx3 01
- BYOH Building Interior Part123 Chest With Cupboard020
- BYOH Building Interior Part124 Wall Shelf01
- BYOH Building Interior Part125 Mannequin01
- BYOH Building Interior Part126 Chair Exterior01
- BYOH Building Interior Part127 Display Table Large01
- BYOH Building Interior Part128 Chest With Display Table127
- BYOH Building Interior Part129 Safe With Display Table127
- BYOH Building Interior Part130 Table With Chest01
- BYOH Building Interior Part131 Chest With Table130
- BYOH Building Interior Part132 Chest With Table130
- BYOH Building Interior Part133 Chest With Display Shelf039
- BYOH Building Interior Part134 Chest With Table044
- BYOH Building Interior Part135 Wall Shelvesx2 03
- BYOH Building Interior Part136 Wall Shelvesx2 04
- BYOH Building Interior Part137 Table End02
- BYOH Building Interior Part138 Barrels With Table137
- BYOH Building Interior Part139 Table Round01
- BYOH Building Interior Part140 Lamp Stand02
- BYOH Building Interior Part141 Display Cupboard01
- BYOH Building Interior Part142 Display Cupboard02
- BYOH Building Interior Part143 Weapon Rackx4 01
- BYOH Building Interior Part144 Weapon Rackx4 02
- BYOH Building Interior Part145 Mannequin With Cupboard01
- BYOH Building Interior Part146 Mannequin With Cupboard02
- BYOH Building Interior Part147 Mannequin With Cupboard03
- BYOH Building Interior Part148 Mannequin With Cupboard04
- BYOH Building Interior Part149 Mannequin With Cupboard05
- BYOH Building Interior Part150 Tanning Rack01
- BYOH Building Interior Part151 Grindstone01
- BYOH Building Interior Part152 Armor Workbench01
- BYOH Building Interior Part153 Dresser02
- BYOH Building Interior Part154 Wall Sconcex2 03
- BYOH Building Interior Part155 Safe With Shelf
- BYOH Building Interior Part156 Safe With Shelf
- BYOH Building Interior Part157 Hanging Rack02
- BYOH Building Interior Part158 Chest Exterior01
- BYOH Building Interior Part159 Mounted Mudcrab02
- BYOH Building Interior Part160 Planter Small01
- BYOH Building Interior Part161 Planter Small02
- BYOH Building Interior Part162 Planter Small03
- BYOH Building Interior Part163 Planter Small04
- BYOH Building Interior Part164 Planter Small05
- BYOH Building Interior Part165 Planter Small06
- BYOH Building Interior Part166 Planter Large01
- BYOH Building Interior Part167 Planter Large02
- BYOH Building Interior Part168 Planter Large03
- BYOH Building Interior Part169 Table Nightx2 01
- BYOH Building Interior Part170 Mounted Head Goat02
- BYOH Building Interior Part171 Oven01
- BYOH Building Interior Part172 Mounted Head Horker Fireplace01
- BYOH Building Interior Part173 Hanging Rack03
- BYOH Building Interior Part174 Hanging Rack04
- BYOH Building Interior Part175 Mounted Head Bear02
- BYOH Building Interior Part176 Archery Target01
- BYOH Building Interior Part177 Barrels03
- BYOH Building Interior Part178 Barrels04
- BYOH Building Interior Part179 Smelter01
- BYOH Building Interior Part180 Forge01
- BYOH Building Interior Part181 Safex5 01
- BYOH Building Interior Part182 Safex5 02
- BYOH Building Interior Part183 Weapon Rackx5 01
- BYOH Building Interior Part184 Mead Barrelsx2 01
- BYOH Building Interior Part185 Vampire Coffin01
- BYOH Building Interior Part186 Wall Sconcex2 04
- BYOH Building Interior Part187 Shrine Base01
- BYOH Building Interior Part188 Shrine Julianos
- BYOH Building Interior Part189 Shrine Kynareth
- BYOH Building Interior Part190 Shrine Stendarr
- BYOH Building Interior Part191 Shrine Arkay
- BYOH Building Interior Part192 Shrine Akatosh
- BYOH Building Interior Part193 Shrine Mara
- BYOH Building Interior Part194 Shrine Talos
- BYOH Building Interior Part195 Shrine Zenithar
- BYOH Building Interior Part196 Practice Dummy Child01
- BYOH Building Interior Part197 Bed Child01
- BYOH Building Interior Part198 Bed Child02
- BYOH Building Interior Part199 Wall Sconce Exteriorx2
- BYOH Building Interior Part200 Table Square01
- BYOH Building Interior Part201 Table Square02
- BYOH Building Interior Part202 Table Nightx2 02
- BYOH Building Interior Part203 Bookshelf Tall06
- BYOH Building Interior Part204 Mounted Head Elk Female01
- BYOH Building Interior Part205 Table Night01
- BYOH Building Interior Part206 Shrine Dibella
- BYOH Building Trophy Base1
- BYOH Building Trophy Base2
- BYOH Crafting Oven
- Crafting Cookpot
- Crafting Smelter
- Crafting Smithing Armor Table
- Crafting Smithing Forge
- Crafting Smithing Sharpening Wheel
- Crafting Smithing Skyforge
- Crafting Tanning Rack
- DLC1 Crafting Dawnguard
- DLC1 LD Crafting Forge Aetherium
- DLC2 Staff Enchanter
- Is Grain Mill
- Test Phil Crafting Break It Downer

</details>

#### Advanced

##### Furniture

Determines which idle animations actors play on the furniture.

Any of:

- Bed Roll
- Counter Lean Marker
- DB Shelf
- Executioner
- Force1st Person
- Force3rd Person
- Lay Down Marker
- Ledge Sit
- Resource Object Sawmill
- Special
- Wood Chopping Block

##### Workbench

Determines available recipes, each of which requires a workbench keyword. A forge without Crafting Smithing Forge lists no smithing recipes.

Any of:

- Cookpot
- Smelter
- Smithing Armor Table
- Smithing Forge
- Smithing Sharpening Wheel
- Smithing Skyforge
- Tanning Rack
- Dawnguard
- Smithing Skaal Forge
- Anvil
- Forge
- Workbench

### Recipes

#### Suggested vanilla keywords

Weight class, slot, weapon type, vendor and Warm keywords from item data and name.

#### Material From Name

Material keywords from armor and weapon names.

## Fallout 4

### Traits

#### Object type

Item category. Used by Survival Mode for hunger, thirst and sleep (Food, Drink, Water, Caffeinated, Nuka Cola, Alcohol), by merchants buying food, drink and chems, and by legendary effects for armor and weapons.

One of:

- Alcohol
- Ammo
- Armor
- Armor Leg
- Caffeinated
- Chem
- Drink
- Extra Caffeinated
- Food
- Loose Mod
- Nuka Cola
- Stimpak
- Syringer Ammo
- Water
- Weapon

#### Armor type

Power marks power armor and is checked by perks, critical hits and dialogue. Some guard dialogue checks Hat. Helmet is unused by the base game.

One of: Hat, Helmet, Power.

#### Body part

Legendary armor effects require a body part keyword allowed by the effect's rule.

Any of: Chest, Eyes, Feet, Hands, Head, Necklace, Ring.

#### Weapon type

Determines weapon perks: Gunslinger (pistols), Rifleman (rifles), Commando (automatics), Heavy Gunner (heavy guns), Big Leagues (melee), Iron Fist (unarmed) and later Steady Aim ranks (shotguns). Gunslinger and Rifleman exclude Automatic weapons. Also checked by legendary effects and some dialogue.

<details>
<summary>Any of these 46</summary>

- Alien Blaster
- Assault Rifle
- Automatic
- Ballistic
- Bottlecap Mine
- Broadsider
- Cryo Grenade
- Cryo Mine
- Cryolater
- Explosive
- Fatman
- Flamer
- Flare Gun
- Gamma Gun
- Gatling Laser
- Gauss Rifle
- Grenade
- Hand To Hand
- Heavy Gun
- Junk Jet
- Laser
- Laser Musket
- Melee1 H
- Melee2 H
- Mine
- Minigun
- Missile Launcher
- Molotov
- Nuka Grenade
- Nuka Mine
- Pistol
- Plasma
- Plasma Grenade
- Plasma Mine
- Possibly Very Small Clip Size
- Pulse Grenade
- Pulse Mine
- Railway Rifle
- Rifle
- Ripper
- Shishkebab
- Shotgun
- Sniper
- Syringer
- Thrown
- Unarmed

</details>

#### Mod association

Determines which weapon and armor mods fit the item. Removing a keyword removes its mods from the workbench.

<details>
<summary>Any of these 217</summary>

- DLC01ma Assaultron Blade
- DLC01ma Lightning Gun
- DLC01ma Mr Handy Buzz Blade
- Harpoon Gun
- Lever Gun
- Pole Hook
- Radium Rifle
- Armor Marine Arm
- Armor Marine Helmet
- Armor Marine Leg
- Armor Marine Leg Left
- Armor Marine Leg Right
- Armor Marine Lining Limb
- Armor Marine Lining Limb Arm
- Armor Marine Lining Limb Leg
- Armor Marine Torso
- Armor Trapper Arm
- Armor Trapper Leg
- Armor Trapper Lining Limb
- Armor Trapper Lining Limb Arm
- Armor Trapper Lining Limb Leg
- Armor Trapper Lining Torso
- Armor Trapper Torso
- Acid Soaker
- Commie Whacker
- Disciples Blade
- Handmade Assault Rifle
- Nuka Girl
- Paddle Ball
- Revolver
- Thirst Zapper
- Armor Disciples Arm
- Armor Disciples Leg
- Armor Disciples Torso
- Armor Lining Disciples Limb
- Armor Lining Disciples Limb Arm
- Armor Lining Disciples Limb Leg
- Armor Lining Disciples Torso
- Armor Lining Operators Limb
- Armor Lining Operators Limb Arm
- Armor Lining Operators Limb Leg
- Armor Lining Operators Torso
- Armor Lining Pack Limb
- Armor Lining Pack Limb Arm
- Armor Lining Pack Limb Leg
- Armor Lining Pack Torso
- Armor Operators Arm
- Armor Operators Leg
- Armor Operators Torso
- Armor Pack Arm
- Armor Pack Leg
- Armor Pack Torso
- Pipboy
- 10mm
- 44
- Alien Blaster
- Assault Rifle
- Ballistic Gun
- Baseball Bat
- Baton
- Board
- Boxing Glove
- Broadsider
- Can Have Null Melee Mod
- Can Have Null Muzzle
- Chinese Officer Sword
- Combat Gun
- Combat Rifle
- Cryolator
- Deathclaw Gauntlet
- Deliverer
- Double Barrel Shotgun
- Fatman
- Flamer
- Gamma Gun
- Gatling Laser
- Gauss Rifle
- Handmade Nonshotgun
- Handmade Shotgun
- Hunting Rifle
- Institute Laser Gun
- Junk Jet
- Knife
- Knuckles
- Laser Gun
- Laser Musket
- Laser Musket Muzzle
- Lead Pipe
- Machete
- Minigun
- Mining Helmet
- Missile Launcher
- Not Set Up Yet
- OBSOLETE
- PA Arm
- PA Arm Left
- PA Helmet
- PA Leg
- PA Lining
- PA Material
- PA Misc
- PA Raider
- PA Raider Helmet
- PA Raider L Arm
- PA Raider L Leg
- PA Raider R Arm
- PA Raider R Leg
- PA Raider Torso
- PA T45
- PA T51
- PA T60
- PA Torso
- PA X01
- Pipe Bolt Action
- Pipe Gun
- Pipe Revolver
- Pipe Syringer
- Pipe Wrench
- Plasma Gun
- Pool Cue
- Powerfist
- Railroad Clothing Armor
- Railway Rifle
- Revolutionary Sword
- Ripper
- Rolling Pin
- Shishkebab
- Sledgehammer
- Submachine Gun
- Super Sledge
- Switchblade
- T45 Helmet
- T45 L Arm
- T45 L Leg
- T45 R Arm
- T45 R Leg
- T45 Torso
- T51 Helmet
- T51 L Arm
- T51 L Leg
- T51 R Arm
- T51 R Leg
- T51 Torso
- T60 Helmet
- T60 L Arm
- T60 L Leg
- T60 R Arm
- T60 R Leg
- T60 Torso
- TEMPLATE
- Test Mod
- Tire Iron
- Vault Suit
- Walking Cane
- Weapon Material Swaps
- X01 Helmet
- X01 L Arm
- X01 L Leg
- X01 R Arm
- X01 R Leg
- X01 Torso
- Armor Combat Arm
- Armor Combat Helmet
- Armor Combat Leg
- Armor Combat Leg Left
- Armor Combat Leg Right
- Armor Combat Lining Limb
- Armor Combat Lining Limb Arm
- Armor Combat Lining Limb Leg
- Armor Combat Paint
- Armor Combat Torso
- Armor DC Guard Lining Torso
- Armor DELETEME
- Armor Heavy Raider
- Armor Leather Arm
- Armor Leather Leg
- Armor Leather Paint
- Armor Leather Torso
- Armor Lining Leather Limb
- Armor Lining Leather Limb Arm
- Armor Lining Leather Limb Leg
- Armor Lining Leather Torso
- Armor Lining Metal Limb
- Armor Lining Metal Limb Arm
- Armor Lining Metal Limb Leg
- Armor Lining Metal Torso
- Armor Metal Arm
- Armor Metal Helmet
- Armor Metal Leg
- Armor Metal Paint
- Armor Metal Torso
- Armor Raider Mod Arm
- Armor Raider Mod Leg
- Armor Raider Mod Lining Limb
- Armor Raider Mod Lining Limb Arm
- Armor Raider Mod Lining Limb Leg
- Armor Raider Mod Torso
- Armor Raider Modl Lining Torso
- Armor Railroad SWAT Lining Torso
- Armor Synth Arm
- Armor Synth Helmet
- Armor Synth Leg
- Armor Synth Lining Limb
- Armor Synth Lining Limb Arm
- Armor Synth Lining Limb Leg
- Armor Synth Lining Torso
- Armor Synth Paint
- Armor Synth Torso
- Armor Universal Lining Head
- Armor Universal Lining Limb
- Armor Universal Lining Limb Arm
- Armor Universal Lining Limb Leg
- Armor Universal Lining Torso
- Armor Vault Tec Lining Torso
- Armor Lining
- Meathook
- Workshop Turret

</details>

#### Quickkey

One of: Gun, Melee.

#### VATS

Determines which VATS kill cameras the weapon uses.

Any of: Large Projectile, Laser Beam, Long Burst.

#### Mod skill

Any of: Armor, Energy Guns, Guns, Melee.

#### Power armor

Any of: Atom Cat, Bo S, Ingram, Raider, Vault, Wastelander, Is Power Armor Frame.

#### Survival

Tells Survival Mode which food carries a disease risk, which items quench thirst or add hunger, and which clear sleep effects.

Any of:

- Causes Immunodeficiency
- Disease Risk Chem
- Disease Risk Food High
- Disease Risk Food Standard
- Effect Type Adrenaline
- Effect Type Disease
- Effect Type Hunger
- Effect Type Sleep
- Effect Type Thirst
- Icon Color Orange
- Icon Color Red
- Icon Color Yellow
- Ignore As Food
- Ingested Rads
- Obj Type Sleeping Bag
- Sleep Effect Cleared By Bed
- Sleep Effect Cleared By Mattress
- Sleep Effect Cleared By Sleeping Bag
- Sleep Effect Keyword Exhausted
- Sustenance Type Increases Hunger
- Sustenance Type Increases Thirst
- Sustenance Type Quenches Thirst

#### Addiction

The chem addiction the item counts toward.

Any of:

- Alcohol
- Buffout
- Buzz Bites
- Calmex
- Daddy O
- Day Tripper
- Fury
- Jet
- Lorenzo Serum
- Med X
- Mentats
- Overdrive
- Psycho
- X Cell

#### Companion reaction

Companions react when you use or take items with these keywords, such as chems, drinks or pre-war valuables.

Any of: Chem Bad, Drink, Junk Container, Prewar Item.

#### Other

Any of: Featured Item, Unscrappable Object, No Ricochet, Player Cannot Equip, Anim Helmet Covers Mouth.

#### Location type

Used by quests, encounters and dialogue to select locations. A wrong keyword can send quests to the wrong place.

Any of:

- Bar
- Checkpoint
- Clearable
- Dungeon
- Dungeon Glowing Sea
- House
- Inn
- Interior Cell
- MQ106 Tracking Site
- Region
- Settlement
- Store
- Warehouse
- Workshop
- Workshop No Radio Beacon
- Workshop Robots Only
- Workshop Settlement
- World

#### Location set

Used by quests, encounters and dialogue to select locations. A wrong keyword can send quests to the wrong place.

One of:

- Airport
- Brewery
- Cave
- Encampment
- Factory
- Hospital
- Laboratory
- Military
- Monument
- Natural
- Office
- Park
- Quarry
- Ruins Town
- Ruins Urban
- Salvage Yard
- School
- Ship
- Skyscraper
- Store
- Subway Station
- Telecom
- Tunnels Underground
- Utility
- Vault
- Warehouse
- Waterfront

#### Location encounter

Used by quests, encounters and dialogue to select locations. A wrong keyword can send quests to the wrong place.

Any of:

- Brotherhood Of Steel
- Bugs
- Children Of Atom
- Deathclaw
- Ghouls
- Gunners
- Mirelurks
- Molerats
- Raiders
- Robots
- Super Mutants
- Synths
- Wildlife

#### Actor type

Determines which perks, effects and dialogue affect the actor.

<details>
<summary>Any of these 31</summary>

- Animal
- Brotherhoodof Steel
- Bug
- Child
- Creature
- Deathclaw
- Dog
- Dogmeat
- Feral Dog
- Feral Ghoul
- Feral Ghoul Glowing One
- Ghoul
- Gulper
- Human
- Irradiated
- Liberty Prime
- Mirelurk
- Mirelurk Hunter
- Mirelurk King
- Mirelurk Queen
- Molerat
- NPC
- Rad Scorpion
- Rad Stag
- Robot
- Super Mutant
- Super Mutant Behemoth
- Synth
- Turret
- Vicious Dog Pack
- Yao Guai

</details>

#### Crafted at

Workbench keyword for the recipe. The recipe is listed only at workbenches with this keyword.

One of:

- DLC01 Workshop Workbench Type
- DLC03 VR Workshop Keyword
- DLC04 Workbench Soda
- DLC06 Workshop Workbench Type Vault
- General Work Bench
- Workbench Chemlab
- Workbench Cooking
- Workshop Workbench Type Crafting
- Workshop Workbench Type Decorations
- Workshop Workbench Type Exterior
- Workshop Workbench Type Furniture
- Workshop Workbench Type Interior Only
- Workshop Workbench Type Power
- Workshop Workbench Type Settlement
- Workshop Workbench Type Wire

#### Advanced

##### Instance naming

Used by naming rules to build the displayed item name, such as mod prefixes.

<details>
<summary>Any of these 563</summary>

- Has Mag Barbed
- Has Mag Flechette
- Has Mag Standard
- Has Melee Mod Extra Hooks
- Has Size D
- Armor Marine
- Armor Trapper
- Has Barrel Nuka Nuke
- Has Material Color Blue Pack
- Has Material Color Multicolored Pack
- Has Material Color Red Pack
- Has Material Color Yellow Pack
- Has Material Disciples
- Has Material Operators
- Has Material Pack
- Has Melee Mod Explosive Cherry
- Has Melee Mod Explosive Nuka
- Has Melee Mod Explosive Quantum
- Has Melee Mod Rocket
- Armor Disciples
- Armor Operators
- Armor Pack
- Vault Color Black
- Vault Color Blue
- Vault Color Green
- Vault Color Orange
- Vault Color Purple
- Vault Color Red
- Vault Color White
- Vault Color Yellow
- Vault Condition01
- Vault Condition02
- Vault Condition03
- Vault Condition04
- Vault Condition05
- Vault Condition06
- Vault Condition07
- Vault Condition08
- Vault Condition09
- Vault Condition10
- Vault Dummy Keyword
- Vault Number000 No Number
- Vault Number000 No Number FO3
- Vault Number001
- Vault Number001 FO3
- Vault Number002
- Vault Number002 FO3
- Vault Number003
- Vault Number003 FO3
- Vault Number004
- Vault Number004 FO3
- Vault Number005
- Vault Number005 FO3
- Vault Number006
- Vault Number006 FO3
- Vault Number007
- Vault Number007 FO3
- Vault Number008
- Vault Number008 FO3
- Vault Number009
- Vault Number009 FO3
- Vault Number010
- Vault Number010 FO3
- Vault Number011
- Vault Number011 FO3
- Vault Number012
- Vault Number012 FO3
- Vault Number013
- Vault Number013 FO3
- Vault Number014
- Vault Number014 FO3
- Vault Number015
- Vault Number015 FO3
- Vault Number016
- Vault Number016 FO3
- Vault Number017
- Vault Number017 FO3
- Vault Number018
- Vault Number018 FO3
- Vault Number019
- Vault Number019 FO3
- Vault Number020
- Vault Number020 FO3
- Vault Number021
- Vault Number021 FO3
- Vault Number022
- Vault Number022 FO3
- Vault Number023
- Vault Number023 FO3
- Vault Number024
- Vault Number024 FO3
- Vault Number025
- Vault Number025 FO3
- Vault Number026
- Vault Number026 FO3
- Vault Number027
- Vault Number027 FO3
- Vault Number028
- Vault Number028 FO3
- Vault Number029
- Vault Number029 FO3
- Vault Number030
- Vault Number030 FO3
- Vault Number031
- Vault Number031 FO3
- Vault Number032
- Vault Number032 FO3
- Vault Number033
- Vault Number033 FO3
- Vault Number034
- Vault Number034 FO3
- Vault Number035
- Vault Number035 FO3
- Vault Number036
- Vault Number036 FO3
- Vault Number037
- Vault Number037 FO3
- Vault Number038
- Vault Number038 FO3
- Vault Number039
- Vault Number039 FO3
- Vault Number040
- Vault Number040 FO3
- Vault Number041
- Vault Number041 FO3
- Vault Number042
- Vault Number042 FO3
- Vault Number043
- Vault Number043 FO3
- Vault Number044
- Vault Number044 FO3
- Vault Number045
- Vault Number045 FO3
- Vault Number046
- Vault Number046 FO3
- Vault Number047
- Vault Number047 FO3
- Vault Number048
- Vault Number048 FO3
- Vault Number049
- Vault Number049 FO3
- Vault Number050
- Vault Number050 FO3
- Vault Number051
- Vault Number051 FO3
- Vault Number052
- Vault Number052 FO3
- Vault Number053
- Vault Number053 FO3
- Vault Number054
- Vault Number054 FO3
- Vault Number055
- Vault Number055 FO3
- Vault Number056
- Vault Number056 FO3
- Vault Number057
- Vault Number057 FO3
- Vault Number058
- Vault Number058 FO3
- Vault Number059
- Vault Number059 FO3
- Vault Number060
- Vault Number060 FO3
- Vault Number061
- Vault Number061 FO3
- Vault Number062
- Vault Number062 FO3
- Vault Number063
- Vault Number063 FO3
- Vault Number064
- Vault Number064 FO3
- Vault Number065
- Vault Number065 FO3
- Vault Number066
- Vault Number066 FO3
- Vault Number067
- Vault Number067 FO3
- Vault Number068
- Vault Number068 FO3
- Vault Number069
- Vault Number069 FO3
- Vault Number070
- Vault Number070 FO3
- Vault Number071
- Vault Number071 FO3
- Vault Number072
- Vault Number072 FO3
- Vault Number073
- Vault Number073 FO3
- Vault Number074
- Vault Number074 FO3
- Vault Number075
- Vault Number075 FO3
- Vault Number076
- Vault Number076 FO3
- Vault Number077
- Vault Number077 FO3
- Vault Number078
- Vault Number078 FO3
- Vault Number079
- Vault Number079 FO3
- Vault Number080
- Vault Number080 FO3
- Vault Number081
- Vault Number081 FO3
- Vault Number082
- Vault Number082 FO3
- Vault Number083
- Vault Number083 FO3
- Vault Number084
- Vault Number084 FO3
- Vault Number085
- Vault Number085 FO3
- Vault Number086
- Vault Number086 FO3
- Vault Number087
- Vault Number087 FO3
- Vault Number088
- Vault Number088 FO3
- Vault Number089
- Vault Number089 FO3
- Vault Number090
- Vault Number090 FO3
- Vault Number091
- Vault Number091 FO3
- Vault Number092
- Vault Number092 FO3
- Vault Number093
- Vault Number093 FO3
- Vault Number094
- Vault Number094 FO3
- Vault Number095
- Vault Number095 FO3
- Vault Number096
- Vault Number096 FO3
- Vault Number097
- Vault Number097 FO3
- Vault Number098
- Vault Number098 FO3
- Vault Number099
- Vault Number099 FO3
- Vault Number100
- Vault Number100 FO3
- Vault Number101
- Vault Number101 FO3
- Vault Number102
- Vault Number102 FO3
- Vault Number103
- Vault Number103 FO3
- Vault Number104
- Vault Number104 FO3
- Vault Number105
- Vault Number105 FO3
- Vault Number106
- Vault Number106 FO3
- Vault Number107
- Vault Number107 FO3
- Vault Number108
- Vault Number108 FO3
- Vault Number109
- Vault Number109 FO3
- Vault Number110
- Vault Number110 FO3
- Vault Number111
- Vault Number111 FO3
- Vault Number112
- Vault Number112 FO3
- Vault Number113
- Vault Number113 FO3
- Vault Number114
- Vault Number114 FO3
- Vault Number115
- Vault Number115 FO3
- Vault Number116
- Vault Number116 FO3
- Vault Number117
- Vault Number117 FO3
- Vault Number118
- Vault Number118 FO3
- Vault Number119
- Vault Number119 FO3
- Vault Number120
- Vault Number120 FO3
- Vault Number121
- Vault Number121 FO3
- Vault Number122
- Vault Number122 FO3
- Vault Number123
- Vault Number123 FO3
- Vault Number124
- Vault Number124 FO3
- Vault Number125
- Vault Number125 FO3
- Vault Number126
- Vault Number126 FO3
- Vault Number127
- Vault Number127 FO3
- Vault Number128
- Vault Number128 FO3
- Vault Number129
- Vault Number129 FO3
- Vault Number130
- Vault Number130 FO3
- Has Material Gunner
- DLC04 Has Material Nuka Cola
- DLC04 Has Material Quantum
- Has Barrel Spinning
- Has Barrel Super
- Has Barrel Extended
- Has Barrel Finned
- Has Barrel Flamer
- Has Barrel Improved
- Has Barrel Light
- Has Barrel Long
- Has Barrel MIRV
- Has Barrel MS09 Jack Radiation
- Has Barrel MS09 Push
- Has Barrel Null
- Has Barrel Ported
- Has Barrel Short
- Has Barrel Shotgun
- Has Grip Better1
- Has Grip Better2
- Has Grip Better3 Survivor
- Has Grip Pistol
- Has Grip Recoil
- Has Grip Rifle
- Has Grip Stock Marksmans
- Has Grip Stock Short
- Has Hunting Rifle Short Grip OBSOLETE
- Has Lining Better Blocking
- Has Lining Bio Comm
- Has Lining Brawler
- Has Lining Explosion1
- Has Lining Explosion2
- Has Lining Extra Carry Capacity
- Has Lining Extra Carry Capacity2
- Has Lining Field Gen EMP
- Has Lining Field Gen Radiation
- Has Lining Flame Resistance
- Has Lining Ignore Armor
- Has Lining Less Stagger
- Has Lining Lighter
- Has Lining Lighter2
- Has Lining Reduced Detection
- Has Lining Reduced Fall Damage
- Has Lining Reduced Power Attack
- Has Lining Reduced Sprint
- Has Lining Resistance Damage
- Has Lining Resistance Energy
- Has Lining Resistance Limb Damage
- Has Lining Resistance Radiation
- Has Lining Stabilized
- Has Lining Stealth Move
- Has Logo Swatter
- Has Mag Extra Large
- Has Mag Large
- Has Mag Medium
- Has Mag Quick
- Has Mag Small
- Has Material 0
- Has Material 0 B
- Has Material 1
- Has Material 1 B
- Has Material 2
- Has Material 2 B
- Has Material 3
- Has Material 3 B
- Has Material 4
- Has Material AP Sun Regen
- Has Material Atom Cat
- Has Material BOS Elder
- Has Material BOS Initiate
- Has Material BOS Knight
- Has Material BOS Knight Captain
- Has Material BOS Knight Sgt
- Has Material BOS Paladin
- Has Material BOS Sentinel
- Has Material Cold
- Has Material Color Air Force
- Has Material Color Aluminum
- Has Material Color Black
- Has Material Color Blue
- Has Material Color Camo Blue
- Has Material Color Camo Green
- Has Material Color Camo Tan
- Has Material Color Camo White
- Has Material Color Cedar
- Has Material Color Chrome
- Has Material Color Cobra Blue
- Has Material Color Enclave
- Has Material Color Green
- Has Material Color Grey
- Has Material Color Inferno
- Has Material Color Mahogany
- Has Material Color Natual
- Has Material Color Oak
- Has Material Color Onyx
- Has Material Color Orange
- Has Material Color Outcast
- Has Material Color Patriotic
- Has Material Color Pink
- Has Material Color Pitt Raider
- Has Material Color Purple
- Has Material Color Racing
- Has Material Color Rainbow
- Has Material Color Red
- Has Material Color Scorched Sierra
- Has Material Color Tan
- Has Material Color White
- Has Material Color Yellow
- Has Material Energy
- Has Material Explosives
- Has Material Flames
- Has Material Institute
- Has Material Military
- Has Material Minuteman
- Has Material Rad
- Has Material Raider
- Has Material Railroad
- Has Material Shark
- Has Material Shock
- Has Material Thermal
- Has Material Titanium
- Has Material Vault Tec
- Has Melee Logo
- Has Melee Mod
- Has Melee Mod Blades
- Has Melee Mod Blades Large
- Has Melee Mod Chains
- Has Melee Mod Extra Flame Jets
- Has Melee Mod Extra Heavy Head
- Has Melee Mod Heated
- Has Melee Mod Heavy Head
- Has Melee Mod Hook
- Has Melee Mod Serrated
- Has Melee Mod Serrated Stealth
- Has Melee Mod Shock
- Has Melee Mod Shock And Stun
- Has Melee Mod Sneak Attack
- Has Melee Mod Spikes
- Has Melee Mod Spikes Large
- Has Melee Mod Spikes Small
- Has Misc AP Regen
- Has Misc Bat Regen
- Has Misc Bleed
- Has Misc Carry
- Has Misc Cleanser
- Has Misc DMG Shield
- Has Misc Detect Life
- Has Misc Emergency
- Has Misc Expl Vent
- Has Misc Int
- Has Misc Jet Pack
- Has Misc Kinetic
- Has Misc Medic Pump
- Has Misc Optimized
- Has Misc Optimized Servos
- Has Misc Rad Scrubbers
- Has Misc Reactive
- Has Misc Recon
- Has Misc Sensor
- Has Misc Shock Dmg
- Has Misc Sprint Boost
- Has Misc Stealth Boy
- Has Misc Str
- Has Misc Tesla
- Has Misc Unarmed
- Has Misc VATS Chance
- Has Mod Railroad Clothing Armor
- Has Mod Railroad Institute Killer
- Has Muzzle Auto
- Has Muzzle Beam Splitter
- Has Muzzle Charging
- Has Muzzle Electrical
- Has Muzzle Fire
- Has Muzzle Focuser
- Has Muzzle Improved
- Has Muzzle Targeting Camera
- Has Muzzle Bayonet
- Has Muzzle Compensator
- Has Muzzle Compression
- Has Muzzle Muzzle Break
- Has Muzzle Null
- Has Muzzle Suppressor
- Has Muzzle Vaporizer
- Has Night Vision
- Has Piggy Bank
- Has Receiver Revolver OBSOLETE
- Has Receiver Shotgun OBSOLETE
- Has Receiver Single Shot OBSOLETE
- Has Receiver Armor Piercing1
- Has Receiver Armor Piercing2
- Has Receiver Automatic
- Has Receiver Automatic2
- Has Receiver Better Criticals1
- Has Receiver Better Criticals2
- Has Receiver Converted
- Has Receiver Converted308
- Has Receiver Converted38
- Has Receiver Converted45
- Has Receiver Converted50
- Has Receiver Crank1
- Has Receiver Crank2
- Has Receiver Crank3
- Has Receiver Crank4
- Has Receiver Crank5
- Has Receiver Fast Bolt Action
- Has Receiver Fast Semi Auto
- Has Receiver Heavy
- Has Receiver Light
- Has Receiver More Damage1
- Has Receiver More Damage2
- Has Receiver More Damage2 Better Criticals
- Has Receiver More Damage3
- Has Receiver Standard
- Has Receiver Tank Napalm
- Has Receiver Two Shot
- Has Scope
- Has Scope Glow Sights
- Has Scope Iron Sights
- Has Scope Iron Sights Improved
- Has Scope Night Vision
- Has Scope Recon
- Has Scope Reflex Sight
- Has Silencer OBSOLETE
- Has Size A
- Has Size B
- Has Size C
- Is Broken Rusty
- Is Broken Wobbly
- Power Armor Hellfire
- Power Armor Helmet
- Power Armor Horse
- Power Armor Left Arm
- Power Armor Left Leg
- Power Armor Lining B
- Power Armor Lining C
- Power Armor Lining D
- Power Armor Lining E
- Power Armor Lining F
- Power Armor Raider
- Power Armor Right Arm
- Power Armor Right Leg
- Power Armor T45
- Power Armor T51
- Power Armor T60
- Power Armor Torso
- Power Armor X01
- Vault Suit Lining1
- Vault Suit Lining2
- Vault Suit Lining3
- Vault Suit Lining4
- Vault Suit Lining5
- Armor Combat
- Armor Leather
- Armor Metal
- Armor Raider Mod
- Armor Synth
- Weap 10mm
- Weap Energy Gun
- Weap Laser Musket
- Weap Pipe

</details>

##### Animations

<details>
<summary>Any of these 115</summary>

- 1hm Short Weapon
- 1hm Weapon
- 2hm Weapon
- 2hm Wide Weapon
- 44
- Acid Soaker
- Alien Blaster
- Ambush Behavior Linking
- Ass Blade Mod
- Assaultron Blade Left
- Assaultron Blade Right
- Assaultron Claw Left
- Assaultron Claw Right
- Assaultron Head
- Assaultron Race
- Baton
- Bayonet
- Board
- Boxing Glove
- Broadsider
- Charging Reload
- Combat Rifle
- Combat Shotgun
- Compound Bow
- Crossed Arms
- Cryolator
- DLC01 Ambush Robot From Back
- DLC01 Ambush Robot From Back Slow
- DLC01 Ambush Sentry Bot Get Up
- DLC01 Buzz Blade
- DLC01 Furn Eye Bot Pipe Ambush
- DLC01 Furn Eye Bot Pipe Ambush1024
- DLC01 Furn Eye Bot Pipe Ambush512
- DLC01 Furn Eye Bot Pod
- DLC01 Mechanist Arm
- DLC01 Protectron Companion
- DLC01 Robo Brain Ambush
- DLC01 Robo Brain Race
- DLC01 Sentry Bot Arm Offset
- DLC01 Torso Assaultron
- DLC01 Torso Protectron
- DLC01 Torso Robo Brain
- DLC01 Torso Sentry Bot
- Deliverer
- FP10mm
- FP Nuka Cola Cherry
- FP Nuka Cola Quantum
- Fat Man
- Fat Man Bomb
- Flamer
- Flare Gun
- Furn Workbench Robot
- Furniture Behavior Linking
- Furniture No Mirror Behavior Linking
- Gamma Gun
- Gamma Rifle
- Gatling Laser
- Gatling Laser Super
- Gauss Rifle
- Grip Pistol
- Grip Rifle Assault
- Grip Rifle Straight
- Grip Shoulder Fired
- Handmade Assault Rifle
- Harpoon Gun
- Hunting Rifle
- Institute Laser
- Junk Jet
- Knuckles
- Large Mag
- Laser Barrel Rapid
- Laser Barrel Short
- Laser Barrel Standard
- Laser Barrel Super
- Laser Grip Pistol
- Laser Grip Rifle
- Laser Musket
- Laser Musket Auto Crank
- Laser Receiver Standard OBSOLETE
- Laser Rifle Grip Straight OBSOLETE
- Laser Rifle Rapid Grip Straight OBSOLETE
- Lever Action
- Lightning Gun
- MIRV
- Mine
- Minigun
- Minigun Shredder
- Minigun Turrent Furniture
- Missile Launcher
- Motorcycle
- Paddle Ball
- Plasma Pistol
- Plasma Rifle
- Power Fist
- Pre Charging Hold
- Protectron Race
- Protectron Wrapping
- Quad Barrel
- Railway Rifle
- Receiver Handmade Pipe SA
- Reciever Handmade Pipe
- Reciever Handmade Revolver
- Reciever Handmade Shotgun
- Ripper
- Sentry Bot Race
- Single Anim Furniture Behavior Linking
- Stab Weapon
- Submachine Gun
- Syringer
- Syringer SA
- Thirst Zapper
- Thirst Zapper Old
- Thirst Zapper Quantum
- Tri Barrel
- Unarmed

</details>

##### Sound

<details>
<summary>Any of these 96</summary>

- 10 Player
- 20 DLC04 Paddle Mod Blade
- 20 DLC04 Paddle Mod Flame
- 20 DLC04 Paddle Mod Nuka
- 20 DLC04 Paddle Mod Shock
- 20 Flamer
- 20 Muzzle Brake
- 20 Scatter
- 20 Silenced
- 20 Sniper
- 22 50cal
- 30 Auto
- 30 Barrel Long
- 30 Barrel Super
- 30 Charged
- 30 Charged Lob
- 30 Charged Shotgun
- 30 DLC03 Barrel Bowling Ball
- 35 Grip Pipe Pistol
- 35 Grip Pipe Rifle
- 35 Grip Pistol
- 35 Grip Rifle
- 40 Bloatfly Dart
- 40 Bloodbug Sack
- 40 Broadsider
- 40 Continuous Laser Test
- 40 Cryolator
- 40 DLC01 Robobrain Mezmatron
- 40 DLC03 Data Attacker Laser
- 40 DLC03 Rifle Gamma
- 40 DLC03 Rifle Harpoon
- 40 DLC03 Rifle Lever
- 40 DLC03 VR Defender Turret Laser
- 40 DLC04 Animatronic Turret
- 40 DLC04 Mister Handy Mister
- 40 DLC04 Paddle Ball
- 40 DLC04 Pistol Forty Four Western
- 40 DLC04 Pistol Thirst Zapper
- 40 DLC04 Rifle Acid Soaker
- 40 DLC04 Rifle Handmade Assault
- 40 Eyebot Laser
- 40 Fat Man
- 40 Flamer
- 40 Flamer Robot DLC
- 40 Flamer Mr Handy
- 40 Handmade Pipe A
- 40 Junk Jet
- 40 Laser
- 40 Laser Gutsy
- 40 Laser Institute
- 40 Laser Protectron
- 40 Launcher Grenade
- 40 Launcher Missile
- 40 Melee Machete
- 40 Minigun
- 40 Paintball
- 40 Pistol10mm
- 40 Pistol10mm Kellogg Chargen
- 40 Pistol Alien Blaster
- 40 Pistol Assaultron Head
- 40 Pistol Covert
- 40 Pistol Flare Gun
- 40 Pistol Forty Four
- 40 Pistol Gamma
- 40 Pistol Handmade Revolver A
- 40 Pistol Laser
- 40 Plasma
- 40 Power Fist
- 40 Rifle Combat
- 40 Rifle Gauss
- 40 Rifle Handmade Pipe A Auto
- 40 Rifle Hunting A
- 40 Rifle Istvan
- 40 Rifle Laser
- 40 Rifle Laser Gatling
- 40 Rifle Laser Musket
- 40 Rifle Lightning
- 40 Rifle Railway
- 40 Rifle Sniper A
- 40 Rifle Submachine Gun
- 40 Ripper
- 40 Robot Liberty Prime Laser
- 40 Sentry Bot Cluster Launcher
- 40 Sentry Bot Rifle Auto
- 40 Sentry Bot Rocket Launcher
- 40 Shotgun Combat
- 40 Shotgun Double Barrel
- 40 Shotgun Test
- 40 Syringer
- 40 Turret High Tech Laser
- 40 Turret Low Tech
- 40 Vertibird Front Cannon Left
- 40 Vertibird Front Cannon Right
- Iron Sights Pistol
- Iron Sights Rifle
- Iron Sights Rifle Large

</details>

### Recipes

#### Suggested vanilla keywords

Object type keywords for weapons and ammunition.
