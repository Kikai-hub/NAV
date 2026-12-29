using System.Collections.Generic;
using UnityEngine;
using NAV.Gameplay.AI;
using NAV.Gameplay.Player;
using NAV.World.Biomes;
using NAV.World.TimeOfDay;

namespace NAV.World.Generation
{
    /// <summary>
    /// Keeps each biome's creature numbers alive after the world is generated (GDD Stage B:
    /// "spawning by biome and time of day, respawn"). WorldGenerator places the starting animals;
    /// this tops each BiomeCreatureSpawn entry back up to its target - Count by day, NightCount
    /// at night (more wolves after dark) - one group per entry every RespawnSeconds, on the
    /// NavMesh in the right biome and out of the player's way (between Min/Max Spawn Distance).
    /// When an entry has more than its target (night ended), the extras that are far from the
    /// player and not fighting are quietly removed.
    ///
    /// Not saved: creatures re-spawn from the seed on every load, same as before.
    /// </summary>
    public class CreaturePopulation : MonoBehaviour
    {
        [SerializeField] private WorldGenerator _worldGenerator;
        [Tooltip("Optional. Without it the day count is used all the time.")]
        [SerializeField] private WorldClock _clock;
        [Tooltip("Who new animals spawn away from. Found by its PlayerMotor when empty.")]
        [SerializeField] private Transform _player;

        [Header("Placement")]
        [SerializeField, Min(0f)] private float _minSpawnDistance = 50f;
        [SerializeField, Min(1f)] private float _maxSpawnDistance = 120f;
        [Tooltip("Extra animals (above the target) are removed only when at least this far from the player.")]
        [SerializeField, Min(0f)] private float _despawnDistance = 80f;
        [Tooltip("Animals farther than this from the player are removed (not when fighting) - the NavMesh only reaches about this far around the player.")]
        [SerializeField, Min(20f)] private float _leashDistance = 115f;
        [SerializeField, Min(0.5f)] private float _checkInterval = 5f;
        [SerializeField, Min(1)] private int _placementAttempts = 20;
        [Tooltip("An animal left behind is replaced near the player after this many seconds (or after the entry's own Respawn Seconds, if that is sooner).")]
        [SerializeField, Min(0f)] private float _refillSeconds = 45f;

        [Header("Night creatures (CreatureDefinition Night Only)")]
        [Tooltip("In the first nights of a world there are none, then one more every night, until the biome's own count. 1 = none in the first night, one in the second.")]
        [SerializeField, Min(0)] private int _quietNights = 1;
        [Tooltip("They don't come out of the ground nearer than this (m) to a bed under a roof - or nobody could ever sleep.")]
        [SerializeField, Min(0f)] private float _bedDistance = 45f;

        private readonly Dictionary<BiomeCreatureSpawn, float> _nextRespawn = new();
        private float _nextCheck;

        /// <summary>Multiplayer: another player near this one runs the creatures here
        /// (NAV.Network.NetworkCreatureSync) - this machine spawns none while it's set.</summary>
        public static bool SpawningSuppressed { get; set; }

        private void OnEnable()
        {
            if (_worldGenerator == null)
            {
                Debug.LogError($"{nameof(CreaturePopulation)} on '{name}' has no World Generator assigned.", this);
                enabled = false;
                return;
            }

            _worldGenerator.CreaturesSpawned += HandleCreaturesSpawned;
        }

        private void OnDisable()
        {
            if (_worldGenerator != null)
            {
                _worldGenerator.CreaturesSpawned -= HandleCreaturesSpawned;
            }
        }

        private void HandleCreaturesSpawned()
        {
            // A fresh world starts full - nobody respawns until an entry's interval has passed.
            _nextRespawn.Clear();
            foreach (BiomeDefinition biome in _worldGenerator.Biomes)
            {
                if (biome == null)
                {
                    continue;
                }

                foreach (BiomeCreatureSpawn spawn in biome.CreatureSpawns)
                {
                    _nextRespawn[spawn] = UnityEngine.Time.time + spawn.RespawnSeconds;
                }
            }
        }

        private void Update()
        {
            if (UnityEngine.Time.time < _nextCheck || !_worldGenerator.HasCreatureWorld || SpawningSuppressed)
            {
                return;
            }

            _nextCheck = UnityEngine.Time.time + _checkInterval;

            if (_player == null)
            {
                PlayerMotor motor = FindAnyObjectByType<PlayerMotor>();
                if (motor == null)
                {
                    return;
                }

                _player = motor.transform;
            }

            bool night = _clock != null && _clock.IsNight;
            RemoveStragglers();
            if (!night)
            {
                SendNightCreaturesHome();
            }

            foreach (BiomeDefinition biome in _worldGenerator.Biomes)
            {
                if (biome == null)
                {
                    continue;
                }

                foreach (BiomeCreatureSpawn spawn in biome.CreatureSpawns)
                {
                    if (spawn.Prefab != null && NAV.Gameplay.Demo.DemoMode.AllowsSpawn(biome, spawn.Prefab))
                    {
                        Balance(biome, spawn, spawn.GetCount(night));
                    }
                }
            }
        }

        private static bool IsNightOnly(BiomeCreatureSpawn spawn) =>
            spawn.Prefab.TryGetComponent(out Creature creature) && creature.Definition != null && creature.Definition.NightOnly;

