# Pokémon Helper

An always-on-top Windows widget for Pokémon X/Y, Omega Ruby/Alpha Sapphire, Sun/Moon and Ultra Sun/Ultra Moon on Azahar.

## Install

1. [Download Pokémon Helper for Windows x64](https://github.com/seitenshiv2/PokemonHelper/releases/download/v2.5.1/PokemonHelper-v2.5.1-win-x64.zip). The ZIP includes .NET, sprites and item icons.
2. Extract the entire ZIP and open `PokemonHelper.exe`. Keep the extracted files together.
3. Enable RPC in Azahar and start your game. The widget reads battle data through `127.0.0.1:45987`.

## Features

- Live party and opponent tracking, automatic switches, singles, doubles and triples
- Type matchups, offline species search and switch-in comparisons
- Move damage ranges, KO odds and estimated hits to KO
- STAB, stat changes, supported abilities, held items, weather, Reflect and Light Screen
- Animated sprites, item icons and a resizable window that remembers its position

**Gold** means a guaranteed OHKO on hit. **Green** means super effective. **Red** warns of KO risk. **Purple damage** includes a screen reduction.

Click **GIF** to pause animations. Click the **weather bar** to adjust screens on either side. Automatic screen detection requires a recognized X/Y layout. Use the manual controls when you see `?`.

## Build from source

Install the .NET 8 SDK with Windows Desktop support. Run these commands in the project folder.

```powershell
dotnet publish -c Release -o App
.\App\PokemonHelper.exe
```

[Sprite Index](https://projectpokemon.org/home/docs/spriteindex_148/) · [Item icons](https://github.com/kwsch/PKHeX) · [PokéAPI](https://github.com/PokeAPI/pokeapi) · [Gen6 Studio](https://github.com/David-Darras/gen6-studio-plugin) · [PKLab](https://github.com/mrdbmyla/PKLab) · [pokebot-3ds](https://github.com/romanrdecaro-arch/pokebot-3ds)
