# Pokémon Helper

An always-on-top battle companion for **Azahar on Windows x64**. Works with Pokémon X/Y, Omega Ruby/Alpha Sapphire, Sun/Moon and Ultra Sun/Ultra Moon.

**[Download PokemonHelper.exe](https://github.com/seitenshiv2/PokemonHelper/releases/latest/download/PokemonHelper.exe)** · [Portable ZIP](https://github.com/seitenshiv2/PokemonHelper/releases/download/v2.9.3/PokemonHelper-v2.9.3-win-x64.zip) · [Changelog](CHANGELOG.md)

1. Run `PokemonHelper.exe`. If you chose the ZIP, extract it first. Both downloads include .NET 8 and the artwork.
2. Enable RPC in Azahar at `127.0.0.1:45987`, then start your game. Pokémon Helper only reads game data.

## Features

| Battle | Switch | Types | Log |
| --- | --- | --- | --- |
| ![Damage against both opponents in doubles](docs/doubles.png) | ![Switch recommendation and incoming damage](docs/switch.png) | ![Type matchups](docs/types.png) | ![Battle log](docs/log.png) |

- **Battle** tracks switches in singles, doubles and triples. In supported Gen 6 doubles it follows the teammate choosing a move. Compare damage, KO odds, Speed and priority. Hover over moves for HP previews, aura and item boosts, and critical hit estimates.
- **Switch** recommends a reserve and shows how much damage each teammate could take.
- **Types** groups weaknesses, resistances and immunities. Search offline by name or Pokédex number.
- **Log** records switches, HP changes and moves inferred from PP. Gen 6 battles also show turns when available.
- **Inspect** shows opponent IVs, EVs, friendship and upcoming moves. Right-click a party sprite in automatic mode to inspect a teammate.
- **Catch** ranks balls by estimated odds per throw. Dusk Ball uses the emulator clock and known Gen 6 cave scenes. Click the Dusk setting to correct it for this encounter, including Gen 7 caves.

Includes Mega Evolutions, animated sprites, item and ability tooltips, weather and screen effects, and a compact mode.

Click the download icon beside **GIF** to check for updates.

<details>
<summary>Build from source and credits</summary>

Install the .NET 8 SDK with Windows Desktop support, then run the following in the project folder.

```powershell
dotnet publish -c Release -o App
.\App\PokemonHelper.exe
```

[Sprite Index](https://projectpokemon.org/home/docs/spriteindex_148/) · [Item icons](https://github.com/kwsch/PKHeX) · [PokéAPI](https://github.com/PokeAPI/pokeapi) · [Gen6 Studio](https://github.com/David-Darras/gen6-studio-plugin) · [PKLab](https://github.com/mrdbmyla/PKLab) · [pokebot-3ds](https://github.com/romanrdecaro-arch/pokebot-3ds)

</details>
