# Changelog

All notable changes to this mod are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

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
