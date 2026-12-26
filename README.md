# Pokémon Helper 2.5.0

A compact, always-on-top WPF battle assistant for Pokémon X/Y, Omega Ruby/Alpha Sapphire, Sun/Moon and Ultra Sun/Ultra Moon on Azahar. Built with C# and .NET 8 on Windows. It reads local emulator data and provides offline type search.

## Quick start

Install the .NET 8 SDK with Windows Desktop support. From the project directory run:

    dotnet publish -c Release -o App

Enable Azahar RPC, start a supported game and open App/PokemonHelper.exe. The repository includes held-item icons. The Windows release includes sprites for 807 species. Click GIF in the title bar to pause or resume animations. The setting persists across launches. Gold marks a guaranteed OHKO on hit, green marks super-effective moves and red flags incoming KO risk. The app uses UDP on localhost port 45987.

## Held items and opposing teams

The battle cards show held items. Hover over any team sprite for item and ability details. Click an active opponent to change targets or a reserve for a moves preview. IN means on the field. FNT means fainted. The full enemy team requires validated team records. Gen 6 reads current item changes. Gen 7 uses the stored item, which may lag consumption or removal.

Supported item effects include Choice Band and Specs, type boosters, plates, gems, Life Orb, Expert Belt, Muscle Band, Wise Glasses, Assault Vest, Eviolite, Light Ball, Thick Club, Deep Sea Tooth and Scale, Air Balloon, Focus Sash and type-resist berries. The damage model does not simulate item removal between turns, recovery from Leftovers or every species-specific interaction.

## Weather and screens

The condition bar shows weather and remaining turns when available. R means Reflect, LS means Light Screen, a dash means neither and ? means unverified. Click the bar to override a field or restore live settings. Unknown effects are omitted. X/Y screen detection checks the loaded module layout before interpreting either side. Other layouts fall back to manual settings. Weather detection uses validated Gen 6 battle records. For Gen 7 use the manual controls. Only one side's screens apply to each damage direction. Multi battles use the reduced screen modifier. Brick Break, Psychic Fangs and Infiltrator bypass screens. The helper does not simulate terrain or entry hazards.

