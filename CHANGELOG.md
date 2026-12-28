# Changelog

## [2.9.3](https://github.com/seitenshiv2/PokemonHelper/releases/tag/v2.9.3)

- Dusk Ball now participates in recommendations at night or in recognized Gen 6 cave scenes. Night and cave bonuses apply once. Moon and Ultra Moon use their usual 12-hour shift.
- Click the Dusk setting under Catch to override detection for the encounter. The hourly clock can be uncertain near transitions. Gen 7 caves and unrecognized scenery require manual confirmation when night is unconfirmed. Special locations such as Mirage Caves can require correction.

- Added a per-encounter ball counter below the recommended ball. Gen 6 tracks inventory changes automatically. Click the count to add one or right-click to subtract one. Compact mode hides it.

- Slimmed the scrollbar across all tabs. The rounded thumb brightens on hover and while dragging.

- Wild catch odds now show the target, recommended ball and chance per throw. The highlighted pick follows HP, status and verified turn changes. Trainer battles hide the button.

- In Gen 6 doubles, the Battle tab follows the Pokémon choosing a move when the command menu can be verified. Backing out follows the previous teammate. Manual previews last until the command changes.

### Code cleanup and testing

- Centralized ball ranking and added checks for clock changes, caves, recommendations, throw tracking, command selection and narrow scrollbar layouts.

## [2.9.2](https://github.com/seitenshiv2/PokemonHelper/releases/tag/v2.9.2)

### Bug fixes

- Fairy Aura and Dark Aura now affect matching moves from either side, including active partners. Duplicate auras count once. Aura Break reverses the boost.
- Damage tooltips show matching held-item boosts such as Pixie Plate, Mind Plate and Black Glasses. The calculator combines power modifiers before rounding.
- After a knockout, the widget keeps your active Pokémon visible, clears stale matchups and waits for the next confirmed opponent. The log stays in the same battle.

### Features

- Added a manual update button beside GIF with a confirmation prompt, checksum verification and backup. Removed the startup check.
- Gen 6 battle logs group events by verified field counter changes. Mid-battle numbering can be estimated. Gen 7 logs keep the events without numbering.
- Inspect follows the opposing Pokémon. Right-click a party sprite in automatic mode to inspect a teammate.

### Code cleanup

- Separated lineup selection from species detection. Added regression tests for knockouts, doubles, duplicate species, delayed switches, turn tracking, both inspection targets, aura effects and matching held items.

## [2.9.1](https://github.com/seitenshiv2/PokemonHelper/releases/tag/v2.9.1)

- Redesigned Log with chronological battle messages, color-coded sides, action headers and percentage HP changes. Scroll up to pause following new entries. Toggle PP for current move counts.
- Actions group changes observed together. Asterisks mark moves inferred from PP drops. The game does not supply exact turn boundaries to this reader.
- Code cleanup separated event collection from formatting. Tests cover both teams and duplicate reads.

## 2.9.0 · Included in 2.9.1

- Speed comparison, move priority, predicted HP on hover and critical hit estimates.
- Switch recommendations with entry and end-turn estimates. Log shows sampled changes and PP-based move inferences.
- Party inspector, evolution and level-up guide, wild capture estimates and compact mode.
- Field settings for terrain, Trick Room, Tailwind, confusion, Stealth Rock and Spikes. Recognized X/Y layouts read Tailwind, Stealth Rock and Spikes presence. Set additional layers manually.
- Startup checks the public GitHub release version. Downloads remain manual.

### Code cleanup

- Shared move previews, speed calculations and battle guide data between views. Added tests for PP inference, switch hazards, priority and HP overlays.

## [2.8.0](https://github.com/seitenshiv2/PokemonHelper/releases/tag/v2.8.0) · 2026-12-28

### Battle widget

- Compare move damage and KO odds against both opponents in doubles without switching targets.
- Follow verified party menu order and show status badges.
- Apply paralysis to Speed and burn to physical damage, including supported ability and move exceptions.
- Display remaining weather and screen turns when available. Keep known counts visible when manual settings match live conditions.

### Code cleanup

- [165ab33](https://github.com/seitenshiv2/PokemonHelper/commit/165ab33e3c695914bfd058f7947284dcd3b2be40) split the battle card into reusable portrait, move table and stat components. Party badges and damage calculations now share one status model. Removed an unused party panel.
- [2a80b9d](https://github.com/seitenshiv2/PokemonHelper/commit/2a80b9dc9dac651d304b9bbb5eaeb6b4bfb90e4d) shared battle data checks between weather and team tracking, centralized turn labels and added countdown and expiry tests.
