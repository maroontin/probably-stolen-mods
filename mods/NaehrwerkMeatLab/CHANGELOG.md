# Changelog

All notable changes to this mod are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.2.0] - 2026-12-16

### Added
- A Mod Settings button below Options, in the main menu and the pause menu: one window with the settings of every mod, so they can be changed during a run too. Made by OwnlyMe ([Mod Settings Menu](https://www.nexusmods.com/probablystolen/mods/1727)), included in this mod.
- With [AdvancedUI](https://steamcommunity.com/sharedfiles/filedetails/?id=3833989753), the Meat Culture Lab's tooltip lines appear in its sections (Status, Attributes, Contents, Progress) instead of under Other.

## [1.1.3] - 2026-12-04

### Changed
- With [Better Merchants](https://steamcommunity.com/sharedfiles/filedetails/?id=3834518042), its night shops leave this mod's items to the Nährwerk AG representative.

## [1.1.2] - 2026-12-03

### Fixed
- Translations now actually show: since the last translation update the game read every translated text under a wrong name and fell back to English.

## [1.1.1] - 2026-12-03

### Changed
- Settings: every slider now goes from a tenth to five times its default (an uneven default such as 22 is rounded to 20 first, so 2 to 100). Counts and prices never go below 1, chances stop at 100 %. Settings outside the new range are moved to the nearest end. Stock weights and lab power still go down to 0 (not in the stock, free).

### Fixed
- The sliders in the mod settings now show their current value, and have − and + buttons for small adjustments.

## [1.1.0] - 2026-12-01

### Changed

- The Nährwerk AG representative now brings the lab and its manual on every visit; culture disks, modules and feed are drawn by weight among the representative's other goods (needs the matching Nährwerk AG version). Those settings are now weights; the lab and manual chance settings are gone.
- The lab now uses the game's own progress display, like the vanilla machines: "Working" with a progress bar and the grown kcal towards the next piece, or "Ready" without a culture. AdvancedUI shows it under Progress without any extra mod. The lab's status line now only appears when something stops it (no power, no feed, output full, ...). Labs in existing saves keep their progress.
- Translations for the new and changed settings and tooltip lines in all ten languages.

### Fixed

- The tooltip of a basic or renewing culture disk in the lab showed a raw text key (labTipDiskLeft) instead of how many pieces the disk can still grow.

## [1.0.1] - 2026-11-29

### Fixed

- Older game builds (100-Rev13) threw "Method not found: GameItem.ReadTagInt" whenever the mod read a number from an item (the Coarse Sieve, reported on the Workshop 2026-11-29). Numbers are now read the way the Nutrient Bar Dispenser reads them, which works on older and current builds.

## [1.0.0] - 2026-11-28

### Added

- Nährwerk Meat Culture Lab, split off from Food Cubes (never released there). Needs the Nährwerk AG framework mod (`naehrwerk`) and the Nutrient Bar Dispenser. All ids, text keys and tags use camelCase (`naehrwerkMeatLab`, `naehrwerkCultureDisk1x1`, ...).
- Sold only by the Nährwerk AG representative (framework): the lab with its manual and one basic culture disk of each size; rarely renewing disks or culture modules (15 % each), very rarely hypertech disks or the recycler (4 % each). Now and then ready-mixed feed: a 2 l bottle (35 %) or a 6 l jug (15 %) of plant matter, water and minerals in the 16:8:1 ratio, contaminated the way the game dirties water plus microplastic and debris, like Food Cubes' nutrient containers (usually 2-6 % mixed like base water, sometimes 6-15 % like rust water, now and then 15-30 % like gutterflow). Dev menu entry to spawn a feed bottle.
- Options for every chance of the representative's stock (section "Nährwerk representative": lab, manual, basic / renewing / hypertech disks per size, culture modules, recycler, feed bottle, feed jug) and for the feed's contamination (section "Contamination": any contamination 100 %, bad batch 10 %, heavy 30 %). Changes apply to the next visit.
- Meat Culture Lab, a 4x3 machine in the style of the Aquaculture System that grows meat overnight. Its window is laid out like the Hydroponic System: power, modules, feed tank, culture input, output and an instruction note. Status, progress bar, tonight's yield, the disk's remaining pieces and the feed conversion (how much of the plant matter's calories become meat, raised by Quality modules) are in the tooltip; the picture shows an empty tank, plain broth, or broth with meat chunks while growing.
  - Feed: a built-in 25 l feed tank (the water jug's look; like the Aquaculture System's tank it stays in the machine), one batch of the ideal 16:8:1 mix of plant matter, water and minerals. Each night the lab draws 1 l (at 400 kcal per night), uses plant matter, water and minerals in that ratio and pours the rest back: nothing else reaches the meat, but dirty or diluted feed grows slower. A raw meat's worth (1,200 kcal) takes three nights and 1.6 l of plant matter.
  - Small pieces add up: the night's growth covers as many pieces as it can (a 1x1 disk finishes two or three nuggets a night); a full output stops the night, and unused feed stays in the tank.
  - Power per night is a setting ("Meat Culture Lab power per night", default 50).
  - Universal modules work as on the hydroponic: Efficiency lowers power use, Performance (0.5 ratio) speeds up growth, Quality (0.5 ratio) saves feed.
- Culture disks (1x1, 1x2, 2x2, 2x3) set the size of each grown piece and wear with every piece (one point per cell; 24 points: 24 nuggets, 12 strips, 6 slabs or 4 blocks). Three tiers: basic disks wear out (90-200), renewing disks recover 3 points a night like the advanced water filter (360-800), hypertech disks never wear (1,500-3,200). Raw meat, small raw meat, morsels and small morsels also work as samples of their own size (2x3, 2x2, 1x2, 1x1), but a sample always grows cultured flesh, whatever the modules, and is spent after 2 or 3 pieces (rolled when first used, shown in the tooltip).
- Cultured flesh in four sizes: what the lab grows without a culture module. Counts as meat for carnivores, same calories as the mystery meat of that size, a little over half its price.
- Culture modules for fish, rat, mystery meat and fat: the lab grows the real product (fish fillets, rat meat, mystery meat, fat meat; fat is always 2x2) at a performance cost (fish -40 %, rat -25 %, mystery -15 %, fat -50 %, halved by the lab's 0.5 ratio). They only work with a culture disk. One kind at a time: the module bay refuses a culture module of another kind.
- Culture Module: Meat Recycler (high tier, hypertech look, 2,400, rare): the lab also uses liquid meat from the feed tank (the Nutrient Bar Dispenser's mystery, rat and fish meat, 4 kcal per ml), one kcal of meat per kcal, in place of plant matter and before it; water and minerals are still needed in the recipe ratio (2/3 ml water and 1/12 ml minerals per kcal); it grows cultured flesh, has no performance cost and blocks the other culture modules. The tooltip shows the 1:1 conversion and how much of tonight's yield comes from liquid meat.
- Meat Culture Manual (Nährwerk AG), a second 8-page book: welcome, feed, culture disks, disk tiers, meat samples, culture modules, the night shift, and a closing page advertising the ZuFeSa Handbook.
- Machine-generated translations into German, French, Spanish, Italian, Brazilian Portuguese, Polish, Russian, Simplified Chinese, Japanese and Korean, including the Meat Culture Manual.
- Workshop picture (`publish/workshop_splash.png`, drawn by the framework's `art/workshop_splashes.py`) and Workshop description.