Weather data was checked with sunlight in Pokémon X 1.0 under Azahar 2127.1.1. Active screen effects were tested with synthetic records. Item names follow [PKHeX item IDs](https://github.com/kwsch/PKHeX/blob/master/PKHeX.Core/Resources/text/items/text_Items_en.txt). Battle layouts use the [Gen6 Studio weather](https://github.com/David-Darras/gen6-studio-plugin/blob/master/lib/include/battle/constant/weather.h) and [team effect](https://github.com/David-Darras/gen6-studio-plugin/blob/master/lib/include/battle/constant/team_effect_kind.h) definitions.

Held-item icons come from the [PKHeX Big Items collection](https://github.com/kwsch/PKHeX/tree/master/PKHeX.Drawing.PokeSprite/Resources/img/Big%20Items). Hover to see item names. A diamond marks a missing icon.

## Sprite files

The release includes 805 animated sprites and static front views for Komala and Ferroseed from the [Project Pokémon Sprite Index](https://projectpokemon.org/home/docs/spriteindex_148/). The source checkout supports local sprite files.

Place GIFs you have permission to use in App/Sprites with names such as frogadier.gif or 657.gif and restart. Use a numbered form ID for alternate forms. The reader accepts local GIFs up to 512 by 512 pixels, 300 frames, 8 MB and four million total frame pixels. No media downloads occur at runtime. Optional party.png uses the 12-column, 40 by 30 pixel sheet layout. App.ico sets the window icon.

The earlier Malwarebytes reports for older builds have not been resolved. The live X/Y field reader was checked in a Pokémon X single battle across a switch. Multiple opponent records were seen in a live double battle. Automatic double and triple formats were tested with simulated records.

## Abilities, typing and stages

Bright blue move names get the same-type attack bonus (STAB). Hover for the multiplier. Protean is evaluated independently for each move in both generations. Hover to see how the resulting defensive type changes incoming damage if the user moves first. Gen 6 uses the battle type fields when validated. Gen 7 uses stored form typing for defense. Types shows the type chart, while Battle and Switch apply supported abilities. Signed numbers under stats show stage changes already applied to the stat above. Speed stages do not predict move order.

Supported effects include Protean, Adaptability, Technician, Huge Power, Pure Power, Hustle, Guts, Blaze, Torrent, Swarm, Overgrow, Iron Fist, Mega Launcher, Strong Jaw, Tough Claws, Defeatist, Steelworker, Normal-type conversions, Liquid Voice, Tinted Lens, Neuroforce, Scrappy, Mold Breaker, Teravolt, Turboblaze, Unaware, Sturdy, Multiscale, Shadow Shield, Thick Fat, Heatproof, Fur Coat, Marvel Scale, Filter, Solid Rock, Prism Armor, Fluffy, Wonder Guard, Levitate, elemental absorptions, Soundproof and Bulletproof. Not every interaction is supported. For example, Flash Fire blocks incoming Fire but does not track its activated attack boost. Effects like Moxie, Speed Boost and Intimidate are reflected through stages when the game applies them. No assumption is made that a displayed ability has activated.

References include [Gen 6 damage mechanics](https://github.com/smogon/damage-calc/blob/master/calc/src/mechanics/gen56.ts), [Gen 7 mechanics](https://github.com/smogon/damage-calc/blob/master/calc/src/mechanics/gen789.ts), [move flags](https://github.com/PokeAPI/pokeapi/blob/master/data/v2/csv/move_flag_map.csv) and [Protean](https://bulbapedia.bulbagarden.net/wiki/Protean_(Ability)).

## Automatic field tracking

Auto appears when the game configuration and matching client and server team lists can be read. The helper follows newly entered teammates and foes and excludes reserves from the active roster. Click any party member to preview its moves until the next change on your side. Click the In battle bar to return to the lead. In doubles and triples click an active opponent to focus it. Automatic selection follows replacements, not the command cursor.

If the layout cannot be verified, the manual controls remain available. This is particularly relevant for Gen 7, which has no independently verified field layout here. In manual mode select the format and correct field selections after switches. Click a dim reserve to replace the focused foe. Right-click a teammate to mark it in.

Green means a rated 2× or 4× attack, or a guaranteed KO on a successful hit using current HP and the calculator assumptions. Hover for the move. A red warning can appear together with green. Gen 6 uses the live ability when available, otherwise the stored ability is shown.

Sources include [Gen6 Studio battle structures](https://github.com/David-Darras/gen6-studio-plugin/tree/master/lib/include/battle/native), [PokéAPI ability names](https://github.com/PokeAPI/pokeapi/blob/master/data/v2/csv/ability_names.csv) and the [PKHeX record definitions](https://github.com/kwsch/PKHeX/tree/master/PKHeX.Core/PKM).

A red KO or ! warns that one maximum rated hit from each marked opponent together could knock that teammate out. Hover for the moves and combined damage. Green and red can appear together. Unknown moves, conditional power, allied attacks, triple-battle reach and enemy targeting choices are not modeled. Switch shows the selected opponent individually.

An asterisk marks attacks using the 0.75 spread modifier. Use the spread toggle when only one target is in reach. Move target categories come from PokéAPI moves.csv (9 and 11).

## Controls

Drag the title to move and resize from any edge. Close with × to save bounds in %LOCALAPPDATA%\PokemonHelper\v2-bounds.txt. Start a supported game with Azahar RPC enabled. Search by name or number, then clear the field or press Esc to return to the game.

- Battle shows the selected teammate above the active opponent. Click a sprite to change your selection. Blue marks the selection and green marks super-effective coverage or a guaranteed one-use KO.
- Click DMG % to toggle damage in HP. Percentages use maximum HP. The KO column uses remaining HP. OHKO means a guaranteed knockout on a successful hit under the model. A percentage indicates the probability of knocking out in one use. 2HKO means two successful uses. A range such as 2–3× means two to three uses. Hover over a row for details. Unavailable or ambiguous live records do not produce estimates.
- Click an opponent move to compare it across the team in Switch. Worst hit chooses the highest estimated maximum damage for each member. Click a teammate there to return to Battle. Stored moves are used when live PP cannot be verified.
- Types shows defenses against all 18 attack types. Search also works offline.

The panel estimates the chance of removing the target's remaining HP in one successful use and the minimum and maximum successful uses needed with unchanged conditions. It uses level, physical or special stats, available stat stages, burn, move power for the game generation, same-type attack bonus and type effectiveness. It enumerates all 16 normal damage rolls and all 256 roll pairs for supported two-strike moves. The estimate excludes misses, critical hits, unsupported effects, recovery and most conditional bonuses. Some variable moves are marked unavailable. Moves with no PP are omitted.

References include the [damage formula](https://bulbapedia.bulbagarden.net/wiki/Damage) and PokéAPI's [move history](https://github.com/PokeAPI/pokeapi/blob/master/data/v2/csv/move_changelog.csv) and [move metadata](https://github.com/PokeAPI/pokeapi/blob/master/data/v2/csv/move_meta.csv).

Blue, amber and red bars show remaining HP. Manual search changes the target while party updates continue.

The multipliers apply to incoming attacks in Gen 6 and 7. The type chart excludes ability effects and field conditions. Manual mode lists healthy opponent records, which can include reserves. Stored regional forms and several alternate forms are recognized. Use search for Mega Evolutions, ambiguous forms or temporary transformations.

The reader lists processes, selects the matching RPC process when necessary and reads memory via UDP 127.0.0.1:45987. Selecting a process changes Azahar's shared RPC target. It never writes game memory, captures screens or sends gameplay input.

The profiles are source-based and tested with simulated packets. The live X/Y party read was verified outside battle. Other releases remain unverified. Game revisions, modified games and other layouts can change offsets. If the display stays blank or stale, use manual search. The X/Y fallback marked Base typing uses the active species and battle process without a validated party record.

## Build and checks

    dotnet publish -c Release -o App
    dotnet App/PokemonHelper.dll --test
    dotnet App/PokemonHelper.dll --layout-test

An exit code of zero means success. The first test runs a loopback simulator on an ephemeral port. The second checks WPF layout and search without connecting to Azahar.

## References

- [Pokémon Showdown party sheet](https://play.pokemonshowdown.com/sprites/pokemonicons-sheet.png) and [icon indices](https://github.com/smogon/pokemon-showdown-client/blob/master/play.pokemonshowdown.com/src/battle-dex-data.ts) for the party images. Pokémon artwork belongs to its respective owners.
- [PokéAPI moves](https://github.com/PokeAPI/pokeapi/blob/master/data/v2/csv/moves.csv), [PKHeX PK6 layout](https://github.com/kwsch/PKHeX/blob/master/PKHeX.Core/PKM/PK6.cs) and [PKLab battle moves](https://github.com/mrdbmyla/PKLab/blob/HEAD/app/azahar_moves.py) for move types, PP, egg and battle fields.

- [Azahar 2127.1.1 RPC source](https://github.com/azahar-emu/azahar/tree/2127.1.1/src/core/rpc) for packet headers, UDP port, process enumeration, target selection and memory reads.
- [PKLab azahar_reader.py](https://github.com/mrdbmyla/PKLab/blob/HEAD/app/azahar_reader.py) for title IDs, active species, party offsets, battle windows, holder pointers and PK6/7 record format.
- [pokebot-3ds battle state](https://github.com/romanrdecaro-arch/pokebot-3ds/blob/HEAD/pokebot/xy_battle.py) and [module traversal](https://github.com/romanrdecaro-arch/pokebot-3ds/blob/HEAD/pokebot/xy_starter_screen.py) for the X/Y battle check.
- [PokéAPI data](https://github.com/PokeAPI/pokeapi/tree/master/data/v2/csv) for species, forms, types and type efficacy. Offline tables cover species 1–807 and alternate records 10001–10157.





