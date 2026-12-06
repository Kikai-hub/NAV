# NAV --- Game Design Document v0.1

> **Update 2026-11-30 (developer's design):** two systems added to the full-game plan -
> **Seasons** (§5, "Seasons"; bosses depend on them, §21) and **Settlements with NPC workers**
> (§19, replaces "NPCs are not part of the initial version"). **Seasons are part of the Steam
> demo; settlements are not** (see `STEAM_DEMO_PLAN.md`). All numbers in these two sections are a
> starting balance, not final.

## 1. Project Overview

**Project name:** NAV\
**Genre:** 3D survival\
**Platform:** PC\
**Camera:** Third-person, free camera, inspired by Valheim\
**Visual style:** Stylized low-poly, fairy-tale Ancient Rus\
**Players:** 1--4 player cooperative multiplayer\
**Initial development target:** Single-player MVP, followed by
cooperative multiplayer\
**World:** Large procedural world generated from a seed

### High concept

NAV is an open-world survival game inspired structurally by Valheim,
with a distinct Ancient Rus fantasy identity.

The player controls a bogatyr summoned by Perun to cleanse the lands of
evil creatures. The player explores a large procedurally generated
world, gathers resources, builds a settlement, develops workbenches,
crafts equipment, improves character skills, discovers new biomes and
eventually confronts powerful bosses.

The intended tone is **fairy-tale Rus**, not grimdark horror.

### Core gameplay loop

`Explore → Gather → Craft → Build → Improve → Explore a new biome → Prepare for a boss → Defeat boss → Unlock the next progression tier`

The game should remain open-ended rather than becoming a linear
corridor.

------------------------------------------------------------------------

## 2. Design Pillars

1.  **Exploration has purpose.** New areas should contain meaningful
    resources, creatures, discoveries, and progression opportunities.
2.  **Progression is systemic.** Workbenches, resources, equipment,
    food, skills, and biomes should reinforce one another.
3.  **The world feels alive.** Day/night, weather, animals, creatures,
    water, forests, and environmental audio contribute to atmosphere.
4.  **Construction matters.** The player's settlement is a functional
    home and progression hub.
5.  **Ancient Rus is the identity.** Mythological inspiration must
    influence creatures, materials, architecture, names, atmosphere, and
    gameplay.
6.  **Simple combat, strong feedback.** Combat is based on attacks, hit
    detection, blocking/parrying, positioning, stamina, and readable
    enemy behavior.
7.  **Co-op is part of the long-term design, but not an MVP blocker.**
8.  **Architecture must support expansion.** New content should be added
    without rewriting core systems.

------------------------------------------------------------------------

## 3. Player Experience

The intended early experience:

1.  Spawn into the world.
2.  Learn movement, camera, stamina, interaction, gathering, and
    inventory.
3.  Gather wood and stone.
4.  Create basic tools.
5.  Establish the first shelter.
6.  Build the first workbench.
7.  Craft basic equipment and food.
8.  Explore the surrounding region.
9.  Encounter neutral and hostile wildlife/creatures.
10. Discover the first progression objective.

The player should quickly understand: - what can be gathered; - what can
be crafted; - what can be built; - where the player is safe; - what the
next meaningful objective is.

------------------------------------------------------------------------

## 4. World

### World generation

The world is procedurally generated when a new world is created.

A world has: - world name; - seed; - deterministic generation
parameters; - generated terrain; - biome distribution; - resource
placement; - creature spawning rules; - points of interest.

The same seed must produce the same world when generation settings are
identical.

### Geography

The world contains: - large land masses; - islands; - oceans and smaller
bodies of water; - coastlines; - forests; - plains; - groves; - other
future biome types.

The final world should be large enough to support long-term exploration,
while remaining technically manageable for an indie PC game.

### Biomes

Confirmed initial/basic biomes: - Ocean - Plains - Dense Forest - Birch
Grove - Ordinary Forest

More biomes will be added during production.

Each biome should eventually define: - terrain characteristics; -
vegetation; - resources; - ambient audio; - weather presentation; -
wildlife; - hostile creatures; - progression tier; - points of
interest; - boss relationship.

------------------------------------------------------------------------

## 5. Time and Weather

### Day/night

The game has a complete day/night cycle.

The system should support: - time progression; - lighting changes; - sky
changes; - creature behavior changes; - ambient sound changes; -
gameplay changes based on time.

### Weather

Initial weather types: - Clear - Rain - Heavy rain - Thunderstorm

Weather should be data-driven and extensible.

Future weather types may be added without rewriting the weather
architecture.

### Seasons (design approved 2026-11-30; **in the Steam demo**)

The year has four seasons that follow each other in order:
`Spring → Summer → Autumn → Winter → Spring ...`

-   **Length:** one season lasts **8--10 in-game days** (default 9, set in one data asset). At the
    current 24 real minutes per day that is ~3.2--4 real hours per season and ~13--16 hours per
    year. The season is **derived from the world clock** (`WorldClock.Day` + `Hour`), like the moon
    phase, so saves already carry it; a new world starts at a configurable day of the year.
-   **Smooth, never a switch.** The world is driven by a continuous "year progress" value; the
    change between seasons is a blend over several days, not a cut at midnight:
    -   **trees are our own models** (the pack trees are being replaced; production plan `TREE_PRODUCTION_PLAN.md`); species react differently: deciduous trees go through the full cycle, larch loses its needles, spruce/cedar stay green and carry snow;
    -   foliage: tree crowns and grass change colour (green → gold/red → bare), leaves fall in
        autumn (falling leaf particles, thinning crowns), buds and fresh leaves return in spring;
        bare trees in winter;
    -   precipitation: rain grows in spring and autumn, snow replaces rain in winter and gradually
        covers ground, roofs and trees; melts in spring;
    -   light and sky: sun colour, haze/mist, cloud look and ambient light follow the season
        (optional later: day length changes with the season);
    -   weather: each season has its own weight table for the existing weather state machine; **a
        Snow weather type is added** (no snowy weather exists yet);
    -   ambience: season-specific sounds (birds in spring/summer, wind and rain in autumn, silence
        in winter).
-   **Data-driven:** a `SeasonDefinition` per season (foliage/snow/light parameters, weather
    weights, ambience) and one settings asset (days per season, start day). Weather, foliage, sky
    and bosses read the season; none of them own it.
-   **Seasons shape gameplay, not only looks.** The strongest link is **bosses** (§21): each boss
    has an active window by folklore, so *when* you hunt matters. Further hooks, **not in the
    demo** and not final: wild berries and crops that only ripen in warm seasons (§10, §16), food
    and animal behaviour, cold in winter (clothing/fire), different resource accessibility.
-   Seasons are deterministic from the world clock, so multiplayer needs no extra sync beyond the
    clock that is already synchronized.

------------------------------------------------------------------------

## 6. Player Character

The player creates a character from the main menu.

Character customization should support: - body/sex selection; - skin
color; - body shape; - height; - voice; - hair style; - hair color; -
beard; - beard color.

The system must be designed so additional customization options can be
added later.

### Base attributes

The exact numbers are not finalized. The design is inspired by Valheim's
general philosophy.

Candidate attributes: - Health - Stamina - Movement speed - Jump
height - Unarmed damage - Carry weight - Other future combat/defensive
values

Do not hard-code balancing values into gameplay scripts. Use centralized
data/configuration.

------------------------------------------------------------------------

## 7. Skills

The game uses skill progression inspired by Valheim.

Using an activity repeatedly improves the related skill.

Potential skills: - Swords - Axes - Clubs - Spears - Bows - Blocking -
Running - Jumping - Mining - Woodcutting - Farming - Other future skills

The exact list and formulas are not final.

Skills should be implemented as modular data-driven systems.

### 7.1 Levels and growth (design agreed with the team, 2026-12-06)

-   Same model as Valheim: **a skill grows only by use** (jump often -> Jumping grows; chop trees -> Woodcutting
    grows). Every skill has levels **0--100** (Valheim's maximum, not more).
-   Each level of a skill gives its own **base bonus** (e.g. Swords: more damage; Running: less stamina use,
    faster run; Mining/Woodcutting: faster/stronger gathering).
-   The XP curve per level is data (`SkillDefinition`), tuned in play. **Decided 2026-12-06:** Valheim-like base
    (`0.5 x (L+1)^1.5 + 0.5`, ~20 300 XP in total to level 100) with an **MMO-style "saw" inside each perk segment**: the 3 levels after a
    perk are cheap (x0.55), the middle is smooth, the last 4 levels before the next perk are a plateau (x1.7) - anticipation of the "gift".
    XP sources: about 1 XP per hit/chop/mined hit, bonuses for kills and felled trees, slower rates for movement skills; anti-farm (25 XP cap per creature, soft cap per minute) - `SKILLS_AND_PERKS_v0.1.md` §7.1. Death penalty never drops a skill below its last perk level. Details: `SKILLS_AND_PERKS_v0.1.md` §7.

### 7.2 Perks - the "talent tree" layer (new, on top of Valheim's model)

On top of the base bonus every skill grants **perks** at fixed levels. At each threshold the player is offered
**a choice of one of two perks** (as the talent tree in Dota 2). The choice is permanent unless a respec is added
(open question).

-   **7 perk stages per skill, at skill levels 15, 30, 45, 60, 75, 90, 100.** The last one is the reward for a fully
    levelled skill.
-   Example (Woodcutting, first stage): "stronger attacks with heavy weapons (two-handers and axes)" **or**
    "more slashing damage".
-   A perk may affect something other than its own skill (a cross-bonus: woodcutting -> axe damage). That is allowed
    and intended.
-   Perks are **data** (`SkillPerk` ScriptableObjects inside `SkillDefinition`), not code per perk. A perk is a stat
    modifier (flat or percent) with a scope: a stat id, optionally restricted to a weapon tag (two-handed, axe, ...)
    or a damage type (slashing, ...). The combat system must therefore calculate damage through one modifier
    pipeline (base + flat + percent) fed by skills, equipment, food and set bonuses alike.
-   Volume warning: ~11 skills x 7 stages x 2 perks = **~154 perks**. Authoring must stay data-only; each perk needs
    a name, a description and an icon (localisation RU + EN).

### 7.3 Decisions (2026-12-06)

1.  **Perk choice is permanent in the demo** (no respec). **Later (full game) a reset/respec function will be added** -
    planned, not designed yet (who/what resets it - NPC, resource, item - is open). Store the chosen perks so a reset
    can be added without changing the save format.
2.  **Death penalty stays** (as in Valheim: skills drop a little on death). Open sub-question: are chosen perks lost
    if a skill falls below a threshold? Default until decided: a perk, once chosen, is kept.
3.  **Cross-bonuses are implemented** (a perk may affect another skill's area, see 7.2).
4.  **Steam demo: skills only up to level 20.** That means the base bonus per level up to 20 and **only the first perk
    stage (level 15)** - one two-option choice per skill. **Full game: the whole system** (levels 0-100, all 7
    stages). The level cap is a data value (`SkillDefinition`/demo config), not hard-coded.

### 7.4 Skill list and perks (2026-12-06)

-   **Skill list = Valheim's skills that have a mechanic in NAV; all of them ship in the demo** (decision 2026-12-06):
    Swords, Knives, Clubs, Spears, Axes, Bows, Unarmed, Blocking, Woodcutting, Pickaxes (Mining), Run, Jump, Sneak, Swim
    (14). Not taken (no mechanic): Crossbows, magic, Ride, Fishing, Exploration. Farming is added when farming exists.
-   **A first draft of all perks (14 x 7 x 2 = 196) is in `SKILLS_AND_PERKS_v0.1.md`.** The perks still have to be
    finalised: all values/names are provisional, tuned in play; descriptions, icons, RU + EN are to be written.
-   **Combat code check (2026-12-06):** `WeaponClass` and `WeaponAttackStyle` exist, but **there are no damage types and no
    weapon tags**, and no modifier pipeline (details and the plan in `SKILLS_AND_PERKS_v0.1.md` §3).

### 7.4a Jumping costs stamina (decided 2026-12-06)

Jumping currently costs nothing. For the Jump skill (and the `jump stamina` perks) to mean something, **a jump gets a small stamina cost** (Valheim-like, 5-8, a data value in the
stamina stats; no jump without the stamina). Implementation: `MODIFIER_PIPELINE_PLAN_v0.1.md` step P4.

### 7.5 Skills window

Not a separate window: the **inventory window gets two tabs - "Inventory" and "Skills"** (developer's idea, 2026-12-06). The Skills tab
shows the list of skills (level, XP bar, a mark for an unspent perk choice) and, on click, one skill with its 7-stage perk ladder
(two perk cards per stage: locked / available / chosen). Full layout, keys and states: `SKILLS_AND_PERKS_v0.1.md` §6.

### 7.6 Still open

1.  Interaction with settlement residents' "trade skill level" (GDD §19) - separate system or the same one.
2.  Respec design for the full game.
3.  Which perks marked with a dagger in `SKILLS_AND_PERKS_v0.1.md` (mechanics that do not exist yet) are built; none is
    needed for the demo's first stage.
4.  A Seafaring skill for the boat; Farming when the mechanic appears.

------------------------------------------------------------------------

## 8. Inventory

The player has an inventory system.

Requirements: - item stacking; - item quantities; - item weights; - item
categories; - equipment slots; - drag/drop UI; - item splitting; - item
transfer; - storage containers; - death inventory recovery.

Inventory data must be serializable for save/load.

------------------------------------------------------------------------

## 9. Death

When the player dies: 1. The character dies. 2. A gravestone is created
at the death location. 3. The player's carried inventory is stored
inside the gravestone. 4. The player respawns. 5. The player can return
to the gravestone and recover the inventory.

The exact respawn rules and any future death penalties are not
finalized. Known rule: the player respawns at their bed once they have
slept in it (see "Sleep and beds").


### Sleep and beds (design approved 2026-11-30; **in the Steam demo**)

The player can **skip the night** by lying down on a **Bed** (a building piece **available from tier 1**, craftable at the very first workbench, needs a roof).
Sleeping fast-forwards the world clock to the morning; conditions (night only, no enemies nearby,
not in combat) and the exact effect on food/health are to be finalised. The season is derived from the
clock, so sleeping also moves the calendar - a winter (or any long wait, e.g. for a dormant boss) passes
faster, though it cannot be skipped outright. In multiplayer all players should be in bed (later).

**Respawn at the bed (2026-11-30):** the player **always** respawns at their own bed, but **only after having slept in it at least once** (the first sleep binds the bed; afterwards the last bed slept in). Before that, respawn works as it does now. The binding is saved with the world and character. If the bed is destroyed the respawn falls back to the default with a message (to confirm).
------------------------------------------------------------------------

## 10. Gathering and Resources

Confirmed resource categories: - wood; - stone; - ores/minerals; -
food; - berries; - seeds; - crops; - future progression materials.

Natural resource nodes are **not infinitely regenerated**.

The world should therefore feel persistent.

Renewable systems such as: - planted trees; - farming; - crops; - animal
populations; may be used where appropriate.

Resource placement must be tied to procedural world generation.

------------------------------------------------------------------------

## 11. Crafting

Crafting is a major progression system.

The game should support: - crafting from inventory; - crafting at
workbenches; - workbench upgrades; - recipes; - recipe unlocks; -
material requirements; - future progression tiers.

Recipes should be data-driven.

Use ScriptableObjects or equivalent data assets for: - item
definitions; - recipes; - workbench definitions; - recipe unlock
conditions.

------------------------------------------------------------------------

## 12. Workbench Progression

The workbench is a major progression hub.

The intended progression pattern is:

`New biome/resource → new material → new workbench capability → new recipes → stronger equipment → access to harder content`

Exact tiers are intentionally **not finalized yet**.

Bosses will later be integrated into this progression.

------------------------------------------------------------------------

## 13. Building

Building is inspired by Valheim.

The system should support modular construction pieces such as: -
floors; - walls; - roofs; - doors; - windows; - beams; - stairs; -
structural pieces; - crafting stations; - furniture; - utility objects.

Building should use a snapping/grid-like modular placement system.

The player should be able to construct a functional settlement/base.

Future structural integrity mechanics may be added.

The **Chief's Seat** (§19) is a special building piece: placing it inside a house turns that
house into the chief's house and founds the settlement.

------------------------------------------------------------------------

## 14. Combat

Combat is intentionally simple and readable.

Initial philosophy: - attack; - hit/miss; - hitbox/hurtbox detection; -
damage; - stamina; - blocking; - parrying; - positioning.

Weapon categories: - swords; - axes; - clubs; - spears; - bows; -
shields; - future additional weapons.

Combat should avoid unnecessary complexity during the MVP.

------------------------------------------------------------------------

## 15. Armor

Armor is equipment-based.

Potential slots: - head; - chest; - legs; - hands; - feet; -
cloak/accessory where appropriate.

Armor sets can provide set bonuses.

Example design direction: `2/5 pieces → minor bonus`
`5/5 pieces → full set bonus`

Exact bonuses are not finalized.

------------------------------------------------------------------------

## 16. Food

Food is inspired by Valheim.

Food should temporarily affect player attributes.

Potential effects: - maximum health; - maximum stamina; - health
regeneration; - stamina regeneration; - temporary special effects.

Food can be created from: - meat; - berries; - crops; -
seeds/harvests; - other future ingredients.

The exact food formulas are not finalized.

------------------------------------------------------------------------

## 17. Creatures and AI

The world contains: - neutral wildlife; - aggressive wildlife; - hostile
supernatural creatures; - mini-bosses; - bosses.

Neutral creatures may flee when threatened.

Aggressive creatures may attack when appropriate.

Hostile creatures should support a basic AI loop:

`Idle/Patrol → Detect Player → Chase → Attack → Search/Return`

The AI architecture must be modular so different creatures can have
different behaviors.

------------------------------------------------------------------------

## 18. Boats

Initial transportation scope: - rafts; - small boats.

Large ships are not part of the initial scope.

Boat systems should eventually support: - water movement; - player
boarding/exiting; - basic steering; - persistence/save; - multiplayer
synchronization.

------------------------------------------------------------------------

## 19. NPCs and Settlements (design approved 2026-11-30; **full game, not in the demo**)

*Inspiration: the MineColonies mod for Minecraft. Previously NPCs were "not part of the initial
version" - that still holds for the MVP and the Steam demo; the system is planned for the full game
after the core loop and the first bosses are proven.*

### Idea

The player does not only build a house - they become a **chief** and grow a settlement. Craftsmen
and other NPCs found in the world join it, build their own homes from the player's resources and
work their trade for the settlement. Each defeated boss makes the settlement bigger and its people
stronger and more skilled. This is the long-term answer to design pillar 4 ("The player's
settlement is a functional home and progression hub").

### Founding the settlement

1.  The player builds a house as usual.
2.  Inside it they place the **Chief's Seat** (working name; a special chair / altar / big chief's
    armchair - a building piece with its own recipe, final look TBD).
3.  From that moment the house is the **chief's house** and the player is the chief. The house
    becomes the **centre of the settlement**, and a **fence** appears around it at the settlement
    radius (a visible border that also defines the settlement area).
4.  Rules to settle during implementation: the seat needs a closed, roofed room; one settlement
    per world (in co-op - one shared); what happens if the seat or the house is destroyed (the
    settlement is only "dormant", workers are not lost).

### NPCs found in the world

-   NPCs of different trades are **placed in the world** (huts, camps, points of interest;
    tier-appropriate biomes). The player has to **find** them; an NPC may need a small
    introduction (talk, a gift, a short encounter) - not final.
-   **First four trades (developer, 2026-11-30):**
    -   **Hunter** - hunts game around the settlement, brings meat and hides to the storage;
    -   **Lumberjack** - fells **real world trees** and then **plants new ones** (see "Tree growth" below);
    -   **Cook** - a Russian "baba" who cooks **from what the hunter brings** (meat from the storage -> food);
    -   **Mason** (stonecutter and **gatherer**) - goes around the world and finds different things (stone, flint and other finds).
    Further trades (miner, builder, smith, tanner, farmer, guard, healer ...) are only candidates, not final.
    Each trade has its own job logic and place in the settlement; trades link up (hunter -> cook).
-   The player **invites** an NPC to the settlement. The NPC walks there.

### Life in the settlement

-   **Housing:** the NPC **builds their own house** inside the settlement. The materials come from
    the **player's resources** (a settlement storage the player stocks - how it is designated is
    open): until the NPC produces something of their own, they live off the player's stock. If
    something is missing, the construction waits and the NPC says what is needed.
-   **Work:** when the house stands, the NPC starts doing their job. Example: a **lumberjack**
    goes to the nearest forest, fells trees and brings wood to the storage. Other trades follow the
    same pattern: **go to a work site → gather/make → deliver to the settlement storage**
    (crafting trades take materials from the storage and put products back).
-   NPCs are real creatures in the world: they walk on the NavMesh, have health, can be hurt, and
    when they die they die into a **physics ragdoll** like every other body (`CLAUDE.md`, Death
    Rule). Day/night and weather (and seasons) may change their schedule - not final.

### Tree growth (needed by the lumberjack; design 2026-11-30)

The lumberjack uses **real trees** and replants. For that the game gets a **tree growth system**:
sapling -> young tree -> mature tree (the felling chain as today), growth counted in in-game days from the
planting day (nothing ticks per tree), paused in winter. **Saplings** are an item (they drop from felled trees
and the player can plant them too); planted trees are saved as dynamic world objects, the procedural placement
of the world is untouched. Details and production stages: `TREE_PRODUCTION_PLAN.md`.

### Growth - tied to bosses

The settlement has a **level that grows when a boss is defeated** (the first boss, the Leshy,
raises it to level 1, and so on):

-   **Radius is variable:** the settlement radius (centre = chief's house) is a data table by
    level; the fence moves out with it. Larger radius = more room for houses and work sites, and
    the area NPCs work in.
-   **Residents get stronger and more skilled:** per level, NPC stats (health, damage for guards,
    carrying capacity, work speed, quality/amount of output, trade skill level) increase. The
    values live in data (ScriptableObjects), not in scripts.
-   Starting balance (numbers to be tuned in play, not final): level 0 - radius ~25 m; each boss
    adds a step, the last boss gives several times the starting radius.

### Open questions (decide before implementation)

-   ~~Do NPC lumberjacks consume real world nodes?~~ **Decided 2026-11-30:** yes, real trees, and afterwards they plant new ones (renewable only through planting, in line with §10). Do the hunter and the mason take real animals and nodes the same way (likely yes)?
-   Do raids / threats against the settlement exist? Not requested - do not add unasked.
-   Multiplayer: NPC state must be host-authoritative and saved with the world.
-   Maximum number of residents and houses per level.

### Architecture notes

-   Data: `SettlementDefinition` (levels: radius, fence, resident limits), `NpcTradeDefinition`
    (job logic parameters, recipes, work-site type), per-level NPC stat tables - all
    ScriptableObjects. Runtime: `Settlement` (centre, level, residents, storage), `SettlementNpc`
    (state machine: Wandering/Found → Invited → BuildingHome → Working → Idle).
-   Reuse what exists: NavMesh and creature AI base, building pieces, chests/containers, the boss
    defeat event, save system, `NetworkSession` host authority.
-   Save: settlement centre, level, residents (trade, level, home, state), storage. Versioned like
    everything else (§23).

------------------------------------------------------------------------

## 20. Quests and Story

There is no traditional quest-heavy story in the initial version.

The high-level premise is:

A bogatyr is summoned by Perun to cleanse the lands of evil.

The game should prioritize: - exploration; - survival; - progression; -
building; - discovery; - boss progression.

More narrative systems may be added later.

------------------------------------------------------------------------

## 21. Bosses --- NOT FINALIZED

**IMPORTANT FOR ALL DEVELOPMENT: Bosses are intentionally NOT DEFINED
yet.**

The full game is expected to contain approximately **7--10 bosses**.

Bosses will be designed later.

The architecture must therefore provide extension points for: - boss
entities; - boss arenas/locations; - boss summoning; - boss
health/state; - boss AI; - boss rewards; - progression unlocks; -
boss-specific loot; - boss-specific events.

Do NOT invent final bosses, boss names, boss mechanics, or boss rewards
unless explicitly requested.

For now, use: - placeholder boss; - mock boss data; - generic boss
interfaces; - test enemies.

The future boss system must be capable of supporting both: 1.
recognizable figures inspired by Slavic mythology; 2. original creatures
created specifically for NAV.

The intended summoning model is:

`Find/activate altar → collect required ritual items → perform summoning → boss encounter`

This is a future system and does not need to be fully implemented in the
first MVP.

### Bosses and seasons (design approved 2026-11-30; **in the Steam demo for the Leshy**)

Every boss has a **seasonal behaviour defined by folklore and by the creature's nature** - an
active window and, if needed, a dormant (or otherwise changed) state. It is a data field on the
boss definition, so each future boss gets its own schedule when it is designed. This does not
define any new boss: boss identities stay open (see the warning above).

-   **The Leshy (boss 1, already built):** by old Rus tales he **goes into hibernation in the
    middle of autumn and sleeps until spring**. While he sleeps he **cannot be found or
    provoked** - not by felling trees, not by chance. He is active from spring to mid-autumn.
-   Rules (starting design, to be confirmed in the demo implementation):
    -   when the dormant window starts, a boss that is present and not in combat withdraws (an
        omen a day or so earlier warns the player); a boss already in a fight is not interrupted;
    -   while dormant the boss does not spawn and the "wrath"/summoning counters do not build up;
    -   the player is told in the UI/hints that the boss sleeps and when he wakes - never a
        silent "nothing happens".
-   This makes **timing part of boss hunting**: a boss that sleeps through winter forces the
    player to prepare and to plan around the calendar. Progression gates that need a boss (the
    Leshy's heartwood is in the first pickaxe recipe) must therefore be balanced with the
    year in mind.
-   **Settlement reward:** every defeated boss raises the settlement level (§19).

### The Leshy's two forms (subscriber's idea, accepted by the developer 2026-12-04; **in the demo**)

-   **Peaceful = small.** A Leshy met by chance while the forest is not angry is a small, harmless old
    forest spirit (~1.5 m, a bit smaller than the player; `LeshyForm` Small Scale 0.22 of the ~7 m
    form). He wanders his forest, walks slower, steps lightly and creaks quietly.
-   **Provoked = grows.** Hit him, or fell a tree before his eyes, and he roars and grows into the
    huge angry form during the roar (~1 s, the ground bursts round his feet, a thud and a shake), then
    fights as the boss.
-   **Sent by the angry forest = big from the start** (the wrath event never makes him small).
-   Same health and blows in both forms (the small one never fights - provoking him makes him big).

------------------------------------------------------------------------

## 22. Multiplayer

Long-term target: - 1--4 player cooperative multiplayer.

Development strategy: 1. Build and validate core gameplay in
single-player. 2. Keep important gameplay systems deterministic and
network-friendly. 3. Introduce multiplayer after the core single-player
MVP is stable. 4. Synchronize world state, players, inventory, combat,
creatures, construction, containers, boats, and progression.

Do not allow multiplayer requirements to unnecessarily complicate the
first prototype.

------------------------------------------------------------------------

## 23. Save System

The game must support persistent saves.

Save data will eventually include: - world seed; - world generation
settings; - player data; - character customization; - inventory; -
equipment; - skills; - player position; - buildings; - containers; -
resources/state changes; - world progression; - defeated bosses; -
settlement (centre, level, residents, storage); - future multiplayer
state.

The season is not saved separately: it is derived from the saved world
clock (Day + Hour) and the season settings.

The save system must be versioned so save formats can evolve.

------------------------------------------------------------------------

## 24. MVP Scope

The first playable prototype should be intentionally small.

### MVP target

-   One procedural test world
-   One or a few basic biomes
-   Third-person character
-   Camera
-   Movement
-   Jumping
-   Stamina
-   Interaction
-   Gathering wood
-   Gathering stone
-   Basic inventory
-   Basic item system
-   Basic crafting
-   First workbench
-   Basic building
-   Basic food
-   Basic equipment
-   One neutral animal
-   One hostile creature
-   Basic combat
-   Basic health/damage
-   Day/night
-   Basic weather
-   Save/load
-   Placeholder death/gravestone system

### Explicitly NOT required for MVP

-   Final bosses
-   Final boss progression
-   NPCs and settlements (§19)
-   Seasons (§5; they are planned for the Steam demo, not for the MVP)
-   Full multiplayer
-   Large final world
-   Complete biome roster
-   Final art
-   Final audio
-   Complete narrative
-   Final balance
-   Large boat system
-   Advanced quests

------------------------------------------------------------------------

## 25. Technical Philosophy

NAV should be built as a modular Unity project.

Prefer: - C#; - component-based architecture; - ScriptableObjects for
editable game data; - interfaces where useful; - events for
decoupling; - dependency injection only where it provides real value; -
small focused classes; - clear ownership of state; - centralized
configuration; - serialization-safe data structures.

Avoid: - giant manager classes; - duplicated systems; - hard-coded item
IDs scattered through code; - gameplay values hidden inside unrelated
scripts; - unnecessary singletons; - tight coupling between UI and
gameplay; - rewriting working systems without a concrete reason.

------------------------------------------------------------------------

## 26. Unresolved Design Areas

These are intentionally open: - exact Unity version; - render
pipeline; - networking solution; - exact asset stack; - final biome
list; - final resource list; - exact technology tiers; - exact boss
roster; - exact boss mechanics; - each boss's seasonal schedule (except
the Leshy); - settlement numbers (radius per level, NPC trades and
stats); - final enemy roster; - exact recipes; - exact stats/balance; - final UI; - final art assets; - final
audio/music; - final story content.

These decisions should be made progressively rather than guessed.

------------------------------------------------------------------------

# End of GDD v0.1
