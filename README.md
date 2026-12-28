# Pokémon Helper

An always-on-top Windows widget for Pokémon X/Y, Omega Ruby/Alpha Sapphire, Sun/Moon and Ultra Sun/Ultra Moon on Azahar.

## Download for Windows x64

**[Download PokemonHelper.exe](https://github.com/seitenshiv2/PokemonHelper/releases/download/v2.9.1/PokemonHelper.exe)** · Recommended

1. Double-click `PokemonHelper.exe`. The first launch may take a moment while .NET unpacks the bundled files.
2. Enable RPC in Azahar and start your game. Pokémon Helper reads battle data through `127.0.0.1:45987`.

**[Download the ZIP instead](https://github.com/seitenshiv2/PokemonHelper/releases/download/v2.9.1/PokemonHelper-v2.9.1-win-x64.zip)** if you want direct access to the sprites and item icons. Extract the entire ZIP and run `PokemonHelper.exe` from the extracted folder.

Both downloads include .NET 8 and all artwork.

## Features

- Live party order, status badges and automatic tracking of switches
- Singles, doubles and triples. In doubles, see each move's damage and KO odds against both active opponents at once.
- Type matchups, offline search and switch-in damage comparisons
- Damage ranges and hits to KO, including STAB, stat stages, burn, paralysis, weather and screens
- Natures, supported abilities and held items with offline tooltips
- All 48 Mega Evolutions, animated sprites and item icons
- Resizable window that remembers its position

**Gold** means a guaranteed OHKO on hit. **Green** means super effective. **Red** warns of KO risk. **Purple damage** includes a screen reduction.

Click **GIF** to pause animations. Click the **weather bar** to adjust screens on either side. Automatic screen timers require a recognized X/Y layout. Weather timers use recognized Gen 6 battles. **?** means the count is unverified. Choose **Reset to live conditions** to clear manual settings.

## Controls

- Hover a move for HP and critical hit estimates. Green is remaining HP, gold is the roll range and red is lost HP. Move order assumes equal priority.
- Use **Switch** to compare reserves and **Log** for the last 250 observed events. The log groups observed actions and follows the latest events until you scroll up. An asterisk marks moves inferred from PP. Click **PP** to see remaining uses. Damage is the net change between samples.
- Click **↕** for compact mode. Scroll below Battle for **Inspect** and **Wild catch odds**. These use base species data from PokéAPI. Conditional ball bonuses assume the named conditions.
- Click the weather bar for manual field effects. Set extra Spikes layers manually. Toxic estimates use the first tick.
- At launch the app checks GitHub for newer releases. Battle data stays local.

## Screenshots

| Singles | Doubles | Switch-ins | Battle log |
| --- | --- | --- | --- |
| ![Battle with screen timers](docs/battle.png) | ![Damage against both active opponents](docs/doubles.png) | ![Incoming damage by teammate](docs/switch.png) | ![Battle log with inferred moves and HP changes](docs/log.png) |

## Build from source

Install the .NET 8 SDK with Windows Desktop support. Run these commands in the project folder.

```powershell
dotnet publish -c Release -o App
.\App\PokemonHelper.exe
```

[Sprite Index](https://projectpokemon.org/home/docs/spriteindex_148/) · [Item icons](https://github.com/kwsch/PKHeX) · [PokéAPI](https://github.com/PokeAPI/pokeapi) · [Gen6 Studio](https://github.com/David-Darras/gen6-studio-plugin) · [PKLab](https://github.com/mrdbmyla/PKLab) · [pokebot-3ds](https://github.com/romanrdecaro-arch/pokebot-3ds)
