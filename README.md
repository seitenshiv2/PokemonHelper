# Pokémon Helper

An always-on-top Windows widget for Pokémon X/Y, Omega Ruby/Alpha Sapphire, Sun/Moon and Ultra Sun/Ultra Moon on Azahar.

## Download for Windows x64

**[Download PokemonHelper.exe](https://github.com/seitenshiv2/PokemonHelper/releases/download/v2.7.0/PokemonHelper.exe)** · Recommended

1. Double-click `PokemonHelper.exe`. The first launch may take a moment while .NET unpacks the bundled files.
2. Enable RPC in Azahar and start your game. Pokémon Helper reads battle data through `127.0.0.1:45987`.

**[Download the ZIP instead](https://github.com/seitenshiv2/PokemonHelper/releases/download/v2.7.0/PokemonHelper-v2.7.0-win-x64.zip)** if you want direct access to the sprites and item icons. Extract the entire ZIP and run `PokemonHelper.exe` from the extracted folder.

Both downloads include .NET 8 and all artwork.

## Features

- Natures beside abilities on both battle cards
- Weather-adjusted stats and speed-based damage for Electro Ball and Gyro Ball

- Live party and opponent tracking, automatic switches, singles, doubles and triples
- Type matchups, offline species search and switch-in comparisons
- Move damage ranges, KO odds and estimated hits to KO
- STAB, stat changes, supported abilities, held items, weather, Reflect and Light Screen
- All 48 Mega Evolutions, including the X and Y forms of Charizard and Mewtwo
- Offline tooltips for abilities and held items. Hover over a name or item icon.
- Animated sprites, item icons and a resizable window that remembers its position

**Gold** means a guaranteed OHKO on hit. **Green** means super effective. **Red** warns of KO risk. **Purple damage** includes a screen reduction.

Click **GIF** to pause animations. Click the **weather bar** to adjust screens on either side. Automatic screen detection requires a recognized X/Y layout. A timer such as **3t** means three turns left. **?** means the game supplied no verified count or you set the screen manually.

## Screenshots

| Battle and screen timers | Switch-in damage | Type matchups |
| --- | --- | --- |
| ![Battle with Reflect and Light Screen countdowns](docs/battle.png) | ![Incoming damage by teammate](docs/switch.png) | ![Drowzee type matchups](docs/types.png) |

## Build from source

Install the .NET 8 SDK with Windows Desktop support. Run these commands in the project folder.

```powershell
dotnet publish -c Release -o App
.\App\PokemonHelper.exe
```

[Sprite Index](https://projectpokemon.org/home/docs/spriteindex_148/) · [Item icons](https://github.com/kwsch/PKHeX) · [PokéAPI](https://github.com/PokeAPI/pokeapi) · [Gen6 Studio](https://github.com/David-Darras/gen6-studio-plugin) · [PKLab](https://github.com/mrdbmyla/PKLab) · [pokebot-3ds](https://github.com/romanrdecaro-arch/pokebot-3ds)
