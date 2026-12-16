# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.1.0] - 2026-12-16

### Added
- A Mod Settings button below Options, in the main menu and the pause menu: one window with the settings of every mod, so they can be changed during a run too. Made by OwnlyMe ([Mod Settings Menu](https://www.nexusmods.com/probablystolen/mods/1727)), included in this mod.

### Fixed
- A filled case in the display case now attracts buyers only for what is inside it, each item with its own value. Before, the whole case with its contents also counted as household goods, so a case of food could bring the elite household buyer. An empty case still counts as a household good.
- With [Kuon's medicine crafting mod](https://steamcommunity.com/sharedfiles/filedetails/?id=3847108241), the game no longer shows a "Recursion warning: potential loop" naming Schlicht & Söhne at start-up. The warning was a false alarm; nothing looped.

## [1.0.0] - 2026-12-06

### Added
- With [Kuon's medicine crafting mod](https://steamcommunity.com/sharedfiles/filedetails/?id=3847108241) ([GitHub](https://github.com/NstzJC/MedicineCraftingbyKuon)), a package of one of its medicines (Phagimycin, Oxymo, Immunivax, Naloxgone, Synaprest, Blue Blood) now counts as uncertified, like that mod's self-made doses. Before, it sold like a certified original. It carries an Uncertified label that cuts its value (66 % by default, in the mod settings) and is contraband like the uncertified dose. Packages can't be certified. Salve packages stay as they are.
- Display Box in kraft board: the Display Box (see below) in a second look, for the bars of the [Nutrient Bar Dispenser](https://steamcommunity.com/sharedfiles/filedetails/?id=3840417237), including the Keto bars from [Nutrient Bars Diet Expansion](https://steamcommunity.com/sharedfiles/filedetails/?id=3848551152). It shows each bar with its own look.
  Only while the Nutrient Bar Dispenser is enabled, household sellers bring it empty and sellers pack bars in it.
- Can Carrier in cream carton: a second look for the Can Carrier, like the Pantry Crate's two. Sellers bring and pack cans in either.
- Pantry Crate: a crate for juice and milk cartons (Puice, Pilk), cans of Peat, Instant Ramen and Schlicht & Söhne Tins and Large Tins: six cartons, Large Tins or ramen bowls, nine Tins or cans of Peat, in any mix. Shows them standing in three rows. In two looks, kraft and cream.
- Sorting Pack: a small pack (3x2) for anything 1x1, such as seeds, pills, Ampoules and Vials: twelve items in four tiers of three, any mix, each shown on its tier. In two looks, kraft and cream. Household sellers bring it empty now and then, and sellers pack small medicines, seeds and tablets in it.
- Tablets from the Chem Finisher: Nutrient Tablets from 15 ml of dry minerals and Water Purification Tablets from 15 ml of dry chlorine, like the vanilla ones.
- Packed offers: when a seller lays out two or more things of a kind, there is a chance they come packed, 20 % by default (in the mod settings): drink cans in a Can Carrier, bottles in a Bottle Case, food and household goods in a Display Box or, if they don't fit one, a Pantry Crate, small medicines, drugs, seeds and tablets in a Sorting Pack, one kind of item per pack (several packs can come in one offer). Every seller does this, the Water Trader and the Red Imp courier too, and so do the night shops of [Better Merchants](https://steamcommunity.com/sharedfiles/filedetails/?id=3834518042). The case costs what is inside plus the case, and once bought, what is inside is yours like the case.

### Changed
- **This version breaks saves with Schlicht & Söhne cases in them.** The Can Carrier, the Ration Box and the Deposit and Water Bottle Cases changed size inside and out, and saved ones do not carry over. Empty your cases, or sell or throw them away, before updating, or start a new game.
- Every case now goes by size alone: it takes anything of the sizes it is made for, counted the way an item comes before you turn it, lying or standing, and nothing else. The Can Carrier takes anything 1x2 or 2x1 (shown standing), the Display Box anything 2x1, 1x2, 3x1, 1x3 or 2x2, the Pantry Crate anything 2x3, 3x2 or 2x2, the Bottle Case anything 1x4, 1x3, 2x4 or the same lying (shown standing), the Sorting Pack anything 1x1. Before, each case took a list of items, the Can Carrier also other mods' cans by their sound. Nothing that holds other items itself (bags, boxes, machines) and no guns; bottles and other liquid containers are fine. 250 ml bottles now go in the Can Carrier instead of the bottle cases. Sellers pack only cans in carriers, bottles in bottle cases, and food and household goods in the boxes and crates.
- Empty cases now come only from household sellers (the scavenger and thief ones), now and then: 10 % a visit by default, a new setting that replaces the trader chance. Which case they bring is weighted so each kind turns up about as often. The Water Trader, the Red Imp courier, the Junker and the night shops of [Better Merchants](https://steamcommunity.com/sharedfiles/filedetails/?id=3834518042) no longer sell empty cases; the first two still bring their goods in cases now and then (see Packed offers).
- The Deposit Case and the Water Bottle Case are now one case in two looks, the Bottle Case, 4x8 inside instead of 8x4. It still holds eight bottles.
- The Ration Box is now the Display Box: 5x3 instead of 4x3, with a 4x6 inside. It holds bars, snacks, sealed water rations and Flat Tins in any mix (twelve bars, six standard rations or twelve small ones; before eight or sixteen rations) and shows them at full size, lying in two overlapping stacks.
- Every case is a household good and also takes on the item types of what is inside it (water ration, processed food, beverage and so on, all of them for a mix), like the game's ammo boxes. Before, the Can Carrier always counted as a treat and a beverage, and the bottle cases only as household goods. The exchange still takes only what is inside a case, item by item, as with the game's own containers, and leaves the case.
- Selling from a case: a buyer now takes out of a case on the counter only what they want, and the case with the rest stays yours. A buyer who wants everything inside takes the case with it, priced with its contents. Before, a buyer took the whole case or, if anything inside was unwanted, nothing of it. The trade window lists the items inside, each with its price. An empty case sells like any other item.
- The cases' flavour texts now fit what they hold.
- The Can Carrier is now the size of the Display Box (5x3 instead of 4x3, 4x6 inside) and holds twelve cans instead of eight, standing in three rows of four.
- Items drawn turned in a Display Box (lying on their side) now show their labels and liquid turned with them.
- Visiting sellers now bring packages as often as the matching vanilla goods: whenever a seller lays out Caffeine Pills, Birth Control Pills or Pink Alt Injectors, a medicine package comes with them; Dream Dust or Phanta Pills bring a drug, Restricted Chemicals (and Nightmare Dust, Zyanide Pills) a restricted chemical, Common Chemicals a chemical. Before, a fixed 30 % chance per kind at a fixed list of sellers. The new setting is the share of such offers that bring a package (every one by default).

### Fixed
- The Can Carrier no longer takes Tins and Large Tins, which it mistook for drink cans.
- Bottles, cans and rations taken out of a case now match ones that never were in one again, so mods that compare items exactly (such as Item Drawer) accept them together. Items already affected in a save are fixed when it loads.

## [0.3.0] - 2026-12-04

### Added
- Visiting sellers now and then bring Schlicht & Söhne goods: chemicals in packages from the Lower Level Chemists, the Shady Pharmacist, the scavenger and thief med sellers and the chem and pharma couriers (medicines, chemicals, restricted chemicals or drugs, depending on who), and an empty case from the scavenger and thief household sellers and the Junker. Thieves' and the Shady Pharmacist's goods are stolen. The package chance is in the mod settings; cases use the trader chance.
- With [Better Merchants](https://steamcommunity.com/sharedfiles/filedetails/?id=3834518042), its chemists sell chemicals in Schlicht & Söhne packages: the Ashvin Clinic medicines (Caffeine, Contraceptive Hormones, Nomore), the Underground Chemist chemicals (Acid, Base, Lipobond Agent), restricted chemicals (Zyanide, Nightmare Extract, Reducing Agent, and Methylol mixed half and half with Stabilizing Agent, as in the Phanta precursor) and illegal drugs (Dream Cap Extract, Phanta). Active ingredients come in Ampoules, Vials and Sample Jars at street quality (mostly Street Standard, now and then Cut Product, sometimes Near Pharma; both chances are in the mod settings), the other chemicals up to the Tin and as pure as the ones from chemical supplies. How often is set per group in the mod settings (by default one of each a night).

### Changed
- Packages of the chemical supply reagents (Acid, Base, Lipobond Agent; Methylol, Stabilizing Agent, Reducing Agent) are now worth per litre what their supply crate is at the same purity (a Pharma Grade package), and the restricted ones count as contraband like it. Before, they were worth only their packaging.
- A package of Methylol and Stabilizing Agent (the Phanta precursor) is graded by both together, like one ingredient, instead of by the larger half alone.

### Fixed
- With [Better Merchants](https://steamcommunity.com/sharedfiles/filedetails/?id=3834518042), its night shops no longer sell empty, unlabelled packages (packages only come filled from a Chem Finisher). Instead its water shop offers the four empty cases and its Red Imp shop the Deposit Case, at the trader chance from the settings.

## [0.2.0] - 2026-12-03

### Added
- Packages: the Chem Finisher can now pack any dry substance into one of eight Schlicht & Söhne containers: Ampoule (1 ml), Vial (10 ml), Sample Jar (50 ml), Flat Tin (100 ml), Jar (250 ml), Tin (500 ml), Large Tin (1 l) and Sack (2 l). A package is named after its main ingredient and gets the usual purity grade by that ingredient's share. It is worth what the substance is worth in its usual Chem Finisher product (Dream Dust, Caffeine Pills and so on) and sells and counts as contraband like it; other substances are worth only their packaging. Packages dissolve in liquid containers and go through the Blender. The labels of the jars, tins and the sack, the sticker on the Flat Tin and the powder in the glass Ampoule and Vial take on the colour of what is inside (dark contents stay readable).

### Changed
- Translations updated for the new texts (machine generated, like the others).
- The Deposit Crate and the Water Bottle Crate are now called Deposit Case and Water Bottle Case, and sound like the beer case when you move them.
- Settings: every slider now goes from a tenth to five times its default (an uneven default such as 22 is rounded to 20 first, so 2 to 100). Counts and prices never go below 1, chances stop at 100 %. Settings outside the new range are moved to the nearest end.

### Fixed
- The sliders in the mod settings now show their current value, and have − and + buttons for small adjustments.

## [0.1.0] - 2026-12-01

### Added

- Can Carrier: packs eight drink cans (Red Soda, Energy Drink and other mods' cans) into one item, two more than a traditional six-pack. Only accepts cans you own, like the beer case.
- Ration Box: packs sealed water rations into one item: eight standard ones, sixteen small ones, or a mix. Only accepts rations you own.
- Deposit Crate: collects eight empty beer bottles or empty wine bottles, the size of a beer case. Only accepts empty bottles you own.
- Water Bottle Crate: holds eight 750 ml or 450 ml plastic water bottles, sixteen 250 ml ones or four 2 l ones, full or empty. Each bottle shows its liquid and fill level.
- Every crate shows what is inside: each can, ration and bottle, bottles with their liquid and fill level.
- Machine-generated translations into German, French, Spanish, Italian, Brazilian Portuguese, Polish, Russian, Simplified Chinese, Japanese and Korean.
- The Water Trader sometimes brings empty crates at a low price, and the Red Imp courier sometimes brings an empty Deposit Crate. The chance can be changed in the mod settings.
