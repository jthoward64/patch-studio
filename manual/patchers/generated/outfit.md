<!-- Written by manual/patchers.sh; edit the page which includes this instead -->

### Traits

#### Modesty

Dynamic Feminine Female Modesty Animations makes a woman cover herself when her outfit leaves her exposed. Modesty marks pieces that cover her; No Modesty marks slot 32, 49 or 52 pieces that do not. No Modesty Top, Bottom and All disable the animations while worn.

Any of: Modesty (needs Modesty\_Keyword.esp), No Modesty (needs Modesty\_Keyword.esp), No Modesty All (needs Modesty\_Keyword.esp), No Modesty Bottom (needs Modesty\_Keyword.esp), No Modesty Top (needs Modesty\_Keyword.esp).

#### Advanced Nudity Detection, female

Advanced Nudity Detection uses these keywords to set a nudity state (such as showing bra, topless or nude), which modesty, arousal, dialogue and undressing mods read. The layers, from the skin outward, are underwear, armor and curtains. Each layer covers the ones beneath it unless it flashes. Use one keyword per part. The plain keyword covers the part. The see-through keywords (T Low, T, T High) show what is under them 30, 50 or 70% of the time by default. No Cover counts as worn but covers nothing. Body (slot 32) pieces with no AND keyword count as covering everything.

##### Top

###### Chest Curtain

Loose cloth over the body, for physics outfits. Covers only while not flashing. Requires a Chest Flash Risk keyword; without one it always flashes and covers nothing.

One of: Chest Curtain (needs Advanced Nudity Detection.esp), Chest Curtain T (needs Advanced Nudity Detection.esp).

###### Chest Flash Risk

Chance that the curtain over this part slips and shows what is under it. Defaults: 20% Low, 35% plain, 50% High, 65% Extreme, 80% Ultra; 55 to 95% for see-through curtains. Running and sprinting increase it.

One of: Chest Flash Risk Low (needs Advanced Nudity Detection.esp), Chest Flash Risk (needs Advanced Nudity Detection.esp), Chest Flash Risk High (needs Advanced Nudity Detection.esp), Chest Flash Risk Extreme (needs Advanced Nudity Detection.esp), Chest Flash Risk Ultra (needs Advanced Nudity Detection.esp).

###### Armor Top

One of: Armor Top (needs Advanced Nudity Detection.esp), Armor Top T Low (needs Advanced Nudity Detection.esp), Armor Top T (needs Advanced Nudity Detection.esp), Armor Top T High (needs Advanced Nudity Detection.esp).

Also any of: Armor Top No Cover (needs Advanced Nudity Detection.esp).

###### Bra

One of: Bra (needs Advanced Nudity Detection.esp), Bra T Low (needs Advanced Nudity Detection.esp), Bra T (needs Advanced Nudity Detection.esp), Bra T High (needs Advanced Nudity Detection.esp), Bra No Cover (needs Advanced Nudity Detection.esp).

##### Bottom

###### Ass Curtain

Loose cloth over the body, for physics outfits. Covers only while not flashing. Requires a Ass Flash Risk keyword; without one it always flashes and covers nothing.

One of: Ass Curtain (needs Advanced Nudity Detection.esp), Ass Curtain T (needs Advanced Nudity Detection.esp).

###### Pelvic Curtain

Loose cloth over the body, for physics outfits. Covers only while not flashing. Requires a Pelvic Flash Risk keyword; without one it always flashes and covers nothing.

One of: Pelvic Curtain (needs Advanced Nudity Detection.esp), Pelvic Curtain T (needs Advanced Nudity Detection.esp).

###### Miniskirt

Combined pelvic and rear curtain. Requires a Pelvic Flash Risk and an Ass Flash Risk keyword; without them it always flashes and covers nothing.

One of: Miniskirt (needs Advanced Nudity Detection.esp), Miniskirt T (needs Advanced Nudity Detection.esp).

###### Pelvic Flash Risk

Chance that the curtain over this part slips and shows what is under it. Defaults: 20% Low, 35% plain, 50% High, 65% Extreme, 80% Ultra; 55 to 95% for see-through curtains. Running and sprinting increase it.