        private static void SendNightCreaturesHome()
        {
            for (int i = Creature.All.Count - 1; i >= 0; i--)
            {
                Creature creature = Creature.All[i];
                if (creature.Definition != null && creature.Definition.NightOnly)
                {
                    creature.LeaveForDay();
                }
            }
        }

        /// <summary>How many night creatures there may be tonight: a beginner's first nights are quiet.</summary>
        private int NightLimit()
        {
            // The hours after midnight still belong to the night before.
            int nightNumber = _clock.Hour >= 12f ? _clock.Day : _clock.Day - 1;
            return Mathf.Max(0, nightNumber - _quietNights);
        }

        private bool NearSleeper(Vector3 point)
        {
            foreach (NAV.Gameplay.Building.Bed bed in NAV.Gameplay.Building.Bed.All)
            {
                if (bed != null && bed.IsPlaced && (bed.transform.position - point).sqrMagnitude < _bedDistance * _bedDistance && bed.IsSheltered)
                {
                    return true;
                }
            }

            return false;
        }

        private void Balance(BiomeDefinition biome, BiomeCreatureSpawn spawn, int target)
        {
            bool nightOnly = IsNightOnly(spawn);
            if (nightOnly)
            {
                target = _clock != null && _clock.IsNight ? Mathf.Min(target, NightLimit()) : 0;
            }

            int alive = CountAlive(spawn);

            if (alive > target)
            {
                RemoveExtras(spawn, alive - target);
                return;
            }

            // The same beasts of the neighbouring biome count too, or a border has twice as many.
            int near = CountAliveOf(spawn.Prefab);
            if (near >= target)
            {
                return;
            }

            float now = UnityEngine.Time.time;
            if (_nextRespawn.TryGetValue(spawn, out float due) && now < due)
            {
                return;
            }

            _nextRespawn[spawn] = now + spawn.RespawnSeconds;

            // Inside the leash, so the newcomer isn't removed right away.
            float maxDistance = Mathf.Min(_maxSpawnDistance, _leashDistance - 15f);
            float minDistance = Mathf.Min(_minSpawnDistance, maxDistance * 0.5f);
            if (spawn.SpawnDistance.y > 0f)
            {
                minDistance = spawn.SpawnDistance.x;
                maxDistance = Mathf.Min(maxDistance, spawn.SpawnDistance.y);
            }

            if (!_worldGenerator.TryFindCreaturePointNear(biome, _player.position, minDistance, maxDistance, _placementAttempts, out Vector3 point)
                || (nightOnly && NearSleeper(point)))
            {
                return;
            }

            int size = Random.Range(spawn.MinGroupSize, spawn.MaxGroupSize + 1);
            _worldGenerator.SpawnCreatureGroup(biome, spawn, point, Mathf.Min(size, target - near));
        }

        private static int CountAliveOf(GameObject prefab)
        {
            int alive = 0;
            foreach (Creature creature in Creature.All)
            {
                if (creature.IsAlive && creature.SpawnSource is BiomeCreatureSpawn source && source.Prefab == prefab)
                {
                    alive++;
                }
            }

            return alive;
        }

        private static int CountAlive(BiomeCreatureSpawn spawn)
        {
            int alive = 0;
            foreach (Creature creature in Creature.All)
            {
                if (ReferenceEquals(creature.SpawnSource, spawn) && creature.IsAlive)
                {
                    alive++;
                }
            }

            return alive;
        }

        /// <summary>The NavMesh only exists around the player (LocalNavMesh), so animals that
        /// wandered or were left farther than the leash are removed (unless fighting) - the
        /// population is topped up near the player again.</summary>
        private void RemoveStragglers()
        {
            float leashSqr = _leashDistance * _leashDistance;
            for (int i = Creature.All.Count - 1; i >= 0; i--)
            {
                Creature creature = Creature.All[i];
                if (creature.SpawnSource == null || creature.IsEngaged)
                {
                    continue;
                }

                Vector3 offset = creature.transform.position - _player.position;
                offset.y = 0f;
                if (offset.sqrMagnitude > leashSqr)
                {
                    // Left behind, not killed: its place is refilled sooner than after a kill, but not at once - that kept
                    // deer and wolves in sight all the time however far one ran (developer, 2026-12-28).
                    if (creature.SpawnSource is BiomeCreatureSpawn source)
                    {
                        float refill = UnityEngine.Time.time + _refillSeconds;
                        _nextRespawn[source] = _nextRespawn.TryGetValue(source, out float due) && due > UnityEngine.Time.time ? Mathf.Min(due, refill) : refill;
                    }

                    creature.SpawnSource = null;
                    Destroy(creature.gameObject);
                }
            }
        }

        private void RemoveExtras(BiomeCreatureSpawn spawn, int extra)
        {
            float minSqr = _despawnDistance * _despawnDistance;

            // Backwards: Destroy disables at end of frame, but stay safe if that ever changes.
            for (int i = Creature.All.Count - 1; i >= 0 && extra > 0; i--)
            {
                Creature creature = Creature.All[i];
                if (!ReferenceEquals(creature.SpawnSource, spawn) || !creature.IsAlive || creature.IsEngaged)
                {
                    continue;
                }

                if ((creature.transform.position - _player.position).sqrMagnitude < minSqr)
                {
                    continue;
                }

                // Counted as gone right away, so the next check doesn't remove another.
                creature.SpawnSource = null;
                Destroy(creature.gameObject);
                extra--;
            }
        }
    }
}
