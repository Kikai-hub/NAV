<div align="center">

# NAV

**Open-world survival in a fairy-tale Ancient Rus**

Woods that hold a grudge. A winter the Leshy sleeps through. Your own log house, your own village, and the unclean that climb out of the ground at night.

![Unity](https://img.shields.io/badge/Unity-6000.5.2f1-black?logo=unity)
![C#](https://img.shields.io/badge/C%23-URP-5C2D91)
![Platform](https://img.shields.io/badge/Platform-Windows-0078D6)
![Version](https://img.shields.io/badge/Version-1.2.9.1-b5482a)
![Status](https://img.shields.io/badge/Status-in%20development-d9a441)

[Русский](README.md) · **English**

<img src="docs/readme/hero.webp" width="820" alt="The hero walks to a lake at dawn">

</div>

---

## About

You are a bogatyr summoned by Perun to rid the land of evil. Around you is a large world built from a seed. You start by picking up branches, raise a log house, learn to work copper, find people and gather them into a village, and then go after the master of the forest.

NAV is built much like Valheim, but its world, creatures, buildings and crafts come from Slavic folklore. The tone is a fairy tale: eerie at times, not a horror game.

**The loop:** explore → gather → build → craft → prepare → beat the boss → move on.

## What is in the game

### Fights you have to read

<img src="docs/readme/wolves.webp" width="720" alt="Fighting a wolf pack">

- A blow counts where the weapon really touches the enemy.
- Dodge roll, block and parry. A good parry leaves the enemy open.
- Beasts wind up before they strike. A pack circles you and attacks in turns.
- Wolves hear your steps and fear a campfire. Slashing, piercing and blunt damage work differently on each enemy.
- Now and then you meet a stronger beast: bigger, darker, with more loot.
- The dead fall as physics ragdolls.

### The Leshy, master of the forest

<img src="docs/readme/leshy.webp" width="720" alt="Fighting the Leshy">

Cut down too much of the forest and he comes. First the birds go quiet and the trunks begin to creak. From mid-autumn to spring he sleeps and can't be found.

### The night belongs to the unclean

<img src="docs/readme/upyr.webp" width="720" alt="Upyrs by a campfire at night">

Upyrs climb out of the ground, follow noise and don't fear fire. At dawn they go back under, and those caught in a fight crumble to dust. *The model is a stand-in.*

### Four seasons

<img src="docs/readme/seasons.webp" width="720" alt="One clearing through the seasons">

Leaves turn and fall, snow settles, herbs and berries die back. The game never tells you which season it is: you see it in the world. The weather changes too: clear days, rain, downpours, thunderstorms and snow.

### A house, then a village

<img src="docs/readme/house.webp" width="720" alt="A log house by a lake">

- Log walls, roofs, doors, a porch, furniture and workstations. Pieces hold each other up: knock out a support and the roof comes down.
- A home gives comfort and a rested bonus, and a roof keeps the rain off the wood.
- A herbalist, a woodcutter, a hunter and a carpenter live in the world. Help them and they move in with you and get to work.

### World and crafts

| | |
|---|---|
| **World** | A new map from every seed: plains, birch groves, ordinary and dense forest, islands, swamp, mountains, snowy peaks, black forest |
| **Progression** | From stone and leather to copper, bronze, iron, silver and black steel. Nine tiers are planned, each with its own land |
| **Skills** | 14 skills grow with use: swords, axes, bows, running, woodcutting, sneaking and more. At level 15 you choose a perk |
| **Cooking** | A cooking rack over the fire, berries and mushrooms. The meat of each beast gives its own bonus |
| **Exploration** | Ruins, shrines, fog of war on the map, old Rus boats for the sea |

<div align="center">
<img src="docs/readme/inventory.jpg" width="49%" alt="Inventory">
<img src="docs/readme/crafting.jpg" width="49%" alt="Crafting window">
<img src="docs/readme/winter.jpg" width="49%" alt="Winter forest">
<img src="docs/readme/night.jpg" width="49%" alt="A village by the water at night">
</div>

## Controls

Keys can be changed in the settings.

| Action | Key | Action | Key |
|---|---|---|---|
| Move | `W` `A` `S` `D` | Inventory | `I` |
| Sprint | `Shift` | Crafting | `K` |
| Jump | `Space` | Build (with the hammer) | `B` |
| Dodge roll | `Left Alt` | Rotate piece | `R` |
| Crouch | `Ctrl` | Skills | `J` |
| Attack | `LMB` | Quest journal | `L` |
| Block and parry | `RMB` | Village | `V` |
| Interact | `E` | Map | `M` |
| Hotbar | `1`–`6` | Camera zoom | `Mouse wheel` |

## Status

NAV is in active development. A single-player Steam demo is being prepared: the first two tiers, the first tier of the village and the fight with the Leshy.

- [x] World, weather, seasons, day and night
- [x] Combat, beasts, the Leshy, skills
- [x] Building, crafting up to copper, cooking
- [x] Village: four trades, quests, houses built by residents
- [x] Russian and English
- [ ] Balance and finishing the demo
- [ ] Steam page
- [ ] The werewolf volkolak, the upyr's own model, new bosses
- [ ] Co-op for 1–4 players (full game)

## Opening the project

You need [Unity 6000.5.2f1](https://unity.com/releases/editor/archive), [Git LFS](https://git-lfs.com) and Windows.

```bash
git lfs install
git clone https://github.com/Kikai-hub/NAV.git
```

1. Open the folder in Unity Hub. The first import takes a long time.
2. Open `Assets/Scenes/MainMenu.unity` and press Play.
3. To build the demo use **NAV > Demo > Build The Demo (release)**. The game appears in the `Builds` folder.

<details>
<summary><b>Where things are</b></summary>

| Folder | Contents |
|---|---|
| `Assets/NAV/Scripts/Core` | Saves, settings, translations, characters |
| `Assets/NAV/Scripts/Gameplay` | Combat, AI, building, crafting, skills, village |
| `Assets/NAV/Scripts/World` | World generation, biomes, seasons, weather |
| `Assets/NAV/Scripts/Presentation` | Animation, effects, sound, light |
| `Assets/NAV/Scripts/UI` | Windows and HUD on UI Toolkit |
| `Assets/NAV/Scripts/Editor` | The tools of the editor's **NAV** menu |
| `Assets/NAV/ScriptableObjects` | Game data: items, recipes, creatures, biomes |
| `ProjectTitle` | Documents: design, plans, change log |

Good places to start: the [design document](ProjectTitle/GDD_v0.1.md), the [roadmap](ProjectTitle/DEVELOPMENT_ROADMAP_v0.1.md) and the [project state](ProjectTitle/PROJECT_STATE.md).

</details>

**Built with** Unity 6, URP, C#, UI Toolkit, Input System and AI Navigation, with its own world generation, chunk streaming, GPU grass and far-tree impostors.

## Rights

The project uses paid and free asset packs by other authors. Their own licences apply, and those files may not be redistributed separately. Sound sources are listed in [SOUNDS_v0.1.md](ProjectTitle/SOUNDS_v0.1.md).

The project has no open licence: its code and content may not be used without the author's permission.

<div align="center">

**FakeStudios** · [YouTube](https://www.youtube.com/@FakeStudiosOfficialChannel)

</div>
