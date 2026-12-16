# Changelog

All notable changes to this mod are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.3.0] - 2026-12-16

### Added
- A Mod Settings button below Options, in the main menu and the pause menu: one window with the settings of every mod, so they can be changed during a run too. Made by OwnlyMe ([Mod Settings Menu](https://www.nexusmods.com/probablystolen/mods/1727)), included in this mod.

### Changed
- The manufacturer "Nährwerk AG" is now shown only with [AdvancedUI](https://steamcommunity.com/sharedfiles/filedetails/?id=3833989753), in the top right of its tooltips. The game's own tooltips no longer name it.

### Fixed
- With [Kuon's medicine crafting mod](https://steamcommunity.com/sharedfiles/filedetails/?id=3847108241), Nährwerk AG items no longer yield Pastel's signature isotope. They have none to extract.

## [1.2.1] - 2026-12-04

### Changed
- With [Better Merchants](https://steamcommunity.com/sharedfiles/filedetails/?id=3834518042), its night shops leave this mod's items to the Nährwerk AG representative.

## [1.2.0] - 2026-12-03

### Changed
- Translations updated for the new and changed texts (machine generated, like the others).
- The representative no longer brings exactly the set number of items: the setting is now the average. Most visits bring about that many, some a little more or less. The settings window shows the spread next to the value. Setting it to 0 means the representative only brings the machines and their manuals.
- Settings: every slider now goes from a tenth to five times its default (an uneven default such as 22 is rounded to 20 first, so 2 to 100). Counts and prices never go below 1, chances stop at 100 %. Settings outside the new range are moved to the nearest end.

### Fixed
- The sliders in the mod settings now show their current value, and have − and + buttons for small adjustments.

## [1.1.0] - 2026-12-01

### Changed

- The representative's stock now works like the game's own traders: the machines and their manuals come on every visit, everything else is drawn by weight from a stock list in the game's loot registry, a few items per visit (setting "Items rolled per visit", 6 by default). Other mods can add their own items to the representative's stock. Older versions of the Nährwerk machine mods keep working with their old chance lists.
- Translations for the new setting in all ten languages.

## [1.0.1] - 2026-11-30

### Fixed

- With AdvancedUI installed, "Nährwerk AG" now sits in the top right of the tooltip header like the game's own manufacturers, instead of under "Other". It stays gold, underline included.

## [1.0.0] - 2026-11-28

### Added

- Nährwerk AG framework, split off from Food Cubes: the company shared by the Nährwerk mods (Food Cubes, Nährwerk Meat Culture Lab).
- Manufacturer line "Nährwerk AG" (gold) in the tooltip of every item with the manufacturer id `naehrwerk`.
- Nährwerk AG logo: a Werkbund-style hexagon with three bars for the purity law's thirds, with the wordmark for the books' title pages (`naehrwerk:naehrwerkLogo`).
- Network upgrade "Nährwerk AG" (Wild, 300, needs Upper Levels Waste Management and sits right after it): Wild hands over Nährwerk AG's business card (number 62479).
- Phone contact: the first call introduces the company and sends a representative the next day; later calls order one (3-day cooldown).
- The representative (four men and four women from the lab and medical staff in Nährwerk house colours) sells the products every installed Nährwerk machine mod lists: each mod writes `itemId:percent` entries to its mod data under `naehrwerkStock` when a game loads. Prices carry the suppliers' markup set by the difficulty (the vanilla supplier feature: 50 % times the difficulty's supplier markup multiplier).
- Machine-generated translations into German, French, Spanish, Italian, Brazilian Portuguese, Polish, Russian, Simplified Chinese, Japanese and Korean.
- Workshop picture (`publish/workshop_splash.png`, drawn by `art/workshop_splashes.py`) and Workshop description.
