# NAV --- Development Roadmap v0.1

## Phase 0 --- Pre-production

Goal: establish the project before writing large amounts of gameplay
code.

-   [x] Lock Unity version
-   [x] Lock render pipeline
-   [x] Create Unity project
-   [x] Create repository/version control
-   [x] Create initial folder structure
-   [x] Add CLAUDE.md
-   [x] Add PROJECT_STATE.md
-   [x] Add architecture documentation
-   [x] Create bootstrap scene (MainMenu)
-   [x] Create test scene (SampleScene - sandbox; WorldGenTest is the real game scene)

------------------------------------------------------------------------

## Phase 1 --- Player Foundation

Goal: make the character feel good.

-   [x] Third-person movement
-   [x] Camera
-   [x] Rotation
-   [x] Sprint
-   [x] Stamina
-   [x] Jump
-   [x] Basic gravity
-   [x] Character stats
-   [x] Animation placeholders (locomotion only - attack/block/gather clips missing from the imported pack, see PROJECT_STATE.md)
-   [x] Interaction raycast/system

------------------------------------------------------------------------

## Phase 2 --- Items and Inventory

Goal: establish the data architecture used by almost every future
system.

-   [x] ItemDefinition
-   [x] Item IDs
-   [x] Item instances/runtime data
-   [x] Stack rules
-   [x] Inventory
-   [x] Inventory UI
-   [x] Item pickup
-   [x] Item dropping (drag out of the Inventory panel -> PlayerInventory.DropItem)
-   [x] Storage container (2026-10-21: wooden chest building piece, 10 slots - StorageContainer)
-   [x] Equipment slots (main hand only - weapon or tool; armor slots come with armor; 2026-10-15)

------------------------------------------------------------------------

## Phase 3 --- Gathering

-   [x] Resource nodes (ResourceNode + ResourceNodeDefinition; trees, stone, flint)
-   [x] Resource health/state (hits-to-deplete)
-   [x] Axe/tool interaction (trees need an Axe - 2026-10-15)
-   [x] Mining interaction (stone/flint nodes need a Pickaxe - 2026-10-15)
-   [x] Drops (depletion scatters item pickups)
-   [x] Pickup
-   [x] Resource persistence (gathered nodes are saved and stay gone after load - 2026-10-15; no regrowth)
-   [x] Basic gathering feedback (node shrinks per hit - rocks only since 2026-10-21; gathering by tool hits only, no E - 2026-10-21)
-   [x] Valheim-style tree felling (2026-10-21, spruce): tree doesn't shrink; felled ->
    stump stays + bare trunk topples away from the player -> chopped into 2 logs ->
    each log drops the wood. Built by menu NAV/World/Build Spruce Felling.
    Later: falling trunk damaging creatures/player, saving fallen trunks/logs,
    other tree types, Valheim-style downward chop animation for logs.

------------------------------------------------------------------------

## Phase 4 --- Crafting and Workbench

-   [x] RecipeDefinition
-   [x] Recipe UI
-   [x] Crafting requirements (ingredients + RequiredWorkbenchTier)
-   [x] Workbench
-   [ ] Workbench levels (WorkbenchDefinition has a Tier, but only Tier 1 exists - no upgrade path)
-   [x] Workbench placement (WoodWorkbenchPiece - built like any other piece, 2026-10-15)
-   [ ] Recipe unlock structure
-   [x] Basic tools (Stone Axe, Stone Pickaxe, Wood Hammer - no tool gating yet)
-   [x] Basic weapons (Stone Sword item + recipe; axe/pickaxe also have weapon stats; fists fallback)
-   [x] Basic armor (Stage C, 2026-10-24)

------------------------------------------------------------------------

## Phase 5 --- Building

-   [x] Building piece data
-   [x] Placement preview
-   [x] Snapping (basic: nearest-point position snap only, see PROJECT_STATE.md)
-   [x] Rotation
-   [x] Placement validation (basic: range-only, see PROJECT_STATE.md)
-   [x] Build
-   [x] Remove/demolish
-   [x] Save building state (placed pieces - part of Save Increment 1)
-   [x] Building requires the hammer (2026-10-18): hold the Wood Hammer, RMB enters/leaves build mode (B no longer does), LMB places with a hammer-strike animation
-   [x] Build menu + hammer demolish (2026-10-18): inventory key in build mode opens a Valheim-style piece grid with a Demolish tool; demolish drops the full cost on the ground as pickups (E no longer demolishes)
-   [x] Workbench build area + roof (2026-10-18): pieces need a placed workbench within 20 m (workbench/campfire go anywhere); crafting at a workbench needs a roof over it
-   [x] Show the workbench build radius while building - dashed circle on the ground (2026-10-18)
-   [x] Basic structural validation (2026-12-28, B2 first part, not playtested by the developer yet): a piece nothing holds up can't be placed, colours show the support
-   [x] Collapse of what nothing holds up (2026-12-28, B2 second part, not playtested by the developer yet); not inside the village, not old floating houses
-   [x] Rain wears down uncovered wood (B4), snap point chosen by hand with B (B5), the player's weapons break buildings (2026-12-28, not playtested yet)
-   [x] Comfort and rest (2026-12-28, B3, not playtested by the developer yet): furniture makes the rested bonus last longer
-   [x] Health and repair of building pieces (2026-12-28, B1, not playtested by the developer yet): the Leshy breaks them, the hammer repairs them for free near a workbench
-   [x] The carpenter (NPC) repairs the houses and other buildings of the village (2026-12-28, not playtested by the developer yet); what the player builds elsewhere he leaves alone
-   [x] Gable (фронтон) piece, real 45-degree roof slope with an eave on the wall logs, directional snapping (2026-10-24)
-   [x] (2026-12-29: Wood Porch) Wood steps / porch (крыльцо) at tier 1 (2026-10-24): on a slope the floor can stand 0.5-1.5 m above the ground at the door and the player (step offset 0.3 m) can't get in - the only stairs are the oak ones (joiner's bench). Needs a cheap wood piece snapping to a foundation edge, ~0.25 m per step

------------------------------------------------------------------------

## Phase 6 --- Survival Systems

