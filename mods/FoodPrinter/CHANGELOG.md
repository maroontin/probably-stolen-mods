# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [2.5.0] - 2026-12-16

### Added
- A Mod Settings button below Options, in the main menu and the pause menu: one window with the settings of every mod, so they can be changed during a run too. Made by OwnlyMe ([Mod Settings Menu](https://www.nexusmods.com/probablystolen/mods/1727)), included in this mod.
- With [AdvancedUI](https://steamcommunity.com/sharedfiles/filedetails/?id=3833989753), the Food Printer's and the Coarse Sieve's tooltip lines appear in its sections (Attributes, Contents) instead of under Other.
- With [Nutrient Bars Diet Expansion](https://steamcommunity.com/sharedfiles/filedetails/?id=3848551152) 2.2: cubes with enough dietary fiber are labelled Source of Fiber (8% of the calories, value +5%) or High Fiber (16%, +10%). The Food Printer shows fiber and net carbs, and the ZuFeSa Handbook explains them.

### Changed
- With Nutrient Bars Diet Expansion, following its version 2.2: the Ketogenic Diet label goes by net carbs, so fiber counts only 15% as carbs. The macro balance of Keto Cubes compares only protein and fat with 25% and 75%; carbs and alcohol weigh on it less.

## [2.4.0] - 2026-12-04

### Added
- Scavenger and thief food sellers now and then bring a ZuFeSa, 1x1 to 3x3, printed at any utilisation from ingredients as contaminated as the Nährwerk AG representative's, so no two are alike (the thief's are stolen). The chance per visit is in the mod settings.
- With [Better Merchants](https://steamcommunity.com/sharedfiles/filedetails/?id=3834518042), its night shops sell nutrient blocks where their nutrient comes from: GP Mining the mineral block, the Gutter Market fat and protein, the greenhouse sugar, contaminated like the representative's. How often is set per block in the mod settings (by default one of each a night).

### Fixed
- With [Better Merchants](https://steamcommunity.com/sharedfiles/filedetails/?id=3834518042), its night shops no longer put other items from this mod on sale on their own; they stay with the Inventor and the Nährwerk AG representative.

## [2.3.1] - 2026-12-03

### Added
- ZuFeSa Handbook: two new pages for Nutrient Bars Diet Expansion, on Keto Cubes (recipe switch, purity law, Ketogenic Diet labels and their value) and on alcohol and meat (infusion labels and their value, when a cube counts as meat). They only appear while Diet Expansion is installed.

### Changed
- Translations updated for the new handbook pages (machine generated, like the others).

### Fixed
- Translations now actually show: since the last translation update the game read every translated text under a wrong name and fell back to English.

## [2.3.0] - 2026-12-03

### Added
- Nutrient blocks: sugar, protein, fat and mineral blocks, each 2 l of one printer nutrient pressed to the size of a metal ingot. Make them in the Chem Finisher from 2 l of the dry nutrient; use one on a liquid container, such as a Food Printer tank, to dissolve it, or put it through the Blender. Like other chemicals they get a purity grade: a Lab Pure block is worth the nutrient's price per litre times 2, lower grades less.
- Sugar, protein and fat blocks are food: they show their calories (12,000 / 10,000 / 16,000 kcal when pure), sell as food and can be fed to animals through the Feed Dispenser. The protein block counts as meat. Like other dirty food, a block's contaminants count as trash feed in the Feed Dispenser (the Nutrient Bar Dispenser's diet rules).
- Optional support for Nutrient Bars Diet Expansion (BLKCandy). While it is installed, cubes follow its rules the way its bars do:
  - Alcohol has 5 kcal per ml and counts for a cube's calories and macro balance. Cubes with alcohol get an "Alcohol infused" label (Mild from 1.5 % of the calories, Medium from 3.5 %, Strong from 5.5 %); Strong makes the cube a Substance.
  - Cubes with very few carbs get a "Ketogenic Diet" label (I up to 5.5 % of the calories from carbs, II up to 3.5 %, III up to 1.5 %).
  - Cubes with at least 28.5 % protein and 24.5 % fat by calories, or half their calories from liquid meat, count as meat for animal feed.
  - The Food Printer gets a recipe switch: ZuFeSa or Keto. Keto Cubes follow the FeSa purity law (two thirds protein and fat, one third salt, no sugar; the sugar tank is not used) and the macro balance 25 % protein, 75 % fat. A Keto Cube with a Ketogenic Diet label is a Medical item, and Deluxe and Gourmet Keto Cubes are Treats, like Diet Expansion's Keto Bars. Keto Cubes have their own look.
  - Like Food Cubes' other labels, these are for information only and do not change a cube's value.
  Without Diet Expansion nothing changes; saved Keto Cubes still load, and a printer set to Keto prints ZuFeSas again.

### Changed
- Translations updated for the new and changed texts (machine generated, like the others).
- With Nutrient Bars Diet Expansion, its labels now raise a cube's value like on its bars: Ketogenic Diet +28 / +55 / +82 % (Diet I / II / III), alcohol infusion +10 / +19 / +28 % (Mild / Medium / Strong).
- The Nährwerk AG representative now brings nutrient blocks instead of 2 l bottles and 6 l jugs. Bottles and jugs you already have keep working. The two bottle and jug weights in the settings are replaced by one block weight.
- Settings: every slider now goes from a tenth to five times its default (an uneven default such as 22 is rounded to 20 first, so 2 to 100). Counts and prices never go below 1, chances stop at 100 %. Settings outside the new range are moved to the nearest end. Stock weights and printing power still go down to 0 (not in the stock, free).

### Fixed
- The sliders in the mod settings now show their current value, and have − and + buttons for small adjustments.

## [2.2.0] - 2026-12-01

### Changed

- The Nährwerk AG representative now brings the Food Printer and the ZuFeSa Handbook on every visit; the nutrient bottles and jugs are drawn by weight among the representative's other goods (needs the matching Nährwerk AG version). The bottle and jug settings are now weights; the printer and handbook chance settings are gone.
- The Food Printer now states its energy need the way the game's own machines do: its tooltip shows the required energy for the next cube and warns "INSUFFICIENT ENERGY" when the battery cannot pay for it.
- Liquids poured out of the Coarse Sieve and into the representative's bottles now go through the game's own pouring, so temperatures mix like any other pour.
- The representative's nutrient bottles and jugs now cost what their contents are worth. The game prices every liquid like water, and a container without water like gutterflow (-90 %), so a 2 l bottle of fat came to about 8 credits. Each nutrient now adds its own price per litre: sugar 30, protein 50, fat 60, minerals 20 credits by default, adjustable in the options. Contamination does not count, so a dirty bottle is cheaper. Once you change a bottle's contents (pour out, refill or let the printer draw from it), it is valued like any other container again; what happens inside the bottle by itself, such as microbes reacting, does not count.
- Translations for the new and changed settings and tooltip lines in all ten languages.

## [2.1.2] - 2026-11-30

### Fixed

- Meat (Mystery), Meat (Rat) and Meat (Fish) from the Nutrient Bar Dispenser now count as protein for the purity law, as they already did for the macros. Before, a tank of meat counted against the purity law like water. The ZuFeSa Handbook (page 2) says so in every language.

## [2.1.1] - 2026-11-29

### Fixed

- Older game builds (100-Rev13) threw "Method not found: GameItem.ReadTagInt" whenever the mod read a number from an item (the Coarse Sieve, reported on the Workshop 2026-11-29). Numbers are now read the way the Nutrient Bar Dispenser reads them, which works on older and current builds.

## [2.1.0] - 2026-11-28

### Added

- Requires the new Nährwerk AG framework mod (`naehrwerk`): it prints the "Nährwerk AG" manufacturer line and provides the logo. The Meat Culture Lab, developed here, moved to its own mod, Nährwerk Meat Culture Lab, before release.
- The ZuFeSa Handbook opens with a title page: the full Nährwerk AG logo, the book title and a subtitle. Page 7 now advertises the Nährwerk Meat Culture Lab.
- All Food Cubes items show the manufacturer "Nährwerk AG" in their tooltip.
- The Nährwerk AG representative (called through the framework's business card) also brings the Food Printer with its quick guide and the ZuFeSa Handbook on every visit, plus bottles (2 l, 50 % each) and jugs (6 l, 20 % each) of sugar, protein, fat and minerals. Each is filled to the brim with one nutrient, contaminated the way the game dirties water (organic waste, microbes, physical and chemical contaminant, minerals and heavy metal in the game's proportions, plus microplastic and debris, which make up 12 % of the dirt when light, 18 % when heavy and 25 % in a bad batch): usually light, 2-6 % mixed like base water; sometimes heavy, 6-15 % like rust water; now and then a bad batch, 15-30 % like gutterflow. Within light and heavy the amount leans to the dirty end, as in the game. The Inventor still sells the printer as before. Dev menu entry to spawn the four bottles.
- Options for the representative's stock (section "Nährwerk representative": chance for the printer, the handbook, each nutrient bottle and each nutrient jug) and for contamination (section "Contamination": chance of any contamination, default 100 %; of those, chance of a bad batch of 15-30 %, default 10 %, and of heavy contamination of 6-15 %, default 30 %; the rest is light, 2-6 %). Changes apply to the next visit.
- The new texts (title page, page 7, representative and contamination settings) are translated into all ten other languages (machine generated, like the rest).

## [2.0.0] - 2026-11-28

Major version because the setting "Base value per ml" (`value_per_ml`) was replaced by "Value per 500 kcal" (`value_per_500_kcal`); a changed old value is not carried over.

### Added

- Machine-generated translations into French, Spanish, Italian, Brazilian Portuguese, Polish, Russian, Simplified Chinese, Japanese and Korean (all texts and the handbook). Grade, balance and caffeine names follow the Nutrient Bar Dispenser's own translations where it has them.
- Cubes with caffeine, narcotics or poison are marked like the Nutrient Bar Dispenser's bars: a caffeine label (Mild / Strong / Extreme), a euphoria label plus the item types Narcotic and Substance, a lethal-poison label and the Poison type, for information only: unlike the bars they do not change the cube's value, which comes only from calories and grade. Strength is measured per 500 kcal of cube. Cubes with a real dose of a controlled substance (Fanta, nightmare caps, dream caps, Zyanide) or a lethal amount of poison are contraband, at the dispenser's levels; caffeine stays legal.
- Coarse Sieve: a reusable metal sieve for pitchers and other filter containers (filter size 100). It strips Physical Contaminant (and plant matter, mushes, debris) out of dirty water while microbes, organic waste, minerals and everything finer pass. It clogs after about 300 ml of Physical Contaminant (400 durability, like the water filter; setting "Coarse Sieve capacity", `sieve_durability`) and then lets everything through; the caught grit stays in the sieve (shown in its tooltip). To clean it, select it and use it on a liquid container: the grit is poured in as far as there is room and the sieve opens up again in the same proportion. The Inventor sells it once Nutrient Bars are unlocked, with its own chance per visit. Dev menu spawn entry.
- Sugar, starch, protein and fat now have their own colours in liquid containers (cream, beige, tan and gold) instead of the teal of water. This applies to every container in the game while the mod is active.

### Changed

- The Inventor only offers the Food Printer and the ZuFeSa Handbook once the Nutrient Bar Dispenser's second upgrade, Upper Levels Waste Management, is unlocked as well. The Coarse Sieve still only needs Nutrient Bars.
- Grading: the ZuFeSa purity law (by volume one third sugar, one third protein and fat, one third salt) is now the main factor and the macro balance (25 % protein, 50 % carbs, 25 % fat of the calories) a secondary one. Their penalties add up instead of only the worse one counting, and a cube can now drop to Gutter Grade without Trash. Gourmet needs an Ideal purity law, Ideal macros and 70 % Utilization. Starch counts as sugar; water, slush and anything else count against the purity law.
- Price: by calories like the Nutrient Bars (22 credits per 500 kcal, uncapped) instead of by volume, with the grade on top. Ideal cubes cost about the same as before; watered-down cubes less.
- The setting "Base value per ml" (`value_per_ml`) is replaced by "Value per 500 kcal" (`value_per_500_kcal`, default 22); a changed old value is not carried over. Cubes already printed keep their price.
- The printer window shows the purity law and macro balance instead of nutrient and salt balance.
- ZuFeSa Handbook: a Nährwerk AG sales pitch on the first page; six pages now, with the dispenser manual's grade table, a purity-law bar, a grade grid for purity law and Utilization, and one for purity law and macros.

## [1.1.0] - 2026-11-27

### Added

- ZuFeSa Handbook: a five-page booklet (English and German) on the purity law, filling the tanks, cube sizes and calories, quality, and a grade table. It uses the Nutrient Bar Dispenser's manual pages and buttons with its own violet section bands and illustrations, and has its own item sprite in the style of the game's spiral-bound manuals. Read it like any other document; the Inventor sells it together with the Food Printer.
- Quick guide note in a new note slot at the end of the Food Printer window, like the vanilla machines' manuals. Printers bought from now on come with it; printers from 1.0.0 load fine but have an empty note slot.
- Dev menu (F9) entry to spawn the handbook.

### Changed

- The mod is now called "Food Cubes - a Nutrient Bars Addon" (the mod id stays `foodPrinter`, so saves and settings are unaffected).

## [1.0.0] - 2026-11-27

First public release on the Steam Workshop.

### Added

- Food Printer machine, a companion to the Nutrient Bar Dispenser (required mod). Panels: power, Sugar, Protein, Fat, Minerals, control, output; the control column and the 6x4 output follow the dispenser's layout. Sold by the Inventor once Nutrient Bars are unlocked.
- Volume slider in 150 ml steps, from 150 ml to 9.6 l. The cube is the smallest one that holds the volume, sizes growing in 3D: 1x1 up to 150 ml, 2x2 up to 1,200 ml, 3x3 up to 4,050 ml, 4x4 up to 9,600 ml.
- Every 150 ml is always taken from the four tanks in fixed amounts, whatever they hold: 50 ml from Sugar, 30.8 ml from Protein, 19.2 ml from Fat (protein and fat carry the same calories) and 50 ml from Minerals. Each tank gives a slice of all its liquids, which go into the cube.
- ZuFeSa Cubes in four sizes (1x1, 2x2, 3x3, 4x4 cells). Their calories come from their contents, uncapped: pure ingredients give 1/3 sugar, 1/3 protein and fat, 1/3 salt, about 608 kcal per 150 ml and the dispenser's Ideal balance; four tanks of fat give 8 kcal per ml. Named after their purity law (Zucker, Fett, Salz); Gourmet cubes get their own flavour text about hand-printed organic ZuFeSas. Food unless they are over 15 % Trash; luxury items only at Gourmet Grade, like the dispenser's bars. Drawn from a corner like the game's flux cubes, layers running around both faces.
- Utilization slider (70 to 100 %, steps of 5) like the dispenser's: lower Utilization draws more, wastes the surplus and raises the quality grade.
- Quality grades graded like the dispenser's bars (Utilization, balance, Trash cap), plus a salt balance: the cube should be one third salt (minerals); within 10 % of that is Ideal, no salt at all is One-sided. The worse of nutrient and salt balance counts; the base value is a price per ml (by volume, not calories), and the grade is a label on the cube like the dispenser's bar quality (e.g. "Gourmet Grade (value +140%)", down to Gutter -60 %), so off-ratio cubes are always worth less.
- Window lines for what the next cube uses, its calories, grade, protein/carbs/fat/salt/Trash shares and both balances; a tooltip line on the machine for its next cube (cubes use only the game's own tooltip).
- Settings: energy per litre, base value per ml, Inventor stock chance.
- Dev menu (F9) spawn entries for the Food Printer and a 2x2 ZuFeSa Cube; the item goes into the player inventory, or onto the back or front counter if that is full.
- English and German text. Colours halfway between the Nutrient Bar Dispenser and hypertech items; the machine sprite has the vanilla 3D printer's and furnace's depth (flat tones, ribbed side faces, recesses with a cream lip, calm glass glare) in the Nutrient Bar Dispenser's colours shifted towards hypertech (violet steel, gold trim, teal screen); the same outline as the dispenser (full 48x48, corners cut in three steps, 1 px dark edge), tilted forward like it: the top surface reaches down to the same line as the dispenser's upper unit, with four fill ports in it, and the side panels show their top faces above that line; the four tank windows in the upper half of the front; below them the glass print chamber with the printed cube, and a vent grille like the dispenser's.