One of: Pelvic Flash Risk Low (needs Advanced Nudity Detection.esp), Pelvic Flash Risk (needs Advanced Nudity Detection.esp), Pelvic Flash Risk High (needs Advanced Nudity Detection.esp), Pelvic Flash Risk Extreme (needs Advanced Nudity Detection.esp), Pelvic Flash Risk Ultra (needs Advanced Nudity Detection.esp).

###### Ass Flash Risk

Chance that the curtain over this part slips and shows what is under it. Defaults: 20% Low, 35% plain, 50% High, 65% Extreme, 80% Ultra; 55 to 95% for see-through curtains. Running and sprinting increase it.

One of: Ass Flash Risk Low (needs Advanced Nudity Detection.esp), Ass Flash Risk (needs Advanced Nudity Detection.esp), Ass Flash Risk High (needs Advanced Nudity Detection.esp), Ass Flash Risk Extreme (needs Advanced Nudity Detection.esp), Ass Flash Risk Ultra (needs Advanced Nudity Detection.esp).

###### Armor Bottom

One of: Armor Bottom (needs Advanced Nudity Detection.esp), Armor Bottom T Low (needs Advanced Nudity Detection.esp), Armor Bottom T (needs Advanced Nudity Detection.esp), Armor Bottom T High (needs Advanced Nudity Detection.esp).

Also any of: Armor Bottom No Cover (needs Advanced Nudity Detection.esp).

###### Hotpants

One of: Hotpants (needs Advanced Nudity Detection.esp), Hotpants T Low (needs Advanced Nudity Detection.esp), Hotpants T (needs Advanced Nudity Detection.esp), Hotpants T High (needs Advanced Nudity Detection.esp).

###### Showgirl Skirt

One of: Showgirl Skirt (needs Advanced Nudity Detection.esp), Showgirl Skirt T Low (needs Advanced Nudity Detection.esp), Showgirl Skirt T (needs Advanced Nudity Detection.esp), Showgirl Skirt T High (needs Advanced Nudity Detection.esp).

###### Underwear

One of: Underwear (needs Advanced Nudity Detection.esp), Underwear T Low (needs Advanced Nudity Detection.esp), Underwear T (needs Advanced Nudity Detection.esp), Underwear T High (needs Advanced Nudity Detection.esp), Underwear No Cover (needs Advanced Nudity Detection.esp).

###### Thong

One of: Thong (needs Advanced Nudity Detection.esp), Thong T Low (needs Advanced Nudity Detection.esp), Thong T (needs Advanced Nudity Detection.esp), Thong T High (needs Advanced Nudity Detection.esp), Thong No Cover (needs Advanced Nudity Detection.esp).

###### C String

One of: C String (needs Advanced Nudity Detection.esp), C String T Low (needs Advanced Nudity Detection.esp), C String T (needs Advanced Nudity Detection.esp), C String T High (needs Advanced Nudity Detection.esp).

##### Other

Any of: Covers All (needs Advanced Nudity Detection.esp), Nearly Naked (needs Advanced Nudity Detection.esp), Microskirt (needs Advanced Nudity Detection.esp), Nipple Pasties (needs Advanced Nudity Detection.esp), Vagina Pasties (needs Advanced Nudity Detection.esp), Ignore (needs Advanced Nudity Detection.esp), Effectively Naked (needs Advanced Nudity Detection.esp).

#### Advanced Nudity Detection, male

Advanced Nudity Detection keywords for men. The layers, see-through levels and No Cover work as they do for women. Body (slot 32) pieces with no AND keyword count as covering everything.

##### Top

###### Chest Curtain

Loose cloth over the body, for physics outfits. Covers only while not flashing. Requires a Chest Flash Risk keyword; without one it always flashes and covers nothing.

One of: Chest Curtain Male (needs Advanced Nudity Detection.esp), Chest Curtain T Male (needs Advanced Nudity Detection.esp).

###### Chest Flash Risk

Chance that the curtain over this part slips and shows what is under it. Defaults: 20% Low, 35% plain, 50% High, 65% Extreme, 80% Ultra; 55 to 95% for see-through curtains. Running and sprinting increase it.

