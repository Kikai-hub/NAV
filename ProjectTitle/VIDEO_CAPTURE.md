# NAV --- Video capture

Editor-only tools for devlog footage. They never ship: `Scripts/Dev/VideoCapture.cs` is wrapped
in `#if UNITY_EDITOR`, `Scripts/Editor/NavVideoRecorder.cs` lives in an Editor folder, and no game
code references either. Requires `com.unity.recorder` (added 2026-10-31).

## Running a queue

Open `Assets/Scenes/WorldGenTest.unity`, stop Play Mode, then from Unity MCP `execute_code` (or any
editor script):

```csharp
NAV.Editor.NavVideoRecorder.Start("id=wolf;biome=Plains;minR=60;hour=10;spawn=ForestWolf:1:10;cam=orbit;recLen=8||id=sea;...");
```

Clips are separated by `||`. Each clip enters Play Mode, starts a new throwaway world, waits for
the terrain, records, leaves Play Mode and deletes that world's save. The developer's saves are not
touched. Files land in `F:/Dev/RebonkVideo/public/footage/nav/<id>.mp4`.

- `NavVideoRecorder.LogText` - what happened; `NavVideoRecorder.Abort()` - stop after the current clip.
- Recording is frame-locked at 60 fps: a slow PC takes longer, the clip stays smooth.
- Script changes wait until Play ends while a queue runs (the setting is restored after).
- Do not use the editor while a queue runs: a clip takes over Play Mode.

## Clip keys

