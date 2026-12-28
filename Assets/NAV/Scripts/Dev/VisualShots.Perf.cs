using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering.Universal;
using NAV.Core.Settings;
using NAV.Gameplay.AI;
using NAV.Gameplay.Building;

namespace NAV.Dev
{
    /// <summary>
    /// The performance tour (2026-12-28): the same places and situations every time, so "before" and "after" of an
    /// optimization can be compared. A build started with <c>-navVisualShots &lt;dir&gt; -navPerf</c> goes through:
    /// clearing, forest, forest in snow, a village of 230 pieces with fires at night, a wolf pack, a run through the woods.
    /// <list type="bullet">
    /// <item><c>-navPerfOnly clearing,forest,run,village,wolves,snow</c> - only those;</item>
    /// <item><c>-navPerfPreset Low|Medium|High|Ultra</c> - a graphics preset instead of the saved settings (not written);</item>
    /// <item><c>-navPerfCosts</c> - in the forest and the village, one thing off at a time;</item>
    /// <item><c>-navPerfProfile</c> - Development Build: a Profiler capture of every situation, &lt;dir&gt;/&lt;name&gt;.raw.</item>
    /// </list>
    /// </summary>
    public partial class VisualShots
    {
        private static readonly Vector4 ForestPose = new(320f, 0f, 120f, 8f);

        private static string Argument(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }

        private IEnumerator PerfTour()
        {
            string only = Argument("-navPerfOnly");
            bool Wants(string part) => only == null || only.Split(',').Contains(part);
            bool costs = Environment.GetCommandLineArgs().Contains("-navPerfCosts");
            if (Enum.TryParse(Argument("-navPerfPreset"), out GraphicsPreset preset))
            {
                GameSettings.ApplyPreset(GameSettings.Current, preset);
                GameSettings.Apply();
                yield return null;
                Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
            }

            GameSettingsData s = GameSettings.Current;
            Log($"dev={Debug.isDebugBuild} preset={s.Preset} scale={s.RenderScale} shadows={s.Shadows} msaa={s.Msaa} objects={s.ObjectDrawDistance} view={s.ViewDistance}");
            _player.GetComponent<NAV.Gameplay.Player.PlayerHealth>().enabled = true;

            if (Wants("clearing"))
            {
                Sky(8f);
                yield return Place(new Vector3(_pose.x, 0f, _pose.y), _pose.z, _pose.w);
                yield return PerfSample("clearing", 8f);
                if (costs) yield return PerfCosts("clearing");
            }

            if (Wants("forest"))
            {
                Sky(8f);
                yield return Place(new Vector3(ForestPose.x, 0f, ForestPose.y), ForestPose.z, ForestPose.w);
                yield return PerfSample("forest", 8f);
                if (costs) yield return PerfCosts("forest");
            }

            if (Wants("run"))
            {
                Sky(11f);
                yield return Place(new Vector3(ForestPose.x, 0f, ForestPose.y), ForestPose.z, ForestPose.w);
                yield return PerfRun(_player.transform.position, Quaternion.Euler(0f, ForestPose.z, 0f));
            }

            if (Wants("village"))
            {
                Sky(21f);
                yield return Place(new Vector3(_pose.x, 0f, _pose.y), _pose.z, _pose.w);
                yield return PerfVillage();
                Sky(21f);
                yield return PerfSample("village", 8f);
                if (costs) yield return PerfCosts("village", 21f);
                foreach (GameObject piece in _built) Destroy(piece);
                _built.Clear();
            }

            if (Wants("wolves"))
            {
                Sky(11f);
                yield return Place(new Vector3(_pose.x, 0f, _pose.y), _pose.z, _pose.w);
                GameObject wolf = Resources.FindObjectsOfTypeAll<Creature>().Select(c => c.gameObject).FirstOrDefault(g => !g.scene.IsValid() && g.name == "ForestWolf");
                if (wolf == null)
                {
                    Log("FAIL no wolf prefab loaded");
                }
                else
                {
                    var health = _player.GetComponent<NAV.Gameplay.Player.PlayerHealth>();
                    for (int i = 0; i < 10; i++)
                    {
                        Vector3 at = _player.transform.position + Quaternion.Euler(0f, _pose.z - 45f + i * 9f, 0f) * Vector3.forward * (9f + i % 3 * 2f);
                        if (UnityEngine.AI.NavMesh.SamplePosition(at, out UnityEngine.AI.NavMeshHit hit, 6f, UnityEngine.AI.NavMesh.AllAreas))
                        {
                            _built.Add(Instantiate(wolf, hit.position, Quaternion.LookRotation(_player.transform.position - hit.position)));
                        }
                    }

                    float keep = Time.realtimeSinceStartup + 3f;
                    while (Time.realtimeSinceStartup < keep) { health.Heal(1000f); yield return null; }
                    yield return PerfSample("wolves", 8f, () => health.Heal(1000f));
                    foreach (GameObject one in _built) if (one != null) Destroy(one);
                    _built.Clear();
                }
            }

            if (Wants("snow"))
            {
                yield return Place(new Vector3(ForestPose.x, 0f, ForestPose.y), ForestPose.z, ForestPose.w);
                var seasons = FindAnyObjectByType<NAV.World.Seasons.SeasonSystem>();
                float days = seasons.DaysUntil(seasons.DayOfYearOf(NAV.World.Seasons.Season.Winter, 0.5f));
                _clock.SetTime(_clock.Day + Mathf.RoundToInt(days), 11f);
                yield return new WaitForSecondsRealtime(2f);
                Sky(11f);
                NAV.World.Weather.SnowCover.Instance.SetCover(1f);
                yield return new WaitForSecondsRealtime(5f);
                yield return PerfSample("snow", 8f);
                if (costs) yield return PerfCosts("snow", 11f);
            }

            Log("ground layers per tile: " + string.Join(" ", Terrain.activeTerrains.Select(t => t.terrainData.alphamapLayers).OrderBy(n => n)));
            Log("PERF DONE");
        }