-   [x] Health (max HP + food bonus, regen with post-damage delay, death - 2026-10-15)
-   [x] Stamina (max stamina + food bonus)
-   [x] Food (Cooked Meat via Campfire cooking spit; PlayerFood, up to 3 active)
-   [x] Food effects (max HP, max stamina, HP regen for a duration - FoodDefinition)
-   [x] Regeneration (health from food only by default; stamina regen unchanged)
-   [ ] Environmental effects
-   [x] **(Done 2026-11-30, uncommitted; placeholder bed model; checked in editor Play Mode, not in a build)** **Bed + sleep = skip the night (2026-11-30, IN THE STEAM DEMO; the bed is available from tier 1):** Bed building piece (roof required), lying down fast-forwards the clock to ~06:00 (night only, no enemies/combat), saved with the world; lets the player move through long waits such as a dormant boss's winter. **Respawn: the player always respawns at their bed, but only if they have slept in it at least once.** See `STEAM_DEMO_PLAN.md` stage 1b, GDD "Sleep and beds"
-   [x] Death (shared with Phase 7's own Death item - same PlayerHealth/PlayerDeath)
-   [x] Gravestone
-   [x] Respawn (respawn-in-place only; see PROJECT_STATE.md for the exact scope)

------------------------------------------------------------------------

## Phase 7 --- Combat

-   [x] Damage system
-   [x] Hit packet (2026-12-27, C1 of `C:\dev\ValheimKnowledge\05_NAV_PLAN.md`): `HitInfo` tells the target who hit it, with what kind of damage and from where; balance unchanged.
-   [x] Honest block and parry reward (2026-12-27, C2, not playtested by the developer yet): the guard covers the front 180 degrees of where the player looks, breaks without stamina, a parry makes the attacker reel and take more damage.
-   [x] Creature wind-up (2026-12-27, C3, not playtested by the developer yet): ordinary creatures gather themselves 0.55-0.75 s before a bite; stepping back, sprinting aside, blocking or parrying in that time works.
-   [x] Stagger builds up (2026-12-27, C4, not playtested by the developer yet): damage x the weapon's weight fills a bar that drains in 5 s; full = the creature reels, even out of a wind-up.
-   [x] Early attack press remembered (2026-12-27, C5, not playtested by the developer yet): a click up to 0.35 s before the weapon is ready comes out by itself
-   [x] Melee hits no longer depend on the frame rate (2026-12-27): swings are played in 1/120 s steps and the blade is tested at each; 9 of 9 hits for all ten weapon classes at 60, 30 and 20 fps
-   [x] Spear combo: a real second thrust (2026-12-29, `SpearThrustSetup`)
-   [ ] The spear's slam seldom hits closer than 1.9 m
-   [x] Beasts lose and remember their target (2026-12-28, A2, not playtested by the developer yet): they hunt by sight, run to the last known place, look around and give up
-   [x] Several attacks per beast as data (2026-12-28, A1, not playtested by the developer yet): More Attacks in `CreatureDefinition`; the wolf leaps from 3-6 m
-   [x] Packs take turns and circle between attacks (2026-12-28, A4, not playtested by the developer yet)
-   [x] Beasts hear the player and fear fire (2026-12-28, A3 and A6, not playtested by the developer yet)
-   [x] Own attacks for boar, bog lurker and snow leopard; wolves hunt deer (A5); beasts break into buildings (A7) (2026-12-28, not playtested yet)
-   [ ] The Leshy's blows moved to the same attack data; the leap shown on network copies
-   [x] Dodge roll on Left Alt with the developer's three clips (C6), resistances by damage type (C7) (2026-12-28, not playtested yet)
-   [ ] Gamepad button for the dodge roll
-   [x] Creature levels (W1) and even loot (W2) (2026-12-29, not playtested yet)
-   [x] Camera zoom with the mouse wheel, 1.8-7.5 m, not while building (2026-12-28, not playtested yet)
-   [x] Growls at the wind-up for wolf, bog lurker, snow leopard, boar, volkolak (2026-12-27, CC0 recordings, sources in SOUNDS_v0.1.md)
-   [ ] More animal sounds: the bite itself, a yelp when hurt, death
-   [x] Hit detection (2026-10-17: contact-based - the weapon/fist capsule is swept during the swing's hit window; trees/rocks take gather-hits on contact too)
-   [x] Melee attacks (2026-10-17: per-style attack animations - fists, one-handed L/R combo, two-handed chop, polearm thrust; weapon model in hand)
-   [x] Weapon definitions
-   [x] Blocking
-   [x] Parrying
-   [x] Stamina interaction
-   [ ] Damage feedback (console/HUD only - no VFX/audio/hit reaction; see PROJECT_STATE.md)
-   [x] Death (player: freeze + respawn-in-place + Gravestone, see Phase 6; CombatDummy: stops attacking/taking damage)
-   [x] Loot/drop (CombatDummy only - real creature loot is Phase 8)

------------------------------------------------------------------------

## Phase 7b --- Skills and perks (design agreed 2026-12-06, GDD §7; not started)

Valheim-style skills (levels 0--100, grow by use) plus a talent-tree layer: at levels 15/30/45/60/75/90/100 the
player chooses one of two perks. Decisions: GDD §7.3 (permanent choice in the demo, respec later in the full game; death penalty kept; cross-bonuses on; **demo: skills only up to level 20 = first perk stage only**). Skill list (14, all in the demo) and the perk draft: `SKILLS_AND_PERKS_v0.1.md`. Still open: GDD §7.5.

-   [ ] **Combat code check (done 2026-12-06):** `WeaponClass`, `WeaponAttackStyle`, `ToolType` exist; **no damage types, no
    weapon tags, no modifier pipeline** (`SKILLS_AND_PERKS_v0.1.md` §3)
-   [ ] **`DamageType` (Slash/Pierce/Blunt)** in `WeaponDefinition`, default derived from `WeaponClass`; weapon tags derived from
    `AttackStyle`/`WeaponClass`/`IsRanged` (no new data field unless needed)
-   [x] **Modifier pipeline - detailed plan in `MODIFIER_PIPELINE_PLAN_v0.1.md` (2026-12-06), steps P1-P6 (all done 2026-12-11; jumping costs 6 stamina; dev console `stat`):** P1 core + tests, P2 `DamageType`/tags, P3 combat hooks (+ check `Range`),
    P4 movement/stamina/health hooks + food as a source + **stamina cost for jumping (decided: added, Valheim-like, data value)**, P5 gathering (fractional-hit accumulator) + bow, P6 `stat` console command + manual test plan. The game must behave exactly as before while no modifiers exist
-   [ ] **Combat modifier pipeline** (prerequisite): damage and the other combat/movement numbers computed as
    (base + flat) x (1 + percent) from a list of modifiers, with scopes (stat id, weapon class/tag, damage type, tool type);
    hook points: `PlayerCombat` hit/incoming damage/stamina, `PlayerArchery`/`ArrowProjectile`, `PlayerMotor`/`PlayerMovementStats`, gathering
-   [ ] **Perk content:** the 196 perks of `SKILLS_AND_PERKS_v0.1.md` §5 are a draft that must still be finalised (values, names, descriptions, icons, RU + EN)
-   [x] (2026-12-11) `SkillDefinition` (id, name, icon, XP curve, base bonus per level, 7 perk stages) + `SkillPerk` (two options
    per stage; modifier data) ScriptableObjects
-   [x] (2026-12-11, `SkillSettings`) **XP curve (decided 2026-12-06, `SKILLS_AND_PERKS_v0.1.md` §7):** Valheim-like base x a per-segment "saw" (x0.55 after a perk, x1.0 middle, x1.7 before the next perk), normalised; data in `SkillDefinition` + per-skill growth-speed factor; death penalty never goes below the last perk level; starting numbers tuned in tests
-   [x] (2026-12-11, `SkillXpSources`; bow-miss XP and "sneak past an unaware creature" not yet) **XP sources (decided 2026-12-06, `SKILLS_AND_PERKS_v0.1.md` §7.1):** 1 XP per weapon/pick/axe hit, +3 per kill, +5 per felled tree / mined node, parry 3, slow rates for run/jump/sneak/swim;
    anti-farm: 25 XP cap per creature, soft cap 60 XP/min per skill (50% then 25%), dummy x0.3, jump interval + distance; numbers tuned in tests
-   [x] (2026-12-11, `PlayerSkills`) Runtime skill state (level, XP, chosen perks) - serializable, no UI dependency
-   [x] (2026-12-11, farming later) Skill growth hooks via events from existing systems: jump, run, melee/bow hits, block, mining, woodcutting, farming
-   [x] (2026-12-11) Base bonus per level applied through the modifier pipeline
-   [x] (2026-12-11; key **J**, not K - K is Crafting, developer chose J) **Skills window = a second tab "Skills" in the inventory window** (tabs "Inventory" | "Skills", design agreed 2026-12-06,
    `SKILLS_AND_PERKS_v0.1.md` §6): tab strip added to `InventoryUIController`'s window, separate `SkillsPanel` class; screen 1 = list
    of 14 skills (level, XP bar, (!) for an unspent choice), screen 2 = one skill with the 7-stage perk ladder (two cards per stage:
    locked / available / chosen); new key `K` (decided) opens the window on the Skills tab; tab disabled while a chest/gravestone is open
-   [x] (2026-12-11) Perk choice: notification at a threshold + click a card -> confirmation ("cannot be changed") -> the choice applies modifiers
-   [ ] **Skills tab and its toasts must follow the resolution-scaling rule** (Phase 16 "UI polish": adapt windows to resolutions) - design them with relative sizes from the start
-   [x] (2026-12-11; sounds and icons still placeholders/none) HUD toasts: level-up, "new perk choice", "skills dropped a little" after death; RU + EN strings, placeholder sounds, icons
-   [x] (2026-12-11, profile format 2) Save/load: skill levels, XP and chosen perks (closes the "Skill save" item in Phase 11); save version bump
-   [x] (2026-12-11: Swords, Woodcutting, Run - perks chosen with the console `perk` until the Skills tab) First vertical cut: 2--3 skills (e.g. Woodcutting, Swords, Running) with all 7 stages, to prove the pipeline
    before authoring all ~154 perks
-   [~] (2026-12-11: all 14 skills, 196 perks as data from §5, RU + EN names and descriptions; 21 † perks wait for their mechanics; placeholder gold glyph icons 2026-12-11 - painted icons later) Content: all skills' perks, RU + EN localisation, icons
-   [x] (2026-12-11: cap in DemoConfig, 20; stages above it say "opens in the full game") **Demo cap:** skill level cap is a data/demo-config value (20 in the demo, 100 in the full game); stages above the cap are shown locked ("???", "opens in the full game") - decided, see `SKILLS_AND_PERKS_v0.1.md` §6.5
-   [ ] Full game later: perk reset/respec (store chosen perks in a form that allows it; design open)
-   [ ] Multiplayer: skill state is per-player, host-authoritative (Phase 15)

------------------------------------------------------------------------

## Phase 8 --- Creatures and AI

-   [x] Creature data
-   [x] Health
-   [x] Perception (trigger-radius detection only, no line-of-sight raycast; see PROJECT_STATE.md)
-   [x] Target selection (single nearest-in-trigger target, no multi-target prioritization)
-   [x] Patrol
-   [x] Chase
-   [x] Attack
-   [x] Search
-   [x] Return
-   [x] Death
-   [x] Loot
-   [x] One neutral animal (Wild Boar - flees when attacked)
-   [x] One hostile creature (Forest Wolf - chases/attacks on sight)

------------------------------------------------------------------------

## Phase 9 --- World

-   [x] Seed system
-   [x] Deterministic random
-   [x] Terrain generation (2026-10-25: hybrid world, radius 15 km - square terrain tiles 512 m computed on worker threads around the player, see PROJECT_STATE.md "Hybrid world in the game"; before that one Unity Terrain 2560 m)
-   [x] Ocean (2026-10-25: real waves - Gerstner waves shared by the shader and gameplay (NAV.Core.WaveField), LOD ocean mesh around the camera (OceanSurface), sea state from the weather, boats/swimming/floating items ride the waves (WaterBuoyancy); no underwater view yet)
-   [x] Plains
-   [x] Forest (ground texture only - no distinct vegetation/trees yet, see PROJECT_STATE.md)
-   [x] Birch grove (2026-10-22 - see Stage B below)
-   [x] Dense forest (2026-10-24 - the wettest heart of each forest: ancient trees 18-27 m with closed crowns, old oaks, copper; see Stage C)
-   [x] **Hybrid world, radius 15 km (2026-10-25, in the game).** `World/Generation/Hybrid/` + `TerrainTiles`: two-layer noise (continents + detail), mask 0-3% solid core / 3-80% archipelago (land threshold rising outwards, big islands with mountains near the core, islets near the rim) / 80-100% deep ocean, radial climate bands with noisy borders, polar caps north (permafrost) and south (desert), height biomes (mountains on the peaks of the core and the big islands, swamps in island lowlands), POIs per chunk. Preview: NAV > World > Hybrid World > Render Preview Map. Mountains, Swamp, Permafrost, Desert are placeholder biomes (ground texture only) until their tiers.
-   [ ] Resource distribution
-   [ ] Vegetation distribution
-   [x] Spawn regions (dry/flat player spawn point per seed + respawn there; creatures per biome, 30 m away from it - 2026-10-15)
-   [~] Points of interest (2026-10-25: PoiDefinition + PoiPlacer, spawned with their chunk, trees kept clear; kinds and prefabs are placeholders from primitives - Ruins, Shrine, Shipwreck, Boss arena slot (empty, no boss))
-   [x] Ruins and shrines nearer to the start (developer, 2026-12-28: far away and rarely met) - stage "П" of `WORLD_STREAMING_PLAN_v0.1.md`

------------------------------------------------------------------------

## Phase 10 --- Time and Weather

-   [x] Day/night (WorldClock - 24 real minutes per day, sunrise 06:00, sunset 20:00; 2026-10-15)
-   [x] Lighting (one directional light as sun by day / moon by night, trilight ambient)
-   [x] Sky (2026-10-17: Fantasy Skybox FREE FS003 painted skies cross-faded Night/Sunrise/Day/Sunset + overcast sky in rain; sun and moon discs on the light's arc; 8 moon phases, one per night; moving procedural cloud layer driven by wind/weather - first pass, see next item)
-   [ ] **Sky polish (later - developer asked to revisit the sky).** First pass works, known gaps (details in `PROJECT_STATE.md` Technical Debt):
    -   moving clouds are a flat 2D deck that fades out before the horizon; the painted horizon clouds only drift by slow sky rotation
    -   only one sky set (FS003) is wired; no snowy sky (no snow weather yet)
    -   sun/moon are procedural (no moon texture); stars only come from the painted night texture (no twinkle, they drift with the sky rotation)
    -   lightning doesn't light up the clouds; no cloud shadows on the ground
    -   environment reflections are still baked from the static skybox
    -   no quality setting for the sky shader (6 extra texture samples per sky pixel for clouds)
-   [x] Weather state machine (WeatherSystem - weighted transitions, random durations, 30 s blends; 2026-10-15)
-   [x] Clear weather
-   [x] Rain
-   [x] Heavy rain
-   [x] Thunderstorm (lightning flash + delayed thunder)
-   [x] Ambient audio changes (procedural placeholder rain loop + thunder - no real audio assets yet)
-   [ ] **Seasons (design approved 2026-11-30, IN THE STEAM DEMO - see `STEAM_DEMO_PLAN.md` stage 1b, GDD §5).**
    Spring -> Summer -> Autumn -> Winter, 8-10 in-game days each (default 9), smooth blends, derived from
    `WorldClock.Day/Hour` (no save-format change):
    -   [ ] `SeasonSettings` + 4x `SeasonDefinition` + `SeasonSystem` (continuous year progress, `SeasonChanged` event)
    -   [ ] **Own trees replace the pack trees (2026-11-30): `TREE_PRODUCTION_PLAN.md` stages T0-T6 (demo)** - foliage shader, birch first as the style proof, then spruce/oak/cedar-larch/bushes, seasonal impostors
    -   [ ] Foliage: tree crowns / grass change colour and thin out, leaves fall (particles), bare trees in winter, buds in spring
    -   [ ] Snow weather type + per-season weather weights (rain in spring/autumn, snow in winter) + snow cover that builds and melts
    -   [ ] Season-driven light/sky/haze/fog (and season ambience if time allows); season indicator in the HUD, RU + EN texts
    -   [ ] Boss active windows (below, Phase 14) and the Leshy's hibernation (mid-autumn -> spring)
    -   [ ] Later, NOT in the demo: seasonal berries/crops, cold in winter, day length by season

------------------------------------------------------------------------

## Phase 11 --- Save/Load

-   [x] Player save (position/rotation, health, inventory contents)
-   [x] Inventory save (part of Player save above - same JSON, same slot indices)
-   [x] Equipment save (held main-hand item)
-   [x] Skill save (2026-12-11 - PlayerSkills in the character profile)
-   [x] World seed save (world is regenerated from the saved seed on load, not stored as terrain data - see PROJECT_STATE.md's "known limitation" note on generation-settings changes invalidating old saves)
-   [x] World changes (gathered/depleted resource nodes saved as spawn-index ids - 2026-10-15; partly hit nodes, items lying on the ground and killed creatures are still not saved)
-   [x] Building save (placed pieces only - position/rotation/definition; no structural/snap state beyond that)
-   [x] Container save (2026-10-21: chest contents saved with the building piece)
-   [x] Time/weather save (day, time of day, current weather + its remaining time)
-   [x] Save versioning (2026-10-21: FormatVersion + WorldGenerationVersion in every save, migration step, Load list warns about older-world saves; bump `SaveSystem.WorldGenerationVersion` on every generation change)
-   [x] Backup/recovery (2026-10-21: temp-file write + atomic replace, previous save kept as `.bak`, load falls back to it)

------------------------------------------------------------------------

## Production Order from here (agreed 2026-10-18)

Phases 0--8 are essentially done; the open items of Phases 2--11 are
listed in their phases above. The phases below are no longer worked
strictly top to bottom - this is the agreed order of work:

`Stage A: close the slice → Stage B: creatures (+ early visuals) → Stage C: resources & tiers → Stage D: bosses`

Final visuals run alongside content production (Phase 13) and polish
(Phase 16), after Stage C.

### Stage A --- Close the Vertical Slice (next)

-   [ ] Damage feedback (Phase 7): hit reaction/stagger on the target,
    hit particles on creatures/trees/rocks, placeholder hit sounds.
    (Done 2026-10-21 - HitFeedback + Creature stagger, checked in Play Mode
    by scripted swings; block/parry sounds and stone hits not seen yet. Tick
    after the developer's playtest.)
    Needed before creature work - creatures can't be judged without it.
-   [x] Storage chest + container save (Phase 2 / Phase 11) - done 2026-10-21
-   [x] Save versioning (Phase 11) - old saves must not silently break
    when world generation changes (done 2026-10-21, with crash-safe
    write + backup)
-   [ ] Full manual Phase 12 playthrough by the developer + fixes from it

### Stage B --- Creatures (right after the slice)

Combat (contact hits, 155 weapons) is ready; there is almost nothing to
fight yet. Phase 8 is formally done with the minimum (Wild Boar, Forest
Wolf).

-   [ ] Real models + animations for the boar and the wolf (2026-10-21: the
    boar is now a Deer and the wolf a Tiger stand-in from the ithappy Animals
    pack - idle/walk/run clips, attack lunge procedural. Since 2026-11-06 every
    creature and the player die into a physics ragdoll (CLAUDE.md "Death Rule",
    NAV > Animation > Build Ragdolls). Still to do: a real wolf model,
    attack/hit animations, creature sounds)
-   [x] Line-of-sight perception; wolf packs; more dangerous night creatures
    (Done 2026-10-22 - field of view 220 deg + raycast, hears within 3 m,
    wolves alert packmates within 15 m; NightCount per biome spawn entry.
    Still to do: genuinely new night-only creatures)
-   [x] Creature spawning by biome and time of day (Done 2026-10-22 -
    CreaturePopulation: groups/packs, day/night counts, respawn every
    RespawnSeconds 50-120 m from the player, extras removed far away)
-   [x] Creature loot: hide, bone, fangs - these are resources the pack
    weapon recipes need (feeds Stage C) (Done 2026-10-22 - Hide/Bone/Fang
    items with placeholder primitive models; wolf: hide, bone 60%, 2 fangs
    50%; deer: hide, bone 75%. Still to do: real models, recipes that use
    them - Stage C)
-   [ ] A couple of new creatures from the Slavic setting (Phase 13
    "Expand creatures")
    -   [ ] **Volkolak remade and the upyr (developer, 2026-12-28; plan: `CREATURES_LORE_PLAN_v0.1.md`, steps L1-L8):**
        the volkolak becomes a werewolf - on all fours, fights on its hind legs - and lives in the Dense Forest;
        the upyr is the ordinary night-only enemy; more folklore creatures and places are ideas there, not approved

**Early visuals - in parallel with Stages A--B** (what makes the slice
*feel like NAV*):

-   [x] Hit and gathering VFX (shared with Stage A damage feedback) (Done
    2026-10-24 - ImpactEffects: wood chips + sawdust, stone shards + dust +
    sparks, blood droplets leaving ground splats, impact flash, parry sparks,
    falling leaves/needles and dust clouds for felled trees)
-   [x] Baseline post-processing / colour grading (Done 2026-10-22 - Day
    base look + Golden Hour / Night / Overcast volumes blended by
    DayNightGrading, aerial haze in clear weather, sand on the shore, softer
    meadow grass. Still to do: water material - flat saturated blue that
    glows at night)
-   [x] Trees and vegetation in the forest; Birch grove (Phase 9) (Done
    2026-10-22 - Birch Grove sub-biome inside forests with placeholder
    procedural birches; Nature Starter Kit 2 bushes, broadleaf trees and
    waving grass; chamomile/cornflower flowers; mushrooms, stumps, logs,
    pebbles as decor; olive forest floor; Hand Painted Nature Kit larches,
    cedars, ferns, ceps, dandelions, plantain. Still to do: a real birch model,
    birch-specific felled trunk, a grass density graphics setting)

### Stage C --- Resources and Progression Tiers 1--2

The full game has **9 progression tiers, each with its own biome
(developer, 2026-10-24)**. Stage C builds the first ones; the rest come with
later biomes and bosses.

-   [x] Plan all 9 tiers: biome, material, station and station levels,
    tools/weapons/armour per tier, which boss unlocks it (Approved
    2026-10-24 - `PROGRESSION_TIERS_v0.1.md` v1.0: meadows & birch groves,
    dense forest + oak, sea islands, swamp, mountains, black forest + bog
    oak, wild steppe, gem caverns, Nav)
-   [x] Bronze tier (3): tin, bronze bars, casting mould = forge 2, shift the
    iron recipes/upgrades up one forge level, iron armour 12 -> 15, bronze
    tools/weapons/armour from the pack (Done 2026-10-24 - tin on shores until
    the sea-islands biome exists; bog iron needs a bronze pickaxe)
-   [x] Oak (tier 2): old oaks in the dense forest (copper axe), joiner's
    bench = workbench 3, oak building set (beams, posts, upper floors,
    stairs, gates, porch, carved window frames) (Done 2026-10-24 - oaks in the
    ordinary forest until the dense forest exists; gate opens; no porch
    piece - stairs + floor)
-   [ ] New biome per tier (World Generation): dense forest separated from
    the ordinary forest, sea islands (+ boat), swamp, mountains, black
    forest, steppe, gem caverns, Nav - each with its creatures and boss
    -   [x] Dense forest (tier 2) (Done 2026-10-24 - `DenseForestSetup`;
        ~10% of the world; ancient spruce/larch/cedar 18-27 m, copper axe;
        old oaks and copper ore moved here only; many wolves. Also forest and
        birch-grove trees x2.5. Still to do: gloom under the crowns
        (per-biome fog/light), its own creatures, boss slot)
    -   [x] Sea islands (tier 3) + boat (Done 2026-10-25 - round world in an endless sea, islands in the outer coastal band, tin only there, driftwood, shellfish, the ladya boat; see PROJECT_STATE.md)
    -   [x] World ~20x: hybrid world radius 15 km, terrain tiles around the player, biome by per-point noise (Done 2026-10-25 - see Phase 9 and PROJECT_STATE.md)
    -   [x] Swamp (tier 4) - first part done 2026-10-25; bare dead trees (primitives) (NAV > World > Build Swamp (Tier 4)): dead trees, sunken logs -> Bog Wood, reeds, hummocks, fog and sound, bog iron only here, Bog Lurker with a poisonous bite (PlayerPoison, green health bar). Bow and arrows done 2026-10-25 (Hunting Bow + wood/flint/iron arrows, Human Archer Animations FREE clips and models, PlayerArchery). Part 2 done 2026-10-25 (NAV > Build > Build Swamp Iron Age (Tier 4)): iron hinges, Iron-Bound Gate, Stake Trap, wild rosemary -> Antidote, boss 4 arena slot (empty). Still to do: real models (MODELS_FOR_3D_ARTIST 7.7), the boss itself (not designed)
    -   [x] Mountains (tier 5) (Done 2026-10-25 - NAV > World > Build Mountains (Tier 5)): cold (PlayerCold, HeatSource, armour warmth), Snowy Peaks above 175 m, silver ore -> Smelting Furnace -> silver tools/weapons/armour (x1.5 vs the unclean), Snow Leopard -> Fur -> Loom -> Fur Hood / Fur Cloak (Cloak slot), boss 5 arena slot (empty), spawn only in the starting biome. Still to do: rockfalls, the boss itself, real models (MODELS_FOR_3D_ARTIST 7.8)
    -   [x] Black Forest (tier 6) (Done 2026-11-06 - NAV > World > Build Black Forest (Tier 6), then Build Armour + Build Pack Weapon Recipes): own climate band 0.5-0.6 of the radius, eternal dusk (BiomeDefinition.Twilight dims the daylight), bog oaks (black steel axe) + deadfall (silver axe) -> bog oak charcoal, black ore -> black iron -> black steel bar at the Forge level 6 (Quench Tub), Carved Table = Workbench 5 with the bog-oak set (wall, carved pillar, carved arch, tent roof, black gate), black steel tools / 9 weapons / armour 7-12-7, Volkolak (нечисть, packs) + Volkolak Cloak, boss 6 arena slot (empty). Still to do: watchtowers, more terem pieces (multi-storey walls, carved porches), the boss itself, real models (MODELS_FOR_3D_ARTIST 7.9)
    -   [ ] Then the rest (tier 7+)

-   [x] Ores, smelter, bars; leather/bone processing (Phase 13 "Expand
    resources") (Done 2026-10-24 -
    copper ore + bog iron in the world, charcoal kiln, bloomery, tanning
    rack, bone glue on the campfire. Still to do: tools/armour that use
    bars and leather - next items)
-   [x] Workbench tiers / upgrade path (Phase 4) (Done 2026-10-24 - station
    kinds + levels from nearby upgrade pieces: Workbench (+Tanning Rack),
    Forge (+Anvil, +Bellows); copper/iron axes and pickaxes; bog iron needs
    a copper pickaxe; better tools gather faster)
-   [x] Armor (Phase 4 / 13) (Done 2026-10-24 - head/chest/legs slots,
    Valheim armour curve, leather/copper/iron sets with recipes at the
    Workbench level 2 and Forge levels 1-2, placeholder looks on the body,
    saved. Still to do: real models, weight/speed penalty, durability, cape)
-   [x] Workbench recipes for the pack weapons + real stats; then delete the
    TEMPORARY weapon racks (Phase 13 "Expand weapons") (Done 2026-10-24 -
    20 pack weapons in wood/bone/copper/iron tiers with recipes at the
    Workbench and Forge, stats = class base x tier; racks removed from the
    scene. The other ~135 models wait for later tiers)

Bosses need this stage: without tiers a boss has nothing to reward or
unlock.

### Stage D --- Bosses (Phase 14)

-   [ ] Boss framework built and proven on **one placeholder boss**: altar,
    ritual items, arena, phases, reward, unlock of the next tier
-   [~] Boss 1 - the **Leshy** (developer's design, 2026-11-06): done - no altar, comes by the wrath of the forest + chance (ForestWrath), peaceful until provoked while the forest isn't angry, Slam/Sweep/rage roar, foot IK, ragdoll, Leshy Heartwood gates the Stone Pickaxe, HUD bar, saved wrath. Left: sounds and slam dust/shake, multiplayer sync, balance after playtests (NAV > Bosses > Build Leshy Boss); **seasonal hibernation mid-autumn -> spring (2026-11-30, in the demo, Phase 10 / Phase 14)**
-   [ ] Real bosses (7--10, some from Slavic mythology, some original) -
    only once the developer designs them (bosses are NOT FINALIZED); then
    roughly one per progression tier

### Final Visuals (Phase 13 / Phase 16, after Stage C)

-   [ ] Decide the asset strategy first ("Not Yet Decided" in
    PROJECT_STATE.md): Asset Store packs vs own Blender models (like the
    hammer) vs a mix
-   [ ] Sky polish (Phase 10), atmospheric content, final models/VFX,
    animation polish
-   [ ] **Deferred by the developer (2026-11-18, demo visual/audio report):**
    -   V2 hero look - linen shirt with red embroidery, 2-3 haircuts, beards
        (models: developer decides; slot them into
        `Resources/CharacterAppearanceCatalog`, see `CHARACTER_CREATION_PLAN.md`);
    -   A1 music - menu, day, night, Leshy fight, end of demo + a
        `MusicController` (the Music volume slider is still unconnected);
    -   birch crowns: the low-poly faceted model (recoloured olive on
        2026-11-18, shape unchanged) - a rounder model if the style needs it.

------------------------------------------------------------------------

## Phase 12 --- Vertical Slice

Goal:

A small but complete piece of NAV that feels like the actual game.

The player should be able to:

`Spawn → Gather → Build → Craft → Explore → Fight → Eat → Die → Recover → Save → Reload`

Do not proceed to massive content production until this loop is stable.

------------------------------------------------------------------------

## Phase 13 --- Content Production

After the vertical slice is proven:

-   [ ] Expand biomes
-   [ ] Expand resources
    -   [ ] **Resources for the LowPoly pack weapons (TODO, 2026-10-17).** The 155 pack weapons exist in the game (9 classes) but only Wood/Rock/Flint/Resin exist as materials. Needed: metals/ores and their processing (e.g. copper/bronze/iron ore -> smelter -> bars), leather/hide, bone, hardwood, rope/sinew, gems - per GDD tier progression. Details: `PROJECT_STATE.md` Technical Debt "LowPoly pack weapons".
-   [ ] Expand weapons
    -   [x] All LowPoly Weapons Pack models as weapons (2026-10-17): 9 classes (Dagger, Sword, Greatsword, Hand Axe, Battle Axe, Mace, Warhammer, Spear, Shield), each with its attack animation; generated by NAV > Items > Generate Weapons From LowPoly Pack
    -   [ ] **Workbench recipes for every pack weapon, each class/tier from different ingredients (TODO)** - blocked on the resources above. Until then they are handed out by TEMPORARY weapon racks at the spawn (`WeaponArsenal`/`WeaponArsenalSpawner`/`WeaponRack` - delete when recipes exist)
    -   [ ] Real per-weapon stats (tiers/materials) - currently placeholder stats per class
-   [ ] Expand armor
-   [ ] Expand food
    -   Cooking (2026-12-28: berries, mushrooms, meats, cooking rack, cauldron built; waits for the playtest): `COOKING_PLAN_v0.1.md`
    -   [ ] K1: wild strawberries and mushrooms (picked, edible raw, grow back)
    -   [ ] K2: cauldron - a crafting station that works only over a fire
    -   [ ] K3: stews and drinks from several ingredients; food bonuses shown in the tooltip and crafting panel
    -   [ ] K4 (optional): the spit - choose what to cook, 2-3 slots
    -   [ ] Later: village cook, vegetable garden, seasonal berries, fishing
-   [ ] Expand creatures
-   [ ] Expand building pieces
-   [ ] Expand workbench tiers
-   [ ] Add boats
-   [ ] Add atmospheric content
-   [ ] Add VFX
-   [ ] Add final audio (started 2026-10-21: weapon swing whooshes from the Whooshes SFX Pack; hits, footsteps, ambience, UI still placeholder or missing)
    -   [x] Claude: find every placeholder sound in the project and replace it with a real recording from the internet, licences checked (2026-12-28) - stage "З" of `WORLD_STREAMING_PLAN_v0.1.md`
-   [ ] Improve world generation

------------------------------------------------------------------------

## Phase 14 --- Boss System

Only after the underlying progression is stable.

-   [ ] Boss framework
-   [ ] Summoning altar
-   [ ] Ritual items
-   [ ] Boss arenas
-   [~] Boss AI extensions (ICreatureAttack, BossActor, Creature.SpeedMultiplier/TurnSpeed - 2026-11-06, Leshy)
-   [~] Boss phases (Leshy: rage at 50% HP)
-   [x] **Leshy feet on the ground (2026-12-18):** soles tracked from the mesh, 3 mm into the ground; the slam leaps at the player.
-   [ ] Boss rewards
-   [ ] Progression unlocks
-   [ ] **Boss seasonal window (design approved 2026-11-30, GDD §21):** each boss definition gets an active/dormant
    season window by folklore. **Leshy: hibernates from mid-autumn until spring** - cannot be found or provoked
    in winter (ForestWrath neither builds nor summons; a present Leshy not in combat withdraws after an omen; a
    fight in progress is not interrupted; the player is told he sleeps). **In the demo** (stage 1b). Other bosses'
    windows are set when they are designed.
-   [ ] Boss defeat -> settlement level +1 (hook for Phase 14b)
-   [ ] 7--10 final bosses over the full production cycle

**Boss identities and mechanics are intentionally undefined at v0.1.**

------------------------------------------------------------------------

## Phase 14b --- Settlements and NPC workers (design approved 2026-11-30, FULL GAME - NOT in the Steam demo)

**2026-12-19:** tier 1 of the village is in the demo (developer, VILLAGE_PLAN_v0.2) and implemented - V2-V11, demo build 1.2.8.
Status per phase: `VILLAGE_PLAN_v0.2.md` section 3. Higher tiers stay here for the full game.

Idea taken from the MineColonies mod. Design: GDD §19. Start only after the boss framework
(Phase 14) and at least the first boss reward flow are working.

-   [ ] **Chief's Seat** building piece (needs a closed, roofed room): placing it makes the house the chief's
    house = settlement centre; a **fence** appears around it at the settlement radius
-   [ ] `SettlementDefinition` (levels: radius, fence, resident limits) + runtime `Settlement` (centre, level, residents, storage) + save/load
-   [ ] **Level grows with every defeated boss** (the Leshy -> level 1): the radius is a data table by level, the fence moves out;
    residents' stats and trade skills grow per level (health, damage for guards, carry capacity, work speed, output)
-   [ ] NPCs placed in the world (huts, camps, points of interest) to be found; talk -> **invite** to the settlement
-   [ ] NPC state machine (Found -> Invited -> BuildingHome -> Working -> Idle) on the existing NavMesh/creature AI base
-   [ ] **NPC builds their own home from the player's resources** (settlement storage; waits and says what is missing)
-   [ ] **First four trades (2026-11-30):** hunter; lumberjack (fells real trees, then plants new ones); cook (Russian "baba", cooks from what the hunter brings); mason (stonecutter + gatherer: finds various things in the world). Other trades later, not final
-   [ ] **Tree growth system + saplings + planting (`TREE_PRODUCTION_PLAN.md` T8)** - prerequisite of the lumberjack; sapling -> young -> mature by in-game days, paused in winter, saved; not in the demo
-   [ ] NPCs die into physics ragdolls (Death Rule); health, damage, schedule by day/night/season
-   [ ] Multiplayer: host-authoritative NPC state, synced with the world
-   [ ] Open decisions: settlement storage designation, resident/house limits per level

------------------------------------------------------------------------

## Phase 15 --- Multiplayer

Target: 1--4 player cooperative multiplayer.

Started 2026-11-06 at the developer's request (see PROJECT_STATE.md Change Log "Multiplayer").

-   [x] Choose networking technology (Photon PUN 2, fixed region "eu")
-   [x] Define authority model (each player owns their character - hits go to the owner; each machine runs the creatures around its player, nearby players share the lower actor's set; world changes as cached events)
-   [x] Network player state (proxy avatars: position, animator, equipment, health, death ragdoll, name tag)
-   [x] Network inventory (each player keeps their own; since 2026-11-10 items on the ground are shared - the master client gives an item to whoever picks it first; hand-over = drop and pick up)
-   [x] Network combat (PvP rooms: hits sent to the owner's PlayerCombat with block/parry/armour; PvE: no player damage)
-   [x] Network creatures (copies of the owner's creatures; hits to the owner; loot on the killer's machine)
-   [x] Network construction (build / demolish; doors since 2026-11-10; stations process on the master client only)
-   [x] Network containers (2026-11-10: chest and station contents, whole after each change, last change wins)
-   [x] Network gathering (2026-11-10: one shared hit count per tree/rock on the master client; trunks and logs owned by the feller, streamed, hits on copies sent to the owner)
-   [x] Network events (2026-11-10: the Leshy copied with health, rage and actions; encounter lines, omen and forest silence for players nearby)
-   [ ] Network boats
-   [ ] Network save/load (the host saves the world incl. guests' builds; guests' characters not saved; online worlds are new-only - no "load save online" yet)
-   [x] Host/join flow (Multiplayer window: server list, room + password, double click to join; Create World: Online, room, password, PvE/PvP)
-   [ ] Disconnect/reconnect handling (leaving returns to... the game keeps running offline; host migration keeps the room)
-   [x] Chat (Enter; since 2026-11-10 also in solo, dark half-transparent panel)

------------------------------------------------------------------------

## Phase 16 --- Polish and Release

**First Steam demo (planned 2026-11-12):** step-by-step plan in `STEAM_DEMO_PLAN.md`
(audit check, decisions needed, stages 0-6). Urgent first: make the GitHub repo private (paid
asset packs + Photon AppId are public). Scope decided 2026-11-12: tiers 1-2 + the Leshy,
single-player.

-   [x] Demo limits (2026-11-12): `DemoConfig`/`DemoMode`, NAV > Demo menu, end-of-demo screen,
    multiplayer hidden, dev console only in development builds - see PROJECT_STATE Change Log
-   [ ] Play the whole demo in a build with demo mode on

-   [ ] Optimization
    -   [x] Dynamic fog, chunk streaming, far-plane tree impostors, local NavMesh (2026-10-25)
    -   [x] The 36-90 ms spikes while running: the NavMesh build took every thread (2026-12-28)
    -   [x] Performance pass, +14-55 % fps on a GTX 1660 (2026-12-28, numbers in PROJECT_STATE)
    -   [ ] First frame after loading: 3.5 s
    -   [x] Copper on the forest hills near the start (it was 5-6 km away), not playtested yet (2026-12-28)
    -   [ ] World streaming plan (2026-12-28; stages T, 1-3 done): bright dots in tree crowns (TreeWind.hlsl), felled trees returning as impostors, forest edge swap, draw distance applied at once, load/teleport without a long frame, animal ragdolls folding up, fewer deer and wolves - `WORLD_STREAMING_PLAN_v0.1.md`
-   [ ] UI polish
    -   [x] Minimap (top right) + explored world map on M, Valheim-style fog of war (2026-11-10)
    -   [x] Developer console (` key, Settings > Controls > Developer) (2026-11-10)
    -   [x] Multiplayer menu controls in the kit's style (2026-11-10)
    -   [ ] Map markers/pins (the player's own notes, boss places) - not requested yet
    -   [x] Character creation at the menu campfire, Valheim-style (2026-11-17, without hair/beard/female models yet):
        Play -> camera to the campfire -> create/pick a character (sex, skin, hair colour, haircut,
        beard) -> world. The character is a profile in `Characters/` carrying inventory, equipment,
        food, health and recipes across worlds; old saves' items go into an "old belongings"
        container. Full plan: `CHARACTER_CREATION_PLAN.md`. Assets (female body, haircuts, beards)
        still to be decided by the developer
    -   [ ] Check the fog in a build after the Fog Modes = Custom fix (2026-11-10)
    -   [x] (2026-12-29: `UiScale`, see PROJECT_STATE; the assets were really in Constant Physical Size) **Adapt the inventory window and the HUD (and then all other windows) to screen resolutions / aspect ratios** (tester's report, 2026-12-06:
        on a **32:9** monitor the **icon size does not change and the icons look very small** on the huge screen). Both PanelSettings
        assets (`Scripts/UI/NAV_PanelSettings.asset`, `UI Toolkit/PanelSettings.asset`) are set to Scale With Screen Size, reference 1200x800,
        match = width - the cause of the tester's case is **not found yet**. To do: reproduce at 32:9 (and 21:9, 16:10, 4K, 1080p, low res),
        find what stays fixed (a per-window or per-icon pixel size, another UIDocument/Canvas, the match mode), choose one scaling rule
        (e.g. scale by height with a cap on ultrawide, or a user "UI scale" slider in Settings > Graphics), then bring the inventory
        window, HUD, crafting/chest, build menu and the new Skills tab to it and check each in a build. Not started
-   [x] Input rebinding (2026-10-22: keyboard/mouse, Settings window; gamepad not yet)
-   [ ] Accessibility
-   [ ] Audio polish
-   [ ] VFX polish
-   [ ] Animation polish
-   [ ] Tutorial/onboarding
-   [x] Settings (2026-10-22: Settings window in main menu + pause - audio, controls, graphics; settings.json)
-   [x] Graphics settings (2026-10-22: preset, display mode, resolution, VSync, FPS limit, FOV, object distance, render scale, shadows, MSAA, textures)
-   [ ] Save recovery
-   [ ] Save the terrain heightmap in the save file (deferred by the developer
    2026-10-21 until closer to game-ready): today only the seed is saved and the
    terrain is regenerated, so a world-generation change still leaves old saves'
    buildings under/above ground - versioning only warns about it. Plan: store
    the 513x513 heights (~0.5-0.7 MB per save), keep resources from the seed;
    also the base for terrain flattening under buildings
-   [ ] Crash on exit after night or winter (deferred by the developer 2026-12-27):
    D3D12Core.dll 0xc0000005 after the save, every time, snow or not, also without the new
    undergrowth. Repeat: VisualShots build, `-navVisualCheck -navVisualSkip
    trees,props,floor,run`, or `-navVisualHours 8,13,19,23`. Cause unknown
-   [ ] Crash/error reporting
-   [ ] Final balancing
-   [ ] QA
-   [ ] Release build

------------------------------------------------------------------------

# Golden Rule

Do not build the whole game before proving the core loop.

NAV should grow as a sequence of working milestones, not as one enormous
unfinished system.
