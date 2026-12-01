# AdvancedUI support for Dezimal's mods

Version 0.1.0 here, a prototype, not on the Steam Workshop yet · [changelog](CHANGELOG.md)

*Your tooltips, filed properly.*

**With [AdvancedUI](https://steamcommunity.com/sharedfiles/filedetails/?id=3833989753) installed, the tooltip lines of my mods appear in AdvancedUI's own sections instead of under "Other".**

## What it does

- Meat Culture Lab: status, product, sample or disk, growth progress as a progress bar, tonight's needs and last night's result, each in the matching AdvancedUI section.
- Food Cubes: the printer's and the Coarse Sieve's lines (once the Food Cubes version with AdvancedUI support is out).
- Item Duplicator, Schlicht & Söhne and later mods can join the same way.

## How it works

My content mods never reference AdvancedUI. Each one offers its tooltip lines through the game's own mod service API (`ModHelper.Expose(modId, "tooltipRows", ...)`), using plain .NET types only. This mod, which requires AdvancedUI, reads them and registers them through AdvancedUI's public API (`AUIProperties.Register`). While it's active, the content mods leave out their plain lines, so nothing shows twice. Without this mod or without AdvancedUI, every mod keeps its normal tooltips.

A row is `{ kind, section, text, current, maximum }`: kind `text` or `progress`, section an AdvancedUI content section id (`status`, `attributes`, `contents`, `energy`, `progress`, ...), and for progress the current and maximum value as invariant numbers.

## Requirements

- [AdvancedUI](https://steamcommunity.com/sharedfiles/filedetails/?id=3833989753)
- At least one of my mods with AdvancedUI support (currently the Meat Culture Lab).

## Building

The project references AdvancedUI's DLL from the Workshop folder (`steamapps\workshop\content\4348910\3833989753\`), so subscribe to AdvancedUI before building.

## Source code

This folder is the source code (MIT license, see the [repository](https://github.com/maroontin/probably-stolen-mods)). Bug reports and suggestions are welcome as [issues](https://github.com/maroontin/probably-stolen-mods/issues) or as comments on the Workshop page. This folder can be a little ahead of the Workshop: changes are published here first, and the Workshop only gets stable versions.
