using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using NAV.Gameplay.Player;
using NAV.Presentation.Camera;
using NAV.UI;
using NAV.World.Generation;
using NAV.World.TimeOfDay;
using NAV.World.Weather;

namespace NAV.Dev
{
    /// <summary>
    /// Repeatable "before/after" shots for the visual rework (VISUAL_PLAN): a new world with a fixed
    /// seed, the camera in a fixed pose, clear weather, 08:00 and 13:00, frame times and a screenshot.
    /// Does nothing unless a build is started with <c>-navVisualShots &lt;dir&gt;</c> (add
    /// <c>-navVisualFind</c> to photograph candidate clearings instead), or <see cref="Begin"/> is
    /// called in Play Mode from the main menu. Lines in the log start with "VISUAL"; the same lines
    /// go to &lt;dir&gt;/report.txt.
    /// </summary>
    public partial class VisualShots : MonoBehaviour
    {
        private const string WorldName = "VisualShots";
        private const int Seed = 20261227;

        // The test clearing (chosen 2026-12-27): player x, z and the camera's yaw, pitch. The second
        // control point, inside the forest, is -navVisualPose "320;0;120;8".
        private static Vector4 _pose = new(-460f, -240f, 225f, 8f);

        private string _dir;
        private bool _find;
        private WorldGenerator _world;
        private PlayerMotor _player;
        private WorldClock _clock;
        private UnityEngine.Camera _camera;
        private ThirdPersonCameraController _follow;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-navVisualShots");
            if (index >= 0 && index + 1 < args.Length)
            {
                // -navVisualPlainForest: the woods without the structure, the "before" of 1.3.
                WorldGenerator.IgnoreForestStructure = args.Contains("-navVisualPlainForest");
                // -navVisualPose "x;z;yaw;pitch" tries another pose without a rebuild.
                int pose = Array.IndexOf(args, "-navVisualPose");
                if (pose >= 0 && pose + 1 < args.Length)
                {
                    float[] v = args[pose + 1].Split(';').Select(p => float.Parse(p, CultureInfo.InvariantCulture)).ToArray();
                    _pose = new Vector4(v[0], v[1], v[2], v[3]);
                }

                Begin(args[index + 1], args.Contains("-navVisualFind"));
            }
        }

        public static void Begin(string dir, bool find)
        {
            if (FindAnyObjectByType<VisualShots>() != null)
            {
                return;
            }

            var host = new GameObject(nameof(VisualShots));
            DontDestroyOnLoad(host);
            var shots = host.AddComponent<VisualShots>();
            shots._dir = dir;
            shots._find = find;
            shots.StartCoroutine(shots.Run());
        }

        private void Log(string message)
        {
            Debug.Log("VISUAL " + message);
            File.AppendAllText(Path.Combine(_dir, "report.txt"), message + "\n");
        }

        private IEnumerator Run()
        {
            Application.runInBackground = true;
            Directory.CreateDirectory(_dir);

            MainMenuUIController menu = null;
            for (float t = 0f; t < 30f && (menu = FindAnyObjectByType<MainMenuUIController>()) == null; t += Time.unscaledDeltaTime)
            {
                yield return null;
            }

            if (menu == null)
            {
                Log("FAIL no main menu");
                Quit();
                yield break;
            }

            yield return null;
            TestCharacter.Use(fresh: true, keep: false);
            menu.LaunchNewGame(WorldName, Seed);

            for (float deadline = Time.realtimeSinceStartup + 240f; Time.realtimeSinceStartup < deadline;)
            {
                if (SceneManager.GetActiveScene().name == "WorldGenTest")
                {
                    _world = _world != null ? _world : FindAnyObjectByType<WorldGenerator>();
                    _player = _player != null ? _player : FindAnyObjectByType<PlayerMotor>();
                    if (_world != null && _player != null && _world.HasCreatureWorld)
                    {
                        break;
                    }
                }

                yield return null;
            }

            yield return new WaitForSecondsRealtime(5f);
            _clock = FindAnyObjectByType<WorldClock>();
            _camera = UnityEngine.Camera.main;
            _follow = _camera != null ? _camera.GetComponent<ThirdPersonCameraController>() : null;
            if (_world == null || _player == null || _clock == null || _follow == null)
            {
                Log("FAIL world did not load");
                Quit();
                yield break;
            }

            if (!Application.isEditor)
            {
                Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
            }

            // The window takes the developer's own mouse and keys while they work: the hero walked off and fought
            // a boar in the 2026-12-27 shots.
            if (!Application.isEditor)
            {
                foreach (UnityEngine.InputSystem.InputDevice device in UnityEngine.InputSystem.InputSystem.devices.ToArray())
                {
                    UnityEngine.InputSystem.InputSystem.DisableDevice(device);
                }
            }

            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Log($"build={!Application.isEditor} gpu={SystemInfo.graphicsDeviceName} quality={QualitySettings.names[QualitySettings.GetQualityLevel()]} seed={Seed}");

            if (Environment.GetCommandLineArgs().Contains("-navPerf"))
            {
                yield return PerfTour();
            }
            else if (Environment.GetCommandLineArgs().Contains("-navVisualCosts") && !Application.isEditor)
            {
                yield return Costs();
            }
            else if (Environment.GetCommandLineArgs().Contains("-navVisualCheck"))
            {
                yield return Check();
            }
            else if (_find)
            {
                yield return Find();
            }
            else
            {
                yield return Shoot();
            }

            Quit();
        }