One of: Chest Flash Risk Low Male (needs Advanced Nudity Detection.esp), Chest Flash Risk Male (needs Advanced Nudity Detection.esp), Chest Flash Risk High Male (needs Advanced Nudity Detection.esp), Chest Flash Risk Extreme Male (needs Advanced Nudity Detection.esp), Chest Flash Risk Ultra Male (needs Advanced Nudity Detection.esp).

###### Armor Top

One of: Armor Top Male (needs Advanced Nudity Detection.esp), Armor Top T Low Male (needs Advanced Nudity Detection.esp), Armor Top T Male (needs Advanced Nudity Detection.esp), Armor Top T High Male (needs Advanced Nudity Detection.esp).

Also any of: Armor Top No Cover Male (needs Advanced Nudity Detection.esp).

###### Bra

One of: Bra Male (needs Advanced Nudity Detection.esp), Bra T Low Male (needs Advanced Nudity Detection.esp), Bra T Male (needs Advanced Nudity Detection.esp), Bra T High Male (needs Advanced Nudity Detection.esp), Bra No Cover Male (needs Advanced Nudity Detection.esp).

##### Bottom

###### Ass Curtain

Loose cloth over the body, for physics outfits. Covers only while not flashing. Requires a Ass Flash Risk keyword; without one it always flashes and covers nothing.

One of: Ass Curtain Male (needs Advanced Nudity Detection.esp), Ass Curtain T Male (needs Advanced Nudity Detection.esp).

###### Pelvic Curtain

Loose cloth over the body, for physics outfits. Covers only while not flashing. Requires a Pelvic Flash Risk keyword; without one it always flashes and covers nothing.

One of: Pelvic Curtain Male (needs Advanced Nudity Detection.esp), Pelvic Curtain T Male (needs Advanced Nudity Detection.esp).

###### Miniskirt

Combined pelvic and rear curtain. Requires a Pelvic Flash Risk and an Ass Flash Risk keyword; without them it always flashes and covers nothing.

One of: Miniskirt Male (needs Advanced Nudity Detection.esp), Miniskirt T Male (needs Advanced Nudity Detection.esp).

###### Pelvic Flash Risk

Chance that the curtain over this part slips and shows what is under it. Defaults: 20% Low, 35% plain, 50% High, 65% Extreme, 80% Ultra; 55 to 95% for see-through curtains. Running and sprinting increase it.

One of: Pelvic Flash Risk Low Male (needs Advanced Nudity Detection.esp), Pelvic Flash Risk Male (needs Advanced Nudity Detection.esp), Pelvic Flash Risk High Male (needs Advanced Nudity Detection.esp), Pelvic Flash Risk Extreme Male (needs Advanced Nudity Detection.esp), Pelvic Flash Risk Ultra Male (needs Advanced Nudity Detection.esp).

###### Ass Flash Risk

Chance that the curtain over this part slips and shows what is under it. Defaults: 20% Low, 35% plain, 50% High, 65% Extreme, 80% Ultra; 55 to 95% for see-through curtains. Running and sprinting increase it.

One of: Ass Flash Risk Low Male (needs Advanced Nudity Detection.esp), Ass Flash Risk Male (needs Advanced Nudity Detection.esp), Ass Flash Risk High Male (needs Advanced Nudity Detection.esp), Ass Flash Risk Extreme Male (needs Advanced Nudity Detection.esp), Ass Flash Risk Ultra Male (needs Advanced Nudity Detection.esp).

###### Armor Bottom

One of: Armor Bottom Male (needs Advanced Nudity Detection.esp), Armor Bottom T Low Male (needs Advanced Nudity Detection.esp), Armor Bottom T Male (needs Advanced Nudity Detection.esp), Armor Bottom T High Male (needs Advanced Nudity Detection.esp).

Also any of: Armor Bottom No Cover Male (needs Advanced Nudity Detection.esp).

###### Hotpants

One of: Hotpants Male (needs Advanced Nudity Detection.esp), Hotpants T Low Male (needs Advanced Nudity Detection.esp), Hotpants T Male (needs Advanced Nudity Detection.esp), Hotpants T High Male (needs Advanced Nudity Detection.esp).

