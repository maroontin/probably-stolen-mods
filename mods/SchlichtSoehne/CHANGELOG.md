# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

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