        /// <summary>What the frame is spent on: one thing off at a time at 08:00, then back on
        /// (-navVisualCosts, builds only - it changes the loaded pipeline asset in memory).</summary>
        private IEnumerator Costs()
        {
            yield return Place(new Vector3(_pose.x, 0f, _pose.y), _pose.z, _pose.w);
            var urp = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            var tests = new List<(string name, Action off, Action on)>();
            int msaa = urp.msaaSampleCount, resolution = urp.mainLightShadowmapResolution, cascades = urp.shadowCascadeCount;
            float shadows = urp.shadowDistance, lod = QualitySettings.lodBias;
            var ao = Resources.FindObjectsOfTypeAll<UnityEngine.Rendering.Universal.ScriptableRendererFeature>().First(r => r.name == "ScreenSpaceAmbientOcclusion");
            var trees = FindObjectsByType<LODGroup>(FindObjectsInactive.Exclude).Where(g => g.enabled && g.name.Contains("WoodNode")).ToList();
            void Map(int size, int count) { urp.mainLightShadowmapResolution = size; urp.shadowCascadeCount = count; }
            tests.Add(("baseline", () => { }, () => { }));
            var undergrowth = FindAnyObjectByType<NAV.World.Generation.Undergrowth.UndergrowthRenderer>();
            if (undergrowth != null)
            {
                Log($"undergrowth drawn: {undergrowth.DrawnCount}");
                tests.Add(("undergrowth off", () => undergrowth.enabled = false, () => undergrowth.enabled = true));
            }

            tests.Add(("2 cascades", () => Map(resolution, 2), () => Map(resolution, cascades)));
            tests.Add(("ao off", () => ao.SetActive(false), () => ao.SetActive(true)));
            tests.Add(("baseline again", () => { }, () => { }));

            Sky(8f);
            yield return new WaitForSecondsRealtime(10f);
            Log($"trees={trees.Count} lodBias={lod} msaa={msaa} shadows={shadows}");
            foreach (var test in tests)
            {
                Sky(8f);
                test.off();
                yield return new WaitForSecondsRealtime(3f);
                float start = Time.realtimeSinceStartup;
                int count = 0;
                double cpu = 0, render = 0, gpu = 0;
                using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count");
                using var triangles = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
                var timing = new FrameTiming[1];
                while (Time.realtimeSinceStartup - start < 5f)
                {
                    yield return null;
                    count++;
                    FrameTimingManager.CaptureFrameTimings();
                    if (FrameTimingManager.GetLatestTimings(1, timing) > 0)
                    {
                        cpu += timing[0].cpuMainThreadFrameTime;
                        render += timing[0].cpuRenderThreadFrameTime;
                        gpu += timing[0].gpuFrameTime;
                    }
                }

                Log(string.Format(CultureInfo.InvariantCulture, "{0,-28} {1:0.0} ms | main {2:0.0} render {3:0.0} gpu {4:0.0} | draws {5} tris {6:0.0}M",
                    test.name, (Time.realtimeSinceStartup - start) * 1000f / count, cpu / count, render / count, gpu / count, draws.LastValue, triangles.LastValue / 1e6));
                yield return Shot(test.name.Replace(' ', '_'));
                test.on();
            }
        }

