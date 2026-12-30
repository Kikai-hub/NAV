# NAV --- Project State

## Current Version

`v0.1 — Pre-production`

## Current Phase

**Design / Architecture / MVP Planning**

## Project Status

The project concept and high-level design are defined.

Unity implementation has not yet been finalized.

------------------------------------------------------------------------

## Confirmed

-   Project name: NAV
-   3D survival
-   PC
-   Third-person camera
-   Low-poly visual direction
-   Fairy-tale Ancient Rus
-   Large procedural world
-   Seed-based generation
-   Islands and large land masses
-   Initial biomes: ocean, plains, dense forest, birch grove, ordinary
    forest
-   Day/night cycle
-   Clear weather
-   Rain
-   Heavy rain
-   Thunderstorm
-   Gathering
-   Crafting
-   Building
-   Workbench progression
-   **9 progression tiers, each with its own biome** (developer 2026-10-24;
    first "about 6, at least 6", then raised to 9 the same day). Each tier =
    a new biome, material and station level (workbench/forge levels via
    upgrade pieces) with its tools, weapons and armour. **The tier plan is
    approved (developer 2026-10-24): `PROGRESSION_TIERS_v0.1.md` v1.0** -
    1 meadows & birch groves (wood/stone), 2 dense forest (copper + oak),
    3 sea islands (bronze, boat), 4 swamp (iron), 5 mountains (silver,
    cloak), 6 black forest (black steel + bog oak), 7 wild steppe (bulat),
    8 gem caverns (gems, amulet), 9 Nav (sky iron). Iron moves to tier 4
    (forge levels shift by one for bronze, iron armour 12 -> 15); copper
    goes behind Boss 1's reward once that boss exists. Built so far:
    wood/stone/flint/bone/leather, copper, iron. The workbench has 2 levels
    and the forge 3 - both need more upgrade pieces as tiers are added.
-   Equipment
-   Food system
-   Skills inspired by Valheim
-   Combat based on hit detection
-   Shields
-   Blocking/parrying
-   Neutral and hostile creatures
-   Basic AI
-   Boats/rafts planned
-   Character customization planned
-   Death creates a gravestone containing the player's carried loot
-   Resources are not infinitely regenerated
-   1--4 player cooperative multiplayer is the long-term target
-   MVP is single-player
-   **Networking: Photon PUN 2** (developer, 2026-11-06 - started early at their request): rooms = online
    worlds (name, password, PvE/PvP), proxy avatars for remote players, world changes as cached events,
    creatures run by the nearest player's machine. App Id in PhotonServerSettings, fixed region "eu".
-   NPCs are not part of the initial version
-   7--10 bosses planned for the full game
-   Bosses are intentionally not finalized
-   Unity Editor version locked: 6000.5.2f1 (Unity 6)
-   Render pipeline locked: Universal Render Pipeline (URP) 17.5.0, using the
    default 3D (URP) template's PC_RPAsset/PC_Renderer as the active pipeline
    asset
-   Input: Unity Input System (com.unity.inputsystem 1.19.0); reusing the
    template's InputSystem_Actions.inputactions "Player" action map rather
    than creating a new input asset; no generated C# wrapper class (actions
    are looked up by name at runtime via PlayerInputHandler)
-   Assets/NAV folder structure created per ARCHITECTURE_v0.1.md, with three
    additions: Scripts/Presentation/Camera (camera code needed a home; the
    original tree only named "Presentation" as a conceptual layer, not a
    folder), ScriptableObjects/Player (no category existed for
    character/movement stat data), and Scripts/Gameplay/Interaction (no
    category existed for the generic raycast-interaction system; ARCHITECTURE
    only lists "interaction" as a conceptual responsibility under Gameplay)
-   Player Foundation increment 1 complete: third-person camera-relative
    movement, jump, gravity, sprint (speed multiplier only, no stamina
    cost/regen yet), body rotation toward movement direction; driven by
    PlayerMovementStats ScriptableObject; verified via PlayerDebugHud
    on-screen readout (Grounded/Speed/Sprinting/Move Input) in SampleScene

------------------------------------------------------------------------

## Current MVP Target

1.  Unity project foundation
2.  Player movement
3.  Camera
4.  Character controller
5.  Interaction
6.  Basic item system
7.  Gathering
8.  Inventory
9.  Basic crafting
10. Workbench
11. Basic building
12. Basic equipment
13. Basic combat
14. One neutral creature
15. One hostile creature
16. Basic day/night
17. Basic weather
18. Save/load
19. Basic death/gravestone

------------------------------------------------------------------------

## Not Yet Decided

-   Networking solution
-   Asset strategy
-   Final biome list
-   Final resource list
-   Final technology tiers
-   Final weapons and armor balance
-   Final creature roster
-   Final boss roster
-   Final boss mechanics
-   Final recipes
-   Final UI
-   Final audio/music
-   Final narrative

------------------------------------------------------------------------

## Boss Status

**Boss 1 defined by the developer (2026-11-06): the Leshy (Леший) - built.** No altar: the first
and only boss met by chance in the forest ("wrath of the forest + chance", ForestWrath); while the forest
isn't angry he is peaceful until provoked. Killing him
is mandatory: his Leshy Heartwood is in the Stone Pickaxe recipe (the first pickaxe, the way to ore).
See Change Log 2026-11-06 "Leshy boss".

**Seasons (2026-11-30):** every boss will have a seasonal window by folklore (data on the boss definition). The Leshy
hibernates from mid-autumn to spring (in the demo). Each defeated boss raises the settlement level (full game,
GDD §19). Details: Change Log 2026-11-30.

The other bosses are **NOT FINALIZED**.

Do not create final boss content yet.

Use placeholders only.

Future target: - approximately 7--10 bosses; - some recognizable Slavic
mythology figures; - some original creatures; - boss summoning through
altar + ritual items; - bosses tied to progression.

------------------------------------------------------------------------

## Known Risks

1.  Procedural world generation can become too complex too early.
2.  Building can consume excessive development time.
3.  Multiplayer can dramatically increase architectural complexity.
4.  Save/load must be designed carefully from the beginning.
5.  Inventory/item architecture will affect almost every future system.
6.  World resource persistence needs careful optimization.
7.  Large numbers of AI agents can create performance issues.

------------------------------------------------------------------------

## Technical Debt

-   **UI does not adapt to screen resolutions (tester's report, 2026-12-06):** on a **32:9** monitor the icon size does not change and
    the icons look very small on the huge screen. Inventory window and HUD first, then every other window (crafting, chest, build menu,
    settings, pause, death, menus, and the planned Skills tab). Found in the config: both PanelSettings assets
    (`Scripts/UI/NAV_PanelSettings.asset`, `UI Toolkit/PanelSettings.asset`) = Scale With Screen Size, reference 1200x800, match = width;
    **the cause is not found yet** and was not reproduced. Plan in ROADMAP Phase 16 "UI polish" and STEAM_DEMO_PLAN stage 3. Not started.

-   **New packs - fire, wind, GPU grass (2026-11-18, Change Log entry of that day):** not checked in a player build
    (grass compute shaders, the pack's `#if UNITY_EDITOR` patches); the GPU grass has no shadow-caster or depth pass
    (doesn't cast shadows, isn't in the depth texture: ValleyMist and soft particles see the ground behind it) -
    the fog itself is fixed (`Shaders/NAVGpuGrass.shader`, see the Change Log); grass grows through building floors on the plains (as the
    terrain grass did); wind sound levels and the wind-VFX amounts are set by numbers, not yet by ear in a long
    session; the wind-debris box can show specks high in the sky from hilltops. Pack patches to redo after a
    re-import: `ProceduralGrass/Editor/TerrainTileEditor.cs` (unused `using Unity.VisualScripting`), the
    `#if UNITY_EDITOR` wraps in `GrassInteractor.cs`, `TerrainTileDecorated.cs`, `MeshToTerrainTiles.cs`,
    `HeightmapToMesh.cs`.

-   **Character creation - done without the models (2026-11-17, Change Log entry of that day):** the campfire
    screen, profiles carrying the things between worlds, skin tones and the Old Belongings migration work in the
    editor. Still open: **no female body, haircut or beard models** - the developer decides where they come from
    (`CHARACTER_CREATION_PLAN.md`); add them to `Resources/CharacterAppearanceCatalog` (female body skinned to the
    hero's skeleton; hair/beards as head-bone models) and the choices show up. Not checked: a build, multiplayer
    (`look` property), death with a character, gamepad navigation; a helmet doesn't hide hair yet (no hair exists).
    The Old Belongings stone uses the gravestone model.

-   **Performance in builds (2026-11-12, smoke test):** a ~55-73 ms hitch every ~90 m of travel (cause not found -
    not NavMesh collection, not the streaming Update) and a ~2.1 s first frame after every world load. Profile a
    Development Build before the demo. Details: Change Log 2026-11-12 "Steam demo: far biomes off...".

-   **Steam demo limits (2026-11-12):** not played through in a build with demo mode on; the end-of-demo
    texts are English (localization stage); wishlist/feedback URLs empty until the Steam page exists; the
    far biomes (no nodes/creatures in the demo) look empty - fine for a demo, but nothing tells the player
    why; the dev console is gated but `Scripts/Dev` still ships (BuildSmokeTest is in there and only runs
    with its command-line flag). Not saved: items lying on the ground, the campfire spit's contents, a
    Leshy mid-fight. Plan and remaining stages: `STEAM_DEMO_PLAN.md`.

-   **2026-11-10 HUD batch:** the fog fix (Graphics > Fog Modes = Custom) not yet seen in a build; the map's
    explored area not yet round-tripped through a real save/load; chat not re-tested between two clients after the
    move to ChatChannel. The map has no pins/markers yet. Test saves from that day's editor runs are left in
    `%USERPROFILE%/AppData/LocalLow/DefaultCompany/NAVъ/Saves` (auto mode can't delete them).
-   **Leshy (2026-11-06):** the developer's rigged FBX is a bare Mixamo skeleton (no mesh), so the
    textured mesh is skinned to it by `LeshyModelSetup` with automatic weights (nearest bone by
    body region + surface smoothing) - good enough in the preview sheets, but not painted by hand;
    the hands/fingers got few vertices of their own. Rebuilding the weights needs the textured
    FBX copied back to `Assets/_TempLeshySource/LeshySource.fbx` (deleted after the build). No foot
    IK in the clips themselves (crouches match the hip drop to the knee bend); in game `LegGrounding`
    plants the feet. Leshy boss: synced in multiplayer since 2026-11-10 (copies with health, rage,
    actions, encounter lines, omens and silence for nearby players); a Leshy on the way / in a fight is not saved (wrath, kills, cooldown are); no sounds
    (placeholder sounds since 2026-11-06; slam dust, leaves and footstep dust since 2026-11-13 - LeshyDust); balance (650 HP, slam 40, sweep 25, 2.1 m/s
    enraged) set on paper, tried only with fists. Old saves keep a Stone Pickaxe made the old way.

-   **Hero model (2026-11-05):** textured since 2026-11-06 (see Change Log). The rigged FBX has no
    material of its own, so `Hero_Body.mat` is set on `Player/Hero/Hero_BodyMesh` in the scene (a
    prefab-instance override) - a new instance of `Hero.fbx` comes in with URP's default Lit.
    The rig has one finger chain per hand (Index1-3 carries all four fingers, no thumb); since
    2026-11-06 `HandGrip` poses it (see Change Log), the sockets sit in its ring
    (NAV > Animation > Setup Hero Hand Grip - re-run after changing the curl). The bow's string hand
    and unarmed punches still use the animator's hand layers (no fist when punching). Armour pieces were
    fitted on the dummy's proportions. `PlayerCombatAnimatorSetup.BakeModelPath` still bakes on the
    dummy model (editor tool, fine while clips stay Humanoid).

-   **Black Forest (2026-11-06):** the eternal dusk is applied by `AtmosphereFog` on top of what
    `DayNightLighting` wrote that frame (it relies on running after it - DefaultExecutionOrder 100);
    if another script starts writing the sun/ambient later in the frame, move the twilight into
    `DayNightLighting`. The bog-oak pieces' snap points copy the oak set's (wall 2x2, pillar like a
    post, arch like a beam); the tent roof's corner/side snaps were not tried on real walls. The
    whole chain (deadfall -> knots -> kiln -> charcoal; ore -> furnace -> black iron -> Forge 6) was
    built and checked as data, not crafted by hand in play. The volkolak is the tiger model; the
    Black Gate's black steel bands barely show on the black wood.

-   **Old saves vs. world-generation changes (deferred 2026-10-21, until closer
    to game-ready):** saves hold only the seed; the terrain is regenerated on
    load. Since 2026-10-21 a generation change is detected
    (`SaveSystem.WorldGenerationVersion` - bump it on every generation change)
    and the player gets a warning, is lifted above ground and gathered
    resources reset - but buildings stay at their saved coordinates and can end
    up under or above the new ground. Real fix (Roadmap Phase 16): save the
    terrain heightmap with the world.

-   **Building (Phase 5) is a basic/first-pass implementation, not a
    finished system.** It works end-to-end (placement, rotation,
    piece cycling, resource cost, demolish, ground-anchored
    positioning, snap-point-based position+rotation snapping between
    pieces) and is confirmed by the developer, but it should be
    revisited before being considered done - do not build further
    content or systems on top of it assuming it's final. Known gaps:
    -   Snapping has no socket-type/compatibility system - any
        `BuildingSnapPoint` can pull any other into alignment. Point
        placement/rotation is entirely manual (hand-set per prefab in
        the Editor, per-axis), with nothing validating that a
        developer set them up correctly - a wrong local Rotation
        silently produces a wrong orientation, not an error.
    -   No structural validation: pieces can overlap each other or
        float unsupported in mid-air. "Placement validation" in this
        increment means only "the aim ray hit something within
        range" - see `DEVELOPMENT_ROADMAP_v0.1.md` Phase 5's separate
        unchecked "Basic structural validation" item.
    -   No save/load of building state - blocked on the Save system
        (Phase 11), which hasn't started yet.
    -   ~~No resource refund on demolish.~~ Resolved 2026-10-18: the
        hammer's Demolish tool gives the full cost back (dropped on the ground).
    -   ~~No dedicated Building UI~~ - resolved 2026-10-18: build menu
        (`BuildMenuUIController`), opened with the inventory key in build
        mode; Next/Previous cycling still works too.
    -   Ground-anchoring (resting a piece's bottom on the raycast hit
        point) assumes pieces only ever yaw; it was not designed for
        pitch/roll placement.

    Re-read this list before doing any further Building work (e.g.
    when Save/Load lands, or when new piece types/categories are
    added), rather than assuming the Phase 5 checkboxes being ticked
    in the roadmap means the system is production-ready.

-   ~~`PlayerHealth` is not the Phase 6 Health system~~ - resolved
    2026-10-15: death (PlayerDeath/Gravestone), food bonuses and
    regeneration now exist (see Change Log 2026-10-15, Food).
-   **Food (2026-10-15) is a first pass.** Only one food (Cooked Meat)
    and one cooking recipe exist, so the 3-slot limit is untested in
    real play; bonuses are flat for the whole duration (no Valheim-style
    decay curve); the cooking spit has one slot, no fuel, no burning,
    and whatever is on it is lost on demolish; eating is RMB in the
    Inventory panel only (no hotbar quick-use - hotbar has no
    selection yet).

-   **LowPoly pack weapons (2026-10-17) have no resources or recipes yet
    - developer asked to record this.** All 155 pack weapons are real
    items (9 classes, own attack animation each) but every one is
    obtained from TEMPORARY weapon racks near the spawn, not crafted.
    To do, in order:
    1.  **Resources.** Only Wood/Rock/Flint/Resin exist. The weapons need
        materials that differ per class and tier - e.g. ores + smelting
        (copper/bronze/iron... -> bars, per the GDD metal progression),
        leather/hide and sinew/rope (grips, shield straps), bone,
        hardwood/planks (hafts, shields), gems/decor for the fancy
        variants. Each needs an ItemDefinition, a node or drop source,
        and for metals a processing station.
    2.  **Workbench recipes for every weapon**, from different ingredients
        per class (e.g. dagger = small metal + grip, greatsword = lots of
        metal, spear = hardwood shaft + head, shield = planks + metal rim
        + leather) and higher workbench tiers for better variants. Add
        them to `PlayerCrafting` known recipes.
    3.  **Real stats/tiers per weapon** (now one placeholder stat line per
        class in `WeaponPackGenerator`'s class table; re-running the
        generator rewrites stats, so move tuning into the class table or
        stop regenerating once hand-tuned).
    4.  **Delete the temporary arsenal**: `Scripts/Dev/` (WeaponArsenal,
        WeaponArsenalSpawner, WeaponRack), `Prefabs/Dev/WeaponRack`,
        `ScriptableObjects/Dev/WeaponArsenal`, `Materials/WeaponRack_Wood`
        and the "WeaponArsenal (TEMP)" object in `WorldGenTest`.
    Also: the pack has no pickaxe model; shields still take the main-hand
    slot (no off-hand yet - shield OR weapon, not both).
-   **Sky (2026-10-17) is a first pass - the developer wants to come
    back to it later** (roadmap Phase 10 "Sky polish"). Works: painted
    FS003 skies cross-faded over the day, sun/moon discs, 8 moon
    phases, moving clouds. Known gaps:
    -   The moving cloud layer is a flat noise deck (no volume/depth),
        fades out by ~25 degrees above the horizon; the painted horizon
        clouds are static apart from the slow sky rotation, so the two
        layers can disagree.
    -   Only `FS003SkyboxSet` exists; FS002/FS013/FS017 and the Snowy
        variants are imported but unused.
    -   Sun and moon are procedural shader discs (moon "seas" are a few
        soft blobs, no texture); stars are baked into the painted night
        sky, don't twinkle and turn with the sky rotation.
    -   Lightning flashes don't light the clouds; clouds cast no
        shadows on the ground.
    -   Environment reflections still come from the static scene
        skybox bake, not the live sky.
    -   No quality toggle: the cloud layer adds 6 texture samples per
        sky pixel (remove `Cloud Noise` from the Skybox Set to disable).
    -   The asset's demo scenes (`Assets/Fantasy Skybox FREE/Scenes`)
        are unused and could be deleted.

------------------------------------------------------------------------

## Current Next Step

**Update 2026-12-20 (main menu, not committed):** the diorama rebuilt on today's assets (developer: the menu was old):
ground material and plains layers as in the game, the GPU grass (`MenuGrassGround`, `IGrassGround`), the hut from the
carpenter's blueprint with its door to the camera, two deer grazing on the left (`MenuGraze`), one wolf on the right,
Leshy far right standing still (frozen pose, no eyes). Sun raised (24 deg). Character screen checked. Props and animals are set on the ground by their lowest point; the deer stand in the rest pose (their idle and mesh left hooves in the air); Leshy sunk 1.6 m behind the crest. All in
`NAV > UI > Build Main Menu Diorama` - rebuild it after changing it.

**Update 2026-12-20 (music, temporary, not committed):** the developer added "Free 25 Fantasy RPG Tracks" Vol. 1 and 3.
`Presentation/Audio/MusicPlayer` + `Resources/MusicLibrary` (NAV > Audio > Set Up Music): menu 4 tracks back to back; in
the world a track, then 80-160 s of silence; day 5 / night 5 / village 3 tracks, picked by measured loudness, key and
density (not by ear); the angry Leshy fades the music out. Action and dark tracks unused. Checked in Play Mode. Open:
licence of the packs before release; the packs are ~1.4 GB of WAV (only the 17 listed go into a build) - decide what to
commit.

**Update 2026-12-20 (skills and text, not committed):** skill XP curve slowed (developer: level 6 after five punches) -
`XpToNext = 10 + 1.2 x level^1.5` (serialized in SkillSettings), cheap multiplier 0.55 -> 0.8; XP totals: level 1 = 7, 6 = 73,
15 = 589, 20 = 941 (was 0.5 / 19 / 231 / 358). Already earned levels in old characters stay. Text enlarged, bold, outlined:
NPC names and lines (`WorldTextOutline`), gravestone name, map labels, parchment windows, omen/village messages, hints.
World text checked in Play Mode; the windows and the map not yet seen by eye.

**Update 2026-12-20 (sounds, not committed):** the developer's recordings (Desktop "звуки для игры") cut into
`Resources/Audio/*` (70 wav); male/female `player_hurt` and `dialogue_blip`; `SoundFiles.Pick` never repeats a variant.
Only `piece_placed` is still synthesised. Checked in Play Mode that every set loads and varies; not judged by ear.
Licences of the downloaded files to be confirmed before release.

**Update 2026-12-20 (V9 menu, not committed):** E on a resident opens `NpcMenuUI` (talk; follow / stay; rest / work; what do you
need). `NpcBrain.SetOrder` (rest is saved as `ResidentSaveData.Resting` and stops the away work; follow and stay end when left
far behind). On "Story UI" via NAV > Settlement > Set Up Village UI (scene saved). Checked in Play Mode; EditMode tests passed.
V2-V11 are now implemented; waiting for the developer's playtest.

**Update 2026-12-20 (V9/V10, not committed):** the village's border as a ring on the world map and minimap (`MapPins.Pin.Radius`);
level-up message names the new resident limit; the demo finale says the village has grown; its Russian title no longer wraps.
Checked in Play Mode (finale opened by hand - a normal build's demo mode is off), EditMode tests passed. Open: the NPC
"Talk / Work / Orders" menu from V9 (orders not defined yet).

**Update 2026-12-20 (not committed):** residents' work while the player is away (VILLAGE_PLAN 2.5): `NpcManager` counts working
hours of switched-off residents by the world clock and calls `INpcJob.WorkAway` every `AwayRoundHours` (woodcutter 3, hunter 4
with `DeerCreature` loot, herbalist 3, carpenter 1); saved as `ResidentSaveData.AwayWorkHours`. Fixed: a carpenter switched off
mid-work kept building around the clock. Checked in Play Mode: 10 h away filled the chest; a whole small hut was built away;
EditMode tests passed. Away numbers are first guesses - tune after the playtest.

**Update 2026-12-19 (end of day):** village tier 1 (VILLAGE_PLAN V2-V11) is committed and pushed (f0ed9a79 + 66b9e823),
demo build 1.2.8 (`Builds/NAV_v1.2.8_Demo` + zip). **Next (2026-12-20):** the developer plays 1.2.8 by hand (village from the
chief's seat to a built house, four trades, shut gates against wolves, console/carpenter/campfire fixes in the editor or
build); then fixes from that playtest. Waiting on the developer: real sounds (`SOUNDS_v0.1.md`). Left: catch-up work for
far residents; a "the village has grown" moment in the demo finale; village circle on the map (deferred by the developer);
village level / trade balance. Smoke test of the 1.2.8 build not run.

**Update 2026-12-18 (village V5):** dialogues + quests foundation done (NAV.Story assembly, StoryState, dialogue window, journal L, ! / ? marks, test quest Q_BringWood; Change Log 2026-12-18). Next: V6 meetings in the world + invitation.

**Update 2026-12-11 (village):** VILLAGE_PLAN_v0.2 started - foundation done (chief's seat, fence + gates, save, console; Change Log
2026-12-11 "Village: foundation"). Open: village in the demo or not (plan 10.1). Quest-journal key = L (developer 2026-12-11; J is Skills). Next by the plan:
V2 saplings + tree growth DONE 2026-12-12; V4 residents IN PROGRESS (see Change Log 2026-12-12 "Village residents V4" - OPEN list), then V5 dialogues.

**Update 2026-12-04:** Photon cut out (code archived in `ProjectTitle/Archive/Network`), `_Recovery`/`Screenshots` removed, **season core done** (`World/Seasons`, see Change Log 2026-12-04). **Leshy winter sleep (N6), Leshy two forms, season-change message (N7; no season in the HUD by decision), snow (N4) done.** Deep snow with tracks (SnowVolume) and winter arriving with a snowfall done too. Next: stage 1b wave 2 - season light/sky/grass and terrain plants in winter (N5); then the foliage shader + birch proof (needs the developer's birch model).

**Update 2026-11-30:** plans now include **Seasons in the Steam demo** (`STEAM_DEMO_PLAN.md` stage 1b - the biggest
remaining demo item: foliage, snow, weather, Leshy hibernation) and **Settlements for the full game** (GDD §19,
roadmap Phase 14b). Nothing implemented yet; the older notes below are still the code state. **Work order for stage 1b:** season core -> (in parallel) bed + sleep + respawn at the bed, Leshy seasonal window, snow + weather weights, season light/sky, grass tint, HUD/hints; the developer supplies the birch proof model (TREE_PRODUCTION_PLAN §9) -> foliage shader + birch proof -> other species -> validation + perf. See the table in `STEAM_DEMO_PLAN.md` stage 1b.

**Where we stopped - 2026-11-12 night (read this first).** Working toward the first Steam demo -
`STEAM_DEMO_PLAN.md`. Commit 5b6b77a holds the plan, the demo limits and the 2026-11-10 batch. **Uncommitted**
since then: far biomes off in the demo, NAV > Demo > Validate Demo Progression (OK), gravestones saved,
stack traces off for Log/Warning in builds, `Scripts/Dev/BuildSmokeTest.cs` (0 fails in `Builds/SmokeTest`).
Demo mode is **off** in the project (NAV > Demo > Demo Mode). Screenshots of the demo state were taken
(Temp/Tour, not kept). Open choice for the developer: commit, then either profile the ~65 ms hitch every
~90 m of travel (Development Build + Profiler) or start stage 3 (onboarding hints, RU/EN, tier 1-2 visuals).
Noticed on the screenshots: the camera passes into tree crowns (only trunks stop it); the main menu has no
background. Still theirs to do: make the GitHub repo private, new Photon AppId.

**Earlier - 2026-10-25.** Done in the last session (details in the
Change Log entries of 2026-10-25): hybrid world radius 15 km in the game (terrain tiles around the
player; core 0-3%, archipelago 3-80% with big mountain islands, ocean 80-100%; forest copses 1:3 in the
plains band; POIs with placeholder prefabs), real water (Gerstner waves shared by shader and physics,
LOD ocean mesh, sea state by weather, boats/swimming/floating items on the waves). All of it is
**uncommitted** - the developer tests in the game first. WorldGenerationVersion is 10.

**Tier 4 - the Swamp, part 1 done (2026-10-25, uncommitted, WorldGenerationVersion 11):** dead
trees, sunken logs -> Bog Wood, reeds, hummocks, fog/sound, bog iron only here, Bog Lurker with a
poisonous bite (PlayerPoison). Bow and arrows, iron hinges, Iron-Bound Gate, Stake Trap, Antidote and the boss 4 slot done the same
day - **tier 4 is complete** (placeholder models; the boss is not designed).

**Tier 5 - the Mountains done (2026-10-25, uncommitted, WorldGenerationVersion 13):** cold
(PlayerCold, HeatSource, warmth on armour), Snowy Peaks above 175 m, silver ore -> Smelting Furnace ->
silver tools/weapons/armour (x1.5 vs the unclean), Snow Leopard -> Fur -> Loom -> Fur Hood / Fur Cloak
(new Cloak slot), boss 5 slot, spawn only in the starting biome. Not done: rockfalls, the boss, real
models. **Next:** the developer's playtest of tiers 4-5, then tier 6 (PROGRESSION_TIERS_v0.1.md).

**Tier 6 - the Black Forest done (2026-11-06, uncommitted, WorldGenerationVersion 14):** its own climate band (0.5-0.6 of
the radius, between the dense forest and the sea islands), eternal dusk (biome twilight dims the daylight), bog oaks (black
steel axe) and their deadfall (silver axe) -> bog oak charcoal, black ore -> black iron -> black steel at the Forge level 6
(Quench Tub), Carved Table (Workbench 5) and the bog-oak set (wall, pillar, arch, tent roof, black gate), black steel tools,
9 weapons and armour 7/12/7, the Volkolak (нечисть) and its cloak, boss 6 slot. Placeholder models. Not done: watchtowers and
terem pieces beyond these five, the boss. **Next:** the developer's playtest of tiers 4-6 (and the new hero), then tier 7
(the Wild Field) or the Stage D boss framework.
Other open items: Stage A playthrough by the developer; Stage D boss framework on one placeholder
boss; wood porch for tier 1; sky polish; new Slavic creatures.

**Status as of 2026-10-18 (it supersedes the
2026-10-15 status below).** Phases 0--8 are essentially done; every step of
the Vertical Slice loop exists in `WorldGenTest`. The agreed order of work
from here is in `DEVELOPMENT_ROADMAP_v0.1.md`, "Production Order from here":

1.  **Stage A - close the Vertical Slice (next):** damage feedback (hit
    reaction/stagger, hit VFX, placeholder sounds), storage chest +
    container save, save versioning, then the developer's full Phase 12
    playthrough and fixes from it.
2.  **Stage B - creatures:** real boar/wolf models and animations,
    line-of-sight perception, wolf packs, night creatures, spawning by
    biome/time, loot (hide/bone/fangs - feeds weapon recipes), a couple of
    new Slavic-setting creatures. **Early visuals** (hit/gather VFX,
    post-processing, forest vegetation, Birch grove) run in parallel with
    Stages A--B.
3.  **Stage C - resources and progression tiers 1--2:** ores/smelter,
    workbench tiers, armor, recipes + real stats for the pack weapons, then
    delete the temporary weapon racks.
4.  **Stage D - bosses (Phase 14):** framework proven on one placeholder
    boss (altar, ritual items, arena, phases, reward, tier unlock); real
    bosses only once the developer designs them (Boss Status: NOT
    FINALIZED).
5.  **Final visuals** (Phase 13/16, after Stage C): decide the asset
    strategy first, then sky polish, atmosphere, final models/VFX.

**Status as of 2026-10-15 (older - the history below is a
chronological log and its last paragraph is no longer the current
state).** The real game scene is `WorldGenTest` (MainMenu -> Create
World/Load -> WorldGenTest); `SampleScene` is a sandbox only. The
Gravestone/Recover increment is CONFIRMED. The 2026-10-15 audit (see
Change Log) closed the gaps that kept the game scene itself from
supporting the Vertical Slice loop: placeable workbench, creatures
spawned by world generation, Raw Meat world prefab, and the
interaction-ray fix. **Eat** (the last Vertical Slice gap) was added
later the same day: Campfire -> cook Raw Meat -> eat Cooked Meat
(RMB in Inventory) -> temporary max HP/stamina + HP regen, saved with
the game. Every step of `Spawn -> Gather -> Build -> Craft -> Explore
-> Fight -> Eat -> Die -> Recover -> Save -> Reload` now exists in
`WorldGenTest` - next is a full manual Phase 12 playthrough by the
developer, then the rest of Phase 10 - **day/night and weather are done (2026-10-15) - Phase 10 is complete** (placeholder audio). Safe player spawn + saved resource depletion also done (2026-10-15). Equipment + tool gating done too (2026-10-15). Next candidates: better placeholder icons (developer feedback), storage chest, combat feedback, save versioning, armor. All items
and building pieces have placeholder icons (`Art/Icons`, regenerate
with `Tools/make_icons.py`). Unity MCP: the project has `.mcp.json`
(`unityMCP`, MCP For Unity 10.2.0, bridge on port 6400) - a Claude
session must be *started* in this folder for it to load.

Player Foundation is complete and verified end-to-end, including the
interaction system and its range fix. "Animation placeholders" is the
one Phase 1 checklist item left undone --- deferred, since there is no
character model/Animator in the project yet; revisit once a placeholder
mesh exists.

Items Foundation increment 1 (ItemDefinition, ItemCategory, ItemStack) is
confirmed working (developer verified "[ItemStackSanityChecks] All checks
passed." with no compiler errors).

Inventory (Scripts/Gameplay/Inventory: `Inventory` + `PlayerInventory`) and
Item pickup (`ItemPickup` + the placeholder Wood.asset) have both been
added on top of it. Inventory is confirmed correct by its own editor
utility (InventorySanityChecks). ItemPickup is now CONFIRMED as well ---
developer wired `PlayerInventory` onto Player and a `TestPickup_Wood`
sphere (`ItemPickup` + Wood.asset) in SampleScene per the Step 7
instructions and confirmed the pickup playtest works end-to-end.

Next: Inventory UI. This needs a decision this project hasn't made yet
--- uGUI (Canvas) vs. UI Toolkit --- so it should be raised with the
developer rather than picked unilaterally before starting that
increment.

Developer chose **UI Toolkit**. `InventoryUIController` (Scripts/UI, the
folder ARCHITECTURE_v0.1.md already names) has been added: it observes
`PlayerInventory`/`Inventory.Changed` (UI observes gameplay state, per
ARCHITECTURE_v0.1.md) and renders a fixed grid of slot elements (icon +
quantity) built from `InventoryPanel.uxml`/`.uss` (same folder). Panel
visibility is driven by a new `ToggleInventory` input action (Player
map, bound to `I` / gamepad Select) added to
`InputSystem_Actions.inputactions`, exposed as
`PlayerInputHandler.ToggleInventoryPerformed`. Opening the panel also
unlocks/shows the cursor (and re-locks/hides it on close) directly via
`Cursor.lockState`/`Cursor.visible` --- safe because
`ThirdPersonCameraController` only touches those in its own
OnEnable/OnDisable, not every frame, so there's no per-frame fight over
cursor state.

CONFIRMED --- developer created the Panel Settings asset and the
InventoryUI GameObject (UIDocument + InventoryUIController) and
verified the toggle/pickup/close flow described in
UNITY_SETUP_NEXT_STEPS.md Step 8.

Playtest feedback (round 1): with input not suspended, the camera kept
reacting to mouse movement while the panel was open (the developer's
mouse naturally moves toward the panel, which
`ThirdPersonCameraController` was still reading as look input every
frame). Fixed by adding `PlayerInputHandler.MenuOpen`
(+`SetMenuOpen`) --- initially this suspended Move/Look/Sprint/Jump/
Interact all together.

Playtest feedback (round 2): developer wants to keep walking around
while the inventory panel is open (only the camera should freeze).
Narrowed `MenuOpen`'s effect: Move keeps reading normally always;
Look reads zero while `MenuOpen` (camera stays still); Sprint/Jump/
Interact stay suppressed while `MenuOpen` (sprint stays off deliberately
--- untested/unrequested to allow running with the panel open, revisit
if asked). `InventoryUIController.SetVisible` calls
`SetMenuOpen(visible)` alongside the cursor lock toggle. This is the
funnel all player input already passes through, so
`ThirdPersonCameraController`/`PlayerMotor`/`PlayerInteractor` needed
no changes and still don't know the inventory UI exists.

Items Foundation / Inventory / Inventory UI together close out the
"Items" and "Inventory" stages of the Core Rule's development order.
Next stage: **Gathering**.

Gathering increment 1 has been added: `ResourceNodeDefinition`
(ScriptableObject: drop item, amount per hit, hits to deplete) and
`ResourceNode` (Scripts/Gameplay/Items, IInteractable, same pattern as
ItemPickup) --- each Interact() call is one "hit" that adds
`AmountPerHit` of the drop item straight to the interactor's
PlayerInventory and decrements a hit counter; the node shrinks a little
each hit as cheap placeholder feedback and destroys itself when
depleted. Deliberately out of scope for this increment (explicit
Gathering roadmap items, deferred): tool/axe/pickaxe requirements (no
Equipment system exists yet - that's a later roadmap phase), resource
persistence/respawn (needs the Save system), and real gathering
VFX/audio (see "Not Yet Decided" - final audio/music).

CONFIRMED --- developer created `TreeWoodNode.asset` (Drop Item: Wood,
Amount Per Hit: 1, Hits To Deplete: 3) and `TestResourceNode_Tree` in
SampleScene (`ResourceNode` wired to `TreeWoodNode`), saved the scene,
and verified the gather/deplete/pickup flow from
UNITY_SETUP_NEXT_STEPS.md Step 9.

Developer asked for more resource node content on the same system
(content, not a new architecture). Added a second resource: an
ItemDefinition and a ResourceNodeDefinition, hand-authored directly
(same approach used for Wood.asset originally) reusing the
already-known script GUIDs, so no new code/logic.

CONFIRMED --- developer built this step themselves rather than
following the Step 10 instructions literally, and renamed the assets
along the way (an improvement: the node you hit is now named after
the material you're mining, and the item it drops is named after the
mineable chunk you carry away). Current names: item
`ScriptableObjects/Items/Rock.asset` (id `Rock`, stack size 20, weight
5) dropped by node definition `Scripts/Gameplay/Items/StoneRockNode.asset`
(display name "Stone", Amount Per Hit 1, Hits To Deplete 10), placed
in SampleScene as `TestResourceNode_Stone`. Gathering increment 1 is
now fully confirmed end-to-end with two working resources (Wood, Stone/Rock).

Gathering (per the Core Rule's development order) is demonstrably
functional; moved on to the next stage: **Crafting**.

Crafting increment 1: added `RecipeDefinition` (ScriptableObject:
ingredient list of item+amount pairs, output item + amount, plus
`CanCraft`/`TryCraft` logic that checks/consumes ingredients from an
`Inventory` and adds the output) and `RecipeIngredient` (a plain
serializable item+amount pair nested inside a recipe's ingredient
list) in a new `Scripts/Gameplay/Crafting/` folder (already existed as
an empty placeholder from the original ARCHITECTURE_v0.1.md folder
skeleton). Added `PlayerCrafting` (Scripts/Gameplay/Crafting), a thin
MonoBehaviour mirroring PlayerInventory: holds a fixed serialized list
of known `RecipeDefinition`s (no unlock/discovery system yet --- see
"Recipe unlock structure" in DEVELOPMENT_ROADMAP_v0.1.md Phase 4,
explicitly deferred, same reasoning as ResourceNode's deferred tool
requirement) and a `TryCraft(recipe)` method. No workbench requirement
yet either (Workbench is its own later roadmap stage) --- this
increment is "craft anywhere" by design, matching the Core Rule's
"only move to the next system after the current one is functional"
philosophy (Crafting itself needs to work before gating it behind a
Workbench makes sense to build).

Added a UI Toolkit crafting panel, following the same pattern as the
Inventory UI: `Scripts/UI/CraftingUIController.cs` +
`CraftingPanel.uxml`/`.uss`, toggled by a new `ToggleCrafting` input
action (`K` key / gamepad West button) added to
`InputSystem_Actions.inputactions`. Lists each known recipe with its
ingredient cost (shown as "have/need" per ingredient) and a Craft
button, disabled when the player can't currently afford it; refreshes
automatically off `Inventory.Changed` (same observation pattern as
InventoryUIController) so affordability updates live as items are
gathered/consumed.

Since Inventory and Crafting are both full-screen modal panels drawn
the same way, opening either now closes the other (each controller
holds an optional reference to the other and calls its new `Hide()`
method). This required one small preserving refactor:
`PlayerInputHandler.MenuOpen` changed from a single bool to an
internal request count (`SetMenuOpen(bool)` keeps its exact same
signature/behavior for existing callers) so that two panels closing
each other in sequence can't clobber the "is any modal open" state ---
documented in the property's own doc comment.

Placeholder test content (final recipes are explicitly "Not Yet
Decided"): `ScriptableObjects/Items/StoneAxe.asset` (ItemDefinition,
Tool category) and `ScriptableObjects/Recipes/StoneAxeRecipe.asset`
(RecipeDefinition: 3x Wood + 2x Rock -> 1x Stone Axe), both
hand-authored directly the same way Wood/Rock were. Added
`Scripts/Editor/CraftingSanityChecks.cs` (same editor-utility pattern
as ItemStackSanityChecks/InventorySanityChecks) to verify
RecipeDefinition's CanCraft/TryCraft math on every recompile.

CONFIRMED --- developer added `PlayerCrafting` to Player (with
StoneAxeRecipe assigned as a known recipe), created the Panel Settings
+ UIDocument for the crafting panel, cross-wired the two panel
controllers, and verified the Step 11 playtest (craft Stone Axe, panels
closing each other, live affordability). Crafting increment 1 is now
confirmed end-to-end.

Developer feedback (5-part request, delivered as one increment since
all five touch the same inventory/UI/player-movement surface):
1. Inventory and Crafting panels should no longer be full-screen modals
that close each other --- both should be able to stay open at once,
anchored to opposite sides of the screen, without covering the player.
2. Drag-and-drop (LMB) to move/swap items between inventory slots.
3. Per-item weight (kg) with a total carry-weight cap on the inventory,
shown in the panel; going over the cap should slow movement and drain
stamina. 4. Dragging an item out of the inventory panel onto the game
world should drop it. 5. Dropped/world items should have physics (fall
under gravity, collide) rather than floating in place.

Implemented:
- `Inventory` (Scripts/Gameplay/Inventory): added `MaxWeight`/
  `TotalWeight`/`IsOverloaded`, a weight-aware `AddItem` (amount is
  clamped to whatever still fits under MaxWeight before the existing
  stack-filling logic runs; weightless items or an unlimited inventory
  --- MaxWeight <= 0, the default for the two- and five-slot
  inventories the sanity-check editor utilities construct --- are
  never blocked this way, so the pre-existing tests kept working
  unchanged), plus two new slot-index-based operations for drag/drop:
  `MoveSlot` (move into an empty slot, merge onto a same-item stack, or
  swap with a different-item stack) and `RemoveFromSlot` (remove from
  one specific slot, unlike `RemoveItem`'s by-definition search across
  every slot). `ItemStack` gained a `Swap` helper backing the swap
  case.
- `PlayerInventory`: new `_maxWeight` (default 400) passed into its
  `Inventory`; new `DropItem(slotIndex, amount)` that removes from a
  slot and spawns the item into the world via a new
  `ItemDefinition.WorldPrefab` field (a prefab carrying an
  `ItemPickup`) --- fails loudly with a clear Debug.LogError (per
  CLAUDE.md's Error Handling rule) if a definition has no WorldPrefab
  assigned, rather than silently doing nothing. This is a gameplay
  action, so it lives on `PlayerInventory`, not in the UI layer that
  triggers it.
- `ItemPickup`: now `[RequireComponent(typeof(Rigidbody))]` --- every
  pickup, hand-placed or spawned, has real physics; mass comes from
  `ItemDefinition.Weight`. Added `Configure(definition, quantity)` so a
  freshly-instantiated generic WorldPrefab can be assigned its item at
  runtime (hand-placed pickups in the scene still just use the
  Inspector fields directly and never call this).
- `PlayerMovementStats`/`PlayerStaminaStats`: added
  `OverloadSpeedMultiplier` (default 0.5) and `OverloadDrainPerSecond`
  (default 5/sec). `PlayerStamina.TickSprint` gained an `isOverloaded`
  parameter. `PlayerMotor` now takes a required `PlayerInventory`
  reference, reads `Inventory.IsOverloaded` once per frame, and applies
  `OverloadSpeedMultiplier` on top of walk speed; exposed as
  `PlayerMotor.IsOverloaded` and added to `PlayerDebugHud`'s Weight line
  for verification.
- Refinement (playtest feedback): overloaded stamina drain originally
  applied even standing still, and sprint speed still stacked with the
  overload penalty instead of being disabled outright. `TickSprint` now
  forces `sprinting` false whenever `isOverloaded` (Shift no longer
  speeds up an overloaded character at all - overload movement is
  walk-only, matching `OverloadSpeedMultiplier` at its face value
  instead of a sprint speed on top of it) and only applies
  `OverloadDrainPerSecond` while `isMoving` is also true; standing still
  overloaded now regenerates stamina normally instead of draining it.
- UI repositioning: `InventoryPanel.uss`/`CraftingPanel.uss` changed
  from full-screen dimmed overlays (centered, mutually exclusive) to
  small anchored panels (inventory left, crafting right) sized to their
  content, so both can be visible together without covering the
  player. Vertically centered on the screen (not pinned near the top) -
  developer's first screenshot showed the inventory panel overlapping
  `PlayerDebugHud`'s fixed top-left readout box; each root now spans
  the full viewport height with `justify-content: center` instead of a
  fixed `top` offset, well clear of the HUD regardless of resolution.
  Since both can now be open simultaneously,
  `InventoryUIController`/`CraftingUIController` no longer hide each
  other on open (the `_craftingPanel`/`_inventoryPanel` cross-reference
  fields and their `Hide()` calls were removed) --- `Hide()` itself
  stays as a public method for possible future callers (e.g. a future
  "close all UI" action).
- Fix required by the above: both panels used to set
  `Cursor.lockState`/`Cursor.visible` directly in their own
  `SetVisible`, which was safe only because at most one panel could
  ever be open. With both open at once, whichever panel happened to
  close *first* would incorrectly re-lock the cursor while the other
  panel was still open and needed it free. Moved cursor lock/visibility
  into `PlayerInputHandler.SetMenuOpen` itself, driven by transitions
  of its existing open-panel request count (0 -> >0 unlocks, >0 -> 0
  locks) --- the two UI controllers now just call `SetMenuOpen`, no
  longer touch `Cursor` at all.
- `InventoryUIController`: added LMB drag-and-drop using UI Toolkit
  pointer events (`PointerDownEvent`/`PointerMoveEvent`/
  `PointerUpEvent` with `CapturePointer`, matching the standard UI
  Toolkit runtime drag pattern) --- a floating icon ("ghost") follows
  the cursor during a drag; on release, `panel.Pick(...)` finds the
  real element under the cursor (independent of pointer capture) to
  decide the outcome: onto another slot -> `Inventory.MoveSlot`,
  outside the panel bounds entirely -> `PlayerInventory.DropItem` for
  the whole stack (partial-stack drop is a possible future refinement,
  not implemented), anywhere else inside the panel -> cancels. Added a
  weight readout (`Weight: X/Y kg`, `(OVERLOADED)` when applicable) to
  `InventoryPanel.uxml`/`.uss`.
- Added `Prefabs/` content (developer-authored in the Editor, not
  hand-written like the ScriptableObject assets): a single generic
  `ItemPickup_Generic` prefab (any Collider + the now-required
  Rigidbody + `ItemPickup`) reused as the `WorldPrefab` for every
  existing item (Wood/Rock/StoneAxe) --- items don't have distinct 3D
  meshes yet (only a 2D `Icon` sprite for UI), so one shared placeholder
  visual is the right amount of investment for this increment; distinct
  per-item WorldPrefabs are a drop-in future upgrade (swap the
  reference, no code change) once real meshes exist.
- Extended `InventorySanityChecks.cs` with new checks for `MoveSlot`
  (move into empty, swap different items, self no-op, exact-fit merge),
  `RemoveFromSlot` (returns definition/removed count, no-op on an empty
  slot), and weight-limited `AddItem` (partial block, exact-cap
  overload detection) --- same editor-utility pattern as before, still
  logs `[InventorySanityChecks] All checks passed.`.

CONFIRMED --- developer wired `PlayerMotor.Inventory`, created the
`ItemPickup_Generic` prefab and assigned it as `WorldPrefab` on
Wood/Rock/StoneAxe, repositioned both panels to stay clear of
`PlayerDebugHud` (screenshot feedback, see below), and verified the
full Step 12 playtest end-to-end (simultaneous panels, cursor behavior
across independent open/close, drag-to-move, drag-to-drop, overload
speed/stamina behavior including the movement-gated drain and
sprint-block refinement). This closes out the 5-part Inventory/Crafting
UX request.

Inventory/Crafting UX (panels + drag-and-drop + weight + item dropping
+ item physics) is now demonstrably functional end-to-end. Per the Core
Rule's development order
(Foundation -> Player -> Interaction -> Items -> Inventory -> Gathering
-> Crafting -> Workbench -> ...), the next stage is **Workbench**
(`DEVELOPMENT_ROADMAP_v0.1.md` Phase 4: Workbench object/placement,
Workbench levels, and gating existing recipes behind proximity to one -
recipe unlock structure is explicitly deferred further, same as
before).

Workbench increment 1: added `WorkbenchDefinition`
(Scripts/Gameplay/Crafting, ScriptableObject: display name, `Tier`,
`Range`) and `Workbench` (same folder - a workbench is crafting-gating
data/behavior, not a distinct architectural layer, same reasoning
ResourceNode/ItemPickup shared the Items folder). Unlike
ItemPickup/ResourceNode, `Workbench` is proximity-based, not a raycast
`IInteractable`: it drives a trigger `SphereCollider` sized from
`WorkbenchDefinition.Range` and registers/unregisters itself with
`PlayerCrafting` on `OnTriggerEnter`/`OnTriggerExit` - cheap (physics-
driven, not a per-frame distance scan) and correct even though the
Player has a `CharacterController` rather than a `Rigidbody`, since
`CharacterController` itself derives from `Collider` and raises trigger
events like any other collider.

`RecipeDefinition` gained `RequiredWorkbenchTier` (default 0 -
craftable anywhere, so every pre-existing recipe's behavior is
unchanged unless explicitly set otherwise) and `CanCraft`/`TryCraft`
both now take an `availableWorkbenchTier` parameter, checked before
ingredients. `PlayerCrafting` tracks the highest tier among all
currently-overlapping Workbenches as `NearbyWorkbenchTier` (0 if none),
exposes a `NearbyWorkbenchChanged` event, and passes its tier into
`TryCraft`. `CraftingUIController` passes the same tier into
`CanCraft` for the Craft button's enabled state, and - for any recipe
with `RequiredWorkbenchTier > 0` - shows a `Requires Workbench
(Tier N)` line per row (green when satisfied, red when not), refreshed
both on `Inventory.Changed` (already wired) and the new
`NearbyWorkbenchChanged`.

Placeholder content (mirrors the Wood/Rock/StoneAxeRecipe pattern -
final workbench tiers/recipes are still "Not Yet Decided"):
`ScriptableObjects/Workbenches/BasicWorkbench.asset` (Tier 1, Range 4).
`StoneAxeRecipe.asset` now sets `_requiredWorkbenchTier: 1`, so
crafting a Stone Axe demonstrates the gating directly instead of
needing brand-new unverified content to prove the feature works.

Extended `CraftingSanityChecks.cs` with tier-gating coverage (blocked
below the required tier, allowed at/above it, independent of whether
ingredients are otherwise satisfied) and updated every existing
`CanCraft`/`TryCraft` call site (editor checks, `PlayerCrafting`,
`CraftingUIController`) for the new parameter. Added an optional
`PlayerCrafting` reference to `PlayerDebugHud` showing `Workbench:
Tier N nearby` / `Workbench: none nearby` for verification.

CONFIRMED --- developer created `TestWorkbench_Basic` in SampleScene
and verified the full Step 13 playtest (Craft button/requirement line
toggling correctly with proximity to the workbench).

Developer feedback (screenshot reference, a Valheim-style crafting
screen): the crafting panel's flat list-of-rows layout should become a
two-column layout instead - a scrollable list of known recipes on the
left, and the selected recipe's icon/name/description/stats/ingredients
/Craft button on the right.

Reworked `Scripts/UI/CraftingPanel.uxml`/`.uss`/`CraftingUIController.cs`
accordingly (pure UI reskin, no gameplay/data changes - `RecipeDefinition`
/`Inventory`/`PlayerCrafting` are untouched). Left column: a
`ui:ScrollView` of clickable recipe entries (icon + name), the first
known recipe auto-selected on open, selected entry highlighted, entries
whose recipe currently can't be crafted dimmed. Right column: large
icon, title, the output `ItemDefinition.Description`, a small stats
block, the `Requires Workbench (Tier N)` line (moved from its old
per-row spot, same green/red logic), an ingredients row (icon + "have
/need" per ingredient, red when short), and one large Craft button
acting on whichever recipe is currently selected. Panel widened
(560px) and given a fixed-height two-column body to fit the layout.

The stats block intentionally only shows **Weight** - the only stat
`ItemDefinition` actually has right now. Valheim-style
Durability/Slash/Block/Parry/Knockback/etc from the reference
screenshot are not fabricated as placeholder numbers; they belong to
the future Equipment/Combat systems, and "Final weapons and armor
balance" is explicitly listed as Not Yet Decided. The stats block is
written to extend easily (`AddStatRow(label, value)`) once real
combat/tool stats exist on `ItemDefinition`.

CONFIRMED --- developer verified the two-column crafting UI in Play
mode (also asked for, and got, a visual divider border between the
recipe list and detail columns - `.crafting-sidebar` gained a
`border-right`/`padding-right`, pure USS, no code change).

Workbench increment 1 (data, proximity gating, UI) is now fully
confirmed end-to-end. Per the Core Rule's development order, the next
stage would be **Building** (`DEVELOPMENT_ROADMAP_v0.1.md` Phase 5) -
but the developer explicitly asked to pause here rather than start it
now. Wait for the developer to say go before beginning Building work.

Developer said go. Building increment 1: added `BuildingPieceDefinition`
(Scripts/Gameplay/Building, ScriptableObject: display name, icon, cost
- reuses `RecipeIngredient` from Crafting rather than a new item+amount
type, since it's the same concept - and a `Prefab` used for both the
ghost preview and the real placed piece) and `BuildingPiece` (same
folder, `IInteractable` marker on a placed piece: E demolishes it, no
resource refund yet - explicitly deferred, same style as ResourceNode's
deferred tool requirement). Added `PlayerBuilding` (same folder,
mirrors PlayerCrafting: fixed serialized list of known pieces, no
unlock system yet) which owns build mode: on `ToggleBuild` it spawns a
ghost (an inactive-collider, kinematic-Rigidbody clone of the selected
piece's own `Prefab` - not a separate ghost asset) that follows the
camera's aim raycast each frame, tinted with a shared valid/invalid
material based on whether the raycast hit within range (`IsPlacementValid`)
and whether the piece is affordable (`CanAffordSelected`).
`RotatePiece` adds a fixed yaw step to the ghost; `Next`/`Previous`
(pre-existing unused actions from the input template) cycle the
selected known piece and respawn the ghost for it. Placing
(`Attack`/LMB, also a pre-existing unused action) pays the cost via
`Inventory.RemoveItem` and instantiates a fresh real piece at the
ghost's transform, `Configure()`d with its definition; build mode stays
active afterward so multiple pieces can be placed in a row (matches
survival-game convention, e.g. Valheim) - ToggleBuild again exits.

Reused three previously-unused actions from the input system template
instead of adding redundant new ones: `Attack` (LMB) now doubles as
"place ghost" while build mode is active - the same button Combat will
later use for melee attacks, matching how a game's primary click does
whatever the currently equipped tool/mode says it does; `Next`/`Previous`
(`2`/`1` keys) cycle the selected building piece. Two new actions were
added to `InputSystem_Actions.inputactions`: `ToggleBuild` (`B` key /
gamepad right shoulder) and `RotatePiece` (`R` key / gamepad left
shoulder). `PlayerInputHandler` exposes all five as events
(`AttackPerformed`, `ToggleBuildPerformed`, `RotatePiecePerformed`,
`CycleNextPerformed`, `CyclePreviousPerformed`); `Attack`/`RotatePiece`/
`CycleNext`/`CyclePrevious` are suppressed while `MenuOpen` (same
treatment as Jump/Interact); `ToggleBuild` is not suppressed (same
treatment as ToggleInventory/ToggleCrafting - a toggle should always be
able to fire).

Deliberately out of scope for this increment (explicit Roadmap Phase 5
items, deferred): **Snapping** (pieces don't snap to each other/a grid
yet - placement is a free raycast hit point), **Save building state**
(needs the Save system, not started), and **Basic structural
validation** (no overlap-with-other-objects check, no support/stability
check - "Placement validation" in this increment means only "the aim
ray hit something within `_maxPlacementDistance`"). No dedicated
Building UI panel either - piece selection/cost/validity is shown via
`PlayerDebugHud`'s new `Build: ...` line only, matching how Gathering
increment 1 shipped without its own UI.

Placeholder content (final building pieces are "Not Yet Decided", same
status as recipes/resources): developer created two
`BuildingPieceDefinition` assets and their Cube-based prefabs
(`Prefabs/Build/WoodWall.prefab`, `WoodFoundation.prefab`), two ghost
materials, and added `PlayerBuilding` to Player - Step 14 confirmed.

Building increment 2 (developer feedback from playtesting increment 1):
pieces were sinking halfway into the ground (position anchored on a
piece's center, not its bottom) and reach felt short (8m). Fixed the
ground anchor and raised reach to 15m. Added basic Valheim-style
snapping - `BuildingSnapPoint` marker children (hand-placed per prefab)
plus `PlayerBuilding.TryApplySnap` pull a nearby ghost's position *and*
rotation onto a placed piece's matching point (e.g. a wall lies flush
along whichever foundation edge it's brought close to, two foundations
end up parallel). One real bug hit along the way: the ground-anchor fix
initially silently no-offed itself because its bounds were read from an
already-disabled `Collider` (collapses to zero) - fixed by reading
`Renderer.bounds` before disabling anything. Step 15 (snap point
authoring) and Step 16 (per-point rotation for the two side-facing
foundation points) are both developer-confirmed; snapping now aligns
position and rotation correctly.

Building increment 2 works end-to-end, but per the developer's explicit
request it is **not** being marked "done" the way Workbench was - see
the "Technical Debt" section near the top of this file for the full
list of known gaps (snapping has no socket-type system and is entirely
hand-authored, no structural validation, no save/load, no demolish
refund, no dedicated UI). Per the Core Rule's development order, the
next stage would be **Combat** (Phase 7) - not started, waiting for the
developer to say go, same pause pattern as before Building itself
started.

Developer asked for a real gameplay HUD (UI Toolkit, same "HTML-like"
approach as Inventory/Crafting) rather than continuing to rely on
`PlayerDebugHud`'s `OnGUI` readout for this: an HP bar, a 6-slot
hotbar, and a stamina bar that only appears while stamina is actually
being spent. This isn't a roadmap stage on its own - it's presentation
work layered on existing (Stamina, Inventory) and new-but-minimal
(Health) gameplay state, done because the developer asked for it now
rather than waiting for a later "Polish" phase.

Added `PlayerHealthStats` + `PlayerHealth` (Scripts/Gameplay/Player) -
intentionally minimal (current/max HP, `TakeDamage`/`Heal`, a `Changed`
event) purely to give the new HP bar something real to bind to; see the
"Technical Debt" note above - this is *not* Phase 6's "Health" system,
no regen/food/death yet. `PlayerStamina` gained `IsDraining` (true only
on a frame that's actually spending stamina - sprinting or the passive
overload drain - false while idle/walking/regenerating), computed
alongside its existing sprinting bool in `TickSprint`.

Added `PlayerHudController` + `PlayerHud.uxml`/`.uss` (Scripts/UI),
following the same UIDocument-per-controller pattern as
InventoryUIController/CraftingUIController, but always-visible (no
`ToggleX` action, no `MenuOpen` interaction - unlike Inventory/Crafting
this isn't a togglable panel). Layout is absolutely positioned within
one `hud-root`, each anchored 24px off its edge (matching the
Inventory/Crafting panels' existing 24px-from-edge convention, i.e.
"near the corner, not flush against it"): hotbar top-left (horizontal,
6 slots - matches `InventoryPanel`'s per-row column count, so the
hotbar's width lines up with the inventory grid's, at the developer's
request - read-only mirror of `PlayerInventory.Inventory`'s first 6
slots; reuses the existing slot data/rendering rather than a separate
hotbar container, so dragging an item into one of those 6 slots in the
main Inventory panel makes it appear here automatically), HP bottom-left
(vertical fill bar, bottom-anchored), stamina bottom-center (horizontal
fill bar, same 24px bottom offset as HP - "the same level" - centered
via `left: 50%` + a fixed negative `margin-left`). Health/hotbar refresh
on their respective `Changed` events; stamina has no such event (it
drains/regens continuously) so it's polled once per `Update`, same
approach `PlayerDebugHud` already uses for the same field - display
toggles `Flex`/`None` off `PlayerStamina.IsDraining` directly, so the
bar is invisible whenever nothing is being spent, exactly as requested.
No hotbar slot selection/quick-use yet - that needs an Equipment/item-
use system that doesn't exist (Phase 2's "Equipment slots" and Phase
4's "Basic tools" are both still unchecked); this increment is display-
only, matching the request ("быстрый инвентарь" as a visible bar, not
an activation system).

NOT YET CONFIRMED --- needs a `PlayerHealthStats` asset, `PlayerHealth`
added to Player, and a Panel Settings + UIDocument for the new HUD
(reusing the existing `NAV_PanelSettings.asset`); see
`UNITY_SETUP_NEXT_STEPS.md` Step 17.

Developer confirmed Step 17 works. Follow-up feedback: the stamina bar
should stay visible until stamina is *fully* restored (not just while
`IsDraining`), and should fade rather than snap away. Changed
`PlayerHudController.RefreshStamina` to base visibility on "not at max"
instead of `IsDraining`, and switched from toggling `style.display`
(binary, can't be animated) to animating `style.opacity` - the actual
fade is a USS `transition-property: opacity` on `.stamina-bar`
(`PlayerHud.uss`), not code-driven interpolation. No Editor
reconfiguration needed, code/USS only; see the addendum to
UNITY_SETUP_NEXT_STEPS.md Step 17.

Developer asked for a loading screen and main menu. Same category as the
HUD work above - presentation layered on top of what exists, not a
roadmap stage - done now because asked for, not deferred to a future
"Polish" phase.

Added `Assets/NAV/Scripts/Core/SceneLoader.cs`: the project's first
Core-layer script. Drives `SceneManager.LoadSceneAsync` for a scene by
name, reports `0..1` progress via a plain event (no UI dependency,
matches ARCHITECTURE_v0.1.md's "UI observes state" rule generalized to
Core), and enforces a small minimum display duration (default 0.5s)
purely so the loading screen doesn't flash for a single frame when
loading today's near-empty `SampleScene`. Single-scene load (not
additive) - no `DontDestroyOnLoad` needed since the loader's own scene
is replaced as part of the same transition once activation is allowed.

Added `Scripts/UI/MainMenuUIController.cs` + `MainMenuPanel.uxml`/`.uss`
(title, Play/Quit buttons) and `Scripts/UI/LoadingScreenUIController.cs`
+ `LoadingScreenPanel.uxml`/`.uss` (progress bar), following the same
UIDocument-per-controller pattern as every other UI panel, reusing
`NAV_PanelSettings.asset` and the existing dark-wood/gold palette
(`rgb(43,33,24)` panel, `rgb(139,105,20)` gold border/accent,
`rgb(230,210,160)` cream text). Play hides the menu, shows the loading
screen, and calls `SceneLoader.LoadScene("SampleScene")`. Quit calls
`Application.Quit()` (stops Play Mode in the Editor instead, via
`#if UNITY_EDITOR`).

Deliberately no Continue/Settings buttons - there's no save system or
settings menu yet (both explicitly future work; see "Not Yet Decided"),
and a button that does nothing would be dishonest UI, not a minimal
increment.

This introduces the project's first second scene: a new `MainMenu`
scene (alongside the existing `SampleScene`, both in `Assets/Scenes/` -
matching where `SampleScene` actually lives, not the aspirational
`Assets/NAV/Scenes/` path in ARCHITECTURE_v0.1.md, which has stayed
unused). `MainMenu` becomes Build Settings scene index 0, `SampleScene`
index 1. `SampleScene` itself is untouched - still fully playable by
opening it directly and pressing Play, bypassing the menu, for regular
gameplay-system development/testing.

CONFIRMED --- developer created the `MainMenu` scene, wired
`SceneLoader`/`MainMenuUI`/`LoadingScreenUI`, added both scenes to Build
Settings (`MainMenu` index 0, `SampleScene` index 1), and verified the
Step 18 playtest end-to-end (menu -> Play -> loading screen ->
gameplay).

Developer confirmed Step 18 works, then asked for ESC pause. Added a
new `Pause` input action (Escape / gamepad Start, Player map) and
`PlayerInputHandler.PausePerformed` (fires unconditionally, same as
ToggleInventory/ToggleCrafting - not suppressed by `MenuOpen`). Added
`Scripts/UI/PauseUIController.cs` + `PausePanel.uxml`/`.uss`: a
center-screen overlay (Resume / Leave to Main Menu) toggled by
`PausePerformed`, living only in `SampleScene` (pause has no meaning in
the menu scene itself). While open it sets `Time.timeScale = 0` -
actually halts gameplay simulation (movement, stamina drain, physics),
not just input - and calls the same `PlayerInputHandler.SetMenuOpen`
request-counted cursor/camera-freeze mechanism every other modal panel
uses. Resume sets `timeScale` back to 1 and closes; Leave to Main Menu
does the same then `SceneManager.LoadScene("MainMenu")` directly - no
async loading screen for this transition, since `SampleScene` has no
`SceneLoader`/loading-screen instance of its own and duplicating
`MainMenu`'s just for the reverse hop isn't warranted yet.

Deliberately out of scope for this increment: Escape does not close
Inventory/Crafting first if they're open - the pause overlay just draws
on top of them (its `UIDocument` needs a higher Sort Order, see
UNITY_SETUP_NEXT_STEPS.md Step 19). No Settings from the pause menu
either, same reasoning as the main menu (no settings system exists).

CONFIRMED --- developer created the `PauseUI` GameObject in
`SampleScene` (UIDocument + PauseUIController, Sort Order 10) wired to
Player's `PlayerInputHandler`, and verified the Step 19 playtest
(Escape toggles pause, timeScale/cursor behave correctly, Resume and
Leave to Main Menu both work).

Developer feedback (screenshot): the loading screen's progress bar read
as completely static - Unity's real `AsyncOperation.progress` is coarse
and jumps straight to 1 for today's near-empty `SampleScene`. Changed
`LoadingScreenUIController`: the fill now eases toward the real target
each frame instead of snapping (`Mathf.MoveTowards`, unscaled time), a
semi-transparent shimmer sweeps back and forth across the track
continuously (independent of real progress - purely a "something is
happening" signal), and the "Loading" label cycles an animated ellipsis
(`Loading` -> `Loading...`). No new serialized fields/Editor wiring -
same `LoadingScreenUI` GameObject as Step 18, code/UXML/USS only; see
the addendum to UNITY_SETUP_NEXT_STEPS.md Step 18.

CONFIRMED --- developer verified the loading screen now visibly
animates (fill eases in, shimmer sweeps, dots cycle). Main menu, loading
screen, and ESC pause are all confirmed end-to-end. This closes out the
menu/pause presentation work; per the Core Rule the next unstarted
system is still **Combat** (Phase 7) - waiting for the developer to say
go, same pause pattern as before Building started.

Developer said go. Combat increment 1: implemented the whole Phase 7
checklist in one increment (Damage system, Hit detection, Melee
attacks, Weapon definitions, Blocking, Parrying, Stamina interaction) -
they're tightly coupled (blocking/parrying can't be verified without
something dealing damage back, which itself needs hit detection/damage
to exist first), matching how prior systems (Gathering, Building,
Workbench) each shipped as one coherent first pass rather than being
split further.

Added `IDamageable` (Scripts/Gameplay/Combat) - a small interface
(`CurrentHealth`/`MaxHealth`/`IsAlive`/`TakeDamage`) that creatures
(Phase 8) will implement too once they exist. `PlayerCombat` implements
it itself (not `PlayerHealth`) so block/parry mitigation has exactly one
place to live - `PlayerHealth` stays the dumb HP store it already was
(see the existing Technical Debt note on it), `PlayerCombat.TakeDamage`
decides how much of an incoming hit actually reaches it before calling
`PlayerHealth.TakeDamage`. Added `WeaponDefinition` (ScriptableObject:
Damage, Range, AttackCooldown, AttackStaminaCost,
BlockDamageReduction, BlockStaminaCostPerHit, ParryWindowSeconds) - no
Equipment system exists yet (Phase 2/4 both still unchecked), so
`PlayerCombat.EquippedWeapon` is a single fixed serialized reference,
the same "no unlock/equip system yet" deferral used by
`PlayerCrafting`'s known recipes and `PlayerBuilding`'s known pieces;
block/parry stats live on the weapon itself rather than a separate
shield type since there's no dual-wield/offhand system to hang a shield
off of yet.

`PlayerCombat`'s attack is a camera-forward raycast at the weapon's
Range (same idiom `PlayerInteractor`/`PlayerBuilding` already use),
gated by cooldown and stamina, hitting whatever `IDamageable` the ray
finds via `GetComponentInParent` (same pattern `PlayerInteractor` uses
for `IInteractable`). Blocking is a held button (`PlayerInputHandler`
gained `BlockHeld`, mirroring `SprintHeld`'s "read every frame, zeroed
while a modal panel has focus" treatment, plus a new `Block` input
action - RMB / gamepad left trigger). A hit landing within the weapon's
`ParryWindowSeconds` of Block starting to be held is a full-negation
parry (no stamina cost); otherwise a held block reduces damage by
`BlockDamageReduction` and costs `BlockStaminaCostPerHit`. Attack
explicitly no-ops while `PlayerBuilding.IsBuildModeActive` (via an
optional cross-reference), preserving the existing "LMB does whatever
the current tool/mode says" rule now that both Building and Combat want
it. `PlayerStamina` gained a small `Spend(amount)` method (flat one-time
deduction, unlike `TickSprint`'s continuous per-second drain) for the
attack/block stamina costs, with no changes to `TickSprint` itself.

Added `CombatDummy` (Scripts/Gameplay/Combat) as the placeholder test
target - the same role `DebugInteractable` played for
`PlayerInteractor` before real interactables existed. It has its own
health and, via a trigger radius (same proximity pattern `Workbench`
already uses), periodically attacks whatever `IDamageable` is standing
nearby - specifically so Block/Parry have something to verify against.
Explicitly **not** a Creature system: no perception, target selection,
or pathing; real enemy AI stays Phase 8 (Creatures), out of scope here.
Requires its own separate non-trigger Collider (the placeholder mesh's
own Capsule Collider) for the player's attack raycast to hit, since the
auto-added SphereCollider is trigger-only (detection range) and ignored
by that raycast.

Deliberately out of scope for this increment: Equipment (weapon
swapping from inventory), real creature AI, player death/respawn
(`PlayerHealth` still just stops at 0 HP, per its existing Technical
Debt note), attack/block animations (no character model/Animator in the
project yet), and hit VFX/audio (final audio/music is "Not Yet
Decided").

Placeholder content (final weapon balance is "Not Yet Decided", same
status as recipes/resources/building pieces):
`ScriptableObjects/Weapons/StoneSword.asset` (Damage 15, Range 2.5,
AttackCooldown 0.6s, AttackStaminaCost 10, BlockDamageReduction 50%,
BlockStaminaCostPerHit 10, ParryWindowSeconds 0.25s), hand-authored the
same way Wood/Rock/StoneAxe/BasicWorkbench were. `PlayerDebugHud` gained
a `Combat: <weapon> (blocking: True/False)` line. NOT YET CONFIRMED ---
needs `PlayerCombat` added to Player (with StoneSword assigned) and a
`CombatDummy_Basic` test object in SampleScene; see
`UNITY_SETUP_NEXT_STEPS.md` Step 20.

Playtest feedback: attacking hit nothing even standing right next to
`CombatDummy_Basic`. Root cause was the exact same bug already fixed
once for `PlayerInteractor` (see the 2026-08-21 change log entry) -
`PlayerCombat`'s raycast used the weapon's `Range` as the ray length
itself, starting from the camera. In third person the camera sits well
behind/above the player, so most of a short range (2.5m) was consumed
just reaching the character before the ray could reach anything beside
them. Fixed the same way: the ray still starts at the camera (avoids
the player's own collider blocking it) and now casts out to a new,
more generous `_maxAimDistance` (default 15, matching
`PlayerInteractor`/`PlayerBuilding`'s existing convention), but a hit
only counts as in range if `Vector3.Distance(transform.position,
hit.point) <= _equippedWeapon.Range`. Also added Debug.Log lines for
the miss/no-IDamageable cases (previously silent), so a playtester can
immediately tell from the Console whether the ray hit nothing, hit
something without IDamageable, or landed a real hit. No new manual
Editor step - `_maxAimDistance` is a brand-new serialized field, so an
already-placed `PlayerCombat` picks up its code default (15)
automatically on recompile, unlike the old Building distance fix which
needed a manual Inspector update because that field already existed
with a stale serialized value.

Developer asked for a content design pass: describe all plannable
craftable items (weapons, resources, etc.), with a Hammer as the main
building tool upgrading Wood -> Titanium, Valheim-style tiers each
gated behind a matching Workbench tier. Added
`ITEMS_AND_CRAFTING_v0.1.md` (new doc, same versioned-filename
convention as GDD/ARCHITECTURE/ROADMAP) - a 6-tier draft (Wood/Stone ->
Copper/Bronze -> Iron -> Silver -> Bulat -> Skymetal/"Titanium") mapping
each tier to a Workbench tier, listing resources/tools/weapons/armor/
building pieces per tier, plus a section separating what already exists
in code from what needs a separate architecture decision before
implementation (in-place Workbench tier upgrades, tool-gated gathering,
new crafting stations, new biomes for Tier 3+ ores, a Hide/meat source
once Creatures exists). Explicitly framed as a draft, not final content
- matches the existing "Not Yet Decided" status of the final resource/
recipe/tier lists.

Developer said go on Tier 1 implementation. Added the first missing
slice of Tier 1 content (Wood/Rock/StoneAxe/StoneSword/WoodWall/
WoodFoundation already existed) - pure content on top of already-built
systems, no code changes: `Flint`/`Resin` (ItemDefinition, new Tier 1
resources) with `FlintDeposit`/`ResinNode` (ResourceNodeDefinition,
same folder/pattern as `TreeWoodNode`/`StoneRockNode`); `WoodHammer`
(ItemDefinition, Tool) with `WoodHammerRecipe` (5x Wood,
RequiredWorkbenchTier 0 - craftable anywhere, since per the design doc
the Hammer is what places the very first Workbench) and `StonePickaxe`
(ItemDefinition, Tool) with `StonePickaxeRecipe` (3x Wood + 3x Rock,
RequiredWorkbenchTier 1, mirrors the existing `StoneAxeRecipe` exactly).
All hand-authored the same way as Wood/Rock/StoneAxe/BasicWorkbench.
Neither Hammer nor Pickaxe gate anything mechanically yet (same as
StoneAxe before them) - tier-gating Building pieces by hammer tier is
explicitly deferred, per the design doc's own "needs a separate
architecture decision" list, since only Tier 1 exists so far and there
is nothing yet for a tier check to differentiate.

Noted while authoring this content: none of the four new items have a
`WorldPrefab` assigned - the project no longer has a single generic
`ItemPickup_Generic` placeholder (Wood/Rock now use real meshes from
the imported art packs, e.g. `Broken log_1.prefab`/
`SM_Rocks_01_item.prefab`), so a world-drop visual has to be picked per
item by the developer rather than defaulted. Until assigned, dropping
these items fails loudly via the existing `PlayerInventory.DropItem`
error path (same as `StoneAxe` today) - pickup/crafting/inventory are
unaffected.

Per the developer's request, Unity setup steps for this content live in
a **separate** file, not appended to `UNITY_SETUP_NEXT_STEPS.md`:
`UNITY_SETUP_TIER1_ITEMS.md` (test resource nodes for Flint/Resin,
adding the two new recipes to `PlayerCrafting.Known Recipes`, full
playtest). NOT YET CONFIRMED.

Developer feedback on the above: Resin having its own dedicated
resource node felt wrong when it's conceptually "the same place" as
Wood (a tree) - asked for one resource node to be able to yield
multiple different items with a per-item chance, rather than one node
per item. This is a real code change (`ResourceNodeDefinition`/
`ResourceNode`), not just content: `ResourceNodeDefinition._dropItem`/
`_amountPerHit` (single item) replaced with `_drops` (`List<
ResourceNodeDrop>`) - a new small serializable type
(Scripts/Gameplay/Items/ResourceNodeDrop.cs, same "plain data class
nested in a list" shape as `RecipeIngredient`, but with its own
`Chance` field, which `RecipeIngredient` has no use for, hence a
separate type rather than reusing it). `ResourceNode.Interact()` now
rolls each drop entry independently (`Random.value <= drop.Chance`)
per hit, so a single hit can yield several different items at once.
Preserves the original "a hit that fits nothing in the inventory
doesn't consume the node's hit counter" behavior, generalized: a hit
is only "wasted" (no counter decrement, no depletion feedback) if at
least one drop rolled true but every rolled drop failed to fit -
a drop simply not rolling due to its own chance is normal, not a
failure, and still consumes a hit.

Migrated the existing node assets to the new schema (same values, no
behavior change) - `StoneRockNode`/`FlintDeposit` each keep their single
drop at 100% chance. `TreeWoodNode` gained a second drop entry: `Resin`
at 25% chance (alongside the existing 100%-chance `Wood`) - this is
exactly the developer's requested change, folding Resin into the tree
node instead of a separate one. The standalone `ResinNode.asset`
(created earlier this same session, nothing else referenced it yet) was
deleted rather than left dangling. Updated `UNITY_SETUP_TIER1_ITEMS.md`
accordingly (dropped the now-unnecessary "create a Resin test node"
step; the existing `TestResourceNode_Tree` picks up the new Resin drop
automatically once Unity recompiles, since it already points at the
same `TreeWoodNode.asset`). NOT YET CONFIRMED.

Further developer correction, same session: per-hit direct-to-inventory
gathering (even with the new multi-drop chance roll above) wasn't what
was wanted either - a felled tree should disappear and scatter all its
yield into the world as physical pickups, not silently fill the
inventory on every swing. Reworked `ResourceNode.Interact()`: interim
hits (before the node is fully depleted) now give no reward at all,
only the existing shrink depletion-feedback; the hit that empties
`_remainingHits` destroys the node and calls a new `SpawnDrops()`,
which rolls each `Definition.Drops` entry independently and spawns the
ones that hit as physical `ItemPickup` objects scattered around the
node's position (small random horizontal offset + an outward/upward
physics impulse) - the player then has to walk over and Interact (E)
with each one individually, same as any other world item.

This needed a shared "put an item into the world as a physical pickup"
code path, since that logic previously only existed inside
`PlayerInventory.DropItem` (used when the player throws an item out of
their inventory) and `ResourceNode` now needs the same thing for a
different reason. Extracted it as a new static `ItemPickup.
SpawnInWorld(definition, quantity, position, rotation, impulse)`
- `PlayerInventory.SpawnWorldItem` now just computes its
player-relative spawn position/impulse and calls this; its externally
observable behavior (including the "no WorldPrefab assigned" error) is
unchanged. `ResourceNodeDrop._amountPerHit` renamed to `_amount`/
`Amount` (public API rename, safe since this feature isn't confirmed
yet) - it now means the total quantity scattered on depletion, not a
per-hit amount, since hits before depletion no longer yield anything.
`HitsToDeplete` is now a fully independent "toughness" stat, no longer
implicitly tied 1:1 to total reward. Migrated the three existing node
assets to preserve the same total yield as before this change
(`TreeWoodNode`: Wood 3, Resin 1 at 25% - unchanged from the multi-drop
step above; `StoneRockNode`: Rock 10; `FlintDeposit`: Flint 2).

Important consequence flagged in `UNITY_SETUP_TIER1_ITEMS.md`: gathering
itself now requires `ItemDefinition.WorldPrefab` to be set (previously
only *dropping from inventory* needed it - direct-to-inventory gathering
didn't). `Wood`/`Rock` already have one; `Flint`/`Resin` do not (no
generic placeholder prefab exists in the project anymore - see the
2026-08-31 Tier 1 entry above), so depleting `FlintDeposit` or rolling
Resin will currently fail loudly with a "no WorldPrefab assigned"
Console error until the developer assigns one. Added a new required
"Шаг 0" to `UNITY_SETUP_TIER1_ITEMS.md`: create one small reusable
placeholder pickup prefab (`ItemPickup_Placeholder`, a scaled-down
Sphere + ItemPickup, the same recipe the old `ItemPickup_Generic` used)
and assign it as `Flint`/`Resin`'s `WorldPrefab` before testing. NOT YET
CONFIRMED.

Developer imported a character model + animation pack ("Kevin Iglesias
- Human Character Dummy" and "Human Animations", both under
`Assets/Kevin Iglesias/`, both Humanoid-rigged - confirmed via their
.fbx.meta `animationType: 3`) and asked for animation setup: smooth
locomotion, the character always facing the camera's direction, and
all movement animations blended together so changing direction reads
naturally. Checked the scene first - `Player` has no model/Animator
wired yet; the developer had only created one color-variant prefab
(`Assets/NAV/Prefabs/Player/HumanDummy_F Red.prefab`) without placing
it under Player. Also confirmed `PlayerMotor` already locks the body's
yaw to the camera's yaw every frame (see the 2026-08-21 change log
entry) - "character always faces camera direction" is already true and
needed no code change; what was actually missing was the animation
side. Noted in `UNITY_SETUP_ANIMATION.md` that the developer's
parenthetical about an "opposite direction" exception doesn't map to
anything the camera system currently does (`ThirdPersonCameraController`
has no wall-collision/front-facing mode) - flagged for the developer to
clarify or confirm current behavior is what they meant, rather than
guessing at an exception with no obvious code home.

Added `PlayerAnimator` (Scripts/Presentation/Animation - new subfolder,
same reasoning as the pre-existing Presentation/Camera one): reads
`PlayerInputHandler.MoveInput` directly as the Animator's MoveX/MoveY
(no transform needed, since body yaw already equals camera yaw - raw
WASD input is already character-local) via the damped
`Animator.SetFloat(name, value, dampTime, deltaTime)` overload for
smoothing, plus `IsSprinting`/`Grounded` from `PlayerMotor`. This is
the entire code side - the rest (Animator Controller, blend trees) is
Editor-graph authoring that can't be safely hand-authored the way
ScriptableObject content has been (FBX sub-clip references inside an
Animator Controller aren't something to guess blind).

Unity setup steps in a new separate file (same "separate topic, own
file" precedent as `UNITY_SETUP_TIER1_ITEMS.md`):
`UNITY_SETUP_ANIMATION.md` - place the model under Player, build one 2D
Freeform Directional "Locomotion" blend tree (Idle center + 8 walk
directions, all in one continuous blend space - this is what makes
direction changes read as natural blending instead of discrete
animation swaps), a second "Sprint Locomotion" blend tree (the anim
pack has no backward/diagonal-backward sprint clips, so those three
positions borrow the Run pack's backward clips as a stand-in, flagged
as a known compromise) crossfaded in via `IsSprinting`, and a minimal
`Grounded`-gated Jump state (single Fall pose, not full begin/land
phases - explicitly out of scope, this wasn't what was asked). Also
flagged: use the non-`[RM]` (non-root-motion) clip variants and turn
off the Animator's Apply Root Motion, since `PlayerMotor`/
`CharacterController` already fully own player movement - baked root
motion on top would fight it. NOT YET CONFIRMED.

Developer asked to continue with attack/block/gathering/building
animations next. Investigated the imported animation pack first (per
CLAUDE.md's "inspect before implementing" rule) and found a hard
blocker: `Assets/Kevin Iglesias/Human Animations/` only contains
locomotion (Idle/Walk/Run/Sprint/Turn/Jump) and Conversation clips,
plus two static hand-grip poses (`Masked Poses/`) - there is no attack
swing, block, mining, or hammering clip anywhere in the project's
imported assets (checked every other pack too - PolyOne, Innerverse
Interactive, Static Soul Studio, ADG_Textures are all
environment/texture content, nothing rigged). Flagged this to the
developer rather than guessing at an Animator graph with nothing to
put in its states (same reasoning already on record for why Locomotion
itself needed real clips, not placeholders). Waiting on the developer
for how to proceed (source more clips e.g. via Mixamo against the
existing Humanoid rig, vs. a placeholder-motion version of the
Animator graph now) - not started.

While that was pending, developer redirected to a smaller, immediately
useful request: a center-screen aim crosshair, since without the F1
debug HUD it's hard to tell what the player is aiming at (for
gathering/interacting or attacking). Added to the existing always-on
`PlayerHud` (not a new panel) - a ring + dot (`PlayerHud.uxml`/`.uss`)
that changes color based on aim state, computed in
`PlayerHudController.RefreshCrosshair` (polled every frame, same
pattern as its existing stamina refresh) purely from state other
systems already expose: build mode's placement validity
(`PlayerBuilding.CanPlace`/`IsBuildModeActive`) takes priority when
active, then `PlayerInteractor.CurrentInteractable != null`
(interact/gather/pickup), then a new small read-only
`PlayerCombat.HasTargetInSight` (a non-mutating copy of the attack
raycast's aim/range logic - camera-forward ray, range measured from
the player's position, same split already used for the real attack -
that finds a live `IDamageable` without triggering damage/cooldown/
stamina), then a neutral fallback. Hidden entirely while
`PlayerInputHandler.MenuOpen` (Inventory/Crafting open, cursor free) -
nothing to aim at. `PlayerHudController` gained three new required
serialized fields (`InputHandler`/`Interactor`/`Combat`) and one
optional one (`Building`, only used to tint the crosshair during
building) - NOT YET CONFIRMED, needs the existing `PlayerHud` object's
Inspector updated; see the new addendum to
`UNITY_SETUP_NEXT_STEPS.md` Step 17.

Developer confirmed Tier 1 fully done, then asked to continue items/
crafting - offered a choice of the remaining Tier 1 items
(`ITEMS_AND_CRAFTING_v0.1.md` section 4) rather than assuming; they
picked Door/Roof/Palisade. Pure content, zero code changes -
`BuildingPieceDefinition`/`BuildingPiece`/`BuildingSnapPoint` are
already fully generic (same classes `WoodWall`/`WoodFoundation` use),
so this is Editor-authored content exactly like Step 14. `WoodDoor`
matches `WoodWall`'s exact size/snap layout (same opening, same
Foundation-edge attachment) - explicitly **not** an openable door,
just a wall-slot filler; real open/close is a new interaction
mechanic, not content, and wasn't started (flagged rather than
silently added, per CLAUDE.md's "No Silent Architecture Changes").
`WoodRoof` mirrors `WoodFoundation`'s flat-plate shape/cost but with
its 4 edge-midpoint snap points on the underside instead of the top,
so it attaches downward onto whatever it's resting on. To let a Roof
actually attach to a Wall's top (not just a Foundation's top), added
two more snap points to the existing `WoodWall` prefab
(`SnapPoint_TopLeft`/`SnapPoint_TopRight`) alongside its Step 15
bottom-corner pair - a small natural extension of already-placed
content, not a new mechanic. `WoodPalisade` is a new standalone
tall/thin shape (bottom-corner snap points only, for chaining palisades
edge-to-edge in a row). NOT YET CONFIRMED - see the new
`UNITY_SETUP_NEXT_STEPS.md` Step 21.

CONFIRMED - developer wired the new `PlayerHudController` fields
(InputHandler/Interactor/Combat/Building) and the `ItemPickup_Placeholder`
prefab (assigned as `Flint`/`Resin`'s WorldPrefab per
`UNITY_SETUP_TIER1_ITEMS.md`'s Step 0), then completed the rest of that
file's playtest end-to-end. Tier 1 content
(Flint/Resin/WoodHammer/StonePickaxe + their recipes, the multi-drop
resource node rework, and the aim crosshair) is now fully confirmed.
Per `ITEMS_AND_CRAFTING_v0.1.md` section 4's own "left for next
increment" list, still open within Tier 1: a second/third weapon (Wood
Club, Wood Bow + Stone Arrow - the latter needs a ranged/projectile
system that doesn't exist yet, ranged combat has never been
implemented, only melee), Hide Armor (blocked on Creatures/Phase 8 for
a Hide source), and Door/Roof/Palisade building pieces. Final
models/icons for the Tier 1 placeholders are explicitly out of scope
(asset strategy is "Not Yet Decided"). Developer asked to continue
items/crafting work next - which specific piece to pick up is being
confirmed with them rather than assumed, since Wood Bow in particular
implies new architecture (projectiles) that CLAUDE.md's "No Silent
Architecture Changes" rule says shouldn't be started without a
decision.

Developer asked to close out Combat's two remaining Phase 7 checklist
items instead - Death and Loot/drop. Scope explicitly excludes Phase 6's
Gravestone/Respawn (dropping the player's inventory into a recoverable
gravestone per GDD_v0.1.md section 9) - that stays a separate future
item; this increment only makes reaching 0 HP do something coherent
instead of softlocking there forever.

`PlayerHealth` gained `IsAlive`, a `Died` event (fires once, guarded, the
instant CurrentHealth reaches 0), and `Revive()` (resets to full,
unconditional unlike Heal/TakeDamage which now both no-op once dead).
`PlayerCombat.IsAlive` now delegates to it instead of its own
`CurrentHealth > 0f` copy; `PlayerCombat.TakeDamage` also early-returns
once `_health.IsAlive` is false, so a hit landing after death can't spend
block/parry stamina or double-log.

Added `PlayerDeath` (Scripts/Gameplay/Player, new) - subscribes to
`PlayerHealth.Died`, disables `PlayerMotor`/`PlayerCombat`/
`PlayerInteractor`/(optionally) `PlayerBuilding` and frees the cursor via
the existing `SetMenuOpen` request-count mechanism (same pattern every
other modal panel uses), then raises its own `Died` event for UI.
Respawn (called from the new death screen's button) re-enables those
components, calls `PlayerHealth.Revive()`, and teleports the player back
to wherever they started this scene (position/rotation captured once in
`Awake` - no world/save system yet to pick a smarter point). Teleporting
needed a new `PlayerMotor.Teleport(position, rotation)` - briefly
disables the `CharacterController` around the transform set (it fights a
direct position assignment while enabled) and zeroes vertical velocity so
the player doesn't fall through/launch off the respawn point using
whatever gravity speed they had at death.

Added `DeathUIController` + `DeathPanel.uxml`/`.uss` (Scripts/UI) - a
centered "You Died" + Respawn overlay, same UIDocument-per-controller
pattern and dark-wood/gold palette as `PauseUIController`/`PausePanel`
(title tinted red to read as distinct from Pause). Respawn button calls
`PlayerDeath.Respawn()` directly.

`CombatDummy` gained a **Loot Drops** list (reusing `ResourceNodeDrop`
from `NAV.Gameplay.Items` as-is - "item + amount + chance" means the same
thing for a defeated combat target as a depleted resource node, no new
type needed) and a `SpawnLoot()` that rolls each entry independently and
scatters hits as physical `ItemPickup`s via the existing
`ItemPickup.SpawnInWorld` path, mirroring `ResourceNode.SpawnDrops`
exactly. Guarded by `_hasDroppedLoot` so it only fires once. Unlike a
resource node (or a future real creature), the dummy deliberately does
**not** despawn on death - it's reusable test infrastructure, not
content; once `IsAlive` is false it just permanently stops attacking and
stops accepting further damage, staying in the scene for repeat manual
testing. Placeholder loot content (2x Rock guaranteed + 1x Wood at 50%,
both already have `WorldPrefab` set) is Unity-side setup, not code.

`PlayerDebugHud`'s existing `Health:` line now appends `(DEAD)` when
`!PlayerHealth.IsAlive`, so death is visible for verification even before
the death-screen UI is wired up.

This closes every Phase 7 checklist item except **Damage feedback**
(still console log + HUD text only - no hit VFX/audio/reaction; final
audio/VFX is "Not Yet Decided", not addressed here, not requested this
time). NOT YET CONFIRMED - needs `PlayerDeath` added to Player, a
`DeathUI` UIDocument object created and wired, and `CombatDummy_Basic`'s
new Loot Drops list populated; see `UNITY_SETUP_NEXT_STEPS.md` Step 22.

CONFIRMED - developer completed Step 22.1-22.4 end-to-end (PlayerDeath
wired onto Player, DeathUI created/wired at Sort Order 10, CombatDummy's
Loot Drops populated with placeholder Rock/Wood, and the full playtest:
CombatDummy defeated -> loot scatters and is pickupable, dummy stops
attacking/taking damage but stays in scene; player reduced to 0 HP ->
input/camera/build freeze, cursor frees, You Died screen with Respawn
appears, `PlayerDebugHud`'s Health line shows `(DEAD)`; Respawn ->
screen closes, player returns to the scene's start position at full HP
and responds to input again). This closes Phase 7 (Combat) except the
already-deferred **Damage feedback** item (VFX/audio - "Not Yet
Decided").

Per the Core Rule's development order
(Foundation -> Player -> Interaction -> Items -> Inventory -> Gathering
-> Crafting -> Workbench -> Building -> Combat -> **Creatures** -> World
-> Save -> Polish -> Multiplayer), the next unstarted stage is
**Creatures and AI** (`DEVELOPMENT_ROADMAP_v0.1.md` Phase 8: creature
data, health, perception, target selection, patrol, chase, attack,
search, return, death, loot, one neutral animal, one hostile creature).
Same pause-and-wait-for-go pattern as before Building and Combat -
waiting for the developer's explicit go-ahead before starting it.

Developer said go. Creatures increment 1: implemented the whole Phase 8
checklist in one increment (creature data, health, perception, target
selection, patrol, chase, attack, search, return, death, loot, one
neutral + one hostile creature) - same reasoning as Combat increment 1:
these states are tightly coupled (Search/Return can't be verified
without Chase losing a target first, Flee needs TakeDamage already
wired) and every prior stage shipped its first pass as one coherent
increment rather than being split further.

Added `Assets/NAV/Scripts/Gameplay/AI/` (new folder - `ScriptableObjects
/Creatures` already existed as an empty skeleton from the original
ARCHITECTURE_v0.1.md folder plan): `CreatureDefinition` (ScriptableObject
- identity/IsHostile, stats, detection radius, attack numbers, patrol/
search/flee tuning, a `LootDrops` list reusing `ResourceNodeDrop` as-is,
same "item + amount + chance" type `CombatDummy`/`ResourceNode` already
use) and `Creature` (MonoBehaviour, implements `IDamageable` like
`PlayerCombat`/`CombatDummy` do). This is the project's first use of
`com.unity.ai.navigation` (`NavMeshAgent`/`NavMeshSurface`, already
present in Packages but never wired into a scene before).

`Creature` runs a small explicit state machine (`CreatureState`: Patrol,
Chase, Attack, Search, Return, Flee, Dead) on top of a `NavMeshAgent`.
Perception is a trigger `SphereCollider` sized from
`CreatureDefinition.DetectionRadius` - the same "physics event, not a
per-frame distance scan" idiom `Workbench`/`CombatDummy` already use,
not a new pattern. Hostile creatures (`IsHostile = true`) chase/attack
anything `IDamageable` that enters the trigger (GDD 17's `Idle/Patrol ->
Detect Player -> Chase -> Attack -> Search/Return`); neutral creatures
never act on the trigger for aggro purposes and only react to actually
being hit (GDD 17: "Neutral creatures may flee when threatened") by
entering Flee. `IDamageable.TakeDamage(float)` carries no attacker
reference (a pre-existing interface shape, unchanged by this increment -
extending it would be a cross-cutting change touching every existing
implementor, out of scope for one increment per CLAUDE.md's "No Silent
Architecture Changes" rule), so Flee's direction is read from whatever
is currently sitting in the creature's own detection trigger at the
moment it takes damage - correct for the only damage source that exists
today (melee, which requires standing within a few meters, well inside
any sane DetectionRadius) but would need a real attacker parameter if
ranged or creature-vs-creature damage is ever added.

On death, `Creature` disables its `NavMeshAgent`, scatters
`LootDrops` via the existing `ItemPickup.SpawnInWorld` path (same
scatter shape and independent-chance roll as `CombatDummy.SpawnLoot`/
`ResourceNode.SpawnDrops`), and - unlike `CombatDummy`, which is reusable
test infrastructure - despawns itself after a short delay, since a real
creature is content, not a fixture.

Deliberately out of scope for this increment (explicit Roadmap Phase 8
refinements, same style as every other stage's first pass): no
animations (no rig/Animator for creatures yet, same gap flagged for the
player's own attack/block/gather animations), no line-of-sight raycast
(detection is radius-only, so a creature can "sense" something through a
thin wall), no pack/group behavior, no creature persistence/respawn
(needs the Save system, Phase 11 - not started).

Placeholder content (final creature roster is explicitly "Not Yet
Decided", same status as every other content category):
`ScriptableObjects/Items/RawMeat.asset` (new item, Food category, stack
10, weight 1 - no WorldPrefab assigned yet, same "needs a Unity-side
prefab before it can drop" situation Flint/Resin had before their own
Step 0), `ScriptableObjects/Creatures/WildBoarCreature.asset` (neutral,
40 HP, flees when hit, 75% chance to drop 1x Raw Meat) and
`ScriptableObjects/Creatures/ForestWolfCreature.asset` (hostile, 35 HP,
10m detection, 12 damage, guaranteed 1x Raw Meat on death) - hand-
authored the same way Wood/Rock/StoneAxe/StoneSword/BasicWorkbench were.

NOT YET CONFIRMED - needs a NavMesh baked in SampleScene (first time
this project uses one), two test Capsule GameObjects
(`CreatureTest_WildBoar`/`CreatureTest_ForestWolf`, each with
`NavMeshAgent` + `Creature` + its Definition assigned), and a World
Prefab assigned to `RawMeat.asset` (duplicating an existing item prefab,
e.g. `Flint_item.prefab`) before loot can be picked up; see
`UNITY_SETUP_NEXT_STEPS.md` Step 23.

CONFIRMED - developer completed Step 23 end-to-end (NavMesh baked,
`CreatureTest_WildBoar`/`CreatureTest_ForestWolf` created and wired,
`RawMeat_item` World Prefab assigned) and verified the playtest: Wild
Boar patrols and flees when hit instead of fighting back, Forest Wolf
detects/chases/attacks on cooldown and returns to patrol after losing
the player, both drop Raw Meat on death and despawn. Creatures
increment 1 (Phase 8's full checklist) is now fully confirmed
end-to-end.

Per the Core Rule's development order
(... -> Combat -> Creatures -> **World** -> Save -> Polish ->
Multiplayer), the next unstarted stage is **World** (Phase 9: seed
system, deterministic random, terrain generation, biomes, resource/
vegetation distribution, spawn regions, points of interest) - by far
the largest and riskiest stage so far (see Known Risk #1: "Procedural
world generation can become too complex too early"), including the
runtime NavMesh-baking-per-chunk question already flagged during Step
23's discussion. Same pause-and-wait-for-go pattern as every prior
stage transition - waiting for the developer's explicit go-ahead, and
given the size/risk here, likely worth scoping down to a small first
slice (e.g. one seeded flat-ish biome with basic height variation)
rather than attempting the whole Phase 9 checklist at once the way
Combat/Creatures did.

Discussed scope with the developer before writing any code (per
CLAUDE.md's Development Protocol - Plan before Implement, and given
this is Known Risk #1). Agreed first-slice scope: **Unity Terrain**
(not a hand-rolled mesh - faster to a playable result, chunking for a
truly large/streamed world is explicitly future work), **one bounded,
non-streaming Terrain** (fixed size, no chunk system yet), **three
biomes** - Ocean, Plains, Forest (developer initially said "ocean
(river)" but on the complexity trade-off being spelled out - a real
carved river is its own algorithm, source-to-sea pathfinding through
the heightmap - chose ocean-only for this slice, river deferred).

Added `Assets/NAV/Scripts/World/` (new top-level area, matching
`ARCHITECTURE_v0.1.md`'s World layer, which was planned from the start
but unused until now): `BiomeDefinition` (`World/Biomes/` -
ScriptableObject: display name, a `TerrainLayer` reference for ground
texture, `IsWater`), `WorldGenerationSettings` (`World/Generation/` -
ScriptableObject holding every tunable: seed, terrain width/length/max
height/heightmap resolution, height-noise scale + a smaller detail-noise
layer blended in, sea level as a 0-1 fraction of max height, a second
independent moisture-noise channel + threshold that splits land into
Plains vs Forest, and references to the three `BiomeDefinition`
assets), and `WorldGenerator` (`World/Generation/` - MonoBehaviour,
runs the actual pipeline).

`WorldGenerator` follows `ARCHITECTURE_v0.1.md`'s documented pipeline
almost verbatim for this slice: `Seed -> Noise -> Heightmap -> Land/
Water -> Biome Assignment` (Terrain Features, Resources, Vegetation,
Creatures/Spawn Rules, and Points of Interest are the pipeline's later
stages - "Generation should be split into testable stages" - explicitly
not attempted here). On `Start()` (also exposed as a `[ContextMenu(
"Regenerate")]` for manual re-runs without entering Play), it seeds a
`System.Random` from `WorldGenerationSettings.Seed` - deliberately not
`UnityEngine.Random`, whose global state depends on unrelated call
order elsewhere in the game - and derives per-channel noise offsets
from it, so `Mathf.PerlinNoise` sampling is both seed-dependent and
reproducible (GDD 4: "The same seed must produce the same world when
generation settings are identical"). Per heightmap cell: height comes
from two blended Perlin layers (broad shape + a smaller weighted detail
pass), moisture from an independent third Perlin channel. Cells at or
below `SeaLevel` become Ocean; land cells split into Plains/Forest by
`ForestMoistureThreshold` - a hard per-cell choice, no blending between
biome edges yet. Heights feed `TerrainData.SetHeights`; the three
biomes' `TerrainLayer`s become `TerrainData.terrainLayers`, painted via
`SetAlphamaps` (each cell fully weighted onto its chosen layer). A
placeholder water plane (flat quad, no shader/waves) is repositioned/
rescaled to sea level and the terrain's footprint. Finally, an optional
`NavMeshSurface.BuildNavMesh()` runs once against the freshly generated
terrain - the same package/API Creatures increment 1 introduced for
Step 23, now driven at runtime instead of an Editor-time Bake button,
directly answering the runtime-NavMesh question raised during that
step's discussion.

Deliberately out of scope for this increment (explicit Roadmap Phase 9
items, deferred - same style as every stage's first pass): chunk/
streaming support for a truly large world (this generates exactly one
fixed-size Terrain - see Known Risk #1, still open), rivers (see the
scope discussion above), Birch grove/Dense forest as distinct biomes
(only one generic "Forest"), Resource/Vegetation distribution (no
trees/resource nodes placed procedurally - `SampleScene`'s hand-placed
`TestResourceNode_*` etc. are untouched and still the only way to test
Gathering), Spawn regions (no logic picks a guaranteed-dry player spawn
point - an unlucky seed can spawn the fixed scene position underwater;
flagged, not solved), Points of interest, and saving a generated world
(needs Phase 11).

Placeholder content: `ScriptableObjects/World/
DefaultWorldGenerationSettings.asset` (seed 12345, 500x500 terrain, 60m
max height) and `ScriptableObjects/Biomes/OceanBiome.asset`/
`PlainsBiome.asset`/`ForestBiome.asset` - all three ship with **no**
`TerrainLayer` assigned (final art/texture strategy is "Not Yet
Decided" and I can't author texture assets) - Unity-side setup
(`UNITY_SETUP_NEXT_STEPS.md` Step 24) has the developer create three
placeholder `TerrainLayer`s and assign them.

Testing this needed a new scene rather than reusing `SampleScene`
directly - `WorldGenerator` replaces the ground `SampleScene`'s flat
plane and every hand-placed test object (resource nodes, workbench,
combat dummy, building pieces, the two Creatures test objects) already
assumes; regenerating terrain under all of that would silently break
every previously-confirmed system's test setup. Setup instructions have
the developer duplicate `SampleScene` into a new `WorldGenTest` scene,
strip the old ground/test objects, and keep `Player`/HUD - `SampleScene`
itself stays untouched, exactly the same "duplicate, don't disturb"
precedent `MainMenu` already established.

NOT YET CONFIRMED - needs the new `WorldGenTest` scene, three
placeholder `TerrainLayer` assets, a `Terrain` + `WaterPlane` +
`NavMeshSurface`, and the `WorldGenerator` GameObject wired up; see
`UNITY_SETUP_NEXT_STEPS.md` Step 24.

Developer confirmed generation works (screenshot: seeded terrain,
Ocean/Plains/Forest textures all visible, HUD/creatures/existing
systems unaffected) - **CONFIRMED**, generation pipeline itself
closes out Creatures increment 1's earlier NavMesh-question and the
core of Phase 9's first slice. Developer feedback from the same
screenshot: the terrain read as "one giant mountain range" despite the
biome textures being correct - height and biome were being computed
from independent noise passes, so the same high-frequency detail noise
was added at full strength everywhere, including Plains.

Root-cause fix (`WorldGenerator`/`BiomeDefinition`, no scene changes
needed): height computation is now biome-first, not independent of it.
The existing low-frequency base noise alone decides Land/Water and
Plains/Forest (`GetBiome`, unchanged in spirit, now factored into its
own method reused by painting and resource spawning too); only once a
cell's biome is known does the high-frequency detail layer get added,
scaled by that biome's new `HeightVariation` (0-1). `BiomeDefinition`
gained this field - `OceanBiome`/`PlainsBiome` set to 0.15 (smooth
seabed / flat fields), `ForestBiome` to 0.65 (rolling hills) - so
Plains actually reads as flat ground instead of the same "everywhere is
a hill" texture Forest gets. `WorldGenerationSettings` defaults also
adjusted for a gentler overall silhouette: `MaxHeight` 60 -> 40,
`HeightNoiseScale` 180 -> 260 (smoother/larger landmass shapes),
`DetailNoiseWeight` 0.2 -> 0.35 (now a ceiling further multiplied by
each cell's biome `HeightVariation`, not the same effective strength as
before). `PaintBiomes` was refactored to read a shared `BiomeDefinition[,]`
map built once during the height pass (instead of re-deriving biome
from height/moisture arrays with its own separate threshold checks) -
one source of truth for "which biome is this cell", removing a latent
risk of painting and height shaping silently disagreeing near
thresholds.

Same conversation, developer asked for a second thing: per-biome
control over which resource nodes spawn where (explicitly "как с
ресурс нодов" - matching `ResourceNodeDefinition`'s existing
item+amount+chance pattern). Added `BiomeResourceSpawn` (`Scripts/World/
Biomes/BiomeDefinition.cs`, a small `[Serializable]` class - prefab +
`Density` 0-1 + `MinSpacing`) and a `ResourceSpawns` list on
`BiomeDefinition`. `WorldGenerator.SpawnResources` (new pass, runs
after `PaintBiomes`, before `PlaceWater`/`BakeNavMesh` so newly spawned
colliders are included in the NavMesh bake) walks a `MinSpacing`-sized
grid per resource-spawn entry, jitters one candidate point per cell
from a seed-derived `System.Random` (`Settings.Seed + 1` - independent
of the terrain-shape RNG, still fully deterministic), keeps only points
that land in the entry's own biome (via the same shared biome map
`PaintBiomes` uses), rolls `Density`, and instantiates on a hit -
positioned via `Terrain.SampleHeight` so nodes sit on the actual
generated surface. Regenerating destroys and re-spawns every tracked
instance first (`Application.isPlaying` ? `Destroy` : `DestroyImmediate`,
since Regenerate is also usable from the Editor context menu outside
Play), so repeated Regenerate calls don't accumulate duplicates.

Wired to content that already existed but was unused anywhere:
`Assets/NAV/Prefabs/World/SM_Rocks_03.prefab` and `Flint_Ore_Rock_01.prefab`
(both already-configured `ResourceNode` prefabs) on Plains, `UNS_Spruce_
WoodNode.prefab` (same) on Forest, denser there (Density 0.35 vs Plains'
0.12/0.06) to actually read as a forest. Ocean's list is empty. All
three are plain data on the `BiomeDefinition` assets - fully
adjustable by the developer without touching code, per the request.

Separately clarified (no code change - already exactly matches the
request): Creature loot was asked to be made configurable "like
resource nodes" - it already is, unchanged since Creatures increment 1.
`CreatureDefinition.LootDrops` is the same `ResourceNodeDrop`
(item + amount + chance) list `ResourceNodeDefinition.Drops` uses; it
just lives on the `WildBoarCreature.asset`/`ForestWolfCreature.asset`
ScriptableObject, not on the `Creature` component in the scene (which
only shows loot-scatter *physics* fields - radius/force/upward force -
not the loot list itself, which is likely why it read as missing).
Flagged this distinction to the developer rather than adding a
duplicate per-instance field, which would violate the project's
existing "shared data lives on the Definition asset" convention used
by every other content type (recipes, weapons, resource nodes, building
pieces).

NOT YET CONFIRMED (this addendum only - the base generation above is
already confirmed) - needs a Regenerate/Play retest for the flatter
Plains/hillier Forest terrain and the new resource scatter; no new
Unity Editor setup required, see `UNITY_SETUP_NEXT_STEPS.md` Step 24.6.

------------------------------------------------------------------------

## Change Log

### v0.1

-   Initial project state created.
-   High-level game concept documented.
-   MVP scope defined.
-   Bosses explicitly left unfinished.

### v0.1 --- 2026-08-21

-   Locked Unity version (6000.5.2f1) and render pipeline (URP 17.5.0,
    PC_RPAsset) in PROJECT_STATE.md.
-   Created Assets/NAV folder skeleton (Scripts/{Core,Gameplay,World,
    Presentation,Save,UI,Multiplayer,Editor}, ScriptableObjects/{...}, plus
    Art/Audio/Materials/Prefabs/Scenes/Tests).
-   Implemented Player Foundation increment 1: PlayerInputHandler,
    PlayerMotor, ThirdPersonCameraController, PlayerMovementStats SO,
    PlayerDebugHud. Reuses the existing InputSystem_Actions.inputactions
    "Player" action map (Move/Look/Jump/Sprint) --- no new input asset, no
    generated C# wrapper class.
-   Architecture notes: added Scripts/Presentation/Camera/ (not in the
    original ARCHITECTURE_v0.1.md tree) and ScriptableObjects/Player/ (same);
    both are small, low-risk extensions of the existing layer concepts.
-   Stamina cost for sprint, the interaction raycast system, animation, and
    inventory remain explicitly out of scope for this milestone.
-   Player Foundation increment 3: raycast-based interaction system. Added
    IInteractable (Scripts/Gameplay/Interaction), PlayerInteractor (raycasts
    forward from the camera each frame, exposes CurrentInteractable/CurrentPrompt,
    and calls Interact() on the "Interact" action's performed event ---
    reuses the template's existing Interact action, bound to E/hold, unchanged),
    and DebugInteractable (logs + toggles a material color on interact, for
    manual verification only --- not a real gameplay object). Exposed on
    PlayerDebugHud. No real interactable content (items, resource nodes,
    containers) exists yet --- those belong to Phase 2/3.
-   Items Foundation increment 1: ItemDefinition ScriptableObject (id,
    display name, description, icon, category, max stack size, weight) and
    ItemCategory enum (Resource/Tool/Weapon/Armor/Food/Building/Misc) in
    Scripts/Gameplay/Items --- this is the folder ARCHITECTURE_v0.1.md
    already names, no new folder needed this time. Added ItemStack, a plain
    (non-ScriptableObject) runtime class holding a definition + quantity
    with Add/Remove/CanAccept respecting MaxStackSize --- this is the
    "item instances/runtime data" and "stack rules" pieces of Phase 2, not
    yet wired into any container (Inventory itself is still future work).
    No real item content exists yet (final resource list is explicitly
    "Not Yet Decided"); nothing consumes ItemDefinition/ItemStack yet.
-   Testing note: this project has no assembly definitions yet (everything
    compiles into the default Assembly-CSharp), so the Unity Test
    Runner/NUnit can't target just the gameplay code without first
    introducing asmdefs --- an architecture change that hasn't been
    proposed/approved (see "No Silent Architecture Changes" in CLAUDE.md).
    Added Scripts/Editor/ItemStackSanityChecks.cs instead: an
    `[InitializeOnLoad]` editor utility that exercises ItemStack's stacking
    math on every script recompile and logs failures to the Console. This
    is the "editor utility" verification method CLAUDE.md's Testing section
    allows; revisit real unit tests if/when an asmdef restructure is
    approved.
-   Developer confirmed: compiles clean, "[ItemStackSanityChecks] All
    checks passed." in Console, and the interaction range fix (camera vs.
    player origin, see below) also verified working.
-   Inventory increment: added `Inventory` (Scripts/Gameplay/Inventory) ---
    a fixed-size array of ItemStack slots with AddItem (fills matching
    stacks first, then empty slots, returns unfitted leftover),
    RemoveItem (returns amount actually removed), GetTotalQuantity, and a
    `Changed` event for future UI to observe (gameplay owns state, UI
    observes it, per ARCHITECTURE_v0.1.md). Added `PlayerInventory`
    MonoBehaviour wrapping an `Inventory` instance with a serialized
    capacity (default 20) --- not yet added to the Player GameObject in
    the scene (nothing needs it there yet; that's for the pickup/UI
    increments). Verified via InventorySanityChecks
    (Scripts/Editor), same editor-utility approach as ItemStackSanityChecks.
    NOT YET CONFIRMED by the developer this session --- check Console for
    "[InventorySanityChecks] All checks passed." before continuing.
-   Item pickup increment: added `ItemPickup` (Scripts/Gameplay/Items), an
    IInteractable world object holding an ItemDefinition + quantity; on
    Interact() it calls `interactor.GetComponent<PlayerInventory>()` and
    adds to it, shrinking/self-destroying as it's consumed, logging the
    result to Console. Reuses the existing interaction system unchanged.
    Added one placeholder content asset,
    ScriptableObjects/Items/Wood.asset (id "wood", stack size 50, weight
    1) --- explicitly a placeholder for testing only; the final resource
    list is still "Not Yet Decided." PlayerDebugHud now also shows
    "Inventory: X/Y slots used" when given a PlayerInventory reference.
    CONFIRMED --- developer added PlayerInventory to Player and a
    TestPickup_Wood sphere (ItemPickup + Wood.asset) in SampleScene and
    playtested the pickup flow successfully.
-   Incident: developer hit `error CS0246: PlayerInventory could not be
    found` in PlayerDebugHud.cs despite correct code and a correct
    `using` directive. Confirmed via Logs/Editor.log that
    `PlayerInventory.cs` never appeared in the compiler's input file list
    at all (Inventory.cs and ItemPickup.cs, created around the same time,
    did) --- a one-off Unity AssetDatabase scan miss when several new
    files landed at once from outside the Editor, not a code or
    namespace-collision problem (separately verified with a standalone
    dotnet test that a class and its containing namespace sharing a name,
    e.g. NAV.Gameplay.Inventory.Inventory, compiles and resolves fine).
    Fix is Editor-side only: Ctrl+R (Assets → Refresh) to force a
    rescan, or Reimport the file directly. No code changed.
-   Fix (playtest feedback): PlayerInteractor's range was measured along the
    raycast (camera position -> hit), so in third person --- where the
    camera sits well behind/above the player --- most of the "3 meters"
    budget was consumed just reaching the character, and objects near the
    player often fell outside range unless they were also close to the
    camera. Aiming still originates from the camera (avoids the player's
    own collider blocking the ray), but range is now checked as the
    distance from the player's position to the hit point instead of ray
    length. Added a separate, more generous `_maxAimDistance` (default 15m)
    to bound the raycast itself.
-   Manual Unity Editor wiring (Player GameObject, CharacterController,
    Ground plane, CameraTarget, Main Camera assignment) still needs to be
    performed by the human developer in SampleScene --- see instructions
    given alongside this milestone.
-   Fix (playtest feedback): PlayerMotor no longer rotates the body toward
    the raw camera-relative move-input direction (was causing the character
    to snap-turn on strafe, read by the developer as "the camera is tied to
    movement"). Body yaw now tracks the camera's yaw directly every frame;
    the camera itself remains fully independent (mouse-controlled, follows
    only the player's position). Strafing (A/D) now moves sideways without
    reorienting the character.
-   Investigated a reported "camera pitch doesn't work" issue at length.
    Root cause was twofold: (1) the initial Min/Max Pitch range (-30/70) was
    easy to pin at its "look up" limit during repeated one-directional
    testing, making further input look like a no-op; widened defaults to
    -60/80 in ThirdPersonCameraController. (2) The developer
    was checking CameraTarget's own rotation as if it were the camera --- it
    isn't a Camera, it's a position-only pivot child of Player, and by
    design only yaws (matches the player body's yaw), never pitches. The
    actual Main Camera (holding ThirdPersonCameraController) was confirmed
    by the developer to rotate correctly on all axes. No code bug; milestone
    verified working end-to-end.
-   Actual root cause (found after the above): a Camera + AudioListener had
    accidentally been added directly to CameraTarget (child of Player) while
    following the setup steps. Since CameraTarget inherits Player's yaw-only
    body rotation, that stray camera only ever appeared to pitch
    horizontally, and it was apparently the one being rendered to the Game
    view instead of the real Main Camera. Fixed by removing the stray
    Camera/AudioListener from CameraTarget (it is now a plain Transform
    again, position-only, as designed). Developer confirmed vertical look
    now works correctly in the Game view. Player Foundation increment 1 is
    fully verified end-to-end.
-   Player Foundation increment 2: sprint stamina. Added PlayerStaminaStats
    (max stamina, drain/sec while sprinting, regen/sec, regen delay after
    sprint stops, minimum stamina required to resume sprinting after
    hitting zero) and PlayerStamina (drives current stamina + CanSprint
    hysteresis). PlayerMotor now asks PlayerStamina.TickSprint() each frame
    instead of just checking the Sprint button, so sprint automatically
    cuts out at 0 stamina and can't restart until stamina recovers past the
    minimum threshold. Exposed on PlayerDebugHud for verification. Not yet
    done: no stamina cost for anything besides sprinting (jump/attack
    stamina costs are future work), no UI stamina bar (still OnGUI debug
    only --- real UI is Inventory-phase work).
-   Inventory UI increment (UI Toolkit, developer's choice over uGUI):
    added `InventoryUIController` (Scripts/UI) plus `InventoryPanel.uxml`/
    `.uss` (same folder) --- a fixed grid of slot elements bound to
    `PlayerInventory`/`Inventory.Changed`. Added a `ToggleInventory`
    input action (Player map, `I` key / gamepad Select) to
    `InputSystem_Actions.inputactions` and
    `PlayerInputHandler.ToggleInventoryPerformed`. Toggling the panel
    also unlocks/relocks the cursor. Movement is intentionally NOT
    blocked while the panel is open (documented limitation, not a bug).
    NOT YET CONFIRMED --- needs Panel Settings asset + UIDocument
    GameObject creation and wiring in the Editor before it can be
    playtested; see the developer instructions.
-   Fix: `InventoryUIController` referenced the bare `Cursor` type, which
    is ambiguous between `UnityEngine.Cursor` and
    `UnityEngine.UIElements.Cursor` once the file imports
    `UnityEngine.UIElements` --- qualified as `UnityEngine.Cursor`.
-   Developer confirmed the Inventory UI increment (Panel Settings +
    InventoryUI GameObject created and wired, toggle/pickup/close
    playtest verified).
-   Gathering increment 1: added `ResourceNodeDefinition`
    (ScriptableObject: drop `ItemDefinition`, amount per hit, hits to
    deplete) and `ResourceNode` (Scripts/Gameplay/Items, `IInteractable`,
    same folder/pattern as `ItemPickup` since a resource node is
    conceptually still item-source data --- no new folder needed). Each
    Interact() is one gather "hit": adds `AmountPerHit` of the drop item
    to the interactor's `PlayerInventory`, decrements a remaining-hits
    counter, shrinks the node slightly as placeholder feedback, and
    destroys the node on depletion. No tool/axe/pickaxe gating (no
    Equipment system yet), no respawn/persistence (needs Save system),
    no real VFX/audio --- all explicitly deferred, not overlooked. NOT
    YET CONFIRMED --- needs a `ResourceNodeDefinition` asset and a test
    node placed in SampleScene; see the developer instructions.
-   Fix (playtest feedback): the camera kept turning while the
    inventory panel was open, since `ThirdPersonCameraController` read
    mouse-look input every frame regardless of any UI. Added
    `PlayerInputHandler.InputSuspended`/`SetInputSuspended` --- while
    true, Move/Look/Sprint read as zero/false and Jump/Interact stop
    firing (ToggleInventory itself is unaffected, so the panel can
    still be closed). `InventoryUIController.SetVisible` now calls this
    alongside the cursor lock toggle. No Editor wiring changes needed
    (no new serialized fields); code-only fix.
-   Refinement (playtest feedback): freezing the camera while the
    inventory panel is open shouldn't also freeze the character.
    Renamed `PlayerInputHandler.InputSuspended`/`SetInputSuspended` to
    `MenuOpen`/`SetMenuOpen` and narrowed its effect: Move always reads
    normally now; `MenuOpen` only zeroes Look and suppresses Sprint/
    Jump/Interact. Developer confirmed: camera stays still, character
    still walks, with the panel open.
-   Developer confirmed Gathering increment 1: created
    `TreeWoodNode.asset` (Drop Item: Wood, Amount Per Hit: 1, Hits To
    Deplete: 3) and `TestResourceNode_Tree` in SampleScene, verified
    gathering deposits Wood into the inventory and the node depletes
    after 3 hits.
-   Second resource node content (developer request, not a new
    system): added an ItemDefinition + ResourceNodeDefinition pair,
    hand-authored directly the same way Wood.asset originally was.
-   Developer built and confirmed the second resource themselves,
    renaming the assets along the way: item
    `ScriptableObjects/Items/Rock.asset` (id `Rock`, stack size 20,
    weight 5) dropped by node definition
    `Scripts/Gameplay/Items/StoneRockNode.asset` (display name
    "Stone", Amount Per Hit 1, Hits To Deplete 10), placed in
    SampleScene as `TestResourceNode_Stone`. Gathering increment 1 is
    now fully confirmed end-to-end with two working resources.
    Gathering is demonstrably functional per the Core Rule; moved on
    to the next development-order stage, Crafting.
-   Crafting increment 1: added `RecipeDefinition` + `RecipeIngredient`
    (Scripts/Gameplay/Crafting --- ingredient list, output item/amount,
    `CanCraft`/`TryCraft` against an `Inventory`) and `PlayerCrafting`
    (same folder, mirrors PlayerInventory: fixed serialized list of
    known recipes, no unlock system yet, no workbench gating yet ---
    both explicitly deferred to their own later roadmap items). Added
    `CraftingUIController` + `CraftingPanel.uxml`/`.uss` (Scripts/UI),
    a second UI Toolkit panel following the InventoryUI pattern,
    toggled by a new `ToggleCrafting` action (`K` / gamepad West) added
    to `InputSystem_Actions.inputactions`; lists known recipes with
    live "have/need" ingredient costs and a Craft button, disabled
    when unaffordable. Since both panels are full-screen modal
    overlays, opening one now closes the other (`Hide()` added to both
    controllers, wired via a new optional cross-reference on each).
    Refactored `PlayerInputHandler.MenuOpen` from a bool to an internal
    request count so two panels closing each other can't clobber the
    shared "is a modal open" state --- `SetMenuOpen(bool)`'s signature
    and behavior are unchanged for existing callers, this is
    internal-only. Added placeholder content (final recipes are "Not
    Yet Decided"): `ScriptableObjects/Items/StoneAxe.asset` (Tool) and
    `ScriptableObjects/Recipes/StoneAxeRecipe.asset` (3x Wood + 2x Rock
    -> 1x Stone Axe), hand-authored the same way Wood/Rock were. Added
    `Scripts/Editor/CraftingSanityChecks.cs` (same editor-utility
    pattern as ItemStackSanityChecks/InventorySanityChecks) covering
    CanCraft/TryCraft. NOT YET CONFIRMED --- needs `PlayerCrafting`
    added to Player, a Panel Settings + UIDocument for the crafting
    panel, and the two panel controllers cross-wired; see
    UNITY_SETUP_NEXT_STEPS.md Step 11.
-   Fix: `RecipeDefinition.CanCraft`/`TryCraft` failed to compile --
    `error CS0118: 'Inventory' is a namespace but is used like a type`.
    Same root cause as the incident logged for the original
    Inventory/PlayerInventory work (a class and its containing
    namespace sharing the name `Inventory`), but triggered differently
    this time: `RecipeDefinition.cs` lives in `NAV.Gameplay.Crafting`,
    a *sibling* of `NAV.Gameplay.Inventory` under the same parent
    (`NAV.Gameplay`), and C# resolves a bare `Inventory` type there to
    that sibling namespace before it considers the class imported via
    `using`. `ResourceNode`/`ItemPickup` never hit this because they
    only ever access `.Inventory` as a member
    (`playerInventory.Inventory`), never declare a parameter of bare
    type `Inventory`. Fixed by fully qualifying the two parameter
    types as `NAV.Gameplay.Inventory.Inventory` instead of importing
    the namespace; no behavior change.
-   Developer confirmed Crafting increment 1 end-to-end (Step 11
    playtest: craft Stone Axe, panels closing each other, live
    affordability).
-   Inventory/Crafting rework (developer's 5-part request): Inventory
    and Crafting panels are no longer full-screen mutually-exclusive
    modals - both are now small panels anchored left (Inventory) and
    right (Crafting), able to stay open together without covering the
    player. Added LMB drag-and-drop within the inventory grid
    (`Inventory.MoveSlot`) and drag-out-to-drop-in-world
    (`Inventory.RemoveFromSlot` + `PlayerInventory.DropItem`, spawning
    a new `ItemDefinition.WorldPrefab`). Added a real weight system
    (`Inventory.MaxWeight`/`TotalWeight`/`IsOverloaded`, weight-aware
    `AddItem`, shown in the panel) that slows movement
    (`PlayerMovementStats.OverloadSpeedMultiplier`) and passively
    drains stamina (`PlayerStaminaStats.OverloadDrainPerSecond`,
    `PlayerStamina.TickSprint` gained an `isOverloaded` parameter) once
    carried weight hits the cap. `ItemPickup` is now
    `[RequireComponent(typeof(Rigidbody))]` so every pickup (hand-placed
    or dropped) has real physics instead of floating in place. Fix
    required by panels coexisting: cursor lock/visibility moved out of
    each panel controller and into `PlayerInputHandler.SetMenuOpen`
    itself (driven by its open-panel request count transitioning to/from
    zero), since either panel closing independently used to re-lock the
    cursor even while the other was still open. Extended
    `InventorySanityChecks.cs` with coverage for `MoveSlot`,
    `RemoveFromSlot`, and weight-limited `AddItem`. NOT YET CONFIRMED
    --- needs `PlayerMotor.Inventory` wired to Player, a generic
    `ItemPickup_Generic` prefab created and assigned as `WorldPrefab` on
    Wood/Rock/StoneAxe, and the full playtest; see
    UNITY_SETUP_NEXT_STEPS.md Step 12.
-   Developer confirmed Step 12 end-to-end (including the screenshot-
    driven panel reposition and the movement-gated/sprint-blocked
    overload refinement). Inventory/Crafting UX is closed; moved on to
    the next development-order stage, Workbench.
-   Workbench increment 1: added `WorkbenchDefinition` + `Workbench`
    (Scripts/Gameplay/Crafting) - a trigger-based (not raycast)
    proximity system, since crafting near a bench shouldn't require
    looking at it. `RecipeDefinition` gained `RequiredWorkbenchTier`
    (default 0, backward compatible); `CanCraft`/`TryCraft` both take
    a new `availableWorkbenchTier` argument. `PlayerCrafting` tracks
    nearby Workbenches (registered via their own trigger events, no
    per-frame scan) as `NearbyWorkbenchTier` +
    `NearbyWorkbenchChanged`. `CraftingUIController` shows a
    `Requires Workbench (Tier N)` line per gated recipe, colored by
    whether it's currently satisfied. `StoneAxeRecipe.asset` now
    requires Tier 1 (via the new `ScriptableObjects/Workbenches/
    BasicWorkbench.asset`, Tier 1/Range 4) so the existing recipe
    demonstrates the gating directly. Extended
    `CraftingSanityChecks.cs` with tier-gating coverage. NOT YET
    CONFIRMED --- needs a `TestWorkbench_Basic` object in SampleScene;
    see UNITY_SETUP_NEXT_STEPS.md Step 13.
-   Developer confirmed Step 13 (Workbench) and the Valheim-style
    two-column crafting panel rework. Workbench increment 1 fully
    closed. Developer asked to pause before starting Building.

### v0.1 --- 2026-08-26

-   Developer said go on Building (Phase 5). Building increment 1:
    added `BuildingPieceDefinition` + `BuildingPiece` + `PlayerBuilding`
    (Scripts/Gameplay/Building) - ghost-preview placement (clones the
    selected piece's own prefab, disables its colliders, tints it via a
    shared valid/invalid material), rotation, cycling between known
    pieces, cost-gated building (reuses `RecipeIngredient` from
    Crafting), and demolish (`BuildingPiece` is `IInteractable`, E to
    remove, no refund yet). Reused three previously-unused input
    actions from the project template (`Attack`/LMB for place,
    `Next`/`Previous` for cycling) and added two new ones
    (`ToggleBuild` - `B`/gamepad right shoulder, `RotatePiece` -
    `R`/gamepad left shoulder) to `InputSystem_Actions.inputactions`;
    `PlayerInputHandler` exposes all five as events, with
    Attack/RotatePiece/CycleNext/CyclePrevious suppressed while
    `MenuOpen` (same treatment as Jump/Interact) and ToggleBuild not
    suppressed (same treatment as ToggleInventory/ToggleCrafting).
    Snapping, Save building state, and Basic structural validation are
    explicit Roadmap Phase 5 items left out of this increment -
    "Placement validation" here means only "the aim ray hit something
    within range." No dedicated Building UI panel; piece
    selection/cost/validity surfaces through a new `PlayerDebugHud`
    `Build: ...` line, same as Gathering increment 1 shipping without
    its own UI. NOT YET CONFIRMED --- needs two placeholder
    `BuildingPieceDefinition` assets + Cube-based prefabs, two ghost
    materials, and `PlayerBuilding` wired onto Player; see
    UNITY_SETUP_NEXT_STEPS.md Step 14.

Developer confirmed Step 14 works, but reported two problems from
playtesting: (1) placed pieces sink halfway into the ground - the
ghost/real piece was positioned with the raycast hit point as its
pivot, but a Cube's pivot is its *center*, so half the piece ends up
below the surface it's standing on; separately, `_maxPlacementDistance`
(8m) felt too short. (2) Explicit request for Valheim-style connection
between pieces (a wall attaching to a foundation's edge, pillars too).

Building increment 2 (fixes + basic snapping):
- Ground-anchor fix: `PlayerBuilding` now computes each selected
  piece's half-height once per ghost spawn (`ComputeHalfHeight`, from
  the union of its colliders' bounds, read right after `Instantiate`
  while the ghost still sits at the identity transform) and offsets
  the placement position upward by that amount, so a piece's *bottom*
  sits on the raycast hit point instead of its center. Assumes pieces
  only ever yaw (RotatePiece is Y-axis only), which holds for every
  piece so far.
- `_maxPlacementDistance` default raised 8m -> 15m, matching
  `PlayerInteractor._maxAimDistance`'s existing convention for "how far
  the player can reach by looking." NOTE: this is a serialized field -
  the developer's Player GameObject already has `8` baked in from Step
  14 and needs updating by hand in the Inspector; a code default change
  alone doesn't touch an already-serialized value.
- Basic snapping: added `BuildingSnapPoint` (Scripts/Gameplay/Building)
  - a plain marker component (with an editor-only gizmo) placed by hand
  as child Transforms on a piece's prefab at the points that should be
  able to connect (e.g. a wall's two bottom corners, a foundation's
  four top-edge midpoints). No "socket type"/compatibility rules - any
  snap point can pull any other snap point into alignment, matching the
  smallest-useful-version-first approach used everywhere else in this
  project. `BuildingPiece` now caches its own `SnapPoints` (children,
  read once in Awake) and maintains a static `AllPieces` registry
  (added in `Configure`/`OnEnable` when `Definition` is set, removed in
  `OnDisable`) so PlayerBuilding doesn't need a per-frame
  `FindObjectsByType` scan - only Configure()d/placed pieces register,
  so ghost previews (which are never Configure()d) never pollute it.
  `PlayerBuilding.TryApplySnap` runs every frame the ghost is active:
  for every placed piece within `_snapSearchRadius` (6m, a cheap
  broad-phase distance cull before touching any actual snap points), it
  finds the closest (ghost snap point, placed snap point) pair; if that
  distance is under `_snapRadius` (0.75m) the whole ghost is translated
  so the two points coincide exactly. Position-only - rotation is NOT
  auto-aligned to the target socket; the player still rotates manually
  with RotatePiece and only the position gets pulled into place once
  close enough. Exposed as `PlayerBuilding.IsSnapped`, shown in
  `PlayerDebugHud`'s `Build: ...` line (`snapped: True/False`) for
  verification.
- Auto-orienting rotation to match a socket's facing, and any real
  socket-type/compatibility system, are both explicitly deferred
  refinements on top of this basic version, not overlooked.

NOT YET CONFIRMED --- needs the Player Inspector's Max Placement
Distance updated, and BuildingSnapPoint children added to the two
existing test prefabs (WoodWall/WoodFoundation) at specific local
positions; see UNITY_SETUP_NEXT_STEPS.md Step 15.

Incident: developer playtested Step 15 with the ground-anchor fix
already in place and the wall was still sinking into the ground -
identical symptom to the original bug. Root cause: `_pieceHalfHeight`
was computed from `Collider.bounds` in `SpawnGhost`, but that
computation ran *after* the loop that disables the ghost's colliders
(`col.enabled = false`) a few lines above it - a disabled Collider's
`.bounds` collapses to zero in Unity, so the "lift the piece up by its
half-height" offset silently became a no-op and the ghost's pivot
landed back on the raycast hit point exactly as before the fix, with
no compile error or warning to flag it. Fixed by moving the bounds
computation to immediately after `Instantiate` (before anything touches
the colliders) and switching it from `Collider.bounds` to
`Renderer.bounds` - the visible mesh, not the (soon-to-be-disabled)
collider, is what actually needs to sit on the surface. No behavior
change to snapping or any other part of increment 2.

Developer confirmed snapping pulls position correctly, but reported the
rotation doesn't lock to match the piece it's snapping to - two
foundations would touch corner-to-corner but sit at an arbitrary angle
instead of parallel. Expected: `TryApplySnap` was position-only by
design (see the increment 2 entry below - rotation was explicitly left
manual). Extended it: on snap, the ghost's rotation is now set to the
*target snap point's own world rotation* (parent piece rotation
composed with that point's own local rotation), not just translated -
position is then translated using the snap points' post-rotation world
positions (rotating first, since it moves every child snap point).
Using the target *point's* rotation rather than the target *piece's*
rotation matters: it lets a single foundation orient an attaching wall
correctly regardless of which of its four edges (running along local X
vs local Z) the wall is snapping to, as long as each snap point's own
local rotation is authored to match its edge's direction. This needs
the developer to add a Rotation to the two side-facing foundation snap
points from Step 15 (`SnapPoint_East`/`SnapPoint_West`, both `(0, 90,
0)`) - the north/south ones and both wall points stay at the default
`(0, 0, 0)`; see UNITY_SETUP_NEXT_STEPS.md Step 16.

Developer confirmed Step 16: pieces now snap into position AND
rotation correctly (parallel foundations, walls lying flush along
whichever edge). Building increment 2 works end-to-end.

Per the developer's explicit request, Building is deliberately **not**
being marked "done"/closed the way Workbench was - see the new
"Technical Debt" section above for the full list of known gaps
(snapping has no socket-type system and is entirely hand-authored, no
structural validation, no save/load, no refund on demolish, no
dedicated UI). Treat Building as functional-but-basic; revisit that
list before/while doing further work on it. Not starting Combat (the
next Core Rule stage) automatically - wait for the developer to say go,
same as the pause before Building itself started.
-   Building increment 2: fixed pieces sinking into the ground
    (position now anchors the piece's bottom, not its center, to the
    raycast hit point) and raised placement reach 8m -> 15m. Added
    basic Valheim-style snapping: `BuildingSnapPoint` marker children +
    a `BuildingPiece.AllPieces` registry + `PlayerBuilding.TryApplySnap`
    pull the ghost's position onto the nearest matching snap point
    within radius. Position-only, no socket types, rotation still
    manual - explicitly a first version. NOT YET CONFIRMED - see
    UNITY_SETUP_NEXT_STEPS.md Step 15.
-   Fix: the ground-anchor fix from Building increment 2 didn't
    actually work - `_pieceHalfHeight` was read from `Collider.bounds`
    after the ghost's colliders were already disabled, and a disabled
    Collider's `.bounds` collapses to zero, so pieces kept sinking
    exactly as before. Moved the bounds read to immediately after
    `Instantiate` and switched to `Renderer.bounds`.
-   Building: `TryApplySnap` now also rotates the ghost to match the
    target snap point's own world rotation (not just translating
    position), so snapped pieces end up correctly oriented - e.g. two
    foundations parallel instead of touching at an arbitrary angle.
    Needs a Rotation added to the two side-facing foundation snap
    points (`SnapPoint_East`/`SnapPoint_West`, both `(0, 90, 0)`); see
    UNITY_SETUP_NEXT_STEPS.md Step 16.
-   Developer confirmed Step 16 - snapping now aligns both position
    and rotation correctly. Building increment 2 works end-to-end, but
    at the developer's explicit request it is *not* being marked
    "done" the way Workbench was - added a new "Technical Debt"
    section listing Building's known gaps (snapping has no
    socket-type system, no structural validation, no save/load, no
    demolish refund, no dedicated UI) to revisit before/while doing
    further Building work. Not auto-starting Combat (the next Core
    Rule stage) - waiting for the developer to say go.
-   Player HUD (developer request, UI Toolkit): added minimal
    `PlayerHealthStats`/`PlayerHealth` (current/max HP + TakeDamage/
    Heal only - explicitly not the Phase 6 Health system, see
    "Technical Debt") and `PlayerStamina.IsDraining`. Added
    `PlayerHudController` + `PlayerHud.uxml`/`.uss` (Scripts/UI):
    always-on (not toggled), 24px-from-edge anchored HP bar (bottom-
    left, vertical), stamina bar (bottom-center, horizontal, visible
    only while `IsDraining`), and a 7-slot hotbar (top-left,
    horizontal, read-only mirror of `PlayerInventory.Inventory`'s
    first 7 slots). NOT YET CONFIRMED - see UNITY_SETUP_NEXT_STEPS.md
    Step 17.
-   Developer confirmed Step 17. Refinement: stamina bar now stays
    visible until fully restored (was: only while `IsDraining`) and
    fades via an animated `opacity` USS transition instead of an
    instant `display` toggle.
-   Refinement: hotbar changed from 7 slots to 6, matching
    `InventoryPanel`'s per-row column count (its 400px grid max-width
    wraps at 6 slots of 56px+8px margin each) so the hotbar's width
    lines up with the inventory grid's, at the developer's request.
    `.hotbar-slot` margin changed from right-only to all sides to match
    `.inventory-slot` exactly.
-   Main menu + loading screen (developer request): added
    `Scripts/Core/SceneLoader.cs` (first Core-layer script - async
    scene load by name with progress reporting, minimum display
    duration so a fast load doesn't flash), `MainMenuUIController` +
    `MainMenuPanel.uxml`/`.uss` (Play/Quit, no Continue/Settings - no
    save/settings systems exist yet), and `LoadingScreenUIController` +
    `LoadingScreenPanel.uxml`/`.uss` (progress bar), all Scripts/UI,
    same dark-wood/gold palette and UIDocument-per-controller pattern
    as every other panel. Introduces the project's first second scene
    (`MainMenu`, alongside `SampleScene`, both in `Assets/Scenes/`) -
    Build Settings order `MainMenu` (0) then `SampleScene` (1).
    `SampleScene` itself unchanged; still directly playable for
    gameplay-system testing. NOT YET CONFIRMED - see
    UNITY_SETUP_NEXT_STEPS.md Step 18.
-   ESC pause (developer request): new `Pause` input action (Escape/
    gamepad Start) + `PlayerInputHandler.PausePerformed`. Added
    `PauseUIController` + `PausePanel.uxml`/`.uss` (Resume / Leave to
    Main Menu), lives in `SampleScene` only. Sets `Time.timeScale = 0`
    while open (real gameplay halt, not just input suppression) and
    reuses `SetMenuOpen`'s request-counted cursor/camera-freeze.
    Leave to Main Menu resets `timeScale` and loads `MainMenu` directly
    (no loading-screen hop for this direction). Escape does not force-
    close Inventory/Crafting first - pause just draws on top (needs
    higher UIDocument Sort Order). NOT YET CONFIRMED - see
    UNITY_SETUP_NEXT_STEPS.md Step 19.
-   Refinement: loading screen progress bar read as static (Unity's
    real `AsyncOperation.progress` jumps straight to 1 for today's
    near-empty `SampleScene`). Fill now eases toward the target instead
    of snapping, a shimmer sweeps the track continuously, and the
    "Loading" label cycles an animated ellipsis - all independent of
    real progress, purely so the screen reads as active. Code/UXML/USS
    only, no new Editor wiring.
-   Developer confirmed Steps 18 and 19, and the loading-screen
    animation refinement, all end-to-end. Main menu, loading screen,
    and ESC pause are done. Per the developer's request, pausing here -
    next unstarted Core Rule stage (**Combat**, Phase 7) waits for an
    explicit go-ahead.

### v0.1 --- 2026-08-31

-   Developer said go on Combat (Phase 7). Combat increment 1: added
    `IDamageable` + `WeaponDefinition` + `PlayerCombat` + `CombatDummy`
    (Scripts/Gameplay/Combat) - the full Phase 7 checklist (damage,
    hit detection, melee attacks, weapon definitions, blocking,
    parrying, stamina interaction) in one increment, since the pieces
    are too coupled to verify separately. `PlayerCombat` implements
    `IDamageable` itself (not `PlayerHealth`) so block/parry mitigation
    has one place to live before a hit reaches `PlayerHealth.TakeDamage`.
    Attack is a camera-forward raycast (same idiom as
    `PlayerInteractor`/`PlayerBuilding`), gated by weapon cooldown/range
    and stamina; Attack no-ops while `PlayerBuilding.IsBuildModeActive`
    so LMB stays exclusive to one tool/mode at a time. Blocking is a new
    held `Block` action (RMB/gamepad left trigger,
    `PlayerInputHandler.BlockHeld`); a hit within the weapon's
    `ParryWindowSeconds` of Block starting is a full-negation parry,
    otherwise a held block reduces damage and costs stamina.
    `PlayerStamina` gained `Spend(amount)` for one-time costs, no change
    to `TickSprint`. `CombatDummy` is a `DebugInteractable`-style
    placeholder target with its own HP that periodically counter-attacks
    anything `IDamageable` in its trigger radius - explicitly not a
    Creature/AI system (Phase 8 is still separate, later work). Added
    `ScriptableObjects/Weapons/StoneSword.asset` (placeholder weapon
    content, hand-authored the same way as Wood/Rock/StoneAxe/
    BasicWorkbench) and a `PlayerDebugHud` combat line. NOT YET
    CONFIRMED - needs `PlayerCombat` added to Player and a
    `CombatDummy_Basic` test object in SampleScene; see
    `UNITY_SETUP_NEXT_STEPS.md` Step 20.
-   Fix: `PlayerCombat`'s attack raycast measured range as raw ray
    length from the camera, the same bug already fixed once for
    `PlayerInteractor` - in third person most of a short range was
    consumed just reaching the player from the camera. Fixed the same
    way (range now checked as distance from the player's position to
    the hit point, ray itself casts out to a new `_maxAimDistance`).
    Also added Debug.Log lines for the miss/no-IDamageable cases,
    previously silent.
-   Content design: added `ITEMS_AND_CRAFTING_v0.1.md` - a draft
    6-tier item/resource/crafting-station plan (Wood/Stone -> Copper/
    Bronze -> Iron -> Silver -> Bulat -> Skymetal/"Titanium"), each
    tier gated behind a matching Workbench tier, Hammer as the main
    building-tool progression, plus an explicit list of what needs a
    separate architecture decision before implementation.
-   Tier 1 content increment: added `Flint`/`Resin` (resources) with
    `FlintDeposit` (gathering node), and `WoodHammer`/`StonePickaxe`
    (tools) with `WoodHammerRecipe` (no workbench required)/
    `StonePickaxeRecipe` (Workbench Tier 1, mirrors `StoneAxeRecipe`) -
    pure content, no code changes. Setup steps in a new separate file
    per the developer's request: `UNITY_SETUP_TIER1_ITEMS.md`. NOT YET
    CONFIRMED.
-   Multi-drop resource nodes: `ResourceNodeDefinition` now holds a
    list of `ResourceNodeDrop` (item + amount + independent chance)
    instead of one fixed item, so a single node/hit can yield several
    different items - requested so Resin didn't need its own dedicated
    node when it's conceptually part of the tree. `ResourceNode.
    Interact()` rolls each drop independently per hit.
    `StoneRockNode`/`FlintDeposit` migrated 1:1 (single 100%-chance
    drop, unchanged behavior); `TreeWoodNode` gained Resin as a 25%-
    chance second drop alongside Wood. Deleted the now-unnecessary
    standalone `ResinNode.asset`. NOT YET CONFIRMED.
-   Depletion-drop rework: gathering no longer adds items straight to
    inventory per hit. Interim hits only give shrink feedback; the hit
    that fully depletes a node destroys it and scatters its
    `Drops` into the world as physical `ItemPickup` objects (small
    random scatter + physics impulse) the player must walk over and
    pick up individually - matches "a felled tree drops its yield on
    the ground" instead of auto-filling the inventory. Extracted the
    spawn logic into a shared `ItemPickup.SpawnInWorld(...)`, reused by
    both `ResourceNode` and the pre-existing `PlayerInventory.DropItem`
    (unchanged behavior there). `ResourceNodeDrop.AmountPerHit` renamed
    to `Amount` (now a total-on-depletion quantity, not per-hit).
    Requires `Flint`/`Resin` to have a `WorldPrefab` assigned before
    gathering works at all now (previously only dropping needed it) -
    `UNITY_SETUP_TIER1_ITEMS.md` gained a required "Шаг 0" to create one
    and assign it. NOT YET CONFIRMED.
-   Character animation: developer imported a Humanoid character model
    + animation pack (`Assets/Kevin Iglesias/`). Confirmed
    `PlayerMotor` already locks body yaw to camera yaw (no code change
    needed for "always faces camera"). Added `PlayerAnimator`
    (Scripts/Presentation/Animation) feeding a to-be-built Animator
    Controller's MoveX/MoveY/IsSprinting/Grounded from existing
    movement state, damped for smooth blending. Animator Controller
    itself (2D Freeform Directional Locomotion + Sprint blend trees,
    Jump state) is Editor-graph work, documented step-by-step in a new
    separate file `UNITY_SETUP_ANIMATION.md` rather than hand-authored.
    NOT YET CONFIRMED.

### v0.1 --- 2026-09-01

-   Investigated attack/block/gather/build animations (developer's next
    request after locomotion). Blocked: the imported animation pack has
    no clips for any of these, only locomotion + conversation + two
    static hand poses - flagged to the developer, no Animator/code
    changes made, waiting on how to proceed (source clips vs.
    placeholder-motion graph now).
-   Aim crosshair (developer's redirect - more immediately useful than
    the animation work above): added a center-screen ring+dot reticle
    to the existing always-on `PlayerHud`, color-coded by aim state
    (build validity > interactable > attackable target > neutral),
    hidden while a modal panel has cursor focus. New
    `PlayerCombat.HasTargetInSight` (non-mutating aim/range query,
    mirrors the real attack raycast) is the only new gameplay logic;
    everything else reuses `PlayerInteractor`/`PlayerBuilding` state
    that already existed. `PlayerHudController` gained required
    InputHandler/Interactor/Combat fields and an optional Building
    field. NOT YET CONFIRMED - see the new addendum to
    `UNITY_SETUP_NEXT_STEPS.md` Step 17.
-   Developer confirmed Tier 1 content end-to-end (Flint/Resin
    gathering incl. the WorldPrefab placeholder fix, WoodHammer/
    StonePickaxe recipes, and the crosshair's new PlayerHudController
    fields). Tier 1 (per `ITEMS_AND_CRAFTING_v0.1.md`) is closed except
    for its explicitly-deferred remainder (Wood Club, Wood Bow + Stone
    Arrow, Hide Armor, Door/Roof/Palisade) - picking up items/crafting
    work again, direction to be confirmed with the developer.
-   Building content: added `WoodDoor`/`WoodRoof`/`WoodPalisade`
    (pure content, no code change - existing BuildingPiece/
    BuildingSnapPoint classes are already generic). Door is a same-size
    non-opening stand-in for `WoodWall` (opening is a future interaction
    mechanic, not content); Roof mirrors Foundation's shape with its
    snap points on the underside so it can attach on top of things;
    Palisade is a new tall/thin standalone shape for perimeter chains.
    `WoodWall` gained two more snap points (top corners) so Roof can
    attach directly to a wall, not just a foundation. NOT YET CONFIRMED
    - see `UNITY_SETUP_NEXT_STEPS.md` Step 21.

### v0.1 --- 2026-09-04

-   Closed out the remaining Building content from the 2026-09-01 session:
    `WoodDoorPiece` (Scripts/Gameplay/Building content, no code change --
    `BuildingPieceDefinition`/`BuildingPiece`/`BuildingSnapPoint` are
    already fully generic). Found while resuming this work that the
    2026-09-01 session's own plan (`UNITY_SETUP_NEXT_STEPS.md` Step 21)
    had been only partially carried out: `WoodRoofPiece`/`WoodPalisadePiece`
    existed and were already in `PlayerBuilding.Known Pieces`, but
    `WoodDoorPiece`/`WoodDoor` didn't exist at all, and `WoodWall` was
    still missing the `SnapPoint_TopLeft`/`SnapPoint_TopRight` points
    Step 21 called for (needed for Roof to attach to a Wall's top, not
    just a Foundation) -- both gaps are now fixed.
-   `WoodDoor` (`Assets/NAV/Prefabs/Build/WoodDoor.prefab`): a direct
    duplicate of `WoodWall` (same `(2, 2, 0.2)` scale, same BoxCollider,
    same three bottom snap points -- `SnapPoint_Bottom`/`BottomLeft`/
    `BottomRight`) so it occupies exactly a wall's opening and snaps to
    the same Foundation/Wall points. Per the existing design note (see
    `UNITY_SETUP_NEXT_STEPS.md` Step 21.1): this is **not** an openable
    door, just a same-size wall-slot filler -- real open/close is a
    separate interaction-mechanic decision, not started.
    `WoodDoorPiece.asset` (Display Name "Wood Door", Cost: Wood x4,
    Prefab: WoodDoor) added to `Assets/NAV/ScriptableObjects/Building/`.
-   `WoodWall.prefab` gained the two missing top snap points
    (`SnapPoint_TopLeft` at `(-0.5, 0.5, 0)`, `SnapPoint_TopRight` at
    `(0.5, 0.5, 0)`), matching the local positions Step 21 specified --
    `WoodRoof` can now actually snap onto a placed Wall's top edge, not
    only a Foundation's.
-   `PlayerBuilding.Known Pieces` on the `Player` GameObject in
    `SampleScene` extended from 4 to 5 entries, adding `WoodDoorPiece`
    alongside the existing `WoodFoundationPiece`/`WoodWallPiece`/
    `WoodPalisadePiece`/`WoodRoofPiece`. Scene saved. Compiles clean, no
    Console errors.
-   NOT YET CONFIRMED -- needs an in-Editor playtest (place a Foundation,
    a Wall on one edge, a Door on another edge of the same Foundation,
    a Roof snapped onto the Wall's new top points, and a couple of
    Palisades chained in a row; demolish a piece or two to confirm E
    still works on the new types). This closes
    `ITEMS_AND_CRAFTING_v0.1.md` section 4's Door/Roof/Palisade item --
    per the Core Rule, Building itself is still the functional-but-basic
    state described in the Technical Debt section above (no structural
    validation/save/refund/dedicated UI), unchanged by this increment.

-   Bug report (developer): after building a Roof, every other piece
    stopped snapping to anything. Investigated `WoodRoof.prefab` and
    found it was never actually in the clean state its own setup docs
    (Step 21.2) describe -- its root Transform had a baked-in 45-degree
    X rotation, a stray world position, and scale `(2, 0.1, 2.4)`
    instead of the documented `(2, 0.2, 2)`, and its four snap points
    were all literally named `SnapPoint` (not North/South/East/West)
    with garbled fractional local coordinates -- consistent with the
    cube having been tilted directly in the Scene view (to preview a
    sloped-roof look) and its snap points hand-dragged into place while
    the parent was already tilted, then the whole thing dragged into
    the project as a prefab without ever resetting its transform.
    `PlayerBuilding.SpawnGhost`/`ComputeHalfHeight` explicitly assumes a
    piece prefab's root sits at identity rotation (`RotatePiece` is
    Y-only, per its own doc comment) -- Roof's baked pitch broke that
    assumption, producing a badly wrong world-space bounds read and
    therefore a badly wrong ghost height offset for Roof specifically;
    separately, its snap points' local coordinates only made geometric
    sense combined with that same 45-degree tilt, so once the placement
    code forces any ghost level (yaw-only) they no longer lined up with
    anything. Not a code bug -- `WoodFoundation`/`WoodPalisade` both
    already sit at clean identity root transforms; `WoodWall`/`WoodDoor`
    carry a harmless stray root *position* (translation doesn't affect
    the bounds read, so it never caused a symptom) but Roof also had
    the rotation, which does. The three Roofs the developer built while
    diagnosing this didn't persist (Play-mode-only Instantiate calls,
    discarded on exiting Play) -- no scene cleanup was needed.
    Fix: rebuilt `WoodRoof.prefab` from scratch to match Step 21.2
    exactly -- identity position/rotation, scale `(2, 0.2, 2)`, and four
    distinctly-named snap points (`SnapPoint_North/South/East/West`) at
    the documented local positions. NOT YET CONFIRMED -- needs the same
    Step 21.5 playtest re-run (Foundation, Wall+Door on its edges, Roof
    snapped onto the Wall's new top points, Palisades chained).

-   Second bug report (developer): after placing a Foundation, neither
    Wall nor Palisade would snap to it at all -- and this was reported
    even for the pieces the Roof fix above didn't touch, so it wasn't
    the same issue. Verified `PlayerBuilding`'s snap-search algorithm
    itself is correct by replaying it directly (reflection, in Play
    mode) against the current (already-fixed) prefabs -- a Wall ghost
    aimed exactly at a Foundation edge point matched at distance 0, so
    the math and current prefab geometry are fine on their own.
    The real bug: every one of the five Building piece prefabs
    (`WoodFoundation`/`WoodWall`/`WoodDoor`/`WoodPalisade`/`WoodRoof`)
    had their `BuildingPiece._definition` field **pre-assigned in the
    prefab asset itself** (e.g. `WoodFoundation.prefab` shipped with
    `_definition: WoodFoundationPiece` already set), instead of being
    left empty and only set at runtime via `Configure()` for real
    placed pieces, per `BuildingPiece`'s own design ("Ghost previews
    never call Configure, so they never appear here"). Because
    `OnEnable` registers into the static `AllPieces` list whenever
    `_definition != null`, a baked-in definition meant every **ghost
    preview** (not just real placed pieces) self-registered the moment
    it was instantiated -- confirmed live: entering Build mode with
    nothing placed anywhere showed `AllPieces.Count == 1` and
    `IsSnapped == True` immediately, matching the developer's exact
    'snapped always True, even with nothing else built' report. Since
    `TryApplySnap`'s closest-pair search included the ghost's own
    (self-registered) points, it always found a same-object match at
    distance 0 -- which, being smaller than any real distance to an
    actual other piece, won every single time and silently "snapped to
    itself" with a zero-length move instead of ever reaching toward a
    real target. This affected every piece type identically, matching
    the developer's "neither Wall nor Palisade" report exactly.
    Not something introduced this session -- likely leaked in whenever
    the definitions were originally hand-authored onto these prefabs
    (same manual-authoring method used throughout this project's
    placeholder content), and apparently pre-dates even the Step 16
    snapping confirmation, meaning that confirmation may have relied
    on aim/timing that happened not to expose it, or regressed
    afterward via an Inspector "Apply to Prefab" on a placed instance.
    Fix: cleared `_definition` back to None on all five piece prefabs.
    Re-verified live (reflection-driven, in Play mode): with nothing
    placed, `AllPieces.Count == 0` and `IsSnapped == False`; after
    placing one real Foundation, `AllPieces.Count == 1` (the real piece
    only); a Wall ghost aimed at the Foundation's edge point correctly
    snapped (`IsSnapped == True`, final position matched the expected
    edge coordinate exactly). No Console errors. Both this fix and the
    Roof fix above are now confirmed working end-to-end via direct
    in-Editor testing (not yet re-confirmed by the developer's own
    manual playtest, but the underlying mechanism is verified sound).
    Worth flagging for future placeholder-content authoring: don't
    assign a BuildingPieceDefinition's own Prefab's `_definition` field
    directly in the prefab Inspector -- it should stay empty.

### v0.1 --- 2026-09-06

-   Developer confirmed `UNITY_SETUP_NEXT_STEPS.md` Step 22 end-to-end
    (Death/Loot). This closes Phase 7 (Combat) except the already-
    deferred Damage feedback item. Per the Core Rule's development
    order, the next unstarted stage is Creatures and AI (Phase 8) -
    waiting for the developer's go-ahead, same pattern as before
    Building/Combat.
-   Developer said go on Creatures (Phase 8). Creatures increment 1:
    added `CreatureDefinition` + `Creature` (new
    `Scripts/Gameplay/AI/` folder) - a `NavMeshAgent`-driven state
    machine (Patrol/Chase/Attack/Search/Return/Flee/Dead), trigger-
    radius perception (same idiom as `Workbench`/`CombatDummy`),
    `IDamageable` implemented like `PlayerCombat`/`CombatDummy`. First
    use of `com.unity.ai.navigation` in the project. Hostile creatures
    chase/attack on detection; neutral creatures only flee once hit
    (GDD 17). On death, scatters `LootDrops` (reusing
    `ResourceNodeDrop`) via the existing `ItemPickup.SpawnInWorld` path
    and despawns after a delay (unlike the reusable `CombatDummy`).
    Placeholder content: `RawMeat.asset` (new Food item, no WorldPrefab
    yet), `WildBoarCreature.asset` (neutral), `ForestWolfCreature.asset`
    (hostile). Implements every Phase 8 checklist item in one pass, same
    approach as Combat increment 1. NOT YET CONFIRMED - needs a baked
    NavMesh, two test creature GameObjects, and a World Prefab for
    RawMeat; see `UNITY_SETUP_NEXT_STEPS.md` Step 23.
-   Developer confirmed Step 23 end-to-end (NavMesh bake, both test
    creatures, RawMeat's World Prefab). Creatures increment 1 (all of
    Phase 8) is closed. Per the Core Rule, the next unstarted stage is
    World (Phase 9) - the largest/riskiest stage yet (procedural
    terrain/biomes/seed); waiting for the developer's go-ahead, likely
    scoped down to a small first slice rather than the full checklist.
-   Developer said go on World (Phase 9), then scope was discussed
    before writing code: Unity Terrain (not hand-rolled mesh), one
    bounded non-streaming Terrain, three biomes (Ocean/Plains/Forest -
    rivers explicitly deferred once the algorithmic cost was explained).
    World increment 1: added `Scripts/World/` (`BiomeDefinition`,
    `WorldGenerationSettings`, `WorldGenerator`) implementing
    `ARCHITECTURE_v0.1.md`'s pipeline (Seed -> Noise -> Heightmap ->
    Land/Water -> Biome Assignment) - seeded via `System.Random` (not
    `UnityEngine.Random`) for reproducibility, two blended Perlin
    layers for height + an independent moisture channel for Plains vs
    Forest, `TerrainData.SetHeights`/`SetAlphamaps`, a placeholder water
    plane at sea level, and a runtime `NavMeshSurface.BuildNavMesh()`
    call once generation finishes (answers the runtime-NavMesh question
    raised during Step 23). Terrain Features/Resources/Vegetation/
    Creatures/POI are later pipeline stages, out of scope here.
    Placeholder data ships with no `TerrainLayer` textures assigned (art
    strategy still "Not Yet Decided"). Setup has the developer build a
    new `WorldGenTest` scene (duplicated from `SampleScene`, old ground/
    test objects stripped, Player/HUD kept) rather than regenerating
    terrain under `SampleScene`'s existing confirmed test setup. NOT YET
    CONFIRMED; see `UNITY_SETUP_NEXT_STEPS.md` Step 24.
-   Developer confirmed generation works (screenshot). Follow-up
    feedback: terrain read as one uniform mountain range despite
    correct biome textures - fixed by making height computation
    biome-first (a shared biome map decides Land/Water/Plains/Forest
    before any detail noise is added, then that noise is scaled by a
    new per-biome `HeightVariation`: Ocean/Plains 0.15, Forest 0.65) and
    softening `WorldGenerationSettings` defaults (MaxHeight 60->40,
    HeightNoiseScale 180->260, DetailNoiseWeight 0.2->0.35 as a ceiling
    now further scaled per-biome). Also added `BiomeResourceSpawn`
    (prefab + Density + MinSpacing) and a `ResourceSpawns` list on
    `BiomeDefinition`, plus a `WorldGenerator.SpawnResources` pass
    (deterministic, seed-derived RNG, positioned via
    `Terrain.SampleHeight`) - wired to existing unused prefabs
    (`SM_Rocks_03`/`Flint_Ore_Rock_01` on Plains, `UNS_Spruce_WoodNode`
    on Forest). Separately clarified that Creature loot drops already
    matched the ResourceNode pattern exactly (no code change - a
    documentation/discoverability answer, not a bug). NOT YET CONFIRMED
    for this addendum; see `UNITY_SETUP_NEXT_STEPS.md` Step 24.6.

-   Third round of bug reports (developer, with screenshots): Wall/Door
    only ever attach in one position, Palisade attaches at an edge
    midpoint instead of a corner, Foundation sinks, Roof looks/behaves
    like a floor. Investigated live in the developer's own running Play
    session (read-only inspection plus small isolated far-away test
    instances, careful not to disturb their placed pieces).
-   Confirmed and fixed: `WoodPalisade.prefab`'s two snap points were on
    the Y axis (top-center/bottom-center - meant for stacking
    vertically), not the X axis (bottom-left/bottom-right corners,
    what Step 21.3 actually specified for chaining palisades
    side-by-side in a row). Rebuilt with correct
    `SnapPoint_BottomLeft`/`SnapPoint_BottomRight` at `(-0.5,-0.5,0)`/
    `(0.5,-0.5,0)`. Also re-cleared `_definition` on this prefab (the
    delete/recreate touched the same component).
-   Explained (not a new bug, a consequence of the previous Roof fix +
    an existing known limitation): the developer had placed a Roof
    directly on the ground with no Foundation underneath. Since Roof's
    snap points are (by design, matching Foundation's own edge-midpoint
    layout) on its underside, a Roof sitting on the ground is
    geometrically indistinguishable from a mini-Foundation once
    something else looks for a nearby snap point - confirmed live, a
    Door had snapped to that Roof's own edge point, not to any
    Foundation. This is the existing "no socket-type/compatibility
    system - any BuildingSnapPoint can pull any other into alignment"
    Technical Debt item, just newly visible now that Roof's shape
    matches Foundation's. Combined with the previous fix flattening
    Roof's *visual* to match its (necessarily flat, for correct height
    math) collision footprint, this made Roof read as "just another
    floor" both by eye and in practice.
-   Fix (developer chose "tilt the mesh only, keep the hitbox/points
    level"): `PlayerBuilding.ComputeHalfHeight` changed from reading
    `GetComponentsInChildren<Renderer>()` bounds to reading the piece's
    own `Collider` bounds instead (every piece already guarantees
    exactly one via `[RequireComponent(typeof(Collider))]`). Behavior-
    preserving for every existing piece (their Collider and Renderer
    bounds were always identical - none had a separate visual mesh) -
    this only matters once a piece's visual mesh diverges from its
    collision box, which Roof now does. `WoodRoof.prefab` reworked:
    root keeps only `BoxCollider` + `BuildingPiece` (no MeshFilter/
    MeshRenderer - root itself is invisible, flat, level, exactly like
    Foundation's collision footprint) plus its 4 (still-level, still
    correctly-positioned) snap points; a new non-colliding child
    `Visual` (a `-20` degree X-tilted cube, roughly 2.2 x 0.1 x 1.5 in
    world size) provides the sloped-roof look. Rough placeholder
    numbers, not final art - easy to retune by hand in the Inspector.
    Doesn't address the Roof-acts-like-Foundation ambiguity itself
    (that's the pre-existing no-socket-types limitation) - flagged, not
    fixed, since fixing it properly needs a real socket-type/compat
    system, an architecture change requiring its own separate
    conversation per CLAUDE.md.
-   Investigated but could NOT reproduce as a data/algorithm bug:
    Wall/Door "only one position" and Foundation "sinking". Replayed
    `PlayerBuilding`'s exact snap search (reflection, live) for a Wall
    ghost against all 4 Foundation edges independently - each matched
    correctly with the expected position AND rotation (0 or 90 degrees
    per edge). Verified `ComputeHalfHeight` returns the geometrically
    correct value for every piece type (Foundation/Roof 0.1, Wall/Door/
    Palisade 1.0). Suspect at least some of what looked like "wall/door
    only attach one way" was actually the Door-snapped-to-Roof mix-up
    above rather than a Wall/Foundation-specific bug. NOT YET
    CONFIRMED either way - needs a clean re-test (fresh Play session,
    for the ComputeHalfHeight fix to take effect; a real Foundation
    present, not a bare Roof) before concluding whether these two are
    real remaining bugs or were artifacts of the Roof/Definition issues
    fixed this round.

-   Fourth round (developer, with screenshots): Roof's new visual read
    as a small floating disconnected rectangle rather than the liked
    'full-length diagonal' look; Palisade still wasn't attaching at a
    Foundation corner. Root cause for the Palisade complaint was
    mis-diagnosed last round -- the fix needed wasn't on Palisade's own
    points at all. `WoodFoundation` never had any corner points, only
    the 4 edge-midpoints -- there was no corner target for anything to
    snap to, regardless of what points Palisade itself carried. Added 4
    new corner points to `WoodFoundation.prefab`
    (`SnapPoint_CornerNE/NW/SE/SW` at local `(±0.5, 0.5, ±0.5)`) --
    purely additive, doesn't touch the existing 4 edge points other
    pieces already rely on. Verified live: aiming a Palisade ghost
    genuinely near a corner (not exactly on top of the shared boundary
    between a corner and its neighboring edge-midpoint, which is a
    literal tie and resolves to whichever point the loop visits first)
    now correctly matches the new corner point instead of the edge
    midpoint.
-   `WoodRoof`'s `Visual` child reworked to match the shape the
    developer liked before (a single full-length diagonal slab) instead
    of the smaller offset lean-to panel from the previous round: local
    scale `(1, 0.5, 1.2)` / rotation `(45,0,0)` / position `(0, 0.5, 0)`
    against the root's `(2, 0.2, 2)` scale -- works out to the same
    `(2, 0.1, 2.4)` world size and 45-degree tilt the original
    (accidentally-broken) prefab had, just as a non-colliding child now
    instead of the root itself. Verified live: Roof-to-Foundation
    snapping still matches correctly (root/collider math untouched by
    this), and the visual's world bounds sit centered right at the
    footprint's top surface rather than offset to one side.
    NOT YET CONFIRMED by the developer visually (rough placeholder
    proportions, not final art) -- needs a fresh Play session (the
    ComputeHalfHeight code change from the previous round only takes
    effect after Play is restarted) and a normal playtest: Foundation,
    Wall/Door on edges, Roof on a Wall's top points, Palisade at a
    corner and chained along an edge.

-   Developer feedback: Palisade should attach ONLY at Foundation
    corners - the edge-midpoint attachment (still possible after the
    previous round's fix, since nothing stopped a Palisade's point from
    matching an edge-midpoint target too) needed to go away entirely.
    This needed a real (if minimal) architecture addition, not just more
    content: added `BuildingSnapPoint.Kind` (`enum SnapKind { Edge,
    Corner }`, defaults to `Edge`) and changed
    `PlayerBuilding.TryApplySnap`'s inner loop to skip any
    (ghost point, target point) pair whose `Kind` doesn't match. This is
    still not a full socket-compatibility system (no notion of e.g.
    'only a wall may plug into this'), just enough of a category so
    edge-hardware and corner-hardware stop being interchangeable.
    Set `Kind = Corner` on `WoodFoundation`'s 4 new corner points and
    `WoodPalisade`'s 2 points; everything else (Foundation's original 4
    edge points, all of Wall/Door/Roof's points) keeps the `Edge`
    default unchanged, so their existing behavior from prior rounds is
    untouched. Verified live (reflection): aiming a Palisade ghost
    exactly at a Foundation edge midpoint now finds NO match at all
    (previously it would snap there); aiming at/near a corner still
    matches correctly; Palisade-to-Palisade chaining (both ends are
    `Corner`) still matches correctly. No Console errors.
    Note for future content: any new snap point that should behave like
    a corner-post attachment needs `Kind` set to `Corner` explicitly in
    the Inspector (or via code, since the default is `Edge`).

-   Combat: Death and Loot/drop (closes every remaining Phase 7 checklist
    item except Damage feedback). `PlayerHealth` gained `IsAlive`/`Died`
    (fires once at 0 HP)/`Revive()`; `PlayerCombat` delegates `IsAlive` to
    it and stops applying damage/block/parry once dead. New `PlayerDeath`
    (Scripts/Gameplay/Player) disables Motor/Combat/Interactor/Building
    and frees the cursor on death, re-enables them and calls a new
    `PlayerMotor.Teleport(...)` back to the scene's starting
    position/rotation on Respawn. New `DeathUIController` +
    `DeathPanel.uxml`/`.uss` (Scripts/UI) - centered "You Died" + Respawn
    overlay, same pattern/palette as `PauseUIController`/`PausePanel`.
    `CombatDummy` gained a **Loot Drops** list (reuses `ResourceNodeDrop`
    from Items as-is) and scatters it as physical `ItemPickup`s via the
    existing `ItemPickup.SpawnInWorld` path on death (mirrors
    `ResourceNode.SpawnDrops`); guarded to fire once; the dummy itself
    does not despawn (reusable test target, not content).
    `PlayerDebugHud`'s Health line now appends `(DEAD)`. Explicitly out of
    scope: Phase 6's Gravestone/Respawn (inventory loss/recovery per
    GDD_v0.1.md section 9) and Damage feedback (VFX/audio). NOT YET
    CONFIRMED - see `UNITY_SETUP_NEXT_STEPS.md` Step 22.

### v0.1 --- 2026-09-07

-   Performance investigation (developer's own in-Editor profiler
    screenshot after Step 24.6's resource-spawn addendum: 82 FPS, 1157
    draw calls, 232 of them Non-SRP-Compatible, ~1.43M triangles). Read-
    only findings, no code changed yet at this point: `WorldGenerator`
    Instantiates every spawned resource as a fully separate GameObject
    (no pooling/batching), Forest/Plains density+spacing plausibly
    yields 1000+ instances map-wide, `SM_Rocks_03.prefab` has no
    `LODGroup` at all (unlike the tree/Flint rock prefabs, which have
    one), and `Assets/PolyOne/Rocks Stylized/Materials/Rocks Stylized_M.mat`
    had GPU Instancing disabled (`m_EnableInstancingVariants: 0`) while
    the tree/rock material sharing the same shader had it enabled - the
    likely source of the 232 non-SRP-compatible draw calls. Explained
    fixes to the developer (enable GPU Instancing on that material, add
    a `LODGroup`/Culled zone to `SM_Rocks_03`) as manual Editor steps -
    developer chose to do those two by hand rather than have them
    scripted.
-   Render Distance (Core layer, new): added
    `Assets/NAV/Scripts/Core/RenderDistanceSettings.cs` (ScriptableObject:
    Min/Max/Default distance, Fog Start Ratio, Resource Layer Name,
    Resource Cull Ratio) and `RenderDistanceController.cs` (applies one
    distance value to `RenderSettings` fog, `Camera.farClipPlane`, and
    `Camera.layerCullDistances` for a dedicated `WorldResource` layer -
    the actual performance win, since fog alone only hides pop-in
    visually without reducing draw calls; culling the thousands of
    small spawned resources at a shorter distance than the terrain is
    what does). `SetDistance(float)` is the single entry point - no
    Settings UI exists yet (see "Not Yet Decided" in this file), so this
    is the API a future slider will bind to; until then it's tested live
    by dragging the `Distance` field in the Inspector during Play Mode
    (`OnValidate` re-applies through the same code path) and persists
    across sessions via `PlayerPrefs`.
-   `WorldGenerationSettings` gained **Resource Layer Name** (default
    `WorldResource`, must match `RenderDistanceSettings`' own field of
    the same name - two independent Core/World-layer assets by design,
    not cross-referenced, per ARCHITECTURE_v0.1.md keeping Core
    unaware of World). `WorldGenerator.SpawnBiomeResources` now
    recursively assigns that layer (root + every child, so LOD
    sub-meshes are covered too) to each spawned resource instance,
    resolved once per `Generate()` call rather than per instance; logs
    a clear error (not a silent no-op) if the layer doesn't exist yet in
    the project.
-   NOT YET CONFIRMED - needs the `WorldResource` Layer created, a
    `RenderDistanceSettings` asset, and a `RenderDistanceController`
    GameObject wired up in `WorldGenTest`; see
    `UNITY_SETUP_NEXT_STEPS.md` Step 25.
-   Per developer's explicit instruction, World (Phase 9) work pauses
    here once Render Distance is confirmed - `DEVELOPMENT_ROADMAP_v0.1.md`
    Phase 9 stays intentionally partial (Birch grove, Dense forest,
    Vegetation distribution, Spawn regions, Points of interest are all
    still unchecked and not being picked up now - not forgotten, just
    deliberately deferred, same pause pattern used before
    Building/Combat/Creatures each started). Per the Core Rule, the next
    stage is **Save** (Phase 11).
-   Playtest of Render Distance surfaced a visual artifact: the flat
    `Fog Color` only matches the procedural Skybox's gradient at one
    point (its horizon color, roughly), so distant terrain - even fully
    fogged - still reads as a visible silhouette against the sky
    (`RenderSettings.fog` never touches the Skybox itself, which draws
    at infinite distance with its own gradient regardless of fog).
    Explained the fix (flat `Skybox/Color` material matching Fog Color,
    or `FogMode.ExponentialSquared` instead of `Linear`, or a shorter
    `RenderDistanceSettings.MaxDistance` so the terrain's own 500x500
    edge is never in view) but developer chose to defer tuning this
    until Polish rather than iterate on it now. Per developer request,
    Render Distance/Fog is **deactivated in the `WorldGenTest` scene** -
    developer removed the `RenderDistanceController` GameObject entirely
    (disabling it alone didn't visibly remove the fog, since
    `RenderSettings.fog` is a separate scene Environment setting the
    Step 25.5 instructions had them check by hand in the Lighting window
    - it isn't owned/reset by the component, so it needed unchecking
    there too). All the underlying code
    (`RenderDistanceSettings`/`RenderDistanceController` scripts, the
    `WorldResource` layer assignment in `WorldGenerator`/
    `WorldGenerationSettings`) stays in place untouched and ready to
    recreate/tune later - see `UNITY_SETUP_NEXT_STEPS.md` Step 25 for
    the setup to redo (GameObject + Fog checkbox) whenever this is
    revisited at Polish.
    World (Phase 9) is now fully paused; moving on to **Save** (Phase
    11) next, scoped down to Increment 1 = player state (position/HP/
    inventory) + world seed only - world state (buildings, depleted/
    gathered resource nodes) explicitly deferred, developer's own call.
-   Save, Increment 1 (developer expanded the scope from the plan above
    once discussion started: player + seed + **placed buildings**, plus
    a Main Menu Load screen and periodic autosave-into-its-own-slot).
    New `Assets/NAV/Scripts/Core/Save/` folder: `SaveGameData.cs` (plain
    serializable data - seed, player position/rotation/health/inventory
    slots, a list of placed buildings; deliberately NOT the terrain
    itself, which regenerates deterministically from the seed),
    `SaveSystem.cs` (static class - JSON file I/O under
    `Application.persistentDataPath/Saves/`, plus
    `PendingLoadSaveId`/`CurrentSaveId`/`CurrentSeed` static state that
    survives the MainMenu -> WorldGenTest scene load within one Play
    session without needing a DontDestroyOnLoad object),
    `SaveManager.cs` (the gameplay-scene bootstrapper: on Start, either
    begins a new game with a fresh random seed or loads a chosen save -
    regenerating the world from its seed and restoring player/building
    state - then runs a coroutine that autosaves on an interval,
    **always overwriting the same save id**, never creating a second
    file, per the developer's explicit "autosave replaces the world's
    own save" requirement), `ItemDatabase.cs`/`BuildingPieceDatabase.cs`
    (hand-maintained id->asset lookup lists, same "fixed serialized
    list" pattern as `PlayerCrafting.KnownRecipes`/
    `PlayerBuilding.KnownPieces` - needed because JSON can't hold a
    direct Unity asset reference).
-   Small supporting changes: `BuildingPieceDefinition` gained an
    **Id** field (auto-fills from the asset name, same pattern
    `ItemDefinition.Id` already had). `Inventory` gained `SetSlot(index,
    definition, quantity)` (bypasses `AddItem`'s stacking/weight-budget
    policy - a load restore of already-owned items must never be
    rejected). `PlayerHealth` gained `SetHealth(value)` (same "force
    state directly" precedent as the existing `Revive()`).
    `WorldGenerator.Generate()` split into a parameterless overload
    (uses `Settings.Seed` - manual Editor testing/Regenerate, unchanged
    behavior) and `Generate(int seed)` (what `SaveManager` actually
    calls - never mutates the `WorldGenerationSettings` asset itself,
    since editing a ScriptableObject asset's fields at runtime
    persists after stopping Play in the Editor, which would have
    silently corrupted the asset). New **Generate On Start** toggle
    (default on, preserves existing standalone-scene-testing behavior)
    lets `SaveManager` be the sole caller of `Generate()` once turned
    off, avoiding a double-generation race with `WorldGenerator`'s own
    `Start()`.
-   **Architecture decision (developer-confirmed, not made
    unilaterally):** `WorldGenTest` becomes the real game's scene going
    forward - `MainMenuUIController`'s `Game Scene Name` now defaults to
    `WorldGenTest` instead of `SampleScene` in code (existing scene data
    still needs the field updated by hand, see
    `UNITY_SETUP_NEXT_STEPS.md` Step 26.8). Reasoning: seed-based
    save/load only makes sense in the scene that actually has a
    `WorldGenerator` - `SampleScene` never had one. `SampleScene` stays
    in the project as a sandbox for testing systems outside world
    generation, but is no longer what Play/Load actually loads.
-   `MainMenuUIController`/`MainMenuPanel.uxml`/`.uss` reworked: Play
    now explicitly starts a new game (clears
    `SaveSystem.PendingLoadSaveId`); a new **Load** button switches the
    same panel to a second view listing every save from
    `SaveSystem.ListSaves()` (seed + saved-at timestamp per entry,
    newest first) - clicking one sets `PendingLoadSaveId` and goes
    through the identical loading-screen/SceneLoader flow Play already
    used. `PauseUIController` gained an optional **Save Manager**
    reference - if wired, "Leave to Main Menu" autosaves first so
    progress since the last periodic autosave isn't lost.
-   NOT YET CONFIRMED - needs `WorldGenTest` added to Build Settings, an
    `ItemDatabase`/`BuildingPieceDatabase` asset populated with existing
    content, `WorldGenerator.Generate On Start` turned off, a
    `SaveManager` GameObject wired up, `PauseUI`'s new field set, and
    `MainMenuUI`'s scene name field corrected by hand; see
    `UNITY_SETUP_NEXT_STEPS.md` Step 26 for the full walkthrough and its
    end-to-end playtest (new game -> autosave -> leave to menu -> Load
    -> same seed/player/buildings restored).
-   Explicitly deferred (developer's own scope call, same as the
    original Increment 1 plan): which resource nodes were already
    gathered/depleted is not saved - every load respawns all resources
    fresh from the seed. No delete-save UI, no manual Save button (only
    autosave + save-on-leave-to-menu), no multiple slots per world
    lineage (every "New Game" creates a distinct save file; Load lists
    all of them together).
-   **Known limitation, flagged to the developer (not fixed - this is
    Roadmap Phase 11's own separate unchecked "Save versioning" item):**
    a save only stores the world Seed, not the terrain itself - loading
    regenerates it from scratch via WorldGenerator.Generate(seed) using
    whatever WorldGenerationSettings values exist *at load time*. If
    those settings (or the generation algorithm) change after a save
    was made, the same seed produces a *different* terrain, and that
    save's stored building/player world-space coordinates silently stop
    matching the new ground (buildings floating/buried, player possibly
    spawning in water). No version/hash check exists yet to detect or
    warn about this mismatch. Practical implication right now: avoid
    tweaking WorldGenerationSettings if existing test saves need to stay
    valid. There is also no in-game "regenerate this save's world"
    feature - New Game always creates a brand new save file with a new
    seed rather than touching an existing one.
-   Load screen polish (developer request): each save card in
    `MainMenuUIController`'s Load list gained a delete (`✕`) button, and
    both loading and deleting now go through a shared confirmation
    dialog (new `confirm-dialog-root` overlay in `MainMenuPanel.uxml`/
    `.uss`, generic `ShowConfirm(message, onConfirm)` in the
    controller) instead of acting immediately on click.
    `SaveSystem.DeleteSave(saveId)` added (no-op if the file doesn't
    exist). No new Inspector wiring - same `MainMenuUI` GameObject/
    fields as Step 26. NOT YET CONFIRMED - see the addendum to
    `UNITY_SETUP_NEXT_STEPS.md` Step 26.
-   Create World screen (developer request): Play no longer starts a
    game immediately - it now opens a new `create-world-panel` (World
    Name text field, Seed text field pre-filled with a script-generated
    random number, a Randomize reroll button, Create World/Back
    buttons). `SaveGameData` gained `WorldName`; `SaveSystem` gained
    `PendingNewGameName`/`PendingNewGameSeed` (same
    set-before-scene-load, read-once-and-clear pattern as
    `PendingLoadSaveId`) and `CurrentWorldName`. `SaveManager.StartNewGame`
    reads them (falling back to a random seed + "New World" if empty -
    i.e. the gameplay scene was entered directly, not through this
    screen) and threads `CurrentWorldName` through to every
    `Autosave()`/`LoadFrom()`. The seed field accepts non-numeric text
    too (`MainMenuUIController.ResolveSeed`/`StableHash`) - hashed into a
    deterministic int with a custom FNV-1a-style hash rather than
    `string.GetHashCode()`, which is intentionally randomized per
    process by .NET and would make the "same word -> same world"
    guarantee false. Save list cards now show `<WorldName> (seed N)`
    instead of an anonymous `World (seed N)`; pre-existing saves from
    before this change display as `Unnamed World (seed N)` (no data
    loss, they just never had a name field). No new Inspector wiring.
    NOT YET CONFIRMED - see the second addendum to
    `UNITY_SETUP_NEXT_STEPS.md` Step 26.
-   CONFIRMED - developer verified Step 26 end-to-end (base Save
    Increment 1, delete/confirm dialog, and the Create World name/seed
    screen): new game -> autosave -> leave to menu -> Load -> same
    world/player/buildings restored correctly. Save (Phase 11) is now
    closed at Increment 1's scope - `DEVELOPMENT_ROADMAP_v0.1.md`
    checked off Player save/Inventory save/World seed save/Building
    save; World changes/Equipment save/Skill save/Container save/Time-
    weather save/Save versioning/Backup-recovery stay unchecked
    (systems they depend on don't exist yet, or explicitly deferred -
    see this file's own "known limitation" note above). Per the Core
    Rule, Save was the last explicitly-named stage before Polish: the
    remaining gaps blocking a real Phase 12 Vertical Slice loop (`Spawn
    -> Gather -> Build -> Craft -> Explore -> Fight -> Eat -> Die ->
    Recover -> Save -> Reload`) are Eat (no food/hunger mechanic yet)
    and Recover (Phase 6's Gravestone/loot-recovery on death, separate
    from the existing bare-bones `PlayerHealth`/`PlayerDeath`) - proposed
    as the next candidate, waiting for the developer's go-ahead, same
    pause pattern as every prior stage transition.

### v0.1 --- 2026-09-09

-   Developer chose **Recover (Gravestone)** of the two remaining
    Vertical Slice gaps. Implemented GDD_v0.1 section 9 "Death"
    literally: on death, a Gravestone is created at the death location
    holding the player's entire Inventory contents (as one object, not
    scattered pickups - matches the GDD's "stored inside the
    gravestone" wording, distinct from how `CombatDummy`/`Creature`
    loot scatters via `ItemPickup.SpawnInWorld`); the player respawns
    with an empty inventory and must walk back to recover it.
-   `Inventory` (Scripts/Gameplay/Inventory) gained `ExtractAll()` -
    empties every slot and returns a `List<ItemStack>` snapshot of what
    was taken. Used only by `PlayerDeath`; every other add/remove path
    (`AddItem`/`RemoveItem`/`RemoveFromSlot`/`MoveSlot`/`SetSlot`) is
    unchanged. Covered by new `InventorySanityChecks.cs` assertions
    (same pattern as the existing `MoveSlot`/`RemoveFromSlot`/weight
    coverage).
-   Added `Gravestone` (Scripts/Gameplay/Player, alongside `PlayerDeath`
    - it's death-flow-owned data/behavior, same reasoning
    `Workbench`/`ResourceNode` shared their parent system's folder
    rather than getting a new one). Raycast `IInteractable`, same idiom
    as `ItemPickup`/`ResourceNode`: holds the extracted `ItemStack`
    list, `Interact()` returns each stack into the interactor's
    `PlayerInventory` via the normal weight-aware `AddItem`. A stack
    that doesn't fully fit (recoverer's inventory full/overloaded)
    stays in the gravestone rather than being lost - the gravestone
    only destroys itself once every stack is fully recovered, so a
    second visit can finish an interrupted recovery.
-   `PlayerDeath` gained two required serialized fields (**Inventory**,
    **Gravestone Prefab**) and now calls `Inventory.ExtractAll()` +
    `Gravestone.Spawn(...)` at the death position/rotation as part of
    `HandleHealthDied`, before showing the death screen. Its own doc
    comment (previously explicit about *not* implementing this - see
    the old Technical Debt note that pointed here) is updated to
    describe the gravestone flow instead of flagging it as future work.
-   `DEVELOPMENT_ROADMAP_v0.1.md` Phase 6 checkboxes updated: Death,
    Gravestone, and Respawn are now checked (shared mechanism with
    Phase 7's own already-checked Death item); Health/Stamina/Food/Food
    effects/Regeneration/Environmental effects remain unchecked (Food -
    "Eat" - is the other still-open Vertical Slice gap, not picked up
    this round).
-   Deliberately out of scope for this increment: items are not
    scattered around the gravestone (kept as one container object, per
    the GDD's literal wording), no gravestone expiry timer, no "one
    gravestone per player" limit (dying again before reaching an
    existing gravestone creates a second one - not a bug, just
    unconstrained at this scope).
-   NOT YET CONFIRMED - needs a `Gravestone` prefab (placeholder Cube +
    Collider + the new component) and `PlayerDeath`'s two new fields
    wired on Player; see `UNITY_SETUP_NEXT_STEPS.md` Step 27.
-   Developer playtested before wiring it up and flagged two problems
    from the screenshot/description alone: the gravestone prefab reads
    as half-buried (pivot-centered on the death position instead of
    resting on top of it), and there was no actual UI for recovery - a
    plain instant "E picks everything up" interaction, no visible
    feedback of what's inside. Requested a real window instead: same
    grid look as the Inventory panel, opened by E, showing the
    gravestone's contents; drag-and-drop (mouse) from that window into
    the player's Inventory grid; a **Move All** button at the bottom;
    the gravestone window opens to the right of Inventory, and opening
    it always opens Inventory too (the two are meant to be used
    together).
-   Reworked before any of the above was ever confirmed, so this
    replaces (not adds to) the previous bullet's design rather than
    layering on top of it:
    -   **Ground anchoring fix:** `Gravestone.SnapToGround` (new) reads
        the spawned instance's own `Collider.bounds.extents.y` and
        offsets it upward by that amount, so its bottom rests on the
        death position instead of the prefab's pivot sinking halfway
        into it - same lesson `PlayerBuilding`'s own ground-anchor fix
        already learned (Building increment 2's Technical Debt note).
    -   **`Inventory.ExtractAll()` redefined:** now returns a whole new
        `Inventory` (same Capacity, unlimited weight) with contents
        copied into the *same slot indices* they occupied before, empty
        slots and all - not a compacted `List<ItemStack>` like the first
        pass. This is what makes the Gravestone's UI grid line up
        exactly with the Inventory panel's, since it's genuinely the
        same shape of container, not a different data structure the UI
        would have to lay out differently.
    -   **`Inventory.MoveSlot` refactored onto a new `MoveSlotTo(target,
        from, to)`:** the same merge-or-swap logic as before, but usable
        across two different `Inventory` instances, not just within one
        - `MoveSlot(from, to)` is now a one-line call to
        `MoveSlotTo(this, from, to)`. This single addition is what makes
        dragging an item out of a Gravestone's `Contents` into the
        player's own `Inventory` possible at all, and it's exactly the
        same code path (and the same guarantees - merge onto a matching
        stack, swap onto a different one) as dragging within one
        inventory already used.
    -   **`Gravestone` no longer moves items itself.** `Contents` is now
        a real `Inventory` (not a raw stack list); `Interact()` is an
        empty method - it exists only so the interaction fires, not to
        act on it (gameplay code owning a UI-opening decision would
        violate ARCHITECTURE_v0.1.md's UI/gameplay separation). Still
        self-destroys via `Contents.Changed` once emptied, however that
        happened (drag, Move All, or a mix over multiple visits).
    -   **`PlayerInteractor` gained `event Action<IInteractable>
        Interacted`,** fired right after calling `.Interact(...)` on
        whatever was aimed at - a small, generically reusable hook so a
        UI controller can react to a specific interaction without
        knowing about interactable types itself (`GravestoneUIController`
        is the only current listener, filtering for `is Gravestone`).
    -   **`InventoryUIController` gained `event Action<bool>
        VisibilityChanged` and a `Show()` method** (opens if closed,
        no-op if already open). `GravestoneUIController` uses `Show()`
        to force Inventory open whenever its own panel opens, and
        subscribes to `VisibilityChanged` to close itself in lockstep
        whenever Inventory closes - deliberately *not* symmetric: closing
        the gravestone panel never closes Inventory, since the player may
        have opened Inventory on its own first.
    -   Added `GravestoneUIController` + `GravestonePanel.uxml`/`.uss`
        (Scripts/UI) - same UIDocument-per-controller pattern as every
        other panel, positioned like `CraftingPanel` (`right: 24px`,
        i.e. the "other side" slot from Inventory's `left: 24px`) rather
        than a brand new screen position. Slot grid is visually identical
        to Inventory's but under a distinct `gravestone-slot` CSS class -
        both UIDocuments share `NAV_PanelSettings.asset`, which means
        they render into one actual runtime panel and are mutually
        hit-testable (`panel.Pick` from either one can find the other's
        elements), which is exactly what makes cross-panel dragging work;
        the distinct class name is what lets the drag code tell "this is
        an Inventory slot" apart from "this is one of my own slots"
        during that hit-test. LMB drag mirrors
        `InventoryUIController`'s own drag gesture, but its pointer-up
        handler only recognizes an `inventory-slot` target (no drop-to-
        world case - gravestone items are only ever recovered into the
        player's Inventory, never thrown into the world directly). Move
        All button loops every non-empty slot in `Contents`, calling the
        same `Inventory.AddItem`/`RemoveFromSlot` any other item transfer
        already uses - nothing new needed there.
    -   **Known interaction-system subtlety, not a bug:** once this panel
        is open, a second E press can never reach `Gravestone.Interact`
        again to "toggle" it closed, because opening it always opens
        Inventory too, and `PlayerInputHandler` suppresses `Interact`
        entirely while `MenuOpen` is true (same suppression Jump/Attack/
        RotatePiece/CycleNext/CyclePrevious already get). Closing is only
        ever reachable via the Inventory toggle key (I, which is
        deliberately never suppressed) - by design, not an oversight; see
        `GravestoneUIController`'s own doc comment.
    -   `InventorySanityChecks.cs` updated for the new `ExtractAll`
        signature (asserts against the returned `Inventory`'s
        `Capacity`/`GetTotalQuantity`/slot layout instead of a list) and
        extended with `MoveSlotTo` coverage (cross-inventory merge and
        swap, mirroring the existing single-inventory `MoveSlot` checks).
-   Still deliberately out of scope: items are not scattered around the
    gravestone (kept as one container, per the GDD's literal wording),
    no gravestone expiry timer, no "one gravestone per player" limit, no
    reverse direction (dragging a player Inventory item back into a
    Gravestone) - only requested one-way.
-   NOT YET CONFIRMED - needs the `Gravestone` prefab (Step 27.1,
    unchanged from before), `PlayerDeath`'s two fields (Step 27.2,
    unchanged), and a new `GravestoneUI` GameObject (UIDocument +
    `GravestoneUIController`, wired to `PlayerInteractor`/
    `PlayerInventory`/the existing `InventoryUI`'s `InventoryUIController`)
    - see the rewritten `UNITY_SETUP_NEXT_STEPS.md` Step 27 in full.
-   CONFIRMED (developer, 2026-10-15) - Gravestone + recovery window work
    end-to-end; wired in both `SampleScene` and `WorldGenTest`.

### v0.1 --- 2026-10-13

-   Project moved to `C:\dev\NAV\NAV`. Commit `abbfeb7` ("fix crash
    files") shrank `Assets/_Recovery/0.unity` (64 MB -> 3.5 KB) after an
    Editor crash. Nothing in the Change Log above was lost in code, but
    see 2026-10-15: `RawMeat`'s World Prefab (recorded as assigned in
    Step 23) was not in the project or in git history.

### v0.1 --- 2026-10-15

Audit of everything marked done/unconfirmed against the actual project
(scenes, prefabs, assets, Editor log), then fixes. Done through the
Unity Editor bridge (MCP For Unity, port 6400) and verified in Play
Mode in `WorldGenTest`.

-   **Raw Meat had no World Prefab** (`RawMeat.asset` `_worldPrefab`
    was empty, no `RawMeat_item` prefab anywhere) - every creature death
    logged "has no WorldPrefab assigned" and dropped nothing. Added
    `Prefabs/Item/RawMeat_item.prefab` (flattened capsule mesh +
    `Materials/RawMeat_material.mat`, Rigidbody, `ItemPickup` ->
    RawMeat) and assigned it. Uses a **BoxCollider**, not the capsule's
    own collider: the first version rolled 100+ m down a slope in
    playtest. Verified: wolf death drops meat that comes to rest ~2 m
    from the body.
-   **No workbench in the real game scene** - `Workbench` existed only
    as `SampleScene`'s hand-placed `Test_WorkBench`, so Stone Axe/Stone
    Pickaxe (RequiredWorkbenchTier 1) were uncraftable in `WorldGenTest`.
    Added a buildable workbench: `Prefabs/Build/WoodWorkbench.prefab`
    (root: BoxCollider + `BuildingPiece`; placeholder table mesh from
    cubes + `Materials/Workbench_material.mat`; child `WorkbenchRange`
    on layer **Ignore Raycast** with the trigger `SphereCollider` +
    `Workbench` -> `BasicWorkbench`) and
    `ScriptableObjects/Building/WoodWorkbenchPiece.asset` (cost 10 Wood).
    Registered in `BuildingPieceDatabase` (so it saves/loads like other
    pieces) and in Player's `PlayerBuilding.KnownPieces` in both scenes.
    Matches `UNITY_SETUP_TIER1_ITEMS.md`'s intended flow (hammer first,
    then place the first workbench) - but building still does not
    require a hammer in hand (no tool gating exists yet).
-   `Workbench` now tracks which `PlayerCrafting`s it registered and
    unregisters them in `OnDisable` - a demolished workbench never gets
    `OnTriggerExit`, so the player kept a stale registration. Verified:
    tier goes 1 -> 0 on demolish.
-   **Interaction ray was swallowed by proximity triggers.**
    `PlayerInteractor` raycasts with `QueryTriggerInteraction.Collide`
    and stopped at the first hit, so any big trigger (workbench range,
    a creature's 10 m detection sphere) blocked E on everything inside
    or behind it. Now uses `RaycastNonAlloc` sorted by distance and
    skips triggers that don't carry an `IInteractable` on their own
    GameObject (no parent lookup for triggers - otherwise the workbench
    range child resolved to its parent `BuildingPiece` and the whole 4 m
    sphere became a "Demolish Workbench" target, which playtest caught).
    Non-trigger colliders still use parent lookup (Gravestone's child
    collider relies on it). Verified both cases in Play Mode.
-   **No creatures in the real game scene** - Wild Boar/Forest Wolf
    existed only as `SampleScene` capsules. Added
    `BiomeCreatureSpawn` (prefab + Count) and
    `BiomeDefinition.CreatureSpawns`; `WorldGenerator.SpawnCreatures`
    runs **after** `BakeNavMesh` (agents need the mesh), picks seeded
    random points (`seed + 2`) inside the biome, snaps them with
    `NavMesh.SamplePosition`, skips points within
    `_creatureSafeRadius` (30 m) of `_creatureSafeZoneCenter` (Player
    in `WorldGenTest`), and only runs in Play Mode (an Editor-time
    Regenerate would save live creatures into the scene). Not saved -
    re-spawned from the seed on every load, same as resources.
    Prefabs `Prefabs/Creatures/WildBoar.prefab`/`ForestWolf.prefab`
    (copied from the SampleScene test capsules, now brown/grey
    placeholder materials). Spawns: Plains 6 boar + 2 wolf, Forest 4
    wolf + 3 boar. Verified: 15 creatures, all `isOnNavMesh`, patrolling.
-   `Creature` now ignores other `Creature`s in its detection trigger -
    with several wolves per biome they would otherwise hunt each other
    (and boars). Creature-vs-creature behaviour is out of scope.
-   Roadmap checkboxes brought in line with reality (Phase 0, Inventory
    UI, Item dropping, Animation placeholders = locomotion only, Phase 4
    crafting/workbench items, Workbench placement).
-   Known, not changed: a new game drops the player from y~539 to the
    ground (several seconds of falling, no fall damage) - SaveManager
    doesn't place the player on a new game, so it starts wherever the
    Player sits in `WorldGenTest`; pre-existing, tied to the open "no
    guaranteed-dry spawn point" item. Creature respawn after death does not
    exist (killed animals stay dead until the next load).
-   Added project `.mcp.json` (`unityMCP` via `uvx mcpforunityserver`,
    same as Scaz/Rebonk). Test saves created by the playtest were
    deleted afterwards.

### v0.1 --- 2026-10-15 (Food / Eat)

Last missing Vertical Slice step. Design follows GDD 16 (Valheim-style:
food temporarily raises attributes; no hunger meter, no starvation).
Raw meat is not edible - it must be cooked, which ties Eat to
Build (campfire) and Fight/Hunt (meat).

-   New `Scripts/Gameplay/Survival/` (namespace `NAV.Gameplay.Survival`):
    -   `FoodDefinition` (ScriptableObject): HealthBonus, StaminaBonus,
        HealthRegenPerSecond, DurationSeconds. `ItemDefinition` gained an
        optional **Food** reference (`IsEdible` = has one).
    -   `PlayerFood` (on Player): up to `MaxActiveFoods` (3) different
        foods at once, each with its own timer; sums bonuses and pushes
        them into `PlayerHealth.SetBonusMaxHealth/SetBonusRegenPerSecond`
        and `PlayerStamina.SetBonusMaxStamina` (Player classes don't know
        food exists). Same food can't stack - re-eating is allowed only
        at <= 25% remaining (`RefreshThreshold`) and restarts its timer.
        All food is cleared on `PlayerHealth.Died`. `RestoreFood` for
        loading.
    -   `CookingStation` (IInteractable) + `CookingRecipe`: single-slot
        spit - E puts one input item on (removed from inventory), it
        cooks for CookSeconds, E takes the output (dropped beside the
        fire if the inventory is full). Shows cooking/ready meat visuals.
-   `PlayerHealth`: MaxHealth = stats + food bonus; regenerates
    `Stats.BaseRegenPerSecond + food regen` per second, paused for
    `Stats.RegenDelayAfterDamage` (3 s) after each hit. Base regen is 0,
    so without food HP does not come back (Valheim-style) - same as
    before this change. When max drops (food expires) current HP is
    clamped; when it rises, current HP regenerates into the headroom.
    `PlayerStamina`: MaxStamina = stats + food bonus.
-   UI: `InventoryUIController` - **RMB on a slot eats** that item
    (optional `Player Food` field). `PlayerHudController` + `PlayerHud`
    uxml/uss - new `food-container` bottom-left next to the HP bar: one
    icon per active food with a remaining-time bar (turns red at 25%).
-   Save: `PlayerSaveData.ActiveFoods` (item id + remaining seconds),
    restored before health so the max-HP bonus exists when HP is
    clamped. Older saves simply have no foods. `SaveManager` gained an
    optional `Player Food` field.
-   Content (placeholder balance): `Items/CookedMeat.asset` (Food, stack
    10, weight 1) + `Food/CookedMeatFood.asset` (+30 max HP, +15 max
    stamina, 2 HP/s, 600 s); `Building/CampfirePiece.asset` (5 Wood +
    3 Rock) -> `Prefabs/Build/Campfire.prefab` (root BoxCollider +
    BuildingPiece; stones/logs/glowing flame from primitives, orange
    point light, spit with a `Spit` child collider carrying
    `CookingStation` Raw Meat -> Cooked Meat in 10 s - aim at the spit
    to cook, at the base to demolish). Registered in ItemDatabase /
    BuildingPieceDatabase and Player's known pieces in both scenes;
    `PlayerFood` added and wired on Player in both scenes.
-   3D placeholders: `Prefabs/Item/CookedMeat_item.prefab` (brown slab,
    same shape/physics as RawMeat_item); materials CookedMeat, Fire /
    FireCore (URP Unlit), CampfireStone.
-   Placeholder icons: 17 PNGs (128x128, transparent) in
    `Assets/NAV/Art/Icons/` imported as Sprites and assigned to every
    item, the Stone Sword weapon and every building piece. Generated by
    `Tools/make_icons.py` (Pillow; `uv run --with pillow python
    Tools/make_icons.py Assets/NAV/Art/Icons`) - edit/re-run it when
    items are added.
-   Verified in Play Mode (WorldGenTest): campfire placed, raw meat ->
    cooking -> ready -> taken; eating raises max HP 100->130 / stamina
    100->115; second Cooked Meat refused ("already eaten"); after a 60
    damage hit HP regenerated at exactly 2/s after the 3 s delay; HUD
    shows the food slot; autosave JSON contains ActiveFoods; reloading
    the save restores the food (remaining time), the max-HP bonus and
    the campfire; dying clears food and max HP returns to 100. No
    console errors. Test save deleted afterwards.

### v0.1 --- 2026-10-15 (Day/Night - Phase 10, increment 1)

Scope: day/night cycle, lighting and sky. Weather (rain/heavy rain/
thunderstorm) and ambient audio are the next Phase 10 increment.

-   `Scripts/World/Time/` (namespace `NAV.World.TimeOfDay` - not
    `.Time`, which would shadow `UnityEngine.Time` for all code inside
    `NAV.World`):
    -   `TimeOfDaySettings` (ScriptableObject,
        `ScriptableObjects/World/DefaultTimeOfDaySettings.asset`): day
        length (24 real minutes per in-game day), new-game start hour
        (08:00), sunrise 06:00 / sunset 20:00, sun/moon arc (yaw 330,
        max elevation 65/50), sun colour gradient + intensity curve
        over day progress, moon colour/intensity, ambient sky/equator
        gradients, skybox exposure curve + tint gradient over the 24 h,
        sky rotation per day. Defaults are authored in code (field
        initializers) - edit the asset to tune.
    -   `WorldClock` (on the `WorldClock` GameObject in `WorldGenTest`):
        Day (1+) and Hour (0..24), advances with scaled time (pause
        stops it), `NightChanged(bool)` / `DayChanged(int)` events for
        future systems (creature night behaviour, weather), `SetTime`
        for loading, Inspector `Time Multiplier` + context menu "Skip 1
        Hour"/"Skip 6 Hours" for testing.
-   `Scripts/Presentation/Lighting/DayNightLighting.cs` (same
    GameObject): drives the scene's existing `Directional Light` as the
    sun by day and the moon by night (swaps at sunrise/sunset while its
    intensity is ~0 - one shadow-casting light only), switches ambient
    to **Trilight** at startup (the scene's Skybox ambient is a static
    bake that stayed bright all night), sets ambient/fog colours and
    reflection intensity, and dims/tints/rotates a **runtime copy** of
    the HDRI skybox material (the `UNS_HDRI` asset is never modified).
-   Save: `SaveGameData.Day`/`Hour` (Day 0 = save from before this
    change - clock keeps its start time). `SaveManager` gained an
    optional `World Clock` field (wired).
-   HUD: `clock-label` top-right "Day N  HH:MM" (bluish at night);
    `PlayerHudController` gained an optional `World Clock` field (wired
    in `WorldGenTest`; hidden in `SampleScene`, which has no clock).
-   **Player model fix (developer report: no shadow, doesn't darken at
    night):** the dummy's material `HumanDummy_Red` uses the Built-in
    pipeline shader `Unlit/Texture` - ignores all lighting and has no
    URP shadow-caster pass. Added `Materials/Player_Dummy_material.mat`
    (URP Lit, same palette texture + the original's UV offset (0, 0.875)
    that selects the red column) and assigned it to the player body in
    both scenes and to `Prefabs/Player/HumanDummy_F Red.prefab`. The
    Kevin Iglesias pack's own material is untouched. A scan of every
    scene renderer and NAV prefab found no other non-URP shaders.
-   Verified in Play Mode (screenshots at 07:00, 13:00, 19:30, 23:30 and
    00:30): warm dawn, white noon, pink sunset sky, dark blue night with
    a dim moon shadow; campfire light reads well at night; player now
    shaded and casting a shadow by day and by moonlight; save/reload
    restores Day 3 21:15 and the night lighting. No console errors.
    Test saves deleted (the developer's own 18:03 save left alone).
-   Not done / known: no stars or moon disc in the sky (static HDRI with
    clouds, just darkened); the placeholder water plane stays fairly
    saturated blue at night; distant tree billboards look slightly
    brighter than nearby terrain at night; creatures don't react to
    night yet (`NightChanged` exists for that).

### v0.1 --- 2026-10-15 (Weather - Phase 10, increment 2)

GDD 5's four initial weathers. Purely visual/audio - weather has no
gameplay effect yet (no wetness, no fire/stamina interaction).

-   `Scripts/World/Weather/` (namespace `NAV.World.Weather`):
    -   `WeatherDefinition` (ScriptableObject) + `WeatherTransition`
        (target + weight): id/name, min/max duration, weighted next
        weathers, rain rate, sun/ambient/sky-exposure multipliers,
        overcast (sky desaturation), fog density, lightning on/off +
        interval. Assets in `ScriptableObjects/Weather/`:
        `ClearWeather` (4-8 min; -> Clear 45% / Rain 55%),
        `RainWeather` (2-4 min, 1500 drops/s, sun x0.3; -> Clear 50 /
        Heavy 35 / Storm 15), `HeavyRainWeather` (1.5-3 min, 4500/s,
        sun x0.18; -> Rain 50 / Storm 30 / Clear 20),
        `ThunderstormWeather` (1.5-3 min, 5000/s, sun x0.1, lightning
        every 6-16 s; -> Heavy 50 / Rain 50). Clear keeps fog OFF (the
        developer's earlier choice - fog/skybox mismatch).
    -   `WeatherSystem` (on the `Weather` GameObject in `WorldGenTest`):
        state machine on scaled time, `Current`/`Previous`/`Blend`
        (30 s transitions), `Evaluate(selector)` lerp helper,
        `WeatherChanged` event, `Restore` for loading, Inspector
        `Debug Weather` + context menu "Force Debug Weather".
-   `Scripts/Presentation/Weather/` (namespace `NAV.Presentation.Weather`):
    -   `WeatherEffects` (on the `WeatherEffects` GameObject, follows the
        camera): rain particle volume built in code (36x36 m box above
        the camera, stretched billboards, length from fall speed only +
        `maxParticleSize` 0.006 so drops next to the camera don't read
        as thick poles - tuned in Play Mode), fog density (exp2),
        lightning = separate shadowless directional light flickered for
        0.18 s, thunder 0.4-3 s later, rain loop volume follows rain
        rate.
    -   `PlaceholderWeatherAudio`: procedural rain loop (low-passed
        noise) and 3 thunder variants (crack + brown-noise rumble).
        Swap for real clips when audio is decided.
    -   Note: inside `NAV.Presentation`, `Camera` means the
        `NAV.Presentation.Camera` namespace - use `UnityEngine.Camera`.
-   `DayNightLighting` now takes an optional `WeatherSystem`: multiplies
    sun intensity / ambient / sky exposure, lowers sun shadow strength
    with overcast (down to 0.3), and drives `_Overcast` on the sky. New
    shader `Assets/NAV/Shaders/SkyboxCubemapWeather.shader`
    ("NAV/Skybox/Cubemap Weather") - same inputs as Skybox/Cubemap plus
    luminance-preserving desaturation towards grey; assigned to
    `DayNightLighting.Weather Skybox Shader` (keeps it in builds). The
    runtime sky copies `_Tex/_Tint/_Exposure/_Rotation` from the scene's
    HDRI material, which itself stays untouched.
-   Save: `SaveGameData.WeatherId` + `WeatherRemainingSeconds`
    (`SaveManager` optional `Weather System` field, wired). HUD clock
    shows "Day N  HH:MM  |  Rain".
-   Verified in Play Mode at noon: Clear / Rain / Heavy Rain /
    Thunderstorm screenshots (grey desaturated sky, fog hiding the
    distance, progressively darker light and softer shadows); lightning
    fires and reschedules, thunder and rain audio play; autosave writes
    Thunderstorm + remaining time and reload restores it with no blend;
    zeroing the timer picked a weighted next weather (Storm -> Rain)
    and blended in. No console errors. Test saves deleted.
-   Not done / known: rain falls through roofs (no particle collision /
    shelter check); no splashes or wet surfaces; lightning has no
    visible bolt (flash only) and the flash moment itself was not
    captured on screenshot (too short for the tool); weather is global
    (not per biome); creatures/fire/stamina ignore weather.

### v0.1 --- 2026-10-15 (Safe spawn + saved resource depletion)

Two Vertical Slice hardening items picked by the developer.

-   **Safe player spawn.** `WorldGenerator.FindSpawnPoint` (runs after
    resources + water, before the NavMesh bake and creatures): spiral
    search outward from the terrain centre (4 m rings) for the first
    point that is a non-water biome, >= 1.5 m above sea level, flat
    (ground 2 m N/S/E/W within 0.5 m) and free of non-terrain colliders
    in a 1.5 m capsule. Exposed as `SpawnPoint`/`HasSpawnPoint` -
    deterministic per seed, so it is recomputed on load, not saved.
    Inspector tunables under "Player Spawn Point".
    -   `SaveManager.StartNewGame` teleports the player there (feet on
        the ground - the old new-game drop from y~539 is gone), and both
        new game and load call `PlayerDeath.SetRespawnPoint` (new) so
        respawn after death goes to the world spawn point instead of the
        scene start position. `SaveManager` gained a `Player Death`
        field (wired).
    -   Creatures' safe zone now uses `SpawnPoint` (30 m) instead of the
        Player transform - `WorldGenerator._creatureSafeZoneCenter`
        removed (the player wasn't at its real position yet when
        creatures spawned).
-   **Saved resource depletion.** Resource nodes already spawn in a
    deterministic order, so a node's index in `_spawnedResources` is a
    stable id. A gathered node destroys itself (unchanged
    `ResourceNode`), leaving a null slot; `GetDepletedResourceIds()`
    returns those indices and `SaveManager.Autosave` stores them in
    `SaveGameData.DepletedResourceIds`. On load,
    `Generate(seed, depletedIds)` skips those indices (after the RNG
    draws, so every other node keeps its exact position/rotation/index)
    - before the NavMesh bake, so no holes. Old saves have an empty
    list. Same validity caveat as the terrain: changing generation
    settings or biome resource lists invalidates the ids (Save
    versioning, still open).
-   Verified in Play Mode: new game spawned at (3.9, 38.3, 19.6) -
    grounded, 19 m above sea, no obstacles, nearest creature 163 m;
    gathered 2 rocks (ids 175, 374 of 1520) -> saved -> reloaded: same
    1520 slots, neighbouring nodes at identical positions, the two
    rocks absent, ids carried into the next save; died 120 m away (in
    water) and respawned exactly at the spawn point. Test saves deleted.
-   Observed, not fixed: 17x "Concave Mesh Colliders are not supported
    when used with dynamic Rigidbody" appeared only when a test called
    `Interact` 30 times on one node within a single frame (impossible in
    play - a depleted node is destroyed at end of frame). Not
    reproducible with the normal hit count; no item prefab has a
    concave collider on a dynamic Rigidbody. Worth a look if it ever
    shows up in real play.
-   Still not saved: partly hit nodes, items lying on the ground,
    killed creatures (respawn from the seed on load). No resource
    regrowth.

### v0.1 --- 2026-10-15 (Equipment + tools)

Main-hand equipment, tool-gated gathering, weapon from what's held,
equipment save.

-   **Data.** `Gameplay/Items/ToolType.cs` (None/Axe/Pickaxe/Hammer).
    `ItemDefinition` gained Tool Type, Tool Tier (1+) and Weapon
    (`WeaponDefinition`); `IsEquippable` = tool or weapon.
    `ResourceNodeDefinition` gained Required Tool + Min Tool Tier.
-   **`Gameplay/Equipment/PlayerEquipment`** (on Player, both scenes):
    one main-hand slot (armor slots later). Valheim-style - the item
    stays in the inventory and is only marked as held; it is unequipped
    automatically when its last copy leaves the inventory (drop, death
    -> gravestone). `ToggleFromSlot`, `HasTool(type, tier)`,
    `FindEquippedSlotIndex`, `Restore` (load), `Changed` event.
-   **Input.** New action `HotbarSlot` (keys 1-6) ->
    `PlayerInputHandler.HotbarSlotPerformed(int)` -> equip/unequip that
    hotbar slot. **Build-mode piece cycling moved from keys 1/2 to the
    mouse wheel** (`Next` = scroll down, `Previous` = scroll up;
    gamepad d-pad unchanged).
-   **Combat.** `PlayerCombat` uses the held item's weapon, else the new
    `Unarmed Weapon` (fists, `Weapons/Unarmed.asset`: 4 dmg, 1.8 m).
    The old fixed `_equippedWeapon` field is gone. New weapon stats:
    `StoneAxeWeapon` (11 dmg), `StonePickaxeWeapon` (9 dmg); the hammer
    has none (fists while held).
-   **Gathering.** `ResourceNode` refuses hits without the required
    tool and implements the new `Interaction/IContextualPrompt`
    ("Gather Tree (needs Axe)" only when it's missing).
    `PlayerInteractor.CurrentPrompt` prefers it. Trees (TreeWoodNode)
    need an Axe; stone (StoneRockNode) and flint (FlintDeposit) need a
    Pickaxe. Also fixed: `Interact` on an already-depleted node (before
    its end-of-frame Destroy) no longer re-spawns its drops - that was
    the source of the earlier 17 "concave mesh collider" errors.
-   **Bootstrap (no deadlock).** Axe and pickaxe both cost wood + rock,
    so gathering wood/rock can't need them: `Prefabs/World/LooseBranch`
    (2 Wood) and `LooseStone` (2 Rock) - kinematic copies of the
    existing drop prefabs, with `NavMeshModifier` Ignore From Build -
    are scattered by the biomes (Plains/Forest resource lists) and by
    the new **Starter Resources** on `WorldGenerator` (12 branches + 5
    stones within 3-15 m of the spawn point, seed + 3). Both are
    tracked like resources, so picked-up ones stay gone after load.
-   **Content.** `Items/StoneSwordItem.asset` (id `StoneSword`, Weapon,
    uses the existing `StoneSword` weapon stats) + `Recipes/
    StoneSwordRecipe.asset` (2 Wood + 3 Rock + 3 Flint, workbench tier
    1), known in both scenes and in the ItemDatabase. Tool items got
    their tool types/weapons. 3D placeholders `Prefabs/Item/
    StoneAxe_item`, `StonePickaxe_item`, `WoodHammer_item`,
    `StoneSword_item` (primitives) so tools can be dropped.
-   **UI.** RMB in the Inventory panel now "uses" an item: eat food or
    equip/unequip a tool/weapon. Held item gets a gold frame in the
    Inventory grid and the hotbar; hotbar slots show their key number;
    new `interact-prompt` label under the crosshair "[E] ...".
-   **Save.** `PlayerSaveData.MainHandItemId`, restored after the
    inventory (`SaveManager` optional `Player Equipment` field, wired).
-   **Console clean-up (developer report: "so many errors").** 838
    entries were all "RuntimeNavMeshBuilder: Source mesh ... does not
    allow read access" - one per loose branch/stone, whose mesh
    colliders the runtime NavMesh bake tried to read. Fixed with
    `NavMeshModifier` (Ignore From Build) on those two prefabs. The one
    other entry ("Ghost: Destroy may not be called from edit mode") is
    fixed in `PlayerBuilding.DestroyGhost` (DestroyImmediate outside Play
    Mode). Verified afterwards: 0 errors, 0 warnings on a fresh world.
-   Verified in Play Mode: 14 branches / 6 stones within 20 m of spawn;
    tree refuses bare hands ("needs Axe"), takes a hit with the axe;
    rock refuses the axe, takes a hit with the pickaxe; a real key "3"
    press (Input System) equipped the sword and combat used its stats;
    dropping the held sword unequipped it and spawned its 3D
    placeholder; held axe saved and restored after reload. Mouse-wheel
    binding resolves to `/Mouse/scroll/down|up` and fired once on a
    synthetic scroll, but an end-to-end check through PlayerBuilding was
    inconclusive (synthetic mouse events mixed with live editor input) -
    **please try the wheel in build mode.** Test saves deleted.
-   Not done: no held-item model in the character's hand; gathering is
    still E (not an LMB swing); building does not require the hammer;
    tools have no durability; armor slots.
-   **Icons redrawn** (developer feedback: "icons look so-so"):
    `Tools/make_icons.py` rewritten - top-lit gradient shading, outline,
    highlights, soft drop shadow, clearer silhouettes (axe/hammer heads
    on the handle, two-sided pickaxe, sword with guard/grip/pommel). All
    17 PNGs regenerated in place (same file names and .meta, so every
    asset reference and Sprite import setting is unchanged). Still
    programmer placeholders, not final art.

### v0.1 --- 2026-10-17 (Sky - Fantasy Skybox, sun/moon, moon phases, moving clouds)

First pass, developer asked to revisit later - see Technical Debt "Sky"
and roadmap Phase 10 "Sky polish".

-   Imported **Fantasy Skybox FREE** (Render Knight, Asset Store) to
    `Assets/Fantasy Skybox FREE/` (built-in Skybox/Panoramic and
    Skybox/Cubemap materials - render fine in URP).
-   `Shaders/SkyboxPanoramicBlend.shader` (`NAV/Skybox/Panoramic
    Blend`): cross-fades two lat-long skies (time of day) and fades to an
    overcast sky (weather); draws sun and moon discs (horizon clip,
    hidden behind painted clouds, faded in rain); moon phase lighting
    (waxing lit on the right, waning on the left; the dark part hides the
    stars); moving cloud layer sampled from a tiling noise texture.
-   `Scripts/Presentation/Lighting/SkyboxSet.cs` (ScriptableObject,
    `ScriptableObjects/World/FS003SkyboxSet.asset`): textures/tint/
    exposure + cloud colours per phase (Night/Sunrise/Day/Sunset, using
    the asset's Sunless/Moonless variants), transition hours, overcast
    sky, sun/moon disc look, cloud layer (scale, coverage clear/overcast,
    softness, wind direction/speed, storm wind, morph speed).
-   `DayNightLighting`: optional `Skybox Set` + `Panoramic Blend Shader`
    fields (wired on `WorldClock`); when set, replaces the old HDRI path
    (kept as fallback). Sun/moon disc arcs match the light's yaw/elevation
    and continue below the horizon; cloud wind offsets are accumulated
    and wrapped (no jumps on wind changes); moonlight scales with phase.
-   `TimeOfDaySettings`: `SunriseHour`/`SunsetHour` getters; moon phases
    (`Moon Phase Count` 8, `First Night Moon Phase` 4 = full, `Dark Moon
    Light` 0.3); phase steps at midday so it never changes while the
    moon is up; derived from Day, so saves need no change. Sky rotation
    per day 12 -> 30.
-   `WorldClock`: `MoonPhaseIndex`, `MoonCycle`, context menu "Skip 1
    Day (next moon phase)".
-   `Scripts/Editor/CloudNoiseGenerator.cs`: menu **NAV > Sky > Generate
    Cloud Noise Texture** -> `Art/Textures/CloudNoise.png` (deterministic).
-   Scene: `WorldGenTest` skybox set to `FS003_Day_Sunless` (editor
    preview only - replaced at runtime).
-   Verified in Play Mode: noon, dawn, sunset, night, heavy rain, all 8
    moon phases (rendered contact sheet), cloud motion over time. No
    console errors.

### v0.1 --- 2026-10-17 (Weapons in hand, attack animations, contact hits)

Developer request: stone sword and axe from the LowPoly Weapons Pack,
craftable at the workbench, shown in inventory and in the character's
hand; Human Melee Animations FREE applied to combat, each weapon type with
its own style; damage only at the moment the weapon touches the target
(creatures, and trees/rocks).

-   **Assets.** Imported **LowPoly Weapons Pack** (PolySoft3D) to
    `Assets/LowPolyWeapons/`; its `colors.mat` converted from Built-in
    Standard to **URP Lit** (was pink) - re-importing the package reverts
    that. **Human Melee Animations FREE** was already in the project
    (only its demo texture is missing - not needed).
-   **Models.** Stone Sword = `sword1H10` (knapped-stone wavy blade),
    Stone Axe = `axe1H9` (dark stone head, crooked haft).
    -   `Prefabs/Item/Held/StoneSword_held`, `StoneAxe_held`: model scaled
        to fit the hand (0.33 / 0.30), grip at the origin, +Y along the
        handle (Kevin rig `B-handProp.R` convention, zero offset); axe
        model turned 180 degrees so its edge leads the chop; each has a
        `MeleeHitbox` (blade / axe-head capsule).
    -   `StoneSword_item` / `StoneAxe_item` (world drops): primitives
        replaced by the model lying flat, box collider fitted.
-   **Icons.** `Scripts/Editor/ItemIconRenderer.cs` - menu **NAV > Items >
    Render Icons From Held Models**: renders every item with a Held Prefab
    to `Art/Icons/Rendered/Icon_{Id}.png` (transparent, 256 px, Sprite)
    and assigns it to the item and its weapon. The old `Icon_StoneSword`/
    `Icon_StoneAxe` from `Tools/make_icons.py` are now unused.
-   **Crafting.** Already in place: `StoneSwordRecipe` / `StoneAxeRecipe`
    need workbench tier 1 and are known in `WorldGenTest` - unchanged.
-   **Code.**
    -   `ItemDefinition`: `Held Prefab` (model in hand).
    -   `WeaponDefinition`: `Attack Style` (new enum `WeaponAttackStyle`:
        Unarmed / OneHanded / TwoHanded / Polearm - int values are the
        Animator's), `Attack Animation Speed`, `Hit Window Start/End`.
    -   `PlayerCombat`: **contact hits.** Attack input spends cooldown/
        stamina and fires `AttackStarted`; between Hit Window Start and End
        the striking capsule (`IMeleeHitboxSource`) is swept every
        LateUpdate from last frame's pose to this one (sub-stepped, a fast
        tip moves ~1 m/frame), and whatever it touches is hit once per
        swing: `IDamageable` takes damage, `IMeleeHitReceiver` takes a
        gather-hit. No hitbox source = old camera-ray hit at window start.
        `Range` now only drives the crosshair target query.
    -   New `IMeleeHitboxSource`, `IMeleeHitReceiver`, `MeleeHitbox`
        (Gameplay/Combat).
    -   `ResourceNode` implements `IMeleeHitReceiver` - a weapon touching a
        tree/rock counts as a gather-hit with the usual tool requirement
        (E still works too).
    -   `Presentation/Equipment/HeldItemView` (on the character model):
        spawns the Held Prefab under `B-handProp.R` on equip (colliders/
        rigidbodies stripped), and is the hitbox source (held MeleeHitbox,
        else a 0.15 m fist sphere at the hand).
    -   `PlayerAnimator`: optional Combat/Equipment refs - sets
        AttackStyle/AttackSpeed/AttackMirror and fires Attack; one-handed
        attacks alternate right/left while attacking within 1.2 s;
        HoldingItem closes the right hand.
    -   `Scripts/Editor/PlayerCombatAnimatorSetup.cs` - menu **NAV >
        Animation > Setup Player Combat Layers** (re-runnable): adds the
        parameters and two layers to `PlayerAnimatorController` -
        "Upper Body" (override, new `Animations/Player/UpperBodyMask` =
        torso/head/arms, legs keep walking): Unarmed Swipe (1H_R), 1H Slash
        Right/Left, 2H Chop, Polearm Thrust from Any State; "Right Hand"
        (Kevin right-hand mask): fist pose while holding an item.
-   **Weapon tuning** (impact times measured from the clips' tip speed:
    1H_R 0.30 s, 1H_L ~0.07 s, 2H 0.56 s, polearm 0.39 s at speed 1):
    Unarmed swipe x1.6, window 0.12-0.30 s; Stone Sword one-handed combo
    x1.5, 0.04-0.32 s; Stone Axe and Stone Pickaxe two-handed chop x1.8,
    0.20-0.42 s.
-   **Scene `WorldGenTest`:** `HeldItemView` added to `HumanDummy_M Red`
    (socket `B-handProp.R`), wired into `PlayerAnimator` and
    `PlayerCombat.Hitbox Source`.
-   Verified: compiles clean; held models posed on sampled attack frames
    (grip, blade direction, axe edge leading); in Play Mode the sword/axe
    appear in hand on equip; one axe swing at a spruce = exactly one
    gather-hit (probe counted 4 attack starts -> 3 contact strikes, no
    duplicates), tree felled after 3 swings.
-   Not done / known gaps: Pickaxe and Wood Hammer have no hand model yet
    (pickaxe swings use the fist hitbox); unarmed has no real punch clip
    (uses the 1H slash); no hit VFX/sound/hit-stop; the attack doesn't
    root the player or turn the legs; `SampleScene` is not wired (falls
    back to the camera-ray hit).
-   **Fix (same day, developer report: "the character swings off to the
    left, not where they face").** Cause: the Kevin attacks are authored
    from a combat stance with the hips turned ~36 degrees right; the
    Upper Body mask keeps the hips from locomotion (facing forward) but the
    torso's twist relative to the hips from the clip, so every swing landed
    ~30 degrees left. Fix: `PlayerCombatAnimatorSetup` now bakes the attack
    clips into `Animations/Player/Combat/*.anim` copies (Kevin files
    untouched) with an `AttackTwist` Animator curve = the clip's hip yaw
    over time (from the hip-joint line on `HumanCharacterDummy_M`), and the
    Upper Body states use those copies. `PlayerAnimator` (now
    `[DefaultExecutionOrder(-50)]`, before PlayerCombat) turns the Spine
    bone by AttackTwist in LateUpdate, so both the visible swing and the
    hitbox sweep follow the aim. Verified in Play Mode by logging the
    weapon tip's angle to the facing every frame: sword right slash ends at
    +4 degrees (was ~-30), left slash starts at +5, axe chop crosses +4 at
    its impact (0.33 s, inside the hit window) and follows through
    down-left. Note: re-run the setup menu after changing attack clips.

### v0.1 --- 2026-10-17 (All LowPoly pack weapons, 9 classes, temporary racks)

Developer request: every weapon of the LowPoly Weapons Pack in the game,
split into classes matched to the melee animations; they should be
craftable at the workbench from different ingredients, but as only
wood/stone exist yet, add them temporarily without crafting and record that
resources and recipes are needed (see Technical Debt "LowPoly pack
weapons" and roadmap Phase 13).

-   **155 weapons** (all pack models; `_001` = recoloured "b" variants;
    sword1H10/axe1H9 skipped - they are the Stone Sword/Axe), generated by
    `Scripts/Editor/WeaponPackGenerator.cs` - menu **NAV > Items > Generate
    Weapons From LowPoly Pack** (re-runnable, updates in place). Per model:
    WeaponDefinition (`ScriptableObjects/Weapons/LowPoly/<Class>/`),
    ItemDefinition (`Items/LowPoly/<Class>/`, id `LPW_<model>`, category
    Weapon), held + world prefabs (`Prefabs/Item/LowPoly/<Class>/`), icon
    (`Art/Icons/Rendered/`), entry in `DefaultItemDatabase` (saves).
-   **Classes -> animation** (new `WeaponClass` enum on WeaponDefinition;
    placeholder stats per class in the generator's table):

    | Class | Pack folder | Style / clip | Dmg | Cooldown |
    |---|---|---|---|---|
    | Dagger (20) | Daggers | One-handed combo, fastest (x1.9) | 9 | 0.45 |
    | Sword (19) | Swords1H | One-handed combo (x1.5) | 15 | 0.6 |
    | Greatsword (30) | Swords2H | Two-handed chop (x1.45) | 25 | 1.0 |
    | Hand Axe (8) | Axes1H | Two-handed chop (x1.8), also Axe tool | 13 | 0.8 |
    | Battle Axe (11) | Axes2H | Two-handed chop (x1.35), also Axe tool | 27 | 1.1 |
    | Mace (10) | Hammers1H | One-handed combo, heavy (x1.3) | 17 | 0.75 |
    | Warhammer (10) | Hammers2H | Two-handed chop, slowest (x1.3) | 30 | 1.2 |
    | Spear (9) | Spears | Polearm thrust (x1.5), reach 3.2 | 18 | 0.85 |
    | Shield (38) | Shields | NEW Shield bash (x1.2), left hand, block 85% | 6 | 0.8 |

    Existing weapons got classes too: Unarmed, Stone Pickaxe = Tool,
    Stone Sword = Sword, Stone Axe = Hand Axe.
-   **Held placement** per class from Kevin's demo props: swords/daggers
    gripped mid-handle below the guard (pack pivot = guard), greatswords
    near the guard, axes/maces/hammers near the bottom, spears 14% up the
    shaft, shields centred on `B-handProp.L` with the plate 8 cm in front
    (model turned 180). One scale per class (its average size) keeps the
    variants' relative sizes. MeleeHitbox per class: blade, head, spear
    tip, shield face. Checked by rendering one of each class in its
    attack pose.
-   **Code.** `WeaponAttackStyle.Shield` (= 4); `ItemDefinition.Held In
    Left Hand`; `HeldItemView` left-hand socket (wired to `B-handProp.L`);
    `PlayerAnimator` sets `HoldingLeftItem`; animator setup adds "Shield
    Bash" (baked `AttackShield_Bash.anim` with AttackTwist) and a "Left
    Hand" grip layer. `ItemIconRenderer.RenderIcons(items)` is now callable.
-   **Container panel generalised:** new `IItemContainer` (Contents +
    ContainerTitle); `Gravestone` implements it; `GravestoneUIController`
    opens for any IItemContainer and shows its title (`container-title`
    label in `GravestonePanel.uxml`).
-   **TEMPORARY access (no crafting):** `Scripts/Dev/` - `WeaponArsenal`
    (ScriptableObject, `ScriptableObjects/Dev/WeaponArsenal.asset`, 11
    racks: one per class, greatswords and shields split in two to fit the
    20-slot panel), `WeaponRack` (IInteractable + IItemContainer, shows its
    first weapon on a wooden stand, `Prefabs/Dev/WeaponRack`),
    `WeaponArsenalSpawner` (object "WeaponArsenal (TEMP)" in WorldGenTest)
    places the racks in a half ring 7 m around the world spawn point once
    the world is generated. E on a rack opens the container panel; drag
    weapons into the inventory (Move All won't fit a full rack). Racks are
    not saved - re-spawned full on every load; taken weapons save normally.
-   Verified in Play Mode: 11 racks spawned around the spawn; rack panel
    opens titled "Spears" with 9 slots; took Spear 4 and Shield 3b into
    the inventory; shield equips in the left hand (HoldingLeftItem) and
    plays Shield Bash; spear equips in the right hand and plays Polearm
    Thrust; 155 icons rendered; no console errors.

### v0.1 --- 2026-10-18 (Weapon stances, foot IK on terrain)

Developer request: the character should hold the equipped weapon in a
stance (it looked stiff with locomotion arms), and the animation should
adapt to the ground ("walks on air, horizontally" on slopes).

-   **Weapon stances.** `PlayerCombatAnimatorSetup` (NAV > Animation > Setup
    Player Combat Layers) now gives the "Upper Body" layer rest poses picked
    by the new `HoldStyle` int (= held weapon's WeaponAttackStyle, 0 = none;
    only for items with a held model) and `IsSprinting`:
    -   Stance 1H (Kevin CombatIdle1H01) - swords, daggers, maces, shields;
        dropped while sprinting (natural arm swing).
    -   Stance 2H (CombatIdle2H01) - greatswords, axes, battle axes,
        warhammers; Carry 2H (masked WeaponHold2H01) while sprinting.
    -   Stance Polearm (CombatIdlePolearm01) - spears; Carry Polearm
        (WeaponHoldPolearm01) while sprinting. Kevin's guard holds the
        spear ~65 degrees across the body, so its AttackTwist bake gets
        +45 degrees: body side-on, point at the enemy (measured -11
        degrees from facing, 25 up).
    Stance clips are baked like the attacks (`Animations/Player/Combat/
    Stance*.anim`, `Carry*.anim` with AttackTwist). Every rest pose has
    transitions to every other by condition sets (exactly one matches);
    attacks start from Any State and exit straight into the fitting rest
    pose. `PlayerAnimator` sets HoldStyle on equipment change.
-   **Foot IK** - new `Presentation/Animation/FootGrounding.cs` on the
    character model (Base Layer IK Pass turned on by the setup menu): per
    foot a ray from 0.5 m above the animated foot finds the ground (own
    colliders/triggers ignored); the foot goal goes to hit + sole height +
    the animation's own step lift, the sole turns to the surface normal
    (max 40 degrees, fading out as the foot lifts), the pelvis drops by
    the lower foot's need (max 0.45 m); smoothed, fades out while airborne
    (PlayerMotor.IsGrounded). Also removes the 3 cm hover from the
    CharacterController skin width.
-   Verified in Play Mode: on a 20-degree slope both ankles sit exactly at
    sole height (0.128 m) above the ground; Stance 1H / 2H / Polearm render
    correctly; with W+Shift queued through the Input System the upper body
    went Stance Polearm -> Carry Polearm while sprinting and back after
    release, the planted foot staying on the ground every frame; no
    console errors.
-   Not done: no stance for unarmed/tools; the full-body combat idle
    (stance legs) is not used - legs always come from locomotion.

### v0.1 --- 2026-10-18 (Full-body stance when standing, attack combos)

Developer request: standing still with a weapon -> full stance (without a
weapon: normal idle); more than one attack animation per weapon type.

-   **Animation inventory.** Kevin's Human Melee Animations FREE has
    exactly 5 attacks (1H R/L, 2H, polearm, shield) - all were already
    used. Imported **Brawler Animations - Free** (SainDeveloper, humanoid)
    to `Assets/Brawler Animations Sample/`: punches Atk_P_1 (left jab),
    Atk_P_2 (left hook), kicks, Fight/Guard idles, hits. Not used yet:
    kicks (need the legs - attacks are upper-body), Guard_Idle (could be
    the block pose), Hit/Guard_Hit reactions. The cached **Free Sample
    Animation Set** (VanillaLoopStudio) has a 2H pickaxe mining loop -
    not imported, candidate for gathering later.
-   **Combos** (`Presentation/Animation/AttackCombo.cs` = variant count per
    style; PlayerAnimator steps AttackVariant on each attack of the same
    style within 1.2 s, else restarts at 0):
    -   Unarmed: left jab -> right jab (mirrored) -> left hook (Brawler)
    -   One-handed: slash right -> slash left -> overhead (Kevin 2H chop)
    -   Two-handed: chop -> chop from the other side (mirrored)
    -   Polearm: thrust -> thrust other side (mirrored) -> overhead slam
    -   Shield: shield bash -> right punch (mirrored jab)
    Mirrored variants are the state's Mirror flag on the same clip (both
    hands on the weapon, so a mirrored swing still holds it).
-   **Per-attack strike timing.** Every baked clip now carries `HitActive`
    (1 around the striking point's speed peak: weapon tip 0.8 m along the
    prop, or the faster fist; >= 25% of peak, 3 frames lead-in) besides
    AttackTwist. `HeldItemView.IsStriking` reads it; `PlayerCombat` sweeps
    only while striking and ends the swing after it (fallback: the
    weapon's Hit Window Start/End, now documented as fallback). The hitbox
    source returns several capsules (`MeleeCapsule`): the weapon's
    MeleeHitbox plus every free fist (both with empty hands, the right
    one next to a shield). Capsules are tracked every frame of the swing,
    so a 1-2 frame strike still sweeps its whole arc.
-   **Full Stance layer** (new, between Base and Upper Body, full body,
    weight from PlayerAnimator: fades to 1 at 4/s only while HoldStyle != 0,
    no move input and grounded): Kevin's full-body combat idle per style
    (1H/shield, 2H, polearm), baked with a `FullStanceTwist` curve that
    PlayerAnimator subtracts from AttackTwist (the hips already come from
    the clip there).
-   Pose/attack transitions are interruptible (Destination), so a combo's
    next attack cuts into the previous one's return-to-stance blend
    (measured: next state the same frame, was +0.27 s).
-   `PlayerCombatAnimatorSetup` rewritten around an attack table (style,
    variant, clip, mirror, strike point) validated against AttackCombo;
    baked clips renamed after their source (`Attack2H01`,
    `Attack2H01_Mirror`, `Atk_P_1_Mirror`, ...); the five superseded bakes
    from 2026-10-17 were moved to the OS trash. `AttackMirror` parameter
    removed (AttackVariant replaces it).
-   Verified in Play Mode (attacks fired on a timer from the game loop):
    full stance weight 1.00 standing with a sword (twists cancel to -3
    degrees), wide-legged guard pose; sword combo Slash Right -> Slash
    Left -> Overhead each with its STRIKE window; unarmed Jab Left -> Jab
    Right; greatsword Chop -> Chop Other Side, both arcs end in front
    (0 degrees); spear Thrust (+15) -> Thrust Other Side (-5) -> Slam; no
    console errors. Not tested in play: shield combo, maces/daggers (same
    one-handed states).

### v0.1 --- 2026-10-18 (Hammer model; building only with the hammer)

Developer request: use their Blender hammer model; building only with the
hammer - hold it and RMB enters/leaves build mode (B must not open it any
more), LMB builds, with a hammer-strike animation; the hammer is crafted
from 4 wood + 2 stone without a workbench.

-   **Hammer model** `Art/Models/Tools/Hammer.fbx` (developer's Blender
    export): came in 6.4 m tall (x100 export scale) - importer Scale
    Factor set to 0.0703 (= 0.45 m long, head 0.26 m), animation import
    off. Orientation was already right (handle up, origin at the handle
    bottom). Both Blender materials have the same orange colour.
    -   `Prefabs/Item/Held/WoodHammer_held` (grip 9 cm up the handle,
        MeleeHitbox across the head), `WoodHammer_item` rebuilt in place
        (model lying flat, box collider fitted), icon rendered to
        `Art/Icons/Rendered/Icon_WoodHammer.png`; `WoodHammer` item got the
        Held Prefab.
-   **Recipe** `WoodHammerRecipe`: 4 Wood + 2 Rock, workbench tier 0
    (hand crafting; was 5 Wood).
-   **Building needs the hammer** (`PlayerBuilding`): new required
    `Equipment` field; build mode only while a Hammer tool is in the main
    hand; toggled by the new `PlayerInputHandler.SecondaryPerformed` (RMB
    press, the Block action; suppressed while a menu is open) - the
    `ToggleBuild` (B) event is no longer subscribed (the action/binding
    still exists in the input asset, unused); leaves build mode when the
    hammer is put away (Equipment.Changed) or the component is disabled
    (death); `PiecePlaced` event + 0.6 s placement cooldown;
    `HoldsHammer` / `UsesSecondaryAction` queries.
-   `PlayerCombat` doesn't block while RMB belongs to building (hammer
    held or build mode on).
-   **Hammer strike**: animator setup adds a `BuildStrike` trigger and a
    "Build Strike" state on Upper Body (Kevin overhead 2H blow, x1.8);
    `PlayerAnimator` (new optional `Building` ref) fires it on
    PiecePlaced. Purely visual - no combat swing.
-   Scene `WorldGenTest`: PlayerBuilding.Equipment and PlayerAnimator.Building
    wired.
-   Verified in Play Mode with queued real input: RMB without the hammer
    and B both left build mode off; with the hammer RMB turned it on; a
    Wood Foundation was built. The developer was playing in the editor at
    the same time, so the rest of the scripted scenario (strike animation,
    RMB to exit, leaving on unequip) was not observed - to be checked by
    hand. No console errors.

### v0.1 --- 2026-10-18 (Build menu, hammer demolish with refund)

Developer request: demolish what you built with the hammer; in build mode
the inventory key opens an inventory-like grid of building pieces (walls,
floor, roof, ...) with a Demolish choice - Valheim-style.

-   **Build menu** - new `UI/BuildMenuUIController.cs` +
    `BuildMenuPanel.uxml/.uss` (same look as the inventory, same screen
    spot), scene object "BuildMenuUI" (UIDocument with NAV_PanelSettings).
    While build mode is on, the inventory key (I) opens it instead of the
    inventory (`InventoryUIController` got an optional `Building` field and
    ignores the key then). Slot 1 = Demolish (hammer icon, reddish slot),
    then every known piece with its icon; selection framed in gold,
    unaffordable pieces dimmed; hovering shows "name - cost (have)", red
    when short. Click selects and closes the menu; it also closes when build
    mode ends.
-   **PlayerBuilding**: `KnownPieces`, `SelectedIndex`, `SelectPiece(i)`,
    `SelectDemolish()`, `IsDemolishSelected`, `DemolishTarget`,
    `StateChanged` and `PieceDemolished` events. Demolish tool: no ghost;
    the placed piece under the crosshair (within 8 m of the player) is
    tinted red via MaterialPropertyBlock; LMB destroys it and refunds its
    full cost into the inventory (overflow dropped as pickups at the piece),
    same 0.6 s cooldown as placing. Mouse wheel steps through pieces and
    leaves Demolish. Rotate does nothing with Demolish.
-   **BuildingPiece is no longer an IInteractable** - E doesn't demolish
    any more (hammer only), and E now reaches a piece's own interactables
    (workbench, campfire) without a "Demolish" prompt in the way.
-   HUD crosshair with Demolish: red while a piece is targeted, neutral
    otherwise. `PlayerAnimator` plays the hammer strike on demolish too.
-   Verified in Play Mode (queued real input + menu selection through the
    same API the click uses): hammer + RMB -> build mode; I -> build menu
    open, inventory stayed shut (screenshot: Demolish + 7 pieces,
    Foundation selected, "Wood Foundation - 3 Wood (30), 2 Rock (10)");
    LMB placed a foundation (wood 30->27, rock 10->8, strike animation);
    Demolish targeted it (red tint + red crosshair, screenshot) and LMB
    removed it with full refund (wood 27->30, rock 8->10) and the strike
    animation. No console errors. Not covered: the actual mouse click on a
    slot (selection called directly), overflow drop when the inventory is
    full.

### v0.1 --- 2026-10-18 (Workbench build area, workbench needs a roof)

Developer request (Valheim rules): pieces can only be built after placing a
workbench and only within N metres of it; the workbench itself is only
usable indoors (under a roof).

-   `WorkbenchDefinition`: `Build Radius` (20 m) and `Requires Roof` (on).
-   `Workbench`: static `AllWorkbenches` (real benches only - a build ghost
    never registers), `IsInBuildArea` / `AnyBuildAreaContains`. Shelter: 5
    rays straight up from 1.4 m above the bench (centre + 4 at 0.45 m);
    the first solid hit of each must be a placed BuildingPiece other than
    the bench's own (terrain, trees, sky, characters don't count); >= 4 of 5
    covered = sheltered. Re-checked every 0.5 s; on change it calls
    `PlayerCrafting.NotifyWorkbenchChanged` for players in range.
    `UsableTier` = Tier when sheltered, else 0.
-   `PlayerCrafting.NearbyWorkbenchTier` now uses UsableTier; new
    `NearbyUnshelteredWorkbenchTier`. Crafting panel requirement line says
    "... - the workbench needs a roof" when a bench of the right tier is in
    range but uncovered; it refreshes by itself when a roof is built or
    removed.
-   `BuildingPieceDefinition.Requires Workbench` (default on; off for
    Workbench and Campfire). `PlayerBuilding.CanPlace` also needs
    `IsInBuildArea`; new `PlacementHint` ("Aim at the ground" / "Needs a
    workbench nearby" / "Not enough materials") shown under the crosshair
    in build mode (HUD prompt line, no [E]). Build menu info adds "Needs a
    workbench nearby" for such pieces.
-   **Bug fixed - build ghosts ran their scripts:** the ghost is a full
    prefab copy, and its BuildingPiece registered as a placed piece (the
    prefabs carry their Definition), so a workbench ghost opened a build
    area and a ghost could snap to its own points. `SpawnGhost` now
    disables every MonoBehaviour on the ghost except BuildingSnapPoint.
-   Verified in Play Mode: no bench -> foundation can't be placed, HUD
    "Needs a workbench nearby"; workbench ghost selected -> 0 benches / 0
    pieces registered; workbench placed -> foundation placeable; bench
    without roof -> craft tier 0, panel "... the workbench needs a roof";
    a roof piece placed 2.5 m above -> sheltered, tier 1, requirement met;
    roof removed -> back to "needs a roof" automatically. No console errors.
-   Not done: walls aren't required, only a roof overhead. (The build
    radius circle was added right after - see next entry.)
-   **Build radius shown (developer follow-up, same day):** new
    `Presentation/Building/WorkbenchAreaIndicator.cs` (scene object
    "WorkbenchAreaIndicator", refs PlayerBuilding + URP Unlit shader so it
    ships in builds). While build mode is on it draws a dashed yellow circle
    at BuildRadius around every placed workbench: one closed LineRenderer
    per bench, 128 points each dropped onto the ground below (characters
    ignored) + 0.12 m, dashes from a generated 2-texel alpha-clipped texture
    tiled every 1.2 m; rebuilt when the bench count changes and once a
    second; hidden outside build mode. Verified: screenshot from above shows
    the 20 m dashed ring following the terrain; 1 line in build mode, 0
    after leaving it; no console errors.

### v0.1 --- 2026-10-18 (Demolish drops materials in the world)

Developer request: a demolished piece's materials must drop into the world,
not appear in the player's inventory.

-   `PlayerBuilding.DropCost` (was RefundCost): the piece's full cost is
    spawned as ItemPickups, one stack per ingredient, thrown out from the
    piece's collider centre (random offset within its footprint, max
    1.2 m, outward + upward impulse - new `Drop Scatter Force` 1.5 /
    `Drop Upward Force` 2, same feel as ResourceNode drops). The piece is
    deactivated before the drops spawn (Destroy is end-of-frame; the drops
    would otherwise be pushed out of the still-solid collider). Nothing is
    added to the inventory. Build menu Demolish text updated.
-   Verified in Play Mode: foundation placed (wood 40->37, rock 20->18),
    demolished -> inventory unchanged (37/18), pickups "Wood x3" and
    "Rock x2" on the ground where it stood (screenshot); no console errors.

### v0.1 --- 2026-10-18 (Production order: slice -> creatures -> tiers -> bosses)

Developer asked for a plan review and when creatures, bosses and visuals
will be worked on. Agreed order recorded (no code changes):

-   `DEVELOPMENT_ROADMAP_v0.1.md`: new section "Production Order from here"
    before Phase 12 - Stage A (close the Vertical Slice), Stage B (creatures,
    with early visuals in parallel), Stage C (resources and tiers 1--2),
    Stage D (bosses: framework on one placeholder boss first), Final Visuals
    after Stage C (asset strategy decision first).
-   "Current Next Step" now opens with the 2026-10-18 status and this order.

### v0.1 --- 2026-10-18 (First test build for players)

-   Windows 64 release build (Mono, MainMenu + WorldGenTest) at
    `Builds/NAV_Test_0.1.0/NAV.exe`, zipped as `Builds/NAV_Test_0.1.0.zip`
    (~59 MB, without the `*_BurstDebugInformation_DoNotShip` folder).
    `Builds/` is git-ignored.
-   Build-only bug fixed: rain would render pink in a player build -
    `WeatherEffects` got its URP particle shader via `Shader.Find`, which
    doesn't pull the shader into a build. Now it copies a material asset
    (`Materials/Weather/Rain.mat`, URP Particles/Unlit, transparent;
    new field `Rain Material Template`). Same treatment for the workbench
    radius circle (`Materials/Building/WorkbenchAreaDash.mat`, URP Unlit
    alpha clip; new field `Dash Material Template`) so its alpha-clip
    variant isn't stripped. Both assigned in WorldGenTest; `Shader.Find`
    stays only as a fallback.
-   Smoke test: the build starts, the main menu loads, a new world is
    created, returning to the menu and quitting work, no errors in
    Player.log. Rain in the rebuilt player not yet seen in person (weather
    is random).
-   Known: `PlayerSettings.productName` is "NAVъ" (typo) - shows in the
    window title, and saves go to `%USERPROFILE%/AppData/LocalLow/DefaultCompany/NAVъ/`.
    Fixing it moves the save folder (existing editor saves would no longer
    be found unless copied over).

### v0.1 --- 2026-10-21 (Save versioning, crash-safe write, backup)

Stage A item from the status review: saves only stored the seed, so any
generation change silently broke old saves, and a crash mid-write could
destroy a save (direct `File.WriteAllText`).

-   `SaveGameData`: `FormatVersion` (layout) and `WorldGenerationVersion`.
    Old files read as 0 and `SaveSystem.Migrate` upgrades them (version 0 ->
    1: same layout, generation version assumed 1).
-   `SaveSystem.FormatVersion = 1`, `SaveSystem.WorldGenerationVersion = 1`.
    **Rule: bump `WorldGenerationVersion` on any change that moves terrain or
    resources for the same seed** (WorldGenerator code, WorldGenerationSettings
    or BiomeDefinition values). Bump `FormatVersion` + add a Migrate step when
    a save field is renamed/removed/changes meaning.
-   Crash-safe write: `<id>.json.tmp` first, then `File.Replace` onto
    `<id>.json` keeping the previous save as `<id>.json.bak` (copy+move
    fallback if Replace isn't supported). `Load`/`ListSaves` fall back to
    `.bak` when the main file is missing or unreadable (also a parsed file
    with no SaveId counts as corrupt). `DeleteSave` removes .bak/.tmp too.
-   Save from a newer build (FormatVersion > current): listed as "saved by a
    newer version", can't be loaded.
-   Save with an older world generation: listed as "older world version",
    the load dialog warns (terrain may differ, buildings may be out of place,
    resources grow back). On load `SaveManager` drops `DepletedResourceIds`
    (they'd point at other nodes) and lifts the player onto the ground if
    below it (new `WorldGenerator.LiftAboveGround`). Buildings stay where
    they were. The next autosave stamps the current version.
-   Verified via editor code against a throwaway save id: two saves -> .json
    + .bak (old content), no .tmp; corrupted main -> Load returns the backup;
    main deleted -> still listed through .bak; legacy file without versions
    -> FormatVersion 1 / generation 1, not outdated; FormatVersion 99 ->
    refused; DeleteSave removes both files. Existing 10 saves still list.
    Compiles with no errors.
-   Not verified: the outdated-world path in Play Mode (needs a version
    bump) and the new Load-list labels/dialog text in the real menu.
-   Changed files: Core/Save/SaveSystem.cs, SaveGameData.cs, SaveManager.cs,
    World/Generation/WorldGenerator.cs, UI/MainMenuUIController.cs.

### v0.1 --- 2026-10-21 (Damage feedback: stagger, hit particles, placeholder sounds)

Stage A item: hits were only visible in the console/HUD, so creatures and
combat couldn't be judged.

-   Gameplay (Combat): `HitSurface` enum + `IHitSurface` (what a struck object
    is made of), `IHitReactive.ReactToHit(direction)` (physical reaction to a
    melee hit), `MeleeHitInfo` (collider, contact point, swing direction,
    weapon, surface, counted, combatant, killed), `IncomingHitResult`
    (Hit/Blocked/Parried).
-   `PlayerCombat`: new events `HitLanded(MeleeHitInfo)` (every new contact,
    once per target per swing) and `DamageReceived(result, amount)`. Contact
    point = nearest point of the struck collider to the capsule step (bounds
    for concave meshes/terrain); direction = the striking capsule's travel
    this frame. After `TakeDamage` it calls `IHitReactive.ReactToHit`.
-   `IMeleeHitReceiver.ReceiveMeleeHit` now returns bool (did the hit count).
    `ResourceNode` returns false for the wrong tool and is an `IHitSurface`
    (axe nodes = Wood, pickaxe nodes = Stone - derived, no asset change).
-   `Creature`: `IHitSurface` (Flesh) + `IHitReactive`: stagger for
    `StaggerSeconds` (agent stopped, no attack until it ends, path kept so
    Chase/Flee resumes) and a knockback slide of `KnockbackDistance` along
    the swing via `NavMeshAgent.Move`. New `CreatureDefinition` fields
    (defaults 0.35 s / 0.5 m; existing assets get the defaults).
-   Presentation: `Presentation/Combat/HitFeedback.cs` (one scene object):
    particle burst at the contact point coloured by surface (blood sprays
    along the blow, wood chips / stone shards + a few sparks bounce back), a
    spatial sound per surface, a whoosh per swing; wrong-tool hits get a few
    grey chips and a dull clunk. Target reaction: creature flashes white
    (MaterialPropertyBlock `_BaseColor`) and squashes; killed creature tips
    over away from the blow and sinks onto the ground until it despawns;
    tree/rock sways ~2.5° for 0.35 s. Player: hurt / block / parry sound and
    burst on incoming hits. One runtime ParticleSystem (world space, gravity,
    world collision, shrink over lifetime) and a pool of 10 AudioSources.
-   `Presentation/Combat/PlaceholderCombatAudio.cs`: procedural clips (3
    variations each) - flesh, wood, stone, dull, swing, hurt, block, parry.
    Same approach as PlaceholderWeatherAudio; swap for real clips later.
-   Editor: menu **NAV/Setup/Add Hit Feedback To Scene** - creates
    `Materials/Combat/HitParticle.mat` (copy of Rain.mat, white base colour)
    and a `HitFeedback` object wired to the scene's PlayerCombat. Re-running
    re-wires instead of duplicating.
-   Verified: Unity MCP was disconnected, so the runtime and editor assemblies
    were compiled outside Unity with dotnet against the generated csproj
    (temporary copies with the new files) - both build with no errors.
-   Known limits: creatures are capsules, so the "fall" is a capsule tipping
    over; no hit-stop or camera shake; creature attacks have no wind-up, so
    stagger only delays the next bite.
-   **Play Mode check (same day, Unity MCP back; driven through the bridge
    with scripted swings via PlayerCombat.HandleAttack and per-frame probes):**
    menu run, scene saved with HitFeedback. Boar punch: hit 7 frames after
    the swing, 40->36 HP, stagger 0.36 s, pushed 0.52 m away, squash, flash
    (screenshot +3 frames: white, +12: back to brown), flee afterwards. Wolf
    with 3 HP: killed by the punch, fell away from the player (dot 0.95),
    lay flat, lowered 0.42 m, loot dropped; it had bitten the player first ->
    DamageReceived(Hit, 12). Fists on a tree: counted=false (no axe). Axe:
    18 wood particles, sway +-2 deg with damping. No console errors.
-   **Fixed during the check:** knockback used the weapon's travel at contact
    - a fist hook moves back toward the player, so the boar was pulled in.
    New `MeleeHitInfo.Away` (flat, attacker -> target) drives knockback, the
    death fall, the sway axis and the burst directions; `Direction` stays the
    swing travel. HitFeedback got `[DefaultExecutionOrder(100)]` so a hit's
    reaction shows in the same frame. Particles 0.07 -> 0.12 m, counts 16/18
    (serialized in WorldGenTest).
-   Not seen yet: block / parry sounds (needs real RMB input), pickaxe on
    stone (the scripted placement kept missing the big rock).
-   Gotcha found: after Unity loses focus the game's pause menu may open
    (timeScale 0) - frames still render but nothing advances.

### v0.1 --- 2026-10-21 (Valheim-style tree felling)

Developer request: a tree must not shrink when hit; when felled the trunk
falls physically, the player chops it into 2 smaller logs, and the logs
drop the items. Follow-ups the same day: use the added Wood Pack's log
models, make the stump bigger, and replace the tree with the bare trunk
the moment it's felled (not after it lands).

-   `ResourceNodeDefinition`: `Shrink On Hit` (rocks keep it, tree stages
    off), `Becomes Prefab` (next stage spawned on depletion), `Leaves Behind
    Prefab` (stump), `Fall Impulse` (pushed into the top of a Rigidbody next
    stage, away from the interactor).
-   `ResourceNode`: `Becomes Spawn Points` (one next-stage instance per
    point, e.g. 2 log positions along the trunk; empty = own pose); spawned
    stages inherit the node's layer/parent and its Rigidbody motion; 0.4 s
    spawn grace so the felling swing doesn't also hit the new trunk;
    `Definition` getter. Drops still work as before (rocks unchanged).
-   `WorldGenerator`: a node depleted in a save leaves its `Leaves Behind
    Prefab` (the stump) when the world is regenerated on load.
-   New `Gameplay/Items/FallingTree.cs` on the trunk: detects landing (upper
    trunk touching down past 55 deg tilt, or 88 deg, or 6 s), then raises
    damping so it settles; static `AnyFelled` / `AnyLanded` for effects.
-   `PlayerCombat`: gathering aim assist - at the strike, an IMeleeHitReceiver
    under the crosshair within weapon Range is struck too (a chest-high swing
    passed over a log on the ground). Never for IDamageable - combat stays
    contact-only.
-   `HitFeedback`: no scripted sway on Rigidbody nodes; felling = cloud of
    needles over the tree's height (hides the crown vanishing) + crack;
    landing = chips/needles along the trunk + new placeholder `Tree Fall`
    thud. `Burst` takes size/speed scale.
-   Editor menu **NAV/World/Build Spruce Felling** (`TreeFellingSetup.cs`)
    builds `Prefabs/World/Felling/`: `SpruceStump` (Ultimate Nature
    UNS_Stump at 1.4x, sunk 0.35 m so its roots go into the ground - 1.6 m
    wide, 0.86 m above ground, per developer feedback), `SpruceFallen` (Wood Pack `Log_1` stretched
    to a 10 m x 0.64 m trunk standing on the cut at 0.9 m, box collider,
    400 kg, FallingTree, 2 log points), `SpruceLog` (Log_1 at 4.6 m x 0.6 m,
    box collider, 80 kg), `LogFriction.asset` (friction 1, Maximum combine);
    definitions `ScriptableObjects/World/Felling/SpruceFallenNode` (3 hits ->
    2 logs) and `SpruceLogNode` (2 hits, the tree's old drops: 3 wood + 25%
    resin, so 6 wood per tree now); `TreeWoodNode` re-pointed (3 hits, no
    drops, becomes SpruceFallen, leaves SpruceStump, impulse 300). Re-running
    overwrites in place.
-   Box colliders, not capsules: first try with capsules - the trunk and
    logs rolled ~30 m downhill into the lake.
-   Verified in Play Mode (scripted axe swings): 3 hits fell the tree, stump
    stays, the bare trunk topples away from the player (~2.5 s, slow start),
    lands at ~68 deg on contact and stops (moved 1.3 m); 3 hits split it into
    2 logs next to it; 2 hits on a log drop the wood. Screenshots checked.
    No console errors. Test worlds deleted.
-   Not done / later: the falling trunk doesn't hurt creatures or the player;
    fallen trunks and logs aren't saved (gone after reload, like dropped
    items); only the spruce has the chain; the Wood Pack Log_1 has pointed
    ends - another variant may suit better; a downward chop animation would
    be nicer than the aim assist.

### v0.1 --- 2026-10-21 (Real swing whooshes per weapon class)

Developer added "Whooshes SFX Pack LITE Edition Unity" (24 clips: Extra
Fast / Short / Medium / Long x Standard / Heavy(Light for Extra Fast), 3
each) and asked to match them to the weapon types. First real audio assets
in the project.

-   Measured the clips (editor code over their samples): audible whoosh
    ~0.1 s (Extra Fast), ~0.15 s (Short), ~0.3 s (Medium), ~0.7 s (Long),
    peak 0.05-0.10 / 0.11-0.17 / 0.23 / 0.51-0.70 s after the clip start;
    Heavy = darker (lower zero-crossing rate), same envelopes.
-   Measured the swings in Play Mode (strike start = HitActive curve):
    every two-handed class strikes at a fixed 0.445 s at animation speed 1
    (0.25-0.34 s with the weapons' speeds); one-handed combos and the spear
    strike at different moments per variant (sword 0.06 / 0.14 / 0.30 s).
-   New `Presentation/Combat/SwingSoundSet.cs` (ScriptableObject): per
    WeaponClass clips + volume + base pitch; per AttackStyle fixed strike
    time; strike lead 0.04 s; pitch jitter 0.06.
-   `PlayerCombat`: new event `StrikeStarted(weapon)` - first striking frame
    of each swing, hit or miss.
-   `HitFeedback` (`Swing Sounds` field): the whoosh's loudest moment is put
    on the strike - TwoHanded starts it at attack start (delayed, or started
    part-way into the clip) so the build-up plays over the backswing; other
    styles play on StrikeStarted, skipping the clip's pre-peak part. Clip
    peaks are computed from the samples (10 ms RMS) once in Awake. No set /
    no clips for a class = the old procedural whoosh at swing start.
-   Mapping (editor menu **NAV/Setup/Build Swing Sounds**, `SwingSoundSetup.cs`,
    asset `ScriptableObjects/Audio/SwingSoundSet.asset`, assigned in
    WorldGenTest): Fists - Extra Fast Light (pitch 1.05); Dagger - Extra
    Fast Light (1.12, brightest); Spear - Extra Fast (0.95, sharp thrust);
    Sword - Short (1.0); Mace - Short Heavy (0.95); Shield - Short Heavy
    (0.85); Hand Axe incl. Stone Axe - Medium (1.0); Tool (pickaxe) - Medium
    Heavy; Greatsword - Long; Battle Axe - Long Heavy; Warhammer - Long Heavy
    at pitch 0.88 (heaviest). Volumes 0.45 (fists) .. 0.75 (warhammer).
    The menu also sets the pack clips to Force To Mono + Decompress On Load
    (3D sounds; samples readable for the peak).
-   Verified in Play Mode, 3 swings per class: the whoosh peak is heard
    0.025-0.07 s after the strike starts in every case (strike lasts
    ~0.08-0.11 s), including each one-handed combo variant. No console
    errors. Not judged by ear - volumes/pitches are a starting point.
-   Swinging at nothing still whooshes (it's the swing, not the hit).

### v0.1 --- 2026-10-21 (Storage chest + container save; test build 0.1.1)

Stage A item "storage chest + container save" (last open Phase 2 item, one of
Phase 11's).

-   `IItemContainer.IsStorage` (Gravestone / WeaponRack: false). New
    `Gameplay/Inventory/StorageContainer.cs`: IInteractable + IItemContainer,
    title "Chest", 10 slots (Valheim's wooden chest), `IsOpen` /
    `OpenChanged` (set by the container panel), `DropContents(...)`.
-   Container panel (`GravestoneUIController`, name kept so scene references
    stay): for storage it stays open when empty, stacks can be rearranged
    inside it, and `TryReceiveFromPlayer` takes a stack dragged from the
    player's Inventory panel - onto a chest slot, or into the first slot it
    fits when released on the panel background. Opens/closes the chest's lid
    via SetOpen. `InventoryUIController` got the optional `Container Panel`
    reference (wired in WorldGenTest) and asks it first on a drop outside its
    own grid.
-   **Bug fixed on the way:** dragging a stack from the inventory onto the
    gravestone panel used to throw it into the world (the inventory treated
    anything outside its own panel as the world). Now a drop on a take-only
    container panel is just ignored.
-   `PlayerBuilding` demolish: a chest spills its contents as pickups next to
    its refunded materials.
-   Save: `BuildingSaveData.ContainerSlots` (new field, older saves read it as
    empty - no FormatVersion bump); `SaveManager` writes/restores it for any
    piece with a StorageContainer (shared `BuildSlotsData` / `ApplySlots`,
    also used for the player inventory now).
-   `Presentation/Building/ChestLidAnimator.cs`: lid swings to -100 deg while
    open, 360 deg/s.
-   Editor menu **NAV/Build/Build Wood Chest** (`ChestSetup.cs`): prefab
    `Prefabs/Build/WoodChest` in the workbench's style (cubes with its wood
    material + new `Materials/Building/ChestIron.mat` bands, hasp, lock; Lid
    child pivots on the back hinge; BoxCollider 1 x 0.62 x 0.6, centre pivot),
    definition `ScriptableObjects/Building/WoodChestPiece` (Chest, 10 wood,
    needs a workbench nearby), icon `Art/Icons/Icon_WoodChest.png` (rendered;
    `ItemIconRenderer.RenderIcon` got an optional pose), registered in
    BuildingPieceDatabase and the scene's PlayerBuilding (8 pieces now).
-   Verified in Play Mode (scripted): chest placed, opened through the
    panel's own handler (panel visible, IsOpen, lid ~80-100 deg; screenshot:
    "Chest" grid next to the inventory), wood/axe dropped onto chest slots,
    flint onto the panel background -> first free slot, the equipped axe
    unequipped when moved; closed -> lid 0; autosave -> JSON has the chest
    with 2 slots; scene reloaded from that save -> chest at the same spot,
    same items in the same slots, registered as a piece; demolished -> wood
    (cost + contents) and the axe dropped as pickups. No console errors.
    Test worlds deleted.
-   Not covered: real mouse drags (the drop handlers were called with the
    slot elements directly), placing the chest through the build menu (same
    path as every other piece). Chest grid wraps 6 + 4 (panel width is the
    gravestone's) - a 5 x 2 layout would look tidier.

**Test build 0.1.1:** Windows 64, Mono, MainMenu + WorldGenTest, built from
the editor (BuildPipeline) - succeeded, 0 errors / 0 warnings, 1:23 min,
`Builds/NAV_Test_0.1.1/` + `Builds/NAV_Test_0.1.1.zip` (59.3 MB, without the
Burst DoNotShip folder). Smoke test: started windowed, ran 20 s at the main
menu, Player log clean (only the usual d3d12 info-queue notice). Gameplay in
the build (new world, sounds, chest, felling) not clicked through - needs a
person at the menu.

### v0.1 --- 2026-10-21 (Animal models: Tiger as Forest Wolf, Deer instead of Wild Boar)

Developer added the ithappy "Animals FREE" pack and asked for the tiger (as
the wolf, for now) and the deer (replacing the boar). The pack has idle /
walk / run only (tiger also a rare idle) - no attack, hit or death clips.

-   Editor menu **NAV/Creatures/Apply Animal Models** (`CreatureModelSetup.cs`):
    the pack prefab goes in as the "Model" child (its CharacterController /
    CreatureMover / MovePlayerInput removed - the NavMeshAgent moves the
    creature), the capsule mesh is gone, root at the feet (agent base offset
    0). Tiger at 0.7 scale (~2.1 m long); deer at 1. The boar prefab and
    definition were renamed to `Deer` / `DeerCreature` (same GUIDs, so the
    Forest/Plains biome spawn lists still point at them), display name "Deer".
-   Hit volume: a box from 0.15 m up to the withers (tiger 0.7 x 1.15 x 2.0,
    deer 0.64 x 1.45 x 1.4) instead of the capsule - the torso capsule sat
    under the player's chest-high punches.
-   Speeds for the clips: wolf walks 1.8 on patrol, chase x3.5 (~6.3 m/s as
    before); deer walks 1.2, flees x5 (6 m/s). Agent acceleration 20,
    stopping distance 0.9 x attack range; tiger attack range 1.7 (2.6 bit
    from out of sword reach, 2.0 left the muzzle out of fist reach).
-   `Creature`: `AttackPerformed` / `Died` events, `Definition` getter;
    `EnterAttack` zeroes the agent velocity (it used to coast ~1 m into the
    target out of a 6 m/s chase).
-   New `Presentation/Animation/CreatureAnimator.cs`: Vert/State from the
    agent's real speed, playback speed scaled so feet match the ground
    (walk/run clip speeds 0.7/2.8 tiger, 1/4 deer; range 0.6-2.4); attack =
    procedural lunge of the model (0.4 m, 0.35 s, head-down pitch); death =
    the model rolls onto its side about its feet and the Animator freezes.
    `HitFeedback` leaves the death fall of such creatures to it; flash colour
    is now a red tint (white doesn't show on the pack's white-based texture).
-   Verified in Play Mode: deer patrols with the walk clip at playback 1.0
    (1.2 m/s); wolf notices the player, walk -> run (playback ~2.2), stops at
    its attack range, lunges every ~1.2 s, idles between bites; killed by
    fists in 6 swings (9 contacts), rolls onto its side (model up axis
    horizontal), Animator stopped. No console errors.
-   Gotcha: Unity silently left the new `Presentation/Creatures/` script out
    of compilation while my shell's working directory was inside that new
    folder; moving the file to `Presentation/Animation/` fixed it.
-   Not done: real attack/hit/death animations (pack has none), creature
    sounds, the tiger stays a stand-in for a wolf model.

### v0.1 --- 2026-10-21 (Valheim-style facing, head look, aimed swings)

Developer request: swings only ever hit at one fixed height, so ore or a
creature below that plane couldn't be hit even when looked at; and the body
always turned with the camera. Wanted: the swing goes where the player looks
(only in front of the body), the body stands as it is while the camera moves,
the head turns toward the view within limits - like Valheim.

-   `PlayerMotor`: body yaw no longer copies the camera. Moving turns it toward
    the move direction; standing still leaves it; `FaceAim(seconds)` snaps it to
    the camera's yaw (0.05 s smooth) - `PlayerCombat` calls it on every attack
    (max(0.6 s, cooldown)) and every frame a block is held. New
    `MoveDirection` / `IsFacingAim`.
-   `PlayerAnimator`: MoveX/MoveY = the move direction in the body's own space
    (forward run while running where it faces; strafe while facing the aim).
    Head look via `OnAnimatorIK` (look-at weight 1, body 0.15, head 0.85, clamp
    0.6 ~ about 90 deg). Aim bend: while facing the aim, the spine
    (Spine/Chest/UpperChest 40/35/25%) bends about the body's right axis by
    the angle from the chest to the crosshair's hit point (or 0.6 x camera
    pitch), x1.35 gain, clamped -30..+80 deg; applied in LateUpdate before
    PlayerCombat sweeps the weapon, so hits stay physical contact.
-   Verified in Play Mode: standing, camera turned 100 deg -> body yaw
    unchanged, head turned 81 deg; attack -> body faced the camera within
    0.25 s; lowest point of the strike above the feet - fists 1.04 m level ->
    0.33 m looking down; sword 0.54 m -> -0.20 / -0.47 m (into the ground) at
    55 / 70 deg camera pitch. Screenshots checked. No console errors.
-   Not covered: real keyboard movement (turning toward the move direction is
    only code-reviewed - scripted tests can't press WASD), how the bow-down
    looks to the eye at every angle; building placement still uses the
    camera's yaw (unchanged).

### v0.1 --- 2026-10-21 (No gathering on E)

Developer request: now that gathering is done with tools, E must only pick
things up, open (chests, doors) and use things - no gather-by-E and no gather
prompt.

-   `ResourceNode` is no longer an `IInteractable` / `IContextualPrompt`:
    `InteractionPrompt`, `GetPrompt`, `CanInteract`, `Interact` removed. A
    node is gathered only by a weapon/tool contact (`IMeleeHitReceiver`, with
    the tool requirement and the crosshair aim assist as before). The fallen
    trunk and the logs are ResourceNodes too, so the same applies to them.
-   Verified in Play Mode: crosshair on a rock -> no current interactable, no
    prompt; on an item pickup -> "Pick up Wood" as before. No console errors.
-   Side effect: E aimed through a tree/rock doesn't reach an item behind it
    (the ray stops at the node's collider) - same as any other solid object.

### v0.1 --- 2026-10-21/22 (Settings window: audio, controls, graphics)

Developer request: a full Settings window in the main menu and the pause
menu - sound, controls, graphics.

-   `Core/Settings/GameSettingsData.cs` + `GameSettings.cs` (static, like
    SaveSystem): loaded from `persistentDataPath/settings.json` before the first
    scene (RuntimeInitializeOnLoadMethod), applied to the engine, `Changed`
    event for everything else; `Apply()` live, `Save()` when the window closes;
    presets and per-tab resets. In the editor the URP asset / QualitySettings
    values it touches are remembered and restored when Play Mode ends.
-   Audio: Master (AudioListener.volume), Effects (HitFeedback - hits,
    whooshes), Ambience (WeatherEffects - rain, thunder), Music (stored only,
    no music yet).
-   Controls: mouse sensitivity multiplier 0.2-3x and invert Y
    (ThirdPersonCameraController); rebinding of the keyboard/mouse bindings of
    Move (WASD parts), Jump, Sprint, Attack, Block, Interact, Inventory,
    Crafting, RotatePiece and Hotbar 1-6 via Input System interactive
    rebinding (Esc cancels, Esc itself not rebindable, a key already used by
    another listed action is swapped onto it). Overrides saved as JSON in the
    settings and applied by `PlayerInputHandler` (now and on Changed). Key
    names come from the binding path (W/A/S/D), not the OS layout.
    `PlayerInputHandler`: hotbar slot = index of the binding that fired (was
    parsed from the key's digit - would break once rebound).
-   Graphics: preset Low/Medium/High/Ultra/Custom; display mode, resolution
    (build only), VSync, frame limit, field of view 50-90; object draw
    distance 80-400 m/Max (camera `layerCullDistances` for the WorldResource
    layer, spherical - trees/rocks/ore only, terrain and sky stay); render
    scale 50-100%; shadows Off/Low/Medium/High (URP shadow distance 0/30/50/90,
    map 1024/2048/4096, cascades); MSAA off/2/4/8; texture quality
    full/half/quarter (globalTextureMipmapLimit). The old
    `RenderDistanceController` (fog + far clip, never placed in a scene) was
    left as it was - its linear fog would fight the weather fog and its
    50-150 m far clip would cut the terrain.
-   UI: `UI/SettingsPanel.uxml/.uss` (pause-menu palette; tabs; rows built in
    code) + `UI/SettingsUIController.cs` (Open(onClosed)/Close, Esc closes
    unless a rebind is listening). Settings buttons in MainMenuPanel and
    PausePanel; `PauseUIController` ignores Esc while Settings is open and
    hides its panel underneath. Editor menu **NAV/Setup/Add Settings UI To
    Scene** (`SettingsUISetup.cs`) - run and saved in MainMenu and
    WorldGenTest (sorting order 30).
-   Verified in Play Mode: opened from pause (pause panel hidden, game stays
    paused) and from the main menu; all three tabs rendered (screenshots);
    master 50% -> AudioListener 0.5; effects 25% -> category volume 0.25; FOV
    80 -> camera 80; shadows Off -> URP shadow distance 0 (preset -> Custom);
    preset Low -> render scale 0.75, shadows Low, objects 150 m; object
    distance 150 -> WorldResource cull 150, spherical; invert Y on; Jump
    rebound by a simulated J press -> player's Jump = <Keyboard>/j, saved;
    Jump -> W swapped Move Forward to J; simulated Esc closed Settings back to
    the pause menu and wrote settings.json. Test settings.json deleted after.
    No console errors.
-   Not done: gamepad rebinding, music (none exists), brightness/gamma, a
    "graphics changed - restart" flow (none needed so far).

Note (2026-10-22): the editor's `Saves` folder was found empty (last changed
2026-10-21 20:07:50) - the developer confirmed they deleted those saves
themselves through the Load list. Not a bug; autosave on leaving Play Mode
re-checked anyway - works.

### v0.1 --- 2026-10-22 (Creatures: sight, packs, spawning by biome and time of day)

-   `CreatureDefinition`: new Perception fields - View Angle (220 deg), Always
    Notice Distance (3 m, "hears"), Eye Height (0.8), Pack Alert Radius
    (Forest Wolf: 15 m).
-   `Creature`: a hostile creature no longer chases the moment something
    enters its trigger - it becomes a *candidate*, checked every 0.2 s by
    `CanSee` (inside the view angle and a raycast from its eyes to the
    target's chest with nothing solid in between; within 3 m always).
    Noticing alerts living creatures of the same Definition within Pack
    Alert Radius (`Alert`). Being hit while not engaged also notices the
    attacker and alerts the pack. Static `Creature.All`, `SpawnSource`,
    `IsEngaged` for the population manager.
-   `BiomeCreatureSpawn`: Night Count (-1 = same as Count), Group Size
    (min/max - packs), Respawn Seconds.
-   `WorldGenerator`: keeps the biome map; spawns in groups (members ~3 m
    apart on the NavMesh), tags each with its spawn entry; new
    `Biomes`, `HasCreatureWorld`, `TryFindCreaturePointNear`,
    `SpawnCreatureGroup`, event `CreaturesSpawned`.
-   New `World/Generation/CreaturePopulation.cs` (on the WorldGenerator object
    in WorldGenTest, Clock + Player assigned): every 5 s per entry - below
    the target (Count by day, Night Count at night) and the entry's respawn
    time passed -> one group 50-120 m from the player in the right biome;
    above it (night ended) -> removes extras that are 80+ m away and not
    fighting. Not saved - every load spawns from the seed as before.
-   Tuning: Forest - wolves 4 by day / 7 at night, packs of 2-3, 120 s;
    deer 3 / 1, groups 1-2, 150 s. Plains - deer 6 / 2, groups 1-3;
    wolves 2 / 4, pairs.
-   Verified in Play Mode: 15 creatures spawned with spawn entries; sight on
    an inactive wolf copy - 7 m facing: sees, back turned: no, 90 deg to the
    side: yes, behind a wall: no, 2.5 m back turned: hears. Two wolves 9 m
    to the side of an attacking one (outside their 8 m trigger) joined the
    chase. After two wolves died a pack of 2 new ones appeared 64-68 m away
    exactly at the 120 s respawn time. The night count switch itself was
    not exercised in Play Mode (the developer was playing at the time) - it
    is a single `GetCount(IsNight)` call. No console errors.
-   Not done: night-only creature types; creature loot (hide/bone/fangs).

### v0.1 --- 2026-10-22 (Creature loot: Hide, Bone, Fang)

-   New resource items `ScriptableObjects/Items/Hide`, `Bone`, `Fang`
    (category Resource; stacks 40/40/50; weight 0.5/0.3/0.1), registered in
    DefaultItemDatabase, icons `Art/Icons/Icon_Hide/Bone/Fang.png`.
-   Pickups `Prefabs/Item/Hide_item`, `Bone_item`, `Fang_item` - placeholder
    models from Unity primitives (no such models in the project): rolled hide
    with two straps and a loose flap; bone shaft with double knuckles; fang
    = procedural curved cone `Art/Models/FangMesh.asset`. Materials in
    `Materials/Items`. Rigidbody uses ContinuousDynamic collision (small and
    thrown on drop).
-   Loot tables (meat kept as it was): Forest Wolf - Hide 1 (100%), Bone 1
    (60%), Fang 2 (50%); Deer - Hide 1 (100%), Bone 1 (75%).
-   Editor menu **NAV/Items/Build Creature Loot (Hide, Bone, Fang)**
    (`Editor/CreatureLootSetup.cs`) builds/rebuilds all of the above.
-   Fix in `Creature.SpawnLoot`: a drop's start point is lifted to 0.3 m
    above the terrain - on slopes the scattered point could be inside the
    hill and a fang fell through the world (seen in the first test).
-   Verified in Play Mode: 15 creatures killed -> Hide 15, Bone 9-11, Fang
    2-4, meat as before; after the fix none ended up under the terrain;
    Hide/Bone/Fang picked up into the inventory ("Pick up Fang", counts
    correct). No console errors. Test world saves from this run deleted.
-   Not done: real models; recipes using these (Stage C).

### v0.1 --- 2026-10-22 (Early visuals: colour grading by time of day and weather)

-   Volume profiles in `Assets/NAV/Settings/PostProcess`:
    -   `NAV_Day` - the base look on the scene's Global Volume: Neutral
        tonemapping, exposure +0.1, contrast +12, saturation -4, white
        balance +8, blue-ish shadows / warm highlights, soft bloom, vignette
        0.22. ACES was tried first and dropped: it crushed the night to black
        and turned saturated reds orange at sunset.
    -   `NAV_GoldenHour` - warmer, a little more saturated, more bloom.
    -   `NAV_Night` - cool moonlit blue: exposure +0.75, saturation -30,
        blue colour filter, lifted blue shadows, darker blue vignette.
    -   `NAV_Overcast` - greyer, flatter, cooler.
-   New `Presentation/Lighting/DayNightGrading.cs` on the Global Volume:
    golden-hour weight peaks at sunrise/sunset (±1.4 h), night fades in
    over 1.2 h after sunset and out before sunrise, overcast follows the
    weather's Overcast (reduced at night). Three child volumes
    (Volume_GoldenHour/Night/Overcast, priorities 1-3) in WorldGenTest;
    MainMenu gets only NAV_Day.
-   URP asset (PC_RPAsset): colour grading mode switched to HDR.
-   ClearWeather fog density 0 -> 0.0028 - a light aerial haze, so distant
    hills fade into the horizon colour instead of looking flat.
-   Terrain layers: OceanLayer (shore/seabed) had the ground9 *normal map*
    as its colour texture - that was the pink sand; now ADG ground2 sand
    (diffuse + normal 0.6, tile 4 m). PlainsLayer tinted down (remap max
    0.8/0.85/0.68) - the grass was neon green.
-   Editor menu **NAV/Setup/Build Post Processing** (`Editor/PostProcessSetup.cs`)
    rebuilds the profiles, URP HDR grading, clear-weather haze and the open
    scene's volumes (save the scene after). Run and saved in WorldGenTest
    and MainMenu.
-   Verified in Play Mode with before/after renders at 12:00, ~19:00 and
    23:30: weights 0/0.42/1 for golden hour/night as expected, no console
    errors. Test world saves deleted.
-   Not done: water material (flat saturated blue, glows at night), forest
    floor is bare dirt (vegetation step), depth of field/other effects.

### v0.1 --- 2026-10-22 (Forest vegetation, grass and flowers, Birch Grove)

-   **Birch Grove** - new `ScriptableObjects/Biomes/BirchGroveBiome` chosen
    inside forests by a separate grove noise (`WorldGenerationSettings`:
    Grove Biome, Grove Noise Scale 110, Grove Threshold 0.62; never at the
    forest's very edge). Own terrain layer `Art/Terrain/GroveLayer` (sunny
    grass), birches + a few spruces + loose branches, decor, more grass and
    flowers, deer (3 by day / 1 at night).
-   **Birch** - placeholder generated by the editor tool (no birch model in
    the project): `Prefabs/World/Vegetation/Birch_A/B/C_WoodNode` - bent white
    trunk with a procedural bark texture (black lenticels, dark base),
    branches with drooping faceted leaf clumps; gatherable with definition
    `ScriptableObjects/World/BirchWoodNode` (copy of the spruce's
    TreeWoodNode, so it fells into the spruce trunk/logs for now).
    Fixed after the developer's report: trunk and crown faces were wound
    inwards (culled from outside - "hollow" birch); now every face points
    outward (checked: 0 inward triangles in all three meshes).
-   **Nature Starter Kit 2** (added by the developer): its Tree Creator
    materials don't render in URP, so `VegetationSetup` rebuilds bush02-06
    and tree01-04 with URP Lit (opaque bark, alpha-clipped double-sided
    leaves) as `NSK_bush0X` (decor) and `NSK_tree0X_WoodNode` (gatherable,
    TreeWoodNode). bush01 skipped - its leaves vanish under alpha clipping.
    Its obsolete `Editor/ImageEffects/ColorCorrectionLookupEditor.cs` broke
    compilation (TextureImporterFormat.AutomaticTruecolor) - two lines
    switched to textureCompression.
-   **Grass and flowers** as terrain details (`WorldGenerator.PaintDetails`,
    detail resolution 512, drawn within 70 m): waving grass from green copies
    of the kit's grass01/02 masks (`Art/Models/Birch/Grass_grass0X.png` -
    URP's grass barely applies the healthy/dry tint, the plain masks came out
    straw-beige), up to 6 tufts per ~2 m cell by each biome's Grass Density
    with patch noise; procedural chamomile and cornflower clumps (one
    palette material - a detail prefab may have only one material; the
    Ultimate Nature flower had three and silently stopped ALL details from
    drawing). Gotchas fixed: Unity's default detail Coverage mode reads the
    counts as 0-255 coverage (nothing drew) - set InstanceCountMode; the
    default waving grass tint is brown - set white. Invalid prototypes are
    now skipped with an error.
-   **Decor** - new `BiomeDecorSpawn` list per biome (prefab, density,
    spacing, scale range, keep colliders): bushes, Ultimate Nature
    mushrooms, stumps and logs (colliders kept - NavMesh goes round them),
    pebbles. Own RNG (seed + 5), not saved. Forest floor layer now the kit's
    ground03 (olive, tinted) instead of bare dirt. Forest resources: spruce
    0.3 + four kit broadleaf trees 0.03 each.
-   `SaveSystem.WorldGenerationVersion` 1 -> 2 (resource ids changed).
-   Editor menu **NAV/World/Build Vegetation and Birch Grove**
    (`Editor/VegetationSetup.cs`) builds/rebuilds all of the above.
-   Verified in Play Mode (main camera renders): grove, forest, plains and
    the birch trunk seen from above; ~1950 resources + ~1100 decor + ~475k
    grass tufts, frame ~7-8 ms in the editor. No console errors. Test world
    saves deleted (kept 8:16 - the developer played in that session).
-   Not done: a real birch model and birch logs; grass density / draw
    distance in the graphics settings; capture-camera renders showed bare
    spruce trunks far away - not seen with the main camera.
-   Addendum (same day) - **Hand Painted Nature Kit Lite** (added by the
    developer; already URP Lit with LOD billboards): Larch_Tree and
    Cedar_Tree_03 wrapped as gatherable `HP_*_WoodNode` (scaled 0.7, trunk
    capsule on the root, TreeWoodNode) in the forest (0.045 / 0.035); Fern
    (forest floor, grove), Boletus_Edulis ceps (forest, more in the birch
    grove), Dandelion_02 and Plantain (plains, grove), Stump (forest, scaled
    0.5-0.7, blocks). Pine_Tree is NOT used - the Lite atlas is empty where
    its needles map (paid-version content), it renders as a bare black pole.
    Verified in Play Mode (larch, cedar, meadow, ceps); frame ~6-8 ms.

### v0.1 --- 2026-10-22 (Console warnings; trees of different sizes)

-   Console: "RuntimeNavMeshBuilder: Source mesh Stump does not allow read
    access" (works in the editor, the stump would be missing from the NavMesh
    in a build) - Read/Write enabled on the Hand Painted kit's `Stump.fbx`,
    and also on `Wood Pack/Meshes/Broken log_1.fbx` (LooseBranch) and
    `PolyOne/.../SM_Rocks_01.fbx` (LooseStone), the other spawned
    collider meshes that weren't readable. Console now clean.
-   `BiomeResourceSpawn` got a Scale range (min, max; default 1, 1);
    `WorldGenerator` gives every placed resource a seeded uniform size (one
    extra RNG draw per node, always taken, so ids don't depend on which
    entries vary), also for the stump left by an already-gathered node.
    `ResourceNode` passes its scale to the stump, the felled trunk and so to
    the logs (InheritScale) - a big tree leaves a big trunk.
-   Ranges (VegetationSetup): spruce 0.6-1.35 (forest) / 0.6-1.3 (grove),
    birches, larch, cedar 0.65-1.3, kit broadleaf trees 0.7-1.3; branches,
    stones, rocks 1.
-   Verified in Play Mode: 1142 trees, scale 0.60..1.35, varied heights in
    the forest render; a spruce at x1.26 felled by script left a x1.26 stump
    and trunk. No console messages. Test world save deleted.

### v0.1 --- 2026-10-22 (Water: own URP shader, SUIMONO textures)

-   SUIMONO 2 (imported by the developer) supports only the built-in render
    pipeline (surface shaders, OnRenderImage effects - its readme says SRP is
    not supported), so in URP it would render pink. Agreed with the
    developer: NAV's own URP water, reusing SUIMONO's textures.
-   New `Assets/NAV/Shaders/NAVWater.shader` ("NAV/Water", hand-written URP
    HLSL): colour by water depth (camera depth texture) - clear shallows show
    the refracted ground (camera opaque texture), deep water teal-navy; two
    world-space scrolling wave normal maps (SUIMONO tex_WaveCalm/WaveRoll,
    re-imported as Normal Map); lit by the main light + ambient probe, so it
    darkens at night instead of glowing (the old Lit plane did); sun/moon
    highlight with shadow, fresnel sky reflection from the ambient probe;
    shore foam band + sparse whitecaps from SUIMONO tex_foamMask (R/G,
    re-imported linear); scene fog.
-   Material `Materials/World/NAVWater.mat`; editor menu **NAV/World/Build
    Water** (`Editor/WaterSetup.cs`) builds it and puts it on the scene's
    WorldGenerator water plane (renamed "Water", no shadow casting). Old
    placeholder material `Materials/New Material.mat` deleted (only the water
    used it). The plane, its MeshCollider and PlaceWater are unchanged.
-   Verified in Play Mode at a shore: noon (clear shallows, foam, waves),
    sunset (sun glitter path), 23:30 (dark, no glow). No console messages.
    Test world save deleted (kept 8:16 and 8:32 - not from my runs).
-   Not done: underwater view/fog, swimming, vertex waves, rivers/waterfalls.

### v0.1 --- 2026-10-22 (Water you can enter: wading, swimming, ripples, splashes)

-   The water plane is no longer solid: MeshCollider removed (the player
    used to run on the surface). New `Gameplay/Environment/WaterBody.cs` on
    it - surface height + XZ extent, `TryGetSurface`/`GetDepth` for anyone.
    `NavMeshModifier` (ignore from build) on the water - the bake uses render
    meshes, the surface would have become walkable.
-   Lake beds: new `WorldGenerator._underwaterNavBlock`
    (NavMeshModifierVolume "Underwater NavMesh Block", Not Walkable) that
    PlaceWater stretches over everything lower than 0.3 m under the surface,
    so creatures don't walk along the bottom. Checked: no NavMesh on a lake
    bed or on the surface.
-   `PlayerMotor`: WaterDepth, IsSwimming. Wading slows up to 40%; feet
    1.1 m under = swimming: no gravity, eased spring to floating height
    (slight bob), 0.55x speed, Jump = push up out of the water (onto a
    bank); a fall into deep water is braked hard (dips ~1 m, not to the
    bottom). `PlayerAnimator` treats swimming as grounded (locomotion clips
    tread water - no swim animation yet).
-   `ThirdPersonCameraController`: the camera never goes below the water
    surface (+0.25 m) - no underwater view yet.
-   `NAV/Water` shader: up to 16 ripple sources (global
    `_NAVWaterRipples`: x, z, start time, strength) - expanding rings that
    bend the normals and add a light crest; light absorbed with depth, so a
    swimmer's body reads as underwater.
-   New `Presentation/Environment/WaterInteraction.cs` ("Water Interaction"
    object): rings from the player while moving (more often the faster)
    and gently while floating; entering water = droplet burst (URP particle,
    HitParticle.mat) + SUIMONO splash sound, big splash when falling in
    faster than 4 m/s; quiet sloshing while moving. Static `Emit(position,
    strength)` for other systems.
-   `WaterSetup` (NAV/World/Build Water) now also does all of the scene
    wiring above. Scene saved; scene PlayerMotor Swim Depth set to 1.1.
-   Verified in Play Mode: drop from 2 m into 4.5 m deep water -> dip to
    feet -2.06 m, floats at -1.12 m (head +0.4 m), IsSwimming; wading
    0.47-0.83 m deep with W held -> speed ~1.4 instead of walk, 5 live
    ripples, rings visible around the player. No console messages. Test
    world saves deleted.
-   Not done: swim animation, stamina drain/drowning, underwater view,
    splashes from creatures/falling logs, items floating.

### v0.1 --- 2026-10-24 (Hit and gathering VFX)

-   Found: `HitParticle.mat` had no texture - every hit effect was plain
    coloured squares differing only by colour.
-   New `Presentation/Combat/ImpactEffects.cs` (on the HitFeedback object):
    pre-built particle systems fed with Emit, no per-hit allocations:
    -   wood - lit, tumbling mesh chips (flattened cubes) + sawdust puff;
    -   stone - lit low-poly shards (`Art/Models/ImpactShard.asset`) + grey
        dust + additive sparks;
    -   flesh - stretched blood droplets that turn into fading ground splats
        where they land (collision sub-emitter) + red mist;
    -   every counted hit - a short additive star flash; a killing blow
        throws 1.6x;
    -   parry - a fan of sparks and a bright flash; block - splinters;
    -   felled tree - needles/leaves that flutter down slowly (drag + noise)
        over the crown and chips at the cut; trunk landing - dust clouds
        rolling out along the trunk.
-   `HitFeedback` uses ImpactEffects when assigned (field `_impacts`), the
    old plain particles stay as the fallback.
-   `HitFeedbackSetup` (NAV/Setup/Add Hit Feedback To Scene) now also
    generates textures `Art/Textures/Impact/ImpactSoft|Flash|Splat.png`,
    materials `Materials/Combat/ImpactChunk` (URP Particles/Simple Lit,
    opaque - darkens at night), `ImpactSoft`, `ImpactSplat`,
    `ImpactAdditive`, the shard mesh, and wires ImpactEffects. Run and saved
    in WorldGenTest.
-   Verified in Play Mode (close-up renders of each effect, leaves and dust
    at 0.5 s and 2 s). No console messages. Test world save deleted.

### v0.1 --- 2026-10-24 (Stage C start: ore, charcoal, smelting, tanning, bone glue)

-   New `Gameplay/Crafting/ProcessingStation.cs` - a station that works on
    its own over time (Valheim kiln/smelter style): E loads everything it
    accepts from the inventory (inputs up to Input Capacity, fuel up to Fuel
    Capacity), it processes one input at a time (burning Fuel Per Item of
    fuel, if any) and drops each result out of its Output Point as a pickup.
    Prompt shows the load and the current job. Inputs/fuel are consumed on
    completion, so nothing is lost when interrupted.
-   New `Gameplay/Inventory/IStoredContents.cs` (Contents + DropContents),
    implemented by StorageContainer and ProcessingStation. SaveManager now
    saves/restores the ContainerSlots of any IStoredContents in the piece
    (children too); PlayerBuilding spills them on demolish. A station's
    loaded ore/fuel survives save/load (progress on the current item
    restarts).
-   Items (`ScriptableObjects/Items`, placeholder primitive pickups, icons,
    DefaultItemDatabase): Copper Ore, Bog Iron Ore, Charcoal, Copper Bar,
    Iron Bar, Leather, Bone Glue.
-   Ore in the world: `Prefabs/World/CopperOre_Rock` (flint-rock model +
    copper/patina vein lumps, CopperDeposit: 5 hits, pickaxe tier 1, 3-4
    ore + 2 rock) on plains and forest ground at least 1.5 m above water;
    `BogIron_Rock` (rust-tinted rock + rusty lumps, BogIronDeposit: 4 hits,
    2-3 ore + 1 rock) on shores 0.1-1.8 m above the water. New
    `BiomeResourceSpawn.HeightAboveWater` filter. WorldGenerationVersion 3.
    VegetationSetup's resource lists now upsert (keep the ore entries).
-   Building pieces (need a workbench nearby), `Prefabs/Build`:
    -   Charcoal Kiln (10 rock, 6 wood): wood -> charcoal, 10 s, holds 20;
    -   Bloomery / домница (20 rock, 4 wood, 2 flint): copper ore -> copper
        bar 20 s, bog iron ore -> iron bar 30 s, 2 charcoal per bar, holds
        10 ore + 20 charcoal; fire + light while smelting;
    -   Tanning Rack (8 wood, 1 flint): hide -> leather, 30 s, holds 5.
-   Campfire cooking: Bone -> Bone Glue (20 s).
-   Editor menu **NAV/Build/Build Ore, Smelting and Tanning (Stage C)**
    (`Editor/MetallurgySetup.cs`) builds all of the above (CreatureLootSetup
    helpers made internal and reused). Run and saved in WorldGenTest.
-   Verified in Play Mode (time x8): 60 copper rocks and 25 bog iron rocks
    (0.14-1.47 m above water); stations placed by script: 6 wood -> 6
    charcoal, 1 hide -> 1 leather, 2 copper ore + 1 bog iron + 6 charcoal ->
    2 copper bars + 1 iron bar; the bloomery's ore+charcoal appear in the
    save data; fire/glow visuals on while working. No console messages.
    Gotcha: brand-new materials can render blank in the first icon render
    (editor async shader compile) - re-run the menu if an icon is empty.
-   Not done: anything that uses bars/leather/glue yet (tools, armour,
    weapon recipes, workbench tiers - the next Stage C items); no
    station UI beyond the prompt; ore rocks have placeholder veins.

### v0.1 --- 2026-10-24 (Stage C: station levels, Forge, copper/iron tools)

-   Station kinds and levels (Valheim style): `RecipeDefinition._station`
    (WorkbenchDefinition; empty = any) + `RequiredWorkbenchTier` now means
    the station *level*. A station's level = its definition's Tier + one per
    distinct `WorkbenchExtension` of its kind within
    `WorkbenchDefinition.ExtensionRadius` (6 m) - new
    `Gameplay/Crafting/WorkbenchExtension.cs` (registered only when placed,
    not on build ghosts). `Workbench` recounts with the shelter check
    (0.5 s) and notifies players in range.
-   `PlayerCrafting.GetStationLevel(station)` / `GetUnshelteredStationLevel`
    / `CanCraft(recipe)`; TryCraft and the crafting panel use them. The
    requirement line reads "Requires Forge level 2" (or "... - it needs a
    roof"). `NearbyWorkbenchTier` kept for the debug HUD.
-   `ResourceNode`: each tool tier above the node's minimum counts as one
    more hit (copper pick on copper ore: 2 per swing).
-   Content (`Editor/SmithingSetup.cs`, menu **NAV/Build/Build Forge and
    Metal Tools (Stage C)** - run MetallurgySetup first):
    -   `ScriptableObjects/Workbenches/Forge` (needs a roof);
    -   pieces Forge (15 rock, 6 wood, 4 copper bar, 4 charcoal; glowing
        coals, light), Anvil (6 copper bar, 4 wood; +1 Forge) and Bellows (4
        leather, 5 wood, 1 bone glue; +1 Forge); Tanning Rack = +1 Workbench
        (MetallurgySetup.MakeExtension);
    -   Copper Axe / Copper Pickaxe (tool tier 2, damage x1.6) at Forge
        level 1, Iron Axe / Iron Pickaxe (tier 3, x2.2) at Forge level 2 -
        placeholder looks: the stone tools' models with per-material
        copper/iron tinted copies; the old recipes are tied to the Workbench;
    -   Bog Iron deposit needs tool tier 2 (copper pickaxe).
    Scene saved (PlayerBuilding and PlayerCrafting know the new pieces and
    recipes).
-   Verified in Play Mode (pieces placed by script): Forge + Anvil + Bellows
    = level 3, Workbench + Tanning Rack = level 2; no roof -> level 0 with
    the "needs a roof" level 3; with a roof copper and iron recipes
    craftable, the stone axe not (that's a Workbench recipe, the player
    wasn't at one); copper axe crafted; without Anvil/Bellows the forge
    drops to 1 and the iron axe is locked; stone pickaxe can't mine bog iron,
    copper can; copper pickaxe on copper ore takes 2 hits a swing. No
    console messages. Test world save deleted.
-   Not done: armour from leather, recipes for the LowPolyWeapons pack +
    removing the temporary racks (next Stage C items); real models.

### v0.1 --- 2026-10-24 (Stage C: pack weapon recipes, racks removed)

-   New `Editor/WeaponRecipesSetup.cs`, menu **NAV/Build/Build Pack Weapon
    Recipes (Stage C)** (run after WeaponPackGenerator - it rewrites
    names/stats - and after the two other Stage C setups). Its Table picks
    20 LowPolyWeapons models by look and gives each a tier, a name, a
    description, real stats and a recipe (`ScriptableObjects/Recipes/Weapons`),
    added to the scene PlayerCrafting (28 known recipes now):
    -   Workbench L1: Wooden Club (4 wood), Wooden Shield (12 wood);
    -   Workbench L2 (tanning rack): Bone Knife (3 bone, 1 leather), Fang
        Spear (4 wood, 2 fang, 1 leather), Great Club (12 wood, 2 leather);
    -   Forge L1, copper: Dagger, Sword, Mace, Spear, Shield, Hand Axe;
    -   Forge L2, iron: Dagger, Sword, Mace, Spear, Banded Shield, Hand Axe;
    -   Forge L3, iron: Greatsword, Battle Axe, Warhammer.
    Metal costs: bars by size (dagger 2 ... warhammer 8) + wooden haft +
    leather grip. Damage = class base (WeaponPackGenerator's numbers) x tier
    (wood 0.7, bone 0.85, copper 1, iron 1.35); shields block more per tier
    (0.70 / 0.85 / 0.92). Hand axes are axe tools: copper tier 2, iron 3.
-   The temporary weapon racks are gone: the scene's WeaponArsenalSpawner
    object was removed (the Dev scripts/prefab/WeaponArsenal asset are
    still in the project, unused). The other ~135 pack weapons stay in the
    item database (old saves load) but can't be obtained until later tiers.
-   Verified in Play Mode: no racks in the world; at a (roofed) Forge L1 the
    Copper Sword is craftable, crafted, equipped - 15 damage; the crafting
    panel lists 28 recipes. No console messages. Test world save deleted.
-   Not done: armour (next Stage C item); the crafting list is one long list
    (no grouping by station yet); placeholder names/looks.

### v0.1 --- 2026-10-24 (E works on press, not hold)

-   The Interact action in `Assets/InputSystem_Actions.inputactions` still
    had the Unity template's "Hold" interaction, so E (and the gamepad's
    north button) only fired after being held. Interaction removed - the
    action now performs on press. PlayerInputHandler already listens to
    `performed`, no code change. Verified in Play Mode with a simulated tap:
    performed once, the frame after the press, before the release.

### v0.1 --- 2026-10-24 (Recipe discovery, crafting at stations, crafting panel look)

-   Recipe discovery, Valheim style (`PlayerCrafting`):
    -   recipes with level 0 (no station needed - the wooden hammer) are
        always listed;
    -   a station recipe appears once the player has reached that station's
        level AND has had at least one of its ingredients (items ever in the
        inventory are "discovered");
    -   a station level is reached by using the station with E, and - once
        that station kind is known - by standing by it while an upgrade
        piece raises its level (anvil next to the forge -> iron recipes);
    -   events RecipesChanged / RecipeUnlocked (logged "new recipe - X").
    `_knownRecipes` is now the whole catalog; GetVisibleRecipes(station)
    decides what the panel shows.
-   New `Gameplay/Crafting/CraftingStationAccess.cs` on the Workbench and
    Forge pieces (prompt "Use Workbench"/"Use Forge"): E records the station
    level and opens the crafting panel at that station - its title is the
    station's name and it lists the hand recipes + that station's unlocked
    recipes. The crafting key opens it anywhere with the hand recipes only.
    Walking out of the station's range closes it; E again toggles it.
-   Saved with the player: `PlayerSaveData.DiscoveredItemIds` and
    `StationLevels` (station = WorkbenchDefinition asset name).
    SaveManager has a new optional `_playerCrafting` reference (wired).
-   Crafting panel look: slim gold scrollbar without arrow buttons instead
    of Unity's grey default, 34 px icons, wider list (200 px) and panel
    (600 px), an empty-list hint.
-   SmithingSetup now also adds CraftingStationAccess to WoodWorkbench and
    wires CraftingUIController._interactor + SaveManager._playerCrafting.
-   Verified in Play Mode: empty pockets + E on the workbench -> only the
    Wood Hammer; picking up wood -> stone tools, club, shield unlocked and the
    open panel refreshed; copper bar before ever using a forge -> nothing;
    E on the forge -> 8 copper recipes, panel titled "Forge"; iron bar at
    forge level 1 -> nothing, an anvil placed while standing there -> 8 iron
    recipes; save data holds the items and BasicWorkbench:1 / Forge:2.
    Screenshot of the panel checked. No console messages. Test saves deleted.
-   Not done: an on-screen "New recipe" message (only a log line now).
-   Follow-up (same day, developer's correction): the two lists never mix.
    The crafting key lists only hand recipes (level 0); E at a station lists
    only that station's recipes (hand recipes like the Wood Hammer are no
    longer repeated there). Verified with real K presses by the workbench
    (hand list only, before and after using it) and E on it (stone tools,
    club, shield - no hammer).

### v0.1 --- 2026-10-24 (Workbench roof check more forgiving)

-   Developer's hut (foundations, wall, door, two roof pieces, all turned 45
    degrees, bench near a roof edge) didn't count as sheltered. Measured in
    their running game: 3 of the 5 upward rays hit the roof (centre and two
    sides), 2 went past the edge - the old rule needed 4. Contributing: the
    roof's visual overhang is 2.4 m deep but its collider 2 m.
-   `Workbench.HasRoof`: the ray straight above the bench must hit a placed
    piece, and 3 of 5 rays are enough (was 4 of 5, centre not special).
-   Verified in Play Mode with an exact copy of the hut: 3/5 rays, sheltered,
    usable level 1; a bench in the open: 0/5, not sheltered. No console
    messages. Test world save deleted (kept the developer's 14:52 world).
-   Not changed: the roof collider still has no overhang (making it 2.4 m
    deep could block placing roof pieces next to each other).

### v0.1 --- 2026-10-24 (Weather: rain always clears up)

-   Developer's report: once rain started it hardly ever went back to clear,
    only to heavy rain or a storm. Cause - the transition weights: from Rain
    half the picks went to heavier rain, Heavy rain cleared only 20% of the
    time, a Thunderstorm had no path to Clear at all, and Clear itself turned
    to rain 55% of the time. Simulated: a rain spell lasted 8 min on average,
    1 in 10 lasted over 17 min (24-min day), the longest 90 min.
-   New weights and durations (WeatherDefinition assets, set directly - no
    setup tool builds them): Clear 300-600 s (Clear 0.5 / Rain 0.5); Rain
    90-180 s (Clear 0.65 / Heavy 0.25 / Storm 0.1); Heavy rain 60-120 s
    (Rain 0.55 / Clear 0.3 / Storm 0.15); Storm 60-120 s (Heavy 0.5 /
    Rain 0.5).
-   `WeatherSystem._maxWetSeconds` (360 s): after that much rain in a row each
    next pick takes the driest transition (storm -> rain -> clear).
-   Verified by running the real `PickNext` 100 000 times in the editor:
    clear 81% of the time, rain spells 3.6 min on average, longest 10.8 min.
    Not seen in Play Mode yet. The rain-in-a-row timer is not saved (resets
    on load).

### v0.1 --- 2026-10-24 (Armour - Stage C)

-   Three armour slots - head, chest, legs - Valheim style: a worn piece stays
    in the inventory (marked like the held item), RMB in the inventory or the
    hotbar key puts it on / takes it off, and it comes off by itself once it
    leaves the inventory (dropped, into the gravestone on death).
-   Armour values add up and reduce every hit after block/parry with
    Valheim's curve (`ArmorMath`): armour below half the hit subtracts its
    value, above that damage = hit^2 / (4 x armour).
-   Nine pieces, recipes by tier: Leather Cap / Tunic / Trousers (Workbench
    level 2 - tanning rack; armour 1/2/1), Copper Helm / Scale Shirt /
    Greaves (Forge level 1; 2/4/2), Iron Shelom / Chainmail / Greaves (Forge
    level 2 - anvil; 3/6/3). A wolf's 12-damage bite: 12 bare, 8 leather,
    4.5 copper, 3 iron.
-   Placeholder looks from primitives and a procedural dome, sized to the
    dummy's mesh, shown on the character by `ArmorView` (worn models are made
    in character space; each bone's bind rotation is recorded in Awake).
    The shelom has a spike, nose guard and mail curtain. Icons rendered.
-   UI: inventory shows "Armour: N" next to the weight; worn pieces are
    highlighted like the held item (inventory and hotbar); the crafting panel
    shows a piece's armour and slot.
-   Save: `PlayerSaveData.WornArmorItemIds` (older saves - nothing worn).
-   New: `Gameplay/Equipment/ArmorSlot.cs` (+ ArmorBone), `ArmorDefinition.cs`,
    `Gameplay/Combat/ArmorMath.cs`, `Presentation/Equipment/ArmorView.cs`,
    `Editor/ArmorSetup.cs` (NAV/Build/Build Armour (Stage C) - items, worn
    prefabs in Prefabs/Armor, ArmorDefinitions in ScriptableObjects/Armor,
    recipes, ArmorView on the character, saves the scene). Changed:
    ItemDefinition (`_armor`, IsArmor), PlayerEquipment (worn slots,
    TotalArmor, IsSlotEquipped, RestoreArmor), PlayerCombat.TakeDamage,
    SaveGameData/SaveManager, InventoryUIController, PlayerHudController,
    CraftingUIController, SmithingSetup.BuildRecipe now internal.
-   Verified in Play Mode: put on all three sets - armour 4/8/12, a 12 hit
    did 8/4.5/3; taking off/putting on the helmet; screenshots from three
    sides with the iron set (fits the body, follows the head); autosave
    holds the worn ids and restoring them puts the set back on; removing the
    chainmail from the inventory took it off (armour 12 -> 6). No console
    messages. Test save and its .bak deleted.
-   Not done: armour has no weight/speed penalty or durability; no set
    bonuses; no cape slot; real models (placeholders); the look-at IK turns
    the head and helmet with the camera, as before.

### v0.1 --- 2026-10-24 (Developer's pickaxe model on the Stone Pickaxe)

-   `F:\Папка с моделями\кирка.fbx` copied to `Art/Models/Tools/Pickaxe.fbx`
    (developer's Blender export, same x100 scale as the hammer): importer
    Scale Factor 0.065 (= 0.65 m long, two-sided head 0.49 m wide), animation,
    cameras and lights off. Handle up, origin at the handle bottom; two URP
    Lit materials (stone head, wooden handle).
-   `Prefabs/Item/Held/StonePickaxe_held` (new): grip 12 cm up the handle,
    model turned 90 degrees so the head lies across +X like the axe and the
    hammer (the swing plane); MeleeHitbox across the head. Stone Pickaxe item
    got it as Held Prefab - before this it showed nothing in the hand.
-   `StonePickaxe_item` (world drop) rebuilt in place: primitives replaced by
    the model lying flat, box collider fitted. Icon rendered from the model:
    `Art/Icons/Rendered/Icon_StonePickaxe.png` (item and its weapon).
-   Verified in Play Mode: equipped, the model sits in the right hand
    (`B-handProp.R`), head in the swing plane. No console messages. Test save
    deleted.
-   Not changed: the Copper/Iron Pickaxes still have no model in hand
    (SmithingSetup copies the stone pickaxe's held model - re-running it now
    would give them tinted copies of this one).
-   Follow-up (same day, developer's request): the Copper and Iron Pickaxes
    now use tinted copies of this model - copper and iron heads, the wooden
    handle kept (`SmithingSetup.CopyTinted` skips the part named "Рукоядь",
    the handle in the developer's Blender models). Untextured materials get a
    plain metal colour instead of the multiplied tint (the dark stone colour
    turned muddy brown when multiplied); textured ones (the LowPoly axes) are
    tinted as before. New menu **NAV > Build > Rebuild Metal Tool Models**
    rebuilds just the copper/iron axes and pickaxes (items, held/world
    models, icons) without touching the forge pieces or the scene; the full
    SmithingSetup calls the same code. Axes came out unchanged. Icons
    checked; the in-hand model is a copy of the stone pickaxe's (checked in
    Play Mode), not looked at separately. No console messages.

### v0.1 --- 2026-10-24 (Building pieces unlock by discovery)

-   Developer's report: after crafting the hammer a furnace was already in
    the build menu; pieces must open like crafting - only after getting
    their resources.
-   Rule (Valheim's own rule for pieces): a piece shows in the build menu
    once **every** material of its cost has been found (PlayerCrafting's
    discovery - the same "items the player has had" set as recipes). "Any
    one material" would not work here: rock is in the hammer, the kiln, the
    bloomery and the forge alike. Optional per-piece `_unlockItems` (extra
    items that must be found too): the Charcoal Kiln and the Bloomery are
    made only of starting materials, so both also wait for Copper Ore.
-   Order seen in Play Mode (new world, items given one by one): nothing ->
    wood: walls, palisade, roof, door, workbench, chest -> rock: foundation,
    campfire -> flint: tanning rack -> copper ore: kiln, bloomery -> copper
    bar + charcoal: forge, anvil -> leather + bone glue: bellows. The build
    menu rebuilds its slots on each change (15 slots with Demolish).
    Bloomery's ore condition was added after that run and checked in the
    editor (wood/rock/flint - hidden; + copper ore - shown).
-   Code: `BuildingPieceDefinition` (`_unlockItems`, IsUnlocked),
    `PlayerCrafting` (IsDiscovered, DiscoveryChanged event),
    `PlayerBuilding` (new `_crafting` ref - wired in WorldGenTest; KnownPieces
    now returns only discovered pieces, keeps the selected piece across
    changes, PiecesChanged event; `_knownPieces` stays the full catalog),
    `BuildMenuUIController` (rebuilds slots on PiecesChanged),
    `MetallurgySetup` (sets the kiln/bloomery unlock item). No save change -
    discovery is already saved. Test save deleted.

### v0.1 --- 2026-10-24 (UI kit from the developer's mockups; HUD restyled)

-   Developer's UI kit (8 sheets generated in ChatGPT from their mockups:
    panels, title plaque/dividers, buttons, slots, input/tooltip/scrollbar,
    bars, food slot/day sign, icons) kept as sources in
    `Assets/NAV/Art/UI/Source~/` (not imported by Unity).
-   `Editor/UiKitSetup.cs` - **NAV > UI > Build UI Kit Sprites**: cuts 45
    sprites into `Art/UI/Kit` (halved, mipmaps, 9-slice borders). Six sheets
    had the transparency checkerboard painted in - removed by a flood fill of
    light colourless pixels from the sheet edges; edges and the golden glow
    (hover button, selected slot) faded to semi-transparent; enclosed areas
    cleared for the food ring and the scales icon; scrollbar split into
    up/down caps, thumb and a track stitched around the thumb; plain buttons
    and slots padded to the size of their glowing versions so states swap in
    place. Also assigns weather HUD icons (new `WeatherDefinition._icon` /
    `_nightIcon`, `GetIcon(night)`): clear - sun / moon at night, rain and
    heavy rain - rain cloud, storm - thunderstorm.
-   HUD (`PlayerHud.uxml/.uss`, `PlayerHudController`) in the mockup's style:
    hotbar with ornament caps and kit slots (selected = glowing slot),
    vertical HP bar with diamond caps, stamina bar with diamond ends, round
    food slots whose gold ring drains as the timer (drawn with Painter2D over
    the ring, red under 25%), birch-bark day sign "Day N · HH:MM" with the
    weather icon (the weather name is no longer written), "[E] ..." prompt on
    a dark plaque (hidden when empty).
-   Verified in Play Mode (1440x810): items in the hotbar, held axe glowing,
    HP 70, stamina part-used, cooked meat eaten - screenshot checked. After
    it the hotbar icons and the food slot were made bigger (not re-checked
    in Play Mode). Test save deleted.
-   Not done yet: the font (still Unity's default - a font with Cyrillic needs
    choosing/downloading), the panels (inventory, chest, tooltip, crafting,
    build menu, main menu, create/load world, settings, pause, death) - next.

### v0.1 --- 2026-10-24 (Kurale font; inventory, chest and crafting in the UI kit style)

-   Font: **Kurale** (Google Fonts, SIL OFL - downloaded with the developer's
    OK; licence in `Art/Fonts/Kurale-OFL.txt`), dynamic SDF font asset
    `Art/Fonts/Kurale SDF.asset`, set for every panel in
    `UI Toolkit/UnityThemes/UnityDefaultRuntimeTheme.tss` (`:root`). Has
    Cyrillic (checked).
-   `Scripts/UI/NAVTheme.uss` - shared window theme from the kit: wood window
    (`nav-window`), title plaque on the top edge (`nav-title`), parchment area
    (`nav-parchment`), divider, buttons with hover/pressed/disabled/danger
    sprites (`nav-button`), item slots - empty with the ornament, filled,
    selected/held glowing (`nav-slot`), parchment item tooltip, small weight
    bar, kit scrollbar for any ScrollView in a window.
-   Inventory: kit window, 6-column grid, footer with the scales icon,
    "70 / 400 kg" (+ "Armour N" when worn) and a weight bar (red when
    overloaded). New `ItemTooltip` (parchment card on hover: icon, name,
    description, weight, armour or damage, "Right-click to eat/equip"),
    used by the inventory and the container panel.
-   Chest / gravestone panel: same window and slots, "Take All" button
    (was "Move All"), tooltip "Drag to your inventory".
-   Crafting: kit window titled with the station name, recipe list on the
    wood (selected row gold-framed), details on parchment (icon in a slot,
    name, description, divider, stats, "Requires" ingredient slots with
    have/need, Craft button).
-   Verified in Play Mode (screenshots): inventory with items and the held
    axe glowing, tooltip beside the hovered slot, a chest panel with items and
    Take All, hand crafting panel with the Wood Hammer. No console messages.
    Note: with the editor in the background Play Mode doesn't tick
    (runInBackground is off) - turned on only for the test run. Test save
    deleted.
-   Still old style: build menu, main menu, create/load world, settings,
    pause, death, loading screen.

### v0.1 --- 2026-10-24 (All remaining windows in the UI kit style)

-   Build menu: kit window titled "Build", kit slots (selected glowing,
    Demolish reddened, unaffordable dimmed), piece info on a parchment strip.
-   Main menu (MainMenu scene): logo "NAV" set in Kurale (red, gold outline)
    with the subtitle and a divider on the left, four tall kit buttons,
    version (Application.version) bottom-right; plain dark background until
    the menu art exists. Create World on parchment with kit input fields
    (`nav-input`) and Randomize / Create World / Back. Load Game: rows like the
    mockup - name, "Seed: N", date on the right, a gold badge for "older
    world version" / "saved by a newer version", an X icon to delete; "No
    saves yet" with the pine icon. Confirm dialog on parchment with Cancel
    and a red Delete/Confirm. (`MainMenuUIController.BuildSaveList` builds
    the new row layout; the empty-list element is a VisualElement now.)
-   Settings: kit window, tab buttons (open tab glows), slider = small bar
    + kit thumb, toggle = kit square (glowing when on), dropdown and key
    buttons on the input strip, Reset / Back buttons. Dropdown popups styled
    globally in the panel theme (they open on the panel root): dark wood,
    gold border, gold hover, Kurale.
-   Pause: kit window "Paused" with three buttons. Death: dark red veil, "You
    Died" in the logo style, "Your belongings wait at your gravestone.",
    Respawn button. Loading: logo, "Loading...", the kit's diamond bar with a
    gold fill and the sweeping shimmer (fill/shimmer now inside a groove).
-   Verified in Play Mode with screenshots: build menu (real controller),
    pause, settings - Audio/Controls/Graphics tabs and a dropdown popup,
    death screen; main menu, create world, load game with rows and the
    delete dialog, and the loading screen as temporary UIDocuments (they live
    in the MainMenu scene). Fixed after looking: taller buttons, save-row
    labels overflowing, default blue dropdown highlight. The last small
    nudge (delete X clear of the strip ornament) not re-checked. No console
    messages. Test saves deleted.
-   Waiting on the developer: the logo image file (the one sent in chat
    isn't on disk) and the main menu background art.
-   Follow-up (same day): the developer's logo image (OneDrive
    `f2c17130-...png`, real alpha, 1774x887) copied to
    `Art/UI/Source~/Kit_Logo.png`, cropped to its content and halved to
    `Art/UI/Kit/Logo.png` (789x349, mipmaps) - added to the UiKitSetup table
    as "Logo". Main menu: the logo image (420x186) replaces the text "NAV",
    the subtitle and the divider (the subtitle is part of the image). Loading
    screen: the logo (360x159) replaces the text. Checked by rendering both
    panels to an off-screen texture (the developer was in Play Mode - nothing
    shown in their game). UiKitSetup's new table entry compiles on the next
    script refresh (not recompiled during the developer's Play Mode).

### v0.1 --- 2026-10-24 (Progression tiers drafted)

-   `ProjectTitle/PROGRESSION_TIERS_v0.1.md` (new, draft for the developer):
    six tiers - 1 wood/stone (built), 2 copper (built; bronze optional),
    3 iron (built; moves to a new Swamp biome), 4 silver (Mountains, cold,
    cloak slot, bonus vs. "unclean" creatures), 5 bulat (Wild Field /
    steppe, rare component, Kladenets sword), 6 sky iron (meteor sites /
    Nav). For each: resources, biome, station levels and new upgrade pieces
    (workbench 3-6, forge 4-6), tools, weapons, armour totals (4/8/12/~18/
    ~26/~36), buildings, food; boss *slots* only ("Boss N" and what kind of
    reward opens the next tier - no names or mechanics, Boss Rule). Also how
    it maps onto what exists, an implementation order and six open
    decisions (bronze, new biomes, 6 or 7 tiers, tier-6 name, cloak slot,
    copper behind Boss 1).
-   `ITEMS_AND_CRAFTING_v0.1.md` points to it (its tier table is superseded;
    kept as a source of ideas). Roadmap Stage C "Plan all ~6 tiers" -
    drafted, waiting on the decisions.
-   Follow-up (same day, developer): **9 tiers instead of 6, each with its
    own biome.** `PROGRESSION_TIERS_v0.1.md` rewritten (v0.2): 1 meadows &
    birch groves (built), 2 dense forest - copper (built), 3 sea islands -
    tin/bronze (+ boat), 4 swamp - iron (built; moves here), 5 mountains -
    silver (cold, cloak slot, bonus vs. unclean), 6 black forest - black
    steel, 7 wild steppe - bulat (Kladenets), 8 gem caverns - gems/malachite
    (inlays, amulet slot), 9 Nav - sky iron (endgame). Armour scale
    4/8/11/15/20/26/33/41/50; workbench levels 1-5, forge 1-8 with the
    upgrade pieces named; ocean stays a connecting biome; one boss slot per
    tier change + finals (fits GDD's 7-10). Changes to built content are
    listed (iron to tier 4 = forge levels shift by one for bronze; iron
    armour 12 -> 15; copper and bog iron move to their biomes). Confirmed
    list and roadmap updated (new item: one biome per tier).
-   Follow-up (same day, developer): extra building woods in the plan.
    **Oak** (tier 2, old oaks only in the dense forest, copper axe) -> oak
    beams for *extended* building: beams, posts, upper floors, stairs, big
    gates, porch, carved window frames and ridges (the mockup izba), later
    the boat. **Bog (black) oak** (tier 6, only in the black forest, steel
    axe) -> top-tier building: terem, towers, watchtowers, carved columns
    and arches, tent roofs; its offcuts give the charcoal for black steel.
    Wood ladder: plain wood (base) -> oak -> bog oak. Workbench 3 (joiner's
    bench) and 5 (carving table) tied to them. Open question 7 added (names,
    beams made at the bench or felled as beams, more woods elsewhere).
-   **Approved** by the developer the same day: `PROGRESSION_TIERS_v0.1.md`
    is v1.0 - the open questions were replaced by the decisions (proposals
    taken as made; horse in the steppe, beams at the bench vs. felled, and
    more woods are decided when implemented). Confirmed list updated;
    roadmap: tier planning ticked, new items "Bronze tier (3)" and "Oak
    (tier 2)".

### v0.1 --- 2026-10-24 (Bronze tier: tin, bronze, casting mould, iron shifted to tier 4)

-   Per the approved `PROGRESSION_TIERS_v0.1.md` (tier 3 = bronze, iron = tier 4).
-   **Tin:** Tin Ore, Tin Bar, Bronze Bar items (MetallurgySetup). TinOre_Rock
    (TinDeposit, 5 hits, needs a **copper pickaxe** - tool tier 2) on the shores
    of plains, forests and ocean flats, 0.6-4 m above the water - temporary
    until the sea-islands biome exists (8 deposits in a test world). The
    bloomery smelts tin ore -> tin bar. `SaveSystem.WorldGenerationVersion`
    3 -> 4 (older worlds show "older world version").
-   **Forge levels** (SmithingSetup): new upgrade piece **Casting Mould**
    (rock 8, copper bar 2, wood 2; stone table with moulds and a crucible).
    Level = 1 + distinct upgrades nearby, so the order comes from the costs:
    mould (copper) -> anvil (now **bronze bar 5** + wood, was copper) -> bellows
    (now + **iron bar 2**). **Bronze Bar = 2 copper bar + 1 tin bar at Forge
    level 2.**
-   **Tools** (tool tier = progression tier): copper 2, **bronze 3 (new: Bronze
    Axe / Pickaxe, Forge level 2)**, iron 3 -> **4** (Forge level 2 -> 3). Bog
    iron now needs a **bronze pickaxe** (min tool tier 2 -> 3).
-   **Weapons** (WeaponRecipesSetup): tier Bronze (damage x1.15, block +0.04,
    Forge level 2) - Bronze Dagger (dagger2), Sword (sword1H6), Mace
    (hammer1H9), Spear (spear4), Shield (shield14), Hand Axe (axe1H3, tool
    tier 3); pack models with golden fittings (the pack has no bronze-coloured
    blades). Iron weapons Forge level 2 -> 3, iron two-handers 3 -> 4; iron hand
    axe tool tier 3 -> 4.
-   **Armour** (ArmorSetup): Bronze Helm (cheek + nose guards) / Cuirass /
    Greaves 3/5/3 = 11, Forge level 2; iron raised 3/6/3 -> **4/7/4 = 15**,
    Forge level 2 -> 3.
-   All four setups re-run in order; scene saved.
-   Verified in Play Mode: stone pickaxe - no tin, no bog iron; copper - tin
    only; bronze and iron - both. Forge + casting mould = level 2, + anvil =
    level 3; the bronze bar recipe can't be made at level 1, can at 2 (4
    copper + 2 tin -> crafted 1 bronze, used 2 + 1). Bronze set worn (armour
    11) with the bronze sword - screenshots. Recipes show to the player by the
    usual discovery (after using the forge at level 2). No console messages.
    Test save deleted.
-   Not done: tin's own biome (sea islands) and the boat; bronze pickaxe as the
    reward-gate is not tied to any boss yet.

### v0.1 --- 2026-10-24 (Oak - tier 2: old oaks, joiner's bench, oak building set, opening gate)

-   Per the approved tier plan (tier 2 = dense forest + oak, "extended
    building"). The dense-forest biome doesn't exist yet - old oaks grow in the
    ordinary forest for now (7 in a test world).
-   `Editor/OakSetup.cs` - **NAV > Build > Build Oak and Joinery (Stage C)**:
    -   **Old Oak** (`OldOak_WoodNode`): Nature Starter Kit tree03 (broad
        trunk, round crown) with darker bark/leaves, spawned at scale 1.6-1.95
        (14-17 m). Needs a **copper axe** (tool tier 2). Own felling chain like
        the spruce's: Old Oak (6 hits) -> OakFallen trunk (4) -> 2 OakLogs (3
        each) -> **Oak Wood** 3 per log (felled straight as wood - no separate
        beam step). Stump/trunk/logs use darker copies of the pack materials.
    -   **Joiner's Bench** (oak wood 6, wood 6, copper bar 1): workbench
        upgrade - with the tanning rack the workbench is **level 3**.
    -   **Oak set**, all needing the workbench at level 3 nearby: Oak Log Wall,
        Oak Window Wall (carved frame - наличник), Oak Post, Oak Beam, Oak
        Floor (upper storeys: rests on wall tops by its corners, takes walls on
        top), Oak Stairs (2 m up over 2 m), **Oak Gate** (4 m double gate that
        opens), Carved Ridge (конёк with a horse head). Placeholder primitives.
-   New `BuildingPieceDefinition._requiredStation / _requiredStationLevel`:
    `PlayerBuilding.IsInBuildArea` / `Workbench.AnyBuildAreaContains(pos, kind,
    level)` (station Tier, no roof needed); placement hint and build-menu info
    "Needs a Workbench (level 3) nearby".
-   New `Gameplay/Building/BuildingDoor.cs` (IInteractable): E opens/closes,
    leaves swing on hinge pivots with their colliders; not saved (loads
    closed). The old Wood Door is still a solid slab - not changed.
-   Pieces with child colliders get a tiny root trigger (BuildingPiece requires
    a root collider; a full box would close the gate).
-   Shared helpers made internal: TreeFellingSetup (felling chain parts),
    MetallurgySetup.UpsertResource. `WorldGenerationVersion` 4 -> 5.
-   Verified in Play Mode: stone axe - no; copper axe fells the oak (stump
    left, trunk falls), the trunk splits into 2 logs, the logs drop 2 x 3 Oak
    Wood. Workbench + tanning rack = level 2 - oak pieces not allowed; + joiner's
    bench = level 3 - allowed; far away - not. Gate: "Open Oak Gate" -> leaves
    at 95 / -95 degrees, prompt "Close Oak Gate". All pieces placed in the
    world and looked at (screenshot). No console messages. Test saves deleted.
-   Not done: snapping of the new pieces was not tried with the real build
    mode (only placed by code); the dense-forest biome; the Wood Door opening.

### v0.1 --- 2026-10-24 (Wood Door opens)

-   Developer's request. The Wood Door was one scaled cube - a solid slab.
    `Editor/WoodDoorSetup.cs` - **NAV > Build > Make Wood Door Open** - rebuilds
    `Prefabs/Build/WoodDoor.prefab` in place (same GUID - doors in saves load
    as the new one): unscaled root at the same pivot (wall centre) with the
    same snap points in metres, a frame (two jambs + lintel) filling the
    2 x 2 m wall slot, a 1.2 x 1.8 m plank leaf with iron straps and a handle on
    a hinge, `BuildingDoor` (E opens/closes, swings 100 degrees, not saved).
    Workbench wood colour instead of the old default grey. Build-menu icon
    re-rendered. Safe to re-run.
-   Verified in Play Mode: placed (configured as a real piece) - "Open Wood
    Door"; a ray through the opening hits the leaf while closed, passes once
    open; "Close Wood Door"; screenshot. No console messages. Test save
    deleted.

### v0.1 --- 2026-10-24 (Starting buildings restyled - Old Rus)

-   Developer's request: the starting pieces were grey test cubes - make them
    look Russian. `Editor/RusBuildingStyleSetup.cs` - **NAV > Build > Restyle
    Starting Buildings (Old Rus)** - rebuilds the prefabs in place (same GUIDs,
    so pieces in saves load with the new look):
    -   **Wall** - a сруб: five round pine logs (slightly oval) with dark moss
        caulking, the ends 0.18 m past the sides (рубка «в обло») so two walls
        meeting at a corner cross like an izba.
    -   **Foundation** - a plank floor on a log sill (окладной венец), stones
        under the corners.
    -   **Roof** - тёс: boards running down the old 45-degree slope in two
        overlapping layers, a purlin, a carved valance (подзор) with diamond
        teeth at the eave.
    -   **Palisade** - a sharpened log (procedural cone tip, `Art/Models/LogTip`).
    -   **Door** (`WoodDoorSetup`, now called from here; its own menu item
        removed) - сруб logs beside and above the opening, a carved frame
        (наличник) with a peak and a rosette on the front, a plank leaf with
        forged strap hinges and a ring; still opens (BuildingDoor).
-   Gameplay unchanged: the roots were scaled cubes - now unscaled, with the
    same box collider and snap points at the same places in metres (checked:
    foundation 2 x 0.2 x 2, wall 2 x 2 x 0.2, roof 2 x 0.2 x 2, palisade 0.15 x 2
    x 0.15, door frame + leaf colliders 2 x 2 x 0.2; snap positions as before).
    New parts are visual only. Materials in `Materials/Building/` (pine log,
    log end, moss, plank, roof boards, carving). Build-menu icons re-rendered.
-   Verified in Play Mode: a 4 x 4 m hut put together from the pieces (4
    foundations, walls, the door, 4 roof slopes) and a palisade row -
    screenshots. No console messages. Test save deleted.

### v0.1 --- 2026-10-24 (Gable, real roof slope, door fixes)

-   Developer's request: no gable piece to close the triangle under the roof,
    and the roof should be longer so it lies on the wall logs. Plus two door
    bugs from playtesting: E often did nothing on a door, and the player got
    stuck in the opened doorway.
-   **Roof slope rebuilt** (`RusBuildingStyleSetup.BuildRoof`): one slope now
    spans a foundation (2 m run) and rises 2 m (45 deg) - two slopes over a 4 m
    house meet in a ridge 2 m above the wall tops - and runs 0.5 m down past the
    wall so the eave lies on the top log and hangs over it. Root on the eave
    wall's top centre line; snap points EaveL/EaveR (a wall's top corners) and
    RidgeL/RidgeR (turned 180 - the opposite slope snaps on facing the other
    way). Collider: a board along the slope (child "Solid"; root has a tiny
    trigger). **Roofs placed before this sit wrong and must be rebuilt.**
-   **New piece: Wood Gable (фронтон)** - `WoodGable.prefab`,
    `WoodGablePiece` (3 Wood, needs a workbench), in the piece database and the
    player's Known Pieces (scene saved). A right triangle of logs 2 m along the
    wall, 2 m high at -X down to nothing at +X, every log cut at 45 deg flush with
    the roof (procedural mesh `Art/Models/GableLogs`, convex prism collider
    `GableSolid`). Snaps on a wall top (BaseL/BaseR) like a wall on a wall; Top
    point for stacking. Two gables per house end.
-   **Directional pieces** (`BuildingPieceDefinition._directional`, set on roof,
    gable, door): on snapping, the piece's front (+Z - the eave, the наличник)
    turns towards the player instead of always taking the snap point's rotation;
    R (two presses) turns it the other way. After that turn, the ghost point
    now nearest the target is aligned (else the piece slid a whole span past it).
-   **Snap tie-break** (`PlayerBuilding.TryApplySnap`): where two walls meet,
    their top points coincide; a target point turned across the held ghost now
    costs a little extra (`SnapTurnPenalty`), so the roof follows the wall that
    runs the way the player faces.
-   **Door: E did nothing** - the interaction ray starts at the camera behind
    the player; walking up to a door put the player's own capsule first on the
    ray, which counted as "a solid surface, nothing to use".
    `PlayerInteractor` now skips the player's own colliders.
-   **Door: stuck in the doorway** - the opening was 1.8 m, the player's capsule
    1.8 m + skin. Opening now 1.9 m (`WoodDoorSetup.LeafHeight`), a thin lintel
    beam above; the наличник top is kept low (its old peak poked through an
    eave above the door) with three small rosettes.
-   Roof boards: the upper layer now overlaps the lower one - no light between
    them from inside.
-   Verified in Play Mode: the real `TryApplySnap` on a 4 x 4 m hut - 4 slopes
    and 4 gables all snap to the right places and directions; door found by the
    aim ray through the player's body ("Open Wood Door"); the player walks in
    and out through the open door; screenshots. No console errors. Test saves
    deleted.
-   Not done: window/stairs are not directional yet; stacked gables/slopes for
    an 8 m house untested; snapping of the oak pieces still untested.
-   **Fix (same day): the player still couldn't get through a roofed door.**
    The roof slope's collider ran the full slope including the 0.5 m overhang;
    in front of the wall the eave drops below head height (2.0 m above the
    floor at the wall line, ~1.7 m 0.3 m out), so the player's head hit an
    invisible board over every door under an eave. The collider now ends at the
    wall line (ridge to wall, 2.83 m); the overhang is visual only. Applied to
    the `WoodRoof` prefab and to the placed roofs in the running game; checked
    by walking the CharacterController in, out and in again through the door
    of a roofed hut. The same change is now in
    `RusBuildingStyleSetup.BuildRoof` (made after Play Mode was exited); the
    restyle menu re-run builds the short collider (2 x 0.1 x 2.83, low edge on
    the wall line). No console messages.

### v0.1 --- 2026-10-24 (Dense Forest biome - tier 2)

-   Developer approved the plan, plus: forest and birch-grove trees x2-3, and
    in the dense forest trees 10-15 times the player's height that shut out
    the sun.
-   **World generation:** `WorldGenerationSettings._denseForestBiome` +
    `_denseForestMoistureThreshold` (0.68). `WorldGenerator.GetBiome`: land with
    moisture at or above it is the dense forest - the wettest heart of each
    forest, always ringed by ordinary forest. Painted, spawned and populated
    like the others (`Biomes` enumerates it). On a test seed: ocean 19%,
    plains 56%, forest 13%, birch groves 2%, **dense forest 10%**.
    `SaveSystem.WorldGenerationVersion` 5 -> 6 (old worlds load with a warning;
    gathered resources reset, terrain under buildings may differ).
-   **`Editor/DenseForestSetup.cs`** - NAV > World > Build Dense Forest (Stage C):
    -   **Ancient trees** - `AncientSpruce/Larch/Cedar_WoodNode`: copies of the
        pack spruce, larch and cedar with darkened materials
        (`Materials/Vegetation/Ancient/`), spawned at 1.45-2.4x - 18-27 m tall
        (nearest one measured 21 m), crowns 14-20 m. Node `AncientTreeNode`
        (copy of the ordinary tree's: same trunk/stump/log chain and drops) -
        8 hits, copper axe at least; trunk and logs scale with the tree.
    -   **DenseForestBiome** - dark mossy ground (`DenseForestLayer`, the forest
        floor remapped darker/greener), height variation 0.8; ancient spruce
        every ~7 m (density 0.8 / spacing 7) plus larches and cedars, young
        spruce under them, old oaks, copper ore, big boulders, bog iron by the
        water, branches/stones; the forest's decor with more ferns, logs and
        stumps, little grass, no flowers; wolves 5 (night 9), deer 1 (night 0).
    -   **Copper ore and old oaks now only here** - removed from the plains and
        the forest; `MetallurgySetup` and `OakSetup` no longer put them there.
    -   **Forest trees x2.5** (spruce 0.27 -> 0.65, larch/cedar/broadleaf
        likewise), **birch-grove trees x2.5** (birches 0.16 -> 0.4). Absolute
        values - re-running doesn't multiply again.
-   Verified in Play Mode on a fresh world: 4867 resources (was ~3300), 1395
    ancient trees, 37 oaks and 52 copper veins in the dense forest; inside it
    the crowns close overhead and the ground is in deep shade (screenshots:
    eye level, straight up, aerial). Editor frame time 14.5 ms (69 fps) inside
    the dense forest vs 13.5 ms before densifying. No console errors. Test
    saves deleted.
-   Not done: gloom as fog/ambient light under the crowns (needs per-biome
    atmosphere), dense-forest creatures of its own, its boss slot; an ancient
    tree drops the same wood per log as an ordinary one (bigger logs, not more
    of them).

### v0.1 --- 2026-10-24 (Plains: sparse small trees and bushes)

-   Developer: the plains were too bare - add sparse bushes and small trees.
    `VegetationSetup` (NAV > World > Build Vegetation and Birch Grove) now gives
    the Plains:
    -   **small trees** (resources, choppable like any tree): the three birches
        at 0.4-0.6x (4-6.5 m) and the round-crowned NSK tree01/02 at 0.3-0.55x
        (~3.5-6 m), density 0.06-0.08 on an 18-20 m grid - ~570 lone trees on
        the plains of a 1 km world. (NSK tree03/04 were tried first and dropped:
        small, they read as bare sticks.)
    -   **bushes**: all five NSK bushes, density 0.1 every 10 m, 0.8-1.4x (was
        two kinds at 0.03 every 18 m).
-   `VegetationSetup` also now writes the x2.5 forest and birch-grove tree
    densities (it still had the old ones - re-running it would have undone
    them). Run it before `DenseForestSetup`. WorldGenerationVersion stays 6
    (no world was saved on the earlier v6).
-   Verified in Play Mode: 566 small trees on the plains, 5001 resources in
    total; eye-level and aerial screenshots. Known: from far above, the NSK
    crowns lose their leaves (alpha-clipped leaves at distance) - from the
    ground it isn't noticeable. Test saves deleted.

### v0.1 --- 2026-10-24 (Balance: bushes by hand, 4-8 wood per tree)

-   Developer: plains bushes breakable bare-handed for 1-2 wood; ordinary trees
    4-8 wood.
-   **Bushes** - `VegetationSetup` builds `NSK_bush02..06_WoodNode` (the five
    NSK bushes as resource nodes: stem capsule r 0.25, `ResourceNode`) with the
    new `ScriptableObjects/World/BushNode` definition: no tool, 2 hits, shrinks
    when hit, drops 1 wood + 1 more at 50%. On the plains they replace the
    walk-through decor bushes (density 0.06 every 12 m each - ~1070 per world);
    the forest/grove keep their decor bushes. Bushes now block movement like a
    thin stump.
-   **Trees** - `SpruceLogNode` (the log every ordinary tree - spruce, larch,
    cedar, broadleaf, birch, and the ancient trees - splits into, 2 per tree):
    2 wood + 1 at 50% + 1 at 50% (+ resin at 25%) = 2-4 per log, **4-8 per
    tree** (was a flat 6; average unchanged). `TreeFellingSetup.SetLogWood`,
    called from its Build. Oak keeps its own (3 Oak Wood per log).
-   Verified in Play Mode: 10 bushes hit twice with bare hands -> 2 2 2 1 1 2 2
    2 2 1 wood; 20 trees' worth of logs hit with a stone axe -> 5-8 wood each
    (avg 5.9). Test save deleted.

### v0.1 --- 2026-10-25 (Performance: dynamic fog, chunk streaming, far-plane impostors; world 2.56 km)

-   Developer: object counts keep growing, performance drops - combine dynamic
    fog, chunk streaming and a simplified far plane (LOD/impostors); then make
    the world 4-6x bigger. Plan approved, world 2.5 x 2.5 km (x6).
-   **Measured before** (1 x 1 km, spawn view): 9.2 M triangles a frame, 39,400
    GameObjects (27,700 renderers, 6,700 colliders, 5,600 resource nodes), the
    whole world generated at once in 2.4 s, frame 6.8 ms in the Editor. Cause #1:
    `RenderDistanceController` wasn't in the scene - far clip 1000 m, no culling
    of trees/rocks. Two systems also fought over the fog (render distance set
    linear fog, WeatherEffects exp2).
-   **Stage 1 - dynamic fog.** `Presentation/Lighting/AtmosphereFog` (on the
    WorldClock object) is the one owner of RenderSettings fog: exp2, density
    sqrt of the sum of squares of (a) the view-distance edge - fully fogged at
    the new **View Distance** setting (Graphics; presets 350/500/700/900 m, slider
    250-1200; camera far clip = it), (b) weather fog, (c) the biome around the
    camera (`BiomeDefinition._fogDensity/_fogColor`; dense forest 0.018, greener and
    darker - eased in over 4 s), (d) morning haze after sunrise. Colour = the
    real sky at the horizon where the camera looks (an 8 px skybox-only render
    every 0.25 s, AsyncGPUReadback) over DayNightLighting's ambient colour
    (`DayNightLighting.FogColor` - it no longer writes RenderSettings), times the
    biome tint. WeatherEffects no longer touches fog. Dead
    `RenderDistanceController/Settings` (+ asset) deleted.
-   **Stage 2 - chunk streaming** (`WorldGenerator.Chunks.cs`, `WorldHash`,
    `LocalNavMesh`): trees/rocks/ore/bushes/decor exist only in 64 m chunks
    around the player (radius = the Object Draw Distance setting, 120-400 m),
    loaded nearest-first within 3 ms a frame (a chunk fills over several frames,
    12 nodes a step), unloaded one a frame (Destroy's real cost is deferred to the
    end of the frame, invisible to a time budget - unloading a row at once made
    ~100 ms spikes). Content per chunk from `WorldHash(seed, kind, cell)` -
    order-independent; node id = chunk index * 4096 + order; gathered ids are
    remembered when a chunk unloads, saved as before (`DepletedResourceIds`),
    and on reload only the stump comes back. Felled trunks/logs are children of
    their chunk. Starter items stay (ids from `int.MaxValue - 100000`). Teleports
    (load, respawn) prime everything at once (`PrimeAround`). NavMesh: built only
    around the player (400 m square, voxel 0.25 m, 48 m tiles, rebuilt in the
    background after 60 m - the scene NavMeshSurface only gives agent type and
    layers). Creatures live around the player: `CreaturePopulation._leashDistance`
    115 m removes far ones and frees their slot at once, so the population refills
    near the player within one check (5 s).
-   **Stage 3 - far-plane impostors** (`WorldGenerator.Impostors.cs`,
    `ImpostorSet`, `Shaders/NAVImpostor.shader`, `Editor/ImpostorBaker` - NAV >
    World > Bake Tree Impostors): every tree any biome spawns (14 kinds) is baked
    from 8 sides into an atlas (Art/Impostors, alpha coverage kept in mips so leafy
    trees don't turn to sticks); in chunks within the view distance that aren't
    loaded, trees are drawn as camera-facing quads picking the nearest baked view,
    GPU-instanced (Graphics.RenderMeshInstanced), lit by the current sun/sky,
    fogged, no shadows, no GameObjects. Same `PlaceNodes` as the real trees, gathered
    trees skipped. The camera now draws the WorldResource layer as far as any loaded
    chunk reaches (`WorldGenerator.ResourceDrawDistance`).
-   **Stage 4 - world 2560 x 2560 m** (40 x 40 chunks, x6.5 area; settings
    asset: heightmap 1025), terrain centred on the origin, alphamap and grass map
    sized ~2.5 m a cell (1024) with grass/flowers scaled to keep the same density
    per m^2; noise scales unchanged (same-size lakes/biomes, more of them).
    `WorldGenerationVersion` 8 (6: dense forest; 7: per-chunk ids; 8: big world) -
    older saves load with resources reset and a different landscape under their
    buildings.
-   **Measured after** (2.56 km world, View Distance 1200 = the developer's
    setting): generation 1.28 s (vs 2.4 s for 1 km); ~21,000 GameObjects; 148
    chunks loaded, ~19,000 impostor trees in 1,230 far chunks; 1.5-3.3 M triangles
    looking at forest; Editor frame avg 13 ms, p95 17 ms while moving at 30 m/s
    (streaming 0.3 ms avg / 5 ms max a frame, far plane <= 2 ms). Remaining rare
    36-90 ms spikes are outside this code (NavMesh rebuild integration, deferred
    destroys, GC, Editor) - to be checked in a build. Screenshots: fog horizon,
    dense-forest gloom, impostor forests to the horizon. Test saves deleted.
-   Known / later: NavMesh rebuild hitch (~70 ms in the Editor every 60 m);
    Terrain is still one tile (2.56 km is fine; split if it grows); decor beyond
    the loaded chunks isn't drawn; impostor brightness tuned by eye.

### v0.1 --- 2026-10-25 (Ambience by biome, footsteps by surface)

-   Developer imported two sound packs - "Nature - Essentials" (18 loops) and
    "The Sound Guild Footsteps Volume 02" (104 steps) - and asked for biome- and
    surroundings-matched ambience and footsteps. `Editor/AudioSetup.cs` - NAV >
    Audio > Set Up Ambience and Footsteps - wires them (safe to re-run).
-   **Ambience** - `Presentation/Audio/AmbienceController` (scene object
    "Ambience"). `BiomeDefinition` got Ambience fields (day loop, night loop,
    volume, wind loop, wind volume): plains - cicadas + calm wind; forest - birds
    + wind in the trees; birch grove - birds + calm wind; dense forest - fewer
    birds, stronger forest wind; water - the sea day and night. The controller
    samples the biomes at the listener (x2) and 8 points 30 m around it, so
    borders blend and the sea is heard from the shore; day/night cross-fade over
    45 min around sunrise/sunset (night = the night loop: crickets); rain hushes
    the birds/cicadas, cloud cover strengthens the wind; rain loops (calm ->
    strong by the weather's rain rate) replace the procedural rain; rain and wind
    drop to 45% under a roof (a building piece over the player). One looping 2D
    source per clip, easing 1.5 s; Ambience volume setting.
    `WeatherEffects` keeps only thunder (still procedural - the pack has none);
    `PlaceholderWeatherAudio.CreateRainLoop` removed.
-   **Fire** - `AmbientEmitter` (3D loop, linear falloff, starts in Start so a build
    ghost stays silent): campfire - small fire (18 m), forge and charcoal kiln -
    medium fire, bloomery - big fire (25 m).
-   **Footsteps** - `FootstepAudio` on the player + `FootstepProfile` asset
    (ScriptableObjects/Audio): a step every 0.75 m (1.05 m sprinting), louder when
    sprinting, a landing step after > 0.25 s in the air, none while swimming;
    surface = shallow water (wading) -> mud; a building piece -> wood; a rock node ->
    stone (shoe on street); the terrain -> its strongest ground texture there:
    plains/grove -> grass, forest -> the alternative grass, dense forest -> soft
    surface, shore/sea floor -> sand. No clip twice in a row, pitch 0.92-1.08,
    Effects volume.
-   Imports: loops stream (Vorbis 0.6, load in background), steps mono, ADPCM,
    decompressed on load.
-   Verified in Play Mode: plains noon - cicadas 0.30 + calm wind 0.30; forest at
    23:00 in rain - night 0.22 (hushed), forest wind 0.52, calm rain 0.67; shore -
    sea + wind + cicadas blended; step surfaces: grass / alternative grass / soft /
    mud in 0.25 m water / wood on a foundation; a placed campfire plays its loop in
    3D, a ghost copy stays silent. No console messages. Test save deleted.
-   Not used yet: cave (3), river, stream, waterfall (2) loops - for caves and
    rivers when they exist. Footsteps of creatures - later.
-   **Fix (same day): footsteps were several times too fast.** A step every
    0.75 m walked meant ~8 steps/s when sprinting (8 m/s) - the legs take ~3.
    `FootstepAudio` now follows the animation: a step at each heel strike - a
    foot bone (humanoid LeftFoot/RightFoot) that came down at least 8 cm, falling
    faster than 0.6 m/s, suddenly slows below a third of its fastest descent
    (LateUpdate, after the Animator). Height-free on purpose: measured, the rig's
    feet rest at different heights (left ~0.10 m, right ~0.04 m walking) and the
    right foot plants ~0.11 m high when sprinting, so a "ground height" threshold
    missed sprint steps. Without a humanoid rig: a step every 0.5 s (0.35 s
    sprinting). Measured with simulated W / W+Shift: walk (2 m/s) a step every
    ~0.4 s, sprint every ~0.25-0.3 s, in time with the legs.

### v0.1 --- 2026-10-25 (Tier 3: round world in an endless sea, sea islands, the ladya)

-   Developer approved tier 3, variant A (ocean around the map with islands),
    then: make the world round with the eternal ocean at its edge (done here),
    and enlarge it ~20x if needed (next step - needs a tiled terrain, see below).
-   **Round world, endless sea** (`WorldGenerator.ShapeCoast`,
    `WorldGenerationSettings` "Ocean and Islands"): distance in from the circle
    inscribed in the map; within `OceanBorder` (420 m) the land slopes into the
    sea, the outer `DeepSeaEdge` (110 m) and the square's corners are deep sea
    (`DeepSeaDepth` 0.12 = 7 m). The sea plane is 5x the map - water to the horizon.
    `NAV.Core.WorldWater` publishes sea height, world centre and radius for gameplay.
-   **Sea islands** - in the outer half of the coastal band an island noise
    (scale 120, threshold 0.55) raises islands from the sea floor on a smoothstep
    (gentle beaches, ~18 deg average at the waterline; island ground uses the same
    height variation as the sea - a different one stepped the shore into 10 m cliffs
    on the first try), up to `IslandHeight` 0.14 (8 m) above the sea. Test seed:
    53 islands, 27 over 40 m, the biggest ~130 m; land 41% of the map.
    **`Editor/SeaIslandsSetup.cs`** (NAV > World > Build Sea Islands (Tier 3)):
    SeaIslandsBiome - stony-sandy ground (`SeaIslandsLayer`, UNS dirt remapped),
    spruces and cedars, boulders, bushes, **tin ore only here** (removed from plains,
    forest and lake shores; MetallurgySetup no longer places it), **Driftwood** (a
    bleached log on the beach - any axe, 2 hits, 2-3 wood), **Shellfish** (pickup on
    the shore) -> **Cooked Shellfish** on the campfire spit (8 s; food: +14 health,
    +28 stamina, 0.8/s regen, 12 min); sea + strong wind ambience, light sea haze,
    sand footsteps. No creatures.
-   **The ladya** (`Gameplay/Vehicles/Boat.cs`, `Editor/BoatSetup.cs` - NAV > Build >
    Build Ladya (Boat)): a building piece at the joiner's bench (workbench level 3) -
    10 oak, 10 wood, 6 resin, 4 leather; placed on water only
    (`BuildingPieceDefinition._floatsOnWater` - the ghost sits at the waterline,
    needs 0.6 m of water, hint "Place it on deeper water"). Rigidbody with 6 float
    points (buoyancy + damping of the bobbing only - damping all motion first braked
    it to 0.7 m/s), keel grip, slight drag, a gentle swell. E on the hull boards
    (player parented to the seat, motor/collider/interactor off); W/S row (3.5 m/s),
    A/D turn, Sprint sets the sail (8 m/s); E gets off onto land beside the boat, or
    into the water. Pushed back 250 m past the world's edge. A 12-slot hold
    (StorageContainer) at the stern. Placeholder model from primitives (planked
    hull, horse-head prow, striped sail, oars). Saved like any building piece.
-   Verified in Play Mode: islands generated and shot from the water (beach, trees,
    boulders); tin/driftwood/shellfish only on islands (12/8/17 in the loaded
    chunks); the boat floats level (tilt < 1 deg), sails 44 m in 6.7 s (8 m/s),
    turns ~120 deg in 5 s, the player gets off onto the island; shellfish recipe on
    the campfire. No console errors. Test saves deleted.
-   `WorldGenerationVersion` 9. Not done: sea creatures, storms with waves (flat
    water), boss 3 slot; boat while dead/loaded mid-sail just leaves you in the
    water. **Next: the ~20x world** - one Unity Terrain can't hold ~11.5 km
    (heights + alphamaps ~1 GB): needs terrain tiles generated around the player
    and the biome map replaced by a per-point noise function.

### v0.1 --- 2026-10-25 (Hybrid world generator core: continents, archipelagos, climate, POI)

Developer asked for a hybrid world: round, radius 15 km, continents in the middle, island
archipelagos around them, deep ocean at the rim; radial climate zones with blurred borders, polar
caps north/south, height-bound biomes, POIs with checks. This milestone is the **pure generation
core and a map preview** - the running game still uses the 2.56 km terrain (WorldGenerator).

**How it works** (`Scripts/World/Generation/Hybrid/`, namespace `NAV.World.Generation.Hybrid`):
- `NoiseField` / `NoiseLayer` - seeded fBm Perlin (octaves, lacunarity, gain), ridged variant.
- `HybridWorldShape.Sample(x, z)` -> `WorldPoint` (height in metres from sea level, elevation,
  zone, on island, polar, biome). A pure function, no arrays - any spot of the 30 km world in any order.
  1. Land value = continent noise (scale 3.2 km) and detail noise (520 m) mixed; the detail share grows
     from 18% (continent zone) to 50% (archipelago) - coasts fray into islets.
  2. Mask: continent weight from the radius **warped by the noise** (bays/peninsulas, not a circle);
     inside, land is guaranteed (min elevation); in the archipelago zone land needs a threshold that
     climbs 0.45 -> 0.64 outwards (fewer, smaller islands); from 80% to the rim everything sinks into
     deep ocean (-60 m).
  3. Height: elevation x 220 m; ridged mountains up to +340 m only where the continent noise is high,
     only on continents.
  4. Biome order: ocean -> height rules (first match: Mountains >= 95 m on continents; Swamp <= 4 m
     on islands, 50% patchy, not in polar caps) -> polar caps (|z|/R >= 0.6 +- noise: north Permafrost,
     south Desert) -> climate bands by noisy radius (Plains 15%, Birch Grove 27%, Forest 42%,
     Dense Forest 60%, Sea Islands beyond).
- `HybridWorldSettings` (asset `ScriptableObjects/World/HybridWorldSettings.asset`) - every number above.
- `ClimateBand`, `HeightBiomeRule` (BiomeRules.cs) - data for steps 3-4.
- `PoiDefinition` (assets in `ScriptableObjects/World/Poi/`) + `PoiPlacer`: deterministic random tries
  per kind (priority order), keeps a spot only if on land, in height range, allowed biome, and no POI
  within max(both Exclusion Radius) / Same Kind Radius (grid lookup). Placeholder kinds: Boss arena
  slot x8 (empty slot - no boss), Shrine x25, Shipwreck x30, Ruins x60.
- `BiomeDefinition` got `_mapColor` (map/preview colour).
- New placeholder biomes: Mountains, Swamp, Permafrost, Desert (tinted plains ground, no content).

**Tools:** NAV > World > Hybrid World > Create Assets (re-runnable); Render Preview Map -> 
`ProjectTitle/HybridWorld_Preview.png` + log stats. Seed 1337: continent zone 82% land, archipelago
20%, ocean 0.1%; highest 245 m; 1024^2 samples in ~0.7 s, POIs in ~10 ms.

**Known limits / next:** not wired into the game. Integration needs terrain tiles streamed around the
player (one Unity Terrain can't hold 30 km), WorldGenerator chunks/impostors/creatures/spawn reading
`HybridWorldShape`, POI prefabs per chunk, WorldGenerationVersion bump (old saves' worlds change).
Polar caps only touch archipelago islands at these settings (continents end before |z|/R 0.6).

### v0.1 --- 2026-10-25 (Hybrid world in the game: terrain tiles around the player)

The hybrid world (previous entry) now **is** the game world. WorldGenerationVersion **10**: older
saves load into the new world (gathered resources reset, the player lifted onto the ground; their
buildings stay at their old coordinates).

**Shape after developer feedback:** solid core only 0-3% of the radius (~450 m), then the archipelago
3-80% (land threshold 0.46 -> 0.66: large islands near the core, smaller and rarer outwards), 80-100%
deep ocean. Mountains are no longer continent-only: ridges rise wherever the continent noise is high,
so the big islands get mountains too (rule Mountains >= 95 m, any landmass). Seed 1337: archipelago 14%
land, mountains 4.4% of land, highest 283 m.

**How it runs:**
- `TerrainTiles` (new): 512 m Unity Terrains, heightmap 257 (2 m), ground/grass maps 256. Heights,
  biomes, ground layers (only the ones the tile uses) and grass/flowers are computed on worker
  threads (`Task.Run`); the main thread builds one TerrainData per frame. Tiles within view distance
  + 512 m; removed one per frame beyond +1 tile. Edge samples are shared - no seams. The computed
  samples answer `HeightAt` / `BiomeAt` (triangle-exact like the terrain); where no tile exists yet
  they sample the shape directly. Sea level = world Y 0, world centre = origin.
- `HybridWorldShape` is now thread-safe: own `Perlin2D` (Mathf.PerlinNoise is an engine call),
  settings copied in the constructor, no Unity `==` on worker threads. Local relief (60 m bumps,
  +-6 m x biome Height Variation, faded out at the shore) added. ~1.5 us per sample.
- `WorldGenerator` rewritten around it: no single terrain / biome array any more; the scene Terrain
  is only a template (material, pixel error, collider material) and is hidden. Chunks use world
  coordinates (ids by `ChunkIndex`), PlaceNodes/LoadDecor read `_tiles`, impostors' bounds = world.
  `[DefaultExecutionOrder(-100)]` + streams around the PlayerMotor (not the camera): after a teleport
  the ground is built before the player's first step (the camera follows only in LateUpdate - the
  player fell under a not-yet-built tile in the first test).
- POIs (`WorldGenerator.Poi`): placed once per Generate, spawned/destroyed with their chunk, trees and
  decor keep `PoiDefinition.ClearRadius` (14 m) free. Placeholder prefabs from primitives
  (`Prefabs/World/Poi/`): Ruins, Shrine, Shipwreck (any low island shore, 15), Boss arena slot (ring of
  menhirs, no boss).
- Placeholder biomes textured from ADG ground_vol1: Mountains ground7 (grey stone, Height Variation 1),
  Swamp ground5 (0.1), Permafrost ground3, Desert ground2.
- `Creature` loot uses the terrain tile under the point (Terrain.activeTerrain is just any tile).

**Measured (editor):** start ~32 tiles; walking at 30 m/s across tiles: 8.8 ms average frame, no
hitches from tiles (stream step <= 8 ms); a far teleport (load/respawn) builds ~37 tiles at once in
~1.3 s.

**Known / debt:** WorldGenerationSettings still has the old single-terrain fields (Width, heightmap,
island noise...) - unused now, kept so the older setup scripts compile; old buildings in pre-v10 saves
may float or sink. Water is one huge plane (world-space shader). Mountains are rounded ridges, no cliffs.

### v0.1 --- 2026-10-25 (Forest copses in the plains band)

Developer: the first (central) zone looked empty - mix ordinary forest into the plains, 1 forest : 3
plains. `ClimateBand` got an optional **Mix Biome** + **Mix Share**: inside the band, patches of a
dedicated noise (`HybridWorldSettings.BandMixNoise`, ~300 m patches) at or above a level become the mix
biome. The level is read off a sorted sample of that noise (fBm bunches around 0.5, so "1 - share"
would give far less than the share). Plains band: Forest, 0.25 -> measured 23.8% forest within 2 km of
the centre (seed 1337). Any other band can get a mix the same way (NAV > World > Hybrid World > Create
Assets sets the plains one). No save-version bump needed beyond v10 (same day, not released).

### v0.1 --- 2026-10-25 (Real water: Gerstner waves, LOD ocean mesh, buoyancy)

Developer: the water should look and behave like real water (waves etc.).

- **`NAV.Core.WaveField`** (new, static): 4 Gerstner waves (direction, wavelength, amplitude,
  steepness; speed from deep-water dispersion sqrt(g/k)). `Displacement(x, z)` and `HeightAt(x, z)`
  (3 fixed-point steps undo the sideways motion). Each wave fades out from 7x to 14x its wavelength
  away from the camera (`FadeCentre`) - the far mesh is too coarse for short waves, so they aren't
  physical there either. `Intensity` = the weather's sea state. Level clock - waves stop in pause.
- **`OceanSurface`** (new, on the Water plane; added by NAV > World > Build Water): configures
  WaveField (default calm swell 42 m/0.32 m, 21 m/0.16 m, 11 m/0.07 m, 6 m/0.035 m), feeds the same
  numbers to the shader as globals (`_NAVWave*`) every frame, and draws the sea as 6 clipmap LOD
  rings around the camera (128x128 cells, 1 m -> 32 m, ~2 km), snapped in 32 m steps (no vertex
  swimming); the plane's renderer is switched off in Play Mode (kept in the editor).
- **`NAV/Water` shader**: vertex displacement with the same Gerstner formula (ring-edge morphing ->
  no cracks), analytic wave normals + the old detail normal maps, sky reflection from the reflection
  probe dimmed by the ambient light (night water no longer mirrors the day sky), light through the
  backlit crests (`_ScatterColor`), whitecaps on the crests (`_CrestFoam`), `_WaveDisplacement` 0 for
  still water.
- **`WaterBody`**: `Endless` and `Has Waves`; `TryGetSurface` now returns the wavy surface - swimming
  (PlayerMotor), the camera clearance and ripples ride the waves with no changes of their own.
- **`Boat`**: float points sample WaveField instead of the old fake swell (`_swellHeight` removed) -
  the ladya pitches and rolls on the drawn waves.
- **`WaterBuoyancy`** (new): Archimedes lift on the submerged part + water drag for any Rigidbody.
  Dropped items get it with `ItemDefinition.Density` (new field, default 2 = sinks slowly; Wood 0.6,
  Oak Wood 0.75, Charcoal 0.5 float; stone 2.5, ore 4, bars 7-8); felled trunks float (0.65).
- **Weather**: `WeatherDefinition.SeaState` (Clear 1, Rain 1.5, Heavy Rain 2, Thunderstorm 2.8);
  the sea follows a change slowly (0.05 per second).

Known: no underwater view (camera stays above), no shore-wave breaking (the shoreline just moves
with the waves), the sea beyond ~2 km isn't drawn (far clip is <= 1.26 km anyway).

### v0.1 --- 2026-10-25 (Tier 4 - the Swamp, part 1: biome content and poison)

PROGRESSION_TIERS tier 4 (Топь). The hybrid world already makes the Swamp in island lowlands; it
now has content. **NAV > World > Build Swamp (Tier 4)** (`Editor/SwampSetup.cs`, re-runnable):
- **Bare dead trees** (developer: trees without leaves) `Prefabs/World/Swamp/DeadTree_A/B/C` - primitives
  (crooked trunk, forked bare branches, snapped top), `DeadTreeNode`: any axe, 4 hits, 3-5 wood, spruce
  stump left (no falling trunk). They replaced the first pass's recoloured spruces/larches (deleted):
  a few live spruces remain.
- Sunken logs (`SunkenLog`, bronze axe+, 4 hits) -> **Bog Wood** (new item `BogWood`, density 0.9 -
  floats low; in DefaultItemDatabase) + resin 35%.
- Bog iron now **only** in the swamp (removed from Plains, Forest, Dense Forest, Ocean), 0.2 / 12 m on
  wet ground.
- Decor: reeds with cattails, mossy hummocks (primitives), mushroom patches.
- Biome: fog 0.026 green-grey (~80 m), grass 0.55, stream trickle by day, crickets at night.
- **Bog Lurker** (`Prefabs/Creatures/BogLurker`, `BogLurkerCreature`): the ithappy dog tinted swamp
  green (placeholder), HP 50, bite 8 + **poison 24 over 8 s**, chases ~4.8 m/s; 3 by day, 6 at night.
- **Poison** (new): `IPoisonable` (Combat) + `PlayerPoison` (on the Player): damage over time through
  PlayerHealth each second (regen paused); a new dose keeps the stronger rate and the longer time
  (no endless stacking); ends on death. `CreatureDefinition.PoisonDamage/PoisonSeconds` - Creature
  applies it after each bite (blocked or not - kept simple). HUD: the health bar turns swamp green
  while poisoned (`health-bar__fill--poisoned`).
- Iron armour was already 4/7/4 (tier plan) - no change.
- WorldGenerationVersion **11** (biome resource lists changed -> node ids).

Checked in Play Mode: swamp ~540 m from the centre (seed of that run), 3 lurkers, 160 dead trees,
32 sunken logs in range; an unarmoured player standing still was bitten down to 3.6 HP - poison ticks,
bar green. Next for tier 4: bow + arrows, iron hinges/gates/traps, an antidote, Bog Wood recipes,
boss 4 slot. Models for the artist: MODELS_FOR_3D_ARTIST 7.7.

### v0.1 --- 2026-10-25 (Tier 4 - the bow and arrows)

PROGRESSION_TIERS tier 4 "лук и стрелы". Ranged combat is a new system:
- **Data:** `WeaponClass.Bow`, `WeaponAttackStyle.Bow`; `WeaponDefinition` Ranged block (`DrawSeconds`,
  `ProjectileSpeed`, `IsRanged`); new `AmmoDefinition` (damage, flying prefab, recover chance);
  `ItemDefinition.Ammo` / `IsAmmo`; `PlayerInputHandler.AttackHeld`.
- **`PlayerArchery`** (on the Player): bow in hand + LMB held = draw (0..1 over Draw Seconds; needs
  stamina and arrows - the first arrow stack in the inventory), release = loose (a release before 15% is
  a fumble), RMB/block cancels. Arrow from chest height toward the camera ray's hit (250 m), speed and
  damage scale with the draw (min 35% / 30%); damage = bow + arrow. Body faces the aim while drawing.
  `PlayerCombat` ignores Attack for ranged weapons; `ReportProjectileHit` raises HitLanded (impact
  effects/sounds/flinch as for melee).
- **`ArrowProjectile`**: own ballistics (gravity, air drag, heavy drag in water), ray per frame from the
  last position (no tunnelling), skips the shooter; hits an IDamageable -> damage + flinch, arrow gone;
  hits anything else -> sticks (parented) and with the ammo's Recover Chance becomes a **`StuckArrow`**
  (E picks it up; trigger collider; gone after 3 min), else breaks.
- **Animation (Kevin Iglesias "Human Archer Animations FREE", imported by the developer):** baked like
  the melee clips (hip-yaw twist curve so the side-on archer shoots where the character faces):
  Stance Bow (Upper Body) / Full Bow (Full Stance), Bow Load (speed = clip length / Draw Seconds via
  `BowDrawSpeed`) -> Bow Hold (loop) -> Bow Release on `BowRelease`; `BowDrawing` off without a release
  eases back. `PlayerAnimator` drives them; its aim bend for a bow uses the true angle to the crosshair
  target (250 m, no swing gain, +-60 deg) - the melee bend (8 m, x1.35, up to 80 deg) folded the archer
  in half. `AttackCombo.VariantCount(Bow) = 0`.
- **`BowString`** (on the held bow): the pack bow's string (LineRenderer) from tip to nock to tip; the
  nock is pulled from B-nockPoint to AnchorPoint on the Load clip's own timing (0.2 s + 0.15 s, the
  pack's values) and snaps back on release; the pack's arrow sits in the string hand (B-handProp.R)
  while drawing. The first pass's IK pose (BowPose) was removed when the clips arrived.
- **Items** (NAV > Combat > Build Bow And Arrows, re-runnable): **Hunting Bow** (bog wood 4, leather 2,
  resin 2 at Workbench level 2; damage 14, draw 0.9 s, 50 m/s, stamina 8; held in B-handProp.L like the
  pack demo), **Wood / Flint / Iron Arrow** x10 per craft (Wood 2 | Wood 2 + Flint 2 at the Workbench,
  Wood 2 + Iron Bar 1 at the Forge; damage 8 / 14 / 24, recover 50 / 60 / 75 %), pack models
  (arrows tinted per kind). Recipes in PlayerCrafting's known list, items in DefaultItemDatabase.
- **HUD:** the crosshair ring closes in while drawing; under it the loaded arrow and count
  ("Flint Arrow x29"), "No arrows" when trying to draw without any.

Checked in Play Mode: draw -> Load -> Hold (arms at shoulder height, shot axis along the aim),
release -> arrow flies; a flint arrow at full draw took a deer from 40 to 12 HP; a missed arrow stuck
in the terrain tile. Not done: arrow trails/sounds (bow twang, whoosh), moving-shot animations,
limbs bending on the draw, quiver on the back.

### v0.1 --- 2026-10-25 (Tier 4 - the Swamp, part 2: iron age pieces, antidote, boss slot)

**NAV > Build > Build Swamp Iron Age (Tier 4)** (`Editor/SwampCraftSetup.cs`, re-runnable, saves the scene):
- **Iron Hinge** (new item): x2 from an iron bar at the Forge level 3 (as the iron tools/armour).
- **Wild Rosemary** (багульник, new item): a pickup growing in the swamp (0.22 / 8 m on wet ground,
  like shellfish on the islands) -> **Antidote** (x2 from 3 rosemary + 1 resin at the Workbench):
  `ItemDefinition.CuresPoison` / `PoisonImmunitySeconds` (90 s). Right-click in the inventory drinks it
  (`PlayerPoison.TryDrinkAntidote`: cures, then `ApplyPoison` is ignored while immune). Not food - no
  food slot. Tooltip "Right-click to drink - cures poison".
- **Iron-Bound Gate** (piece): the oak gate's layout (`OakSetup.Piece/Box/Snap/AddGateDoor`, now
  internal) in bog wood with iron bands, studs, strap hinges and post caps; bog wood 8 + iron hinges 4,
  Workbench level 3 (joiner's bench). Opens like the oak gate.
- **Stake Trap** (piece, `SpikeTrap`): bog-wood frame and stakes with iron points, nothing solid
  (creatures and the NavMesh go straight over it; a flat trigger on the root to aim at); every 0.25 s
  OverlapBox finds creatures in it - 15 damage + flinch, each at most every 1.2 s; never the player;
  falls apart after 30 wounds. Bog wood 3 + iron bar 1, Workbench level 2.
- **Boss 4 arena slot**: `SwampBossSlot` POI - swamp only, 1 per world, priority 20, the generic menhir
  ring placeholder; added to HybridWorldSettings' POI list. No boss (Boss Status: not designed).
- `PoiPlacer`: at least 1000 random tries per kind (a 1-point kind in a rare biome missed with 80);
  found on seeds 1337, 42, 777.
- WorldGenerationVersion **12**.

Checked in Play Mode: poisoned -> antidote -> cured, a new dose ignored (immune), one flask used; a
trap placed under a deer took 15 HP off it (it fled); the gate opens (both leaves); in the swamp 108
rosemary, 191 dead trees, 3 lurkers in range; the swamp boss slot placed. Tier 4 is complete except
real models and the boss.

### v0.1 --- 2026-10-25 (Tier 5 - the Mountains: cold, silver, snow leopard, fur)

**NAV > World > Build Mountains (Tier 5)** (`Editor/MountainSetup.cs`, re-runnable), then re-run
**ArmorSetup** and **WeaponRecipesSetup** (they add the silver and fur pieces once the items exist):
- **Cold** (`Core/WorldClimate` - the generator gives the cold of the point; `BiomeDefinition.Cold`):
  Mountains 1, Snowy Peaks 1.5, Permafrost 1.5. `PlayerCold` on the player: Warm / Cold / Freezing;
  exposure = cold - warmth; freezing after 20 s exposed, then 1.5 HP/s. Warmth = worn armour
  (`ArmorDefinition.Warmth`, `PlayerEquipment.TotalWarmth`) or a `HeatSource` nearby (campfire, forge,
  bloomery, kiln, smelting furnace). HUD: blue tint and prompts "Cold - find a fire or a warm cloak" /
  "Freezing! ..." (poison's green wins).
- **Snowy Peaks** (new biome): height rule >= 175 m before the mountains rule; ground3 tinted white.
- **Silver**: SilverOre_Rock veins in the mountains and peaks (iron pickaxe or better - min tool tier 4)
  -> Silver Ore -> **Smelting Furnace** (плавильный горн; the Forge's 4th extension -> Forge level 5;
  ore + charcoal -> Silver Bar). Silver Axe / Silver Pickaxe (tool tier 5), silver armour set
  (helm 5/cuirass 10/greaves 5 armour) and 8 silver weapons (x1.55 damage) at Forge level 5.
  **Silver vs the unclean** (`IUncleanTarget`, `CreatureDefinition.IsUnclean`,
  `WeaponDefinition.UncleanDamageMultiplier` x1.5, `DamageAgainst`): the Bog Lurker is unclean.
- **Snow Leopard**: the ithappy tiger with a baked pale texture (grey markings), HP 90, bite 16,
  stalks slowly then charges ~6.7 m/s, alone; mountains 2-3, peaks 1-2. Drops Fur 2 + Bone.
- **Loom** (ткацкий станок): the Workbench's 3rd extension -> Workbench level 4: Fur Hood (warmth 0.5)
  and **Fur Cloak** (new armour slot `ArmorSlot.Cloak`, warmth 1).
- **Boss 5 arena slot**: `MountainBossSlot` POI (mountains/peaks, 1 per world), the menhir ring
  placeholder; no boss (Boss Status: not designed).
- **Spawn**: the player now spawns only in the starting biome (climate band 0's biome or its mix,
  never a cold one) - before, a seed could start you on a peak among leopards.
- WorldGenerationVersion **13**.

Checked in Play Mode: spawn on the plains; on a peak Cold -> Freezing -> HP falling; the fur cloak
(warmth 1) and full fur+silver set (warmth 1.5, armour 18) are visible on the body and stop it; a
campfire warms (Warm); furnace, loom, silver vein and leopard rendered. Not done: rockfalls (обвалы),
the boss itself, real models (MODELS_FOR_3D_ARTIST 7.8).

### v0.1 --- 2026-10-25 (Build v0.1.0 - hybrid world, water, tiers 4-5)

Windows 64, Mono, MainMenu + WorldGenTest, built from the editor (BuildPipeline) - succeeded,
0 errors (38 warnings, all in SUIMONO / NatureStarterKit2 scripts). `Builds/NAV_v0.1.0/NAV.exe` +
`Builds/NAV_v0.1.0.zip` (92.2 MB, without the Burst DoNotShip folder). The older
`Builds/NAV_Test_0.1.0` (2026-10-18) is left as it was. Scenes and assets saved before the build.
Smoke test: started windowed, ran 25 s at the main menu, Player.log without errors. Gameplay in the
build not clicked through - needs the developer.

### v0.1 --- 2026-10-31 (Build v1.1.2 - grass white quads in builds fixed)

Bug in build v0.1.0, the first build with terrain grass: every grass tuft was an opaque cream quad;
fine in the editor, nothing in Player.log. **Cause: `new TerrainData()` at runtime.** With a tile
cloned from an editor-made TerrainData asset the same grass draws correctly in a player build. The
exact mechanism inside the engine is not known (a guess: the data editor assets carry about the
detail shaders); the same symptom and workaround are reported for MapMagic 2 on URP.

Ruled out by tests in real player builds: texture missing (both grass textures load, green, 88%
transparent), the atlas (`Terrain Detail Atlas` correct on the CPU and GPU, all mips), compression
(an uncompressed RGBA32 texture gave the same quads), re-assigning prototypes after load, stripped
alpha clip (`_ALPHATEST_ON` is a hard `#define` in WavingGrass.shader). Read/Write off was not the
cause here (the template terrain's prototypes already made the textures readable in the build) but
is needed: without that reference Unity logs "Read/Write is disabled ... Terrain Detail Prototype".

Changes:
- `TerrainTiles.BuildTerrain` clones `WorldGenerationSettings.TileBaseData` (new field) instead of
  `new TerrainData`; `WorldGenerator.Generate` stops with a clear error if it isn't assigned.
- `NAV > World > Hybrid World > Create Tile Terrain Base` (`HybridWorldSetup`) makes
  `Assets/NAV/Art/Terrain/TileTerrainBase.asset` (8.7 KB, trimmed from the template terrain's data)
  and wires it into the settings. Already run, nothing to set up by hand.
- `Grass_grass01/02.png` Read/Write on, `VegetationSetup.BuildGreenGrass` now sets it too.
- `bundleVersion` 1.1.2 (the developer's number; earlier builds were 0.1.x).

Verified in a player build of WorldGenTest (real terrain tiles, screenshots): blades instead of
quads, no errors in the log. `Builds/NAV_v1.1.2/NAV.exe` + `Builds/NAV_v1.1.2.zip` (92.2 MB, without
the Burst DoNotShip folder): MainMenu + WorldGenTest, 0 errors, 39 warnings. Smoke test: 20 s at the
main menu, log without errors. Gameplay of this exact build not clicked through - needs the
developer. Not changed: `GrassBillboard` mode showed no grass at all in the old setup (unused here).
Saves are unaffected (no WorldGenerationVersion bump).

### v0.1 --- 2026-10-31 (Video capture tools for the devlogs)

Editor-only, nothing ships and no game code changed. Added `com.unity.recorder` 5.1.7,
`Scripts/Dev/VideoCapture.cs` (stages a clip: seed, biome or spot, hour, weather, held item, creatures,
camera move, scripted walking and swings, hidden interface, no pause, god mode) and
`Scripts/Editor/NavVideoRecorder.cs` (clip queue, Unity Recorder, 4K60 H.264 with game audio to
`F:/Dev/RebonkVideo/public/footage/nav`). Each clip is a new throwaway world and its save is deleted
afterwards. Usage and all clip keys: `ProjectTitle/VIDEO_CAPTURE.md`. First script draft:
`ProjectTitle/Video/E01_Script_Draft.md`.

Checked: 4 test clips recorded (test_wolf, test_walk, test_fight, test_pull): 3840x2160, 60 fps, exact
frame counts, AAC audio, the capture saves are gone, the compile setting restored, no new console
errors. Known: from about 200 m up the camera sees the square edge of the built terrain tiles, so very
high pull-backs must cut to the world map in the edit.

### v0.1 --- 2026-10-31 (Devlog E1 first cut)

No game changes. VideoCapture got `hourSpeed`, `near`, `props`, `arsenal`, `calm`, `hp`, `hide`, `pink`, `fog`, `far`, `maxH` and open water
(`biome=Water`), see `ProjectTitle/VIDEO_CAPTURE.md`. 29 clips captured from the current working copy, all game footage of E1 and the
reconstructions (capsule wolf, half-buried gravestone, pink rain, weapon rows). First cuts, English with the Kokoro voice and Russian
without a voice, plus narrator sheet, thumbnails and upload text: `F:/Dev/RebonkVideo/out/nav/E01/`. Edit: `F:/Dev/RebonkVideo/src/nav/`,
render with `tools/render_nav.sh`. Not final: two script facts wait for the developer (lines 16 and 29), and the footage is from the
not yet playtested state. Seen while filming: the test log-house roof built from `WoodRoof` covered one side only with the placement
used, worth a look when building is next touched.

### v0.1 --- 2026-10-31 (Devlog E1 retakes after the developer's review)

No game changes. Two faults the developer found in the first cut are fixed by retakes: the hero walked in place against the ball, and
swung at the air beside the tiger. New capture keys `lift`, `ballSize`, `fight` (`VIDEO_CAPTURE.md`), new `Scripts/Dev/VideoCaptureLift.cs`
(editor only). The game has no pick-up animation, so the ball lift is a staged reconstruction with Animator IK. Cause of the misses: an
attack turns the body to the camera's direction, so on a staged camera the swing went elsewhere; `fight` holds the body on the creature.
The Russian cut no longer carries subtitles, its text is in `out/nav/E01/E01_RU_script.txt` (was `E01_RU_voiceover.txt`).
Lines v16 (the 34-day gap) and v29 (the AI assistant) are removed from E1 at the developer's request; the ids keep their gaps.
The house in `e1_house` was badly assembled by the capture string (gables on the slope, every piece on its own ground height) and is re-shot:
new capture key `level`, walls under three pairs of roof slopes. **Backlog (found here, game not changed):** `WoodRoof` is exactly as wide as
a wall, so two slopes over a 4 m house end flush with the walls and the log ends stick out past the roof; the house only looks right with
an extra slope hanging past each gable. The eave also drops in front of the top of a door under it. Decide with the developer whether the
roof piece gets a side overhang and how the door and eave should meet.

### v0.1 --- 2026-11-05 (Main hero model replaces the Kevin Iglesias dummy)

The developer's hero model (`T-Pose.fbx`, Mixamo rig `mixamorig:*`, 3136 verts, one index finger per hand) is now the player's body.
No game code changed. New: `Assets/NAV/Art/Models/Characters/Hero/Hero.fbx` (Humanoid, avatar from this model, `useFileScale` off and
`globalScale` 1.607 so it stands 1.82 m like the dummy - the file is in cm units with metre-sized geometry, it imported 2 cm tall;
the avatar had to be rebuilt from an empty HumanDescription after the rescale, humanScale 1.07) and `Hero_Body.mat` (plain URP Lit,
remapped over the FBX's untextured material). Scene `WorldGenTest`: `Player/HumanDummy_M Red` removed, `Player/Hero` in its place with
the same Animator Controller and the moved `PlayerAnimator`, `HeldItemView`, `FootGrounding`, `ArmorView` (settings copied).
`PlayerCombat._hitboxSource` repointed to the hero. The Kevin rig's prop bones are recreated as `B-handProp.R/.L` under the Mixamo hands
(same names, so `BowString`/setup tools still find them): rotation from the two rigs' T-poses, offset scaled by hand length (hero hand
0.134 m wrist-to-tip vs 0.283 m) - grip 5.6 cm from the wrist. `ArmorView` bones: `mixamorig:Head`, `Spine2`, `LeftUpLeg`/`RightUpLeg`,
`LeftLeg`/`RightLeg`. All controller clips are Humanoid, so they retarget unchanged; their `B-handProp` curves simply don't bind (the
props barely move in them).

Checked: an edit-mode sheet of all 42 controller clips, dummy and hero side by side, poses match; Play Mode run through the live
controller (idle with PlayerAnimator, walk, sprint, run back, fall, unarmed jab/hook, 1H stance + three slashes, greatsword stance/chop/
carry, spear stance/thrust, shield bash, axe build strike, bow load/hold with the arrow, iron helm + chainmail + greaves standing and
walking): every weapon lands in the right socket, armour sits on its bones, no new console errors. Not yet judged by the developer in
play. The test left one throwaway save `fd182529-...json` ("New World", 2026-11-05 21:44) in the Saves folder.

### v0.1 --- 2026-11-06 (Hero texture)

The developer sent the textured export of the same model (`20261106005448_05550b31 (1).fbx`, same mesh `mesh_rep_0_ori_repair_quad`,
UVs identical to the rigged one at all 3136 vertices). Its embedded PBR set is extracted to `Hero/Textures/`
(`texture_pbr_20250901.png` base colour, `_normal` as Normal map, `_metallic`, `_roughness`; 4096 sources imported at 2048). URP Lit
takes metal + smoothness in one map, so `Hero_MetallicSmoothness.png` is built from them (R = metallic, A = 1 - roughness; the model is
almost non-metal, max 0.15). `Hero_Body.mat`: base, normal and that map. The earlier material remap on `Hero.fbx` never applied (the rigged
FBX has no material, Unity fills in URP's default `Lit.mat`, which can't be remapped) - removed; the material is now assigned on the scene
renderer. The source FBX was only imported to pull the textures and is in the recycle bin. Checked by renders from four sides and a
face close-up: face, muscles, trousers, leg wraps and shoes all land in place. No new console errors.

### v0.1 --- 2026-11-06 (Tier 6 - the Black Forest: bog oak, black steel, volkolaks, eternal dusk)

**NAV > World > Build Black Forest (Tier 6)** (`Editor/BlackForestSetup.cs`, re-runnable, saves the scene), then re-run
**Build Armour** and **Build Pack Weapon Recipes** (they add the black steel pieces once the items exist):
- **Biome** `BlackForestBiome`: its own climate band - the dense forest's band now ends at 0.5 of the world radius, the black
  forest takes 0.5-0.6, then the sea islands. 8-11% of all land on seeds 1337/42/777, nearest ~6.8 km from the centre. Dark
  humus ground (copy of the dense forest layer), steep hills, dense forest decor, almost no grass, fog 0.03 dark violet,
  night sounds by day.
- **Eternal dusk** (new): `BiomeDefinition.Twilight` (0..1; black forest 0.6). `AtmosphereFog` eases it in like the biome fog
  and, after DayNightLighting has set the frame's light, dims the sun (x(1 - 0.8 t)) and the ambient/reflections
  (x(1 - 0.6 t)); exposes `BiomeTwilight`. `DayNightGrading` (new optional `_atmosphere`) raises the night look to
  0.75 t. Noon in the black forest reads as dusk.
- **Bog oak** (морёный дуб): `BogOak_WoodNode` - NSK tree03 (as the old oak) with near-black bark and a dead grey-olive crown,
  spawned 1.5-2.1x, only here. Felling chain BogOakTree (8 hits) -> BogOakFallen (5) -> 2 BogOakLog (4) -> **Bog Oak Wood** 3
  (+ Bog Oak Knots 50%); all need **tool tier 6** (black steel axe). **Bog oak deadfall** (`Prefabs/World/BlackForest/
  BogOakDeadfall`, static fallen boughs, 4 hits, **silver axe** - tier 5) -> **Bog Oak Knots**: the first charcoal without a
  black steel axe (else the chain would be circular).
- **Black ore**: `BlackOre_Rock` veins (silver pickaxe+, 7 hits) -> **Black Ore** -> Smelting Furnace (charcoal) -> **Black Iron**
  (bloom). Charcoal Kiln: 2 knots -> 1 **Bog Oak Charcoal**, 1 bog oak wood -> 2. At the **Forge level 6**: black iron 1 + bog
  oak charcoal 2 -> **Black Steel Bar**. (Recipes added to the existing kiln/furnace prefabs, not rebuilt.)
- **Stations**: **Quench Tub** (закалочный чан, bog oak 4, iron bar 4, rock 6) - the Forge's 5th upgrade -> **Forge level 6**;
  **Carved Table** (резной стол, bog oak 8, silver bar 1, iron bar 2) - the Workbench's 4th upgrade -> **Workbench level 5**.
- **Black steel**: Black Steel Axe / Pickaxe (tool tier 6, x3.2 damage); 9 pack weapons (`WeaponRecipesSetup` Tier.BlackSteel,
  Forge 6, x1.8 damage, shields +0.13 block; **hafts of bog oak**): dagger6, sword1H9, hammer1H10, spear6, shield18, axe1H5
  (also a tier-6 axe), sword2H5, axe2H3, hammer2H8 - the dark models. Armour (`ArmorSetup` Metal.BlackSteel): helm 7 (with an
  eye mask), cuirass 12 (black steel 9 + volkolak pelt 1), greaves 7 = **26**; **Volkolak Cloak** (Workbench 4 - the loom,
  armour 2, warmth 1).
- **Volkolak** (волколак, `Prefabs/Creatures/Volkolak`): the ithappy tiger x0.85, texture baked black with ember-red markings;
  HP 160, bite 24, charges ~6.8 m/s, packs of 2-3 (pack alert 20 m), **нечисть** (silver x1.5); 2 by day, 6 at night. Drops
  Volkolak Pelt 1 (+1 40%), Fang 2 (60%), Bone (50%).
- **Bog-oak set** (Workbench level 5 nearby): Bog Oak Wall (log wall with carved ends), Carved Pillar (4 m, two storeys),
  Carved Arch (beam with a carved arch under it), **Tent Roof** (шатёр - a 4.5 m pyramid with eaves, carved ribs and a finial
  over a 4x4 room; procedural mesh `Art/Models/TentRoof.asset`, convex collider), **Black Gate** (the oak gate layout in bog
  oak with black steel bands and studs; opens).
- **Boss 6 arena slot**: `BlackForestBossSlot` POI (black forest, 1 per world), the menhir ring placeholder; no boss.
- WorldGenerationVersion **14**.

Checked: compiles; contact-sheet renders of every new model; in Play Mode (teleported into the black forest at noon):
biome detected, twilight 0.6, fog 0.024; around the player 304 bog oaks, 91 ancient spruces, 39 deadfalls, 20 black ore
veins, 2 volkolaks; silver axe - bog oak refused, deadfall cut; black steel axe - bog oak felled -> stump, fallen trunk,
logs -> Bog Oak Wood + Knots; a volkolak bit an unarmoured player twice (100 -> 52). Not checked: crafting the whole chain at
the stations by hand, tent roof shelter/snapping on real walls, the black steel armour on the body (placeholder parts were
fitted to the old dummy - see Technical Debt), the boss slot in the world. The developer was playing in the editor at the end
of the test, so Play Mode was left running.

### v0.1 --- 2026-11-06 (Attack swings no longer wring the hero's waist)

The developer saw the belt skew hard on every swing. Cause: the attack clips' hip yaw (AttackTwist, up to 87 degrees for
polearm/bow, 77 for the greatsword) was turned back entirely on `HumanBodyBones.Spine` in `PlayerAnimator.LateUpdate`. On the
Mixamo hero that bone (`mixamorig:Spine`) sits 10 cm above the hips and the belt is skinned between the two, so the whole turn
happened at the waist. Now `ApplyTwist` spreads it up the spine - Spine 25%, Chest 35%, UpperChest 40% (two bones 45/55, one
bone 100%), still about world up, so the shoulders and the weapon end up turned by the same total. Checked: edit-mode renders of
the greatsword swing at its peak (77 degrees) before/after (`Screenshots/attack_twist_before_after.png`), and in Play Mode the
iron greatsword swing at 65 degrees seen from behind - belt level, torso turning smoothly. The aim bend (forward/back tilt
toward low/high targets) still puts 40% on the lowest spine bone - not changed.

### v0.1 --- 2026-11-06 (Hero holds weapons in a real fist; both hands on two-handed hafts)

The developer: weapons looked held in the air, the one-handed sword in the fingertips, the second hand on a spear on
nothing. Three causes, three fixes:
- **Fist.** The hero's hand has one finger chain (`mixamorig:*HandIndex1-3`, skinned to all four fingers, no thumb). The
  animator's hand layers (Kevin's `HandsClosed`, made for five fingers) over-curled it back into the wrist - a lump with
  no hole. New **`Presentation/Animation/HandGrip`** (on `Player/Hero`, LateUpdate after the Animator): poses the chain
  from its rest pose by fixed curls (15/80/95 deg) about the hand's right axis (the grip axis), blended in when the
  animator's `HoldingItem` (right) / `HoldingLeftItem` or a two-handed/polearm `HoldStyle` (left) is on. Rest rotations
  come from the model asset. **NAV > Animation > Setup Hero Hand Grip** (`Editor/HandGripSetup`) adds it, stores the rest
  pose and moves `B-handProp.R/.L` into the middle of the finger ring (fitted circle: R (-0.002, 0.044, 0.032), L
  (-0.013, 0.047, 0.027)).
- **Sword grips by the pommel.** `WeaponPackGenerator` assumed the pack's blades pivot at the guard (grip = halfway down
  the handle); most pivot at the bottom of the handle, so the fist sat by the pommel up to 20 cm from the guard. New
  **NAV > Items > Fit Blade Grips Below Guard** (`Editor/WeaponGripFitter`, also run by the generator): for every sword,
  greatsword and dagger held prefab it finds the guard from the mesh's cross-section and moves the model + its
  MeleeHitbox so the socket sits 5 cm under it. 61 prefabs moved (iron sword 15 cm, iron greatsword 23 cm); idempotent.
- **Second hand on air.** The stance clips were made for the dummy's proportions. `HandGrip` now also pulls the left fist
  onto the weapon's axis (two-bone arm IK + the fist turned along the haft) for two-handed and polearm styles: where the
  animated hand is nearest the axis, at least 10 cm from the right fist, between the butt/pommel and the striking part
  (the held MeleeHitbox) - greatsword hands go down the handle, spear/axe hands up the haft.

Checked in Play Mode with renders: iron greatsword, iron spear, iron battle axe, iron hand axe - left fist exactly on the
axis (0 mm off), 10-39 cm from the right one; iron sword - fist right under the guard; banded shield - left hand closed.
Screenshots `hand_grip_*.png`. Not checked: every one of the 155 pack weapons, attack swings frame by frame with the IK on.

### v0.1 --- 2026-11-06 (Death = physics ragdoll for every creature and the player)

The developer: dead creatures just tipped onto their side; bodies must fall like real heavy corpses, the player too - **a rule
for all mobs and entities** (written into `CLAUDE.md` "Death Rule").
- **`Presentation/Animation/Ragdoll`**: a list of parts (bone, capsule in the bone's space, mass, parent part, twist/swing
  limits). Nothing physical exists while the body lives; `Activate(velocity, push)` turns the Animator and the bone-posing
  scripts off and the living body's colliders (creature hit box, player CharacterController) off, adds Rigidbody + capsule +
  CharacterJoint per part in that frame's pose, moves the bones to layer **Ragdoll** (new, 9), gives every body the speed it
  had plus 40% of the push and the highest body the rest (so it topples away from the blow). `Deactivate` removes them and
  rebinds the Animator. Flesh physic material (friction 0.7/0.9, no bounce).
- **NAV > Animation > Build Ragdolls** (`Editor/RagdollSetup`): the hero by its avatar (hips, chest, head, arms, legs - 11
  parts, 75 kg); the ithappy animals by their rigify-style skeleton (pelvis = spine bone above the hind thigh, middle back,
  chest = where the front legs hang, neck, head, first tail bone, thigh + shin of each leg - 14 parts). Each capsule is fitted
  to the skinned vertices that part carries (principal axis, 5-95% span, 70th-percentile radius); mass split by volume: wolf
  45, deer 70, bog lurker 35, snow leopard 50, volkolak 95 kg. Corpses stay 20 s (was 5). The interaction ray ignores the
  Ragdoll layer (corpses never hide loot). New creature prefabs go into its list.
- **Creatures**: `CreatureAnimator` hands the body to its Ragdoll one frame after `Died` (so `Creature.LastHitDirection`,
  new, set by ReactToHit after TakeDamage, is known), with the agent's last velocity and a 2.5 m/s push. The old side roll
  is only a fallback for a prefab without a Ragdoll.
- **Player**: `PlayerRagdoll` on the hero: PlayerDeath.Died -> ragdoll (keeps the run speed, 1.5 m/s push back);
  Respawned -> back to the animated body. The gravestone now stands 1 m in front of where the player fell
  (`PlayerDeath._gravestoneOffset`) - on the spot the corpse landed on the stone and hung in the air.

Checked in Play Mode: a deer's pelvis fell 0.94 -> 0.45 m in 0.35 s (free fall) and the body collapsed, legs splayed, antlers
on the ground; a wolf hit from the side fell onto its side, legs out, tail down, 1 m from where it stood, then slept; the
player's corpse lies crumpled face down, the gravestone 1.0 m away; Respawn - no bodies left, Animator and the posing
scripts back, standing pose (hips 0.96 m, head 1.52 m). Screenshots `ragdoll_*.png`.

### v0.1 --- 2026-11-06 (Multiplayer - Photon PUN 2: world sync, creatures, chat; version 1.2.1)

Finishes the increment below. **Shared world** (`Network/NetworkWorldSync`, Photon events in the room's GLOBAL cache, so
late joiners - and changes from players who left - arrive in order): pieces built (definition id, position, rotation,
`BuildingPiece.NetworkId`) and demolished (`PlayerBuilding.PieceBuilt/PieceDemolishing`, new); resource nodes gathered
out (`ResourceNode.Depleted`, new static event; `WorldGenerator.TryGetNodeId/RemoveNode`, new - the stump stays, the
felled trunk/logs/drops exist only for the gatherer); chat lines. **Creatures** (`Network/NetworkCreatureSync`): each
machine runs the creatures around its own player and sends snapshots (~8/s) - the others show copies
(`Creature.CreatingRemoteCopy/MakeRemoteCopy`: no AI, no agent, `RemoteVelocity` for CreatureAnimator,
`PlayAttackAsCopy`); players within 170 m share one set - the lower actor number runs it, the other stops spawning
(`CreaturePopulation.SpawningSuppressed`) and drops its own; a hit on a copy goes to the owner
(`TakeDamageFrom(amount, actor)`), the death is announced with the killer and the loot drops on the killer's machine
only (`KilledBy`); creatures hunt remote players' avatars (`IRemoteProxy.TakeCreatureDamage` -> the owner's
PlayerCombat + poison). PvE: player swings pass through other players (`IRemoteProxy.CanBeHitByPlayers`).
**Chat** (`Network/NetworkChatUI`): Enter opens a line (controls paused), Enter sends, Esc closes; last 7 lines fade
after 12 s. NetworkSetup wires all three into WorldGenTest's "Network" object. **Version 1.2.1** (was 1.1.2).

Tested with the editor as host and a built guest (2nd run): guest joined with the password, got the host's wall
built BEFORE it joined (room cache), 15 copies of the host's creatures and none of its own (suppressed - host
nearby), chat both ways, the host's avatar steady (the 1e18 m bug fixed), a PvP hit from the host took the guest
100 -> 70 on the guest's machine, the guest killed a copy of the host's deer and it died on the host (15 -> 14
alive), no exceptions on either side. Not verified: loot appearing on the guest (pickup count was confused by chunk
loading), a guest's real swing landing on the host (the test swing followed the guest's camera, not the host),
gathering seen from the other side (the event path is the building one; `RemoveNode` itself checked on the host).
Since 2026-11-10 synced too: items, chests, stations, doors, felled trunks/logs (see that entry). Still not synced:
arrows in flight, boats, gravestones; a guest's character is not saved (guests don't save). Test script and `Builds/NetTest` removed.

### v0.1 --- 2026-11-06 (Multiplayer increment 1 - Photon PUN 2)

Developer's request: Multiplayer button, server list with room name + password (click = pick, double click = join),
Create World "Online" toggle with room name, password and PvE/PvP, players interact, PUN 2. App Id set in
PhotonServerSettings, fixed region "eu". Code: `Network/NetworkSession` (connect, lobby, rooms; password = salted
hash, checked by the joiner and the host), `Network/NetworkGameManager` (game scene: avatar spawn, guest spawn
offset, host's clock/weather to guests, guests don't save), `Network/NetworkAvatar` (proxy avatar: position,
all Animator params + layer states, equipment via player props, death ragdoll, name tag, PvP hits sent to the
owner's PlayerCombat), `NetworkEquipmentMirror`, `IEquipmentView` (HeldItemView/ArmorView now take any),
`IRemoteProxy` (creatures ignore avatars), `SpineTwist`, `UI/MultiplayerMenuUIController`, menu UXML/USS,
`Editor/NetworkSetup` (NAV > Network > Build Network Player -> Resources/NetworkPlayer.prefab, scenes wired).
Tested: editor host + built guest (`Builds/NetTest`): connect, room with password + PvP, guest joined with the
same seed, both avatars, guest's sword shown on the host. Fixed after that test (rebuilt, NOT yet re-tested):
avatar extrapolation blew up to 1e18 m (velocity now from the last two received positions); Create World
layout; random nickname changed on every read. NOT done: PvP hit test end to end, world sync (buildings,
gathered resources, creatures, dropped items), chat. `Dev/NetTestDriver.cs` is a TEMPORARY test script
(active only with -navNetTest) - delete after testing. Not checked: bog lurker, snow leopard
and volkolak in play (built the same way), corpses on steep slopes / in water, many corpses at once (performance).

### v0.1 --- 2026-11-06 (Leshy model + his own animations - boss 1)

Developer: boss 1 is the Leshy, no altar, met by chance in the forest; 2.5x the player; slow, viscous
"living tree" animations (nothing fitting on Mixamo or the store); his special wood must gate the first
pickaxe. Gave two files: `T-Pose (1).fbx` (Mixamo skeleton - turned out to have no mesh at all, 208 KB) and
the textured mesh (`20261106211902_cffca832.fbx`, 14495 verts, 2K PBR maps). Done:
-   `Editor/LeshyModelSetup` (NAV > Characters > Build Leshy Model): skeleton import scale 400 (4.59 m,
    hero ~1.85 m), Generic; the mesh skinned to the 49 bones (automatic weights, 6 smoothing passes, top 4);
    `Leshy_Body.mat` URP Lit with base/normal and metallic+smoothness packed from the metallic/roughness maps,
    two-sided (bark rags are single sheets); `Leshy_Model.prefab` with Animator. Textures extracted to
    `Art/Models/Characters/Leshy/Textures`.
-   `Editor/LeshyAnimationSetup` (NAV > Characters > Build Leshy Animations): clips authored in code as key
    poses on a hunched stance, baked at 30 fps - Idle 6 s, Walk 3.2 s (in place, ~1.05 m/s), Attack_Slam
    (hit ~2.15 s), Attack_Sweep (hit ~1.95 s), Roar 4.4 s, HitReact. Viscous: smootherstep between keys,
    each upper-body bone lags its parent (follow-through), hips sink after steps. Death = ragdoll (rule).
    `Leshy.controller`: Locomotion blend on Speed, triggers Slam/Sweep/Roar/Hit.
-   `Editor/LeshyPreviewRenderer` (NAV > Characters > Render Leshy Preview): contact sheets next to the
    hero, `Screenshots/leshy_*.png`. Checked: texture on, joints bend cleanly, feet stay on the ground.
Not done: the boss gameplay (waiting for the developer's choice of the mandatory mechanic).

### v0.1 --- 2026-11-06 (Leshy boss - wrath of the forest, heartwood gate)

Developer chose "wrath of the forest + chance". Code: `World/Encounters/ForestWrath` + `ForestWrathSettings`
(felling the world's trees in Plains/Forest/Birch/Dense Forest adds wrath, it fades 0.15/min; every 30 s in
the forests a 0.4% chance growing to +8% with wrath, x2 at night; at 24 wrath he comes for sure - checked
right on the felling tree; omen lines at 35%/70%; "the forest has fallen silent" -> 15 s -> he steps out
26-40 m away and roars; killed: wrath 0, 30 min cooldown; escaped (>110 m, not fighting): 60% wrath kept,
8 min), `Gameplay/Bosses/BossActor` (generic: health bar, enraged flag), `Gameplay/Bosses/LeshyBoss`
(ICreatureAttack: Slam - circle 1.7 m, 2 m in front, 40 dmg at 2.15 s; Sweep - 150 deg arc 3.1 m, 25 dmg at
1.95 s; roar on arrival and at 50% HP, then x1.25 actions, x1.3 walk), `Gameplay/AI/ICreatureAttack`,
`Creature` (custom attack hook, SpeedMultiplier, slow turning from `CreatureDefinition.TurnSpeed`, Surface
from the definition), `Presentation/Animation/LeshyAnimator`, `Presentation/Animation/LegGrounding`
(foot IK for Generic bipeds: body lowered to the lower foot - also removes the 0.2 m NavMesh hover - two-bone
knee IK, soles to the slope), `UI/BossHudController` (+ PlayerHud.uxml/uss: boss bar, omen line),
`SaveGameData` ForestWrath/LeshyDefeats/LeshyCooldownSeconds, `NetworkCreatureSync` suppresses encounters where
it suppresses creatures, `RagdollSetup.BuildMixamoBiped` (11 parts, 600 kg). Setup: NAV > Bosses > Build Leshy
Boss (Leshy Heartwood item + icon, Stone Pickaxe recipe = 1 heartwood + 2 wood + 3 rock, LeshyCreature,
`Prefabs/Bosses/Leshy.prefab`, ragdoll, ForestWrathSettings, WorldGenTest wired). Loot: heartwood 2 (+1 at 50%),
wood 10. Leshy.controller is now rebuilt in place (deleting it lost the controller on the prefabs).
Tested in Play Mode (3 runs): wrath 24 -> omens -> he came 34-40 m away and walked up; Slam hit for 40, Sweep for
25, killed the hero; HUD bar; animations playing in game; feet on the ground (toes 2-5 cm, body -0.07..-0.14 m);
enraged at 50% (speed x1.3, actions x1.25, red bar); death -> ragdoll, heartwood dropped, wrath reset, cooldown
30 min, "The Leshy is dead" line. Fixed on the way: wrath faded below 24 before the next check (now checked on
the felling), a null controller override on the nested model (T-pose), empty heartwood icon (async shaders).
After the developer's playtest: no more hovering (LegGrounding), shorter reach (was slam 2.6 m circle 2.4 m out,
sweep 4.6 m) - the shorter reach is NOT re-tested in play.

### v0.1 --- 2026-11-06 (Peaceful Leshy until provoked)

Developer: while the forest isn't angry, the Leshy met in the forest is neutral and only fights when provoked.
`Creature.IsPeaceful` / `MakePeaceful()` / `Provoke(target)` / `Provoked` event: a hostile creature that neither
notices nor hunts while peaceful; a hit (or Provoke) ends it and it turns on its attacker. `ForestWrath`: an
encounter is angry only at wrath >= 35% of the guaranteed mark (`ForestWrathSettings.AngryWrathFraction`, same
share as the first omen); otherwise "Old wood creaks..." -> he steps out peaceful ("The master of the forest is
walking nearby. Leave him be."), wanders, no health bar; provoked by a hit or by felling a tree within 30 m of him
(my addition - the forest's master watching his trees; `ProvokeTreeDistance`, 0 turns it off) -> "You have angered
the Leshy!", a roar (LeshyBoss), the fight as usual; left alone he goes back into the thicket after 4 min once 35 m+
from the player, wrath untouched. Tested in Play Mode: peaceful, 2.4-4 m from the hero for 23 s game time - no attack,
no bar; one hit -> provoked message, roar, chase, attack state, bar shown. Not tested: the tree provocation, the
peaceful departure after 4 min.

### v0.1 --- 2026-11-06 (Stone Pickaxe from heartwood only)

Developer: the first pickaxe is made from the Leshy's wood, not ordinary wood; he drops 3-5 of it; the pickaxe takes 3.
Stone Pickaxe recipe = 3 Leshy Heartwood + 3 Rock (was 1 heartwood + 2 wood + 3 rock). Leshy loot = heartwood 3 (always)
+ 1 (50%) + 1 (50%) = 3-5, plus ordinary wood 10 (kept - his body is wood; not asked about). Applied to the assets
directly (the developer was in Play Mode) and in `LeshyBossSetup` for re-runs.

### v0.1 --- 2026-11-06 (Leshy sound design - placeholder sounds, full wiring)

Developer asked how to do the Leshy's sound design, then to build it with placeholder sounds. `Presentation/Audio/
LeshySoundSet` (ScriptableObject `ScriptableObjects/Audio/LeshySoundSet.asset`: slots Omen, PeacefulOmen, Presence
(loop), Footstep, Roar, SlamWindup, SlamImpact, SweepWhoosh, Hurt, DeathCreak, DeathImpact - each with variants,
volume, random pitch, max distance), `LeshyAudio` on the boss (3D, linear rolloff: presence loop, a footstep on each
foot `LegGrounding.FootPlanted`, roar at the cry of the clip (`LeshyBoss.MomentOf`), slam strain at the wind-up and
impact on the hit with a camera shake fading over 25 m, sweep whoosh 0.4 s before the hit, a groan on a flinch,
death creak then the fall's impact + shake), `ForestWrathAudio` (omen sounds twice from the thicket 25-45 m away,
`ForestWrath.OmenStarted`), `ForestWrath.Silence` -> `AmbienceController` (birds/crickets fade out while an angry
Leshy comes and fights, 0.3 for a peaceful one; the wind stays; they return after), `ThirdPersonCameraController.
AddShake`. Placeholders by NAV > Audio > Build Leshy Sounds: synthesised WAVs in `Audio/Leshy/Placeholder`
(creaks = stick-slip pulses through wood resonances, booms, cracks, rustle, growl, a two-note whistle with echo; DC
removed, mono Vorbis) + 3 heavy whooshes from the Whooshes pack. Real sounds: drag them into the slots - a re-run
keeps slots that hold non-placeholder clips. Checked in Play Mode by logging (not by ear): silence 0.33 -> 0.00 at the
omen, whistles at +2.5 s and +9.5 s, footstep + roar on arrival, presence loop. Also fixed: the guaranteed coming
missed again when the wrath faded a hair below 24 before the check - now a "cup full" flag holds until he comes.

Fix (2026-11-06, found by the developer): the boss health bar stayed on screen when the Leshy was removed instead of
killed (went back into the thicket) - BossHudController tested `_shown != null` and a destroyed boss reads as null in
Unity; now a visible flag. Compiles after Play Mode; not re-tested.

### v0.1 --- 2026-11-06 (Camera collision)

Developer: the camera flew through the ground and objects and showed what is outside/under the map.
`ThirdPersonCameraController.CollideDistance`: a sphere cast (r 0.3) from the CameraTarget back to the camera - the
camera is pulled in at once in front of the terrain or anything solid (trees, rocks, buildings), never closer than
0.6 m, and eases back out at 6 m/s when the way clears; then checked against the terrain height under the camera
(0.35 m clearance) in case the cast slips through a tile seam. Ignored: the player, CharacterControllers, anything
IDamageable (creatures, the Leshy, dummies), loose physics bodies (items, logs, corpses), triggers. Settings in the
Inspector (Collision: layers, radius, min distance, return speed, ground clearance). Tested in Play Mode: pitch -60
(looking up from below, the developer's screenshot) - the camera stays 0.4-0.8 m above the ground, distance shortened
to 1.3-2.2 m. Not tested: against trees and building walls.

### v0.1 --- 2026-11-06 (Build 1.2.2)

Developer asked to save and build. Scenes and assets saved; `PlayerSettings.bundleVersion` 1.2.1 -> **1.2.2**; build
`Builds/NAV_v1.2.2/NAV.exe` (MainMenu + WorldGenTest, Win64, succeeded, 0 errors, 43 warnings, 388 MB, 2:18) and
`Builds/NAV_v1.2.2.zip` (109 MB). Contains everything since 1.2.1: the Leshy boss (wrath of the forest, peaceful mode,
heartwood pickaxe, foot IK, shorter reach), his placeholder sounds, forest silence, camera shake and collision, the
boss-bar fix. Not played in the built game. Still uncommitted.

### v0.1 --- 2026-11-10 (Multiplayer increment 2 - one shared world)

Developer's online test found: each player's world went its own way (items could not be picked up or handed over,
a felled tree fell only for the feller - even its logs - and simply vanished for the other), a guest's hits on trees
registered badly, events weren't shared. Done:
-   **Gathering** `Network/NetworkResourceSync` (+ `ResourceNode.Network`/`IResourceNodeNetwork`, `ApplyGatherHits`,
    `SetRemainingHits`, `DepleteBy`, `StagesSpawned`, `DepletedRemotely`, `IsNetworkCopy`, `NetworkId`): every gather hit
    on a world tree/rock/ore goes to the master client, which keeps ONE count per node and tells everyone; the hit that
    empties it decides the feller - their machine makes the drops and the falling trunk, the others keep the stump.
    Trunks and logs belong to the machine that made them (physics there, poses streamed ~10/s, a cached resting pose);
    the others show kinematic copies, and a hit on a copy is counted by the owner. A leaving player's stages go to the
    master client. Cached for late joiners.
-   **Items** `Network/NetworkItemSync` (+ `ItemPickup.Network`/`IItemPickupNetwork`, `NetworkId`, `GiveTo`, `PickedUp`):
    every pickup spawned anywhere (drops, loot, logs' wood, station products, demolished chests) appears for everyone with
    the same impulse and rest pose; picking up asks the master client - first to ask gets it, it is gone everywhere, what
    doesn't fit is put back as a new item. Handing things over = drop and pick up. World pickups (loose branches/stones,
    starter items) removed everywhere via NetworkWorldSync (WorldGenerator.TryGetNodeId/RemoveNode/GetNode now cover the
    starter items).
-   **Buildings** `Network/NetworkContainerSync` (+ `Inventory.SetAllSlots`, `BuildingDoor.Toggled/SetOpen`,
    `ProcessingStation.SimulationSuppressed`): chest and station contents sent whole after each change (last change
    wins), stations process only on the master client (products drop as shared items), doors open/close for everyone.
-   **Events**: the Leshy is copied like any creature (Prefabs/Bosses added to NetworkCreatureSync) with health and
    fighting state in the snapshots (`Creature.ApplyRemoteState`: boss bar, rage) and his actions replayed
    (`INetworkedActions`, `LeshyBoss.PlayActionAsCopy`: clip, sounds, slam shake - no damage); the encounter's lines,
    omen and silence reach players within 220 m (`ForestWrath.ShowRemoteMessage/PlayRemoteOmen/SetRemoteSilence`,
    NetworkWorldSync codes 105-107); trees felled by others count for the wrath. A boss/encounter creature is no longer
    removed when another player's machine takes over the creatures nearby.
-   **Guest hit registration**: the shared count fixes the main cause (the host's hits weren't counted on the guest's
    tree, which then vanished under the guest's axe). Also `PlayerCombat` gathering aim assist now looks past bodies
    (another player's avatar, an animal) to the tree behind - a player standing next to the same tree ate the ray.
-   NetworkSetup wires the three new components (re-run NAV > Network > Build Network Player).
Tested with the editor as host and a built guest (temporary NetTestDriver, removed, 0 exceptions on both): guest
felled a tree (6 swings, 3 counted - same as the same scripted swing offline), the host saw it felled with the guest's
trunk as a copy; the host's hits on that trunk were counted on the guest (3 -> 1); the trunk split into logs and the
logs into 5 wood items, seen on the host; 3 rocks dropped by the host picked up by the guest (gone on the host); the
host's Leshy on the guest: omen lines, arrival, a live copy hp 650 engaged, silence 1.0, after 360 damage hp 290 enraged,
death line, silence 0, the loot appeared on the guest; host-built chest (7 rocks), door (open) and charcoal kiln
(wood) seen by the guest, its stations suppressed; the guest took 2 rocks - the host's chest showed 5; the kiln made 2
charcoal on the host only, as shared items. Not tested: a guest's drop picked up by the host (test script used the wrong
item id), a late joiner, two players taking from one chest at the same moment, players far apart (chunks unloaded).

### v0.1 --- 2026-11-10 (Building snaps, chat, developer console, map, menu, fog in builds)

Developer's list after the multiplayer test. Done (uncommitted, the developer playtests first):
-   **Building - roof, gable, door snapping** (`PlayerBuilding`, `BuildingPieceDefinition`, `RusBuildingStyleSetup`,
    `WoodDoorSetup`, WoodRoofPiece/WoodGablePiece assets, WoodDoor prefab):
    -   the door sank ~1 m: `ComputeHalfHeight` took the first collider (the door's 5 cm trigger) - now the
        non-trigger colliders, else the renderers;
    -   a piece held over a building is anchored by its lowest snap point (`_lowestSnapOffset`), not its half height,
        so roofs and gables reach the wall tops' points;
    -   roofs and gables `RisesTowardCentre`: of the two flips the one whose high side faces the middle of the nearby
        pieces wins - both roof slopes rise to the ridge, gable halves alternate into the triangle;
    -   the door got TopL/TopR snap points (NAV > Build > Add Door Top Snap Points) - a roof/wall goes on top of it;
    -   the same piece can't be placed twice on the same spot ("Already built here");
    -   test hooks `PlayerBuilding.AimOverride` / `GhostYawOffset` (a scripted 4x4 izba was built through the real
        PlayerBuilding with them - the temporary BuildAudit script is deleted).
-   **Chat in solo and online** (`Core/ChatChannel`, `UI/ChatUI` + `ChatPanel.uss`; `Network/NetworkChatUI` deleted):
    Enter opens, Enter sends, Esc closes; dark half-transparent panel bottom left with the kit's gold rim, lines fade
    after 12 s. Solo: your lines echo locally. Online: NetworkWorldSync sets `ChatChannel.Sender`, nickname as the name,
    "Online: room (PvE/PvP)" line on joining.
-   **Developer console** (`UI/DevConsole` registry, `UI/DevConsoleUI` + `DevConsolePanel.uss`): the ` key, only with
    Settings > Controls > Developer > Developer Console on (`GameSettingsData.DevConsole`). History (Up/Down), Tab
    completion, game errors printed into it. Commands: help, clear, give, items, heal, god, pos, tp, time, weather,
    timescale, spawn, killall, leshy, wrath, seed, reveal. Supporting: `PlayerHealth.Invulnerable`,
    `WeatherSystem.Weathers`, `ItemDatabase.Items`.
-   **Map** (`Presentation/Map/MapExploration`, `UI/MapUI` + `MapPanel.uss`, `Core/MapExplorers`): Valheim-style
    exploration - dark parchment fog lifts 70 m round each player (others online via MapExplorers from NetworkAvatar);
    4 m cells in 512 m tiles coloured from the world (biome map colour on parchment, hill shading, water by depth).
    Minimap top right under the day sign (the developer's choice) in the kit's ornament slot, north up, player arrow,
    other players as dots with names. M - world map in a wooden window with a title plaque, wheel zoom, drag, M/Esc
    closes, the minimap hides under it. Saved as one bit per cell (`SaveGameData.ExploredMap`, SaveManager `_map`).
-   **Main menu multiplayer UI** (`MainMenuPanel.uss`/`.uxml`): the Online tick is the kit's dark wood square with a
    gold rim, PvE/PvP are two kit buttons (pressed + gold text = chosen; labels "PvE - co-op", "PvP - duels"), the
    server list sits on parchment. Unity 6 note: a RadioButton's text lives inside `.unity-radio-button__input` - hide
    only `__checkmark-background`.
-   **Fog missing in builds**: Graphics Settings had Fog Modes = Automatic, which keeps only the fog variants used by the
    scenes in the build - all three scenes had Lighting fog off (AtmosphereFog turns it on at runtime), so every fog
    variant was stripped. Now Fog Modes = Custom with Linear/Exponential/Exponential Squared kept, and WorldGenTest's
    Lighting fog is on. **Not yet seen in a build** - check it in the next one.
-   Setup: NAV > UI > Set Up Chat, Console and Map (already run, WorldGenTest saved) - a "HudExtras" object with
    MapExploration, Chat, DevConsole and Map on the HUD's panel settings; removes the old chat's missing script.
Verified in the editor with screenshots (`Screenshots/build_audit_*.png`, `hud_console_chat.png`, `hud_minimap_right.png`,
`hud_worldmap.png`, `menu_create_online.png`, `menu_multiplayer.png`). Not tested: chat between two clients after the
rewrite, the map's save/load round trip in a real save, the fog in a build.

### v0.1 --- 2026-11-12 (Steam demo: plan and demo limits)

-   Audit "NAV: аудит перед Steam-демо" (2026-11-11) checked against the repo; the step-by-step plan is
    `STEAM_DEMO_PLAN.md`. Developer's decision: the demo = **tiers 1-2 + the Leshy, single-player**.
    Urgent and theirs to do: make the GitHub repo private (Asset Store packs and the Photon AppId are public).
-   **Demo limits (new):** `Gameplay/Demo/DemoConfig` (ScriptableObject at `Assets/NAV/Resources/DemoConfig`)
    + `DemoMode` (static, everything "allowed" when the config is off or missing). Off by default -
    **NAV > Demo > Demo Mode** switches it (on before building the demo), **NAV > Demo > Build Demo Config**
    refills the lists from `Editor/DemoSetup` and logs what is kept/hidden.
    -   Station caps: workbench 3 (tanning rack + joiner's bench), forge 1 - `Workbench.Tier` is clamped, so
        upgrade pieces past it add nothing.
    -   Locked items (43 + bow/arrows): tin/bronze, iron, silver, black steel, bog oak, bog wood, furs, wild
        rosemary, antidote; the Hunting Bow (made of Bog Wood) and so its arrows. Locked pieces: Ladya,
        Casting Mould. A recipe/piece/smelting conversion that makes or uses a locked item is hidden
        (`PlayerCrafting.IsUnlocked`/`TryCraft`, `PlayerBuilding.RefreshAvailablePieces`,
        `ProcessingStation` loading and processing). Result: 23 recipes / 22 pieces kept, 63 / 15 hidden.
    -   End-of-demo screen `UI/DemoFinaleUI` (+ `DemoFinalePanel.uss`), built in code and added by itself to
        any scene with a PlayerCrafting while the demo is on: shown once, at the craft that completes the
        full copper armour (helm, scale shirt, greaves - first of its kind). Pauses the game; buttons Add to
        Wishlist / Share Feedback (only when the URLs are filled in DemoConfig) and Keep Playing.
        New event `PlayerCrafting.Crafted(recipe, firstOfItsKind)`.
    -   Main menu: in the demo the Multiplayer button and Create World's Online toggle are hidden and
        MultiplayerMenuUIController is disabled before its Start (never connects to Photon).
    -   Developer console: in the demo only in Development Builds/editor (`DemoMode.AllowsDevConsole`);
        the Settings toggle is hidden too.
-   Verified in the editor (demo mode on): DemoMode active, finale UI created in WorldGenTest, finale opens
    on a first-of-its-kind greaves craft with helm + shirt owned and not on a repeat craft, pauses and
    frees the cursor, closes back to timeScale 1; MainMenu shows no Multiplayer button and the controller
    is disabled. Compile clean. The editor screenshot capture drops the veil's transparency (an opaque test
    colour covered the screen). The play-test save was deleted; demo mode switched back off.

### v0.1 --- 2026-11-12 (Steam demo: far biomes off, progression check, gravestone saves, smoke test)

-   **Far biomes off in the demo** (developer's choice): `DemoConfig.LockedBiomes` = sea islands, swamp,
    mountains, snow peaks, black forest (+ unused desert/permafrost). There no resource nodes and no
    creatures spawn (`WorldGenerator.PlaceNodes`, `SpawnBiomeCreatures`, `CreaturePopulation`); decor stays.
    Anywhere, a node/pickup/creature/decor that yields a locked item doesn't spawn (`DemoMode.AllowsSpawn`,
    `AllowsDecor`, `Yields`). A node's id is taken before the filter, so kept nodes keep their full-game ids.
-   **NAV > Demo > Validate Demo Progression** (`Editor/DemoProgressionValidator`): a data-only fixed-point walk
    from bare hands for the full game and the demo - spawns per biome with tool needs (node -> becomes -> logs),
    pickups, creature loot, the Leshy via ForestWrath biomes, POI prefabs, pieces (hammer, cost, workbench in
    range - no roof needed to build), station levels (extensions, demo caps, roof for crafting), recipes,
    ProcessingStation (with fuel) and the campfire's CookingStation. Result 2026-11-12: **OK** - full copper armour
    reachable (Leshy -> heartwood -> Stone Pickaxe -> copper ore in the dense forest -> bloomery + charcoal kiln ->
    forge 1; leather from deer hide on the tanning rack); 0 dead recipes/pieces in the demo. Full game: 103 items,
    workbench 4, forge 5; demo: 39 items, workbench 3, forge 1.
-   **Gravestones are saved** (was a save blocker: die -> quit (autosave) -> load lost the stone and everything in
    it). `SaveGameData.Gravestones` (position, rotation, capacity, slots), `Gravestone.All`/`Restore`,
    `PlayerDeath.GravestonePrefab`. Old saves load with none. Verified in Play Mode (die with items, save, reload).
-   Player Settings: stack traces off for Log/Warning in builds (errors keep ScriptOnly). The 45 runtime
    `Debug.Log` calls are all on rare events, kept for players' bug reports.
-   `Scripts/Dev/BuildSmokeTest.cs`: start a build with `-navSmokeTest` (new world, frame times idle and at
    30 m/s, craft, roofed workbench, build, eat, die, respawn, save) and then `-navSmokeTest -navSmokeLoad <id>`
    (load, check pieces/gravestone/inventory). Logs "SMOKE ..." lines; does nothing without the flag.
-   Smoke test results 2026-11-12 (demo build, GTX 1660 / Ryzen 7 5700, 1280x720, `Builds/SmokeTest`): new world
    and load runs both **0 fails** (hammer by hand, stone axe + pickaxe at a roofed workbench, eat, die ->
    gravestone, respawn, save; load -> 2 pieces, gravestone with 9 stacks incl. the hammer, inventory marker).
    180-240 fps average, p99 ~11 ms. Spikes: ~2.1 s on the first frame after the world is ready (every load);
    ~55-73 ms every ~3 s at 30 m/s (~every 90 m) - not NavMesh collection (2 ms) and not the streaming Update
    (< 10 ms), cause still open (profile a Development Build: far-plane LateUpdate, first render of new chunks,
    creature spawns); ~420 ms on a far teleport (expected). A teleport into a trigger doesn't fire
    OnTriggerEnter (the test walks the player in) - irrelevant for real play.

### v0.1 --- 2026-11-13 (Localization RU + EN; settings tab fix)

-   `Core/Localization/Loc` (static): the English text is the key; `T(en)` / `F(enFormat, args)` return the current
    language's text from `Resources/Localization/Strings.json` (`{"entries":[{"en","ru"}]}`), English when missing.
    Language in `GameSettingsData.Language` ("en"/"ru", empty = from the system language: ru/uk/be -> Russian);
    `Loc.SetLanguage` saves it and raises `Loc.Changed`.
-   Data: `DisplayName` (items + Description, pieces, recipes, stations, creatures, biomes, weather, POIs, resource
    nodes, weapons) goes through `Loc.T`. Code: every player-facing literal in UI controllers, interaction prompts,
    building hints, tooltips, HUD (clock, cold, ammo), map, death/finale, Leshy messages (translated where shown, so
    network messages too), Settings rows/choices/hints. UXML: `LocalizationRuntime` (self-bootstrapping,
    DontDestroyOnLoad) applies `Loc.Apply` to every UIDocument after a scene load, on language change and once a
    second; it remembers each element's English source and leaves text that code has since rewritten. Elements with
    the USS class `no-loc` (key buttons, chat, map name dots, version, world/room names, dev console) are skipped;
    text fields' input is never touched.
-   Settings > Controls: "Language / Язык" dropdown (English / Русский), rebuilds the pages.
-   **NAV > Localization > Collect Strings** (`Editor/LocalizationCollector`): UXML attributes, data-asset display
    strings, ForestWrath lines, prefab titles/station names, `Loc.T/F` literals, Settings labels and choices,
    ArmorSlot names -> merged into Strings.json (keeps translations), reports missing/stale. 630 strings, 0 missing.
-   Verified in Play Mode: main menu and Settings in Russian, live switch to English and back. Kurale has full
    Cyrillic. Not translated: the logo's subtitle (it's the image), dev console output.
-   Settings window: the tab row and footer had flex-shrink 1, so the long Controls page squeezed the tab row to
    17 px while its 44 px buttons kept their height - the page border ran through the tabs. Both now flex-shrink 0.
-   Perf (paused at the developer's request): the Development Build `Builds/SmokeTestDev` + `-navSmokeProfile`
    capture and `NAV > Dev > Analyze Smoke Profile` exist; the first analysis is saved unread in
    `Builds/SmokeTestDev/smoke_profile_report.txt`.

### v0.1 --- 2026-11-13 (First-steps hints; quit-during-load save fix)

-   `UI/HintsUI` (self-bootstrapping in any scene with a PlayerMotor, panel settings borrowed from the scene's
    UIDocuments, style `Resources/UI/HintsPanel.uss` importing NAVTheme): one hint card on the left (title, step
    n/13, text). 13 steps: move (15 m actually walked - jumps over 10 m between checks are teleports), gather
    (wood + rock discovered), hammer, build mode (or a workbench exists), workbench placed, workbench sheltered,
    stone axe, food (active food or cooked meat), leather, Leshy heartwood, copper ore, copper bar, the full
    copper armour. Checked twice a second; a done step shows a green "Done!" for 1.6 s; steps already done are
    skipped silently. Key names from the player's bindings (`PlayerInputHandler.Actions`), mouse buttons as
    LMB/RMB, single letters never translated. `Gameplay/Tutorial/TutorialProgress` holds the finished ids;
    `SaveGameData.CompletedHints` saves them, a new world clears them. `GameSettingsData.ShowHints` + Settings >
    Controls > Show Hints.
-   The new world starts with Rock + Wood Hammer in the inventory, so the gather/hammer hints are skipped at once.
-   **Save fix:** `SaveManager._sessionReady` (set at the end of Start, after LoadFrom/StartNewGame) gates
    Autosave. Seen in testing: a save got overwritten with the scene's default player (-219, 539, -51), 08:00,
    empty inventory, no buildings - consistent with OnApplicationQuit autosaving before Start had applied the
    load. Verified after the fix: a manual save and the save on leaving Play Mode both keep the real state.
-   Wood, Flint, Resin, Wood Hammer descriptions rewritten for players (were "Placeholder ... not final").
-   Build menu: the "Needs a workbench nearby" / station line now localized. Strings.json: 658 entries, all with
    Russian (4 old placeholder descriptions are stale and unused).
-   Verified in Play Mode (Russian): hint card, inventory, hand crafting; hint progress saved and restored on load.

### v0.1 --- 2026-11-13 (Dropped items and the campfire spit are saved; falling flint fixed)

-   `ItemPickup.Dropped`: every pickup made by `SpawnInWorld` (inventory drops, creature loot, demolish refunds,
    station output, spit overflow) registers itself, leaves on destroy. World-generated loose branches/stones
    aren't in it (the world remakes them). `SaveGameData.DroppedItems` (item id, quantity, position, rotation;
    capped at 1000, skipping anything below y -500). On load `ItemPickup.Restore` spawns them kinematic and
    releases each once a ray finds ground under it (ignoring its own collider) - so items in not-yet-built
    terrain don't fall through.
-   Campfire spit: `BuildingSaveData.CookingInputId / CookingSeconds / CookingReady`, `CookingStation.SavedInputId,
    SavedSeconds, SavedReady, RestoreState(...)`.
-   Bug found while testing: `Flint_item` had a non-convex MeshCollider on its dynamic Rigidbody, so a dropped
    flint fell straight through the ground (found at y -34.6 under a player at 19.5). Prefab made convex (the only
    one of 233 pickup prefabs); `ItemPickup.Awake` now forces any non-convex MeshCollider convex.
-   Verified in Play Mode: dropped flint and bone, a campfire with raw meat on the spit (40 s) -> save -> reload:
    both items back at their places (bone released onto the ground), spit restored (done by then). Test save deleted.

### v0.1 --- 2026-11-13 (Leshy dust)

-   `Presentation/Combat/LeshyDust` on the Leshy prefab (also added by LeshySoundSetup.WirePrefab, so a rebuild keeps
    it; it wires itself from the same object): Slam -> `ImpactEffects.GroundSlam` (clods + a ring of 1.8-3.2 m dust
    billows racing out at 2.5-4.5 m/s + a rising column), Sweep -> leaves and bark off the branch arm + a dust puff,
    Roar -> leaves from the crown (4.2 m), each LegGrounding footstep -> `ImpactEffects.Footfall`, death -> after
    1.3 s (LeshyAudio's fall time) a long cloud along the body + leaves. Ground found with a ray ignoring his own
    colliders. The camera shake for slam/fall already existed (LeshyAudio -> ThirdPersonCameraController.AddShake).
-   Verified in Play Mode: the slam cloud is clearly visible at 10 m (the old DustCloud alone was a faint puff);
    LeshyDust listens to Struck and ActionStarted next to LeshyAudio/LeshyAnimator. Not seen in a real fight yet.

### v0.1 --- 2026-11-13 (Project clean-up, STEAM_DEMO_PLAN stage 4)

-   Deleted (all unused, checked by GUID references first): `Assets/_Recovery` (crash-recovery scenes, the only user
    of WeaponArsenalSpawner), `Assets/TutorialInfo` + `Assets/Readme.asset` (URP template readme),
    `Assets/Scenes/SampleScene.unity` (and its disabled Build Settings entry), `Assets/_TerrainAutoUpgrade` (4 unused
    terrain layers), the stale `NAVъ.slnx` (NAV.slnx is the current one), the temporary weapon arsenal - Scripts/Dev
    WeaponArsenal, WeaponArsenalSpawner, WeaponRack, Prefabs/Dev/WeaponRack, ScriptableObjects/Dev/WeaponArsenal,
    Materials/WeaponRack_Wood (WeaponPackGenerator no longer writes racks, WeaponRecipesSetup no longer removes
    spawners). Scripts/Dev keeps VideoCapture/VideoCaptureLift (video pipeline) and BuildSmokeTest.
-   Removed the unused `com.unity.visualscripting` package (no graphs, components or code used it; top-level, nothing
    depends on it) and `Assets/Unity.VisualScripting.Generated` (37 MB). The "125 node options failed to load"
    console errors are gone with it.
-   Kept: `Assets/New Terrain.asset` (referenced by WorldGenTest), the asset packs' demo scenes (some packs' demo folders
    hold prefabs the game uses, e.g. the Kevin Iglesias archer bow).
-   Verified: project compiles, console empty, 0 missing scripts in NAV prefabs, MainMenu and WorldGenTest.
-   MCP note: right after a package is removed, Unity MCP's execute_code may fail on stale assembly references
    (Unity.VisualScripting.*.dll not found) until the next domain reload - not a project error.

### v0.1 --- 2026-11-13 (Renamed: NAV / FakeStudios)

-   Player Settings: company "FakeStudios" (was DefaultCompany), product "NAV" (was "NAVъ"), Standalone application id
    `com.FakeStudios.NAV` (was the URP template's `com.Unity-Technologies.com.unity.template.urp-blank`).
-   persistentDataPath moved to `LocalLow/FakeStudios/NAV`. `Core/LegacyDataMigration` (called first thing in
    GameSettings.Load, before the first scene) copies settings.json and every Saves/ file from
    `LocalLow/DefaultCompany/NAVъ` once, never overwriting, leaving the old folder as it was, and writes a marker
    `migrated_from_DefaultCompany.txt`. Verified: 22 files copied on this PC, 19 worlds listed in Load, language kept.
-   Version (Player Settings bundleVersion) 1.2.2 -> **1.2.3.a** (alpha, the developer's choice 2026-11-13). Only shown
    in the main menu's corner and the smoke test log - nothing parses it as a number.

### v0.1 --- 2026-11-13 (Main menu 3D background)

-   The main menu's black background is replaced by a 3D diorama in `Assets/Scenes/MainMenu.unity`, after the
    developer's reference (forest clearing at sunset, log house, campfire, valley with a lake), built only from
    assets already in the game. `Scripts/Editor/MenuDioramaSetup.cs` (menu **NAV > UI > Build Main Menu Diorama**)
    rebuilds the `MenuDiorama` root from scratch: a terrain (`Art/Menu/MenuTerrain.asset`, the world's
    Plains/Forest/Grove layers), the NAVWater lake, a 2x2 house of the player's building pieces, palisade and
    woodpile, the Campfire piece with UNS logs/stumps/branches, spruces/larches/birches near and on far hills,
    grass/flowers/bushes/rocks, the FS003_Sunset sky, a low warm sun and exponential fog. Every placed copy has its
    gameplay components stripped (NAV.Gameplay/NAV.World/NAV.Network/Photon, Rigidbody, NavMeshObstacle).
-   `Presentation/Camera/MenuCameraDrift.cs` on the Main Camera: a slow sway/drift round its placed pose.
-   `MainMenuPanel.uss/.uxml`: `.main-menu-root` is transparent; `main-menu-shade` (8 bands, UI Toolkit has no
    gradients) darkens the left 46% behind the logo and buttons. Verified in Play Mode: menu over the scene, no
    console errors.
-   Not done yet: no distant church (none in the game); the campfire logs read dark against the fire; the fence is a
    single palisade line. Tune with the menu item, then iterate on the reference.

### v0.1 --- 2026-11-14 (Sun shafts; living campfire light)

-   **Sun shafts** (crepuscular rays through the tree crowns): `Presentation/Lighting/SunShaftsFeature.cs` - a URP
    ScriptableRendererFeature (RenderGraph) on `Assets/Settings/PC_Renderer.asset` (not on Mobile_Renderer):
    quarter-res mask of the open sky round RenderSettings.sun (depth = far plane only, so trees/houses cut it),
    three radial blurs towards the sun, additive composite before post-processing. Shader
    `Assets/NAV/Shaders/SunShafts.shader` (Hidden/NAV/SunShafts, referenced by the feature so it is in builds).
    Strength/colour follow the sun light (the moon at night) and fade as the sun leaves the screen.
-   Settings: `SunShaftsVolume` (Volume override "NAV/Sun Shafts": intensity, threshold, length, sun radius, tint)
    on the post-process profiles, blended with the time of day by DayNightGrading: NAV_Day 0.7, NAV_GoldenHour 1.4,
    NAV_Night 0.3, NAV_Overcast 0. The main menu's Global Volume now uses NAV_GoldenHour (set by MenuDioramaSetup).
-   **Campfire light**: `Presentation/Lighting/FireFlicker.cs` on Campfire/FireLight - intensity, colour and range
    flicker on layered Perlin noise, the light wanders ~6 cm so its soft shadows sway; shadows only while the main
    camera is within 35 m (checked twice a second) to keep several campfires cheap. URP PC asset already supports
    additional-light shadows (2048 atlas).
-   Menu diorama: the campfire sat 0.2 m into the ground (its pivot is above its base) - raised; the two
    LooseBranch pickups by the fire removed (they read as red sticks).
-   Not measured yet: the cost of the shafts and of campfire point-light shadows in the game world (perf work is
    paused by the developer). The fire's shadows are subtle in the menu's sunset light - they show at dusk/night.

### v0.1 --- 2026-11-14 (In-game check of shafts and campfire; console clean-up)

-   Checked in the game world (WorldGenTest Play Mode, 19:00 and 23:30): sun shafts cut through the spruces at
    sunset (golden-hour volume weight 0.32 -> shafts 0.92); at night a campfire's light lights the ground round it
    and grass/stones cast its shadows. Test world deleted.
-   Menu diorama: placed copies also lose their colliders (the menu needs no physics) - this removed the
    "Couldn't create a Convex Mesh ... SM_Rocks_03" warning there.
-   `ThirdPersonCameraController`: `layerCullSpherical` is only set under the built-in renderer - under URP it did
    nothing and logged "You can use Camera.layerCullSpherical only with the built-in renderer" on every apply.
-   Console otherwise: Unity's own "Token Exchange failed" / CrashReporter asserts (editor services, not the project)
    and the known "7 of 15 shipwreck points of interest found no valid spot" warning.
-   Tech debt: `Prefabs/World/SM_Rocks_03` has a convex MeshCollider over a 1438-triangle mesh (no Rigidbody) - Unity
    falls back to a partial 256-poly hull and warns in the game too. Needs a simple collider (box/capsule or a
    low-poly hull); not changed now because LeshyBoss calls ClosestPoint on hit colliders, which needs convex.

### v0.1 --- 2026-11-14 (Demo build check)

-   Demo build (DemoConfig on for the build only, reset to off after) `Builds/SmokeTest/NAV.exe`, Release, 397 MB,
    12.5 min (shader variants after the new SunShafts shader), 0 errors.
-   `BuildSmokeTest` got `-navSmokeShots <dir>`: screenshots of the main menu, of 19:00 looking into the sun and of a
    campfire at 23:30 (new-world run). Both runs, new world and `-navSmokeLoad`, finished with **0 fails**: world in
    3.9 s, hammer/workbench under a roof/stone axe and pickaxe crafted, eating, death -> gravestone, respawn, save;
    load brought back 2 pieces, the gravestone with 9 stacks and the inventory.
-   In the build: menu over the 3D diorama with sun shafts, multiplayer hidden (demo); in-game shafts at sunset;
    campfire at night lights the ground, stones/posts cast flickering soft shadows (light 1.84, FireFlicker on).
-   Frame times are vsync-bound (the developer's settings.json: VSync on, fullscreen window 1920x1080, Ultra -
    the `-screen-*` arguments are overridden by GameSettings): ~91-105 fps, p99 12-20 ms. Still there: ~2.2 s first
    frame after load, 50-80 ms hitch about every 3 s at 30 m/s (perf work paused).
-   Menu: the left shade is now 20 bands (was 8 - the steps showed as stripes at 1080p).
-   Seen, not fixed: the sunset shot's camera ended inside a spruce crown at the spawn (test framing only); the
    flame mesh reads pale beige at night; loose branches on the ground look like red crayons.

### v0.1 --- 2026-11-14 (World generation v15, wind-driven water, spawn safety, branches/flame, pack scenes)

-   **World generation v15** (developer: "too smooth - transitions between biomes and heights aren't real"):
    `HybridWorldShape.Hills` - a middle scale between the continent swell and the walking bumps: warped hills ~340 m
    across, up to 40 m (Ruggedness noise: calm regions 60 %, rugged ones full, sharper/ridged and stepped into 5 m
    ledges at 35 %); zero below 4 m above the sea (beaches, swamps unchanged). Local relief no longer jumps with the
    biome (amplitude from ruggedness 0.55..1 x biome 0.6..1; it was a step at every biome border and near-flat plains).
    Height rules (mountains 95 m+, snow peaks, swamps) read the height **without** hills - a hilltop doesn't become
    mountains. Climate borders get a fine fractal wobble (240 m noise) and follow the terrain (TerrainClimateInfluence,
    measured from HillMean so shares stay put); copse edges are ragged (MixEdgeJitter) and copses take the hills
    (MixTerrainInfluence). Biome shares over 5 seeds: plains 7800 vs 7791, forest 2734 vs 2759, mountains equal.
    All numbers in HybridWorldSettings ("Hills", "Cliffs", climate fields).
-   **Cliffs**: TerrainTiles blends `Art/Terrain/CliffLayer` (rock copied out of the Fantasy Skybox demo textures,
    tinted grey) over any biome's ground where the slope is 33..44 degrees; grass thins/vanishes there; trees,
    nodes and decor don't spawn steeper than ~34 degrees (`WorldGenerator.TooSteep`). >45 degree ground went from 1.2 %
    to ~2.4 % of land.
-   `SaveSystem.WorldGenerationVersion = 15`, **frozen for the demo** (comment there). v14 worlds load with new terrain.
-   **Spawn safety** (found while checking): in ~1 world of 5 cold mountains began 25 m from the start. New
    `WorldGenerator._spawnSafeRadius` (250 m): no cold biome / height biome within it (36 shape samples after the
    flatness check). 25 seeds: spawn always found, worst search ~1.1 s; nearest forest (Leshy can come) avg 68 m.
-   **Wind-driven water**: `WeatherDefinition.Wind` (Clear 0.35, Rain 0.6, Heavy rain 0.85, Thunderstorm 1.25),
    `NAV.Core.WorldWind` (strength + direction, set by OceanSurface: weather wind with gusts, direction wandering
    +-70 degrees round the prevailing 70 degrees over ~6 min). WaveField: 8 waves 45 degrees apart; SetWind weights
    each by how it lines up with the wind (against: 12 %), stronger wind = sharper crests; intensity = sea state x
    0.55..1.35 by wind. Depth: a wave needs ~half its length of water (shallows 12 %), deep water (15..50 m) +35 %.
    OceanSurface keeps a 2 km depth map round the camera (worker thread from the world shape) -> texture for the
    shader (`_NAVSeaDepth`) and DepthAt for WaveField, so boats/swimming ride the same waves. Measured in a storm: wave
    range 0.7 m at 1 m depth, 1.8 m at 6 m, ~3.4 m from 15 m. Shader global arrays renamed `_NAVWaveDirs8/_NAVWaveAmps8`
    (Unity locks a global array's length at first set - an open editor kept the old 4) and k <= 0 guarded.
-   Water no longer glows at night (day-baked reflection probe faded out with the ambient light).
-   Campfire flame: Fire/FireCore materials HDR (2.4,1.05,0 / 2.6,1.8,0.35) - the night grading (blue filter,
    -30 saturation) turned the flame beige; now it glows warm and blooms by day.
-   LooseBranch: Stick_3 (forked) x1.6 in Workbench_material brown (was Broken log_1 in the pack's orange palette - read
    as a red crayon). Wood drop (`Prefabs/Item/Broken log_1`): Small Log_3 firewood bundle x2, brown, BoxCollider.
-   Icons: all 231 items have their own icon (no shared/placeholder) - nothing to render.
-   35 pack demo scenes + 4 lighting folders deleted after a dependency check (build scenes + all of NAV/Settings/
    Resources: none used). Pack prefabs/materials untouched.
-   Tech debt: hide icon could be clearer; `HillMean` is a measured constant - re-measure if hill settings change
    (after the demo); spawn search worst case ~1 s on load.

### v0.1 --- 2026-11-14 (Footsteps, stamina, crouch, swimming, unarmed block, horizon fog)

-   **Footsteps** (developer: out of step when running, too loud): `FootstepAudio` now finds the heel strike from
    each foot's own recent lowest/highest point (up above half its stride range, step when back within 20 %), at
    most one step per 0.12 s - checked sprinting: alternating L/R every ~0.27 s. Volumes 0.45/0.6/0.75 -> 0.22/0.3/0.4
    (walk/sprint/landing), x0.45 while crouching (scene values set too).
-   **Sprint stamina** halved: DefaultPlayerStaminaStats sprint drain 20 -> 10/s.
-   **Crouch - hold Ctrl** (the actions asset's existing Crouch action, keyboard C -> leftCtrl): `PlayerInputHandler.
    CrouchHeld`, `PlayerMotor.IsCrouching` (held and not sprinting; never in water), speed x0.5, `IStealthTarget.
    Visibility` 0.5 -> `Creature.CanSee` notices a crouching player at half its Detection Radius / Always Notice
    Distance. Animation: Unity's humanoid crouch clips shipped in Photon's demo assets, copied to
    Animations/Player/Movement, 2D blend "Crouch" on the Base Layer (bool Crouching). Checked in Play Mode: state
    Crouch, 1 m/s.
-   **Swimming**: `PlayerStamina.TickSwim` (new stats: 3/s swimming, 1/s afloat, no regeneration in deep water);
    `PlayerDrowning` (on the Player in WorldGenTest): out of stamina in deep water = 6 damage every second, HUD prompt
    "Drowning! Get out of the water" (RU added) - checked: the player drowned and respawned. Animations authored from
    muscle curves (no humanoid swim clip in the project - SUIMONO's are legacy): SwimTread (upright, sculling,
    cycling legs), SwimStroke (tilted 38 degrees, breaststroke, frog kick), "Swim" 1D blend by MoveY entered from Any
    State (bool Swimming); weapon stances (Upper Body layer) fade out in water.
-   **Block - unarmed only** (the developer will add the weapon blocks): Brawler's Guard Idle as BlockUnarmed, an
    Upper Body state entered while Blocking (PlayerCombat.IsBlocking) with HoldStyle 0. Weapon block poses were
    generated (arm-muscle fitting to hand/weapon targets) and then removed at the developer's request.
    `Editor/PlayerMovementAnimatorSetup` (NAV > Animation > Setup Crouch, Swim and Block) builds the clips and the
    Base Layer states; `PlayerCombatAnimatorSetup` calls its AddBlockStates when rebuilding the Upper Body layer.
-   **Fog matches the sky** (developer's screenshot: grey-blue hills against a pale sky): AtmosphereFog's horizon
    sampler looked 4 degrees up with a 20 degree view - half of it was the skybox's dark lower hemisphere. Now its
    bottom edge sits on the horizon and only the three rows nearest it count (weighted); Horizon Match 0.85 -> 0.95.
    Checked at 13:00 and 19:30: distant hills fade into the horizon colour.
-   Note: re-running Setup Player Combat Layers re-bakes the bow clips much smaller and Unity re-saved
    FurnaceFire_material without _EMISSION - both reverted from git; watch for that when re-running the setup.

### v0.1 --- 2026-11-16 (Concept look: valley mist, warm morning, lush forest floor)

Developer's concept art (a warm, hazy 08:00 forest edge over a misty river valley, lush undergrowth): "растительность,
свет и атмосфера". Before/after screenshots at 08:00 on the same spots: `Screenshots/polish_before/look_*_0800.jpg`,
`Screenshots/polish_after/look6_a.jpg` (final, brown floor), `look3_*.jpg` (same look; look4/look5 show the rejected grassy floor). Everything is re-applied by **NAV > Visual > Apply
Concept Look** (`Editor/ConceptLookSetup.cs`, re-runnable, sets values):
-   **Valley mist** (new): `Presentation/Lighting/ValleyMistFeature` (URP renderer feature on PC_Renderer, after the
    transparents) + `ValleyMistVolume` + `Shaders/ValleyMist.shader` - screen-space exponential height fog from the depth:
    dense at sea level, thinning upwards (falloff 14 m), nothing in the first 30 m from the camera, max 80 %. Lakes (no
    depth from the water: the ray reaches the bed), low valleys and the far hills sit in it. Its settings are on
    **NAV_GoldenHour** only, so it comes and goes with the morning/evening grade.
-   **Morning golden look**: `DayNightGrading._morningGoldenSpan` 4.5 h (new): after sunrise the golden-hour profile fades
    over 4.5 h instead of 1.4 h - weight ~0.58 at 08:00 (was 0). Evening unchanged.
-   **Morning ambient** (DefaultTimeOfDaySettings): the sunrise ambient keys brighter/warmer, the cool full-day ambient
    from ~10:00 (was ~08:40) - 08:00 shadows read warm and open, not near black.
-   **Haze**: AtmosphereFog morning haze 0.006 -> 0.01, lasting 4.5 h (was 3) - WorldGenTest saved.
-   **Day grade** (NAV_Day): contrast 12 -> 7, saturation -4 -> -6.
-   **Vegetation**: Forest grass 0.45 -> 1, flowers 0.02 -> 0.07, ferns 0.3/6 m -> 0.6/4 m, + dandelions and plantain
    (new decor entries at the end of the list: existing scatter unchanged); Birch Grove grass 0.9/flowers 0.18; Plains grass
    0.8/flowers 0.1. Decor/grass are not saved, resource node ids untouched, world generation v15 untouched.
-   **Forest floor: unchanged.** A grassy floor (the UNS grass texture tinted olive) was tried and the developer turned it
    down the same evening - `ForestLayer` restored from git (NSK2 ground03, remap 0.85/0.95/0.7, tile 4 m); the step was
    removed from ConceptLookSetup and VegetationSetup notes not to bring it back.
Checked in the editor (Play Mode captures at 08:00, 13:00, 19:00): mist over the lowlands and lake, distant hills fade,
denser undergrowth, noon/dusk not broken. **Not checked:** a build, frame times (more grass instances in the forest + one
fullscreen pass while the mist is on; perf work is paused), night. Still needs art, not code: the hero's shirt/hair, berry
bushes, a village/church, more detailed spruces.

### v0.1 --- 2026-11-16 (Rocks lie on slopes; creatures tilt with the ground)

Developer: boulders float on slopes; animals and enemies stay level even climbing a slope.
-   **Rocks** (`WorldGenerator.Chunks`: `LiesOnGround`, `SettleOnSlope`): pickaxe nodes (ResourceNode.Surface Stone - rock,
    flint, copper/silver/bog iron/black ore) and rock/stone/log scenery are tilted to the ground normal (central differences
    over 1 m, their yaw kept) and pushed 0.12 m into the ground (scenery 0.04 m). Pickups (loose stones/branches) are left
    alone; trees, bushes, stumps and plants stay upright. Placement is done in PlaceNodes, so the real node, its leftover and
    its impostor agree; ids, saves and world generation v15 are unchanged.
-   **Creatures** (`CreatureAnimator` - wolf, deer, bog lurker, snow leopard, volkolak): the model pitches with the ground under
    its front and back feet and rolls with half the side slope (`TickGroundTilt`: four short down-rays, own colliders and
    physics bodies skipped; max 30 deg, eased at 8/s); the attack lunge is applied on top. Network copies do the same. The
    Leshy has his own foot IK (LegGrounding) and is not affected.
-   **Creatures walked on air** (developer: "чтоб они не летали а прям ходили по земле"): the NavMesh lies above the terrain,
    and agents (base offset 0) walked on it - measured in Play Mode: root 0.05-0.31 m above the terrain, ~0.2 m on average.
    `CreatureAnimator` now also lowers the model to the ground under the body's middle (`_groundDrop`, max 0.6 m, eased
    at 15/s; the lunge is applied on top). The root, its hit volume and the NavMesh are unchanged. Measured after: model
    -0.004..+0.004 m from the terrain standing and walking (16 creatures), at most 0.009 m running 2.5-3 m/s, while the
    roots were 0.04-0.29 m up.
Checked in Play Mode with captures (`Screenshots/slope_fix/`): SM_Rocks_03 / silver ore / copper ore on mountain and forest
slopes sit flush; a snow leopard on a ~30 deg slope and a wolf running downhill follow the ground. Not checked: a build,
cost with many creatures (4 raycasts each per frame), the tilt over buildings/rocks a creature walks across.

### v0.1 --- 2026-11-17 (Character creation at the menu campfire; characters carry their things between worlds)

Developer: "при нажатии на кнопку Играть камера подъезжает к костру и пользователю даётся возможность создать своего
персонажа ... созданного персонажа можно использовать во всех мирах игрока как профиль", Valheim-style - the character
carries the inventory between worlds. Female body, haircuts and beards have no models yet (the developer decides where they
come from - plan in `CHARACTER_CREATION_PLAN.md`), so for now there is one male body without hair and only the skin tone
can be chosen; the other choices appear on their own once the catalog has entries.
-   **Profiles** (`Core/Characters`): `CharacterProfile` (id, name, look, `CharacterStateSaveData` = inventory, held/worn,
    food, health, discovered items, station levels), `CharacterProfileStore` - one JSON per character in
    `LocalLow/FakeStudios/NAV/Characters/` (next to `Saves/`), `selected.txt` = last picked, `Current` carries the pick into
    the game scene. Crash-safe writes shared with world saves (`Core/Save/SafeFileWriter`, SaveSystem now uses it too).
-   **Saves** (`SaveSystem.FormatVersion` 2): the world keeps `CharacterId` (last character, for the title screen's Load) and
    `CharacterPlaces` (each character's last position). `SaveManager`: with a character, the things are applied from and
    saved into the profile (also as an online guest - only the world isn't saved then), a character new to a world starts at
    its spawn point. A world that holds the player's things itself (saves from before profiles, or WorldGenTest started
    directly in the editor - that still works without a character, as before) gives them to an **"Old Belongings" stone**
    (`Gravestone.OldBelongings`, saved in `GravestoneSaveData`) next to where its player stood the first time a character
    enters it; recipes known there join the character's. Nothing is lost or copied. Station levels are recipe knowledge, so
    they moved to the character too.
-   **Look** (`Presentation/Character`): `CharacterAppearanceCatalog` (`Resources/CharacterAppearanceCatalog.asset`: bodies,
    7 skin tones, 8 hair colours, hair/beard lists - empty), `CharacterAppearanceView` on `Player/Hero` (WorldGenTest, applies
    the picked character), on NetworkPlayer's hero and on the menu hero. Skin tone: `Shaders/SkinTint.shader` tints the
    masked skin of the base map into a render texture set as `_BaseMap` by a MaterialPropertyBlock (`Hero_Body.mat` is not
    touched); the mask `Hero/Textures/Hero_SkinMask.png` = everything above the belt (from the T-pose height of each texel),
    so trousers, belt, wraps and shoes keep their colour. Hair/beard models hang on the head bone in the hair colour.
-   **Menu**: Play -> the camera glides (1.8 s, smootherstep, `MenuCameraDrift.MoveToCampfire`) to the campfire, where
    `MenuCharacterCorner/MenuHero` stands behind the fire on its right (developer's correction: "за костром справа, а не
    перед ним", camera close - "камера должна подходить поближе") -> pick a character with < > (or New Character: name +
    skin swatches; Delete through the confirm dialog; drag on the free screen turns the hero) -> Start -> **Choose a World**
    (the saves + New World; straight to Create World when there are none) -> the game. The title screen's Load shows each
    world's last character and plays it with that one (or the last picked; with no characters at all the campfire comes
    first). `CharacterMenuController` (UI), panels in `MainMenuPanel.uxml/.uss`; while at the campfire the world windows sit
    on the left too.
-   **Multiplayer**: the owner publishes the look as the `look` player property (`NetworkSession.AppearanceKey`),
    `NetworkAvatar` applies it. Not tested (multiplayer is hidden in the demo).
-   **Editor**: NAV > Character > Bake Hero Skin Mask / Build Character Catalog / Add Appearance To Heroes / Build Menu
    Character Corner (all re-runnable; the corner is its own root, so NAV > UI > Build Main Menu Diorama doesn't remove it;
    the camera spot is `CharacterSetup.CampfireCameraSpot`, or move `MenuCamera_Campfire` in the scene by hand). Strings
    collected, RU filled in.
Checked in editor Play Mode with captures: the glide, the creation screen (RU), skin tones on the menu hero (pale..dark,
trousers unchanged), create -> select -> Start -> Create World -> in the game the hero has the tone and an empty inventory;
items saved into the character file, the world save keeps only the place; an old-format save (FormatVersion 1, items in
Player) loaded from the title screen with the character -> his own items in hand, the old items in the Old Belongings stone
1.6 m away, re-saved as format 2 without them; the same character in the first world again -> same items, back at his place
there. Test data left: saves `8c6cc54a-db79-42e2-adc7-f425451a53cd` ("Char Test A") and
`9b6b2e87-639f-4e27-999a-4a3847b0476f` ("Old World Test"), character `7bddaeb2-...` ("Dobrynya"); `Assets/Screenshots/`
(one capture) can be deleted. **Not checked:** a build, multiplayer, death -> gravestone with a character, gamepad/keyboard
navigation of the new panels.

### v0.1 --- 2026-11-17 (Gravestone stays where the player died; floats on water)

Developer: "Сделай что б гроб всегда стоял на месте смерти, а если игрок умирает в воде, то он остается на плаву на воде".
-   `PlayerDeath.SpawnGravestone`: the stone stands exactly at the death point (the old 1 m step forward and the
    `_gravestoneOffset` field are gone), on the ground under it - `Gravestone.GroundBelow` (first solid, non-trigger
    collider below, skipping the dying player, ragdolls, other stones and water), so a fatal fall or drowning no longer
    leaves it hanging in the air or mid-water. Faces where the player looked (yaw only).
-   `Gravestone`: excludes the `Ragdoll` layer from its colliders (`Collider.excludeLayers`), so the body that falls on the
    spot passes through the stone instead of being thrown off it. Where water could cover its spot (`WaterBody`) it follows
    the surface every frame, waves included: floats with its bottom `Float Draft` (0.35 m) under the surface and rocks
    (`Rock Degrees`, 4°); in water too shallow to lift it, it stands on the bottom. Stones far above water don't update.
-   Save: `GravestoneSaveData.Position/Rotation` are now the stone's resting place (`RestingPosition` - on the ground or
    the sea bottom), not its bobbing pose; `Restore` treats the saved position as standing on its bottom, so a stone in the
    sea floats again after loading, and older saves (stones saved standing) load unchanged. The Old Belongings stone gets
    the same floating. No format change.
Checked in editor Play Mode (WorldGenTest, captures in `Temp/Shots/grave_*.png`): death on land -> stone on the ground at
0 m from the death point, the ragdoll lies beside it untouched; death swimming in the sea (bottom -4 m) -> stone afloat
(centre +0.38, rocking), restored from its saved place -> afloat again. Console without new errors. **Not checked:** death
inside a building (should land on the floor), a gravestone in a river/lake `WaterBody` with its own bounds.

### v0.1 --- 2026-11-17 (The dead character's name above the gravestone)

Developer: "сделай чтоб над ним писался ник (имя персонажа) который умер. Чтоб можно было издалека заметить".
-   `Gravestone.OwnerName` (+ `OwnerNameChanged`): `PlayerDeath` sets it to the current character's name
    (`CharacterProfileStore.Current`; without a character - WorldGenTest started directly - "Wanderer"/"Странник").
    Saved as `GravestoneSaveData.OwnerName` (older saves: empty -> no name). The Old Belongings stone has none.
-   `Presentation/Character/GravestoneNameLabel` (on `Prefabs/Player/Gravestone.prefab`, Font = `Art/Fonts/Kurale-Regular`,
    Text Shader = `Shaders/WorldText.shader` "NAV/WorldText"): as in Valheim - a 3D text in gold with a dark shadow standing
    0.25 m above the stone, letters 0.22 m tall, so it shrinks with distance like the stone; turned to the camera, upright
    while the stone rocks on water. Only up close: fully visible to 15 m, fades out by 20 m. Trees, hills and walls hide it -
    the font's own "GUI/Text Shader" draws over everything, so the text uses NAV/WorldText (unlit, font alpha x vertex
    colour, ZTest LEqual) through a runtime material (refreshed on Font.textureRebuilt).
    First version (same day) was a screen-space label seen from 300 m over everything - the developer: "надпись не должна
    увеличиваться ... не должно быть видно издалека (того же размера как и надгробие) как в Valheim" - replaced.
Checked in editor Play Mode (WorldGenTest, `Temp/Shots/grave_name3d_near.png`, `grave_name3d_12m_b.png`,
`grave_name3d_occluded3.png`): the name above the stone at 5 m, small at 12 m, off at 25 m, hidden by a wall and by tree
branches; the name goes into the save data and comes back on restore. Console without new errors. **Not checked:** the
label over a floating stone, a build (the shader is referenced by the prefab, so it is included).

### v0.1 --- 2026-11-17 (Demo build 1.2.4.a)

Developer: "сделай сборку демо версии и собери её в архив и после этого сохрани проект".
-   `PlayerSettings.bundleVersion` 1.2.3.a -> **1.2.4.a** (developer's choice). DemoConfig on for the build only, reset to
    off after (checked in the .asset). `Builds/NAV_v1.2.4.a_Demo/NAV.exe` (MainMenu + WorldGenTest, Win64, Release):
    succeeded, 0 errors, 43 warnings, 407 MB. `Builds/NAV_v1.2.4.a_Demo.zip` (120 MB, 201 files, without
    `NAV_BurstDebugInformation_DoNotShip`, files at the archive root like 1.2.3.a). Contains the character creation at the
    campfire, the gravestone at the death spot / floating on water, the name above the gravestone.
-   Smoke test (`-navSmokeTest`, 1280x720, GTX 1660): new world **0 fails** - world in 4.6 s, ~84-94 fps, crafting,
    workbench under a roof, eating, death -> gravestone with 11 stacks, respawn, save; menu shot shows v1.2.4.a, the hero
    by the campfire, no multiplayer button. Load run (`-navSmokeLoad`): 2 pieces and the gravestone with 11 stacks back,
    **1 fail "inventory not restored"** - a test gap, not a game bug: since character profiles the inventory lives in the
    character file (the marker flint is there), but BuildSmokeTest loads through `StartLoadingGameScene` directly, skipping
    `MainMenuUIController.LoadWorld`, so no character is picked. To fix in BuildSmokeTest: pick the world's character
    (`CharacterProfileStore.Current`) before loading.
-   Test data from the smoke runs: save `c39edf61-d3f1-4786-a6e8-0fb30f5c7d94` ("SmokeTest"); the test character
    "Dobrynya" got the smoke run's things. Project saved (scenes, assets, File > Save Project). Not committed.
-   `Assets/NAV/Art/Fonts/Kurale SDF.asset` (TMP dynamic atlas) changed again during the build; it already had
    uncommitted changes before, so it was left as is.

### v0.1 --- 2026-11-17 (Main menu: the valley mist no longer hides the forest)

Developer: "почему в главном меню очень сильный задний туман, он перекрывает почти весь лес на заднем плане".
-   Cause: the menu's global Volume uses `NAV_GoldenHour`, which carries the ValleyMist (base height = sea level, density
    0.025, start 30 m, max 80 %). In the game the ground is mostly 20-80 m above the sea, so the mist only fills low
    valleys - but the menu diorama is built at sea level, so the clearing stood in the thickest mist: ~50 % at 60 m,
    80 % from 100 m. The scene fog (ExpSquared 0.0042) is weak and not the problem.
-   Fix (developer's choice of three captured variants: now / mist 20 m lower / mist off): a menu-only override - global
    Volume `MenuMist` (priority 10) in MainMenu with the new profile `Settings/PostProcess/NAV_MenuMist.asset`, which
    overrides only ValleyMist Base Height = **-20 m**. The clearing is like a hillside in the game, the forest behind reads
    as silhouettes, the lake (-12.5 m) still sits in the mist. `NAV_GoldenHour` and the game are unchanged.
-   `Editor/MenuDioramaSetup`: NAV > UI > Build Main Menu Diorama now also sets up `MenuMist` (and picks the golden-hour
    Volume by name, not "any Volume"); new NAV > UI > **Set Up Menu Mist** adds/updates only the override without
    rebuilding the diorama (`MenuMistBaseHeight` in the script).
Checked in editor Play Mode (`Temp/Shots/menu_mist_now.png`, `menu_mist_base-20.png`, `menu_mist_off.png`,
`menu_mist_fixed.png`): the stack gives base -20, the forest behind the clearing is visible. Console clean. Not in a build
yet (the 1.2.4.a demo build was made before this change).

### v0.1 --- 2026-11-17 (Demo build 1.2.4.a, rebuilt with the menu mist fix)

Developer: "сделай сборку демо версии и сохрани проект". Same version **1.2.4.a**; `Builds/NAV_v1.2.4.a_Demo/` and
`Builds/NAV_v1.2.4.a_Demo.zip` replaced (the earlier build of the day lacked the menu mist fix). DemoConfig on for the
build only, off again after. Build: succeeded, 0 errors, 0 warnings, 407 MB. Zip: 120 MB, 201 files, without
`NAV_BurstDebugInformation_DoNotShip`. Smoke test (new world, 1280x720): **0 fails** - world in 4.5 s, crafting,
workbench under a roof, eating, death -> gravestone with 9 stacks, respawn, save, campfire at night; the menu shot shows
the forest behind the clearing (MenuMist), v1.2.4.a, no multiplayer button. Test save left: `b20dc27d-164e-47e4-8a48-cc189b68864f`
("SmokeTest"). Project saved. Not committed.

### v0.1 --- 2026-11-18 (Fire, wind and GPU grass packs; tanning rack / flint; hint card over windows)

Developer added three packs ("проверь проект я добавил 3 ассета ... выполни интеграцию"); choices were asked one by one.
Visual/audio audit of the demo against the concept art: `ProjectTitle/Reports/NAV_Demo_Visual_Audio_Audit_2026-11-18.html`.
-   **Campfire fire** (VFXPACK_FIRE_WALLCOEUR, cartoon fire; developer: campfire in game + menu only): the pack's
    materials use built-in Mobile/Particles shaders that URP can't draw - NAV keeps URP Particles/Unlit copies in
    `Art/VFX/Fire` (pack untouched). `Prefabs/VFX/CampfireFire.prefab` = VFX_Fire (x1.25) + a soft smoke column that
    leans with WorldWind (`Presentation/Lighting/SmokeWindDrift`). `Campfire.prefab` lost the mesh flame
    (Flame/FlameCore); FireLight, crackle and spit unchanged; the MainMenu diorama copy patched too.
    **NAV > Visual > Set Up Campfire Fire** (`Editor/FireVfxSetup.cs`, re-runnable). `PlayerBuilding`: particle
    systems on the build ghost are stopped and hidden, and neither the ghost material nor the demolish tint touches
    particle renderers.
-   **Wind** (Vefects Wind VFX URP; developer: all effects, replace the wind sound): `Presentation/Weather/WindEffects`
    (scene object "WindEffects" in WorldGenTest) - leaves in forest/dense forest/birch grove, petals and grass blades over
    plains/groves (dry weather), dust motes by day under a clear sky, streaks and trails from wind 0.6+; each follows the
    camera, turned along `WorldWind.Direction`, emission (rate and bursts) by strength/biome/daylight/rain, particle
    speed with the wind. Sound: `AmbienceController` plays the pack's two environmental loops by `WorldWind.Strength`
    instead of the biomes' Nature-Essentials wind (biome Wind Volume still weights it). The pack's loops are mastered
    ~25 dB louder (-15.9 vs -41.1 dBFS RMS) - after "очень громкий" twice the levels are 0.02 (ordinary biomes, about
    the old wind) and 0.05 for Mountains/SnowPeaks (`_highWindBiomes`, the developer's 20 % / 50 % ratio). Loops
    imported as streamed Vorbis. **NAV > Visual > Set Up Wind Effects** (`Editor/WindEffectsSetup.cs`).
-   **GPU grass** (Aletuno Procedural Grass GPU; developer: adapter, pilot on plains, "Meadow" look). The pack draws on
    its own baked mesh tiles; `World/Generation/Grass/GpuGrassRenderer` feeds its compute shaders and Grass shader from
    the generated world: 32 m patches around the camera (one built per frame, nearest first), points on a jittered grid
    with a stable hash from `TerrainTiles.GpuGrassAt` (the profile's biomes write a density per ground cell instead of
    terrain detail grass; flowers stay), a 33x33 float height texture per patch (world heights, so the pack's shaders are
    unchanged), islands of tall grass by noise (second clump), wind from WorldWind, the player pushes grass aside.
    `GpuGrassProfile` (ScriptableObjects/World/GpuGrassProfile.asset: Plains + BirchGrove, spacing 0.25 m, density x2,
    75 m) is assigned in DefaultWorldGenerationSettings (`_gpuGrass`; empty = old grass everywhere; off without compute
    shaders). NAV copies of the pack's demo assets in `Art/Grass` and `ScriptableObjects/World/GpuGrass` (grass 0.3 m,
    tall 0.55 m, colours matched to the plains ground texture after "не сильно выделялась ... менее редкой ... очень
    высокая"). **NAV > Visual > Set Up GPU Grass** (`Editor/GpuGrassSetup.cs`). Measured in the editor: ~1.7 M blades in
    range, frame 10-12 ms either way (GPU culled). World generation v15, node ids and saves unchanged.
    Pack patches for player builds (editor API in runtime scripts) - see Technical Debt.
-   **Tanning Rack missing from the hammer menu** (developer: the hints ask for it, it never appears): it costs 8 wood +
    1 **flint**, and pieces show once every cost item has been held - but flint came only from Flint Deposits, which
    need a pickaxe, which needs the Leshy's heartwood, while the hints put the rack before the Leshy. Fix (developer:
    flint lying on the ground with a small chance): `Gameplay/Items/LooseItemVariant` on `Prefabs/World/LooseStone` -
    ~15 % of loose stones are a flint (stable hash of the position; the spawn list and node ids are untouched).
    Also the **hint card covered the build menu's top rows** (sorting order 5, same corner): `HintsUI` now fades the
    card out while any window is open (`PlayerInputHandler.MenuOpen`, class `hint-card--covered`).
-   **Mined flint fell under the ground** (developer): `ResourceNode.SpawnDrops` put drops at pivot + 0.5 m a metre to
    the side - with rocks sunk into slopes (2026-11-16) that was often inside the hill or the rock. Drops now start
    0.3 m above the highest static surface under them (ground or the rock itself); `ItemPickup.SpawnInWorld` gives
    thrown items continuous-speculative collision.
Checked in editor Play Mode: fire in the menu (close-up), GPU grass on plains (three styles compared, then tuned),
wind effects levels by biome, the build menu with the hint card hidden and the Tanning Rack visible.
Then: 15 of 68 loose stones near the start were flint (nearest 3 m from spawn); 6 forced Flint Deposit drops - 7 items,
all on the ground (-0.04..+0.44 m). Console clean.
**Not checked:** a player build; wind sound by ear after the second cut. The packs' demo folders (no NAV asset uses them,
checked) are still in the project - the developer deletes them by hand: `Assets/ProceduralGrass/Demos`,
`Assets/TerrainTessellationTools/Demos`, `Assets/Vefects/Wind VFX URP/Demo`, `Assets/Vefects/Wind VFX URP/_ Extra`,
`Assets/VFXPACK_FIRE_WALLCOEUR/FireVFX.unity` + `FireScene_Volume.asset`.

### v0.1 --- 2026-11-18 (GPU grass in the fog; no glare far away; no edge line)

Developer: "гпу трава на дальних дистанциях не становиться мене видимой (из-за тумана) она сильно отсвечивает".
Three causes in the pack's Grass shader: no scene fog (AtmosphereFog's RenderSettings ExpSquared fog needs
`multi_compile_fog` + `MixFog`); past 40-80 m the blades take the ground's normal (`_BlendSurfaceNormalDist*`) and,
smoothness 0.4 with specular highlights on, mirrored the sun; and the grass simply stopped at the draw distance.
-   `Shaders/NAVGpuGrass.shader` ("NAV/GpuGrass") - NAV copy of the pack shader, changes marked `NAV:`: scene fog on every
    output path; smoothness and the extra specular fade out between `_SpecFadeStart` 12 m and `_SpecFadeEnd` 35 m;
    blades sink into the ground over the last 30 % of the draw distance (`_FadeStart`/`_FadeEnd`, set per patch by
    `GpuGrassRenderer` from the profile: 52.5 -> 73 m at the 75 m draw distance). The pack shader is untouched.
-   `Art/Grass/NAV_GpuGrass.mat` uses it; `Editor/GpuGrassSetup` puts it back on re-runs (`UseNavShader`).
Checked in editor Play Mode (seed 411667802, `Temp/Shots/grassfog_old.png` / `grassfog_new.png` at 08:00 from the forest
edge, `grassfog_new_1300.png`): the far slopes fade into the haze instead of a bright slab, no line where the grass
ends. Shader compiles (6 truncation warnings from the pack's own code). Not checked: a build.

### v0.1 --- 2026-11-18 (Report plan step 1-2: biome borders, olive meadow ground, warm morning sky, mossy rocks)

Developer: "давай тогда следовать по плану" (the demo visual/audio report). Hero look (V2) and music (A1) deferred by
the developer - recorded in DEVELOPMENT_ROADMAP (Final Visuals).
-   **V5 soft biome borders** (`TerrainTiles.ComputeGround`): the ground layers were one per 2 m cell, so the forest's
    brown floor stopped dead at the meadow. Each layer's share is now a box blur over ±4 cells (±8 m, two separable
    passes with running sums - `BlurMargin`), with a margin sampled from the world shape so tile edges don't seam;
    cliffs blend on top as before. The GPU grass thins towards a non-GPU biome (`TileData.GpuGrassShare`, smoothstep
    0.45..1). Heights, biomes, node ids and world generation v15 untouched - only the ground's paint and grass.
-   **V4 meadow ground**: Plains/Grove terrain layers muted from lime to olive (remap min/max -
    `GpuGrassSetup.TuneMeadowGround`, VegetationSetup uses the same values); GPU grass colours retuned to it. The main
    menu clearing uses the same layers, so it is more olive too.
-   **V6 morning sky**: the painted Sunrise sky now gives way to the Day sky over 6:00-10:00
    (`SkyboxSet._morningExtraHours` = 2.5, was gone by 7:30) and the sky tint keeps a pale warm key at 08:00, neutral
    from 10:30 (`ConceptLookSetup.WarmMorningSky`, part of NAV > Visual > Apply Concept Look).
-   **V3 mossy rocks, olive birches** (NAV > Visual > Set Up Mossy Rocks And Birches, `Editor/RockAndBirchLookSetup`):
    `Shaders/MossyRock.shader` ("NAV/MossyRock": URP lit forward pass with fog/shadows/SH, moss on up-facing faces with a
    world-noise edge and two greens, the rock darker and cooler; shadow/depth/depth-normals passes from URP Lit) on
    `Materials/Environment/NAV_MossyRock.mat`, assigned to Prefabs/World/SM_Rocks_03, LooseStone and the menu diorama's
    boulder (the pack material untouched; stone/flint items stay bare - a flint among mossy stones is easier to spot).
    `BirchLeaves` olive and matt (the crowns are still faceted - model, not colour).
Checked in editor Play Mode (seed 411667802, `Temp/Shots/step1_*`, `step2_*`): no line between forest floor and grove,
olive meadows, pale warm 08:00 sky, dark mossy boulders, olive birches, menu. Console clean. Not checked: a build.

### v0.1 --- 2026-11-18 (Report plan, visuals without new assets: station fires, canopy camera, night, morning mist)

Developer: "Визуал без ассетов".
-   **V1 station fires** (`Editor/FireVfxSetup`, NAV > Visual > Set Up Campfire Fire now does these too):
    `Prefabs/VFX/StationFlame.prefab` / `StationSmoke.prefab` (the campfire fire split in two). Forge: a low flame on
    the coals + chimney smoke (always lit, like its coal light). Bloomery `Working`: mouth flame instead of the mesh drops
    + shaft smoke. Charcoal kiln `Working`: thick smoke over the mound (embers kept). `NAV_FireSmoke` is now URP
    Particles/**Lit** - unlit smoke glowed pale at night.
-   **V10 canopy camera** (`Presentation/Camera/CanopyCameraFade`, added by ThirdPersonCameraController): when the camera
    is inside a tree's crown (ellipsoid 0.82 of its bounds; trees = ResourceNode or LODGroup roots found by their trunk
    colliders within 9 m), the tree renders shadows only until the camera leaves - the screen no longer fills with
    needles. A first version threw NullReferenceException on cached non-trees - fixed.
-   **V11 night**: fireflies in `WindEffects` (built in code, additive `Art/VFX/Night/NAV_Firefly.mat` with a generated
    dot): dry nights over meadows and in forests, ~100 blinking dots around the camera. Moon 0.3 -> 0.42, more silver
    (`ConceptLookSetup.MoonlitNight`).
-   **V13 morning ground mist** in `WindEffects`: 4:30-9:30, dry; puffs emitted by hand on the ground 20-80 m around the
    camera and only where the ground is not above the camera's (they gather in hollows), drifting downwind. Texture: a
    PixelLab fog puff (developer's request; `Art/VFX/Night/MistCloud.png`, softened edge) on `Shaders/SoftMist.shader`
    ("NAV/SoftMist": simple sun+ambient light, scene fog mixed before an alpha blend, soft against the ground, faded near
    the camera) - URP's particle shaders blend premultiplied and fogged the clear corners into pale squares.
-   NavMesh warnings "mesh does not allow read access" (LooseBranch's Stick_3 since 11-14, the flint mesh on loose-stone
    flints): both FBX imported Read/Write (`WindEffectsSetup.ReadableNavMeshSources`).
Checked in editor Play Mode (seed 411667802, `Temp/Shots/step3_*`): forge fire at night, fireflies, no glowing smoke,
camera inside a spruce shows the clearing (the tree's shadow stays), morning mist banks in the valley. Console clean.
Not checked: a build; the canopy fade's pop when a tree vanishes/returns (no fade, by design for now).

### v0.1 --- 2026-11-18 (TENKOKU Dynamic Sky clouds instead of the Perlin cloud layer)

Developer: "добавил набор ассета на динамичное небо. TENKOKU Dynamic Sky ... Убери нынешние облака (те что с шумом
перлина) ... должны работать динамичные облака от ассета TENKOKU". The pack (Assets/TENKOKU - DYNAMIC SKY, v1.2.2,
2019) is built for the built-in pipeline only (its readme: no SRP support; its fog/sun shafts/temporal reprojection are
OnRenderImage effects) and its TenkokuModule runs the whole sky (time, sun, moon, fog). So only its ray-marched cloud dome
is used, driven by NAV's own systems:
-   `Presentation/Lighting/TenkokuClouds` ("TenkokuClouds" in WorldGenTest; NAV > Visual > Set Up Tenkoku Clouds,
    `Editor/TenkokuCloudsSetup`): the pack's TenkokuDome mesh + TENKOKU/cloud_sphere material, the inputs TenkokuModule
    would set - sun/moon direction and colour from RenderSettings.sun (DayNightLighting's sun/moon), ambient, Overcast from
    WeatherSystem (cloud amount, darkness, humidity), drift from WorldWind, Tenkoku's "advanced clouds" sample counts /
    altitudes / noise (quality 0.6 = its default).
-   Rendering: ray-marching at full resolution cost too much, so a sky-only camera renders the skybox at 1/4 resolution
    (`_Tenkoku_SkyTex`, the sky the shader blends its clouds into) and a cloud camera renders skybox + dome (layer 30,
    `Graphics.RenderMesh` to that camera only) at 1/2 resolution; the main camera shows that as its sky through a Skybox
    override with `Shaders/ScreenSky.shader` (NAV/ScreenSky: screen-space sample with a small tent blur that hides the
    cloud shader's dither - Tenkoku hides it with its temporal effect). Measured in the editor: 80 -> 76 fps.
-   Perlin layer off: FS003SkyboxSet's Cloud Noise cleared (DayNightLighting then sets coverage 0; the texture stays).
Checked in editor Play Mode: clouds render and thicken with rain, grain softened, console clean. **Open:** the FS003 painted
skies have clouds painted in, so in clear weather the painted clouds and Tenkoku's mix; menu scene unchanged; not in a build.

### v0.1 --- 2026-11-18 (clean sky under the Tenkoku clouds; clouds bigger and slower)

Developer: "Да, чистое небо" and "сделай их по больше и медленнее, в 4 раза, они очень быстрые".
-   `Art/Sky/Clean/Clean{night,sunrise,day,sunset,overcast}.png` (1024x512): the FS003 panoramas' colours with the
    painted clouds removed (per row a low-luminance percentile, smoothed; upper sky flattened to the row's clear colour;
    night gets fresh stars). `ScriptableObjects/World/CleanSkyboxSet.asset` (a copy of FS003SkyboxSet with these) is
    WorldGenTest's DayNightLighting sky; TenkokuCloudsSetup assigns it too. FS003SkyboxSet stays (no other users).
-   `TenkokuClouds`: `_cloudScale` 8 -> 2 (clouds 4x bigger); `_driftSpeed` 0.0016 -> 0.0001 (the scroll is added after
    the scale, so 4x bigger clouds at the same value would move 4x faster in the sky; 1/16 = 4x slower than before).
Checked in editor Play Mode at 13:00, 19:20, 23:00: clean sky, big clouds, stars at night. Not checked: rain, a build,
the menu scene (still FS003 via its own setup).
Same day, "уменьши скорость облаков ... в 2 раза": `_driftSpeed` 0.0001 -> **0.00005** (script default and scene).

### v0.1 --- 2026-11-18 (Morning mist: 8 cloud shapes; demo build 1.2.5)

Developer: "туманные облака классные но они одинаковые сгенерируй в pixellab еще варианты и добавь их как хаотичный вид",
then "собери Демо билд версии 1.2.5 (к архиву добавлять его не надо)".
-   **Mist variants**: 7 PixelLab fog clouds (128 px, two prompts: torn/elongated and flat drifting patches) in
    `Art/VFX/Night/MistSources/` (MistTorn, MistFlat, MistWisp, MistPuffy, MistSwirl, MistScattered, MistDrift) + the
    original MistCloud -> `Art/VFX/Night/MistClouds.png`, a 4x2 atlas of 256-px tiles (NAV > Visual > **Build Mist Cloud
    Atlas**, `WindEffectsSetup.BuildMistAtlas`: the PixelLab sprites scaled up, lifted 40 % toward white, blurred twice
    premultiplied, faded to clear over the last 20 px of each tile; no mipmaps). `NAV_GroundMist.mat` uses the atlas when it
    exists. `WindEffects._mistSheetTiles` (4x2, set by Set Up Wind Effects; 1x1 = one cloud as before): the GroundMist
    particles get a Texture Sheet Animation with a random start tile held for the whole life.
-   **Player-build compile fix**: the 2026-11-18 `#if UNITY_EDITOR` wrap of the pack's `MeshToTerrainTiles.cs` also hid
    `TextureInfo`, which the runtime `TerrainTessellationTools/.../PropertyBlockTextureSetter.cs` uses - the first build
    failed (CS0246). `TextureInfo` now sits outside the editor-only block (UnityEngine types fully qualified).
-   **Build**: `PlayerSettings.bundleVersion` 1.2.4.a -> **1.2.5** (developer's number). DemoConfig on for the build only,
    off again after (checked in the .asset). `Builds/NAV_v1.2.5_Demo/NAV.exe` (MainMenu + WorldGenTest, Win64, Release):
    succeeded, no errors in the console, 462 MB on disk (includes `NAV_BurstDebugInformation_DoNotShip`). **No archive**
    (developer). Smoke test (`-navSmokeTest`, 1280x720, GTX 1660): **0 fails**, no exceptions in the log - world in 4.1 s,
    166 fps idle / 178 travelling, craft, workbench under a roof, eat, death -> gravestone with 13 stacks, respawn, save,
    sunset and night campfire shots; menu shows v1.2.5 and no multiplayer button. The run played the selected character
    **"Kikai"** (`8257f7f4-...`): his profile now holds the smoke run's state (1 flint, discovered hammer/axe/pickaxe) - his
    state before the run could not be recovered (the .bak is from the same run). Test saves (SmokeTest + four "New World"
    saves from the editor Play Mode checks today, 21:13-21:23) moved out of Saves to the session scratchpad; the
    developer's cb67a350 left.
Checked in editor Play Mode at 06:30: mist puffs of different shapes in the hollows, no squares. Not checked: the mist in
the build by eye (the smoke run's shots are at sunset/night), rain with the Tenkoku clouds.

### v0.1 --- 2026-11-30 (PLANNING ONLY: seasons in the demo, settlements in the full game)

Developer (RU): "обновление планов игры (полный документ) и планов на демо версию" with two new mechanics.
**No code or Unity assets changed - documents only.**

1.  **Seasons** - spring -> summer -> autumn -> winter, 8-10 in-game days each (default 9), smooth blends (foliage
    colour/fall/regrowth, rain and snow building up and fading, light/sky). **In the Steam demo.** The season is
    derived from `WorldClock.Day/Hour` (like the moon phase) - no save-format change, frozen world gen v15 untouched.
    Bosses depend on the season by folklore: **the Leshy hibernates from mid-autumn until spring** - cannot be found
    or provoked in winter; every future boss gets its own window when it is designed (no new boss was invented).
    A Snow weather type is new (none existed).
2.  **Settlements** (MineColonies-inspired) - the player places a **Chief's Seat** in a house -> it becomes the chief's
    house and the settlement centre, a fence appears at the settlement radius; NPC craftsmen found in the world are
    invited, build their own houses **from the player's resources**, then work their trade (lumberjack -> fells nearby
    forest -> brings wood). **Each defeated boss raises the settlement level**: bigger radius, stronger and more skilled
    residents (data tables). **Full game only, not in the demo.**
-   Edited: `GDD_v0.1.md` (header note, §5 Seasons, §13, §19 rewritten, §21 bosses and seasons, §23, §24, §26),
    `STEAM_DEMO_PLAN.md` (decision 2a, new **stage 1b**, Steam page, order), `DEVELOPMENT_ROADMAP_v0.1.md` (Phase 10
    seasons items, Phase 14 boss seasonal window / settlement hook, new **Phase 14b**), `PROGRESSION_TIERS_v0.1.md`
    (section 8).
-   **Consequence to watch:** the Leshy gates the first pickaxe/copper, so winter can block a demo player for ~5.4 real
    hours (24 min/day, 9 days/season; no sleeping/beds exist). Plan: start the world in mid-spring (~7 h of Leshy
    time), warn with a hint and an omen a day before he sleeps. Decisions left to the developer are in
    `STEAM_DEMO_PLAN.md` stage 1b "Риски".
-   Technical debt / risks noted: tree and grass materials come from packs (leaf colour/fall needs a shader or
    MaterialPropertyBlock approach to check first); snow cover needs a global shader parameter; NPC gatherers vs
    non-regenerating world nodes (GDD §10) is an open design question.
-   **Addendum 2026-11-30:** developer added **Bed + sleep (skip the night) - in the demo, bed available from tier 1** - to ease the
    Leshy's winter wait (it cannot be skipped outright, only passed faster). Recorded in GDD "Sleep and beds", STEAM_DEMO_PLAN stage 1b,
    ROADMAP Phase 6. Not implemented.
-   **Addendum 2026-11-30 (2):** developer's answers: world starts in mid-spring; season length ~equal, 8-10 days; **own trees replace
    the pack trees** with seasonal foliage -> new plan `TREE_PRODUCTION_PLAN.md` (T0-T6 demo, T8 growth/saplings full game); NPC
    lumberjacks fell real trees and replant (tree growth system + saplings needed); first four trades: hunter, lumberjack, cook
    (Russian "baba", cooks what the hunter brings), mason (stonecutter + gatherer of world finds). **Respawn: always at the player's
    bed, but only after sleeping in it at least once.** Documents only, nothing implemented.
-   **Addendum 2026-11-30 (3):** tree models are supplied by the developer; requirements for them in TREE_PRODUCTION_PLAN §9.

### v0.1 --- 2026-11-30 (Bed + sleep: skip the night, respawn at your bed)

Developer: "Кровать и сон" (STEAM_DEMO_PLAN stage 1b; bed from tier 1; "игрок возрождается у своей кровати, но только
если хоть раз в ней спал"). **Uncommitted** (the developer commits).
-   **Bed piece** - `NAV > Build > Build Bed` (`Editor/BedSetup.cs`): placeholder from cubes in the chest's style (wood
    frame + headboard, straw mattress, fur blanket, linen pillow) until the developer's model -> `Prefabs/Build/WoodBed`
    (2 BoxColliders, BuildingPiece, `Bed`), `Materials/Building/BedStraw|BedLinen|BedFur`,
    `ScriptableObjects/Building/WoodBedPiece` (id `WoodBedPiece`, **10 wood + 2 hides**, needs a workbench nearby - tier 1,
    no boss/ore), `Art/Icons/Icon_WoodBed.png` (rendered with synchronous shader compilation - the first render was empty),
    registered in BuildingPieceDatabase and WorldGenTest's PlayerBuilding; `PlayerSleep` added to the scene's Player (scene
    saved). Demo mode keeps it (only lock-listed pieces are hidden). Pivot = centre of the 0.5 m body (floor at y -0.25).
-   `Gameplay/Building/Bed.cs` - IInteractable "Sleep"; `Bed.All`, `FindNear`, `GetWakePose` (first free spot: either
    long side, then foot/head end, capsule check).
-   `Gameplay/Player/PlayerSleep.cs` - rules: night only (`WorldClock.IsNight`), roof over the bed, no hostile/engaged
    creature within 25 m, not hurt in the last 10 s, online: refused while other players are in the room
    (`PlayerSleep.OtherPlayersAwake`, set in `NetworkGameManager.Awake`). Sleep: input locked, invulnerable (previous
    god-mode state restored), fade 1.2 s -> clock runs to sunrise + 0.5 h over 2.5 s via new `WorldClock.AdvanceHours`
    (DayChanged/NightChanged fire) -> stand up beside the bed -> fade back; real-time timers (food, cooking, weather) don't
    run, so a night in bed costs no food. **Respawn**: once slept in, `PlayerDeath.Respawn` puts the player at that bed
    (last bed slept in counts); a destroyed bed clears the binding with a message and the world spawn is used.
-   Save: `SaveGameData.Beds` (`BedBindingSaveData` CharacterId + Position; "" = no character), applied after the buildings;
    other characters' beds kept. Waking up autosaves (`PlayerSleep.Slept` -> `SaveManager.Autosave`).
-   `UI/SleepUI.cs` - bootstrapped like HintsUI: full-screen black fade, "You sleep..." in the dark, sleep messages in the
    lower third. New hint step **"bed"** after "food" (done when a bed is bound) - now 14 steps. 13 new RU/EN strings.
-   Refactor (same behaviour): the workbench's roof raycasts moved to `Gameplay/Building/RoofProbe.HasRoof`, shared with
    the bed.
-   **Verified in editor Play Mode (scripted):** day -> "only at night"; 23:00 -> sleep -> day 2 06:38, standing 0.97 m from
    the bed, input back, message; died 30 m away -> respawned beside the bed; hurt -> "right after a fight", roof hidden
    -> "needs a roof", a ForestWolf moved 8 m away -> "enemies nearby"; bed destroyed -> respawn at world spawn + message;
    second sleep autosaved (Day 3, `Beds` in the JSON); scene reloaded with that save -> binding restored, death -> bed
    again; fade overlay opacity follows `Fade`, "Вы спите..." shown. Console: no errors. Not checked: in a player build,
    by hand with real keys, the look of the placeholder bed in a hut.
-   Test data: my save `b1761e20` moved to the session scratchpad; **`016cc4ed` "New World" (14:03 today, a campfire) is
    probably from my first Play Mode start - the developer decides whether to delete it.**
-   Open: pause during sleep stops it (timeScale 0) and it continues after unpausing; the "bed" hint waits until night.

### v0.1 --- 2026-11-30 (Denser, taller ordinary forest; trees sway and their crowns flutter in the wind)

Developer: "лес очень редкий ... увеличить количество в обычном лесу деревьев в 3 раза, сделать их выше, добавить всем
деревьям механику покачивания и извивания листвы на ветру (сейчас стоят столбом)". **Uncommitted.**
-   **Forest density x3, ~40 % taller** (`ScriptableObjects/Biomes/ForestBiome.asset`, trees only - branches/stones/decor
    unchanged): spruce spacing 9 -> 4.8 m (density 0.65), larch 0.11 -> 0.33, cedar 0.09 -> 0.27, NSK trees 0.06 -> 0.18;
    scales spruce 0.6-1.35 -> 0.9-1.8, larch/cedar 0.65-1.3 -> 0.9-1.7, NSK 0.7-1.3 -> 1.0-1.7 (felled trunks/logs inherit
    the scale). Measured in Play Mode: 252 -> 265 trees/ha in a 50 m circle of forest (before: ~97/ha by the numbers), tree
    tops median 16 m, up to 22 m.
-   **Clearance between trunks** - new `BiomeResourceSpawn._clearance` (m, 0 = off; the forest's 7 tree entries 2.5 m):
    `WorldGenerator.PlaceNodes` skips a node closer than the larger clearance to one already placed in the same chunk
    (`TooCrowded`, per chunk only). Measured: min gap 2.52 m. Other biomes unchanged (clearance 0).
-   **WorldGenerationVersion 15 -> 16** (the demo freeze lifted once at the developer's request, before the demo is out):
    v15 saves load with gathered resources reset; in the developer's own forest worlds new trees may stand inside buildings.
-   **Tree wind** - `Shaders/TreeWind.shader` "NAV/TreeWind" = URP 17.5 Lit copied from the package, whose ForwardLit,
    ShadowCaster, GBuffer, DepthOnly and DepthNormals vertex functions first move the vertex (`Shaders/TreeWind.hlsl`):
    whole-tree lean + rocking + slow gusts + a little side sway, growing with height^2 (full at 18 m), phase per tree from
    its position; crown materials (`_NAV_LEAVES`) add per-vertex flutter and branches bobbing further from the trunk.
    Amplitude from `WorldWind.Strength` (calm 0.35 -> ~0.3-0.4 m at the top, gale more). `WorldWind` now publishes the
    global `_NAV_Wind` (direction, strength) on every change. Same properties as Lit -> same look; SRP-Batcher-compatible
    (wind is global, flutter is a keyword). Re-copy Lit.shader when URP is upgraded (header note in the shader).
-   **NAV > Visual > Set Up Tree Wind** (`Editor/TreeWindSetup.cs`): 28 tree/bush prefabs (spruces, birches, larches,
    cedars, ancient trees, old/bog oaks, NSK trees, NSK bushes - resource and decor versions, dead trees) now use 34 NAV
    copies of their materials in `Materials/TreeWind` (`<name>_Wind.mat`; Leaves/Branch/Atlas -> flutter). The packs'
    materials are untouched (rocks, decor, ferns keep them). Re-run after adding a tree or re-importing a pack.
-   **Verified in editor Play Mode:** wind global set, shader compiles (9 passes, no messages), two screenshots 0.5 s apart
    in the forest differ in 24 % of the upper half (crowns move); console clean.
-   **Cost (editor, 1080p, the developer's draw distance = max 400 m, ~160 loaded chunks):** at the same spot hiding 5/8 of
    the trees (about the old density) 19.5 ms -> 29.3 ms with all of them; at the second spot 26 ms, ~19 k draw calls,
    12-19 M triangles. Not measured in a player build. Options (not done, developer's choice): GPU Resident Drawer
    (BatchRendererGroup), a shorter full-detail radius for trees (impostors closer), LODGroups for the NSK trees (they have
    none).
-   Not checked: a player build, the look of the sway by eye at different wind strengths, the menu diorama trees, the
    impostors (static, far away). Test saves 20d7ea54 and 73c08ff0 moved to the session scratchpad.

### v0.1 --- 2026-11-30 (Dense forest denser and taller; 4-level tree LODs with an impostor last)

Developer: "Дремучий лес - соответственно увеличить деревья и сделать их выше", then "слишком плотно ... деревья
сливаются, увеличь зазор", then "у деревьев нет LOD - 4 степени, в самом дальнем импостер". **Uncommitted.**
-   **Dense forest** (`ScriptableObjects/Biomes/DenseForestBiome.asset`, part of WorldGenerationVersion 16): trees ~40 %
    taller (ancient spruce 1.5-2.1 -> 2.1-2.9, larch 1.45-2 -> 2-2.8, cedar 1.7-2.3 -> 2.4-3.2, young spruce 0.5-0.9 ->
    0.7-1.25, old oak 1.6-1.95 -> 2.2-2.7); larch/cedar/oak/young spruce densities x3; ancient spruce spacing 7 -> 5 m;
    clearance 3.5 m (young spruce 2.5 m); the tree entries reordered rare first (oak, larch, cedar, ancient spruce, young
    spruce) so the spruces don't crowd them out. Same seed/spot (424242, (-1605, 5989)): 237 -> 297 trees/ha, nearest
    neighbour 4.2 m on average, median height 20 -> 29 m, larch 9 -> 30, cedar 12 -> 24. A tripled version (597/ha) was
    tried first and rejected by the developer as too dense ("сливаются").
-   **Tree LODs** - **NAV > World > Build Tree LODs** (`Editor/TreeLodSetup.cs`) on 15 tree prefabs: LOD0 the model; LOD1/
    LOD2 the pack's own lower LODs when they are a real simplification (UNS spruces: pack LOD1 6135 and LOD3 2634 tris of
    9730), else generated by Unity 6's `MeshLodUtility` (about half the triangles per level; saved in `Art/TreeLods`,
    same wind materials) - the HP larch/cedar "LOD1" is an 8-triangle billboard and is not used; LOD3 = the tree's
    impostor (a quad with its `ImpostorSet` NAV/Impostor material, mesh bounds = the tree's, no shadows); bog oak has no
    impostor -> culled after LOD2. One LODGroup on the root (the packs' nested ones disabled, unused pack LOD renderers
    off), cross-fade. Thresholds 1.0 / 0.5 / 0.28 / 0.004 (LOD bias 2 on "PC"): a 17 m spruce LOD1 ~30 m, LOD2 ~60 m,
    impostor ~100 m; a 31 m ancient spruce ~55 / 105 / 190 m. Pack levels are found by the "_LOD<n>" renderer names, so
    re-runs give the same result (checked). The impostor baker already forces LOD0 while baking.
-   **Measured in the editor at the dense-forest spot** (1080p, draw distance 400 m): before LODs 53 ms, 24.4 k draw calls,
    31 M triangles -> first thresholds 45 ms, 19.4 k, 20 M -> final 35 ms, ~3 k draw calls (+6 k instanced), 8.8 M
    triangles, 1.8 k shadow casters. Still 15.3 k LODGroups and 66 k mesh renderers in the streamed world - the remaining
    cost is mostly the CPU walking that many objects (GPU Resident Drawer is off, SRP Batcher on).
-   Noticed: under a 30 m ancient spruce the camera can end up inside its lowest branches (teleported spots) - check by
    walking; CanopyCameraFade may need a look. Not checked: a player build, the ordinary forest after the LODs, the
    impostor swap by eye while walking. Test saves (7 "DenseTest") moved to the session scratchpad.
-   Next options (developer's choice): GPU Resident Drawer; a shorter full-detail stream radius (trees beyond it are drawn
    by the instanced far-plane impostors - one draw per ~1000 trees); bark+leaves in one material (halves draws).

### v0.1 --- 2026-12-04 (Photon cut out; project clean-up T1; season core N1)

Developer: "давай его [Photon] вырежем из игры, все таки пока у нас не доступен мультиплеер и переделаем его потом",
then "работаешь над сезонами и тд по плану". **Uncommitted** (base 1771538).
-   **Photon PUN 2 removed:** `Assets/Photon` deleted (with `PhotonServerSettings.asset` and its AppId), PUN/PHOTON scripting
    defines removed for every platform, the `Network` GameObject (NetworkGameManager + 5 *Sync) deleted from
    WorldGenTest, `MultiplayerMenuUIController` removed from MainMenuUI. The NAV.Network scripts, `Editor/NetworkSetup.cs`,
    `UI/MultiplayerMenuUIController.cs` and `Resources/NetworkPlayer.prefab` moved (with their .meta, for the GUIDs) to
    `ProjectTitle/Archive/Network` (outside Assets, not compiled; README there) for the redo. `MainMenuUIController` always
    hides the Multiplayer button and the Online toggle; the online path of Create World is gone. Kept: Gameplay's network
    interfaces (IItemPickupNetwork, IResourceNodeNetwork, IEquipmentView), ChatChannel, MapExplorers, Creature/
    CreaturePopulation hooks - they work without a network. `PlayerMovementAnimatorSetup` falls back to the crouch clips
    already copied to `Animations/Player/Movement` (their source FBX was a Photon demo asset). The old AppId is still in
    git history - disable it in the Photon dashboard; a redo gets a new one, kept out of public git.
-   **T1:** `Assets/_Recovery` (2 crash-recovery scenes) and `Assets/Screenshots` deleted and added to `.gitignore`.
-   **Season core (STEAM_DEMO_PLAN stage 1b wave 1, N1):** `World/Seasons/` - `Season` enum, `SeasonDefinition` (per season:
    name key, foliage tint + amount, grass tint, snow cover, sun tint), `SeasonSettings` (9 days per season, a new world
    starts at day of year 4.5 = mid-spring, 5-day blend centred on each boundary), `SeasonSystem` on the WorldClock object
    of WorldGenTest. The season is derived from `WorldClock.Day/Hour` (Day 1 at the new-game start hour = day 4.5) - no save
    change. Each LateUpdate it publishes global shader parameters `_NAV_YearProgress`, `_NAV_FoliageTint`,
    `_NAV_FoliageAmount`, `_NAV_GrassTint`, `_NAV_SnowCover` (reset to a neutral summer look when disabled); blended values
    and `SunTint` as properties; `SeasonChanged` event (not on clock jumps > 1 day, i.e. loads); helpers `DayOfYearOf`,
    `IsInWindow` (wraps the new year), `DaysUntil` for the Leshy window (N6). Data: `ScriptableObjects/Seasons` (4
    definitions + settings). **NAV > World > Set Up Seasons** (re-runnable, keeps tuned assets), Play Mode
    **NAV > World > Seasons > Skip To Next Season / Skip 1 Day** (also context menu on the component).
    Nothing reads the parameters yet - trees/grass/snow/sky/weather/Leshy are wave 2.
-   **Verified in editor Play Mode:** main menu (800 frames, Multiplayer button and Online toggle hidden, no errors); world:
    Day 1 08:17 = Spring, day of year 4.51; four skips -> Summer (day 5 20:00), Autumn (day 14), Winter (day 23), Spring
    (day 32), one SeasonChanged per season; 36 days one by one: foliage 0.9 -> 1.0 -> 0.6 -> 0.0 -> back, snow 0 -> 1 -> 0,
    smooth over the boundaries; console without errors. Not checked in a player build. Test save 1ef469f6 (New World,
    2026-12-04 15:07) is from this test - the developer deletes it.

### v0.1 --- 2026-12-04 (The Leshy sleeps from mid-autumn to spring - stage 1b, N6)

Developer: "Да, Леший N6". **Uncommitted.**
-   **Data** (`ForestWrathSettings`, header "Season - winter sleep"): sleeps at Autumn + 0.5 (mid-autumn, day of year 22.5),
    wakes at Spring + 0 (day 0), omen 1 in-game day before; three lines - the omen, "fell asleep", "woke". Saved into
    `ScriptableObjects/World/ForestWrathSettings.asset` (the asset also got the peaceful-Leshy fields written out, same
    values as the code defaults).
-   **ForestWrath** (`UpdateSleep`, from `SeasonSystem.IsInWindow`; nothing saved - derived from the clock): `IsLeshyAsleep`;
    while asleep felling adds no wrath (own and remote), the chance check and the full cup do nothing (the cup is
    emptied), a Leshy out of a fight leaves quietly once he is more than PeacefulLeaveDistance (35 m) from the player; a
    fight that has begun goes on. Messages via the existing `Message` -> BossHud: the omen once when the day of the year
    enters the 1-day window, "fell asleep" / "woke" when the year passes the boundary while playing (not on load - the
    hint tells it then). Wrath keeps fading in winter as before. Debug `SummonNow` / dev console `leshy` still bring him.
-   **Hint** (HintsUI step "leshy"): awake - "...Defeat him before mid-autumn, when he falls asleep until spring...";
    asleep - "The Leshy sleeps until spring: in winter the master of the forest can't be found or angered...". RU + EN
    in Strings.json (5 lines; Collect Strings: 0 without Russian).
-   **Dev console:** `season [next|spring|summer|autumn|winter]` - shows the season (and whether the Leshy sleeps) or plays
    the year forward.
-   **Verified in editor Play Mode** (WorldGenTest, a new world): day of year 21.7 -> the omen; a peaceful Leshy summoned
    at 39 m; at 22.6 "fell asleep" and he left (phase Calm); wrath 30 with the cooldown cleared -> the check ran, the cup
    was emptied, no omen; an angry Leshy summoned by debug while asleep stepped out, engaged, and stayed in the fight
    (killed by debug); at the first morning of spring "woke", IsLeshyAsleep false. Console without errors. Not checked:
    the hint card text in winter by eye, a player build. Test save 27b5ae5e (2026-12-04 15:17) is from this test.
-   Not done here (later items): HUD season indicator (N7), Validate Demo Progression aware of the window and the
    year run (N8), sounds for the omen/sleep.

### v0.1 --- 2026-12-04 (The Leshy's two forms: small when peaceful, grows when provoked)

Developer (a subscriber's idea): the peaceful Leshy walking the forest is small and harmless; provoked by the player he
transforms into the big aggressive form; sent by the angry forest's event he is big from the start. **Uncommitted.**
GDD §21 "The Leshy's two forms".
-   **`Gameplay/Bosses/LeshyForm.cs`** (on `Prefabs/Bosses/Leshy.prefab`; `LeshyBossSetup` adds it on re-runs): Small
    Scale 0.22 (model ~7 m -> ~1.45 m measured), Small Move Speed 0.55, Grow Seconds 1.1. `TakeSmallForm()` scales the
    whole object and slows him (the agent's current speed too); `Creature.Provoked` -> `Grow()`: back to speed 1 and an
    eased growth with a slight overshoot within the provoke roar's inhale; events GrowthStarted / GrowthFinished. The
    whole object is scaled, so colliders, the NavMesh agent's size and the ragdoll follow. Health and blows unchanged.
-   **ForestWrath:** a peaceful coming calls `TakeSmallForm()` right after the spawn; the angry coming is untouched.
-   **Size-aware presentation:** LeshyAnimator feeds Speed / size to the Idle->Walk blend and plays the walk at
    speed / (clip speed x size) with a higher cap for the small form (he patters); LegGrounding scales sole heights and
    lift thresholds by size and converts the body offset into the scaled root's space; LeshyDust footfall dust and the roar's
    crown leaves scale with him, growth start = a ground burst with leaves and bark, growth end = a big footfall; LeshyAudio
    small steps are quieter (x0.25) and higher (x1.8 pitch), the creak loop quieter, growth end = the slam thud + a camera
    shake.
-   **Verified in editor Play Mode:** a peaceful Leshy stepped out small (scale 0.22, 1.45 m tall, SpeedMultiplier 0.55);
    the player's fist hit provoked him (646/650) and he grew to scale 1, peaceful false, chasing; a screenshot right after
    showed the full-size Leshy with the leaves/dust burst. The walking speed fix for the first leg (agent speed rescaled
    at once) was written after that run: compiled, not watched in play. Not checked: the growth by eye frame by frame,
    the small walk and foot IK by eye, a player build. Play Mode was stopped from the editor during the second run. Test
    save 67e78d11 (2026-12-04 15:24) is from this test.

### v0.1 --- 2026-12-04 (Season in the HUD - stage 1b, N7)

Developer: "Продолжай с N7". **Uncommitted.**
-   **HUD:** a season line under the day sign (`PlayerHud.uxml` "season-label", `PlayerHud.uss` .season-label + one colour per
    season on a dark plaque): "Spring · day 5 of 9" / "Весна · день 5 из 9"; spring green, summer gold, autumn orange,
    winter pale blue; hidden in a world without seasons. `PlayerHudController.RefreshSeason` on the clock's minute tick.
    The minimap moved down 74 -> 96 px (`MapPanel.uss`) to make room.
-   **Season change message:** `BossHudController` listens to `SeasonSystem.SeasonChanged` (re-subscribes when the world's
    system appears) and shows "Spring/Summer/Autumn/Winter has come." in the omen-message line (the Leshy's own lines
    that come at the same moment - "fell asleep", "woke" - replace it, as they come later in the frame order).
-   **Season names** are now English display names translated through Loc: `SeasonDefinition._nameKey` ("season.spring")
    -> `_displayName` ("Spring", FormerlySerializedAs; the 4 assets updated). Strings.json +9 lines (names, the line
    format, 4 messages); Collect Strings: 695 in use, 0 without Russian.
-   **Verified in editor Play Mode** (Russian UI, screenshots in Temp/Shots): "Весна · день 5 из 9" on a new world; skip
    -> "Лето · день 1 из 9" in gold, message "Пришло лето.", minimap under it; two skips -> "Зима · день 1 из 9" pale blue
    (the message line showed the Leshy's "уснул до весны" there). Console without errors. Note for testing: re-importing a
    HUD .uss/.uxml during Play Mode rebuilds the document and the HUD controllers lose their elements (empty labels) -
    restart Play Mode after such edits. Test save b6249091 (2026-12-04 15:28) is from this test.
-   **Changed the same day (developer):** "давай чтоб не понятно было когда наступает время года ... убрать в худе это
    обозначение", then "а сообщение оставить". The season line is removed again (PlayerHud.uxml/.uss, PlayerHudController,
    MapPanel.uss - the minimap is back at 74 px; all as in 1771538). **Kept:** only the "Spring/Summer/Autumn/Winter has
    come." message on the change (BossHudController). Strings.json: the line format removed; the season names stay
    translated (they are data display names of the SeasonDefinitions). Checked in Play Mode: no season line, minimap in
    its old place, "Пришло лето." on the skip, no errors. Design rule: **the HUD never shows the season or the day of
    the year** - the player reads it from the world and these messages.

### v0.1 --- 2026-12-04 (Snow - stage 1b, N4)

Developer: "Да, снег N4". **Uncommitted.** Set up with **NAV > World > Set Up Snow** (after Set Up Seasons; re-runnable).
-   **Snow weather:** `WeatherDefinition._snowRate` (+ `Precipitation` = rain + snow); `ScriptableObjects/Weather/SnowWeather.asset`
    (id Snow, 900 flakes/s, 150-330 s, sun 0.55, overcast 0.55, fog 0.007, wind 0.3; HUD icon = WeatherCloud until a snow
    icon exists). Transitions added: Clear -> Snow 0.35, Rain -> Snow 0.3, Snow -> Clear 0.55, Snow -> Snow 0.45.
    WeatherSystem: "wet" time and the "driest" pick count snow too; every transition weight x the season's weight
    (`SeasonDefinition._weatherWeights`, blended across boundaries by `SeasonSystem.WeatherWeight`); if the season rules
    out every way on (rain when winter comes) it steps to the driest transition anyway. Season weights: spring rain 1.3 /
    heavy 1.1 / storm 0.6 / snow 0; summer 0.8 / 0.8 / 1.4 / 0; autumn 1.5 / 1.3 / 0.3 / 0; winter 0 / 0 / 0 / snow 1.
-   **Snowfall:** WeatherEffects builds a second particle volume round the camera (44 m, soft runtime flake texture,
    1.6 m/s with noise flutter and a little drift); falls through roofs like the rain.
-   **Snow lying - `World/Weather/SnowCover`** (on the WeatherSystem object): the season allows at most
    `SeasonSystem.SnowCover` (its global is now `_NAV_SeasonSnow`); within it snow gathers only while it snows (full
    cover after 5 game hours of full snowfall) and melts over 24 game hours when the season allows less; counted in game
    hours (sleep included); a world opening or a clock jump of a day or more starts at the season's amount. Publishes
    `_NAV_SnowCover`. Dev console: `snow [0..1]`.
-   **Rendering - `Presentation/Weather/SnowCoverFeature`** (on PC_Renderer and Mobile_Renderer, AfterRenderingSkybox;
    nothing runs while the cover is 0): `Shaders/SnowCover.shader` whitens every opaque surface facing the sky -
    position and flat normal rebuilt from the depth (the DepthNormals texture lacks impostors and GPU grass), patchy while
    thin (world noise), steeper faces only when deep, lit by the main light with its shadows + the ambient probe (both
    handed in by the feature: a fullscreen pass has no per-object probe), fogged. Characters stay clean: SnowSurfaces puts
    rendering layer bit 7 (NoSnow) on the player's and every creature's renderers, the feature draws them into a mask
    (`SnowMask.shader`, depth-tested). No snow under roofs: SnowSurfaces draws building pieces within 128 m from above into
    a 512x512 height map (`SnowRoofHeight.shader`, BlendOp Max), redrawn when the camera moved 12 m or the piece count
    changed; the snow pass skips what lies 0.35 m or more below it.
-   **GPU grass** (`NAVGpuGrass.shader`): blades sink by 92 % of the snow cover and their colour dries to straw (60 %).
-   **Verified in editor Play Mode** (screenshots, Temp/Shots): winter noon in the forest - white ground, snow on the upper
    side of spruce branches, dark trunks, tree shadows on the snow, the hero clean; snowfall weather - flakes, overcast,
    cloud icon; a floor + tent roof placed by script - the ground and the floor under the roof bare, snow round it; 23:00 -
    dark blue snow lit only by the moon. Console without errors. Bugs found and fixed on the way: snow black (no SH/sun in
    a fullscreen pass), snow on every surface at full cover (the threshold went below zero). Test save 905e7993
    (2026-12-04 15:46) is from this test.
-   **Not done / noticed (follow-ups):** terrain detail plants (grass tufts, ferns, flowers) still stand green in the snow -
    hide or tint them in winter (N5); far impostor trees write no depth, so the snow pass sees the ground behind them
    (looked fine in the shots, check far views); no snow icon in the UI kit; snowfall falls through roofs; cost not
    measured in a player build (one fullscreen pass, 5 depth taps, a character-only mask pass, the roof map ~4 redraws a
    second at most); no snow sounds/footsteps.

### v0.1 --- 2026-12-04 (Deep snow with tracks; winter arrives with a snowfall)

Developer: "сделать снег объёмным, чтоб при ходьбе игрок оставлял следы; снегопад закрывает все следы", then "следы
засыпало не сразу ... при смене погоды на зиму сначала начинался снегопад, который выкидывает весь этот снег".
**Uncommitted.** Part of NAV > World > Set Up Snow (adds SnowVolume + `Materials/SnowVolume.mat`).
-   **`Presentation/Weather/SnowVolume`** (on the WeatherEffects object): a 64 m grid (0.25 m, 66k vertices, drawn with
    Graphics.RenderMesh, no shadows cast) follows the camera, snapped (re-centred every 8 m). `Shaders/SnowVolume.shader`
    lays it on the terrain - a 256x256 R32F height map composed on the GPU from the terrain tiles' own heightmaps
    (`SnowTrail.shader` pass Terrain; checked equal to Terrain.SampleHeight, 52.24 m) - and raises it by
    _NAV_SnowCover x 0.28 m, in the same patches as the screen-space snow, thinning to nothing over the last 8 m of the grid
    (the screen-space snow carries on beyond), none under roofs (the roof map) or below sea level + 0.15 m. Lit exactly like
    the screen-space snow (SnowCoverFeature now publishes _SnowSun / _SnowSunDir / _SnowAmbient as globals) plus SSAO and a
    faint sheen; DepthOnly/DepthNormals passes; a "NAVSnowMask" pass that SnowCoverFeature draws (second renderer list)
    so the flat snow isn't painted over it.
-   **Tracks:** a 512x512 R16F trail map over the same square (0.125 m texels; carried and shifted on re-centre by
    SnowTrail pass Carry drawn as a 0..1 quad). Stamps (pass Stamp, BlendOp Max): the hero's humanoid foot bones while
    under 0.16 m above the body root (ellipse 0.2 x 0.34 m along the body), every walking creature without LegGrounding
    (a track the agent's width), the Leshy's steps via LegGrounding.FootPlanted, sized by his scale (the small peaceful
    form leaves small prints). Pressed snow keeps 12 % of its depth and is a little greyer; the normal comes per pixel
    from the trail map, so prints have walls, shadows and AO. Not saved; tracks leaving the square are gone.
-   **Snowfall fills tracks slowly:** FillHours = 6 game hours of full snowfall (developer: "не сразу").
-   **Winter arrives with a snowfall (SnowCover):** while the season allows 0.2+ more snow than lies and nothing falls, the
    weather turns to the Snow weather (checked every 10 s), and that snowfall lays the snow; a clock jump (debug) no
    longer lays snow at once - only a world opening starts at the season's amount.
-   **Bugs found and fixed while testing:** the whole volume flat cyan (fog computed from SV_Position.z instead of clip z);
    tracks gone at once (CommandBuffer.Blit gives a custom shader no uv, so the carry pass copied one texel over the map -
    now drawn as an own quad).
-   **Verified in editor Play Mode** (screenshots in Temp/Shots; the hero walked by a queued W key): a line of prints
    behind the hero, his feet sunk to the ankles, the volume meeting the far screen-space snow unseen, a rock with snow
    on top and snow round its base; a fresh winter: cover 0 -> the snowfall started by itself -> patchy first snow with
    grass through it at 0.31 -> more; tracks under full snowfall: sum of the trail map 181 -> 94 after 1.5 h -> 40 after
    3 h. Console without errors. Test saves a01cb9f5 and feafcb6d (2026-12-04 15:58, 16:00) are from these tests.
-   **Not done / to check:** cost in a player build (the grid + DepthNormals + mask draws, two small map passes per frame);
    terrain detail plants still poke through; lakes above sea level get snow on their bed (only sea level is excluded);
    the hero's prints while running/jumping by eye; snow sounds (crunch) not made.

### v0.1 --- 2026-12-04 (N5: seasonal foliage, light and grass; far trees no longer vanish in snow)

Developer: "давай пункт N5 и надо пофиксить, часть деревьев почему-то пропадает, так же на лиственных деревьях почему-то
сохраняется листва". **Uncommitted.** Set up with **NAV > World > Set Up Season Foliage** (re-runnable).
-   **"Trees disappear" fixed:** NAV/Impostor had only a ForwardLit pass, so the far trees (LOD3 and the instanced far
    impostors) were missing from the depth prepass and the screen-space snow painted the ground behind them over them.
    It now has DepthOnly and DepthNormals passes (same billboard, alpha clip). Checked: a winter far view from a hill -
    the whole far forest stands.
-   **Deciduous crowns follow the seasons (`TreeWind.hlsl`, keyword `_NAV_DECIDUOUS`, material toggle "NAV Deciduous"):**
    wrapped fragments of ForwardLit, ShadowCaster, DepthOnly, DepthNormals, GBuffer clip leaf texels by
    `_NAV_FoliageAmount` with noise over the leaf texture (clumps), each tree a little earlier/later (from its position),
    and recolour them by `_NAV_FoliageTint` through their brightness (green -> gold/rust; a plain multiply went muddy).
    Fallen leaves cast no shadow and write no depth. `_NAV_SeasonOn` (SeasonSystem, 0 without one) keeps the menu
    diorama and the editor in full leaf. Marked: birch A/B/C, old oak, bog oak, NSK trees 01-04, NSK bushes 02-06
    (crowns + their impostors, 20 materials). Spruce, cedar, larch (shares the cedar's needle atlas) and dead trees stay
    evergreen. Impostors of deciduous trees: their green texels go and turn the same way (NAVImpostor).
-   **Ground plants:** the Silver_Cats kit's Fern, Dandelion_02, Plantain, Boletus_Edulis prefabs (decor only) now use
    `Materials/Vegetation/Atlas_Seasonal.mat` (NAV/TreeWind copy of the kit's Atlas, deciduous, alpha clip on so the
    depth/shadow passes carry the uv) - they turn rust in autumn and are gone in winter. Re-importing the kit reverts
    the prefabs: run the menu again.
-   **Terrain detail plants** (SnowSurfaces): draw distance 0 while the snow cover is 0.45+, restored as it melts.
-   **Light:** DayNightLighting multiplies the daylight by `SeasonSystem.SunTint` and the ambient by half of it.
-   **GPU grass:** `_NAV_GrassTint` x the blade colour while a season system runs.
-   **Snow volume:** the terrain slope for its normal over +-1 m (the 2 m terrain grid showed as diamond facets).
-   **Verified in editor Play Mode** (a new test world): spring - crowns slightly thin; mid-autumn - deciduous crowns
    half bare with rust leaves, ferns rust, spruces green; winter - deciduous trees bare, ferns/flowers gone, grass under
    the snow, smooth snow under spruces; far forest present. No console errors. Test save f89ee765 (16:15). Not checked:
    the spring regrowth by eye, the menu diorama (designed to stay green - _NAV_SeasonOn 0), a player build.

### v0.1 --- 2026-12-05 (Developer's new models: the hero and both Leshy forms; deeper snow prints)

Developer: snow under the player "проваливался глубже - на 40% и чтоб более заметно было"; then "интегрировать с заменой
модели (я сделал новые модели для нашей игры)" - `C:\Users\andre\OneDrive\Рабочий стол\Модели_демо_навь` (Tripo AI exports:
Bogatyr male, female warrior, Leshy angry, Leshy passive with a 67-bone humanoid rig; grey wolf and deer without a rig;
no boar in the folder). **Uncommitted.**
-   **Snow:** SnowVolume.mat / shader - depth 0.28 -> 0.36 m, a print keeps 4 % (was 12 %) - the foot sinks ~0.35 m
    instead of ~0.25 (+40 %); a rim of pushed snow round prints (`PressAt`: the trail round a texel minus the trail
    there, `_Rim` 0.35); the print floor greyer (0.62). Not looked at in play yet.
-   **Preparation in Blender** (`scratchpad/tripo_prepare.py` in the session; the MCP add-on, Blender 5.3): Tripo bones
    renamed to Mixamo (`mixamorig:` + Hips, Spine, Chest->Spine1, UpperChest->Spine2, Neck, Head, LeftShoulder, Left_UpperArm
    ->LeftArm, Left_LowerArm->LeftForeArm, LeftHand, fingers ->LeftHand{Thumb,Index,Middle,Ring,Pinky}1-4, UpLeg, Leg, Foot,
    ToeBase, Toe_End; Neck_Twist_A kept), uniform scale applied, armature named "Armature" (Unity collapses it), FBX
    -Z forward / Y up, no leaf bones. So every system that looks up mixamorig bones keeps working.
-   **Hero = the Bogatyr:** `Art/Models/Characters/Hero/Hero.fbx` replaced in place (same .meta/GUID; mesh object kept the
    old name `mesh_rep_0_ori_repair_quad`, 1.18 m in the file x importer 1.607 = ~1.9 m); human mapping rebuilt (52 bones).
    Hero_Body.mat: Bogatyr_Albedo/Normal + Bogatyr_MetallicSmoothness (packed from metallic + roughness).
    `Hero_SkinMask.png` regenerated from the new albedo by colour (warm orange, saturation > 0.34, value > 0.42 - the
    character creator's skin tone; the leg wraps may tint a little). The scene's Player/Hero picked it up: 67 bones, none
    missing, avatar valid. Checked in Play Mode: idle and walking, clean skinning. Note: the new hand has all five
    fingers, HandGrip curls only the index chain - check a held weapon.
-   **Leshy, two bodies (`Editor/LeshyTripoSetup.cs`, NAV > Characters > Build Leshy From Tripo Models):** Leshy_Angry.fbx and
    Leshy_Passive.fbx (both 4.6 m, Generic, metres), Leshy_Body.mat (angry, PBR) and Leshy_Small.mat; Leshy_Model.prefab
    rebuilt from the angry one (same GUID), new Leshy_SmallModel.prefab; then Build Leshy Animations (6 clips re-baked
    against the new bind pose) and Build Leshy Boss (ragdoll 11 parts). The boss prefab now has `ModelSmall` next to
    `Model` (LeshyBossSetup adds it): LeshyForm (`_bigModel`, `_smallModel`, Small Scale 0.32 -> ~1.5 m) shows the small
    body while peaceful and swaps to the big one at 30 % of the growth, under the dust burst; LeshyAnimator feeds the
    same parameters to `_smallAnimator`. Checked in Play Mode: a peaceful Leshy stepped out as the new small model
    (walking), provoked -> grew into the new angry model and chased; killed -> ragdoll. No errors. The old Leshy.fbx /
    Leshy_Body.asset (Mixamo skeleton + skinned source) are no longer used - kept for now. Test save from these runs.
-   **Wolf and deer (`Editor/AnimalTripoSetup.cs`, NAV > Creatures > Build Animal Models (Tripo)):** the developer's
    unrigged meshes fitted in Blender to ithappy pack animals - the wolf to Dog_001 (canine proportions; the tiger is
    gone from the wolf), the deer to Deer_001 (fitted by the body without the pack deer's antlers - the new one has
    small antlers) - skin weights copied from the pack mesh (Data Transfer, nearest surface, rest pose), exported with
    the pack skeleton under its own name (Dog_001_rig / Deer_001_rig), so the pack controllers (Dog / Deer: idle, walk,
    run), the quadruped ragdoll and CreatureAnimator work unchanged. Wolf_NAV / Deer_NAV prefabs + URP materials in
    `Art/Models/Creatures/`. CreatureModelSetup accepts a full path as Model; the wolf entry: scale 1.3 (~1.7 m with the
    tail), body box 0.5 x 1.4 x 1 m, clip speeds 1.3 / 5.2, attack range 1.4. Build Ragdolls rebuilt all (wolf, deer
    14 parts; the hero's ragdoll on the new Bogatyr too). Checked in Play Mode: a wolf patrolled and attacked the hero,
    a deer walked; clean skinning. Not done: a boar (no model in the folder); the pack has no attack clips (the wolf's
    bite stays procedural as before).
-   **Female warrior = the Female body of the character creator (`Editor/HeroBodySetup.cs`, NAV > Character > Set Up
    Hero Bodies):** in Blender the female (her own Tripo rig) was scaled to the Bogatyr's hip height (x1.132), each of her
    bones posed onto the Bogatyr bone of the same name (max 0.038 m off), the pose baked into the mesh and the mesh
    re-parented to the Bogatyr's skeleton with her own weights -> `Hero/Hero_Female.fbx` (mesh `Hero_FemaleBody`, same
    67 mixamorig bones, importer scale = Hero.fbx). Hero_Female_Body.mat (Female_Albedo/Normal + packed
    MetallicSmoothness), `Hero_Female_SkinMask.png` by the same colour rule (both masks regenerated; reference skin
    B37354 male / A77251 female). CharacterAppearanceCatalog: body model, material, skin mask and reference skin per
    sex; CharacterAppearanceView swaps mesh + material and rebuilds the bone array by name from the body's model. The
    campfire screen's Body row shows once the female mesh is set. Checked in Play Mode on Player/Hero: female idle
    and landing poses, clean skinning, skin tint; switched back to male - fine (a swap shows from the next frame).
    Not checked: a held weapon in her hand (HandGrip), the campfire screen by hand. No hair/beard parts in the catalog
    (both models have their own hair; the Bogatyr's beard is in his mesh).
-   **N8 - the year checked:** Validate Demo Progression got a "Year" section (`Rules.NoBoss` - a third run without the
    boss): the Leshy's awake window from SeasonSettings + ForestWrathSettings, days from a new world to his sleep, the
    items that need him, whether the finale is reachable without him. Result: OK; awake 22.5 of 36 days (day 0 ->
    22.5), a new world (day 4.5) has 18 days before he sleeps; 25 demo items need him - not only the heartwood chain
    but flint, leather, the stone pickaxe, oak (all behind the heartwood) - so a player who misses him waits for spring
    (~13.5 days, less with sleep); no dead end (only decor plants die back in winter). **Developer's decision
    2026-12-05: keep it as is** - flint/leather/oak stay behind the Leshy; missing him means waiting for spring.
    Year run in Play Mode (WorldGenTest, a new world, SkipDay every 20 frames, 37 days): seasons changed on days
    9.5/18.5/27.5/0.5, "Leshy fell asleep" at 22.5 and "woke up" at 0.5, the first snowfall at the start of winter,
    no errors or warnings, frames 13-21 ms (the only 1.6 s stalls were the MCP calls compiling). Snow cover stayed 0
    in the run: it accumulates in game hours and a clock jump doesn't add any (by design). Test saves: 05573016 (year
    run), 54509a9f (female test).
-   **Waist tear fixed on both bodies + female clips (developer: "модель разрывается в поясе", "возьми анимации из
    пака ... там есть женские"):** the torso skin / shirt, the waistband and the sash are separate pieces with different
    weights (Spine vs Hips), so bending opened a slit at the back of the waist (the ground showed through). In Blender
    (`ProjectTitle/BlenderScripts/fix_waist.py`, with tripo_prepare.py): cross-piece weight smoothing in the waist band (each vertex takes the distance-weighted
    average of the weights of every vertex within 4.5-8.5 cm, whatever piece it is on, 4-6 passes, faded at the band's
    edges) - male z 0.64-0.78, female 0.60-0.80 (file metres; rebuilt 2026-12-05 after the developer saw her chest squeezed: the first pass, 0.58-0.84 with a wide pad, mixed arm weights into the chest - now arm/hand/shoulder-weighted vertices are left out and the pad is 4 cm; chest with arms down = original, 0 mm); for her also the sash's top/bottom edges pulled onto the
    shirt / trousers (BVH nearest point, 2.5 cm reach) and Hero_Female_Body.mat two-sided (a hairline of the hollow
    still showed from above). Hero.fbx / Hero_Female.fbx replaced in place (Hero bind poses: 6 of 67 differ by <0.5 deg -
    the round trip; avatar valid). Checked in Play Mode in 8 poses (sprint, crouch walk, 2H / punch / polearm attacks,
    fall, bow, swim), front and back: no gaps.
    Female motion: `PlayerAnimator_Female.overrideController` (Animations/Player) - the player's controller with the 18
    HumanM@ clips that have a Kevin Iglesias HumanF@ twin (idle, 8 walks, sprints, back runs, fall; same lengths and loop
    settings) swapped; the re-baked .anim clips (attacks, stances, crouch, swim, bow) stay as they are - they are
    built for the combat layers. Catalog `_femaleAnimator`; CharacterAppearanceView.ApplyMotion switches the hero's
    controller between the base and the override (only a hero that runs one of them - the menu campfire hero keeps its
    own). Built by Set Up Hero Bodies. Checked: female idle / walk / sprint / fall; switching back to male restores the
    base controller (5 layers, weights set per frame by PlayerAnimator).

### v0.1 --- 2026-12-05 (Leshy walk and slam re-animated from AI video references)

-   **References:** a side render of Leshy_Angry (Blender) was the first frame of two Higgsfield image-to-video clips
    (Minimax Hailuo fast, 6 s, 3 credits each; Grok/Seedance need a paid plan): `ProjectTitle/AnimationRefs/Leshy/`
    (leshy_walk.mp4, leshy_slam.mp4, frame sheets). Poses and timing were read off the frames by hand - no mocap.
-   **Walk (`LeshyAnimationSetup`):** 2.4 s cycle (was 3.2), wide stride on bent knees, big opposite arm swing, hips
    sink on contact and rise over the passing leg. Leg angles solved on the real rig for ankle targets: the planted
    ankle slides evenly (~0.9 m/s, +-5 cm in height), both feet down at contact (the old clip had a flight phase).
    `WalkSpeed` 1.05 -> 0.9, boss prefab `_walkClipSpeed` 0.9.
-   **Attack_Slam:** arms swing forward and straight overhead (0.55 s), trembling hold, trunk folds forward from the
    hips in ~0.35 s into a deep crouch, fists hit the ground ~1.8 m in front, slow heave up. `SlamHitTime` 2.15 ->
    1.58; boss prefab slam HitDelay 1.58, Duration 3.8, Reach 2 -> 1.7 (LeshyBossSetup updated to match).
-   **Fix:** `Pose.Hips` offsets were written in the Tripo Armature's axes (turned -90 deg about X), so "down" moved
    the hips forward and "forward" moved them up - now converted from model axes. This slightly changes the hips
    of Idle/Sweep/Roar/HitReact too (their offsets are small).
-   Checked in the editor: clips sampled numerically (feet, hands) and rendered as pose sheets; not yet played in
    Play Mode - developer to test the fight. Sweep/Roar/HitReact not re-animated (no references made).
-   **Fix - the player's hits did nothing (fists and held weapons):** when Hero.fbx was replaced by the Bogatyr, the
    scene-added sockets `B-handProp.R/.L` lost their parents (the hand bones are new objects in the FBX) and fell
    onto the Hero root - the strike capsules sat at the feet, so swings only reached the ground. Re-parented under
    `mixamorig:RightHand/LeftHand` with their old local offsets (the Tripo hand axes match Mixamo: fingers +Y), then
    NAV > Animation > Setup Hero Hand Grip moved them into the fist; WorldGenTest saved. Checked in Play Mode: fist
    hits land again ("Player hit ForestWolf ..."). After any future hero model swap re-check these two sockets.

### v0.1 --- 2026-12-06 (Developer's fix list: tree LODs, animals' animation, the boar, female shoulders, grass, aggro)

Developer's list (2026-12-06). **Uncommitted.**
-   **Deciduous trees lost trunks / leaves at a distance (`Editor/TreeLodSetup.cs`, NAV > World > Build Tree LODs):**
    three faults in the generated LOD1/LOD2 meshes: the decimator works on the whole mesh, so a small part collapsed
    (birch trunk 408 -> 12 triangles, NSK crowns -> 0) - each part now keeps >= 45 % / 25 % of its own triangles;
    leaves are never decimated (thinned cards left oaks bare, collapsed birch blobs smeared UVs) - the impostor is
    where the crown gets cheap; UVs were written 4D (zw = 0) - now in their own width (the tree shader read them);
    and the rebuilt mesh went into the old asset by CopySerialized, which left the editor drawing the old geometry -
    now written straight into the asset. Checked: all 4 levels of the 8 trees forced in turn - same tree on each.
-   **Wolf and deer animation:** the pack clips key every bone's *position* (pack proportions forced onto our meshes)
    and the deer mesh stood mid-stride with joints outside its legs. `ProjectTitle/BlenderScripts/fit_animal.py`
    (Blender headless): traces each leg's centre line in the mesh and puts the pack's leg joints on it at the pack's
    length ratios; deer (`bake`): bones laid along its legs, skinned, turned to the pack's rest stance and baked;
    wolf (`joints`): joints moved only; automatic weights (proximity weights if heat weighting fails). Unity:
    AnimalTripoSetup makes rotation-only copies of the pack clips (`<Animal>/Clips/`) in an override controller per
    animal (Wolf_NAV / Deer_NAV / Boar_NAV.overrideController). Checked in Play Mode: deer and wolf walk/run cleanly.
-   **Wild boar (new):** generated with Tripo (text to model, Smart Mesh, 10k faces, the developer's Tripo account),
    put on the pack dog's skeleton (`boar_prepare.py`: turned, scaled, neck/head joints onto its low head) and fitted
    like the wolf. `Art/Models/Creatures/Boar/`, `Prefabs/Creatures/WildBoar.prefab`, `WildBoarCreature.asset`
    (Wild Boar / Кабан, 60 HP, 16 damage, hostile but **peaceful until hit** - new CreatureDefinition flag
    `_peacefulUntilProvoked`; it calms down again when it loses the one who hit it), loot meat x2, hide, tusk (Fang)
    50 %, bone x2 50 %; spawns in Forest, Dense Forest, Birch Grove (2, groups 1-3); ragdoll 80 kg. Checked: it
    wanders, after a hit charges and bites.
-   **Female shoulders too wide:** the first fit moved her joints onto the Bogatyr's (his shoulders). Re-fit
    (`female_fit.py`): her joints stay hers, each bone only turned to his direction; his armature with her joint
    positions; CharacterAppearanceView.ApplyProportions puts each body's bone offsets on the shared skeleton when the
    body is applied (hips excluded). Shoulders 3.5 cm narrower a side, head 4.6 cm lower - as the model.
-   **GPU grass "ghostly" seen along the ground:** NAVGpuGrass had no depth passes - absent from the depth texture,
    so the screen-space haze/fog/snow/SSAO treated it as the far background. Blade geometry moved to HLSLINCLUDE,
    DepthOnly + DepthNormals passes added. Checked in Play Mode: solid at a grazing view.
-   **Enemies kept hunting a dead / respawned player:** a dead target was kept and re-chased once alive; no leash.
    Creature: a dead target is dropped (TargetGone/DropTarget), a target farther than max(40 m, 4 x detection) is
    lost. Checked: wolf attacking, player killed -> wolf searches, no target; respawned 300 m away -> not chased.
-   **Partner's fork (VitalikDen0/NAV, commits c61c2db + cb4240a on base 51259ce) adapted:** taken only where we had not
    changed the files since 51259ce: Art/Models/{Build, Items, Armor, Poi, Ores, Player(Gravestone)}, Art/Textures/Atlases,
    Materials/Atlases, Materials/Items + ToolStoneDark, Prefabs/{Build (37), Item, Armor, World/Poi}, the 5 ore rocks,
    Player/Gravestone (650 files incl. metas; LFS objects fetched from the fork; git remote `vitalik` added). His prefabs
    keep our components (Workbench, CookingStation, FireFlicker...) with a "Visual" model child. Checked: 481 prefabs,
    no missing script/material/mesh; stations, pieces, items, ores, POIs rendered fine. **Not taken:** his creatures
    (Meshy wolf/deer/upyr/volkolak/...), Hero_F, trees/bushes (AlphaClip foliage), swamp, editor scripts, Python tools -
    they would overwrite the developer's new models and the season/LOD work.
-   **V22 grass through floors:** `Core/GrassBlockers` (registry; BuildingPiece registers when placed); GpuGrassRenderer
    uploads up to 128 boxes (solid colliders' bounds) within 90 m to `_NAV_GrassBlockers`; NAVGpuGrass flattens blades
    inside a box (from 1 m below its bottom to its top - roofs above the ground don't count). Checked: foundations in
    tall grass - clean tops.
-   **C8 demo border:** BossHudController shows "These lands will open in the full game." (RU "Эти земли откроются в
    полной версии игры.") on entering a locked biome while the demo is on.
-   **Demo build 1.2.6:** bundleVersion 1.2.5 -> 1.2.6; Build Demo Config + Validate (OK, year OK); DemoConfig on for the
    build only (restored off). `Builds/NAV_v1.2.6_Demo/NAV.exe` (MainMenu + WorldGenTest, Win64): Succeeded, 0 errors,
    918 MB (the partner's textures), 20 min (grass shader variants). Smoke test NOT run (it plays the selected
    character's profile - T2 still open). Not checked by hand in the build.
-   **Video:** Shorts S71-S100 planned (artifact "Летопись NAV", rule: no placeholder music - the editor adds music),
    30 drafts in ProjectTitle/Video, VideoCapture keys added (day, daySpeed, snow/snow2, snowSeason, female, wide,
    grassDepth=0, grassBlock=0, noTrunk, provoke, dieAt/respawnDist, chase, small, demo, walkFor, centre=foe).
    Output: D:\Новые_SHORTS_NAV\<S>\ (video, narrator script, description).
-   **Female proportions, real fix (2026-12-06):** the ApplyProportions offsets never held in play - the humanoid
    Animator writes every human bone's offset from its Avatar each frame (and switching the controller rebinds it), so
    she still had the Bogatyr's skeleton. Now Hero_Female.fbx is imported Humanoid with its own avatar
    (Hero_FemaleAvatar, valid); catalog `_maleAvatar` / `_femaleAvatar`; CharacterAppearanceView.ApplyMotion sets the
    body's avatar (+ Rebind) before the mesh. Checked in play: LeftArm offset 0.108 (hers; his 0.134) holds after 1.5 s;
    idle and 2H attack fine; she is visibly narrower and shorter than him.
-   **Winter birches:** NAVSeasonLeafKeep (TreeWind.hlsl) clips all leaves at foliage <= 0.02 - the birch's blob crowns
    carry one UV per blob, so the noise was one value per tree and some trees kept whole brown crowns all winter.
-   **Shorts rendered (2026-12-06):** 37 Russian Shorts in D:\Новые_SHORTS_NAV (S71-S100 + backlog S57, S63, S64, S65,
    S67, S69, S70): video without voice/captions/music, narrator script, upload texts. Pipeline: drafts here ->
    F:\Dev\RebonkVideo\tools\shorts_dec.mjs (capture queue + generated compositions, music={0}) -> render_dec.sh.
    Not made: S68 (no mist on film), S58-S62, S66, E2-E18, S07-S41 gaps.
-   **Hand grip on the five-fingered heroes + female attacks (2026-12-06, developer: "Хват и женские атаки"):**
    HandGrip curled only the index chain (the old Mixamo hand carried four fingers on one chain) and about the hand's
    right axis, and the B-handProp sockets sat where the old hand's ring was - the new fist closed beside the handle.
    Now HandGrip curls all four finger chains (12 bones) about a per-hand grip axis taken from the model (little
    knuckle -> index knuckle, signed so a positive curl closes toward the thumb; `_rightAxis`/`_leftAxis`), the support
    hand's ring uses the same axis; Setup Hero Hand Grip measures the axes and puts each socket at the centre of the
    curled index ring, midway across the knuckles, its up along the grip axis. ~~Checked~~ - WRONG, see the next entry.
-   **Hand grip redone, fitted per body (2026-12-06, developer: "хват полное хрень", screenshot: open hand beside the
    handle):** checked from 8 angles on a plain background (only the hero + weapon rendered), the old grip was broken
    for both bodies: the fixed curl shut the fingers into a ~3 cm fist round handles 4-5 cm thick (stone sword handle
    = box 5.2 x 4.0 cm), fingertips came out through the wood, the thumb stood up, and the socket was measured on the
    hero's hand only - the warrior woman's hand is a quarter shorter (knuckles 10.4 cm from the wrist, his 14.1), so
    her handle sat past the fingertips. Now `HandGrip` fits each hand at runtime whenever the Animator's avatar
    changes (body swap): a handle cylinder (`_handleRadius` 2.1 cm) lies across the palm at the base of the fingers
    (knuckle line, `_palmDepth` 1.1 cm under the knuckle joints); from the rest pose each finger bone turns toward the
    palm a degree at a time until the next joint/tip is on the handle's surface (+`_fingerDepth` 0.8 cm; caps
    95/110/90 deg) - so fingers of any length wrap it; the thumb (new `_rightThumbRest`/`_leftThumbRest`, filled by
    Setup Hero Hand Grip) swings over the index finger's middle bone; the B-handProp socket moves to the cylinder's
    axis. Poses are stored per hand and blended in LateUpdate as before. `_curl` is now only used by the editor setup.
    Also `CharacterAppearanceView.ApplyMotion` carries the Animator parameters across the controller switch / Rebind
    (they were reset: a hero whose body was applied after equipping held the sword with an open hand).
    Checked (Play Mode, renders along the handle axis and from the gameplay camera): both bodies with the stone sword,
    stone axe (2H) and spear (polearm) - fingers wrap the handle, tips on its far side, weapon sits in the fist.
    Not checked: the left support hand on 2H/polearm close up, attacks frame by frame, other weapon handles thinner/
    thicker than ~4.5 cm (one fixed handle radius for all items).
-   **Grip was on the back of the hand (2026-12-07, developer: "рука берёт рукоять с внешней стороны"):** the curl
    axis sign came from a heuristic (index tip turned +30 deg nearer the thumb's base) that was wrong for the right
    hand: the fingers bent backwards and the handle lay on the back of the hand. `HandGripSetup.GripAxis` now asks
    the avatar: `PalmSide` poses a copy with HumanPoseHandler, "Index 1/2 Stretched" +1 -> -1, and the fingertip's
    move across the finger is the palm side; the axis is signed so a positive turn goes that way (right axis flipped
    to (-0.69,-0.14,-0.71), left unchanged). Re-run NAV > Animation > Setup Hero Hand Grip (done, scene saved).
    Held items measured by slicing every right-hand held prefab at the socket: the pack (LPW_*) models are centred
    on the socket axis; our six `*Axe_held` prefabs (one axe1H9 model) put the fist on the thick, tilted butt
    (7.5 cm, 3.7 cm off-axis) - model and MeleeHitbox moved by (0.022, -0.08, 0) so the fist is 8 cm higher, on a
    centred ~5.9 cm section. Pickaxes OK (2.9 cm handle). Checked (renders from the palm side / back of the hand /
    gameplay camera, both bodies): stone sword, stone axe, stone pickaxe, spear - handle inside the fist, knuckles
    outside. Open: WoodHammer_held - the model's handle is ~9.5 cm thick (head 23x36 cm), no fist closes round it.
    Female combat: HeroBodySetup.BakeFemaleCombat re-bakes 18 combat clips (1H/2H/polearm/shield attacks + mirrors,
    stances, full stances, bow) from the pack's HumanF@ clips with PlayerCombatAnimatorSetup's own Bake (twist curve,
    HitActive measured on HER swing) into Animations/Player/Combat/F_*.anim; PlayerAnimator_Female overrides them.
    Strike windows ~the male ones (1H right opens 0.1 s earlier). Checked with VideoCapture fights (stone sword vs
    wolf, fight=1.6): aimed like in play (follow cam, pitch 28) female 3/3 hits, kill at 2.7 s (male 4.2 s); with
    an orbit camera her higher swings pass over a wolf (1 hit in 9 s) - the swing tilts to the aim, so this is how
    aiming feels, not a bug. Unarmed (Brawler), crouch and swim stay the shared clips. Not checked: 2H/polearm by eye.

### v0.1 --- 2026-12-06 (PLANNING ONLY: skills with talent-tree perks)

Developer (RU): the team discussed the skill mechanic. **No code or Unity assets changed - documents only.**

-   Skills work as in Valheim (grow by use), **levels 0--100** (the first idea of 300 levels was dropped).
-   New layer: at levels **15, 30, 45, 60, 75, 90, 100** (7 stages) the player chooses **one of two perks** (Dota 2
    talent tree). Example: Woodcutting stage 1 - heavy-weapon (two-hander/axe) attack bonus **or** slashing damage bonus.
    Perks may be cross-skill.
-   Architecture consequence: combat needs a **modifier pipeline** (base + flat + percent with scopes: stat, weapon
    tag, damage type); perks are data (`SkillDefinition` / `SkillPerk` ScriptableObjects), ~154 perks for 11 skills.
-   Edited: `GDD_v0.1.md` (§7.1-7.3), `DEVELOPMENT_ROADMAP_v0.1.md` (new **Phase 7b**).
-   Open decisions (GDD §7.3): permanent vs respec, death penalty, demo scope, final skill list, link to settlers' trade skills.
-   Next: inspect the Phase 7 combat code for existing weapon tags / damage types before building the pipeline.

### v0.1 --- 2026-12-06 (PLANNING ONLY: skills - developer's decisions)

Documents only, nothing implemented. Developer's answers to the open questions:
1.  Perk choice is **permanent in the demo**; a **reset function is planned for the full game** (not designed).
2.  **Death penalty on skills stays** (Valheim-like).
3.  **Cross-bonuses are implemented.**
4.  **Steam demo: skills only up to level 20** (= only the first perk stage at level 15); **full game: levels 0-100, all 7 stages.** The cap is data/demo-config.
-   Edited: `GDD_v0.1.md` (§7.3 decisions, §7.4 still open), `DEVELOPMENT_ROADMAP_v0.1.md` (Phase 7b: demo cap, respec items),
    `STEAM_DEMO_PLAN.md` (new stage 1в).
-   Still open: final skill list and which skills go to the demo; weapon tags / damage types; link to settlers' trade skills; respec design.

### v0.1 --- 2026-12-06 (PLANNING ONLY: skill list, perk draft, combat code check)

Documents only, **no code written** (developer: "код пока не пиши, делаем подробный план").
-   **Skill list:** Valheim's skills that have a mechanic in NAV, **all in the demo** (14): Swords, Knives, Clubs, Spears, Axes, Bows,
    Unarmed, Blocking, Woodcutting, Pickaxes, Run, Jump, Sneak, Swim. Not taken (no mechanic): Crossbows, magic, Ride, Fishing,
    Exploration; Farming later; a boat skill undecided.
-   **Combat code check:** exists - `WeaponClass` (12), `WeaponAttackStyle`, `ToolType`, `WeaponDefinition` (damage, range, cooldown,
    stamina, unclean multiplier, block/parry, bow draw). **Missing:** damage types, weapon tags, any modifier pipeline; damage is a single
    float (`IDamageable.TakeDamage(float)`). Plan: `DamageType` data on `WeaponDefinition` (default by class), tags derived from existing
    fields, modifier pipeline with scopes; hook points listed in `SKILLS_AND_PERKS_v0.1.md` §3.
-   **New:** `SKILLS_AND_PERKS_v0.1.md` - rules, skill table, code check, stat vocabulary, **first draft of all 196 perks** (flagged as
    provisional; to be finalised). Perks needing mechanics that do not exist yet are marked with a dagger; none is in stage 15 (the demo).
-   Edited: `GDD_v0.1.md` (§7.4-7.5), `DEVELOPMENT_ROADMAP_v0.1.md` (Phase 7b), `STEAM_DEMO_PLAN.md` (stage 1в).

### v0.1 --- 2026-12-06 (PLANNING ONLY: skills window as a tab of the inventory window)

Documents only, no code. Developer's idea: the skills window is the **inventory window with two tabs, "Inventory" and "Skills"**.
-   Checked first: `InventoryUIController` (UI Toolkit, left-anchored so crafting/chest panels sit on the right, `NAVTheme.uss` kit,
    chest/gravestone panel force-opens the inventory via `Show()` and closes with it, inventory key does the build menu in build mode).
-   Designed in `SKILLS_AND_PERKS_v0.1.md` §6: tab strip, separate `SkillsPanel`, screen 1 (list of 14 skills), screen 2 (one skill, 7-stage perk
    ladder, two cards per stage, locked/available/chosen, confirmation that the choice is permanent), new key (proposed `K`), Skills tab
    disabled while a chest/gravestone is open, HUD toasts (level-up, new perk choice, skills dropped after death), demo shows stages
    above level 20 as locked ("???", "opens in the full game").
-   Edited: `SKILLS_AND_PERKS_v0.1.md` (new §6, open items now §7), `GDD_v0.1.md` (§7.5 Skills window, open items §7.6),
    `DEVELOPMENT_ROADMAP_v0.1.md` (Phase 7b UI items), `STEAM_DEMO_PLAN.md` (stage 1в).
-   To decide: tab key, locked stages in the demo ("???" recommended vs hidden), perk icons (shared set by stat recommended vs unique).
-   **Decided 2026-12-06 (skills window):** Skills tab key = `K`; locked stages shown as "???" in the demo; perk icons = a shared set by stat
    (not 196 unique), 14 own skill icons. Recorded in `SKILLS_AND_PERKS_v0.1.md` §6.8 and the roadmap.

### v0.1 --- 2026-12-06 (PLANNING ONLY: UI resolution adaptation noted)

Documents only. Developer: a tester on a **32:9** monitor saw icons that do not change size and look very small; the inventory window and
HUD must later be adapted to resolutions. Checked the config: both PanelSettings = Scale With Screen Size, 1200x800, match width - cause
not found, not reproduced. Recorded in Technical Debt, ROADMAP Phase 16 (UI polish) and Phase 7b (Skills tab follows the same rule),
STEAM_DEMO_PLAN stage 3, `SKILLS_AND_PERKS_v0.1.md` §6.7.

### v0.1 --- 2026-12-06 (PLANNING ONLY: skill XP curve)

Documents only. Developer's idea (MMO-style: smooth growth, a pause, growth, a pause) accepted. Curve: Valheim-like base
`0.5 x (L+1)^1.5 + 0.5` (~20 300 XP to level 100) x a "saw" inside every perk segment (15/30/45/60/75/90/100): x0.55 for the 3 levels after a perk,
x1.0 in the middle, x1.7 for the last 4 before the next perk, normalised. Calculated: level 15 ~230 XP, 20 ~360, 30 ~1 100, 60 ~5 800.
Numbers are starting values, to be tuned in tests. Death penalty never drops a skill below its last perk level. Data in `SkillDefinition`,
per-skill growth-speed factor. Still open: XP per action, anti-farm. Written to `SKILLS_AND_PERKS_v0.1.md` §7, GDD §7.1, ROADMAP Phase 7b.

### v0.1 --- 2026-12-06 (PLANNING ONLY: skill XP sources and anti-farm)

Documents only. XP table accepted: 1 XP per melee/bow/pick/axe hit, +3 per kill (+25 boss), +5 per felled tree / fully mined node, block 1 / parry 3,
run 0.1/s, jump 0.4 (interval 2 s + 2 m), sneak 0.05/s (+1 near an unaware creature), swim 0.1/s. Anti-farm: 25 XP cap per creature, soft cap 60 XP/min per
skill (x0.5 then x0.25), training dummy x0.3 up to level 15. Code hooks exist (`PlayerCombat.HitLanded/DamageReceived`, `Creature.Died`, `ResourceNode`,
`FallingTree.AnyFelled`, `PlayerMotor` flags, `JumpRequested`); `CreatureDefinition` has no tier field (no difficulty multiplier yet).
Written to `SKILLS_AND_PERKS_v0.1.md` §7.1, GDD §7.1, ROADMAP Phase 7b. Numbers are starting values, tuned in tests.

### v0.1 --- 2026-12-06 (PLANNING ONLY: the 28 demo perks (stage 15) reviewed)

Documents only. The demo shows only stage 15, so its 28 perks were reviewed: values raised ~a third (e.g. damage +6% -> +8%, stamina -10% -> -15%, movement
perks made noticeable), the "damage or stamina" pattern broken up, cross-bonuses added at stage 15 for Knives (sneak), Axes (woodcutting), Pickaxes (piercing damage),
Run (jump); Woodcutting kept exactly as the developer's example. Displaced perks moved to later stages of their own skills (Knives 45, Axes 30, Pickaxes 30, Run 30).
Stages 30-100 to be re-tuned after the demo test. Written to `SKILLS_AND_PERKS_v0.1.md` §5 and STEAM_DEMO_PLAN stage 1в.

### v0.1 --- 2026-12-06 (PLANNING ONLY: modifier pipeline plan; jumping will cost stamina)

Documents only. Read the code at every hook point and wrote `MODIFIER_PIPELINE_PLAN_v0.1.md`: formula `(base + flat) x (1 + percent)` with per-stat limits, `StatContainer` (pure C#),
`PlayerStats`, scopes (weapon class/tags/damage type/tool/unclean target), sources (skills, food, armour), nothing saved, steps P1-P6.
Findings: **jumping has no stamina cost** (decided: add one, Valheim-like, 5-8, data value - needed for the Jump skill and the `jump stamina` perks, incl. two demo perks);
gathering uses whole hits (fractional-hit accumulator on the player); food uses a "set bonus" slot (becomes a source); attack speed lives in cooldown + animation speed (scaled together);
`WeaponDefinition.Range` may not lengthen the contact hitbox (check in P3). Recorded in ROADMAP Phase 7b, GDD §7.4a.

### v0.1 --- 2026-12-11 (Developer's Tripo models: ruins, shrine, boss arena stones, bed, dead tree, hummocks)

Developer (2026-12-11): models made in Tripo from the prompt pages "руины и святилища" and "оставшиеся заглушки",
folder `Модели_демо_навь` (17 zips). **Uncommitted.**
-   **Models:** `Art/Models/Props/NAV_<Key>.fbx` + `.png` (base colour only; Tripo normalises to a 1 m box, pivot at the
    base centre, metres, 600-4900 triangles). Keys: Menhir_A/B, StandingStone_A/B, Trilith_A (whole) / _B (half fallen),
    Altar_A (whole) / _B (split), RingStone_A/B, Idol_A (one face) / _B (four faces), WoodBed_A (birds, fur) / _B (sun,
    folded blanket - not used), DeadTree, Hummock_A (sedge) / _B (moss). Import: no materials/animation; textures 2048
    (small stones and hummocks 1024). Materials `Materials/Props/NAV_<Key>.mat` (URP Lit).
-   **`Editor/TripoProps.cs`** (new): sizing/placing helpers + menu **NAV > World > Apply Tripo Props** - rebuilds every
    prefab below in place (same GUIDs), then re-runs Set Up Tree Wind.
-   **POIs (`HybridWorldSetup.BuildPoiPrefab`):** Ruins - three layouts in one prefab (ring of 6 standing stones + altar;
    ring with a trilith gateway + split altar; broken ring + half-fallen trilith); Shrine - idol A or B in a ring of 8 low
    stones; Boss arena slot (all 4 arena slots share it) - 8 dark menhirs, 5-5.6 m, carved face to the centre. MeshColliders
    of the models. Replaces the partner's single-mesh "Visual" and the primitive colliders (his Poi_Ruins/Shrine/
    BossArenaSlot.fbx with their materials and textures were deleted at the developer's request, 15 assets; Poi_Shipwreck
    unchanged - no new ladya yet).
-   **`World/Generation/PoiVariants.cs`** (new, runtime): keeps one "Variant…" child per instance, picked by a hash of the
    world position (same for every player of a seed, nothing saved).
-   **Bed (`BedSetup`):** Tripo bed A scaled (1.75, 1.81, 2.1): 1.11 x 1.14 x 2.10 m, mattress top at the body top (0.5 m),
    headboard at -Z as before; colliders, BuildingPiece, Bed unchanged; icon re-rendered. Cubes remain as fallback.
-   **Swamp (`SwampSetup`):** DeadTree_A/B/C from one model (7.5 / 9 / 5.5 m, each turned and leaned differently),
    capsule fitted to the thicker trunk (r = 0.06 h, lower 40 %); Hummock = model A; new `Hummock_Mossy` (model B) in the
    swamp decor (density 0.15).
-   **Checked:** compiles; prefabs rendered in the editor (every ruins/shrine variant, arena from its centre, bed, tree,
    hummocks) - sizes as specified. **Not checked:** in Play Mode (variant pick, walking into the stones, sleeping in the
    new bed). Open: shipwreck (ladya), birches, reeds, flowers still placeholders; WoodBed_B unused.

### v0.1 --- 2026-12-11 (Skills start: modifier pipeline step P1 - the core; planning docs pulled from GitHub)

Developer: "скачай все новые планы и начни с реализации навыков". **Uncommitted.**
-   **Pulled** origin/main 76f9d4d (3 doc-only commits of 2026-12-06/07: SKILLS_AND_PERKS_v0.1, MODIFIER_PIPELINE_PLAN_v0.1,
    VILLAGE_PLAN_v0.2, GDD/ROADMAP/STEAM_DEMO_PLAN/PROJECT_STATE edits) by fast-forward with autostash; the only clash was this file's
    change log - both sides kept (the 06-07.12 notes, then the planning entries, then the 11.12 Tripo entry). Local work untouched.
-   **P1 - modifier core (`Scripts/Gameplay/Stats/`, namespace `NAV.Gameplay.Stats`):** `StatId` (22 stats, explicit values),
    `ModifierOperation` (Flat / Percent as a fraction), `DamageType` (Slash/Pierce/Blunt - filled into weapons in P2), `WeaponTags`
    (flags, derived in P2), `StatQuery` (weapon class, tags, damage type, tool, target is нечисть), `StatScope` (filters; entries inside
    a filter are alternatives, filters combine; empty = always), `StatModifier`, `StatDefinition` + `StatDefinitionSet` asset type
    (min/max/round), `StatContainer` (pure C#: sources by key, SetSource replaces, RemoveSource, Changed, Get = (base + flat) x
    (1 + percent) clamped by limits; with no modifiers the base comes back untouched; unscoped sums cached per change, Get allocates
    nothing; Explain for the future `stat` console command). Nothing in the game uses it yet - the game is unchanged.
-   **Checks:** `Editor/StatSanityChecks.cs` - 31 assertions on every recompile (the project has no asmdefs, so Test Runner tests would
    need an architecture change; same approach as Item/Inventory/Crafting checks). All passed.
-   **Next:** P2 - `DamageType` field in WeaponDefinition (default from WeaponClass) and tag derivation, checked over all weapons.

### v0.1 --- 2026-12-11 (Modifier pipeline step P2: damage types and weapon tags)

Developer: "Да" (go on to P2). **Uncommitted. The game is unchanged.**
-   `WeaponDefinition._damageType` (DamageType, None = follow the class) + `DamageTypeOverride`; no asset was edited - all 170 weapons
    use the class default.
-   `Scripts/Gameplay/Stats/WeaponStats.cs`: `DamageTypeOf` (Sword/Greatsword/HandAxe/BattleAxe slash; Dagger/Spear/Bow pierce;
    Mace/Warhammer/Unarmed/Shield blunt; Tool by the item's ToolType - axe slash, pickaxe pierce, hammer blunt), `TagsOf` (swing tag
    from AttackStyle, Ranged for bows, Axe for hand/battle axes and the axe tool, Tool only on a resource), `QueryFor(weapon, itemTool,
    onResource, targetIsUnclean)` - what P3/P5 hooks will pass to StatContainer.Get. No weapon = fists.
-   `Editor/WeaponStatsReport.cs` - NAV > Stats > Report Weapon Tags: 170 weapons, 12 groups, 0 problems. Note: HandAxe weapons swing
    two-handed (AttackStyle.TwoHanded), so [TwoHanded] perks also apply to them.
-   `StatSanityChecks` + 11 derivation checks (axe in a fight vs on a tree, pickaxe, spear, bow, override, fists, unclean): all pass.
-   **Next:** P3 - `PlayerStats` on the player and the combat hooks (damage, attack stamina, attack speed, block, parry, armour) + check
    whether `Range` really lengthens a melee hit.

### v0.1 --- 2026-12-11 (Modifier pipeline step P3: PlayerStats and the combat hooks; Tripo props made readable)

Developer: "Делай" (P3). **Uncommitted. With no modifiers the game is unchanged (checked in Play Mode).**
-   `Gameplay/Stats/PlayerStats.cs` (MonoBehaviour on the player): owns the StatContainer with limits from
    `ScriptableObjects/Stats/StatDefinitions.asset`; `Get`, `SetSource`, `RemoveSource`, `Changed`, static `Read(stats, ...)` for optional refs.
-   `Editor/StatSetup.cs` - NAV > Stats > Build Stat Definitions: writes the limits (starting values: attack speed 0.5-2, block
    reduction <= 0.9, parry window <= 0.6 s, range <= 6 m, stealth 0.2-2, minimums elsewhere) and adds PlayerStats to the player
    (`Player` in WorldGenTest, not a prefab - scene saved).
-   `PlayerCombat` hooks (optional `_stats`, else GetComponent): damage at the hit from the raw base with the target's нечисть flag (the
    silver weapon's own multiplier stays separate), attack stamina computed once (check + spend), attack speed (cooldown / speed,
    fallback hit window paced, `SwingSpeed` for presentation), reach, block reduction, block stamina, parry window, armour (worn +
    modifiers -> ArmorMath). Query = `WeaponStats.QueryFor(weapon, held item's ToolType)`, captured per swing.
-   **Finding 5 (Range):** contact hits never used `WeaponDefinition.Range` (only the crosshair, the ray fallback and the gathering aim
    assist did). Reach perks now lengthen the striking capsules by (Range after modifiers - weapon Range) past the tip; fists stretch
    forward. Aim checks read Range through the pipeline.
-   `PlayerAnimator` attack speed x `SwingSpeed`; `HitFeedback` whoosh strike time / `SwingSpeed`.
-   **Checked in Play Mode** (reflection driver: HandleAttack, Strike on a temporary CombatDummy, TakeDamage, block/parry), fists:
    base - stamina 6, cooldown 0.5, damage 4, hit 10 -> 10, block 10 -> 8.5 (8 stamina), 0.2 s after block-start not a parry;
    with test modifiers (+50 % dmg, -50 % stamina, speed x2, +1 m reach, +10 armour, block +20 %, block stamina -50 %, parry +0.3 s) -
    3, 0.25, 6, 2.5, 1.681 (4 stamina), parried; source removed - base again. No errors. Not checked by eye: the faster swing animation.
-   **Fix for today's Tripo props:** the in-game NavMesh builder reads the POI MeshColliders and warned "does not allow read access ...
    will not work in player" - all 17 `Art/Models/Props` FBX now import Read/Write enabled (in a build the stones would have been missing
    from the NavMesh).
-   Test save from this run: `78e35893-ded9-4f31-b737-7fcfc1a41dff` (developer to delete).
-   **Next:** P4 - movement/stamina/health hooks, food as a modifier source, stamina cost for jumping.

### v0.1 --- 2026-12-11 (Modifier pipeline step P4: movement, stamina, health, food as a source; jumping costs stamina)

Developer: "Делай" (P4). **Uncommitted. Gameplay change: a jump on land costs 6 stamina; everything else unchanged with no modifiers.**
-   `PlayerHealth`: MaxHealth via PlayerStats (StatId.MaxHealth); `SetBonusMaxHealth` kept - with PlayerStats it sets source `food.health`
    (Flat), without it adds as before; PlayerStats.Changed clamps current health down to a smaller max and raises Changed (HUD).
-   `PlayerStamina`: MaxStamina (food -> `food.stamina`), StaminaRegen, SprintStamina, SwimStamina (moving and idle), `JumpCost` /
    `TrySpendJump()`; Changed clamps current stamina. Overload drain untouched (no stat for it).
-   `PlayerStaminaStats._jumpStaminaCost = 6` (GDD §7.4a, 5-8 range; tune in play; existing asset picks up the default).
-   `PlayerMotor`: SprintSpeed (on SprintSpeedMultiplier), CrouchSpeed, SwimSpeed, JumpHeight, Stealth (crouched visibility only - the
    Sneak skill is about crouching; standing stays 1). Ground jump needs `TrySpendJump()`; swimming up onto a bank stays free. New event
    `Jumped` (for the Jump skill's XP). The jump animation follows IsGrounded, so a refused jump shows nothing.
-   **Checked in Play Mode:** base - sprint 10/s, swim 3/s, afloat 1/s, regen 15/s (30 in 2 s), jump refused at 3 stamina, costs 6 at
    50, max HP 100 / stamina 100; food wrapper +25/+30 -> 125/130 with sources food.health/food.stamina, removed -> 100/100 and current
    values clamped from 125/130; test modifiers (-50 % sprint/swim/jump stamina, +20 % regen, +10 HP, +15 stamina) -> 5, 1.5, 0.5, 36,
    jump at 3 allowed (cost 3), 110/115; removed -> base. Real frames: queued jump with 2 stamina (regen delay on) - no jump; with ~48 -
    jumped once. No errors.
-   Test saves from these runs: `e8e94512-08ed-4768-a90e-c3c0d97453ba`, `d14cc196-e781-49ec-bcc0-77f1a1248718` (developer to delete).
-   **Next:** P5 - gathering (fractional-hit accumulator in ResourceNode for GatherDamage) and the bow (draw time, arrow speed, damage at
    the hit in ArrowProjectile).

### v0.1 --- 2026-12-11 (Modifier pipeline step P5: gathering and the bow)

Developer: "Да" (P5). **Uncommitted. Unchanged with no modifiers (checked in Play Mode).**
-   `Gameplay/Stats/FractionalHits.cs`: per-ToolType carry of fractional gather hits (deterministic, float tolerance); a whole value
    passes through. `PlayerStats.GatherCarry` / `GatherHits(tool, baseHits, query)`.
-   `ResourceNode.TryGather`: hits = 1 + tool-tier bonus as before, then (player with PlayerStats, node needs a tool) through
    GatherDamage with `WeaponStats.QueryFor(held weapon, required tool, onResource: true)`, min 1; the network path still gets an int.
-   `PlayerArchery`: `DrawSeconds` property (DrawTime after modifiers; draw progress and `PlayerAnimator`'s BowDrawSpeed use it), shot
    stamina computed when the draw starts and that same number spent on the loose, arrow speed via ProjectileSpeed; the raw damage
    (bow + arrow) x draw is passed on. `ArrowProjectile`: Damage modifiers at the hit (query = the bow + the target's нечисть flag), then
    the bow's own unclean multiplier as before.
-   `StatSanityChecks` + 4 FractionalHits checks (25 x 1.12 = 28, whole passes, 1.5 + 1.5, carries per tool) - all pass.
-   **Checked in Play Mode:** stone pickaxe on a 10-hit rock - base 1, 1; +50 % (pickaxe scope) 1, 2, 1, 2; an axe-scoped bonus with the
    pickaxe 1; removed 1 (rock depleted, its drops are on the ground). Stone axe +50 % (axe scope), one hit on each of 4 trees: 1, 2, 1, 2,
    carry back to 0. Hunting bow: draw 0.9 s, with -20 % DrawTime 0.72, removed 0.9. Real arrow flight into a temporary dummy: raw 10 ->
    10; with +50 % bow damage and +100 % vs нечисть (dummy is not) -> 15. No errors.
-   **Open (not demo):** `atk_stamina[Axe-tool]` (Woodcutting stage 45) - swing stamina is paid before we know the swing lands on a
    tree; decide when stages 30+ are authored (e.g. refund part of it on a resource hit).
-   Test save: `8c1a68fc-f903-4b2d-9df8-bd78bcb210f5` (developer to delete).
-   **Next:** P6 - dev console `stat <id>` (breakdown by source) and `stat add/remove` for manual checks; then the skills themselves.

### v0.1 --- 2026-12-11 (Modifier pipeline step P6: the `stat` console commands - pipeline complete)

Developer: "Да" (P6). **Uncommitted.**
-   `UI/StatConsoleCommands.cs` (registered by DevConsoleUI.RegisterCommands; DevConsole lives in UI, so the gameplay code doesn't know
    the console): `stat` (modified stats + sources), `stat <id>` (StatContainer.Explain for the weapon in hand: base, each modifier and
    whether it applies here, limits, result), `stat add <id> <value>[%] [scope words]` (source "console"; class / tag / damage type /
    tool:X / unclean), `stat remove [n|all]`, `stat list` (sources, console modifiers, gather carry). Bases from the player's own data:
    `PlayerHealth.BaseMaxHealth`, `PlayerStamina.BaseStats`, `PlayerMotor.BaseSprintSpeed/BaseCrouchSpeed/BaseSwimSpeed/BaseJumpHeight/
    BaseCrouchVisibility`, the weapon in hand. Explain prints unbounded limits as "no max".
-   Checked in Play Mode (DevConsole.Execute, 16 lines): breakdowns, scoped modifiers shown "(not here)" for fists, armour +3 -> 3,
    remove by number / all, wrong id and wrong scope word explained with the usage. No errors.
-   Manual test plan for the developer: MODIFIER_PIPELINE_PLAN §5 after P6 (8 console steps).
-   **The modifier pipeline (P1-P6) is complete.** ROADMAP Phase 7b item checked. Next: the skills themselves (Phase 7b) - first
    vertical cut per the roadmap: SkillDefinition / SkillPerk data, PlayerSkills state, XP from actions, base bonus through PlayerStats,
    save in the character profile.
-   Test save: `49967dc9-6383-47bf-82b6-0daf74c40fc5` (developer to delete).

### v0.1 --- 2026-12-11 (Skills - first vertical cut: Swords, Woodcutting, Run)

Developer: "Да" (start the skills). **Uncommitted. Checked in Play Mode.** ROADMAP Phase 7b, SKILLS_AND_PERKS_v0.1.md.
-   **Data (`Scripts/Gameplay/Skills/`):** `SkillDefinition` (id, name/description = localisation keys, icon, group, SkillActivity
    flags, weapon classes, gather tool, growth factor, base bonus at level 100 as StatModifiers, perk stages), `SkillPerk` /
    `SkillPerkStage` (two options; † perks have no modifiers and NeedsMechanic - not choosable), `SkillSettings` (curve, XP per action,
    anti-farm, death), `SkillDatabase`.
-   **Curve** = the plan's: Base(L) x saw (first 3 levels of each segment x0.55, last 4 x1.7) x k (total = Valheim's). Measured: levels
    0-16 cost 0.5, 0.9, 1.5, 3.9 ... 31.6, 35.5, 39.6, 43.8, 15.6, 17.1; total to 15 = 231, 20 = 358, 30 = 1115, 60 = 5802, 100 = 20301.
-   **`PlayerSkills`** (on the player): level/XP/chosen perks per skill; AddXp (x growth factor, per-creature cap 25 per skill - bosses
    exempt, soft cap 60/min then 50 %, 120/min then 25 %), level cap = `DemoMode.SkillLevelCap` (new `DemoConfig._skillLevelCap` = 20;
    100 when the demo is off); `ChoosePerk` (permanent); modifiers on PlayerStats as source `skill:<id>` = base bonus x level/100 +
    chosen perks; death (PlayerHealth.Died) takes 5 % of each skill's level, never below its last chosen perk's level; events
    LevelChanged, PerkChoiceAvailable, PerkChosen, SkillsLost; save/restore keeping unknown ids.
-   **`SkillXpSources`** (on the player), generic by SkillActivity: weapon hits on living targets (melee and arrows; kill +3, boss kill
    +25 uncapped; training dummy x0.3 and only below 15), counted tool hits on resources (+1) and felling (FallingTree.AnyFelled, +5) /
    mining out (ResourceNode.Depleted, pickaxe, +5), block (1, max once a second) / parry (3), sprint 0.1/s, sneak 0.05/s, swim 0.1/s,
    jump 0.4 (2 s and 2 m apart). Not yet: bow-miss XP, "came close to an unaware creature".
-   **Save:** `SkillSaveData` (Id, Level, Xp, Perks by stage: -1/0/1) in `CharacterStateSaveData.Skills` (profile FormatVersion 1 -> 2,
    additive) and `PlayerSaveData.Skills` (no-character worlds); SaveManager.BuildState / ApplyState (skills before health) / ToState.
-   **Editor:** `Editor/SkillSetup.cs` - NAV > Skills > Build Skills: SkillSettings, the 3 skills with all 7 stages from §5.1 / §5.9 /
    §5.11 (base bonuses at 100 - my starting values, the plan has only the idea: Swords +50 % damage and -15 % attack stamina with
    swords; Woodcutting +50 % gather damage with the axe; Run -33 % sprint stamina, +10 % sprint speed), the database, PlayerSkills +
    SkillXpSources on Player (WorldGenTest saved).
-   **UI:** HUD line (BossHudController): "Мечи: 12" (at most every 6 s per skill), "Новый выбор баффа: Мечи", "Навыки немного
    снизились." Console (`UI/SkillConsoleCommands.cs`): `skills`, `skill <id> [level]`, `skill xp <id> <n>`, `skill die`,
    `perk <id> <stage> <A|B>` - the way to choose perks until the Skills tab. RU strings: 88 added to Resources/Localization/Strings.json.
-   **Checked in Play Mode:** axe on a tree - 3 hits incl. the felling one = 3 XP, the fall +5 (level 0 -> 4); sword on a dummy x0.3;
    40 sword hits on one (healed) wolf = exactly 25 XP; perk refused below 15, chosen at 15, † perk refused, stages above the level
    locked; Swords 75 + perk: damage 15 -> 21.8 (+37.5 % +8 %); Run 20: sprint stamina 10 -> 9.34; death: Swords 75.4 -> 71.7, at 15
    with the perk stays 15, Run 20 -> 19; save JSON -> reset -> ApplyState restores levels, XP, choices and the bonuses. Found and fixed:
    the blow that fells a tree gave no XP (the node was already inactive). Not seen by eye: the HUD messages.
-   Test saves: `cae43a87-4ee4-4740-b011-ee951b2a905d`, `ee531d25-1c33-4ae7-a31b-26327700043c` (developer to delete; no character
    profile was written).
-   **Next:** the Skills tab (inventory window, K key, perk cards, "???" above the demo cap - §6), then the other 11 skills as data
    (their XP sources already exist), then the death-penalty / XP numbers in a playtest.

### v0.1 --- 2026-12-11 (Skills tab in the inventory window)

Developer: "Да" (Skills tab); key decided **J** (K is Crafting). **Uncommitted. Checked in Play Mode with screenshots.**
-   **Input:** new action `Player/ToggleSkills` = `<Keyboard>/j` in `Assets/InputSystem_Actions.inputactions`; PlayerInputHandler reads it as
    optional (`ToggleSkillsPerformed`); Settings > Controls row "Skills" (rebindable).
-   **InventoryUIController:** tab strip "Инвентарь | Навыки" under the title plaque (title follows the tab); the grid + footer hide on
    the Skills tab; I opens the window on the last tab, J opens it on Skills (J again closes, J with Inventory shown switches);
    `Show()` (only the chest/gravestone calls it) forces Inventory; the Skills tab is greyed while a container is open; tab label
    "Навыки (!)" while a perk choice waits. `GravestoneUIController.IsOpen` added.
-   **`UI/SkillsPanel.cs` (+ `SkillsPanel.uss`, linked in InventoryPanel.uxml):** screen 1 - groups Оружие / Защита и добыча / Движение,
    badge (first letter on Badge.png until skill icons exist), name, "Ур. N", XP bar (live, 4 Hz), (!) and a gold row for a waiting
    choice; hover = ItemTooltip card (description, current base bonus, XP). Click -> screen 2: Back, title, XP bar/numbers, "Бонус
    сейчас", the 7 stages - "выберите один" (gold cards, click -> confirmation "Выбрать «…»? Выбор нельзя изменить." -> ChoosePerk),
    "выбрано" (chosen card gold, the other dimmed), "откроется на N уровне" ("???" cards), "откроется в полной версии игры" above the
    demo cap; † perks shown with † and not clickable; card hover = perk tooltip with its modifiers.
-   **`UI/StatText.cs`:** a modifier as text ("+7,5% силы удара по дереву и камню (топор по деревьям)"); `StatScope` got read-only
    accessors for it. `ItemTooltip.ShowText` - the same card for non-items.
-   **RU strings:** 61 more in Strings.json (tab, states, stat names, scopes).
-   **Checked in Play Mode:** list (3 skills, bars, (!) on Woodcutting 15 and on the tab), detail of Woodcutting (bonus line, stage 15
    choose, stage 30 locked), confirmation dialog, pressing "Выбрать" via a submit event -> choice saved, card gold, (!) gone;
    key logic J/I/container: all as designed. No errors. Not checked: real mouse hover/click, rebinding J in Settings, 32:9.
-   **Seen, not changed:** the first-steps hint box (HintsUI, top-left) sits over the window's top and hides the tabs while a hint
    shows - it already covered the inventory title before.
-   Test save: `a5b6754c-66e1-4818-ab4f-f78f7a0363da` (developer to delete).
-   **Next:** the other 11 skills as data (Knives, Clubs, Spears, Axes, Bows, Unarmed, Blocking, Mining, Jump, Sneak, Swim - their XP
    sources exist); skill icons; numbers in a playtest.

### v0.1 --- 2026-12-11 (All 14 skills as data)

Developer: "Дада" (add the other 11 skills). **Uncommitted. Checked in Play Mode.**
-   `Editor/SkillSetup.cs` now builds all 14 skills of SKILLS_AND_PERKS §2 with their 7 stages from §5.2-5.14: Knives, Clubs, Spears,
    Axes, Bows, Unarmed (WeaponHit by class), Blocking (Block), Mining (Gather, pickaxe), Jump, Sneak, Swim - plus the earlier Swords,
    Woodcutting, Run. 196 perks, 21 marked † (NeedsMechanic: ambush/finishing damage, stun, armour piercing, arrow saving, double yield,
    extra wood, fall damage, breath, cold, combo, riposte); **none at stage 15** (demo-safe, as the plan says). Order in the tab follows §2.
    Base bonuses at 100 (starting values, mine - the plan gives only the idea): weapon skills +50 % damage / -15 % attack stamina with
    their weapons (Bows: -25 % draw time instead); Blocking +25 % block, -30 % block stamina; Mining +50 % gather damage with the pickaxe;
    Jump -30 % jump stamina, +15 % height; Sneak noticed 30 % closer, +15 % crouched speed; Swim -40 % swim stamina, +15 % speed.
    Jump stage 75 B renamed "Springy Legs" in English ("Spring" is the season's key; RU "Пружина").
-   RU strings: 248 + 7 more in Strings.json (skill names, descriptions, perk names/descriptions). Note: the first append was checked
    case-insensitively and skipped "Knives/Spears/Axes/Bows" (lowercase scope words existed) - fixed with an ordinal re-check.
-   **Checked in Play Mode:** XP from real hits through PlayerCombat.Strike - fists on a wolf 4 hits = 4 (Unarmed), 2 hits each with a
    dagger / one-handed hammer / spear = 2 (Knives / Clubs / Spears), battle axe = 8 (each hit killed the healed wolf: 1 + 3), a block +
    a parry = 4 (Blocking), 2 pickaxe hits = 2 (Mining), a jump = 0.4 (Jump), an arrow into the dummy = 0.3 (Bows, dummy x0.3); the
    Skills tab lists all 14 in three groups, names in Russian. No errors.
-   Test saves: `16ede926-b1bc-4fe9-8f30-c9ef1fb4a60f`, `a445ea95-bbbf-450f-b743-c2de7aa21167` (developer to delete).
-   **Next:** skill icons (14) and perk icons (a shared set by stat, §6.8); the numbers in a playtest (XP rates, base bonuses, death
    penalty); the † mechanics for the full game.

### v0.1 --- 2026-12-11 (Skill and perk icons - gold glyphs)

Developer: "Делай" (icons). **Uncommitted. Checked in Play Mode with screenshots.** No image AI is configured in Unity (fal / OpenRouter without
keys) and no paid service was used: the icons are drawn in code.
-   `ProjectTitle/IconScripts/GlyphIcons.cs` (+ README): System.Drawing generator - 128 px, transparent, gold gradient, dark outline, soft
    shadow. 24 glyphs in `Assets/NAV/Art/Icons/Skills/Glyph_*.png` (imported as sprites by SkillSetup): skills - Sword, Dagger, Mace,
    Spear, Axe, Bow, Fist, Shield, Logs, Pickaxe, Boot, JumpUp, Eye, Waves; perks by stat - Chevrons (attack speed), Bolt (stamina),
    Reach, Hourglass (parry window; also † perks = "later"), Armor, Heart, Regen, Footprints, Arrow, Ward (against the unclean).
    The game's item icons were tried first - the bow is barely visible and gold-on-gold badges read badly, so all 14 skills use glyphs.
-   `SkillSetup`: skill icons by id; perk icon = its first modifier's stat (Ward for unclean-scoped, Hourglass for †) - 14/14 skills,
    196/196 perks. `SkillDefinition.EditorSetIcon`, `SkillPerk.WithIcon`.
-   Skills tab: the badge is the kit's dark Slot frame with the glyph (26 px); perk cards show a 20 px icon before the name; tooltips
    show the icon.
-   Placeholders until painted icons exist (a prompt page for ChatGPT can be made, as for the ruins).
-   Test save: `aaba65e7-33ac-45ac-99ed-a95bcbf198e2` (developer to delete).

### v0.1 --- 2026-12-11 (Skills: future perk stages hidden; level-up cards under the minimap)

Developer: hide when the next perk comes; show level-ups at the right under the map. **Uncommitted. Checked in Play Mode (screenshots).**
-   SkillsPanel: only reached stages are shown ("Бафф 1/2 ..."), no stage levels anywhere, a line "Впереди ещё баффы" when more remain.
-   New `UI/SkillToastUI.cs` + `SkillToast.uss` (HudExtras/SkillToasts, wired by NAV > UI > Set Up Chat, Console and Map, scene saved):
    cards under the minimap - icon, skill, "Уровень N" (one card per skill, updated), gold "Новый выбор баффа - откройте навыки (J)";
    max 4, fade after 4 s. BossHud centre line keeps only "Навыки немного снизились". HudExtrasSetup.Child no longer uses `??` on components.
-   Test save from this run: see Saves (newest) - developer to delete.

### v0.1 --- 2026-12-11 (Skills follow-ups: key name, translation check, test saves removed)

Developer: finish the leftovers. **Uncommitted.**
-   `SkillToastUI.SkillsKey`: the key's name from the binding path (`InputControlPath.ToHumanReadableString`, like SettingsUIController
    and HintsUI) - `GetBindingDisplayString` followed the OS layout and showed J as "О" on a Russian layout. Checked in play: "J".
-   Translation checked in play (lang ru): "Новый выбор баффа", "{0} - откройте навыки ({1})", "Бафф {0}", "Впереди ещё баффы - развивайте
    навык.", "Развивайте навык - он откроет баффы на выбор.". (A screenshot could not be taken: the Game view was not showing.)
-   Test saves of today's runs moved to the Recycle Bin (13): 78e35893, e8e94512, d14cc196, 8c1a68fc, 49967dc9, cae43a87, ee531d25,
    a5b6754c, 16ede926, a445ea95, aaba65e7, 73b92901, bd1a17d4. Left: e7466bf1 (20:10) and fb63e7b4 (20:21) - made while no test of mine
    was running, taken to be the developer's own.

### v0.1 --- 2026-12-11 (Village: foundation - chief's seat, fence, gates; VILLAGE_PLAN V1 + V3)

Developer: "систему навыков мы сделали, давай приступим к системе деревень" -> start with the foundation (data + save, chief's seat,
fence), no NPCs yet. The question "village tier 1 in the demo or full game only" is still open (VILLAGE_PLAN 10.1). **Uncommitted.
Checked in editor Play Mode (screenshots, NavMesh paths, save -> reload).**
-   `Gameplay/Settlements/` (namespace `NAV.Gameplay.Settlements` - plural, so the class `Settlement` doesn't clash with it):
    -   `SettlementDefinition` (SO, `ScriptableObjects/Settlement/SettlementTier1`): levels (0: radius 25 m / 4 residents, 1: 35 m / 6),
        chief's-house rules (8 wall rays, 6 needed, 6 m; door within 8 m), fence look (post every 2.5 m, 1.7 m high, 5 m gate gap,
        4 s growth).
    -   `Settlement` (scene service like SeasonSystem, `Instance`): one village per world. Founded when a `ChiefSeat` piece is built
        (listens to `PlayerBuilding.PieceBuilt`) or E "Основать деревню" on it. Refusals told in the HUD centre line: no roof / not enough
        walls / no door / already founded. Gate 1 faces the player at founding, gate 2 opposite. Demolished seat -> **dormant** (fence and
        level stay); a new seat in a house inside the fence wakes it. `SetLevel` moves the fence to the new radius without growth.
        Events `Founded`, `LevelChanged`, `Message`.
    -   `ChiefHouseProbe`: roof (RoofProbe) + horizontal wall rays + a placed BuildingDoor nearby - one-off check, no room flood fill.
    -   `SettlementFence`: posts + two rails per span (placeholder: the palisade stake mesh stretched), one BoxCollider per span, two
        `OakGate` copies without BuildingPiece (hammer can't demolish them; prompt "Открыть: ворота"; their leaves get NavMeshModifier
        Ignore so the NavMesh keeps the way through a shut gate). Posts follow the terrain, skip water and placed building pieces on the
        line; trees on the line are NOT skipped (fence goes through them). Rebuilt from data on load, never saved post by post.
    -   `ChiefSeat`: on the seat prefab; `All` list, `FindNear` (a loaded village finds its seat again).
-   `Core/SpawnExclusionZones` (registry like GrassBlockers): `WorldGenerator.TryGetCreaturePoint` refuses points inside the village
    (+ group spread) - population, start spawns and the Leshy's arrival point.
-   `WorldGenerator.RequestNavMeshRebuild()` (Chunks): debounced (20 s) rebuild where the player is. The village asks for it after the
    fence has finished growing (a growing fence is still under the ground - first version rebuilt too early and the fence was missing
    from the NavMesh; fixed and re-checked: through a gate path 8 m, across the fence the path goes round through a gate, 43-73 m).
-   Save: `SaveGameData.Settlement` (`SettlementSaveData`: Founded, Centre, Level, GateYaw, SeatPosition) - new field with a safe
    default, no FormatVersion bump. SaveManager restores it after the buildings (the seat is one of them), new game clears it.
-   `BuildingDoor`: `Hinges`, `DisplayNameOverride` (gates of the fence).
-   Console: `village`, `village found` (around the player, no seat - starts dormant), `village level N`, `village reset`.
-   `Editor/SettlementSetup.cs` - **NAV > Settlement > Set Up Village** (run, scene WorldGenTest saved): the definition, placeholder
    `Prefabs/Build/ChiefSeat` (carved chair from cubes, fur on the seat, pivot at the floor, front +Z), `ChiefSeatPiece` (20 wood +
    2 hides, needs a workbench, directional), icon `Art/Icons/Icon_ChiefSeat.png`, BuildingPieceDatabase + Player's known pieces, the
    `Settlement` object in the scene wired to SaveManager.
-   Strings.json: 13 new RU lines (seat, founding refusals, founded/woken/grown/dormant, "ворота").
-   Checked: seat in the open -> "нет крыши"; 4x4 hut without a door -> "нужна дверь"; with a door -> founded, fence grows; second seat ->
    "уже основана"; level 1 -> 35 m, exclusion grows; save -> scene reload -> same village, one fence (124 parts), seat bound; seat
    demolished -> dormant; seat in the open inside the fence refused; new seat in the house -> woken. No errors in the console.
-   Not done here (next stages): ring preview of the radius while placing the seat, map marker, hint, the founding sound; boss kill ->
    level +1 (V10); grass under the fence is not flattened; the fence model (placeholder = stretched palisade stakes); real seat model
    (Tripo prompt given to the developer).
-   Test saves of these runs deleted: f1ca2618, 6dc58569, 67ecc8ab.

### v0.1 --- 2026-12-11 (Chief's seat: the developer's Tripo model)

Developer: "вот я сделал модель стула вождя, импортируй в игру" (`F:\Загрузки\wooden throne 3d model.zip`, made from the prompt given the
same evening). **Uncommitted. Checked in Play Mode (screenshot next to the hero, founding in a test hut).**
-   `Art/Models/Props/NAV_ChiefSeat.fbx` + `NAV_ChiefSeat.png` (2048, Tripo base colour), import settings copied from NAV_WoodBed_A.
    1995 triangles, faces +Z like the placeholder. Material `Materials/Props/NAV_ChiefSeat` (TripoProps, wood smoothness).
-   `SettlementSetup`: the seat prefab is the Tripo model scaled to 1.6 m (0.90 x 0.67 m), one BoxCollider round it; the cube chair
    stays as the fallback when the model is missing. `RebuildSeatPrefabAndIcon()` - also run by **NAV > World > Apply Tripo Props**.
    Prefab rebuilt in place (same GUID), icon re-rendered.
-   Founding with the new seat works (roof/walls/door check unaffected by its box). Test save 7036ece2 deleted.

### v0.1 --- 2026-12-12 (Saplings and tree growth - VILLAGE_PLAN V2)

Developer: "начинай работу дальше по плану" -> V2 (needed by the lumberjack, usable by the player). **Uncommitted. Checked in editor
Play Mode (screenshots, save -> reload).**
-   `World/Trees/TreeSpeciesDefinition` (SO, `ScriptableObjects/World/Trees/Birch|Spruce|Oak`): sapling item, mature prefabs it grows
    into (Birch_A/B/C, UNS_Spruce, OldOak *_WoodNode), 5 + 10 growing days, 50% sapling drop, spacing 2.5 m, slope 30 degrees, sapling
    model / scales (young = the mature model at 0.45).
-   `World/Trees/TreeGrowthSystem` (scene service, object "TreeGrowth"): a planted tree = species + place + clock time of planting; its
    stage comes from **growing days** (`SeasonSystem.GrowingDaysAt` - winter doesn't count), nothing ticks per tree. Shown object swapped
    on stage change (checked once a second): sapling (E "Выкопать росток" gives it back, `PlantedSapling`) -> young (no ResourceNode,
    can't be felled) -> mature (the normal world tree with the whole felling chain; felled -> leaves the list, its stump is not saved).
    Felling a mature tree of a species (world or planted) may drop its sapling next to the stump - matched by prefab name, so the NSK
    deciduous trees that share TreeWoodNode with spruce drop nothing. Rules in `FindPlantingProblem` (shared with the future
    lumberjack): winter "Земля промёрзла", ground only (not on buildings/nodes/rigidbodies), not in water, slope, spacing to world and
    planted trees, nothing solid where the trunk stands (fence, rocks, walls).
-   `Gameplay/Player/PlayerTreePlanting` (on Player): sapling in the main hand -> see-through sapling on the ground (PlayerBuilding's
    green/red ghost materials, now public getters), line under the crosshair "[ЛКМ] Посадить: Берёза" or the reason, crosshair
    valid/invalid (PlayerHudController); LMB plants and takes one sapling. `PlayerCombat.HandleAttack` doesn't swing while planting.
-   `ItemDefinition._plantable` / `IsPlantable` (also makes it equippable). `SeasonSystem.GrowingDaysAt/GrowingDaysNow`.
-   Save: `SaveGameData.PlantedTrees` (`PlantedTreeSaveData`: id, species, position, yaw, planted day/hour, console bonus days) +
    `NextPlantedTreeId`; SaveManager restores after the clock, clears on a new world.
-   Console: `tree`, `tree plant <Birch|Spruce|Oak>` (in front of you, no rules), `tree grow <days>`.
-   `Editor/TreeGrowthSetup.cs` - **NAV > World > Set Up Tree Growth** (run, scene WorldGenTest saved): placeholder sapling models
    `Prefabs/World/Trees/Sapling_<Species>` (the species' own tree, LOD0 only, 0.9 m), items `ScriptableObjects/Items/Sapling<Species>`
    (stack 20, 0.3 kg, pickup `Prefabs/Item/Sapling<Species>_item`, held `Prefabs/Item/Held/Sapling<Species>_held`, icons
    `Art/Icons/Icon_Sapling<Species>.png`) in DefaultItemDatabase, the species, the TreeGrowth object, SaveManager wiring,
    PlayerTreePlanting on the player.
-   Strings.json: 18 new RU lines (species, saplings, descriptions, planting refusals, "Выкопать росток").
-   Checked: equip birch sapling -> ghost + hint -> LMB event plants, one sapling used, no punch; grow 5 days -> young birch (~4.5 m),
    +10 -> mature, felled -> removed from the list; 20 world birches -> 8 saplings, 20 spruces -> 8, 10 NSK -> none; winter: "ground is
    frozen", 2 winter days = 0 growth, first spring day = +1; save -> reload -> 1 sapling + 2 young restored; dig up -> sapling back.
-   Placeholders / not done: sapling models are the grown trees shrunk (the developer's sapling models per species replace them via
    the species' Sapling Prefab), no planting animation/sound, planted trees are always instantiated (fine for dozens; no distance
    streaming), a felled planted tree's stump disappears on reload, the lumberjack's 100% sapling is for V8.
-   Test save 343bbdd8 deleted.

### v0.1 --- 2026-12-12 (Village residents V4 - IN PROGRESS, paused by the developer)

Developer: "Приступай к следующему плану, модели нпс используй красные модели игрока из прошлого, потом заменим" -> V4. Then "сохрани
изменения, продолжим потом" mid-test. **Uncommitted. Partly checked in Play Mode.**
-   Done (code): `Gameplay/Npc` - `NpcDefinition` (SO: hp 80, walk 1.6 / run 4.2, bleed-out 3 game hours, day: wake 6, work 7-18 /
    winter 8.5-16, sleep 21.5, home in rain, flee radius 14), `NpcSchedule` (pure: Sleep/Work/Free), `NpcActor` (IDamageable/IHitReactive:
    Alive -> Downed (ragdoll, bleed-out timer on WorldClock) -> Dead; Recover), `NpcLocomotion` (NavMeshAgent, opens/closes doors on the
    way), `NpcBrain` (day by schedule: work spot / home = bed's house / camp when homeless; flees hostile creatures; E talk; sleeps lying
    in its bed; SnapToSchedule), `NpcInteractable` ("Говорить: Житель"), `NpcManager` (scene service "Residents": spawn, LOD Active <=100 m /
    off beyond 115 m + snap back on return, save/restore). `Presentation/Npc` - `NpcAnimator` (Speed/Working/Talking, lying pose, ragdoll on
    down, stand up at the hips on recover), `NpcSpeechBubble` (world-sized lines over the head, NAV/WorldText). Save: `Residents` +
    `NextNpcId` (ResidentSaveData). Console `npc [spawn <id>|home|work|hit <dmg>|revive]`. 15 RU lines.
-   `Editor/NpcSetup.cs` - **NAV > Npc > Build Npc Base** (run, scene saved): `Animations/Npc/NpcAnimatorController` (Kevin Iglesias:
    Idle01/Walk01/Run01 blend, Attack2H01 looped as "Working", Talk01), `Prefabs/Npc/NpcBase` (red `HumanDummy_M Red` as "Model" + Ragdoll
    11 parts via new `RagdollSetup.FitHumanoid` - BuildHero now uses it too), `ScriptableObjects/Npc/Villager`, "Residents" object wired
    to SaveManager.
-   `BuildingDoor.Awake`: every door/gate leaf gets NavMeshModifier Ignore (plan 12.1); `Settlement` asks a NavMesh rebuild when a piece
    is built inside the fence.
-   **NavMesh agent size changed** (`LocalNavMesh`): built for height 1.75 m (was 2.0) and radius 0.25 m (was 0.5) - with the old size
    no house was on the mesh: a built door is 1.2 x 1.9 m, a flat ceiling on 2 m walls is 2 m up, the radius erodes in whole 0.25 m voxels.
-   Checked: resident spawns, walks to its work spot and "works" (screenshot), at 18:30 says "Ну, домой", walks home, door opens on its
    own; the save keeps the resident (home, work, position); the hut interior is on the NavMesh after the size change.
-   **OPEN (resume here):** (1) the doorway itself is still NOT on the NavMesh (interior ends at z -1.6, outside at -2.4 for a door at
    -2.0) - was testing which door collider blocks it (disable the door's parts one by one, rebuild, sample); (2) after loading a save
    the NavMesh is built BEFORE the buildings are placed and nobody rebuilds it -> SaveManager should call
    `WorldGenerator.RequestNavMeshRebuild()` after ApplyBuildings (pre-existing bug, creatures walk through loaded houses too);
    (3) not yet checked: sleeping in bed (lying pose offsets), fleeing a wolf, hit -> ragdoll -> revive / bleed out -> dead, LOD away and
    back, talk line in the bubble. The developer was playing in the same Play Mode session (moved the hero, pressed E on the resident).
-   Test saves of these runs deleted (74b207b1, e61e3d82); 58753abb was not on disk.

### v0.1 --- 2026-12-15 (Scanned ground textures; GPU grass dense, short, ground-coloured and sunlit; horizon check)

Developer: import the textures from "Рабочий стол\текстуры" in place of the placeholders, optimised, smooth transitions ("без резких
углов"); GPU grass denser, lower, coloured like the ground under it, no shadow casting, darker only in real shadow; check the glows
("засветы") on the foggy horizon. **Uncommitted. Checked in editor Play Mode (screenshots in Temp/Shots).**
-   32 Megascans 4K sets reviewed (contact sheet). 13 picked, one per terrain layer, baked by a one-off script into
    `Art/Terrain/Ground/<Layer>/` (92 MB): `_Albedo.jpg` + `_Normal.jpg` 2048 (4K box-filtered), `_Mask.png` 1024 (R 0, G AO,
    B height, A 1-roughness). Plains = uncut_grass_oilpt20, Grove = grass_pjdfz0, Forest = forest_floor_vl1lbaolw (brown leaf litter -
    the rejected grassy floor not brought back), DenseForest = mossy_ground_tkimcejew, BlackForest = swamp_floor_xdoufaa (x1.25),
    Swamp = mossy_swamp_ground_umphfdgdy, Mountains = rocky_forest_floor_vl0lecrlw (its Bump used as height), Cliff =
    icelandic_lava_rock_tfyhfgzl (7 m tiles), Desert = desert_outback_ground_dirt_rocky_09, Ocean = military_trenches dirt coarse,
    SeaIslands = grass_pcciv0, Permafrost = melting_snow_uexjbdudy, SnowPeaks = fresh_snow_ugkieimdy. Unused: the other forest
    floors, roots, windswept snows, lawn/wild grass, swamp water, rock_cliff, rocky_ground.
-   `Editor/GroundTexturesSetup.cs` - **NAV > Visual > Apply Ground Textures** (run, re-runnable): import settings (streaming mips,
    Kaiser mip filter, aniso 8, HQ compression), the 13 layers (albedo/normal/mask, tile 2-4 m ~ the scan's real size, remap tint 1),
    and `Art/Terrain/NAV_TerrainLit.mat` (URP Terrain Lit, height-based blend, transition 0.35) on the WorldGenTest terrain template
    (was the package's default TerrainLit) - biome borders now break up along stones/moss instead of a smeared straight line.
-   GPU grass:
    -   **Why it was dark**: the indirect draw (Graphics.RenderPrimitivesIndexedIndirect) has no per-object light data - the main
        light's distanceAttenuation (unity_LightData.z) is 0 there, so URP's UniversalFragmentPBR never added the sun; the pack also
        set occlusion 0, black baked GI and flipped (downward) normals on back faces, and read SSAO at screen uv 0. NAVGpuGrass.shader
        now lights the blades itself: SH sky light, the sun x its shadow (wrap lighting), a back-light glow towards the sun, point/spot
        lights through the Forward+ loop; no SSAO, no light layers; normals 60 % towards the ground's. Casts no shadow (ShadowCasting
        Off, no ShadowCaster pass), receives tree/rock shadows.
    -   **Ground colour**: `TerrainTiles.GroundColorAt` / `WorldGenerator.GroundColorAt` (alphamap weights x each layer's colour);
        GpuGrassRenderer measures every terrain layer's mean albedo once on the GPU (32x32 blit) and bakes a 33x33 colour texture per
        32 m patch; the shader tints each blade with it (root 0.7, tip 1.05, +-15 % per blade, 85 % ground / 15 % pack gradient -
        material props `_NAV_Ground*`).
    -   **Denser and lower**: base blades 0.2 m (+-0.08, was 0.3), tall islands 0.36 (+-0.12, was 0.55), width 3.5 cm; 6 blades per
        point (was 5), 3 segments (was 4), point spacing 0.2 m (was 0.25), density x2.5 (was 2), thinnest noise patches 0.65 (was 0.35,
        TerrainTiles), thinning from 35 m; thinned far points draw wider blades (`_NAV_Widen`) so the meadow doesn't look sparse.
        Roughly 1.3x the old triangle count.
-   Horizon "засветы": not reproduced as a bug in the morning meadow. Checked: ValleyMist on/off (no difference in the glows), the
    vegetation shaders' fog (TreeWind / NAVImpostor apply it), Atlas_Seasonal specular (spec map black). The warm-lit birch crowns and
    small plants just stay a little warmer/brighter than the cyan fog (e.g. 183,200,175 vs 158,183,182). Camera far plane is 367.5 m -
    terrain past it is cut and the sky shows through near the fog line. Waiting for the developer's screenshot of the exact spot/time.
-   Test save 759eeaaa (mine) - the developer to delete.
-   Follow-up (developer: "место где проминается трава очень большое, надо уменьшить раз в 2"): GpuGrassProfile Player Push Radius
    0.9 -> 0.45 m (force 1.2 unchanged).
-   Follow-up 2026-12-15 (developer: "соединить вариации на биомах, чтоб земля не выглядела так однородно"):
    -   `BiomeDefinition._groundVariants` (other grounds of the biome). `TerrainTiles.ComputeGround` splits each biome's share
        of a texel between its main layer and up to 3 variants by world noise (one 3-octave Perlin field per ground, 30 m,
        soft "winner takes most", sharpness 45, main +0.05) - world-space, so tile edges match; `DropUnusedLayers` removes
        layers under 2 % in a tile. Tiles now hold ~7-13 layers (were 3-6) = 2-4 terrain passes.
    -   17 more sets baked to `Art/Terrain/Ground/Variants/` (+~120 MB): Plains + wild_grass/lawn_grass, Grove + forest_floor_sfjmafua/
        mossy_floor, Forest + forest_floor_vmhkbiqg/ground_roots_smuqcifp, DenseForest + mossy_forest_floor/forest_floor_vl1nahbfw,
        BlackForest + ground_roots_vdfmefug/forest_floor_wgssecb, Swamp + swamp_water, Mountains + rocky_ground/icelandic_rocky_ground,
        Desert + trenches dirt rough, SeaIslands + forest_floor_vl0hagrg, Permafrost/SnowPeaks + the two windswept snows.
        Layers in `Art/Terrain/Variants/`; brightness pulled 35 % towards the biome's main ground; footsteps copied from the main
        layer. Apply Ground Textures does all of it.
    -   **Height-based blend turned OFF** in NAV_TerrainLit: URP does it only on tiles with <= 4 layers, mixed tiles would show a
        line on their edges. Blends are the soft linear ones.
-   **Horizon "засветы" found**: the morning ground mist (WindEffects GroundMist, 4:30-9:30 - my earlier checks were in the
    afternoon). Its 10-18 m puffs at 20-80 m were lit golden by the low sun, brighter/browner than the haze, and read as separate
    stains far off and from above. NAV/SoftMist: colour 70 % from the haze (unity_FogColor, `_SunTrace` 0.3), fades out 40-70 m
    (`_DistanceFade`) and when seen from above. Checked: brown blobs gone, grey wisps remain.
-   Test saves mine: 1da1579e, 4e4f7baa (+759eeaaa earlier). 2815f2d7 / 416adda0 (16:22) are probably the developer's.
-   Follow-up 2026-12-15 (developer: "трава на равнинах подстраивалась цвету текстуры под ней"): every GPU-grass blade now
    samples the ground textures themselves at its root, not the layers' mean colour. `TerrainTiles.LayerWeightsAt` /
    `WorldGenerator.GroundLayersAt`; `GpuGrassRenderer.BuildLayerWeights` picks a patch's 4 most used layers, bakes their weights
    on the 1 m grid (RGBAHalf) and passes their albedo, 1/tile size, tint and the terrain tile's corner (terrain UVs start there);
    NAVGpuGrass samples them at mip `_NAV_GroundMip` 4 (a few cm) and weights them. The mean-colour texture stays as the fallback.
    Checked: grass vs bare ground in the same frame, 5 areas - within 1-9 of 255 (e.g. ground 86,68,26 -> grass 91,74,29).
    Note: disabling the GpuGrassRenderer component at runtime releases it until the next world start (Begin) - test only.
    Test save ff84f79d mine.
-   Winter check + fixes 2026-12-15 (developer asked to see winter, then "исправь оба"):
    -   GPU grass poked out of the lying snow as grey speckle in 32 m squares (it only sank to 8 %). NAVGpuGrass: height x
        saturate(1 - cover x 1.4) - gone from ~70 % cover; GpuGrassRenderer.Draw skips all culling/drawing at that cover.
    -   Lying snow got the scans' surface: `Shaders/SnowDetail.hlsl` (fresh SnowPeaks + wind-swept SnowPeaksB mixed in ~25 m
        patches, projected from above: albedo variation around its own mean + AO, normal-map relief; fades out 40-90 m),
        used by NAV/SnowVolume (less inside packed prints) and Hidden/NAV/SnowCover. Textures and strengths on the scene's
        SnowCover component (new "Snow surface" fields; normal 2, albedo 1), published as globals; Apply Ground Textures
        assigns them. Checked at noon in winter: no grass speckle, wind ripples/cracks visible near the player, boar tracks.
    -   Test saves mine: ea394489, 73ce396d.
-   All saves (10 files, incl. the developer's e7466bf1 / fb63e7b4) moved to the Recycle Bin at the developer's request.

### v0.1 --- 2026-12-15 (Village residents V4 - the OPEN list closed)

Developer: "закоммить и запушь, потом приступи к V4". Commit cf6b922f pushed (everything up to the winter fixes). Then the V4
OPEN list (Change Log 2026-12-12). **Uncommitted. Checked in editor Play Mode** on a test hut (4 foundations, 7 walls, a door,
a bed) built by script.
-   (1) **Doorway not on the NavMesh - fixed.** Found by switching the door's colliders off one by one on a separate small test
    NavMesh: the **Lintel**. 1.9 m under it on a foundation, but the NavMesh rounds the floor up and the ceiling down by a voxel
    (0.25 m), so less than the agent's 1.75 m was left (without a foundation, 2.05 m, it passed - why some huts worked).
    `BuildingDoor.Awake` now also marks every collider of the piece that starts 1.2 m above the leaf's bottom (the lintel) Ignore
    From Build (NavMeshModifier), like the leaves. Result: the line through the door fully on the mesh, path outside -> inside
    PathComplete. (Trigger colliders are not collected - checked.)
-   (2) **NavMesh rebuilt after loading buildings**: `SaveManager` requests `WorldGenerator.RequestNavMeshRebuild()` right after
    ApplyBuildings when the save has buildings.
-   (3) Checked in play: walks home through the door at 21:20 (AtHome), lies in the bed at 21:30, wakes at 7:24 and walks out to
    work; flees a wolf ("A beast! Run!", runs 4.2 m/s; the wolf bit it to 44/80); hit -> Downed -> ragdoll; the wolf drops a downed
    target and patrols; `Recover` -> stands up at the hips, says "Спасибо… живой." in the bubble; LOD: 130 m away -> inactive,
    back after the clock moved to 21:42 -> snapped straight into the bed; bleed-out: down + 3.2 game hours -> Died event, Dead.
-   **Sleep pose redone**: the standing idle played on a body turned on its back (knees up in the air, feet through the footboard
    and the wall). `NpcSetup` now builds a still pose from humanoid muscles (`Animations/Npc/Npc_Lie.anim`: straight spine and
    legs - Upper Leg Front-Back +0.53, 0 lifts the legs ~24 deg - arms along the body) and a "Lying" bool/state (any state ->
    Lying); **NAV > Npc > Add Lying Pose** adds it in place (run). `NpcAnimator` sets Lying; `_bedOffset`/`_groundOffset` z
    0.85 -> -0.1 (code + NpcBase prefab). Checked: head at the headboard, hips mid-bed, feet inside the bed, all at mattress height.
-   Test-only notes: pieces instantiated without `BuildingPiece.Configure` don't register as grass blockers (GPU grass through the
    floor) - normal building does. Test saves of these runs moved to the Recycle Bin.
-   Next by VILLAGE_PLAN: V5 dialogues.
-   Follow-up: the developer added Human Crafting Animations FREE (Kevin Iglesias, `Animations/*/Work`). Residents' "Working" state
    now plays HammeringGround01_R Loop (NpcSetup + the controller); per-job clips planned in VILLAGE_PLAN addendum 2026-12-15.
    The pack's zip `Animations/HumanCraftingAnimationsFREE.zip` was left in Assets - not committed, the developer can delete it.

### v0.1 --- 2026-12-15 (Skill level-up "enlightenment" light)

Developer: a glow on a skill level-up like Valheim's, but as light coming down from the sky. **Uncommitted. Checked in Play Mode.**
-   `Shaders/LightBeam.shader` (NAV/LightBeam, additive, no textures, fogged to black): mode 0 the beam (tapered open cylinder,
    soft rim from any side, fades out high up and into the ground, slow streaks running down), 1 the ground glow (disc + ring),
    2 the motes (soft particle dots).
-   `Presentation/Effects/SkillLevelUpGlow.cs` on the "Skill Level-Up Light" object in WorldGenTest: listens to
    PlayerSkills.LevelChanged (only gains - it also reports levels lost on death), builds everything in code: a 14 m column
    (r 1.1 m at the ground, 0.35 m at the top) on the player, 45 motes drifting down inside, a growing ring on the ground, a warm
    point light (4, range 7 m) lighting the hero; 2.4 s - fast in, holds, fades; follows the player. `Play()` for tests/videos.
    Colour tuned in play to (0.9, 0.7, 0.42), motes x4 (brighter whitened the column through bloom and hid the hero).
-   Not done: a sound for it (no clip yet).
-   Bright dots in the sunset haze (developer's screenshot, 2026-12-15): the Vefects wind particles (dust specs, petals, leaves,
    grass blades, flows - WindEffects) ignored the fog - the pack's shaders compile fog only `#if ASE_FOG`, never defined. Added
    `#define ASE_FOG 1` after `#pragma multi_compile_fog` in the 5 `Vefects/Wind VFX URP/VFX/Shaders/*.shader` (all their
    materials blend SrcAlpha/OneMinusSrcAlpha, so fog to the fog colour is right). Compiles; **re-importing the pack reverts it**.
    Not yet seen in play at sunset.
-   Far small-tree crowns "glowing" soft green in the haze (developer's screenshot; gone when walking up): not LOD, not ValleyMist
    (both switched off/forced to LOD0 - the same or brighter). Cause: shadows end at 90 m (shadowDistance) - nearer crowns
    shade themselves, farther ones are lit through. `TreeWind.hlsl` NAVLitPassFragment, deciduous crowns only (_NAV_DECIDUOUS):
    darkened by up to 40 % past the shadow distance (URP GetMainLightShadowFade), scaled by the sun's strength, applied under
    the already-mixed fog. Checked at 10:00 in the mist: the far crowns are muted grey-green now. Impostors (past LOD2) untouched.

### v0.1 --- 2026-12-15 (Demo build 1.2.7; Shorts S101-S106)

-   **Demo build 1.2.7:** bundleVersion 1.2.6 -> 1.2.7; Build Demo Config + Validate (OK); DemoConfig on for the build only
    (restored off, checked). `Builds/NAV_v1.2.7_Demo/NAV.exe` (MainMenu + WorldGenTest, Win64): Succeeded, 0 errors, 54 warnings,
    1.3 GB, 22.7 min (new shader variants). Launch check: started minimized, 40 s in the main menu, no exceptions in the log.
    Zip `Builds/NAV_v1.2.7_Demo.zip` without the Burst debug folder. Smoke test (new world / load) NOT run; not played by hand.
    In it since 1.2.6: scanned ground + variants, GPU grass relit/ground-coloured/denser, snow surface + grass under snow,
    fog fixes (morning mist, wind particles, far crowns), village V1-V4 + residents' hammering, skills + level-up light,
    saplings, Tripo props.
-   **Shorts S101-S106** (drafts + `S1xx_RU_script.txt` in ProjectTitle/Video, same rules: RU only, no voice, no subtitles, no
    placeholder music): S101 земля из сканов, S102 трава цвета земли, S103 три засвета в тумане, S104 зима (снег с фактурой,
    трава под снегом), S105 житель идёт домой (притолока), S106 свет с неба (новый уровень). Reference frames (before/after)
    copied to `D:\Новые_SHORTS_NAV\_refs_2026-12-15`. Not rendered yet.

### v0.1 --- 2026-12-18 (Village V5 - dialogues and quests, foundation)

Developer: "Берём V5". **Uncommitted.** Edit Mode tests 21/21 pass; checked in editor Play Mode up to taking the quest (see below).
-   **NAV.Story** - its own assembly (`Scripts/Story/NAV.Story.asmdef`, plain C#, no game classes) so it can be tested:
    `WorldFlags` (int flags, 0 = unset), `StoryCondition` (FlagSet, FlagAtLeast, HasItem, QuestState, VillageLevelAtLeast,
    HasProfession, HourBetween - wraps midnight, Season; Negate), `StoryAction` (SetFlag, AddToFlag, GiveItem, TakeItem,
    StartQuest, TurnInQuest, InviteNpc, OpenProfessionPanel), `DialogueGraph` SO (nodes Line/Choice/Condition/Action/End by
    string id, answers with conditions + actions), `DialogueRunner` (stops on Line/Choice, passes Condition/Action, 64-step loop
    guard, missing node -> error + end), `QuestDefinition` SO (giver NPC id, offer conditions, objectives all at once, turn in at
    giver or complete by itself, item rewards + reward actions), `QuestDatabase`, `QuestObjectives` (IQuestObjective per type:
    Talk/Kill/Build/Plant count events, Gather/Deliver = carried count, Deliver takes the items at the hand-in; Visit/Escort stubs
    never complete), `QuestLog` (Active -> ReadyToTurnIn -> Completed, back to Active if items are lost; Save/Restore),
    `StoryValidator`, `IStoryWorld` + `StoryContext`. Tests: `Assets/NAV/Tests/EditMode` (NAV.Story.Tests).
-   **Game side:** `Gameplay/Story/StoryState` ("Story" object in WorldGenTest) - owns flags + quest log, is the IStoryWorld
    (player inventory, ItemDatabase, Settlement level, WorldClock, SeasonSystem; overflowing rewards drop at the feet), turns
    events into quest events (new static `Creature.AnyDied`, `PlayerBuilding.PieceBuilt`, `TreeGrowthSystem.Planted`, inventory
    Changed, talks), HUD lines via BossHud ("Новое задание: ...", "... - готово. Вернись к тому, кто просил.", "Задание
    выполнено: ..."). Saved: `SaveGameData.Flags` / `Quests` (old saves load with none; a new world clears them).
-   **NPC:** `NpcDefinition._dialogue`; `NpcInteractable` opens the conversation through `ConversationHandler` (falls back to
    the old short line without a dialogue); `NpcBrain.BeginConversation/EndConversation` (holds Talking, faces the player);
    `Presentation/Npc/NpcQuestMarker` on NpcBase - world 3D "!" (offers) / green "?" (hand-in waits), like the speech line, no
    screen markers.
-   **UI:** `UI/DialogueUIController` + `DialoguePanel.uss` (parchment box bottom centre, name, typed text, 1-4 numbered answers,
    key hint; player held still - new `PlayerInputHandler.SetMovementLocked`, hotbar keys off; camera turns to the resident -
    new `ThirdPersonCameraController.SetFocus`; ends on Esc, hurt/fleeing resident, > 6 m). `UI/QuestJournalUI` +
    `QuestJournal.uss` (key **L**, in progress with objective counts / finished). Each builds its own child UIDocument (two
    UIDocuments on one GameObject broke the second). Pause ignores Esc while either is open.
-   **Input:** InputSystem_Actions Player map + ToggleJournal (L, rebindable in Settings > Keys "Quest Journal"), DialogueNext
    (Space/Enter/E/LMB), DialogueSkip (Esc), DialogueChoice (1-4).
-   **Content (test):** NAV > Story > Set Up Story builds `ScriptableObjects/Story`: QuestDatabase, **Q_BringWood** "Дрова на
    зиму" (deliver 5 wood to the Villager, reward 3 resin + flag helped_villager), **Dialogue_Villager** (greeting on the first
    meeting -> offer with 3 answers -> reminder / hand-in / thanks). The plan's "5 planks to the carpenter" became 5 wood to the
    Villager - there are no planks and no carpenter yet. All texts translated (Strings.json; Collect Strings now also gathers
    `_text` fields, and re-sorted the file).
-   **Tools:** NAV > Story > Validate Dialogues (graph structure, quest/item/NPC ids, missing Russian lines) - OK. Console:
    `quests`, `quest start|turnin|fail <id>`, `quest reset`, `quest.start <id>`, `flag [key [value]]`, `dialogue.play [npc id]`.
-   **Checked in Play Mode:** "!" over a spawned Villager, E-conversation opens (camera, typed RU text, {player}/{npc}),
    answer -> quest taken, "Новое задание" line, "!" gone, resident back to his day; autosave holds the quest + flag. **Not seen in
    play yet:** the "?" mark, the hand-in through the window, the journal window, load of a save with quests (the developer
    stopped Play Mode midway - covered by Edit Mode tests only).
-   Not done (later stages): portrait in the window (no art), professions/invite are stubs until V6/V8, Visit/Escort objectives,
    "!" for the V6 meetings. Test saves from this session: 72984580, eef5118a.
-   Next by VILLAGE_PLAN: V6 meetings in the world and the invitation (needs V3+V4+V5 - all in).
-   **Fix 2026-12-18 (developer: "при смене персонажа нпс общается как с прошлым персонажем"):** the story is now each
    character's own in a world - `SaveGameData.CharacterStories` (CharacterId + Flags + Quests), like CharacterPlaces; a character
    new to the world starts with no flags/quests (the residents don't know them). `Flags`/`Quests` at the world level remain only
    for a scene started without a character. Compiles; not yet checked in play with two characters (developer tests).

### v0.1 --- 2026-12-18 (Village V6 - meetings in the world, first cut: the herbalist)

Developer: "давай дальше" (after V5). **Uncommitted.** Edit Mode tests 22/22; checked in editor Play Mode (below).
-   **WorldGenerationVersion 16 -> 17** (decision 13: raised with the demo): a new POI kind HerbalistCamp - lowest priority
    (-10), so the other POIs keep their spots, but its clear radius (10 m) changes trees around it.
-   **NAV.Story:** `EncounterStage` (Waiting / Rescued / Invited / Joined), conditions `EncounterStageAtLeast` (key = NPC id)
    and `VillageHasRoom`; `IStoryWorld.EncounterStageOf / VillageHasRoom`; `InviteNpc` is real now.
-   **World:** `World/Generation/PoiInstance` - a spawned POI knows its key "Kind:Index" (same for the same seed; set by
    WorldGenerator.SpawnPointsOfInterest).
-   **Gameplay/Encounters:** `NpcEncounterDefinition` (NPC, threat prefab x count, start health 60 %, health floor 30 %, wake 90 m
    / sleep 140 m); `NpcEncounterSite` on the POI prefab - stateless, asks the registry: Waiting -> within 90 m (on the NavMesh)
    the NPC appears hurt + the beasts around (children of the spot), she cries "Помогите!", can't die (HealthFloor); all beasts
    dead -> Rescued; Invited -> she walks off; Joined -> the walked-off copy vanishes > 40 m from the player; a meeting still
    waiting is put away beyond 140 m. `EncounterRegistry` ("Encounters" object in WorldGenTest, world-level, saved in
    `SaveGameData.Encounters`): stages per key, one NPC of a kind per world (other camps of the same NPC stay empty once she is
    saved somewhere), invite -> trip = distance / walk speed (game h, 0.2-4) -> arrives at the village gate as a resident
    (NpcManager.Spawn), "Травница пришла в деревню."; the village limit counts residents + those on the way.
-   **NPC:** `NpcManager.CreateVisitor` (an NPC body not counted/saved as a resident), `NpcBrain` wild mode (BeginWild,
    LeaveTowards, Shout; no schedule, no fleeing, faces the player), `NpcActor.HealthFloor / SetHealth`.
-   **Content:** NAV > Settlement > Set Up Encounters: Herbalist NPC (Травница, NpcBase body), Dialogue_Herbalist (cry for help
    while wolves are there; thanks; invite: "у меня есть деревня" -> she comes / no room -> "отстрой" / no village -> "поставь
    кресло старосты да тын"; on the way; at home), Enc_Herbalist (3 ForestWolf), Prefabs/World/Poi/Poi_HerbalistCamp
    (placeholder camp from primitives: bedroll, basket, drying pole with herbs), PoiDefinition HerbalistCamp (3 per world,
    plains/forest/birch grove, within 8 % of the radius) in HybridWorldSettings. All texts translated; Validate Dialogues OK.
-   **Console:** `encounters` (stages + this world's camps with distances), `encounter.trigger [id]` (a camp 15 m in front),
    `encounter goto|rescue|arrive|reset`.
-   **Checked in Play Mode (new world):** 3 camps placed; console camp -> herbalist + 3 wolves, wolves bite her down to the floor
    (24/80) and no lower; `encounter rescue` -> Rescued, floor off; talk without a village -> "Пойдёшь со мной?" / "Отдохни";
    village founded 150 m away -> "У меня есть деревня" -> Invited (trip 1.6 game h), she walks off; `encounter arrive` ->
    Herbalist #1 at the gate, HUD "Травница пришла в деревню."; her graph then starts at "home"; the save holds the meeting
    (Joined), the resident and the flag. **Not seen:** a real camp found by walking, the "no room" branch in play, killing the
    wolves by hand, the speech bubble lines (not caught on screen), load of a save mid-meeting.
-   Not done (next V6 steps): woodcutter (pinned by a tree), carpenter (broken cart, Deliver), hunter (boar); map icons for found
    meetings + the village; replacement meeting ~7 days after an NPC's death (VILLAGE_PLAN 13); "{0} пришла" is feminine -
    needs per-NPC wording when the men come; the camp needs real art. Test save of this run: 60746618.

### v0.1 --- 2026-12-18 (Resident bodies - the developer's models, man / woman per trade)

Developer: "я сделал модели нпс ... замени и подставь анимации ... несколько вариантов полов нпс ... если он уже приютил
лесоруба мужика, то женщину он не сможет найти (слот занят)". **Uncommitted. Checked in editor Play Mode** (six bodies standing
and idling in the world, one talking through the dialogue window).
-   Models: `Модели_демо_навь` zips (Tripo, Mixamo skeleton, 65 bones, ~6k tris, 4K base map, 1 m tall, T-pose) -> `Art/Models/
    Npc/<Body>/Npc_<Body>.fbx` + `_BaseMap.png` + `_Body.mat` (URP Lit, matte); bodies HerbalistF, WoodcutterM/F, HunterM/F,
    CarpenterM. **The Tripo files carry armature scale 0.01 - Unity's Humanoid then put the hips ~90 m up**; re-exported through
    Blender with the scale applied and the height set (men 1.78 m, women 1.68 m): `ProjectTitle/BlenderScripts/npc_prepare.py`
    (`blender -b --factory-startup --python npc_prepare.py -- <unzipped folder> Assets/NAV/Art/Models/Npc`).
-   **NAV > Npc > Build Npc Bodies** (`Editor/NpcBodySetup.cs`): Humanoid from the model (resets the bone map each run - an old
    map from another hierarchy made the avatar invalid), height check, base map at 2048, prefabs `Prefabs/Npc/Npc_<Body>` built by
    the same `NpcSetup.BuildPrefab` as NpcBase (residents' controller = the Kevin Iglesias clips for now, ragdoll, speech line,
    quest mark - the builder now adds NpcQuestMarker itself). Individual animations: the developer will find them later.
-   `NpcDefinition._bodies` (NpcBody: prefab, female, display name): Herbalist (woman "Травница"), Woodcutter (man "Лесоруб",
    woman "Лесорубка"), Hunter ("Охотник" / "Охотница"), Carpenter (man), Villager (all six, always "Житель"). New definitions
    Woodcutter / Hunter / Carpenter (no dialogue yet - their meetings come next), all in the scene's NpcManager.
-   Body index kept everywhere: `NpcActor.BodyIndex` + `DisplayName` (prompt, dialogue name), `NpcManager.Spawn(..., bodyIndex)`
    (random when -1), `CreateVisitor(..., bodyIndex)`, `ResidentSaveData.BodyIndex`, `EncounterSaveData.BodyIndex`.
-   **Man or woman at a meeting:** `NpcEncounterSite.BodyIndex` - random per spot but stable for the world (hash of the spot key
    x world seed), saved when rescued, the same person arrives at the village. **One slot per trade**: a woodcutter rescued /
    invited / living in the village empties every other woodcutter spot whatever their body (EncounterRegistry.TakenElsewhere is
    by NPC id = trade).
-   Note: the "!" mark sits ~0.75 m above the new heads (height 2.55 for the old 1.8 m dummy) - fine, lower if it looks high.
-   **Fixes 2026-12-18 later** (developer: "200+ ошибок, исправь"; "почему нпс летали, сделай чтоб они ходили ровно по земле
    (животные соответственно)"). **Uncommitted. Checked in Play Mode.**
    -   The errors were one NullReferenceException a frame (NpcBrain.NearestThreat) from a stray `Npc_HerbalistF(Clone)` without a
        definition that my body check left in WorldGenTest (an exception skipped its cleanup) and the scene was saved with it.
        Removed, scene saved; console clean in play.
    -   Residents: the NavMesh lies ~0.2 m over the terrain and only creatures were lowered to the real ground. `NpcAnimator` now
        lowers the model to the ground under the root (like CreatureAnimator), and the bodies got the player's `FootGrounding`
        foot IK (new optional `_owner`, `Paused` while lying; IK Pass on the residents' controller - `NpcSetup.EnableIkPass`).
        Measured: soles 0.00 m off the ground, six bodies.
    -   Creatures: lowering by the ground under the middle left deer 0.06-0.24 m in the air (rotation-only walk clips lift the
        hooves) and wolves up to 0.1 m in the ground. `CreatureAnimator` now finds the toe bones ("toe"/"hoof"/"paw", not "end"),
        measures each one's height over the sole from the baked rest mesh at Awake, and sets the lowest sole on the ground under
        it each frame (falls back to the middle when a model has no toes). Measured after: deer/wolves -0.05..+0.06 m.
    -   Quest mark lowered to 2.25 m (bodies rebuilt).

### v0.1 --- 2026-12-18 (Spawn camera at the horizon; no jump pose after pause / spawn)

Developer: "игрок когда спавнится, камера смотрит в небо" and "каждый раз когда игра ставится на паузу ... и при спавне
анимация показывает прыжок". **Uncommitted. Checked in Play Mode.**
-   Camera: the start pitch came from the scene camera's offset to the player, and the player is lifted onto the terrain after
    that - the camera ended below them, looking up. Now `ThirdPersonCameraController` starts at 10 deg down and `ResetView()`
    (behind the player, 10 deg down) runs on the new `PlayerMotor.Placed` event. `PlayerMotor.PlaceAt` = Teleport + Placed, used
    for spawn and load (SaveManager), respawn (PlayerDeath) and waking up (PlayerSleep); boat exit and console/video teleports
    keep the view. Checked: after spawn the view looks slightly down at the horizon.
-   Jump pose: `CharacterController.isGrounded` is true only after a Move that touched the ground - a paused frame (deltaTime 0)
    or the first frames after a teleport read "in the air". `PlayerMotor` skips its Update while paused, and the new
    `LooksGrounded` (grounded, or off the ground < 0.25 s without having jumped) drives the animator's Grounded, the hold-stance
    check and FootGrounding. Checked: paused 2 s and resumed - Grounded stays true, Idle plays, no jump.

### v0.1 --- 2026-12-18 (Village V6, part 2 - woodcutter, hunter, carpenter; map pins; man/woman lines)

Developer: "Продолжи по плану реализовывать систему деревень". **Uncommitted.** Edit Mode tests 22/22; Validate Dialogues OK;
checked in editor Play Mode (below).
-   **WorldGenerationVersion 17 -> 18**: three new meeting POIs (lowest priorities -11/-12/-13 - the older kinds keep their spots;
    their clear radius changes trees around them). A new world placed 3 of each kind (12 meeting spots with the herbalist's).
-   **Trouble kinds** (`NpcEncounterDefinition.Trouble`): Beasts (kill them all; Provoke Threats makes the boar angry from the
    start - new `Creature.Provoke()`), PinnedUnderLog (the NPC lies pinned - `NpcBrain.SetPinned`, IsLying - under a choppable
    OakLog laid across the body; chopped away -> Rescued), NeedsItems (their quest completed -> Rescued). Per-meeting help and
    thanks lines (`_helpLine`, `_thanksLine`; Collect Strings now gathers those and the bodies' `DisplayName`).
-   **NAV > Settlement > Set Up More Encounters** (`Editor/MoreEncountersSetup.cs`): Woodcutter (OakLog; camp: chopping stump, log
    pile; forest / birch grove / dense forest), Hunter (1 provoked WildBoar; camp: hide on a drying frame, fire ring; forest /
    plains / birch grove), Carpenter (quest **Q_CarpenterCart** "Колесо для телеги" - deliver 12 wood; camp: a cart with a wheel
    off; plains / forest). Dialogues Dialogue_Woodcutter/Hunter/Carpenter: trouble, thanks once (man's / woman's words), the
    invitation (room / full / no village / later), on the way, at home. Camps are placeholder primitives.
-   **Man / woman wording**: new condition `SpeakerFemale` (StoryState.SpeakerFemale, set by the dialogue window from the NPC's
    body); arrival line by body - "{0} пришёл в деревню." / "{0} пришла в деревню." (new key "{0} has arrived in the village.").
-   **Map pins**: `Core/MapPins` + `MapUI` world map diamonds with names - the village (green, "Деревня") and every meeting found
    (`EncounterRegistry.MarkFound` when the spot wakes) until its NPC is invited.
-   **Checked in Play Mode** (console camps next to a founded village): woodcutter (woman body) lying, trunk across her;
    chopped -> Rescued, stands up; a man's body -> "Думал, так и помру..." -> invite -> `encounter arrive` -> "Лесоруб пришёл в
    деревню.", resident with the same body. Hunter: the boar went straight for him, health held at the floor (24/80), cries for
    help; boar killed -> Rescued -> man's thanks. Carpenter: "!" offer -> quest taken -> 12 wood -> "?" -> hand-in takes the wood,
    quest Completed, at once Rescued ("Снова на ходу!" over the head) -> invite. World map: "Деревня" + "Охотник" pins (the
    joined woodcutter and the invited carpenter dropped off).
-   Known: the trunk lands over the body's middle rather than the shins (the lying pose blends in over a few frames after it is
    placed) - reads as "pinned", fine for the placeholder. While a meeting NPC is hurt in the wild they also cry the generic
    "Помогите! Кто-нибудь, помогите!" (NpcBrain), not only their own line.
-   Gotcha: the Unity editor is shared with other sessions - a recompile during Play Mode (another session's script change)
    resets statics (StoryState.Instance null, UI NullReferenceExceptions); restart Play Mode then.
-   Not done: replacement meeting ~7 days after an NPC's death (VILLAGE_PLAN 13), real camp art, individual animations, map pins
    on the minimap. Next by VILLAGE_PLAN: V7 housing / carpenter / blueprints / storage.

### v0.1 --- 2026-12-18 (Wolf on the developer's own rig - clips retargeted)

Developer: "в папке с моделями лежит файл скелета волка, обнови нынешний скелет, чтоб исправить старую анимацию".
**Uncommitted. Checked in editor (pose renders) and Play Mode.**
-   Source: `Модели_демо_навь/gray wolf (1)-rigged.fbx` - the same Tripo wolf on its own rig (49 bones: root, Hips, Spine_1..4 +
    Spine_2001 for the front legs, Head/Chin/Ears, Tail_Base..Tip, Back_Leg_Pelvis/Upper/Lower/Ankle/Foot/Foot_1/Tip,
    Front_Leg_Shoulder/Upper/Lower/Ankle/Foot/Tip) with proper skin weights, no clips; units cm. Copied to
    `Art/Models/Creatures/Wolf/Wolf_Rigged.fbx`. Before: the mesh sat on the ithappy Dog_001 skeleton fitted by fit_animal.py
    with automatic weights - the neck and legs tore and bent wrong.
-   **NAV > Creatures > Rebuild Wolf On New Rig** (`Editor/WolfRigSetup.cs`): Generic import scaled to the old wolf's length
    (1.67 m), embedded texture extracted (`RiggedTextures/Image_0`, 2048) -> `Wolf_Rigged.mat`; the three clips (Dog_001
    idle / walk / run, the rotation-only copies) **retargeted** frame by frame (30 fps): each mapped bone gets the old bone's
    world rotation away from its rest pose, applied over the new bone's rest (bone rolls/stances may differ) ->
    `ClipsRigged/Wolf_idle|walk|run.anim`; `Wolf_Rigged.overrideController` (same creature controller); ForestWolf.prefab's
    Model replaced, its ragdoll rebuilt (`RagdollSetup` now reads this rig: Hips, Spine_2001, Head, Tail_Base, Back_/Front_Leg
    Upper/Lower - `PickNamedQuadrupedParts`; `BuildCreature(path, mass)` internal). `CreatureAnimator` finds this rig's feet
    ("Back_Leg_Tip_L" etc.). The old Wolf_NAV files are kept.
-   Checked: side renders of walk/run/idle - joints bend cleanly, idle matches the original (head down sniffing); in play 8 wolves
    idle/walk on the right clips, lowest point 0.00-0.05 m off the ground, they attack (they killed the hero), a killed wolf
    falls as a 14-part ragdoll.
-   Not done: no new clips (attack is still the CreatureAnimator lunge); the deer and the boar still use the fitted pack rigs.

### v0.1 --- 2026-12-18 (Village V7 - houses: community chest, house plots, blueprints, the carpenter builds, placing a house as a ghost)

Developer: "Начинай V7"; then "игрок подходит к строителю ... постройка появляется как призрак (как в обычной системе
строительства), игрок выбирает место, если сильный склон - нельзя" and "дома надо строить на более ровных поверхностях (как
правило)". **Uncommitted. Edit Mode tests 22/22; Validate Dialogues OK; checked in editor Play Mode.**
-   **Community Chest** piece (`CommunityChest` on a copy of the chest + a carved band; 12 wood + 2 resin, workbench) - the village's
    store; `VillageStorage` = every placed community chest inside the fence (Count / Has / TryTake all-or-nothing). Residents
    never touch the player's chests (decision 4).
-   **House Plot** post (`HousePlot`: E cycles the trade - "anyone" or a trade no other plot has; radius 6 m; the trade saved with
    the piece through the new `IPieceState` / `BuildingSaveData.State`).
-   **HousingSystem** (Settlement object, every 2 s): a plot's house = a placed bed within its radius that is a home (roof over it,
    walls round it, a door near - the chief's house rules, `ChiefHouseProbe`); a resident without a home moves into a free house
    on a plot accepting their trade ("{0} теперь живёт в новом доме."); a home that stops being one (bed/roof/wall/door gone) ->
    homeless again. The trade's own station joins the rule with V8 (no stations yet).
-   **HouseBlueprint** (data: pieces in build order relative to the plot post) + `Blueprint_SmallHut` "Малая изба" (4x4 m: 4 wood
    foundations, 7 walls + a door facing the post, 4 gable halves, 4 roof slopes, a bed; 89 wood, 8 stone, 2 hides). NAV >
    Settlement > Capture Blueprint From Selection makes one from a built house (select the plot post, then the pieces).
-   **ConstructionSystem** (Settlement object): a site = plot + blueprint; the pieces still to build stand as ghosts
    (`PiecePlacer.Ghost`, the player's valid-ghost material); the village's carpenter gets the plot as his work place and, while
    "Working" there (his day; hammering clip), every 8 s takes the next piece's cost from the community chests and puts it up
    (`PiecePlacer.Place` = Instantiate + Configure, its own VillagePiecePlaced event - PlayerBuilding untouched, 12.2); missing
    materials -> he stops and calls "Нужно: Камень x2" (every 15 s), the panel lists it. Finished -> NavMesh rebuild, housing
    refresh, "Дом построен: Малая изба.". Saved (`SaveGameData.Constructions`: blueprint, origin, yaw, next piece) - the rest
    stands as ghosts again after a load.
-   **Placing a house (developer's flow):** carpenter at home -> "Построй нам дом." -> his panel (`CarpenterPanel`: the houses,
    their materials needed / in the chests, "Выбрать место"; sites under way and what they lack) -> `BlueprintPlacer`: the whole
    house follows the aim as a ghost (its middle under the crosshair, the door toward the player); R turns 90 deg, the wheel 15;
    LMB places it (the swing is held back), RMB / Esc cancels; red with the reason on screen when: outside the fence, **not flat**
    (the rule: the ground under the foundations - each one's corners and middle - may differ by at most 0.5 m,
    `ConstructionSystem.MaxGroundSpread`, also checked when a site starts), something in the way (placed pieces, trees, rocks
    taller than 1 m; bushes and pickups don't count), water. Placing puts down the plot post and starts the site.
-   **Prefab fix (pre-existing):** WoodRoof's slope collider + ridge snaps and WoodGable's collider + Top snap faced the other way
    from their look (a roof looked like it rose outward where its collider rose inward). The colliders/snaps were turned to match
    the look (the look of houses the player already built stays the same; only their colliders move to where they are seen).
-   **Console:** `houses`, `house build [blueprint] | finish | cancel | panel`, `storage [fill]`.
-   **Checked in Play Mode:** carpenter dialogue -> panel -> "Выбрать место" -> green/red ghost (a 0.53 m spread showed "Здесь
    слишком неровно"); placed on flat ground -> post + site -> with 20 wood and no stone he stopped on "Камень x2"; chests filled
    -> the hut went up piece by piece, roof and gables right, the house check passed (roof, walls 8/6, door) and the carpenter
    moved in; save mid-build -> restore -> same next piece, 16 ghosts back.
-   Not done: pegs/rope round a site, hammer sounds/dust, the house plot sign showing its trade in the world, more blueprints,
    trade stations as a housing condition (V8), `SettlementSanityChecks` for blueprints.
-   Next by VILLAGE_PLAN: V8 trades (woodcutter, hunter, herbalist, carpenter's crafting) filling the community chests.

### v0.1 --- 2026-12-18 (Leshy: the developer's Mixamo "Mutant" animations)

Developer: "Проверь эти анимации ... Добавлены ли они к боевой версии лешего?" (they were not) -> "Да, подключай". **Uncommitted.
Checked in editor Play Mode** (walk/run blend while chasing, every action's pose at its hit moment, feet on the ground).
-   Source: `Desktop\анимации` (11 Mixamo Mutant FBX) -> `Art/Models/Characters/Leshy/Animations/Mutant/Mutant_*.fbx`, imported
    Humanoid, in place (root travel/turn dropped; walk/run/idle/turns loop).
-   The Leshy's rig is Tripo's with bones renamed mixamorig:* - rest poses differ from Mixamo's, so the clips can't be used as
    they are. **NAV > Characters > Bake Leshy Mutant Animations** (`Editor/LeshyMutantSetup.cs`) builds a Humanoid avatar from the
    Leshy model's T-pose (by the mixamorig names), plays each clip on it through Unity's humanoid retargeting (AnimationMode
    sampling - a PlayableGraph doesn't move bones in edit mode) and records 30 fps Transform clips of his own Generic rig
    (`Leshy_M_*.anim`). In the game he stays Generic (LegGrounding, the small form, the ragdoll unchanged).
-   Measured while baking (`LeshyMutantSpeeds.asset`): walk 3.1 m/s and run 4.35 m/s of ground at his 4.6 m; hits - jump attack
    1.70 s (hands lowest), swipe 1.30 s, punch 0.30 s (hand fastest); lengths 3.7 / 2.67 / 1.1 s; roar 5.4 s.
-   `Leshy.controller`: Idle / Walk / Run blend on Speed (thresholds at his own speeds: all walk at the patrol 1.1 m/s, all run at
    an enraged chase 2.15 m/s); Slam = Jump Attack, Sweep = Swiping, **Punch (new)**, Roar = Roaring; his own HitReact kept;
    TurnLeft / TurnRight (stepping on the spot while the agent turns him); Die (Dying - 0.6 s lead-in, then the ragdoll, Death Rule).
-   Code: `LeshyAction.Punch` (last - network numbers kept; a close blow is the punch 35 % of the time: 30 damage, 2 m in front,
    r 1.3, 90 deg); LeshyAudio/LeshyDust handle it; `LeshyAnimator` - run clip speed and walk/run blend speeds (the clips play
    slower, ~0.35-0.45, so his feet don't slide at his slow speeds; playback floor 0.25), turn bools from the yaw rate, the death
    lead-in. The boss prefab got the measured hit delays / durations / roar length. Build Leshy Animations / Build Leshy Boss keep
    the Mutant controller and timings when the baked clips exist.
-   Fix (developer: "почему анимации так сильно отличаются", "очень сильно раздвигает ноги"): humanoid retargeting carries
    each bone's offset from its avatar's reference pose; the Leshy's reference was his model stance (arms lowered, legs
    ~20 deg apart, back straight) and the Mutant's a hunched T-pose - so every frame got wide legs and lost the hunch. Now the
    baker first turns each Leshy segment (spine, neck, head, shoulders, arms, hands, legs, feet) to the Mutant reference's
    direction, then builds the avatar: stick-figure comparison of 7 key poses matches the Mutant's.
-   The jump attack's leap is cut to 30 % (`JumpHeightScale`): hips rise 1.3 m (was ~4); the feet still kick back high - that is
    the pose. Its hit is now 1.70 s (hands strike the ground; landing 1.5 s).
-   **Feet on the ground** (developer: "до сих пор ходит в воздухе ... подошва на пару миллиметров утоплена в землю"): LegGrounding
    read the sole from the foot bone alone with its bind-pose height (0.385 m) - the Mutant clips tip the foot, so a heel-up foot
    counted as lifted and a heel-down one was pushed up: soles up to 25 cm in the air. Now `EditorFindSoles` picks each foot's
    lowest mesh vertices (24 a foot, bind pose) and tracks them skinned like the mesh (up to 4 bones, weights); the lowest is the
    contact, the sole goes `_soleSink` (3 mm) into the ground; a clip's small lift of a standing foot (< `_plantedTolerance`
    0.08 m) is taken out; only standing feet set the body's height (a foot mid-step pulled him down). Fallback without sole
    points: foot + toe + toe-tip bone heights. Checked: standing sole -2 cm..-0.4 cm while walking.
-   **The slam is a leap at the player** (developer: "прыгал на игрока, как в анимации"): the Jump Attack clip carried the body
    4.25 m forward and snapped back when it ended (the hit landed far from him). The baker now takes that travel (humanoid RootT.z,
    his size) out of the clip and stores it as `_leapCurve` (clip time -> share of the way); `LeshyBoss.Leap` carries him along it
    to where his hands (`_slam.Reach` 1.27 m in front, measured) come down on the target - re-aiming until take-off, up to
    `_leapMaxDistance` 7 m, along the NavMesh (stops at an edge/obstacle). While chasing, a target within `_leapFromDistance` 9 m
    in front may be leapt at (`_leapCooldown` 7 s). Checked: from 6.5 m he lands 1.27 m from the player facing him; from 30 m - a
    7 m leap toward him. Remote copies follow the owner's transform.
-   To look at: the punch's hit is measured at 0.30 s (the fastest hand) - check it feels right.

### v0.1 --- 2026-12-19 (Village V8 part 1: the trades' job frame + the woodcutter)

Developer: "Давай дальше по плану деревень" -> VILLAGE_PLAN V8 (trades), split like V6: part 1 = the shared job frame and the
woodcutter; next parts: hunter, herbalist (herb nodes, medicine), carpenter's idle crafting. **Uncommitted. Checked in editor
Play Mode** (village + community chest + woodcutter via console, timescale 3).
-   `Gameplay/Npc/Jobs/`: `NpcTradeDefinition` (kind, range past the fence 20 m, keep-away from buildings 6 m, s per blow, rest s,
    yield item + min/max), `INpcJob` (Anchor, Status, Think, Stop), `WoodcutterJob`. `NpcDefinition._trade`; NpcManager gives a
    resident with a trade its job component; NpcBrain runs the job in working hours when there is no WorkPosition (the carpenter's
    building site still comes first), stops it on fear / talk / going down / end of work; `SetJobState` (Working/Walking/Idle) drives
    the body (Working = the hammering loop for now).
-   Woodcutter: nearest grown tree within village radius + 20 m, off the fence line (+-4 m) and 6 m from building pieces, reachable on
    the NavMesh; a blow every 3 s (`ApplyGatherHits`), the trunk falls as for the player; `ResourceNode.FelledByNpc` = no drops and no
    sapling pickup; after 5 s the trunk is removed and he carries 1-2 wood + the tree's sapling (always) to the nearest community
    chest (`VillageStorage.Add/Take` new), then takes a sapling from the chests (the same kind first) and plants it 2-6 m from the
    stump by the player's planting rules. No sapling -> he rests (no thinning of the forest); trees of a kind without saplings
    (some generated "NSK_tree01" trees) are felled only while some sapling is in stock; winter -> no planting, rest. Lines shouted
    over the head (12 new strings, RU added). Job state isn't saved (starts afresh after a load).
-   `TreeGrowthSystem.SpeciesOfTree` (public), NAV > Settlement > Set Up Trades (`Editor/TradesSetup.cs`: Trade_Woodcutter, Wood
    1-2, linked to Woodcutter.asset), console `jobs`.
-   Checked: tree felled, 2 wood + sapling in the chest, sapling planted; with 3 birch saplings stocked: 5 trees -> 9 wood, 5
    planted, saplings in stock 2 (no net loss). Edit Mode tests 22/22.
-   Fix (developer: "почему лесоруб ломает дерево, а скилл прокачивается у игрока?"): SkillXpSources gave Woodcutting XP on every
    `FallingTree.AnyFelled` whoever felled it. `FelledByNpc` now passes from the tree to its trunk/logs (set before Start) and
    `FallingTree.FelledByNpc` skips the XP; ForestWrath no longer provokes a peaceful Leshy at the player for a woodcutter's tree
    (the forest's wrath still grows). Checked: 3 trees by the woodcutter - player's Woodcutting XP stays 0.
-   Developer's decision (2026-12-19, answer to my question): **a woodcutter's felling still adds to the forest's wrath** (ForestWrath
    unchanged there) - only the peaceful Leshy's provocation at the player is skipped.
-   Reworked (developer: "лесоруб убирал пни", "сам ходил вне участка в лес и возвращался после добычи 2-3 деревьев"): he never fells
    inside the village now - only past the fence line (+4 m) up to 45 m beyond it; a trip = 2-3 trees (`_targetsPerTripMin/Max`),
    the next tree the nearest to where he stands; after each tree he uproots the stump (`ResourceNode.Leftover`, 3 blows, then
    removed) and plants a sapling on its spot (or round it) - the tree's own, or for kinds without saplings a spare he took from the
    chests at the trip's start (unused spares go back); then he walks home with all the wood (+ saplings he couldn't plant: winter,
    no room) to the nearest community chest, rests 12 s and goes again. Checked: trip 1 = 3 trees outside the fence, 6 wood in the
    chest, 3 saplings planted on the stumps' spots, no stumps left; trip 2 under way.
-   Not yet: far-away residents ("Catch-up" - no work done while the player is away), a held axe and a proper chop clip, the
    10-day "forest doesn't thin" run, a work-cycle number check at timescale 1.

### v0.1 --- 2026-12-19 (Village V8 part 2: the hunter; each trade its tool and work clip; community chest 30 slots)

Developer: "Да, охотник"; "Общий сундук мал ... 30 слотов"; "почему ... охотник что-то рубит ... у каждой профессии свои
инструменты (лесоруб - топор, охотник - лук, строитель - молот, травница - руки, анимация сбора)". **Uncommitted. Checked in
editor Play Mode.**
-   `HunterJob`: game = neutral animals or peaceful ones (deer, an unprovoked boar), never predators or bosses, outside the fence up
    to 60 m past it; stalks to 18 m with a clear line, draws 1.6 s and looses a real `ArrowProjectile`
    (`LaunchFromResident`: no player behind it, his own body ignored, 40 damage - a deer in one, a boar in two); the kill is his
    (`Creature.KilledBy` = the job): no loot on the ground, no quest kill for the player (StoryState skips INpcJob kills); walks to
    the carcass, butchers 4 s (each loot drop at chance x 0.6), 1-2 animals a trip, then to the community chest. A beast coming at
    him - NpcBrain runs him home. Checked: a deer shot, meat + hide + bone in the chest, nothing left on the ground.
-   Planting by the woodcutter no longer counts for the player's "plant" quests (`TreeGrowthSystem.Plant(..., byResident)`).
-   Community chest: 30 slots (CommunityChest.prefab `_capacity`, HousingSetup `CommunityChestSlots`); the chest window builds its
    slots from the capacity; saves restore by slot index (old 10-slot chests just grow).
-   Tools and clips: `NpcTradeDefinition` got `_toolPrefab`, `_toolInLeftHand`, `_workStyle` (Hammer 0 / Chop 1 / Gather 2 / Bow 3).
    Trade_Woodcutter = StoneAxe_held + Chop (Kevin Iglesias MiningOneHand01_R - Wall: a side swing at an upright trunk);
    Trade_Hunter = HuntingBow_Held in the left hand + Bow (BowShot01 Load -> Hold, `Shoot` -> Release -> Load; HunterJob.Loosed
    fires it); Trade_Carpenter = WoodHammer_held + Hammer (HammeringGround - the building site); Trade_Herbalist = bare hands +
    Gather (Gathering01). NAV > Npc > Set Up Work Tools (`Editor/NpcToolsSetup.cs`): the work states + WorkStyle / Shoot /
    HoldingItem / HoldingLeftItem / HoldStyle on NpcAnimatorController (NpcSetup's rebuild keeps them), and on every resident body
    B-handProp.R/.L sockets in the fist + HandGrip fitted from the model (`HandGripSetup.FitGrip`, now shared with the hero's
    setup) + `NpcToolView` (shows the tool through the working hours, hides it at home / in bed, sets WorkStyle and the grip
    bools). Npc_WoodcutterF has no finger chains in its avatar - her tool sits in the palm without a finger grip.
-   Checked in play: woodcutter swinging the axe, hunter loosing with the bow in the left hand, carpenter hammering, herbalist
    picking (the carpenter/herbalist via a console work spot - their own jobs come later).
-   Next V8 parts: herbalist's job (herb nodes, medicine), carpenter's idle crafting, cooking at the hunter's rack (stations).
-   Fixes after the developer watched the hunter ("лук очень криво стоит ... слишком большой", "нет анимации сбора лута",
    "стрелы летят из головы"): the bow is scaled 0.75 on him (`NpcTradeDefinition._toolScale`; the pack's bow is 1.8 m on the
    hero); the sockets' turn is now matched in the trade clip's key pose (NpcToolsSetup.MatchHeroTurn: hero and resident sampled
    in BowShot Hold / the axe swing, the hero's socket carried over relative to the root - the copied bone turn was ~35 deg off);
    arrows leave from the bow (`HunterJob.ArrowOrigin` = the held bow, NpcToolView sets it); butchering plays Gather with the bow put
    away (`INpcJob.StyleNow`). Clip of a hunt: ProjectTitle/Video/hunter_v8_2026-12-19.mp4 (recorded with a temporary follow
    camera, removed).

### v0.1 --- 2026-12-19 (Village V8 part 3: herbs, remedies and the herbalist)

Developer: "покажи мне как работает охотник и после приступи к травнице". **Uncommitted. Checked in editor Play Mode.**
-   NAV > Settlement > Set Up Herbs (`Editor/HerbsSetup.cs`): four wild herbs as world pickups (like the swamp's wild rosemary,
    picked with E) - Plantain, St John's Wort, Chamomile, Yarrow (primitive models + icons) on the plains, in the forests and birch
    groves (density 0.15, spacing 8); **WorldGenerationVersion 19**. Remedies at the workbench (known from the start): Plantain
    Bandage (3 plantain; `ItemDefinition._healAmount` 35 - used from the inventory, `PlayerHealth.TryUseHealing`, tooltip "heals N",
    not a food), St John's Wort Decoction (2 wort + 1 chamomile; food: +5 HP, 3 HP/s for 60 s), Herbal Tea x2 (2 chamomile + 1
    yarrow; food: +25 stamina, 7 min). RU strings added.
-   `HerbalistJob`: a downed resident first (runs to them, raises them with 40 HP), once a game day the hurt ones (< 70 %); else
    gathers the trade's herbs (world pickups only, never the player's drops) within 40 m past the fence, 4-6 a trip, puts them in
    the community chest and brews from the chests what the remedy recipes allow (2 a trip at most); winter: "the herbs sleep under
    the snow". Gathering clip throughout (bare hands). Trade_Herbalist got the herbs and recipes (Set Up Trades).
-   Checked: 83 herbs within reach of a fresh village; one trip = 6 herbs -> chest -> 2 Herbal Tea brewed; a downed carpenter
    raised (40 HP); a bandage used by the player: 30 -> 65 HP. Edit Mode tests 22/22.
-   Fixed (developer: "травы не отрастают заново", "нет своего стола травницы", "травница ставит свой стол в доме, в котором
    поселится (или плотник ставит там стол автоматически)"):
    -   `World/Plants/PlantRegrowth` (on the TreeGrowthSystem object): a world herb picked by the player (ItemPickup.PickedUp) or the
        herbalist (NotePicked) waits 3 game days (not in winter), then `WorldGenerator.RegrowNode` puts it back on its spot (off
        the gathered list; in an unloaded chunk it just spawns with it). Saved: `SaveGameData.RegrowingPlants` (dropped on a
        regenerated world). Console `herbs [regrow]`. Checked: 5 picked herbs back on their spots.
    -   Herbalist's Table (`HerbTablePiece`, 10 wood + 2 plantain at the workbench, `HerbTable` component; also in the player's build
        menu). `NpcTradeDefinition._homeStation`: HousingSystem sets it up in the house a resident moves into (or already lives in
        without one) - "the carpenter has set up ..." - under the roof by the bed, on the bed's floor, clear of the door and the
        furniture, with room in front. The herbalist brews at her table (the one by her home first); without one she asks for it.
        Checked: herbalist moved into a fresh hut, the table appeared by her bed; she brewed a bandage there.
-   Not yet: herbs aren't seasonal in the world (they stay visible in winter - only the herbalist stops).
-   **FPS fix** (developer: "фпс упал ниже 10 после введения профессий"): the cause was the herbs, not the jobs - 3506 herb pickups
    in the loaded chunks, each ~10 primitive parts (37 458 renderers) and a ContinuousDynamic Rigidbody. Now (HerbsSetup.LightenHerb)
    each herb prefab is one merged mesh (a sub-mesh per material, saved in Art/Models/Items/Herbs, no shadows) with a LODGroup culling
    it below 1.2 % of the screen, and a kinematic discrete body (it grows in place; `ItemPickup.SpawnInWorld` makes a dropped one
    dynamic again); herb density 0.15 -> 0.05. Measured in the editor: 1164 herbs, 1164 renderers, 0 dynamic bodies, ~54 fps
    (55 with the herbs hidden - they cost ~0.1 ms); three working residents cost ~1.5-3 ms in the editor (HandGrip ~1 ms of it).
-   Note: the herbalist's herb search walks all ItemPickups (FindObjectsByType) once per herb sought - fine now, a registry if it
    ever shows in a profile.

### v0.1 --- 2026-12-19 (Village V8 part 4: the carpenter between houses)

Developer: "давай, дальше плотника". **Uncommitted. Checked in editor Play Mode.**
-   `CarpenterJob`: with no building site (ConstructionSystem's WorkPosition still comes first and stops the job) he keeps the
    community chests stocked from the chests' own materials, one making (10 s) at a time at his workbench: wooden arrows to 30,
    flint arrows to 20, stone axes to 2, wooden hammer to 1 (`NpcTradeDefinition._stock`, Set Up Trades). No planks or beams
    exist in the game, so stock is the tier-1 wooden things. Short of materials he says which; all stocked: rests.
-   Carpenter's Workbench (`CarpenterBenchPiece`, 10 wood at the workbench, player can build it too): set up in his house like the
    herb table (`_homeStation`). `HerbTable` became `TradeStation` (trade kind per station), shared by the herbalist and carpenter.
-   Checked: moved into a hut, bench appeared, stock filled from the chests (30 + 20 arrows, 2 axes, hammer); a second house
    ordered - he left the bench and built.
-   House reserve (developer: "Да, держи запас"): the carpenter never takes the materials of one house (the dearest blueprint per
    material, `CarpenterJob.HouseReserve`: 89 wood, 8 stone for the small hut) - only what lies over it goes into stock; he says
    whether a material is missing or only reserved. Checked: exactly the house's worth in the chests -> nothing made; +10 wood ->
    30 arrows, the reserve untouched.
-   Fix (developer: "дом ставится в земле, глубоко, кровать и стол проваливаются"): the house stood at its post's height while the
    plot may rise 0.5 m elsewhere (ground through the floor), and the bed's pivot is 0.25 m above its feet but the SmallHut put it
    at floor height. Now `ConstructionSystem.OnGround` stands the house (site and placer ghost) on the highest ground under its
    foundations (they reach 0.57 m down - no gap on the low side), the post stays where aimed, `SiteAt` compares flat; Blueprint_
    SmallHut bed y 0.35 (HousingSetup too). Checked on the most uneven allowed spot: floor 75.31, ground <= 75.21, bed and bench on
    the floor. Houses built before this stay as they are - demolish and rebuild.
-   Fixed (developer: "Да, убери траву"): `TerrainTiles` empties the terrain detail cells (2 m) under every placed building piece
    (NAV.Core.GrassBlockers, solid collider bounds + 0.3 m), one tile a frame when they change; a demolished piece's cells get the
    generated plants back. Checked: none under a finished hut, they return after it is demolished.

### v0.1 --- 2026-12-19 (Village V8 part 5: the hunter's cooking)

Developer: "Да, делай готовку". **Uncommitted. Checked in editor Play Mode** (Edit Mode tests not re-run after this part).
-   Drying Rack (`DryingRackPiece`, 8 wood at the workbench, `TradeStation` for the hunter; also the hunter's home station - set up in
    his house like the table and bench; in-house placement itself not re-checked for the rack).
-   Dried Meat (new item + `DriedMeatFood`: +18 HP, +20 stamina, 1 HP/s, 25 min; recipe 2 raw meat -> 2, the player knows it);
    `NpcRoastMeatRecipe` (1 raw -> 1 Cooked Meat, residents only - the player roasts on a campfire).
-   `HunterJob`: after the meat is in the chests he cooks at his rack (8 s a dish, 4 a trip, the dish there is the least of),
    gathering clip, bow away; without a rack he asks for one.
-   Checked: 6 raw meat -> 4 dried + 2 roast.

### v0.1 --- 2026-12-19 (Village V9: village window, name tags, hints, border ring)

Developer: "Да, начинай V9". **Uncommitted. Checked in editor Play Mode.**
-   `UI/VillagePanel` (key **V**, action `Player/ToggleVillage`; NAV > Settlement > Set Up Village UI, `Editor/VillageUiSetup.cs`):
    level / radius / residents, each resident (what they do, home, health), community chests' stock, building sites with what
    they miss. Job status strings are localized (RU added).
-   Name over a resident within 10 m (in `NpcQuestMarker`; hidden while talking or lying).
-   `Presentation/Settlements/VillageRadiusRing` (on the Settlement object): the level-0 border while the chief's seat is in the
    build ghost (`PlayerBuilding.GhostPosition`).
-   HintsUI: five village steps (seat, invite, community chest, houses, village window) with `When`; they take over from the
    demo's step when their moment comes.
-   Map: the village and meeting pins were already there (EncounterRegistry).
-   Left from the plan's V9: a separate "Talk / Work / Orders" window on a resident (dialogue already covers talking and the
    carpenter's orders).

### v0.1 --- 2026-12-19 (Village V10: the village grows after the Leshy)

Developer: "Да, начинай V10". **Uncommitted. Checked in editor Play Mode.**
-   `Settlement` counts bosses defeated (`Creature.AnyDied` of a `BossActor`), saved (`SettlementSaveData.BossesDefeated`), and sets
    that level (clamped to the table) - also for a village founded after the kill. The fence moves at once ("The village has grown.").
-   SettlementTier1: level 1 = radius 35, 6 residents, `WorkBonus` 0.25 - woodcutter and herbalist bring more (chance of one more),
    hunter's loot chances +25 %, carpenter 25 % faster (`Settlement.Boosted / WorkBonus`).
-   Checked: the Leshy killed -> level 1, radius 25 -> 35 m, fence rebuilt; Save/Restore keeps level and count.
-   Left: the demo has one boss, so level 1 is the top.
-   Fix (developer: "после сна он заново дал это задание", "плотник не хочет ничего делать"): a resident with no meeting record
    fell through to the cart quest, and a completed quest was offered again. New condition `SpeakerIsResident` (appended to
    StoryConditionType): residents of all four trades open their home lines; the carpenter's completed quest goes to the move
    offer. Dialogues rebuilt (Set Up Encounters / More Encounters).

### v0.1 --- 2026-12-19 (Village V11, started)

-   `Presentation/Audio/VillageAudio` (on the Settlement; synthesised placeholders like the combat audio): knocks and dust for the
    builder and each piece he puts up, the woodcutter's blows (`WoodcutterJob.Struck`) with chips, rustle for gathering, bowstring,
    a horn when the village is founded or grows, dialogue mumble. Not yet listened to by anyone; gate creak not done.
-   Long editor run (4 residents, timescale 8, ~10 min) was taken over by the developer's play - exceptions not reported yet.
-   Left: the long run with its report, a build + smoke test with a village, FPS in the build.
-   Build smoke test with a village (`-navSmokeVillage`): builds, core checks pass, 4 residents work and fill the chests; frames by
    the village 38-46 fps (capped-looking 27.8 ms), no cost over the empty world. Game days did not advance in that run (someone
    played in the window; the test now holds the speed) - the multi-day criterion is still unchecked.
-   Fixed from it: magenta particles (VillageAudio added an ImpactEffects without materials), "!" over a trade resident, ghost
    stripping order of the house plot post (PiecePlacer.Ghost). Rebuilt to Builds/SmokeTest_V11 - not re-run.
-   Deferred (developer: "Пока не надо"): the village border circle and a minimap mark. Seen once: the world map showing only the
    village pin on a dark field when opened from code - check by hand with M.
-   Sounds (developer: "реализуй файл с описанием звуков"): `ProjectTitle/SOUNDS_v0.1.md` (every placeholder: folder, when, length,
    variants, priority, generator prompt; Leshy files; real packs; missing sounds). Drop-in replacement: files in
    `Assets/NAV/Resources/Audio/<name>/` replace the synthesised clips (`Presentation/Audio/SoundFiles`; village, combat,
    thunder). Door/gate creak (`BuildingDoor.AnyMoved`). Compiles; not yet run (recompiled during the developer's Play Mode).
-   Left of V11: re-run the build smoke test (fixed build, several game days).
-   Fix (developer: wolves and the Leshy inside the village, "они проходят сквозь двери"): the NavMesh leaves every doorway open
    for the residents, so beasts walked through shut doors and gates. `Creature.LateUpdate` now turns back a non-boss step through
    a shut door (`BuildingDoor.ShutDoorBetween`) or inward over the fence line except at an open gate
    (`Settlement.KeepsBeastOut`). The Leshy (BossActor) still breaks in - developer's choice. Checked in Play Mode: 4 wolves held
    at the fence with shut gates, one got in through an opened gate; a house door blocks shut, lets through open.
-   Five-day build run: not completed - the game window was closed early; re-run with the fence fix.
-   Fix (developer: the player moved with the console open; commands worked one time in ten): the Player action map stayed on
    while typing, so letters walked the player and opened the inventory/crafting panels, which took the keyboard.
    `PlayerInputHandler.SetTextEntry` turns the map off (console and chat); the console restarts field editing after Enter.
    Checked in Play Mode with synthetic key events (not with a real keyboard).
-   Carpenter (developer: "должен работать и в дождь... без материалов стоит и просит"): rain no longer sends him home (site or
    bench); with materials missing - at a site or for the stock - he stops hammering and asks (`NpcBrain.Ask`, the talk clip in
    bursts, a line every 15 s). Checked in Play Mode in heavy rain: asks without materials, hammers once the chest is filled.
-   Campfire (developer: "источник света остался где раньше старая модель"): `FireLight` lowered 0.5 -> 0.28 m, the flame glow
    particles rise less (gravity -0.5 -> -0.12, `VFX/CampfireFire.prefab`) so the glow stays on the logs. `FireVfxSetup` would
    set them back if run again.
-   V11 build run passed (plains village, game days 1 -> 6, 4 residents, chests stocked, 66/60 fps, 0 errors, 0 fails). The build
    predates the console, carpenter and campfire fixes. Not committed: waiting for the developer's playtest.
-   **Demo build 1.2.8:** bundleVersion 1.2.7 -> 1.2.8; Build Demo Config + Validate (OK, year OK); DemoConfig on for the build
    only (restored off, checked). `Builds/NAV_v1.2.8_Demo/NAV.exe` + zip (706 MB, without the Burst debug folder): Succeeded,
    0 errors, 59 warnings. Launch check: 45 s windowed, no exceptions. Smoke test of this build NOT run, not played by hand.
    All world saves moved to the Recycle Bin first (developer's request). Committed and pushed at the developer's request.
-   **Demo build 1.2.9 (2026-12-20):** bundleVersion 1.2.8 -> 1.2.9; Build Demo Config + Validate (OK, year OK); DemoConfig on for
    the build only (restored off, checked). `Builds/NAV_v1.2.9_Demo/NAV.exe` + zip (770 MB, without the Burst debug folder):
    Succeeded, 0 errors, 59 warnings. Launch check: 45 s windowed, no exceptions, menu music played. EditMode tests 22/22.
    Smoke test of this build NOT run, not played by hand. Committed and pushed at the developer's request; the repository is
    public and now holds the music packs (Asset Store licence - make it private).

### v0.1 --- 2026-12-20 (Shorts S107-S118 drafts)

-   **Shorts S107-S118** (drafts + `S1xx_RU_script.txt` in ProjectTitle/Video, RU only, no voice, no subtitles, no placeholder
    music), from the 18-20 Dec work: S107 помогите, кто-нибудь, S108 дом-призрак, S109 изба в земле, S110 лесоруб и пеньки, S111 стрелы из головы, S112 три тысячи трав, S113 волк на своих лапах, S114 леший прыгает, S115 двери не для волков, S116 шестой уровень за пять ударов, S117 новое главное меню, S118 у игры появился голос.
    Captured and rendered 2026-12-20 to D:/Новые_SHORTS_NAV/S107..S118 (edit: F:/Dev/RebonkVideo/src/shorts107). Only S109 has a
    reconstruction (labelled); S111 and S115 show the fixed behaviour, not the bugs. S101-S106 are not rendered. Before
    publishing S118: confirm the sound files' licences.

### v0.1 --- 2026-12-20 (Trailer plan "Сказ о богатыре")

-   `ProjectTitle/Video/Trailer_Skazka_Plan.md` (shots, voice-over, captions, sound, capture queue) + `Trailer_Skazka_RU_script.txt`
    (narrator text). 64 s, variant C of the 18.11 trailer options plus the village. Page: https://claude.ai/artifact/XbZsZ8ooPhL5XnK54j1mw2. Not captured.

-   **Trailer v1 rendered (2026-12-20), a draft to be reworked:** `ProjectTitle/Video/NAV_Trailer_Skazka_v1.mp4` (preview copy, do not
    commit), full quality `F:/Dev/RebonkVideo/out/trailer/`. 61.5 s, the developer's Zvukogram voice-over, edit in
    `F:/Dev/RebonkVideo/src/trailer/index.tsx`, footage `t_*` in public/footage/nav. New editor-only staging for capture:
    `Scripts/Dev/VideoCaptureStage.cs` (keys stage=hut|hearth|village|herbalist, warm, focus, close, nobuild). Music is from the
    Asset Store packs: check the licence before publishing. Not committed.

-   **Trailer v2 rendered (2026-12-20):** 95 s, structured after an action launch trailer (reference downloaded to
    `F:/Загрузки/valheim_trailer_ref`, structure only - none of its picture or sound is used). `F:/Dev/RebonkVideo/out/trailer/
    NAV_Trailer_v2.mp4`, edit `src/trailer2/index.tsx`, new footage `v_*`, `w_*`. Preview copy in ProjectTitle/Video (do not
    commit). Cards instead of most narration; 4 voice-over fragments kept. Music: Asset Store pack - check the licence.

### 2026-12-27 (Visual rework started: VISUAL_PLAN stage 0, branch visual/stage1, in progress)

-   **New pack from the developer:** the free Unity Asset Store pack "Terrain Asset Pack | Terrain Sample"
    (`Assets/TerrainSampleAssets`, 1.9 GB) - bushes, dry bushes, ferns, heather, grasses, dry grasses, plants and 16 ground
    layers (a moss one too). It is the main source of grass and bushes for stage 1. It also added HDRP (removed 2026-12-27 on the developer's request, the build is fine without it), Visual Scripting and
    Terrain Tools to `Packages/manifest.json`; the game is URP. Committed whole on the developer's decision (2026-12-27).
-   **Test point and baseline:** `Scripts/Dev/VisualShots.cs` (player build, `-navVisualShots <dir>`), seed 20261227, clearing
    x -460 z -240 yaw 225 pitch 8, forest point 320 / 0 / 120 / 8. GTX 1660, 1080p: clearing 27.2 ms at 08:00, 16.9 ms at 13:00;
    forest 32.1 / 30.3 ms. Trees and shadows cost the most. Chosen way for stage 1: lighten spruces and shadows first, then plants
    in layers drawn by instancing.
-   **Stage 1, first layer (accepted by the developer 2026-12-27):** `World/Generation/Undergrowth` draws ferns, grass
    tufts, tall and dry grass, herbs, heather, bushes, dry bushes and young spruces by instancing. Built by NAV > Visual > Set Up
    Undergrowth (numbers and tints live in `Editor/UndergrowthSetup.cs`), switched off by Remove Undergrowth. Scenery only: no
    ids, not saved, resources are where they were. Shader `NAV/Undergrowth` = TreeWind cut down to a one-metre plant.
-   **Changed in existing assets:** High shadows use a 2048 map (was 4096); SSAO in `PC_Renderer` runs after opaque from depth
    (was depth normals); `ForestBiome` grass density 0.35 (was 1).
-   **Measured (same points, 1080p, ms at 08:00 / 13:00):** clearing 17.0 / 13.8 (was 27.2 / 16.9), forest 21.7 / 20.4 (was
    32.1 / 30.3), no frame over 50 ms. The undergrowth itself costs about 1 ms on the clearing and 4 ms in the forest. The forest
    is still below 60 fps. Two shadow cascades would save about 2-3 ms more.
-   **Second layer (accepted by the developer 2026-12-27):** moss ground (`ForestMossLayer` in place of `ForestB`),
    dead branches, mossy logs, stumps and stones; High shadows use 2 cascades. Low plants hide under snow (cover 0.45).
-   **Young spruces are real trees** (developer's request): `YoungSpruce_WoodNode`, two axe blows, 1-2 wood, pointed top. Spawn
    entries added after saves exist must be `Late`: placed after all biomes' other entries, so saved node ids don't shift.
    `YieldToBuildings` hides one that would stand inside a building. The Leshy counts them like grown trees.
-   **Trees no longer vanish near the camera:** `CanopyCameraFade` used to hide the whole tree; now NAV/TreeWind dissolves only
    the needles between the camera and the player (`_NAV_CameraClear`).
-   **Measured (ms at 08:00 / 13:00):** clearing 14.7 / 13.0, forest 17.6 / 16.5. Running through the forest gives two hitches of
    about 70 ms, with and without the undergrowth.
-   **1.3, variant B (accepted by the developer 2026-12-27; 1.4 dropped: the developer doesn't want it):** `ForestStructureProfile` (asset
    `World/ForestStructure`, code `WorldGenerator.Forest.cs`): groups, passages shared with the undergrowth, glades, like heights
    next to each other, a soft edge. It leaves trees out after their id is taken, so saved ids stay (checked on 289 chunks: 0
    moved); what is added is `Late` with a `SpawnPattern` (ForestGroups, ForestEdge). Grown trees 8116 -> 8280. In old worlds
    about a quarter of the old tree places are empty now. Off: NAV > Visual > Remove Forest Structure. The grown spruce's
    prefab uses NAV copies of its meshes with a pointed top.
-   **Stage 2, light and fog, variant B (accepted by the developer 2026-12-27):** NAV > Visual > Set Up
    Warm Light makes copies (`*_Warm`) of the time, sky and grading assets and points WorldGenTest at them (six references);
    Restore Old Light points it back. Day length and hours now come from `DefaultTimeOfDaySettings_Warm`. New: `_lowSun`
    (08:00 about 26 degrees; 1.5 put the test clearing into the woods' shadow), sky `Pale`, ValleyMist tints by direction and an
    aerial haze. Night and overcast unchanged. Clearing 15.5 / 13.7 / 14.4 ms at 08 / 13 / 19 (was 14.7 / 13.1 / 14.1), forest
    17.4 / 16.5 (was 17.1 / 16.3).
-   **Known problem:** the game crashes on exit (D3D12Core.dll, 0xc0000005, after the save) in every test run that jumped to
    winter or went on to 23:00, never in those that ended by day. Not only under snow, as first thought. Cause unknown.
-   **Not checked:** a real old save, felling a young spruce with the axe in hand.

### 2026-12-27 (Combat C1: hit packet, uncommitted)

-   **New `HitInfo`** (Gameplay/Combat): amount, `DamageType`, attacker, point, horizontal direction, `CanBeBlocked`,
    `CanBeDodged`. `IDamageable.TakeHit(in HitInfo)` is what every attack calls now; `TakeDamage(float)` stays for bare amounts
    (console, scripted damage) and goes through the same rules with an unknown attacker.
-   **Receivers:** Creature, PlayerCombat, NpcActor, CombatDummy. **Sources:** melee, arrows (player's and residents'), creature
    bites, the Leshy's blows, spike traps, the dummy. `CreatureDefinition` has an attack damage type (Pierce by default).
-   **No balance change.** Block, parry and stagger behave as before: a block still works from every side and a parry does
    nothing to the attacker (that is C2). Nothing reads `CanBeDodged` yet, and creatures don't take their target from the attacker.
-   **Network:** `IRemoteProxy.TakeCreatureDamage` and `RemoteDamageRequested` still carry bare numbers, so a hit that crosses
    machines arrives without attacker or direction. There is no networking code in Assets to change; C2 needs it extended.
-   **Checked** in Play Mode in an empty scene with a scripted test (removed): open / blocked / parried hits, both as `HitInfo` and
    as a bare amount, sword, arrow, a resident's kill credit, trap, Leshy slam, a wolf biting on its own. **Not checked:** the
    real game world, hits on village residents.

### 2026-12-27 (Combat C2: frontal guard, guard break, parry reward, uncommitted)

-   **Guard covers the front only:** `PlayerCombat` Block Arc (180 degrees), centred on the camera's direction, not the body's: the
    body takes a moment to turn, and a parry raised in that moment has to count. Applies to parries too. A blow without a
    direction (`HitInfo.Untyped`, anything over the network) counts as frontal.
-   **Guard break:** a block needs the full stamina cost. With less, the blow comes through whole, stamina goes to 0, the guard
    falls until the button is released; `IncomingHitResult.GuardBroken` (no block XP, block and hurt sounds together). A parry
    stays free of stamina.
-   **Parry reward:** `IParryable` on the attacker. Ordinary creatures reel for 1.5 s (no moving or biting) and take 1.5x damage
    meanwhile; the Leshy doesn't reel but takes 1.25x for 1.5 s. Data: `CreatureDefinition`, header Parried. No push back: a wolf
    bites from 1.4 m, which is also a sword's reach. `CreatureAnimator` rears and sways the model.
-   **Stagger** never shortens a longer one already running; the knockback slide has its own timer. An ordinary flinch is still 0.35 s.
-   **Leshy** attack damage type set to Blunt in his asset (his blows already were).
-   **Checked** by scripted tests (removed). Empty scene, 48 checks: every angle, stamina limits, reeling, C1's damage sources.
    WorldGenTest, live creatures: a wolf blocked, breaking the guard, biting from behind; parry then sword, wolves from six
    sides: 6 of 6 parried, 5 of 6 counter-blows landed; a resident hit, bitten, downed; the Leshy parried.
-   **Known:** one aimed sword swing of six missed a reeling wolf at about 30 fps (contact swing, code unchanged, cause not
    looked into). A blow aimed level passes over a wolf. A poisonous bite still poisons through a block or parry.
    **Not checked:** multiplayer, how the timing feels by hand.

### 2026-12-27 (Combat C3: creatures wind up before they bite, uncommitted)

-   **An ordinary attack has three parts** (`Creature`, data in `CreatureDefinition`): wind-up, the moment it lands, recovery. It
    turns after its target for the first half of the wind-up, then the direction is fixed. It lands only on its target, within
    Attack Range + 0.15 m and 35 degrees to either side; otherwise it misses. The cooldown counts from the start of the wind-up,
    so the attack rate is as before.
-   **Wind-up / recovery (s):** wolf 0.6 / 0.3, bog lurker 0.6 / 0.35, snow leopard 0.55 / 0.3, boar 0.75 / 0.45, volkolak
    0.75 / 0.4. The Leshy keeps his own attacks.
-   **An ordinary hit doesn't interrupt a wind-up** (damage counts, no flinch): with a flinch on every hit, a fast weapon would
    keep a creature from ever attacking. Death, a parry's stagger and being made peaceful do cancel it.
-   **Runners can be bitten now.** Tracing a chase showed that a target running straight at a steady pace never was: the
    creature stopped to attack, decided a frame later, and the target was out of range again. Now it begins in the same frame,
    aims the chase 0.3 s ahead, and winds up on the run at the target's pace (capped at its chase speed) if the target was
    already running away. A sprinting player (8 m/s) still outruns a wolf (6.3 m/s).
-   **Look:** `CreatureAnimator` draws the model back and lowers it, then lunges so it is farthest forward as the attack lands.
    `Creature.Velocity` gives the animator the real ground speed.
-   **Checked** by scripted tests (removed). Empty scene, 36 checks: timing, damage and rate of all five kinds, dodges, runners,
    cancelling. WorldGenTest with the real player, wolves from six sides: standing bitten 6/6, walking back after 0.25 s safe
    6/6, sprinting aside safe 6/6, parried in the wind-up 6/6, sword counter 6/6; a fleeing resident bitten; the Leshy strikes.
-   **Not checked:** multiplayer (a copy shows no wind-up, only the lunge), several beasts at once, how the timing feels by hand.

### 2026-12-27 (Animal growls and combat C4: stagger builds up, uncommitted)

-   **Growls:** `CreatureAudio` on the five hostile animals' prefabs plays a random recording from
    `Resources/Audio/creature_windup/<voice>` when the wind-up starts, from the animal's mouth, heard to 25 m; a wind-up cut short
    cuts it. 19 clips, all real recordings under CC0; sources in `SOUNDS_v0.1.md`.
-   **Stagger build-up** (`Creature`, `HitInfo.StaggerPower`): each hit adds damage x stagger power; the bar is Stagger Threshold x
    full health (0.6; volkolak 0.5; Leshy 0 = never) and drains in 5 s. Full: it reels 1.2 s and loses a wind-up. No extra
    damage then - that stays the parry's reward. Nothing adds up while it reels.
-   **Weapon weight** by class (`WeaponStats.StaggerPowerOf`, override on the weapon asset): dagger and bow 0.5, fists and spear
    0.8, sword, hand axe and tools 1, greatsword 1.1, battle axe 1.2, mace 1.5, warhammer 1.6, shield bash 2.5. It also scales
    the flinch (0.35 s) and the push (0.5 m) of an ordinary hit; a sword's are as before.
-   **With the weakest weapon of each class,** hits to stagger a wolf / boar: sword 2 / 3, mace 2 / 3, battle axe 1 / 2, warhammer
    1 / 2, shield 3 / 7; dagger, spear, bow and fists kill first.
-   **Checked** by scripted tests (removed). Empty scene: numbers, drain, flinch and push, all five growls audible and cut.
    WorldGenTest: a boar fought with a mace was staggered once in each of two fights, with a dagger never; parry works.
-   **Known:** fast weapons miss at low frame rates (see the roadmap); in the test the dagger landed 7 hits in 28 s at 31 fps, so
    the boar outlived it. Not caused by C4. A hit that arrives over the network is a bare number and builds up no stagger.
    **Not checked:** how the growls sound to an ear, several beasts at once, multiplayer.

### 2026-12-27 (Melee hits: three causes of misses, uncommitted)

-   **Between frames.** A strike lasts 0.03-0.1 s, so at 30 fps the blade was tested in one or two poses, joined by a straight
    line that cuts the arc. Now, while the player swings, `PlayerAnimator` plays the frame's animation in steps of at most 1/120 s
    (Animator speed 1/steps, then `Animator.Update` for the rest in LateUpdate; at most 10) and `HeldItemView.RecordSample` keeps
    the blade after each; `PlayerCombat` goes through all of them (`IMeleeHitboxSource`: SampleCount, IsStrikingAt). Outside a swing
    nothing changes. Anything else that sets the player Animator's speed would be overwritten.
-   **The strike window closed too early.** Some swings only reach the target as they slow down (the hand axe's second chop 8-16 ms
    after its HitActive ended, so it never hit). `PlayerCombat` Follow Through 0.05 s keeps the blade live a moment longer.
-   **Passing within centimetres.** Living Target Margin 0.1 m widens the blade against living targets only; trees, rocks and
    walls still need real contact.
-   **Spear:** the mirrored second thrust never hit anything; the plain thrust plays in its place (`AttackCombo.VariantAt`).
-   **Measured on a boar at 1.4 m,** nine swings each: all ten weapon classes 9/9 at 60, 30 and 20 fps (before, at 1.3 m out of ten
    at 20 fps: mace 4, battle axe 0, hand axe 0, greatsword 1). A live boar with a dagger at 30 fps: 15 of 15 swings twice, dead in
    8 s (before: 7 hits in 28 s). A tree takes one chop per swing.
-   **Consequence:** fights get easier, most of all with light weapons and on slow machines. **Not checked:** other animals, the
    female body's clips, tree chopping at 20 fps, frame cost of the extra steps.

### 2026-12-27 (Combat C5: an early attack press is remembered)

-   `PlayerCombat` Attack Buffer Seconds (0.35): a melee attack pressed that long before the weapon is ready again swings as soon as
    it is. One press only, never a queue. Forgotten when stale, on death, in a menu, with another weapon in hand, or when the guard
    is raised after the click. Without stamina at that moment nothing happens, as before.
-   **Checked** in WorldGenTest by a scripted test (removed), 10 checks. Clicking every 0.5 s with a sword (ready every 0.6 s) gives
    10 swings in 6 s, was 6. **Not checked:** how it feels by hand.
-   **Git:** C1-C5 are on the branch `combat/stage1` (local, not pushed, not merged into main).

### 2026-12-28 (AI A2: beasts lose and remember their target)

-   **Both suspicions from `05_NAV_PLAN.md` were true:** a hunt ended the moment the target left the detection radius (wolf: 10 m), and
    until then the creature knew the target's exact place even through walls.
-   **Now** (`Creature.TickPerception`) a hunting creature keeps checking, five times a second, whether it still sees or hears its target:
    all around, out to Detection Radius x Hunt Sight Multiplier (2; a crouching player half that), other creatures don't block the view.
    Out of sight for less than 1 s it still knows (a tree trunk). Longer: it runs to where it last saw it, walks from point to point
    within Search Radius (6 m), and gives up Forget Seconds (12) after the last sight. Seen again on the way = the chase goes on.
    The old hard limit (40 m or 4 radii) stays. Data: `CreatureDefinition`, header Memory.
-   **Leshy:** 90 s and 15 m - he is slow and steps out 26-40 m away, so with 12 s he would give up before he arrived. He leaps only at
    a target he knows the place of. `IsEngaged` now includes looking for a lost target (boss bar, no despawning meanwhile).
-   **Hits:** an unaware creature turns on `HitInfo.Attacker`. A blow from nobody: it looks 10 m back along it. Before, one shot from
    outside its radius set off for the world's origin. Deer flee from the attacker.
-   **Checked** by scripted tests (removed). Empty scene, 23 checks: open ground, wall, trunk, shot from 30 m, crouching, pack in a file,
    boar calming down, dead target, deer. WorldGenTest with the real player circling among trees: a wolf knew where he was 100% of the
    time, the Leshy 91%; the Leshy lands slam, sweep and punch on a standing player.
-   **Consequence:** a wolf now hunts to about 20 m instead of 10, so running away in the open is harder and hiding behind something
    works. A boar shot by the village hunter now goes for him. **Not checked:** how it feels by hand, the hunter's
    fight with a boar, multiplayer. A creature that can't reach its target (a player on a roof) still waits below (A7).

### 2026-12-28 (AI A1: several attacks per beast as data, the wolf's leap)

-   **`CreatureAttack`** (Gameplay/AI) describes one attack: distance from-to, own cooldown, weight, priority, share of health (phases),
    wind-up, tracking, recovery, leap (seconds, distance, stop short, height), damage, type, reach, arc, poison, depth of the crouch.
    `CreatureDefinition.Attacks` = the plain bite (the old Attack fields, unchanged) + the list More Attacks. The Leshy keeps his own.
-   **Choice** (`Creature.AttackInReach`): among the ready attacks by weight, also those that need the target closer - picked, they mean
    "run on". Kept for 3 s: re-rolled every second, the leap won 80% of approaches; now about half. After any attack at least Attack
    Pause Seconds (0.25). `AttackWindupStarted` now passes the attack.
-   **Wolf's leap:** from 3-6 m, crouches 0.65 s, 0.42 s in the air, 16 damage (bite 12), stands 0.7 s afterwards, every 7 s at most. Where it
    lands is settled at take-off. Not over anything that breaks the NavMesh. Procedural, no clip (`CreatureAnimator.TickLeap`).
-   **Fixed on the way:** the crouch of every wind-up (C3) was invisible - setting the toes on the ground lifted the body straight back.
-   **Checked** by scripted tests (removed), empty scene, 16 checks at 170 and at 15 fps: hit, step aside, running back, parry, heavy hit in the
    air, fence, runner, choice, attack rate of all five beasts unchanged. WorldGenTest before the last fixes to landing and crouch: three wolves on the
    real player, 4 leaps and 41 bites in 30 s. **Not checked:** how it feels by hand, the leap on steep slopes, multiplayer (a copy
    only slides and lunges).

### 2026-12-28 (Building B1: health and repair of pieces)

-   **Health:** `BuildingPieceDefinition` Max Health: wood 100, workbenches and palisade 150, oak 200, forge and furnaces 250, bog oak and
    gates 300, stake trap 80, campfire 60. 0 = can't be damaged: chief's seat, house plot, ladya. `BuildingPiece.TakeBlow / Repair`, static
    events AnyDamaged, AnyBroken, AnyRepaired. A piece is **not** an `IDamageable` on purpose: creatures hunt anything that is one.
-   **Who breaks things:** only the Leshy so far (`LeshyBoss` Building Damage, share of his blow's damage, 1; 0 = off). The player's own
    weapons and ordinary beasts do nothing to buildings (beasts: A7). A broken piece drops its whole cost and what it held
    (`PieceRemoval`, shared with the hammer's Demolish).
-   **Repair:** second slot of the hammer's menu. Free, to full, where the piece could be built (its workbench nearby). The aimed
    piece is tinted red to green by its health, the line under the crosshair says how much is left or what is missing.
-   **Look:** below 75% and 25% of its health a piece darkens. `PieceTint` is the only place that writes property blocks on pieces.
    Sounds and chips: `VillageAudio` (the woodcutter's chop and the hammer's knock, no new recordings).
-   **Save:** `BuildingSaveData.Damage` = damage taken, 0 in old saves = intact. Format version unchanged.
-   **Console:** `piece`, `piece damage 40`, `piece repair` for the piece under the crosshair.
-   **Checked** in WorldGenTest by a scripted test (removed), 15 checks: wear, breaking, a chest spilling, the chief's seat, repair with
    and without a workbench, Demolish, save data through JSON and back, an old save, the Leshy (6 blows, 4 walls), a wolf
    beside a wall. **Not checked:** a real village under the Leshy, a full save file from the menu, multiplayer (damage stays on the
    machine that ran the blow). Nothing holds up yet: a roof stays in the air when its wall is gone (B2). Residents don't repair.

### 2026-12-28 (Building B3: comfort and rest)

-   **Comfort** (`Comfort.Measure`): 0 outside; indoors 1 + the best piece of each group within 8 m (Fire, Bed, Table, Seat, Storage,
    Craft, Decor). Indoors = a roof overhead and building pieces on 70% of the way round, so an open door does no harm. Given by
    `BuildingPieceDefinition` Comfort Group / Comfort: campfire 1, bed 1, carved table 2, chief's seat 2, chests 1, loom and herb table 1,
    carved pillar 1, carved arch 2. The most is 11.
-   **Rest** (`PlayerRest` on the scene's player): 10 s indoors without being hurt for 10 s, or waking up in a bed, gives +25% stamina and
    +50% health regeneration for 5 min + 1 min per comfort level above 1. Kept full while indoors. The bonus itself doesn't grow with
    comfort. Numbers: `ScriptableObjects/Building/ComfortSettings`. New stat `HealthRegen` (22) - base + food goes through it.
-   **Shown:** "Resting (comfort N)" under the crosshair, a slot with a ring after the food, "Comfort +N" in the hammer's menu. Console:
    `comfort`, `comfort rest [seconds]`. The seconds left are saved with the character (0 in old saves). Gone on death.
-   Set up by NAV > Building > Set Up Comfort (changed WorldGenTest: PlayerRest on the player). **Checked** in WorldGenTest by a scripted
    test (removed), 12 checks in the village hut. **Not checked:** oak houses, a full save from the menu, multiplayer.

### 2026-12-28 (Building B2, first part: structural support shown and required)

-   **`StructureSolver`** (numbers only; NAV > Building > Run Structure Checks, also on every recompile): support starts at the
    material's maximum on the ground and is lost per metre, less upwards than sideways; the best neighbour counts, between two
    opposite ones their average. **`StructureSystem`** finds what touches what (prefab colliders as boxes, 6 cm) and what stands on
    the ground (terrain, rocks; not trees), solves the building asked about and keeps it until a piece is built or removed.
-   **Materials** (`Structure_Spruce / Oak / BogOak`): max 100 / 150 / 220, min 10, loss per metre sideways 0.2 / 0.14 / 0.1, upwards
    0.14 / 0.1 / 0.07. In the game: 8 spruce walls or 13 oak posts on top of each other, 8 oak floors out from one post. Furniture and
    stations have no material: they stand anywhere and hold nothing up.
-   **In the hand** (`PlayerBuilding`): a piece nothing holds up can't be placed, the line under the crosshair says why; the ghost and the
    placed piece aimed at are coloured - blue on the ground, then green to red. `piece` in the console tells the number.
-   **Nothing falls yet, on purpose:** old saves with floating houses stay as they are (but nothing can be built onto a floating
    part), and so does what stood on a wall the Leshy broke. The carpenter's building isn't checked either.
-   **Checked** in WorldGenTest by a scripted test (removed), 12 checks: 8 village huts at different angles on slopes hold (weakest piece 33%),
    poles, console, bridge between two posts, a pole without its foot, placing by the hammer. 596 joined pieces: 35-38 ms once after
    each change (in the editor), the ghost 0.005 ms a frame. **Not checked:** a real old save, a big oak house built by hand, multiplayer.
-   **Next for B2:** the collapse, separately and after the developer has built with this: a delay after loading, an exception for the
    village's houses, falling as damage (`BuildingPiece.TakeBlow`) wave by wave.

### 2026-12-28 (The carpenter repairs the village)

-   **`CarpenterJob`** mends every damaged piece inside the village (`Settlement.Contains`), whoever built it: one within 5 m of him
    first, else the worst off. He walks to ground beside it (a roof from below, up to 3 m to the side), hammers `NpcTradeDefinition` Repair
    Seconds (6, less with the village's work bonus) and it is whole. Free, like the player's hammer; needs no chest or workbench.
-   **Order:** a building site first; repairs before a site that waits for materials (`ConstructionSystem` lets him go and calls him
    back) and before making stock. A piece he finds no way to is left for 2 min. Far from the player: four pieces a round.
-   **Checked** in WorldGenTest by a scripted test (removed): a hut with 12 damaged pieces mended in 94 s of game time, the door at 10%
    first; a wall outside the village left alone; a site without materials; the away round. **Not checked:** a real village after the Leshy.

### 2026-12-28 (AI A4: between attacks)

-   **Turns** (`Creature`, data in `CreatureDefinition`, Between Attacks): wolf, volkolak and snow leopard circle their target between attacks;
    of a pack Pack Attackers (1) goes in at a time, who has waited longest first, the rest are in the new state `Circle`. A turn not used in
    5 s passes on; one that reels gives its turn up. Walked up to, a waiting one bites. After a target that has been running away for
    0.6 s all of them give chase. Boar, bog lurker (Circle Distance 0) and the Leshy are as before.
-   **What circling looks like** (reworked the same day, the developer: "не выглядит естественно"): stretches of walking at its own distance
    (0.8-1.35 of Circle Distance) and pace, standing to watch the target, short feints, the way round chosen away from the nearest of
    the pack. The body faces where it walks - there are no sideways clips.
-   Animals now swing round to a target at 540 degrees/s instead of at once.
-   **Fights are calmer:** a wolf alone attacks 10 times in 30 s (was 25), three wolves together about 19. **Checked** by scripted tests (removed):
    empty scene, 11 checks; WorldGenTest, three wolves on the standing player: 15 attacks in 25 s, never two at once, 65% of the time circling.
    **Known:** a man who walks sideways past them is rarely hit (3 of 13), as since C3. **Not checked:** how it looks and feels by hand.

### 2026-12-28 (Wolves climbing on each other: fixed)

-   **Reported by the developer:** circling wolves hopped up as if standing on one another. `CreatureAnimator.GroundHeight` took the back of
    the wolf next to it for ground and lifted the model by up to 0.6 m. Now nobody (`IDamageable`) counts as ground, for the Leshy's
    feet (`LegGrounding`) too, and `LocalNavMesh` leaves creatures and residents out when it is built. Circling beasts
    move apart when nearer than 2.2 m to another of the pack.
-   **Checked** (scripted, removed): four packs of four wolves, 30 s: 18 hops up to 0.68 m before, none after.

### 2026-12-28 (AI A3 and A6: hearing, fear of fire)

-   **Noise** (`PlayerNoise` on the scene's player, numbers in `ScriptableObjects/Player/NoiseSettings`): how far the player is heard now -
    walk 4 m, sprint 9, crouch 2 (less with sneaking), jump 7, swing 6, a hit on a body 12, chopping and mining 20, bow 5, hammer 18; dies
    down by 8 m/s. Walls don't stop it. Set up by NAV > Player > Set Up Noise (changed WorldGenTest).
-   **Hearing** (`Creature.TickHearing`, Hearing in `CreatureDefinition`): a hostile creature that hasn't noticed anyone goes to where the
    noise came from (roughly, 15% off), looks about for 5 s and goes home. While hunting, hearing the target counts as seeing it.
    Hearing: wolf and leopard 1.2, volkolak 1.3, Leshy 2 (an angry one hears the axe from 40 m), others 1. Peaceful ones and deer don't react.
-   **Fire** (Fire Distance): wolf and snow leopard 5 m, boar 4 m; the unclean (volkolak, bog lurker) and the Leshy aren't afraid. While
    the target sits within 3/4 of that of any `HeatSource` (campfire, forge, furnaces) they circle outside and don't attack. Hurt
    there, a beast forgets its fear for 10 s. After 25-40 s it loses interest and leaves everyone alone for 25 s.
-   **Checked** by scripted tests (removed): empty scene, 13 checks; WorldGenTest: noise of real walking, sprinting and crouching, a chop
    bringing a wolf from 20 m, three wolves held off by a real campfire in three runs. In the very first run they did attack
    (7 times): most likely the fire stood too high above the player on a slope; distance is now measured over the ground, not
    seen again, but the cause wasn't proven. **Not checked:** by hand, multiplayer, residents by a fire.
-   **Consequence:** chopping wood and building now draw wolves within about 24 m; a campfire keeps them off.

### 2026-12-28 (AI A5 and A7, attacks of the other beasts)

-   **Factions** (`CreatureFaction`; Faction and Hunts in `CreatureDefinition`): wolves and snow leopards hunt deer; volkolak and bog lurker go for
    deer and beasts; whoever is bitten fights back, deer run (also before the first bite, when they see a hunter). People come
    first. A hunt ends after 25 s; after a kill 90-200 s of peace. Killed by a creature: no loot, no quest kill.
-   **Own attacks** (data, More Attacks): boar Charge (4-9 m along the ground, 24, a leap without height), bog lurker Death Grip (below 60%
    health, slow, 14 + 40 poison), snow leopard Pounce (3.5-7.5 m, 22) and Claw Swipe (quick, 9). The volkolak waits for
    `CREATURES_LORE_PLAN_v0.1.md`.
-   **Buildings** (Building Damage: wolf and leopard 0.5, lurker 0.8, boar and volkolak 1, Leshy 0 - he has his own): a beast that knows
    where its target is but has no way there for 3 s breaks the piece in between (state `Smash`), up to 2 m high; no piece - it gives up after
    40 s. Hidden and silent behind walls the player is simply lost.
-   **Bites no longer go through walls** (`Creature.WallBetween`): any building piece between a beast and its target stops the attack.
-   **NavMesh:** rebuilt 8 s after something was built (was 20 s or not at all), 4 s after an enemy broke a piece; 4 ms on the main thread.
-   **Checked** by scripted tests (removed): empty scene, 12 checks (one was mistaken: a man on a rock is lost from sight after 14 s, as
    he should be); WorldGenTest: two wolves broke a wall of a real hut in 27 s and bit the player inside.

### 2026-12-28 (Building B2 second part, B4, B5, the player breaks buildings)

-   **Collapse** (`StructureCollapse`, makes itself): when a piece goes, what its building held up a moment before and no longer does comes
    down in waves with its materials. Old floating houses stay, nothing is checked on loading, and **inside the village nothing
    falls**. Counts for the hammer's Demolish too.
-   **Rain** (`WeatherWear`, Rots In Rain): every 60 s of rain 5% of its health for wood with nothing built above it, never below half. Not:
    roofs, gables, palisade, gates, bog oak, stations. The carpenter now mends what is below 80%.
-   **Snap point by hand** (B, "Choose Attachment Point" in the settings): goes through the held piece's own points, the chosen one is marked and
    is put on the point aimed at; R turns by quarters; after the last one automatic again.
-   **The player's weapons break buildings** (developer: "они не ломаются вообще"): axes, tools, maces and hammers of war with full damage, other
    weapons 40% (Weak Building Damage), not fists and not the building hammer. Copper axe: a spruce wall in 6 blows. Village
    houses too; not the chief's seat, plots and the ladya.
-   **Checked** in WorldGenTest by scripted tests (removed), 7 checks + the axe, sword, hammer and fists. **Not checked:** a big house built by
    hand, a real rain from start to end, multiplayer.

### 2026-12-28 (Camera inside buildings: fixed)

-   **Reported by the developer:** the camera left the building and the player was out of sight. It goes round a point over the shoulder, 0.8 m to the
    side, which was outside when the player stood by a wall; it was also never nearer than 0.6 m, and a wall it touched from the start
    was ignored. Now that point is drawn in towards the head, the camera may come as close as it must, the near plane shrinks to
    0.08 m in tight places, thin meshes (gables, tent roofs) stop it from inside. Nearer than 0.65 m to the head the body is drawn as a shadow only.
-   **Measured** in the village hut, 600 views: behind a wall 28% before, 0 after; 13 with a corner of the picture through a wall (was 90).

### 2026-12-28 (Combat C7: resistances)

-   `CreatureDefinition` Resistances: Slash / Pierce / Blunt Taken multiply a blow by its kind, before the parry bonus and the stagger it
    builds up; silver against the unclean multiplies on top. Wolf 1 / 1.25 / 0.9, boar 0.8 / 1.3 / 0.8, bog lurker 1.3 / 0.7 / 1, snow leopard
    1.2 / 1 / 0.9, volkolak 1 / 0.8 / 1.3, Leshy 1.25 / 0.6 / 0.8 (axes, not arrows), deer 1 / 1.25 / 1.
-   **Shown:** a resisted blow lands with a dull thud and little blood, a fitting one with more (`HitFeedback`, `Creature.LastHitFactor`); the
    weapon's tooltip names its kind. No damage numbers.

### 2026-12-28 (Combat C6: dodge roll)

-   **Left Alt** ("Dodge Roll" in the settings, new action Dodge; no gamepad button yet). `PlayerDodge` + `DodgeSettings`: 12 stamina, on the ground, not in
    a swing (the key is remembered 0.35 s), not overloaded, not swimming. Goes where the player moves, else where the body faces.
-   **The developer's three Mixamo clips,** by pace: standing or crouched `RollStand` (2.8 m, 0.8 s), walking `RollRun` (3.8 m, 0.85 s), sprinting
    `RollSprint` (6 m, 0.8 s). Cut to the roll itself and played faster; `PlayerMotor.BeginRoll` does the travelling. Set up by NAV > Animation >
    Set Up Dodge Rolls (changed the player's animator controller and WorldGenTest).
-   **Untouchable** for the first 55%: blows with a direction and `CanBeDodged` pass by, poison with them
    (`IncomingHitResult.Dodged`). No attack, block or bow meanwhile. Heard like a jump.
-   **Checked** in WorldGenTest by a scripted test with real key presses (removed), 13 checks for C6 and C7, and pictures of all three. **Not
    checked:** the female body, rolling with each weapon in hand, slopes and walls, a real fight, multiplayer.

### 2026-12-28 (Camera zoom with the wheel)

-   The mouse wheel (and the gamepad's d-pad left / right) moves the camera between 1.8 and 7.5 m behind the shoulder, 0.6 m a notch
    (`ThirdPersonCameraController` Zoom Limits, Zoom Step). In build mode and while placing a house the wheel goes through the pieces as
    before; with a menu open or in a conversation it does nothing. The distance is kept in settings.json (Camera Distance), written when the
    camera is switched off (leaving the world).
-   **Checked** in WorldGenTest by a scripted test with real wheel events (removed), 6 checks.

### 2026-12-28 (Performance pass and the whole demo played by a test)

-   **Measured** in release builds, GTX 1660, 1080p, the same places every time (`-navVisualShots <dir> -navPerf`, Dev/VisualShots.Perf.cs;
    NAV > Dev > Build For Measuring). The developer's settings (Custom: MSAA 4, High shadows, view 1200 m), fps before -> after: clearing
    68 -> 87, forest 58 -> 66, running 63 -> 76 (slowest frame 87 -> 27 ms), a night village of 198 pieces with six fires 53 -> 70, ten
    wolves 77 -> 102, winter forest 67 -> 80. Preset High (the default): forest 61 -> 84, village 48 -> 75. After: Medium 106 / 92, Low
    126 / 103. Travelling at 30 m/s: frames over 33 ms 38 -> 2, script memory about 80-90 MB less, first frame after loading 4.8 -> 3.5 s.
-   **The frame is limited by the graphics card,** the main thread mostly waits. What was changed:
    -   `NAV/Terrain Lit` = URP's terrain shader drawn after everything that stands on the ground (hidden ground is not shaded); an add pass
        ends at once where its four layers are absent; past 200 m the ground is one baked texture (512, was 16 and 1000 m).
        Take the three shaders again from the package after a URP update.
    -   Near spruces, larches and cedars cast the shadow of their LOD2 (NAV > World > Build Tree Shadow Proxies); spruce LOD2 from ~35 m.
    -   Undergrowth past 14 m has half the leaves, wider (NAV > Visual > Thin Far Undergrowth), patches are drawn nearest first.
    -   Only the two fires nearest to the camera cast shadows. SSAO at half resolution. Medium shadows use 2 cascades (4 cost more than High).
    -   `GameSettingsData.DrawnDistance`: terrain, far trees and the camera end where the clearest weather's fog has hidden 98 %
        (1200 m set: 670 m). The fog itself is unchanged.
    -   Building pieces: Mesh LODs on import (NAV > Building > Make Piece Mesh Levels); `PieceDetail` hides fire and smoke past 140 m and
        the whole piece beyond the loaded woods (the developer's idea). No gain in the test village, meant for large bases.
    -   The background NavMesh build has a few threads instead of all: it was the 70-80 ms hitch every 60 m of running.
    -   `WaterBuoyancy`: one loop for all ~1300 pickups, those at rest checked every 16th physics step.
    -   Tried, no gain: shadows cut at 60 or 45 m instead of 90.
-   **What still costs most in the forest:** trees ~4 ms, shadows ~3.3, undergrowth ~2.7, MSAA 4 ~2.4.
-   **The whole demo** (`-navDemoLoop`, Dev/DemoLoopTest.cs) in a release build with demo mode on: branches, hammer, cabin, workbench,
    axe, tree, hunt, meat, a night in the bed, leather, the Leshy, pickaxe, copper, kiln, bloomery, forge, armour, the last panel,
    save: 0 failures, no errors in the log. Each kind of material is got in the game first, the rest of the amount is handed out;
    the player is teleported between places, no real input. Smoke test (new world, death, gravestone, load): 0 failures.
-   **Found, not changed:** copper grows only in the dense forest, 5.2-5.9 km from the start in all 30 seeds checked (24 of them also for the
    way there: about 7-8 km by land, in 5 a swim of 60-240 m). For a demo that is over 20 minutes of running one way. The developer's decision.
-   **Known:** a release build made right after a development one in the same go had a corrupted globalgamemanagers.assets and
    crashed at start; PerfBuild cleans the build cache. The crash on exit after winter did not appear in any of these runs.
-   **Not checked:** other graphics cards, the picture by the developer's eye, a large real base, rain and swamp, multiplayer.

### 2026-12-28 (Copper near the start)

-   The developer's decision after the demo run: copper veins grow on the hills of the ordinary forest too (15 m above the water and higher, a
    vein about every 2 ha; NAV > World > Put Copper On Forest Hills). The dense forest keeps some ten times more.
-   **Saved worlds stay as they are:** the veins are a late entry of a second round (`BiomeResourceSpawn._lateRound`), placed after all other nodes.
    45,500 older nodes in six worlds and 42,900 in three with the final numbers: none moved, none changed its id. Old worlds get the veins too.
-   The hint of the copper step names the forest hills (en, ru).
-   **Checked** in the generator, final numbers, three worlds, two of them the poorest in woods: nearest vein 52-319 m, the fourth (enough for the armour) 446-715 m.
    The whole demo by `-navDemoLoop` in a build: 0 failures, copper 44 m from the cabin.
-   **Not checked:** by hand - how easy the veins are to find and whether the demo's end now comes too soon.

### 2026-12-28 (World streaming: load and teleport, far trees, needle dots)

-   Plan, numbers and what is left: `WORLD_STREAMING_PLAN_v0.1.md`.
-   `PrimeAround` builds the ground, the far trees and only the chunks within 160 m at once; the others follow at 8 ms a frame
    (`IsSettled` tells when), then the NavMesh is rebuilt. Editor: entering a world 7.8 -> 1.6-1.8 s, teleport 3.2-4.8 -> 1.2-2.4 s.
-   A loaded save is built once, around the player (`Generate(prime: false)` + `PrimeAround`), not around the spawn point first.
-   Far trees: a felled tree no longer comes back as an impostor; they leave only when the chunk is filled and return in the frame it goes.
-   Distance settings act without moving, 0.3 s after the slider rests.
-   `LocalNavMesh`: an immediate build during a background one crashed Unity (older bug, any far respawn could hit it) - fixed.
-   `TreeWind.hlsl`: whole needles are never cut by the camera dissolve (bright dots in the crowns; the developer confirmed they are gone).
-   **Not checked:** a build, a base with residents after loading, death and the bed, two players.

### 2026-12-28 (Far trees: birches with holes and glowing)

-   Developer's screenshot: far birches full of holes and glowing. Both were the impostor, the model itself is whole.
-   **Holes:** the season shader cut squares out of the picture already at 85 % foliage (summer). Now clumps, and none before a quarter of the leaves is gone.
-   **Glow:** the pictures were baked before the birches turned olive, with the scene's sun on some of the sides. The baker switches the scene's
    lights, fog colour and sky reflections off. All 14 re-baked: NAV > World > Re-bake Existing Tree Impostors.
-   `NAVImpostor.shader`: the sun keeps its warm colour (it was cut to white), birches are darker against the sun (`_SunSide`).
-   New tool `Editor/ImpostorCompare`: NAV > Dev > Compare / Calibrate Impostors (Play Mode), mesh against impostor at 100 m, 8, 13, 18 h, four sides.
    Birches before: up to 1.23 of the mesh's brightness; after: 0.84-1.06, all trees 0.88-0.97 on average.
-   **Not checked:** autumn and winter, a build. Oak and NSK impostors look fuller than their thin LOD2 crowns (as before).

### 2026-12-28 (Animal ragdolls, fewer deer and wolves)

-   Not committed, waits for the developer in play.
-   **Cause of the folded, standing carcass:** the beasts' skin is partly weighted to a root bone above the pelvis. It stayed where the beast died
    and the skin was stretched for metres to the falling body. `Ragdoll.CarryStrayBones` lets such bones follow the pelvis (all six beasts have one).
-   Also: no part lighter than a quarter of the one it hangs from (deer spine link 0.5 kg between 19 and 8), overlapping parts don't push each other,
    joints held by 40 solver iterations instead of projection (it made carcasses twitch), damping after 3 s.
-   New bench `Editor/RagdollTest`: NAV > Dev > Test Ragdolls (Play Mode), ten deaths of each beast, flat and slope, standing and running.
    Before: deer 3 of 10 folded and most stretched, leopard 5 of 10 restless. After, 120 deaths: none folded, stretched or torn, 1 on its belly, 2 still sliding.
    Hero: bones and Animator back after respawn. Residents and the Leshy have no such bone; their falls were not tested with the new settings.
-   **Fewer deer and wolves:** a beast left behind is replaced after 45 s, not at once (`CreaturePopulation._refillSeconds`); the same beasts of a
    neighbouring biome count too. Day / night: plains deer 3/1 (6/2), wolves 1/2 (2/4); forest deer 2/1 (3/1), wolves 2/4 (4/7);
    birch grove deer 2/1 (3/1); dense forest wolves 3/6 (5/9).
-   Same 1.7 km walk by day: a deer or wolf in sight 79 % -> 25 % of the time.
-   **Not checked:** whether meat and hides come fast enough in the demo (`-navDemoLoop`), night, a build.

### 2026-12-28 (Sounds: the Leshy, varied blows, menu buttons)

-   Accepted by the developer; the synthesised Leshy files are deleted (NAV > Audio > Build Leshy Sounds would make them again). Sources and licences (13 CC0 recordings from freesound.org): `SOUNDS_v0.1.md`.
-   All 19 synthesised Leshy sounds and the silent `piece_placed` folder replaced by recordings; `hit_dull` (wrong tool) is a wooden thump now, not metal.
-   `SoundVariants`: five more clips out of each blow recording, made when the scene loads; never the same twice in a row.
-   `UiSounds.Attach(root)`: button sounds of the main menu, pause, settings and death screens; volume follows Effects.
-   **Checked** in Play Mode: 6-18 variants per kind, equal loudness, the pause button sounds. **Not checked:** by ear, the main menu, the Leshy fight, a build.

### 2026-12-28 (Build checks; ruins and shrines nearer the start)

-   **Build of 3d329c4c** (GTX 1660, 1080p, the developer's settings, view 850): clearing 85, forest 65, running 76 fps, slowest frame of the run
    26 ms - as before the streaming work (87 / 66 / 76). A coarse far ground is not needed. Teleport home 0.48 s, respawn fine.
-   **Open:** the first frame after loading is still 3.1 s in the build (3.5 before). What takes it is not known.
-   Demo loop: hunt, meat, hides, copper armour and the last panel pass with half the beasts. One step failed: a peaceful Leshy had come by chance
    before the angry one the test waits for; he fell when struck. Not repeated yet.
-   **The tests played with the developer's own character** and changed it. `Dev/TestCharacter`: they make their own ("AutoTest") and delete it.
    Written after these runs, not tried yet. The smoke test's 3 failures came from that character's full bag.
-   **Ruins and shrines nearer the start**: RuinsNear 7, ShrineNear 3, RuinsMid 16, ShrineMid 6
    (NAV > World > Put Ruins And Shrines Near The Start; Check Places Near The Start). New in `PoiDefinition`: Flat Radius, Late.
-   Late places come last, so older ones stay: 1203 in 10 worlds compared, 0 moved. Trees they clear keep their id and their room: 18,152 nodes
    round 32 places, 0 changed. No new WorldGenerationVersion.
-   30 worlds: within 1.3 km of the centre 8.6 ruins (2.0 before, at least 4) and 3.9 shrines (1.3 before, at least 2). Nearest ruin 303 m (median, 573 before).
-   **Not checked:** an old save with a house and residents, a house standing where a new place would come, two players.
-   **Stones seated on the ground** (developer: "the ruins float"): `PoiGrounding` on the ruins, shrine and boss arena prefabs. Lying stones follow the
    slope, standing ones stay upright, each goes down until its whole foot is hidden. One world, 948 stones: 506 had an open foot before, 6 after (3 cm at most).
    Old ruins on cliffs sink deep instead of hanging.
-   **Far trees by season**: impostors of deciduous trees kept olive scraps of crown in winter and did not turn yellow, because leaves
    were told by their green. Now `ImpostorBaker` bakes a second, leafless row for them and `NAVImpostor` goes over to it as the foliage thins.
    Seen in summer, mid and late autumn, winter; summer brightness against the near trees 0.89-0.98 on average. Their atlases are twice as large.
    Frame rate not measured again. Picture: `Screenshots/far_trees_seasons_2026-12-28.png`.
-   **Cooking** (2026-12-28, COOKING_PLAN_v0.1.md): wild strawberries and boletus in patches of 3-4, mostly in the forests (late round 2, no id moved in 10 worlds; `BiomeResourceSpawn` Group Size/Radius), gone in autumn and winter (`SeasonalPlant`), the **Cooking
    Rack** (таганок, `CookingStation` + `CookingRackView`: 3 places over a campfire, food from the bag with E, forgotten food burns; the campfire's
    own spit is gone, an old save drops what hung there), five meats with a bonus each (`FoodDefinition.Modifiers`, `MeatSetup`), the **Cauldron** (a
    station that needs an open fire under it, `WorkbenchDefinition.RequiresFire`) with four dishes - full game only. Food numbers in the tooltip and crafting window.
    Order of the menus: NAV > Cooking > Set Up Cooking, Set Up Cooking Rack, Set Up Meats, then Build Demo Config, Collect Strings.
-   Recipes made in a Russian editor had a Russian name stored and showed it in English: five fixed, the setup tools store the English one.
-   **Not checked:** the demo in a build (`DemoLoopTest` has the new steps, not run), fps with the new plants, berries and mushrooms through a save and load, the windows by eye,
    a stand-in sound for the boiling pot (a quiet stream).
-   **Autumn kills the small plants** (developer): one rule, `SeasonSystem.PlantsGrow` (spring and summer). Herbs, berries, mushrooms, flowers,
    toadstools, ferns and heather are gone until spring, picked ones don't grow back before it, the herbalist rests. NAV > World > Set Up Dying Plants.
    The scenery boletus is out (it looked like the one to pick). Seen in Play Mode: 0 of 1473 plants to pick in autumn, all back in spring.
-   Version 1.2.9.1 for the demo; NAV > Demo > Build The Demo builds it into `Builds/NAV_v<version>_Demo`.
-   **Demo build 1.2.9.1 (2026-12-28):** `Builds/NAV_v1.2.9.1_Demo/NAV.exe` + zip (without the Burst debug folder), from commit 40100682: Succeeded, 0 errors.
    Automatic playthrough of this build (-navDemoLoop): 0 fails, 0 exceptions, from the first branch to the copper armour. Not played by hand, fps not measured.

### 2026-12-29 (The upyr on a stand-in body: CREATURES_LORE_PLAN L5)

-   **Night enemy** (`UpyrCreature`, prefab `Upyr`; NAV > Creatures > Set Up Upyr): 45 health, a slow swing (blunt 10, wind-up 0.95 s) and now and
    then a Blood Bite (pierce 14) that heals it by what it took - nothing if blocked. Walks 0.9, hunts at 2.1 m/s: whoever runs gets away. Hears 1.5 times
    as far, isn't afraid of fire, silver hurts it more; slash 1.1, pierce 0.7, blunt 1.25. Drops a bone.
-   **Climbs out of the ground** in 2.4 s, 18-45 m from the player (`BiomeCreatureSpawn` Spawn Distance), can be hit meanwhile. **At dawn** it goes back under; one in a
    fight falls to dust - no body, no loot, no kill (`Creature.LeaveForDay`, `CreatureDefinition` Night Only, Rise Seconds).
-   **How many:** night count plains 1, birch grove 1, forest 2, dense forest 3. A world's first night has none, the second at most one, then one more each
    night (`CreaturePopulation` Quiet Nights). Never within 45 m of a bed under a roof, so sleeping stays possible, nor inside the village.
-   **Not in the demo** until the developer decides: `DemoConfig` Locked Creatures (new). Take it off that list to let it in.
-   **Stand-ins until L6:** the villager carpenter's body in dead grey with glowing eyes, the Leshy's Mixamo mutant clips, the bog lurker's voice played lower.
-   `CreatureAnimator` can now play real attack clips (Attack Clips: the clip's blow comes when the attack lands) - the volkolak will need it too.
-   Console: `spawn upyr`, `time 22 4`.
-   **Checked** in Play Mode by a script (removed): none in the first night, on the fourth one came by itself 40 m away; 10 attacks in 24 s, two bites healed it 14 and 6;
    dawn: the fighting one crumbled, the calm one sank; eight deaths, eight ragdolls. **Not checked:** by hand, sleeping with them about, balance, a build.

### 2026-12-29 (Interface size on large and wide monitors)

-   **Cause of the tester's tiny icons (32:9):** both PanelSettings were in Constant Physical Size, not Scale With Screen Size as the roadmap said - the same pixels on any
    screen, so 1440p showed everything at 3/4 and 4K at half of its 1080p size.
-   Now Scale With Screen Size, Expand, reference 1600 x 1080 (`UiScale`): at 1080p nothing changes, 1440p is 1.33 times that, on 21:9 and 32:9 the height decides;
    narrower than 1600:1080 (5:4, 4:3) the width does. **Interface Size** 80-150 % in Settings > Graphics.
-   **Checked** by screenshots in Play Mode: inventory, crafting, build menu, map, settings at 1920x1080, 5120x1440, 3440x1440, 1280x1024, settings at 150 %.
    **Not checked:** the main menu, dialogues and the village panel at these sizes, a real ultrawide monitor, a build.

### 2026-12-29 (Fps with the new plants)

-   **Release build of 4acace05** (GTX 1660, 1080p, the developer's settings, view 850): clearing 84, forest 66, running 78, night village 70, ten wolves 103, winter forest 81 fps -
    the same as before berries, mushrooms, ruins and the upyr (85 / 65 / 76, and 70 / 102 / 80 of the performance pass). Slowest frame while running 26 ms.
-   PerfBuild asks to save a changed scene and waits for the answer: save the scene before it is called from a script.

### 2026-12-29 (Wood porch)

-   **Wood Porch** (4 wood, workbench nearby, NAV > Building > Set Up Porch): steps for a floor that stands above the ground. Twelve 25 cm steps, 2 m wide, down to 3 m; what isn't
    needed goes into the ground. Allowed in the demo (only wood).
-   `BuildingPieceDefinition` Leads Out: snaps by its top to an **outer** floor edge on the player's side and turns away from the house by itself; the aim may be at the edge, at the ground
    before the door or under the floor.
-   **Checked** on a slope by a script (removed): floor 1.1 m above the ground at the door - without it the player can't get in, with it they walk in; four ways of aiming, four right.
    **Not checked:** by hand, residents and beasts on it, very steep ground (floor 1.8 m up, slope 1 in 3).

### 2026-12-29 (The spear's second thrust)

-   `AttackPolearm02` for both bodies, made out of the first thrust (NAV > Animation > Set Up Second Spear Thrust): no wind-up from the guard, the body leans in. Combo: thrust, quick
    thrust, slam. The mirrored clip is no longer used.
-   **Checked** by a script (removed), one spear, male body: the second lands 0.13 s after it starts (the first 0.22), on flat ground both hit every time at 1.1-2.7 m (uphill the
    second missed at 2.7 m). The slam never hit at 1.1 and 1.5 m, always at 1.9-2.7 m. **Not checked:** by hand, the female body in play, other spears.

### 2026-12-29 (W1 and W2: creature levels, even loot)

-   **Levels** (`Creature.Level`, Levels in `CreatureDefinition`): wolf, boar, bog lurker, snow leopard, volkolak and upyr are raised once with 10 % chance and twice with 1 %. Health x level, damage
    +50 % a level, loot x level. Seen from afar: 12 % bigger a level and darker, the third with a reddish coat (`CreatureLevelLook`). Deer and the Leshy have none.
-   **Even loot** (`LootLuck`): a drop with a chance up to 50 % falls after a wait drawn beforehand, so there are no long empty streaks; the average is the same. 50 %: at most 3 kills, 10 %: at most 19.
    Only creatures; trees and rocks roll as before. The count lasts for the session, it isn't saved.
-   **Checked** by a script (removed): 20,000 draws gave 90 / 9 / 1 %, wolf 35 / 70 / 105 health, bites 12 and 24, loot 1 / 2 / 3; 100,000 kills at 50 %: 0.500, longest wait 3.
    **Not checked:** by hand - whether a raised wolf in the first days is too much for a beginner.

### 2026-12-29 (Trailer v3)

-   v2's structure and look, every shot filmed again after the visual rework, 1080p60, 109.6 s, no narrator. New: the seasons, "ПЕРЕЖИВИ НОЧЬ" with the upyrs, a raised
    wolf, the spear. `F:/Dev/RebonkVideo/out/trailer/NAV_Trailer_v3.mp4`, edit `src/trailer3/index.tsx`, score `tools/make_trailer3_music.py`; render from a bundle
    (`remotion bundle ... --public-dir=public-trailer3 --out-dir=build-t3`). Footage `n_*`, `m_*`; new capture key `rank`. Not in the README (developer).
-   **Music:** "Leshy" by Alexandr Zhelanov, **CC BY 4.0** (https://opengameart.org/content/leshy), cut to the edit, own drums and hits added. The credit on the end card
    and in the video's description must stay. The dark bed under the first 11 s is from the Asset Store pack the game uses: check its licence before publishing.
-   **Waits for the developer's eye and ear.**

### 2026-12-29 (Trailer v3, second cut; three fixes from the developer)

-   **Residents hopped onto tables (game bug).** NpcAnimator took the highest collider under a resident for ground, so passing a table lifted the model onto its top.
    Now nothing higher than a step (0.35 m) over where they walk is ground; the same in CreatureAnimator (0.45 m). Also LocalNavMesh: furniture (building pieces
    without snap points, except the stake trap) is Not Walkable - chests were walked across. Script check, 3 residents, 40 walks among 6 pieces: feet at most 0.09 m
    over the ground (0.68 m before the NavMesh part). A piece just placed counts only after the next NavMesh rebuild (seconds).
-   **Leshy slam dust burst at the player head (game bug).** LeshyDust.Ground took the player for ground; bodies are skipped now.
-   **Trailer:** edit `F:/Dev/RebonkVideo/src/trailer4/index.tsx`, score `tools/make_trailer4_music.py`, footage `p_*` (Leshy and the herbalist filmed again). Music is
    v2 track again ("Action 5", Free 25 Fantasy RPG Tracks Vol. 1), playing from the first second with a build-up. "Leshy" by Zhelanov is no longer used, so its
    credit is not needed. **Check the licence of the Asset Store pack before publishing.** Waits for the developer.

### 2026-12-29 (Leshy: footsteps in step; trailer music chosen)

-   **Footsteps came after the step (developer):** (1) the new recordings hit 0.7-0.85 s into the file - `Leshy_Footstep_1-3` cut to start 20 ms before the hit (a
    replacement file must also start at its hit); (2) LegGrounding counted the right foot as down in mid-swing (it drags low), 0.74 s early - now it must also have
    stopped; (3) the small form is another model, its feet were not watched at all - they are now; (4) off the screen his legs stood still and he was silent -
    both models animate always. One-shot clips are preloaded. Script check: steady walk, sound within ~20 ms of the event, event within ~15 ms of the touchdown for the
    big one, 14 of 14 steps for the small one. Not checked by ear.
-   **Tree crowns:** CanopyCameraFade switched off at 12 m in one frame (never reached by the game camera, 7.5 m at most; seen in a trailer shot) - it eases out over
    8-14 m now. New capture keys `crowns`, `clear`.
-   **Trailer:** the developer rejected synthesised drums, horns and risers and chose variant C: "Dark Ambient 1" (alkakrab pack), then "Land of fearless" (CC BY 4.0) and
    "It's Our Battle" (CC BY 3.0) by Alexandr Zhelanov, https://soundcloud.com/alexandr-zhelanov - **his credit must be in the video description.** Edit
    `F:/Dev/RebonkVideo/src/trailer5/index.tsx`, music `tools/make_trailer_music_variants.py`, Leshy filmed again (`q_*`).
-   **Seen, not fixed:** in `n_boar` the boar shifts about a body length in one frame after a blow (2.2 s into the clip).

### 2026-12-29 (Player footsteps)

-   **Walking was silent (developer: "half of them gone").** FootstepAudio judged a step by the foot height against a remembered low/high that faded faster than a step of a
    walk lasts: 0 of 45 steps sounded walking, crouching and uphill, downhill out of time, only sprinting worked. A step is now a foot that swung and stopped over the ground:
    79 of 79 in six gaits (script check, sound within ~30 ms before the foot stops, crouching ~85 ms).
-   **Sound:** 13-14 variants on grass and forest floor (was 6-7), none of the last clips again, a bare foot thud (Naked_Feet_Deep) as a second layer, soft soles on rock,
    highs softened (low-pass), clips evened out in loudness (they were peak-normalised at import), preloaded. Volumes: walk 0.36, sprint 0.5, landing 0.6 of evened clips.
    `NAV > Audio > Tune Footsteps` rebuilds the lists and gains. Wood 5, sand 8, water 7 variants - all the pack has.
-   Waits for the developer ear. Snow has no sound of its own.

### 2026-12-29 (Trailer: approved for now)

-   The developer approved `F:/Dev/RebonkVideo/out/trailer/NAV_Trailer_v3_final.mp4` as the current trailer, to be reworked as the game improves. Kept for that: edit
    `src/trailer5/index.tsx` (renders picture and game sounds only), its clips in `public-trailer3/trailer/`, music and mixes in `public-trailer3/trailer/music_c/`.
    Older cuts, bundles and unused takes are deleted. Player footsteps approved by the developer.

### 2026-12-29 (The boar no longer jumps forward in one frame)

-   CreatureAnimator: a charge along the ground (CreatureAttack leap without height - the boar) kept the body drawn back 0.35 m to the very blow, then set it 0.4 m ahead: 0.75 m in one
    frame. It springs over the last 40 % of the charge now. An attack broken off in the air or in the spring (a stagger) eases back too (the wolf: 0.31 m -> 0.13 m).
    Script check: 5 full charges, at most 0.11 m a frame, the ordinary lunge. Damage, reach and timing are unchanged. The trailer is left as it is.

### 2026-12-29 (Decision: the upyr goes into the demo)

-   **Decided by the developer.** To do: take the upyr off DemoConfig Locked Creatures, check the demo build and its balance for beginners. Not done yet.

### 2026-12-31 (Demo build 1.2.9.2, the upyr is in the demo)

-   The upyr is off `DemoConfig` Locked Creatures, and `UpyrSetup` no longer puts it back there. bundleVersion 1.2.9.1 -> 1.2.9.2, badges in both READMEs too.
-   **Demo build 1.2.9.2:** `Builds/NAV_v1.2.9.2_Demo/NAV.exe` + zip (834 MB, without the Burst debug folder), from d44dbedc plus these changes: Succeeded, 0 errors.
    Automatic playthrough of this build (-navDemoLoop): 0 fails, 0 exceptions, from the first branch to the copper armour.
    **Not checked:** the upyr in this build, its balance for beginners, fps, play by hand.