###### Himbo Skirt

One of: Himbo Skirt (needs Advanced Nudity Detection.esp), Himbo Skirt T Low (needs Advanced Nudity Detection.esp), Himbo Skirt T (needs Advanced Nudity Detection.esp), Himbo Skirt T High (needs Advanced Nudity Detection.esp).

###### Underwear

One of: Underwear Male (needs Advanced Nudity Detection.esp), Underwear T Low Male (needs Advanced Nudity Detection.esp), Underwear T Male (needs Advanced Nudity Detection.esp), Underwear T High Male (needs Advanced Nudity Detection.esp), Underwear No Cover Male (needs Advanced Nudity Detection.esp).

###### Thong

One of: Thong Male (needs Advanced Nudity Detection.esp), Thong T Low Male (needs Advanced Nudity Detection.esp), Thong T Male (needs Advanced Nudity Detection.esp), Thong T High Male (needs Advanced Nudity Detection.esp), Thong No Cover Male (needs Advanced Nudity Detection.esp).

###### Banana Hammock

One of: Banana Hammock (needs Advanced Nudity Detection.esp), Banana Hammock T Low (needs Advanced Nudity Detection.esp), Banana Hammock T (needs Advanced Nudity Detection.esp), Banana Hammock T High (needs Advanced Nudity Detection.esp).

##### Other

Any of: Covers All Male (needs Advanced Nudity Detection.esp), Nearly Naked Male (needs Advanced Nudity Detection.esp), Microskirt Male (needs Advanced Nudity Detection.esp), Nipple Pasties Male (needs Advanced Nudity Detection.esp), Effectively Naked Male (needs Advanced Nudity Detection.esp).

#### Outfit Recognition Framework

Outfit Recognition Framework uses these keywords to choose what NPCs say about your outfit. Add them to the main body piece, not boots, gloves or jewelry. More keywords give more varied comments. The framework also uses some AND, SexLab Aroused and TNG keywords.

##### Color

Any of:

- Red (needs Outfit Recognition Framework.esp)
- Blue (needs Outfit Recognition Framework.esp)
- Green (needs Outfit Recognition Framework.esp)
- Yellow (needs Outfit Recognition Framework.esp)
- Black (needs Outfit Recognition Framework.esp)
- Grey (needs Outfit Recognition Framework.esp)
- Brown (needs Outfit Recognition Framework.esp)
- White (needs Outfit Recognition Framework.esp)
- Pink (needs Outfit Recognition Framework.esp)
- Purple (needs Outfit Recognition Framework.esp)
- Silver (needs Outfit Recognition Framework.esp)
- Gold (needs Outfit Recognition Framework.esp)
- Colourful (needs Outfit Recognition Framework.esp)

##### Garment

Any of: Dress (needs Outfit Recognition Framework.esp), Robes (needs Outfit Recognition Framework.esp), Hooded (needs Outfit Recognition Framework.esp).

##### Visible underwear

Any of: Bra (needs Outfit Recognition Framework.esp), Underwear (needs Outfit Recognition Framework.esp).

##### Make

Any of: Leather (needs Outfit Recognition Framework.esp), Tight (needs Outfit Recognition Framework.esp), Sturdy (needs Outfit Recognition Framework.esp), Flimsy (needs Outfit Recognition Framework.esp), Transparent (needs Outfit Recognition Framework.esp).

##### Exposure

Any of: Cleavage (needs Outfit Recognition Framework.esp), Short Skirt (needs Outfit Recognition Framework.esp), Revealing (needs Outfit Recognition Framework.esp), Nearly Naked (needs Outfit Recognition Framework.esp).

##### Style

Any of: Classy (needs Outfit Recognition Framework.esp), Scruffy (needs Outfit Recognition Framework.esp), Intimidating (needs Outfit Recognition Framework.esp), Out Of Place (needs Outfit Recognition Framework.esp), From Other Game (needs Outfit Recognition Framework.esp), Inappropriate (needs Outfit Recognition Framework.esp).

##### Other

Any of: Ignore (needs Outfit Recognition Framework.esp).