| Key | Default | Meaning |
|---|---|---|
| `id` | `clip` | File name |
| `seed` | `1337` | World seed |
| `at` | | Exact spot `x,z` |
| `biome` | | Nearest land of this biome: Plains, BirchGrove, Forest, DenseForest, SeaIslands, Swamp, Mountains, SnowPeaks, Permafrost, Desert. `Water` = open water |
| `maxH` | | With `biome`: lowest ground only, e.g. `maxH=2` for a beach |
| `arsenal` | `0` | `1` = every weapon of the pack laid out ahead; `arsenalScale` sets their size |
| `minR` | `0` | Search at least this far from the spawn. Use 60+ with creatures: there is a safe zone around the spawn |
| `face` | `0` | Player's heading, degrees |
| `hour` | | Holds the clock at this hour (0-24) |
| `weather` | | `Clear`, `Rain`, `HeavyRain`, `Thunderstorm` |
| `hold` | | Item asset in hand, e.g. `StoneSwordItem`, `StoneAxe`, `WoodHammer` |
| `spawn` | | `Prefab:count:metres in front`: ForestWolf, Deer, BogLurker, SnowLeopard, Volkolak; with a folder from Prefabs, e.g. `Bosses/Leshy` |
| `cam` | `orbit` | `orbit` or `follow` (the game's own camera) |
| `dist`, `dist2` | `6` | Camera distance, start and end |
| `h`, `h2` | `2` | Camera height, start and end |
| `yaw` | `0` | Camera direction |
| `orbit` | `0` | Degrees per second around the player |
| `look` | `1.2` | Height of the look-at point |
| `pitch` | `12` | `follow` only |
| `fov` | | Field of view |
| `fog` | `1` | `0` = no view-distance fog, needed for high shots |
| `far` | | Camera far plane in metres, for high shots with `fog=0` |
| `track` | `1` | `0` = the camera stays on the starting place, the player leaves it |
| `walk` | | Walks in this world heading, degrees |
| `sprint` | `0` | `1` = sprint |
| `swing` | | Seconds between attacks |
| `fight` | | Metres. With `spawn` and `swing`: the hero stays turned to the first creature, steps up to this distance and swings only from there. 1.6 suits the sword and the ForestWolf. Each hit goes into `NavVideoRecorder.LogText` with its time |
| `lift` | | Metres. With `walk` and a `sphere` prop: stops this far from the ball, squats, lifts it overhead. A staged reconstruction: the game has no pick-up animation. 0.55 with `ballSize=0.6` and height `-0.7` |
| `ballSize` | `1` | Diameter of the `sphere` prop, with `lift` |
| `hourSpeed` | `0` | Game hours per second during the clip, with `hour` |
| `near` | | `Name:gap` stands the player by the nearest resource node, facing it |
| `props` | | Set dressing: `Build/Forge:right:ahead:yaw:height`, separated by `\|`. Prefab under Assets/NAV/Prefabs, or `capsule`, `sphere` |
| `level` | `0` | `1` = all props on one height, the highest ground under them. Needed for a building: its pieces stay aligned |
| `calm` | `0` | `1` = spawned creatures stand still |
| `crouch` | `0` | `1` = the player holds crouch (half speed, half the creatures' notice distance) |
| `stamina` | | Player's stamina at the clip's start, e.g. to reach drowning sooner with `mortal=1` |
| `depth` | | With `biome=Water`: water about this deep (metres, ±0.5) instead of any 3 m+ |
| `rank` | `1` | `2`, `3` = spawned creatures are raised (`Creature.SetLevel`) |
| `crowns` | `1` | needles near the camera are not dissolved - for a shot that does not look at the player from up close |
| `clear` | | Needles nearer to the camera than this (m) are dissolved, the same all through the clip |
| `peaceful` | `0` | `1` = spawned creatures start peaceful (`Creature.MakePeaceful`) until hit |
| `tpose` | `0` | `1` = spawned creatures lose their animator controller (bind pose). Reconstruction of the Leshy's T-pose |
| `noGrounding` | `0` | `1` = no foot IK on spawned creatures (the Leshy hovers ~0.2 m). Reconstruction |
| `leshy` | | `angry` / `peaceful`: summons the real Leshy encounter at the clip start (omen, silence, he comes 26-40 m away) |
| `oldDeath` | `0` | `1` = spawned creatures die the pre-ragdoll way (model rolls 90° onto its side). Reconstruction only: label it so in the video |
| `hp` | | Player's health at the clip's start, with `mortal=1` |
| `hide` | `0` | `1` = the player is invisible |
| `pink` | `0` | `1` = reconstruction of the pink rain |
| `hud` | `0` | `1` = keep the interface |
| `mortal` | `0` | `1` = the player can die |
| `recLen` | `8` | Seconds |
| `settle` | `6` | Real seconds to wait after the terrain is ready |
| `audio` | `1` | `0` = no game sound |
| `width`, `height` | `3840`, `2160` | Output size |
| `day` |  | World day (game day 1 = mid-spring; summer ~6, autumn ~15, mid-autumn ~19, winter ~24) |
| `daySpeed` | `0` | Game days per second (year time-lapse); the hour runs with it unless `hour` holds it |
| `snow, snow2` |  | Snow cover 0-1 at the start / end of the clip |
| `snowSeason` | `0` | `1` = the snow the season allows (with `daySpeed`) |
| `female` | `0` | `1` = the female body; `wide=1` reconstructs her first fit (the Bogatyr's shoulders) |
| `grassDepth` | `1` | `0` = reconstruction: GPU grass without depth passes ("ghostly" along the ground) |
| `grassBlock` | `1` | `0` = reconstruction: grass grows through building pieces |
| `noTrunk` | `0` | `1` = reconstruction: birches lose their trunks on LOD1+ |
| `provoke` |  | Seconds: the first spawned creature is hit then (boar, small Leshy) |
| `small` | `0` | `1` = the spawned Leshy takes his small peaceful form |
| `dieAt, respawnDist` |  | Seconds / metres: the player dies, respawns 1.5 s later that far ahead (needs `mortal=1`) |
| `chase` | `0` | `1` = reconstruction of the old aggro: the creature keeps its target through death and distance |
| `centre` |  | `foe` = the orbit camera circles the first spawned creature |
| `walkFor` |  | Seconds of walking, then the player stops |
| `demo` | `0` | `1` = demo rules on for the clip (locked-lands message) |

Keep the action in the centre of the frame: Shorts are cropped from these clips.