        private readonly List<GameObject> _built = new();

        /// <summary>Six cabins of 36 pieces around the view, a fire in front of each, workbenches and chests.</summary>
        private IEnumerator PerfVillage()
        {
            var pieces = Resources.FindObjectsOfTypeAll<BuildingPieceDefinition>().Where(d => d.Prefab != null).ToDictionary(d => d.name);
            void Put(string id, Vector3 at, Quaternion turn)
            {
                BuildingPiece piece = PiecePlacer.Place(pieces[id], at, turn);
                if (piece != null) _built.Add(piece.gameObject);
            }

            Vector3 feet = _player.transform.position;
            Quaternion ahead = Quaternion.Euler(0f, _pose.z, 0f);
            const float cell = 2f;
            for (int house = 0; house < 6; house++)
            {
                Vector3 origin = feet + ahead * new Vector3(-14f + house % 3 * 11f, 0f, 12f + house / 3 * 12f);
                origin.y = _world.GroundHeight(origin.x, origin.z) + 0.3f;
                for (int x = 0; x < 3; x++)
                {
                    for (int z = 0; z < 3; z++)
                    {
                        Put("WoodFoundationPiece", origin + ahead * new Vector3(x * cell, 0f, z * cell), ahead);
                        Put("WoodRoofPiece", origin + ahead * new Vector3(x * cell, 2.8f, z * cell), ahead);
                    }

                    Put("WoodWallPiece", origin + ahead * new Vector3(x * cell, 0.1f, -1f), ahead);
                    Put("WoodWallPiece", origin + ahead * new Vector3(x * cell, 0.1f, 5f), ahead);
                    Put("WoodWallPiece", origin + ahead * new Vector3(-1f, 0.1f, x * cell), ahead * Quaternion.Euler(0f, 90f, 0f));
                    Put("WoodWallPiece", origin + ahead * new Vector3(5f, 0.1f, x * cell), ahead * Quaternion.Euler(0f, 90f, 0f));
                }

                Vector3 fire = origin + ahead * new Vector3(2f, 0f, -3.5f);
                fire.y = _world.GroundHeight(fire.x, fire.z);
                Put("CampfirePiece", fire, ahead);
                Put("WoodChestPiece", origin + ahead * new Vector3(0f, 0.2f, 0f), ahead);
                Put("WoodWorkbenchPiece", origin + ahead * new Vector3(4f, 0.2f, 4f), ahead);
                yield return null;
            }

            Log($"village: {_built.Count} pieces");
            yield return new WaitForSecondsRealtime(12f); // the NavMesh and the grass follow
        }

