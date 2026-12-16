# Probably Stolen mods

Source code of my mods for [Probably Stolen](https://store.steampowered.com/app/4348910/). Install them from the Steam Workshop; this repository is for reading the code, reporting bugs and suggesting changes.

| Mod | Folder | Mod id | Version | Workshop |
|---|---|---|---|---|
| Nährwerk AG (framework) | [`mods/Naehrwerk`](mods/Naehrwerk) | `naehrwerk` | 1.3.0 | [3847587551](https://steamcommunity.com/sharedfiles/filedetails/?id=3847587551) |
| Food Cubes - a Nutrient Bars Addon | [`mods/FoodPrinter`](mods/FoodPrinter) | `foodPrinter` | 2.5.0 | [3846949928](https://steamcommunity.com/sharedfiles/filedetails/?id=3846949928) |
| Nährwerk Meat Culture Lab | [`mods/NaehrwerkMeatLab`](mods/NaehrwerkMeatLab) | `naehrwerkMeatLab` | 1.2.0 | [3847588030](https://steamcommunity.com/sharedfiles/filedetails/?id=3847588030) |
| Item Duplicator | [`mods/ItemDuplicator`](mods/ItemDuplicator) | `itemDuplicator` | 1.3.0 | [3846821344](https://steamcommunity.com/sharedfiles/filedetails/?id=3846821344) |
| Schlicht & Söhne Storage Solutions | [`mods/SchlichtSoehne`](mods/SchlichtSoehne) | `schlichtSoehne` | 1.1.0 | [3849148211](https://steamcommunity.com/sharedfiles/filedetails/?id=3849148211) |
| Unholy Meat Obelisk | [`mods/UnholyMeatObelisk`](mods/UnholyMeatObelisk) | `unholyMeatObelisk` | 1.0.0 | [3857178986](https://steamcommunity.com/sharedfiles/filedetails/?id=3857178986) |

The Nährwerk mods and Food Cubes need the [Nutrient Bar Dispenser](https://steamcommunity.com/sharedfiles/filedetails/?id=3840417237). Food Cubes and the Meat Culture Lab also need the Nährwerk AG framework. Each mod's `CHANGELOG.md` lists its changes.

**GitHub can be a little ahead of the Workshop.** Changes are published here first; the Workshop only gets stable versions. The versions in the table are the ones in this repository.

## Third-party code

`ModSettingsMenu.cs` in the mod folders is by OwnlyMe ([Mod Settings Menu](https://www.nexusmods.com/probablystolen/mods/1727)), included unchanged as its README invites. It belongs to OwnlyMe and is not covered by this repository's MIT license.

## AI usage

These mods were made by AI (Claude by Anthropic) following my instructions: the AI wrote the code and the scripts that draw the pixel art, and translated the texts. I decided what to build and how it should work, and tested everything in game. On the Workshop they are tagged *AI Code* and *AI Graphics*.

## Bugs and suggestions

Open an [issue](../../issues). Please include the game build (shown in the main menu), the mod version, and the relevant lines from the log: `%USERPROFILE%\AppData\LocalLow\Questing Goose Studio\Probably Stolen\Player.log`.

## Building

Each mod is a .NET Standard 2.1 class library. The project files reference the game's DLLs at `..\..\Probably Stolen_Data\Managed\`, so put a mod's folder into `<game folder>\Modding\` and run:

```
dotnet build -c release
```

Then copy `manifest.xml`, the DLL from `bin\release\netstandard2.1\`, `Localization\`, `Textures\`, `Books\` (if present) and `preview.png` into `<game folder>\Mods\<ModName>\`.

## License

The code is under the [MIT License](LICENSE). The art is made for these mods; some sprites are recoloured versions of the game's own art and remain subject to the game's rights.