#### SexLab Aroused

Tags used by other mods, such as BaboDialogue, to judge outfits. OSL Aroused uses only Erotic Armor: when it is on a body piece, the wearer counts as naked and arouses onlookers as if nude.

##### Whole body

###### Body outfit

Any of: Erotic Armor (needs SexLabAroused.esm), Armor Pretty (needs SexLabAroused.esm), Armor Half Naked (needs SexLabAroused.esm), Armor Half Naked Bikini (needs SexLabAroused.esm), Armor Lewd Leotard (needs SexLabAroused.esm), Armor Spendex (needs SexLabAroused.esm), Armor Transparent (needs SexLabAroused.esm), Armor Curtain (needs SexLabAroused.esm).

###### Parts

Any of: Armor Part Top (needs SexLabAroused.esm), Armor Part Bottom (needs SexLabAroused.esm), Armor Female Only (needs SexLabAroused.esm), Has Sleeves (needs SexLabAroused.esm).

##### Top

###### Chest

Any of: Brabikini (needs SexLabAroused.esm), Pasties Nipple (needs SexLabAroused.esm).

##### Bottom

###### Bottom

One of: Pants Normal (needs SexLabAroused.esm), Micro Hotpants (needs SexLabAroused.esm).

Also any of: Pelvic Curtain (needs SexLabAroused.esm).

###### Skirt

One of: Full Skirt (needs SexLabAroused.esm), Mini Skirt (needs SexLabAroused.esm), Micro Skirt (needs SexLabAroused.esm).

Also any of: Showgirl Skirt (needs SexLabAroused.esm).

###### Panties

One of: Panties Normal (needs SexLabAroused.esm), Thong T (needs SexLabAroused.esm), Thong Lowleg (needs SexLabAroused.esm), Thong Gstring (needs SexLabAroused.esm), Thong C String (needs SexLabAroused.esm), Pasties Crotch (needs SexLabAroused.esm).

##### Legs and feet

###### Legs

Any of: Has Leggings (needs SexLabAroused.esm), Has Stockings (needs SexLabAroused.esm).

###### Shoes

One of: Boots Heels (needs SexLabAroused.esm), Killer Heels (needs SexLabAroused.esm).

##### Accessories

###### Cape

One of: Armor Cape Full (needs SexLabAroused.esm), Armor Cape Mini (needs SexLabAroused.esm).

###### Jewelry and piercings

Any of: Earrings (needs SexLabAroused.esm), Piercing Nose (needs SexLabAroused.esm), Piercing Lips (needs SexLabAroused.esm), Piercing Nipple (needs SexLabAroused.esm), Piercing Belly (needs SexLabAroused.esm), Piercing Vulva (needs SexLabAroused.esm), Piercing Clit (needs SexLabAroused.esm).

###### Toys

Any of: Anal Plug (needs SexLabAroused.esm), Anal Plug Tail (needs SexLabAroused.esm), Anal Plug Beads (needs SexLabAroused.esm), Vaginal Beads (needs SexLabAroused.esm), Vaginal Dildo (needs SexLabAroused.esm).

##### Other

Any of: Armor Rubber (needs SexLabAroused.esm), Armor Bondage (needs SexLabAroused.esm), Armor Harness (needs SexLabAroused.esm).

#### Licenses

Licenses - Player Oppression uses these to decide which licenses an item requires. Ignore excludes the item from its checks.

Any of:

- Licenses Armor Item (needs Licenses.esp)
- Licenses Clothing Item (needs Licenses.esp)
- Licenses Bikini Item (needs Licenses.esp)
- Licenses Jewelry Item (needs Licenses.esp)
- Licenses Magic Item (needs Licenses.esp)
- Licenses Barter Item (needs Licenses.esp)
- Licenses Weapon Item (needs Licenses.esp)
- Licenses Ammo Item (needs Licenses.esp)
- Licenses Ignore Item (needs Licenses.esp)

#### Brimming Arousal Reveals Everything

BARE undresses aroused characters in stages, based on each item's Advanced Nudity Detection keywords. Ignore keeps an item equipped at every stage.