        private IEnumerator PerfSample(string label, float seconds, Action each = null)
        {
            bool profile = Environment.GetCommandLineArgs().Contains("-navPerfProfile");
            if (profile)
            {
                Profiler.maxUsedMemory = 512 * 1024 * 1024;
                Profiler.logFile = Path.Combine(_dir, label);
                Profiler.enableBinaryLog = true;
                Profiler.enabled = true;
                seconds = Mathf.Min(seconds, 12f); // the capture grows by 30 MB a second
            }

            var frames = new List<float>(4096);
            double main = 0, render = 0, gpu = 0;
            int timed = 0;
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count");
            using var setPass = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "SetPass Calls Count");
            using var triangles = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
            using var garbage = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame", 1000);
            var timing = new FrameTiming[1];
            int collections = GC.CollectionCount(0);
            var slow = new List<string>();
            float started = Time.realtimeSinceStartup;
            int tilesBefore = Terrain.activeTerrains.Length;
            for (float end = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < end;)
            {
                yield return null;
                each?.Invoke();
                frames.Add(Time.unscaledDeltaTime * 1000f);
                if (Time.unscaledDeltaTime > 0.035f && slow.Count < 12)
                {
                    slow.Add($"{Time.realtimeSinceStartup - started:0.0}s:{Time.unscaledDeltaTime * 1000f:0} (stream {_world.LastStreamMs:0.0}, tiles {Terrain.activeTerrains.Length}, was {tilesBefore})");
                }

                tilesBefore = Terrain.activeTerrains.Length;
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timing) > 0)
                {
                    main += timing[0].cpuMainThreadFrameTime;
                    render += timing[0].cpuRenderThreadFrameTime;
                    gpu += timing[0].gpuFrameTime;
                    timed++;
                }
            }

            if (profile)
            {
                Profiler.enabled = false;
                Profiler.enableBinaryLog = false;
                Profiler.logFile = "";
            }

            float average = frames.Average();
            frames.Sort();
            timed = Mathf.Max(1, timed);
            double bytes = 0;
            for (int i = 0; i < garbage.Count; i++) bytes += garbage.GetSample(i).Value;
            Log(string.Format(CultureInfo.InvariantCulture,
                "PERF {0,-26} {1,6:0.0} fps {2,5:0.0} ms p99 {3,5:0.0} max {4,5:0.0} | main {5,5:0.0} render {6,5:0.0} gpu {7,5:0.0} | draws {8} pass {9} tris {10:0.0}M gc {11:0.0} KB x{12}",
                label, 1000f / average, average, frames[(int)(frames.Count * 0.99f)], frames[^1], main / timed, render / timed, gpu / timed,
                draws.LastValue, setPass.LastValue, triangles.LastValue / 1e6, garbage.Count > 0 ? bytes / garbage.Count / 1024 : 0, GC.CollectionCount(0) - collections));
            if (slow.Count > 0)
            {
                Log("slow frames: " + string.Join("; ", slow));
            }

            if (!label.Contains(" -") && !profile)
            {
                yield return Shot("perf_" + label);
            }
        }

        private IEnumerator PerfRun(Vector3 feet, Quaternion ahead)
        {
            float way = 0f, last = Time.realtimeSinceStartup;
            yield return PerfSample("run", 22f, () =>
            {
                way += Mathf.Min(Time.realtimeSinceStartup - last, 0.1f) * 7f;
                last = Time.realtimeSinceStartup;
                Vector3 step = feet + ahead * new Vector3(0f, 0f, way);
                step.y = _world.GroundHeight(step.x, step.z) + 0.1f;
                _player.Teleport(step, ahead);
                Pose(step, ForestPose.z, ForestPose.w);
            });
        }

        private IEnumerator PerfCosts(string place, float hour = 8f)
        {
            var urp = (UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            int msaa = urp.msaaSampleCount;
            float shadows = urp.shadowDistance, scale = urp.renderScale, lod = QualitySettings.lodBias;
            var tests = new List<(string name, Action off, Action on)>
            {
                ("nothing", () => { }, () => { }),
                ("shadows", () => urp.shadowDistance = 0f, () => urp.shadowDistance = shadows),
                ("shadows past 60 m", () => urp.shadowDistance = 60f, () => urp.shadowDistance = shadows),
                ("shadows past 45 m", () => urp.shadowDistance = 45f, () => urp.shadowDistance = shadows),
                ("msaa", () => urp.msaaSampleCount = 1, () => urp.msaaSampleCount = msaa),
                ("scale 0.5", () => urp.renderScale = 0.5f, () => urp.renderScale = scale),
                ("lod bias 1", () => QualitySettings.lodBias = lod * 0.5f, () => QualitySettings.lodBias = lod),
            };
            foreach (ScriptableRendererFeature feature in Resources.FindObjectsOfTypeAll<ScriptableRendererFeature>().Where(f => f.isActive))
            {
                tests.Add((feature.name, () => feature.SetActive(false), () => feature.SetActive(true)));
            }

            void Part(string name, Behaviour part)
            {
                if (part != null && part.enabled) tests.Add((name, () => part.enabled = false, () => part.enabled = true));
            }

            Part("undergrowth", FindAnyObjectByType<NAV.World.Generation.Undergrowth.UndergrowthRenderer>());
            Part("grass", FindAnyObjectByType<NAV.World.Generation.Grass.GpuGrassRenderer>());
            Part("clouds", FindAnyObjectByType<NAV.Presentation.Lighting.TenkokuClouds>());
            Part("ocean", FindAnyObjectByType<NAV.Presentation.Environment.OceanSurface>());
            Part("wind effects", FindAnyObjectByType<NAV.Presentation.Weather.WindEffects>());
            Part("snow volume", FindAnyObjectByType<NAV.Presentation.Weather.SnowVolume>());

            // Whole kinds of things, looked up again each time - chunks and tiles come and go.
            void Kind(string name, Func<IEnumerable<Renderer>> find)
            {
                List<Renderer> hidden = null;
                tests.Add((name, () => { hidden = find().Where(r => !r.forceRenderingOff).ToList(); hidden.ForEach(r => r.forceRenderingOff = true); },
                    () => hidden.ForEach(r => { if (r != null) r.forceRenderingOff = false; })));
            }

            Kind("trees", () => FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Where(g => g.name.Contains("WoodNode")).SelectMany(g => g.GetLODs()).SelectMany(l => l.renderers).Where(r => r != null));
            Kind("pickups", () => FindObjectsByType<NAV.Gameplay.Items.ItemPickup>(FindObjectsSortMode.None).SelectMany(i => i.GetComponentsInChildren<Renderer>()));
            Kind("buildings", () => BuildingPiece.AllPieces.SelectMany(b => b.GetComponentsInChildren<Renderer>()));
            Kind("creatures", () => Creature.All.SelectMany(c => c.GetComponentsInChildren<Renderer>()));
            Terrain[] tiles = Terrain.activeTerrains;
            tests.Add(("ground", () => Array.ForEach(tiles, t => t.drawHeightmap = false), () => Array.ForEach(tiles, t => t.drawHeightmap = true)));
            tests.Add(("terrain details", () => Array.ForEach(tiles, t => t.drawTreesAndFoliage = false), () => Array.ForEach(tiles, t => t.drawTreesAndFoliage = true)));
            var fires = FindObjectsByType<NAV.Presentation.Lighting.FireFlicker>(FindObjectsSortMode.None);
            if (fires.Length > 0)
            {
                Log($"fires: {fires.Length}");
                tests.Add(("fire shadows", () => Array.ForEach(fires, f => { f.enabled = false; f.GetComponent<Light>().shadows = LightShadows.None; }), () => Array.ForEach(fires, f => f.enabled = true)));
            }

            var data = _camera.GetUniversalAdditionalCameraData();
            tests.Add(("post processing", () => data.renderPostProcessing = false, () => data.renderPostProcessing = true));
            foreach ((string name, Action off, Action on) in tests)
            {
                Sky(hour);
                off();
                yield return new WaitForSecondsRealtime(1.2f);
                yield return PerfSample($"{place} -{name}", 2.5f);
                on();
            }
        }
    }
}