        /// <summary>-navVisualCheck: a floor built among the plants, a 150 m run from the pose straight ahead
        /// (hitches while patches and tiles are built), then the same view in autumn and under snow.</summary>
        private IEnumerator Check()
        {
            Sky(11f);
            yield return Place(new Vector3(_pose.x, 0f, _pose.y), _pose.z, _pose.w);
            Quaternion ahead = Quaternion.Euler(0f, _pose.z, 0f);
            Vector3 feet = _player.transform.position;
            var undergrowth = FindAnyObjectByType<NAV.World.Generation.Undergrowth.UndergrowthRenderer>();
            if (Environment.GetCommandLineArgs().Contains("-navVisualNoUndergrowth"))
            {
                undergrowth.enabled = false;
                yield return Run(feet, ahead);
                yield break;
            }

            undergrowth.enabled = !Skips("undergrowth");
            CheckIds();
            if (!Skips("trees"))
            {
                yield return CheckTrees(feet);
            }

            foreach (string layer in Skips("props") ? new string[0] : new[] { "Fallen logs", "Stumps", "Mossy stones" })
            {
                if (undergrowth.TryFind(layer, feet, out Vector3 prop))
                {
                    yield return Look(prop, 3.5f);
                    yield return Shot("check_" + layer.Replace(' ', '_'));
                }
            }

            yield return Place(feet, _pose.z, _pose.w);
            var floor = Resources.FindObjectsOfTypeAll<NAV.Gameplay.Building.BuildingPieceDefinition>()
                .FirstOrDefault(d => d.Prefab != null && d.Prefab.name == "WoodFoundation");
            if (Skips("floor"))
            {
                Log("floor skipped");
            }
            else if (floor == null)
            {
                Log("FAIL no WoodFoundation definition loaded");
            }
            else
            {
                Vector3 at = feet + ahead * new Vector3(1.8f, 0f, 3f);
                at.y = _world.GroundHeight(at.x, at.z);
                GameObject piece = Instantiate(floor.Prefab, at, ahead);
                var building = piece.GetComponent<NAV.Gameplay.Building.BuildingPiece>();
                building.Configure(floor);
                yield return new WaitForSecondsRealtime(1f);
                yield return Shot("check_floor");
                Destroy(piece);
            }

            if (!Skips("run"))
            {
                yield return Run(feet, ahead);
            }

            yield return Place(new Vector3(_pose.x, 0f, _pose.y), _pose.z, _pose.w);
            var seasons = FindAnyObjectByType<NAV.World.Seasons.SeasonSystem>();
            if (seasons != null && !Skips("seasons"))
            {
                float days = seasons.DaysUntil(seasons.DayOfYearOf(NAV.World.Seasons.Season.Autumn, 0.5f));
                _clock.SetTime(_clock.Day + Mathf.RoundToInt(days), 11f);
                yield return new WaitForSecondsRealtime(5f);
                Log("season " + seasons.CurrentSeason);
                yield return Shot("check_autumn");
                if (Skips("winter"))
                {
                    yield break;
                }

                days = seasons.DaysUntil(seasons.DayOfYearOf(NAV.World.Seasons.Season.Winter, 0.5f));
                _clock.SetTime(_clock.Day + Mathf.RoundToInt(days), 11f);
                yield return new WaitForSecondsRealtime(2f);
                SnowCover.Instance.SetCover(1f);
                yield return new WaitForSecondsRealtime(5f);
                Log("season " + seasons.CurrentSeason + " snow " + SnowCover.Instance.Cover.ToString("0.00", CultureInfo.InvariantCulture));
                yield return Shot("check_snow");
            }
        }

