# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.3.0] - 2026-12-16

### Added
- A Mod Settings button below Options, in the main menu and the pause menu: one window with the settings of every mod, so they can be changed during a run too. Made by OwnlyMe ([Mod Settings Menu](https://www.nexusmods.com/probablystolen/mods/1727)), included in this mod.

## [1.2.2] - 2026-12-04

### Changed
- With [Better Merchants](https://steamcommunity.com/sharedfiles/filedetails/?id=3834518042), the Duplicator also turns up at its Hypertech night shop, at the Hypertech Smuggler's chance from the settings, and no longer at any other of its shops.

## [1.2.1] - 2026-12-03

### Changed
- Translations updated for the new and changed texts (machine generated, like the others).
- Settings: every slider now goes from a tenth to five times its default (an uneven default such as 22 is rounded to 20 first, so 2 to 100). Counts and prices never go below 1, chances stop at 100 %. Settings outside the new range are moved to the nearest end. "Cost per value" now goes down to 0, which makes copying free.

### Fixed
- The sliders in the mod settings now show their current value, and have − and + buttons for small adjustments.

## [1.2.0] - 2026-12-01

### Changed

- The Duplicator now states its energy need the way the game's own machines do: its tooltip shows the required energy for the item inside and warns "INSUFFICIENT ENERGY" when the battery cannot pay for the copy. With AdvancedUI this appears under Energy.

## [1.1.1] - 2026-11-30

### Fixed

- The copy cost no longer changes with the market. It used the item's current sale value, so store events, trade bonuses and the customer at the counter made copying cheaper or more expensive from one moment to the next. The cost now uses the item's lasting value: its base value, quality and condition labels and its contents, without store events and temporary trade effects.
- The copy slot no longer accepts items. You can only take the finished copy out of it; anything you want copied goes into the input slot.

## [1.1.0] - 2026-11-28

### Added

- Machine-generated translations into German, French, Spanish, Italian, Brazilian Portuguese, Polish, Russian, Simplified Chinese, Japanese and Korean.

### Changed

- Workshop description in the new layout.

## [1.0.1] - 2026-11-28

### Fixed

- Copies no longer share their state with the original: emptying a duplicated jug of water (or changing any other stored amount) also changed the original.

## [1.0.0] - 2026-11-27

### Changed

- First public release on the Steam Workshop. No functional changes since 0.0.7.

## [0.0.7] - 2026-11-27

### Changed

- Copying an item's features now goes through the game's `ModReflect` helper instead of plain .NET reflection, so the mod scan should report no reflection at all.

## [0.0.6] - 2026-11-27

### Changed

- New sprite and preview: the machine now looks like the 3D printer in the hypertech purple and gold colour scheme, instead of its own design.

## [0.0.5] - 2026-11-27

### Fixed

- The Hypertech Smuggler never offered the Duplicator. It is now offered through the Smuggler's own end-of-dialogue stock action, the way More Hypertech Items hooks it, with the chance set by `smuggler_chance`.

### Changed

- The Smuggler integration no longer uses reflection, so it needs no extra capability.

## [0.0.4] - 2026-11-27

### Fixed

- A current converter in the battery slot was accepted but never used or charged. The energy check and payment now go through the game's own power-source functions, which support batteries, hypertech batteries and current converters.
- Battery sprites did not update after energy was deducted.

## [0.0.3] - 2026-11-27

### Changed

- The power panel (battery slot) is now the first panel in the machine window, before input, output and controls. Duplicators saved with 0.0.2 have the old panel order; spawn a fresh one.

## [0.0.2] - 2026-11-27

### Added

- Battery slot in the machine window. Only batteries fit.

### Changed

- The copy cost is drawn from the battery in the machine's own slot instead of the ship's battery pool.
- The output is a single slot that resizes to the copied item, like the input, instead of a fixed 6x6 grid.
- Reworded the status texts "Not enough energy in the battery slot." and "The output slot is occupied."

### Fixed

- The machine window had no battery slot.

## [0.0.1] - 2026-11-27

### Added

- Duplicator machine (3x3 cells, hypertech purple and gold sprite, preview image) that makes an exact copy of the item in its input slot, including everything it contains. The original stays in the input.
- Energy cost of about 2x the item's value up to a value of 160, rising steeply above that. Settings: `cost_factor`, `threshold`, `exponent`.
- Base value of 20,000 credits. The Hypertech Smuggler offers it occasionally (setting `smuggler_chance`, default 20% of visits).
- English localization, a debug spawn entry for the dev menu, and a mod manifest (author Dezimal, game versions 1.0-1.*, no capabilities).

### Fixed

- Compile error CS0176: `ModHook` events are static, so they are no longer accessed through `ModHook.Instance`.