Any of: Ignore (needs BARE\_ArousalUndress.esp).

#### Clothing & Armor Exposure Keyword Distribution, female

Exposed and covered areas, used by mods such as Piercings Auto Show and Hide to show or hide piercings. CAEKD has no effect alone. Body pieces with no CAEKD keyword count as covering everything. Covered overrides Exposed. Exposed applies on any worn item, so Exposed underwear shows piercings through clothes. UW keywords apply only to Clothing Underwear items worn without a body piece.

##### Top

###### Nipples

One of: Exposed Nipples (needs CAEKD - Clothing & Armor Exposure Keyword Distribution.esp), Covered Nipples (needs CAEKD - Clothing & Armor Exposure Keyword Distribution.esp).

Also any of: UW Exposed Nipples (needs CAEKD - Clothing & Armor Exposure Keyword Distribution.esp).

###### Navel

One of: Exposed Navel (needs CAEKD - Clothing & Armor Exposure Keyword Distribution.esp), Covered Navel (needs CAEKD - Clothing & Armor Exposure Keyword Distribution.esp).

Also any of: UW Exposed Navel (needs CAEKD - Clothing & Armor Exposure Keyword Distribution.esp).

##### Bottom

###### Genitals

One of: Exposed Genitals (needs CAEKD - Clothing & Armor Exposure Keyword Distribution.esp), Covered Genitals (needs CAEKD - Clothing & Armor Exposure Keyword Distribution.esp).

Also any of: UW Exposed Genitals (needs CAEKD - Clothing & Armor Exposure Keyword Distribution.esp).

###### Waist

One of: Exposed Waist (needs CAEKD - Clothing & Armor Exposure Keyword Distribution.esp), Covered Waist (needs CAEKD - Clothing & Armor Exposure Keyword Distribution.esp).

Also any of: UW Exposed Waist (needs CAEKD - Clothing & Armor Exposure Keyword Distribution.esp).

##### Other

Any of: Clothing Underwear (needs CAEKD - Clothing & Armor Exposure Keyword Distribution.esp).

#### Clothing & Armor Exposure Keyword Distribution, male

Exposed and covered areas, used by mods such as Piercings Auto Show and Hide to show or hide piercings. CAEKD has no effect alone. Body pieces with no CAEKD keyword count as covering everything. Covered overrides Exposed. Exposed applies on any worn item, so Exposed underwear shows piercings through clothes. UW keywords apply only to Clothing Underwear items worn without a body piece.

##### Top

###### Nipples

One of: Exposed Nipples M (needs CAEKD - Clothing & Armor Exposure Keyword Distribution.esp), Covered Nipples M (needs CAEKD - Clothing & Armor Exposure Keyword Distribution.esp).

Also any of: UW Exposed Nipples M (needs CAEKD - Clothing & Armor Exposure Keyword Distribution.esp).

###### Navel

One of: Exposed Navel M (needs CAEKD - Clothing & Armor Exposure Keyword Distribution.esp), Covered Navel M (needs CAEKD - Clothing & Armor Exposure Keyword Distribution.esp).

Also any of: UW Exposed Navel M (needs CAEKD - Clothing & Armor Exposure Keyword Distribution.esp).

##### Bottom

###### Genitals

One of: Exposed Genitals M (needs CAEKD - Clothing & Armor Exposure Keyword Distribution.esp), Covered Genitals M (needs CAEKD - Clothing & Armor Exposure Keyword Distribution.esp).

Also any of: UW Exposed Genitals M (needs CAEKD - Clothing & Armor Exposure Keyword Distribution.esp).

###### Waist

One of: Exposed Waist M (needs CAEKD - Clothing & Armor Exposure Keyword Distribution.esp), Covered Waist M (needs CAEKD - Clothing & Armor Exposure Keyword Distribution.esp).

Also any of: UW Exposed Waist M (needs CAEKD - Clothing & Armor Exposure Keyword Distribution.esp).

##### Other

Any of: Clothing Underwear (needs CAEKD - Clothing & Armor Exposure Keyword Distribution.esp).

### Recipes

#### Suggested outfit keywords

Suggestions based on name, existing keywords and armor type.