        /// <summary>-navVisualSkip trees,props,floor,run,seasons leaves parts of the check out (also: undergrowth, winter).</summary>
        private static bool Skips(string part)
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-navVisualSkip");
            return index >= 0 && index + 1 < args.Length && args[index + 1].Split(',').Contains(part);
        }

        private IEnumerator Run(Vector3 feet, Quaternion ahead)
        {
            var frames = new List<float>(4096);
            for (float way = 0f; way < 150f;)
            {
                yield return null;
                frames.Add(Time.unscaledDeltaTime * 1000f);
                way += Mathf.Min(Time.unscaledDeltaTime, 0.1f) * 7f;
                Vector3 step = feet + ahead * new Vector3(0f, 0f, way);
                step.y = _world.GroundHeight(step.x, step.z) + 0.1f;
                _player.Teleport(step, ahead);
                Pose(step, _pose.z, _pose.w);
            }

            Log(string.Format(CultureInfo.InvariantCulture, "run frame avg={0:0.0} ms max={1:0.0} ms over50={2} over33={3}",
                frames.Average(), frames.Max(), frames.Count(f => f > 50f), frames.Count(f => f > 33.3f)));
        }

        /// <summary>Stands the player so far from a thing, looking at it from behind the player.</summary>
        private IEnumerator Look(Vector3 at, float distance)
        {
            _player.Teleport(at + new Vector3(-distance, 0.3f, 1.6f), Quaternion.Euler(0f, 90f, 0f));
            Pose(at + new Vector3(-distance, 0f, 0.6f), 90f, 14f);
            yield return new WaitForSecondsRealtime(2f);
        }

        /// <summary>Late entries (young spruces) come after all others in every chunk, ids running on from 0:
        /// the ids of what was there before are what they were.</summary>
        private void CheckIds()
        {
            const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
            var place = typeof(WorldGenerator).GetMethods(any).First(m => m.Name == "PlaceNodes" && m.GetParameters().Length == 2);
            var list = (IList)Activator.CreateInstance(place.GetParameters()[1].ParameterType);
            int nodes = 0, late = 0, wrong = 0;
            for (int z = -8; z <= 8; z++)
            {
                for (int x = -8; x <= 8; x++)
                {
                    place.Invoke(_world, new object[] { new Vector2Int(x, z), list });
                    bool inLate = false;
                    foreach (object node in list)
                    {
                        var spawn = (NAV.World.Biomes.BiomeResourceSpawn)node.GetType().GetField("Spawn", any).GetValue(node);
                        nodes++;
                        late += spawn.Late ? 1 : 0;
                        wrong += inLate && !spawn.Late ? 1 : 0;
                        inLate |= spawn.Late;
                    }
                }
            }

            Log($"ids: {nodes} nodes in 289 chunks, {late} late ones, {wrong} older nodes after a late one");

            // The same ids at the same places with and without the structure of the woods.
            var before = new Dictionary<int, Vector3>();
            int trees = 0, treesNow = 0, kept = 0, moved = 0;
            foreach (bool plain in new[] { true, false })
            {
                WorldGenerator.IgnoreForestStructure = plain;
                for (int z = -8; z <= 8; z++)
                {
                    for (int x = -8; x <= 8; x++)
                    {
                        place.Invoke(_world, new object[] { new Vector2Int(x, z), list });
                        foreach (object node in list)
                        {
                            var spawn = (NAV.World.Biomes.BiomeResourceSpawn)node.GetType().GetField("Spawn", any).GetValue(node);
                            int id = (int)node.GetType().GetField("Id", any).GetValue(node);
                            var at = (Vector3)node.GetType().GetField("Position", any).GetValue(node);
                            bool grown = spawn.Prefab.name.EndsWith("_WoodNode") && !spawn.Prefab.name.StartsWith("Young") && !spawn.Prefab.name.Contains("bush");
                            if (plain)
                            {
                                trees += grown ? 1 : 0;
                                if (!spawn.Late)
                                {
                                    before[id] = at;
                                }
                            }
                            else
                            {
                                treesNow += grown ? 1 : 0;
                                if (!spawn.Late)
                                {
                                    bool same = before.TryGetValue(id, out Vector3 was) && was == at;
                                    kept += same ? 1 : 0;
                                    moved += same ? 0 : 1;
                                }
                            }
                        }
                    }
                }
            }

            Log($"structure: grown trees {trees} -> {treesNow}; {kept} of {before.Count} older nodes kept with the same id and place, {moved} with another");
        }

        /// <summary>A grown spruce with the camera in its crown, a young one from near by, and felling it.</summary>
        private IEnumerator CheckTrees(Vector3 feet)
        {
            var nodes = FindObjectsByType<NAV.Gameplay.Items.ResourceNode>(FindObjectsSortMode.None)
                .OrderBy(n => (n.transform.position - feet).sqrMagnitude).ToArray();
            var grown = nodes.FirstOrDefault(n => n.name.StartsWith("UNS_Spruce_WoodNode"));
            var young = nodes.FirstOrDefault(n => n.name.StartsWith("YoungSpruce_WoodNode") && n.transform.localScale.x > 0.25f);
            if (grown == null || young == null)
            {
                Log($"FAIL grown={grown != null} young={young != null}");
                yield break;
            }

            yield return Look(grown.transform.position, 1.6f);
            yield return Shot("check_canopy");
            yield return Look(young.transform.position, 3.5f);
            yield return Shot("check_young");
            int Items() => FindObjectsByType<NAV.Gameplay.Items.ItemPickup>(FindObjectsSortMode.None).Length;
            int before = Items();
            int hits = young.RemainingHits;
            bool known = _world.TryGetNodeId(young.gameObject, out int id);
            young.ApplyGatherHits(1, _player.transform.position);
            bool stands = young != null && young.gameObject.activeSelf;
            young.ApplyGatherHits(1, _player.transform.position);
            yield return null;
            Log($"young spruce: id known={known}, blows={hits}, stands after one={stands}, gone after two={young == null}, items dropped={Items() - before}, saved as felled={_world.GetDepletedResourceIds().Contains(id)}");
        }

        private IEnumerator Shoot()
        {
            Vector3 point = float.IsNaN(_pose.x) ? _player.transform.position : new Vector3(_pose.x, 0f, _pose.y);
            yield return Place(point, _pose.z, _pose.w);
            // -navVisualHours 8,13,19,23 takes other hours of the day.
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-navVisualHours");
            float[] hours = index >= 0 && index + 1 < args.Length
                ? args[index + 1].Split(',').Select(h => float.Parse(h, CultureInfo.InvariantCulture)).ToArray()
                : new[] { 8f, 13f };
            foreach (float hour in hours)
            {
                Sky(hour);
                yield return new WaitForSecondsRealtime(15f);
                Sky(hour);
                yield return new WaitForSecondsRealtime(2f);
                yield return Measure(hour);
                yield return Shot($"clearing_{hour:00}00");
            }
        }

        private IEnumerator Place(Vector3 point, float yaw, float pitch)
        {
            point.y = _world.GroundHeight(point.x, point.z) + 0.3f;
            _follow.enabled = false;
            _player.Teleport(point, Quaternion.Euler(0f, yaw, 0f));
            Pose(point, yaw, pitch);
            yield return new WaitForSecondsRealtime(8f);
            // Since 2026-12-28 the chunks beyond 160 m follow after a teleport.
            for (float end = Time.realtimeSinceStartup + 30f; !_world.IsSettled && Time.realtimeSinceStartup < end;)
            {
                yield return null;
            }

            Pose(_player.transform.position, yaw, pitch);
        }

        /// <summary>The camera as the third-person one stands behind the player, but fixed - nothing
        /// added around it can move it between "before" and "after".</summary>
        private void Pose(Vector3 feet, float yaw, float pitch)
        {
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            _camera.transform.SetPositionAndRotation(feet + Vector3.up * 1.9f - rotation * Vector3.forward * 4.5f, rotation);
        }

        private void Sky(float hour)
        {
            _clock.SetTime(_clock.Day, hour);
            var weather = FindAnyObjectByType<WeatherSystem>();
            if (weather != null)
            {
                weather.SetWeather(weather.Weathers.FirstOrDefault(w => w.name.StartsWith("Clear")), false);
            }
        }

        private IEnumerator Measure(float hour)
        {
            var frames = new List<float>(4096);
            for (float end = Time.realtimeSinceStartup + 20f; Time.realtimeSinceStartup < end;)
            {
                yield return null;
                frames.Add(Time.unscaledDeltaTime * 1000f);
            }

            float average = frames.Average();
            frames.Sort();
            Log(string.Format(CultureInfo.InvariantCulture, "{0:00}:00 {1}x{2} fps={3:0.0} frame avg={4:0.0} ms p99={5:0.0} ms max={6:0.0} ms over50={7}",
                hour, Screen.width, Screen.height, 1000f / average, average, frames[(int)(frames.Count * 0.99f)], frames[^1], frames.Count(f => f > 50f)));
        }

        private IEnumerator Shot(string name)
        {
            string path = Path.Combine(_dir, name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            yield return new WaitForSecondsRealtime(1.5f);
            Log($"shot {path}");
        }

        /// <summary>Forest edges with an open view of water: the six best, 120 m or more apart,
        /// each photographed at 08:00 looking at the water.</summary>
        private IEnumerator Find()
        {
            Vector3 start = _player.transform.position;
            float sea = _world.SeaHeight;
            var found = new List<(float score, Vector3 point, float yaw)>();
            for (float x = start.x - 700f; x <= start.x + 700f; x += 20f)
            {
                for (float z = start.z - 700f; z <= start.z + 700f; z += 20f)
                {
                    var point = new Vector3(x, _world.GroundHeight(x, z), z);
                    var biome = _world.GetBiomeAt(point);
                    if (biome == null || (biome.name != "ForestBiome" && biome.name != "PlainsBiome") || point.y < sea + 5f
                        || Mathf.Abs(_world.GroundHeight(x + 4f, z) - point.y) > 1.5f || Mathf.Abs(_world.GroundHeight(x, z + 4f) - point.y) > 1.5f)
                    {
                        continue;
                    }

                    for (int yaw = 0; yaw < 360; yaw += 15)
                    {
                        // Woods on both sides close by, an open middle, water that can be seen.
                        int left = Woods(point, yaw - 38f, 14f, 50f), right = Woods(point, yaw + 38f, 14f, 50f);
                        int middle = Woods(point, yaw, 0f, 45f);
                        if (left < 2 || right < 2 || middle > 1)
                        {
                            continue;
                        }

                        int water = 0;
                        for (int side = -16; side <= 16; side += 8)
                        {
                            water += VisibleWater(point, yaw + side, sea);
                        }

                        if (water >= 4)
                        {
                            found.Add((Mathf.Min(water, 25) + (left + right) * 2f - middle * 3f, point, yaw));
                        }
                    }
                }
            }

            var chosen = new List<(float score, Vector3 point, float yaw)>();
            foreach (var candidate in found.OrderByDescending(c => c.score))
            {
                if (chosen.All(c => Vector3.Distance(c.point, candidate.point) > 120f))
                {
                    chosen.Add(candidate);
                    if (chosen.Count == 6)
                    {
                        break;
                    }
                }
            }

            Log($"candidates: {chosen.Count} of {found.Count}");
            for (int i = 0; i < chosen.Count; i++)
            {
                var c = chosen[i];
                yield return Place(c.point, c.yaw, 8f);
                Sky(8f);
                yield return new WaitForSecondsRealtime(6f);
                Log(string.Format(CultureInfo.InvariantCulture, "candidate {0}: x={1:0} z={2:0} yaw={3} height={4:0.0}", i, c.point.x, c.point.z, c.yaw, c.point.y - sea));
                yield return Shot("candidate_" + i);
            }
        }

        private int Woods(Vector3 point, float yaw, float from, float to)
        {
            int count = 0;
            for (float d = from; d <= to; d += 9f)
            {
                Vector3 p = point + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * d;
                if (_world.GetBiomeAt(p)?.name.Contains("Forest") == true)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>Water samples up to 400 m away that no hill hides from the camera.</summary>
        private int VisibleWater(Vector3 point, float yaw, float sea)
        {
            int count = 0;
            float eye = point.y + 2.5f, horizon = float.NegativeInfinity;
            for (float d = 10f; d <= 400f; d += 10f)
            {
                Vector3 p = point + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * d;
                float ground = _world.GroundHeight(p.x, p.z);
                float slope = (Mathf.Max(ground, sea) - eye) / d;
                if (slope >= horizon)
                {
                    horizon = slope;
                    count += ground < sea ? 1 : 0;
                }
            }

            return count;
        }

        private static void Quit()
        {
            if (!Application.isEditor)
            {
                Application.Quit();
            }
        }
    }
}
