using System;
using System.Collections.Generic;
using System.Text;
using NAV.Core.Localization;
using NAV.Core.Save;
using NAV.Gameplay.Building;
using NAV.Gameplay.Crafting;
using NAV.Gameplay.Npc;
using UnityEngine;

namespace NAV.Gameplay.Settlements.Housing
{
    /// <summary>
    /// The carpenter's building work (VILLAGE_PLAN V7). A site = a house plot + a blueprint: the pieces
    /// still to build stand as see-through ghosts; the village's carpenter (a resident whose kind is
    /// Carpenter) gets the plot as his work place, and while he is working there (his day, NpcBrain
    /// "Working" - the hammering clip) every Piece Seconds he takes the next piece's cost from the
    /// community chests (VillageStorage) and puts it up (PiecePlacer) - nothing missing, or he stops
    /// and calls out what is needed ("Need: Wood x10"), and the carpenter's panel lists it. Done ->
    /// the NavMesh is rebuilt, HousingSystem moves someone in. Several sites are built one after
    /// another (the oldest first). Saved: blueprint, plot, how far it got (the built pieces are saved
    /// as buildings anyway). On the Settlement object.
    /// </summary>
    public class ConstructionSystem : MonoBehaviour
    {
        public const string CarpenterId = "Carpenter";
        private const float WorkReach = 8f;

        [SerializeField] private BuildingPieceDatabase _pieces;
        [SerializeField] private List<HouseBlueprint> _blueprints = new();
        [Tooltip("Seconds of work per piece (the plan: 6-10 s).")]
        [SerializeField, Min(0.5f)] private float _pieceSeconds = 8f;
        [Tooltip("See-through look of the pieces still to build (empty: the player's valid ghost material).")]
        [SerializeField] private Material _ghostMaterial;

        public sealed class Site
        {
            public HouseBlueprint Blueprint;
            public Vector3 Origin;
            public float Yaw;
            public int NextIndex;
            public Transform Root;
            public readonly List<GameObject> Ghosts = new();
            public float Progress;
            /// <summary>What the next piece lacks (empty when nothing is missing).</summary>
            public string Missing = string.Empty;
        }

        private readonly List<Site> _sites = new();

        public static ConstructionSystem Instance { get; private set; }

        public IReadOnlyList<Site> Sites => _sites;
        public IReadOnlyList<HouseBlueprint> Blueprints => _blueprints;
        public BuildingPieceDatabase Pieces => _pieces;

        /// <summary>A line for the HUD, already translated.</summary>
        public event Action<string> Message;

        /// <summary>A site started, moved on or finished (the carpenter's panel redraws).</summary>
        public event Action Changed;

        private void OnEnable()
        {
            Instance = this;
        }

        private void OnDisable()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public HouseBlueprint BlueprintById(string id)
        {
            foreach (HouseBlueprint blueprint in _blueprints)
            {
                if (blueprint != null && blueprint.Id == id)
                {
                    return blueprint;
                }
            }

            return null;
        }

        /// <summary>The village's carpenter (alive), or null.</summary>
        public static NpcActor Carpenter
        {
            get
            {
                NpcManager npcs = NpcManager.Instance;
                if (npcs == null)
                {
                    return null;
                }

                foreach (NpcActor resident in npcs.Residents)
                {
                    if (resident != null && resident.IsAlive && resident.Definition != null && resident.Definition.Id == CarpenterId)
                    {
                        return resident;
                    }
                }

                return null;
            }
        }

        public bool HasSiteAt(HousePlot plot) => SiteAt(plot.transform.position) != null;

        public Site SiteAt(Vector3 origin)
        {
            foreach (Site site in _sites)
            {
                Vector3 flat = site.Origin - origin;
                flat.y = 0f; // the house may stand a little above its post
                if (flat.sqrMagnitude < 0.25f)
                {
                    return site;
                }
            }

            return null;
        }

        /// <summary>The rule (developer, 2026-12-18: "дома надо строить на более ровных поверхностях"): the
        /// ground under a house's foundations may rise and fall by at most this much (m), measured at every
        /// foundation's corners and middle.</summary>
        public const float MaxGroundSpread = 0.5f;

        /// <summary>Why this house can't be built on this plot (translated), or null.</summary>
        public string FindBuildProblem(HousePlot plot, HouseBlueprint blueprint)
        {
            if (plot == null || blueprint == null || blueprint.Pieces.Count == 0)
            {
                return Loc.T("No plot or no house to build.");
            }

            if (HasSiteAt(plot))
            {
                return Loc.T("A house is already being built here.");
            }

            return GroundProblem(blueprint, plot.transform.position, plot.transform.eulerAngles.y);
        }

        private static readonly Vector3[] FootprintProbes =
        {
            Vector3.zero, new(0.9f, 0f, 0.9f), new(-0.9f, 0f, 0.9f), new(0.9f, 0f, -0.9f), new(-0.9f, 0f, -0.9f),
        };

        /// <summary>The flat-ground rule for a house standing here (translated), or null.</summary>
        public static string GroundProblem(HouseBlueprint blueprint, Vector3 origin, float yaw)
        {
            if (!GroundRange(blueprint, origin, yaw, out float low, out float high))
            {
                return Loc.T("Aim at the ground.");
            }

            return high - low > MaxGroundSpread ? Loc.T("The ground is too uneven here - a house needs flat ground.") : null;
        }

        /// <summary>The height the house stands at (developer, 2026-12-19: "дом ставится в земле, глубоко"): the highest
        /// ground under its foundations, so the ground never rises through the floor. The foundations reach 0.57 m
        /// down, past the MaxGroundSpread of a plot, so no gap shows on the low side.</summary>
        public static Vector3 OnGround(HouseBlueprint blueprint, Vector3 origin, float yaw)
        {
            if (GroundRange(blueprint, origin, yaw, out float _, out float high))
            {
                origin.y = high;
            }

            return origin;
        }

        /// <summary>The lowest and highest ground under what stands on it (foundations, floors).</summary>
        private static bool GroundRange(HouseBlueprint blueprint, Vector3 origin, float yaw, out float low, out float high)
        {
            low = float.MaxValue;
            high = float.MinValue;
            for (int i = 0; i < blueprint.Pieces.Count; i++)
            {
                if (blueprint.Pieces[i].Position.y > 0.05f)
                {
                    continue; // the foundations only - the bed and the rest stand on them
                }

                blueprint.WorldPose(i, origin, yaw, out Vector3 position, out Quaternion rotation);
                foreach (Vector3 probe in FootprintProbes)
                {
                    if (GroundHeight(position + rotation * probe, out float ground))
                    {
                        low = Mathf.Min(low, ground);
                        high = Mathf.Max(high, ground);
                    }
                }
            }

            return high > float.MinValue;
        }

        private static readonly RaycastHit[] GroundHits = new RaycastHit[16];

        /// <summary>The terrain (or a rock) under a point - not building pieces, not loose things, not characters.</summary>
        public static bool GroundHeight(Vector3 point, out float height)
        {
            height = 0f;
            int count = Physics.RaycastNonAlloc(point + Vector3.up * 6f, Vector3.down, GroundHits, 14f, ~0, QueryTriggerInteraction.Ignore);
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                Collider hit = GroundHits[i].collider;
                if (hit.attachedRigidbody != null || hit.GetComponentInParent<BuildingPiece>() != null || hit is CharacterController
                    || hit.GetComponentInParent<NpcActor>() != null || hit.GetComponentInParent<NAV.Gameplay.Items.ResourceNode>() != null)
                {
                    continue; // trees and rocks are "in the way", not ground (BlueprintPlacer)
                }

                if (!found || GroundHits[i].point.y > height)
                {
                    height = GroundHits[i].point.y;
                    found = true;
                }
            }

            return found;
        }

        /// <summary>Starts building this house on the plot (the post's position and facing). False if
        /// it can't be built there (FindBuildProblem - already a site, ground too steep...).</summary>
        public bool StartSite(HousePlot plot, HouseBlueprint blueprint)
        {
            string problem = FindBuildProblem(plot, blueprint);
            if (problem != null)
            {
                Message?.Invoke(problem);
                return false;
            }

            float yaw = plot.transform.eulerAngles.y;
            Site site = CreateSite(blueprint, OnGround(blueprint, plot.transform.position, yaw), yaw, 0);
            Debug.Log($"[Construction] Site '{blueprint.Id}' started at {site.Origin:F1}.", this);
            Message?.Invoke(Loc.F("Building started: {0}.", blueprint.DisplayName));
            Changed?.Invoke();
            return true;
        }

        private Site CreateSite(HouseBlueprint blueprint, Vector3 origin, float yaw, int nextIndex)
        {
            var site = new Site { Blueprint = blueprint, Origin = origin, Yaw = yaw, NextIndex = nextIndex };
            site.Root = new GameObject($"Construction ({blueprint.Id})").transform;
            site.Root.SetParent(transform, false);
            site.Root.position = origin;
            Material ghost = GhostMaterial;
            for (int i = 0; i < blueprint.Pieces.Count; i++)
            {
                BuildingPieceDefinition definition = _pieces != null ? _pieces.Get(blueprint.Pieces[i].PieceId) : null;
                if (definition == null)
                {
                    Debug.LogError($"[Construction] Blueprint '{blueprint.Id}' piece {i}: no piece '{blueprint.Pieces[i].PieceId}' in the database.", this);
                    site.Ghosts.Add(null);
                    continue;
                }

                blueprint.WorldPose(i, origin, yaw, out Vector3 position, out Quaternion rotation);
                site.Ghosts.Add(i >= nextIndex ? PiecePlacer.Ghost(definition, position, rotation, site.Root, ghost) : null);
            }

            _sites.Add(site);
            return site;
        }

        private Material GhostMaterial
        {
            get
            {
                if (_ghostMaterial == null)
                {
                    PlayerBuilding building = FindAnyObjectByType<PlayerBuilding>();
                    _ghostMaterial = building != null ? building.ValidGhostMaterial : null;
                }

                return _ghostMaterial;
            }
        }

        private void Update()
        {
            if (_sites.Count == 0)
            {
                return;
            }

            Site site = _sites[0];
            NpcActor carpenter = Carpenter;
            if (carpenter == null)
            {
                return; // nobody to build - the site waits
            }

            NpcBrain brain = carpenter.GetComponent<NpcBrain>();
            // Nothing to build the next piece from, and something in the village is broken: he mends that
            // (his job, CarpenterJob) instead of standing here asking.
            BuildingPieceDefinition coming = _pieces != null ? _pieces.Get(site.Blueprint.Pieces[site.NextIndex].PieceId) : null;
            bool lacking = coming != null && !VillageStorage.Has(coming.Cost);
            if (lacking && NAV.Gameplay.Npc.Jobs.CarpenterJob.VillageNeedsRepair)
            {
                if (brain.WorkPosition.HasValue)
                {
                    brain.WorkPosition = null;
                    brain.StopAsking();
                }

                return;
            }

            Vector3 workSpot = WorkSpot(site);
            if (!brain.WorkPosition.HasValue || (brain.WorkPosition.Value - workSpot).sqrMagnitude > 0.25f)
            {
                brain.WorkPosition = workSpot;
            }

            if (!carpenter.gameObject.activeInHierarchy)
            {
                return; // far away and switched off - he builds through CarpenterJob.WorkAway
            }

            bool working = brain.State == NpcBrainState.Working && (carpenter.transform.position - workSpot).sqrMagnitude < WorkReach * WorkReach;
            if (!working)
            {
                return;
            }

            // No materials for the next piece: no hammering - he stands and asks for them.
            if (lacking)
            {
                site.Progress = 0f;
                string missing = MissingText(coming.Cost);
                if (site.Missing != missing)
                {
                    site.Missing = missing;
                    Changed?.Invoke();
                }

                brain.Ask(Loc.F("Need: {0}", missing));
                return;
            }

            brain.StopAsking();
            site.Progress += Time.deltaTime;
            if (site.Progress < _pieceSeconds)
            {
                return;
            }

            site.Progress = 0f;
            BuildNext(site, brain);
        }

        /// <summary>The carpenter's work while far from the player: up to this many pieces of the first site, from the
        /// chests (it stops short without materials). Returns how many were placed.</summary>
        public int BuildAway(NpcBrain carpenter, int pieces)
        {
            int built = 0;
            while (built < pieces && _sites.Count > 0)
            {
                Site site = _sites[0];
                int before = site.NextIndex;
                BuildNext(site, carpenter);
                if (site.NextIndex == before)
                {
                    break;
                }

                built++;
            }

            return built;
        }

        /// <summary>Where the carpenter works: beside the plot's post.</summary>
        private static Vector3 WorkSpot(Site site) => site.Origin + Quaternion.Euler(0f, site.Yaw, 0f) * new Vector3(0f, 0f, -1.2f);

        private void BuildNext(Site site, NpcBrain carpenter)
        {
            HouseBlueprint.Piece next = site.Blueprint.Pieces[site.NextIndex];
            BuildingPieceDefinition definition = _pieces != null ? _pieces.Get(next.PieceId) : null;
            if (definition == null)
            {
                Advance(site); // already reported when the site was made
                return;
            }

            if (!VillageStorage.TryTake(definition.Cost))
            {
                site.Missing = MissingText(definition.Cost);
                Changed?.Invoke();
                return;
            }

            site.Missing = string.Empty;
            site.Blueprint.WorldPose(site.NextIndex, site.Origin, site.Yaw, out Vector3 position, out Quaternion rotation);
            PiecePlacer.Place(definition, position, rotation);
            Advance(site);
        }

        private void Advance(Site site)
        {
            if (site.NextIndex < site.Ghosts.Count && site.Ghosts[site.NextIndex] != null)
            {
                Destroy(site.Ghosts[site.NextIndex]);
                site.Ghosts[site.NextIndex] = null;
            }

            site.NextIndex++;
            if (site.NextIndex >= site.Blueprint.Pieces.Count)
            {
                Finish(site);
            }

            Changed?.Invoke();
        }

        private void Finish(Site site)
        {
            _sites.Remove(site);
            if (site.Root != null)
            {
                Destroy(site.Root.gameObject);
            }

            NpcActor carpenter = Carpenter;
            if (carpenter != null && _sites.Count == 0)
            {
                carpenter.GetComponent<NpcBrain>().WorkPosition = null;
            }

            Debug.Log($"[Construction] Site '{site.Blueprint.Id}' at {site.Origin:F1} finished.", this);
            Message?.Invoke(Loc.F("The house is built: {0}.", site.Blueprint.DisplayName));
            NAV.World.Generation.WorldGenerator world = FindAnyObjectByType<NAV.World.Generation.WorldGenerator>();
            if (world != null)
            {
                world.RequestNavMeshRebuild();
            }

            if (HousingSystem.Instance != null)
            {
                HousingSystem.Instance.Refresh();
            }
        }

        /// <summary>Console: puts up every remaining piece of the first site now (materials ignored).</summary>
        public int FinishFirst()
        {
            if (_sites.Count == 0)
            {
                return 0;
            }

            Site site = _sites[0];
            int built = 0;
            while (_sites.Contains(site))
            {
                BuildingPieceDefinition definition = _pieces.Get(site.Blueprint.Pieces[site.NextIndex].PieceId);
                if (definition != null)
                {
                    site.Blueprint.WorldPose(site.NextIndex, site.Origin, site.Yaw, out Vector3 position, out Quaternion rotation);
                    PiecePlacer.Place(definition, position, rotation);
                    built++;
                }

                Advance(site);
            }

            return built;
        }

        /// <summary>Console: drops every site (built pieces stay).</summary>
        public void CancelAll()
        {
            foreach (Site site in _sites)
            {
                if (site.Root != null)
                {
                    Destroy(site.Root.gameObject);
                }
            }

            _sites.Clear();
            Changed?.Invoke();
        }

        private static string MissingText(IReadOnlyList<RecipeIngredient> cost)
        {
            var text = new StringBuilder();
            foreach (RecipeIngredient ingredient in cost)
            {
                if (ingredient.Item == null)
                {
                    continue;
                }

                int have = VillageStorage.Count(ingredient.Item);
                if (have < ingredient.Amount)
                {
                    if (text.Length > 0)
                    {
                        text.Append(", ");
                    }

                    text.Append($"{ingredient.Item.DisplayName} x{ingredient.Amount - have}");
                }
            }

            return text.ToString();
        }

        // ---- save ----

        public List<ConstructionSaveData> Save()
        {
            var list = new List<ConstructionSaveData>(_sites.Count);
            foreach (Site site in _sites)
            {
                list.Add(new ConstructionSaveData { BlueprintId = site.Blueprint.Id, Origin = site.Origin, Yaw = site.Yaw, NextIndex = site.NextIndex });
            }

            return list;
        }

        /// <summary>After the buildings (the pieces already built are among them).</summary>
        public void Restore(List<ConstructionSaveData> saved)
        {
            CancelAll();
            if (saved == null)
            {
                return;
            }

            foreach (ConstructionSaveData data in saved)
            {
                HouseBlueprint blueprint = BlueprintById(data.BlueprintId);
                if (blueprint == null)
                {
                    Debug.LogWarning($"[Construction] Saved site with unknown blueprint '{data.BlueprintId}' - dropped.", this);
                    continue;
                }

                if (data.NextIndex < blueprint.Pieces.Count)
                {
                    CreateSite(blueprint, data.Origin, data.Yaw, data.NextIndex);
                }
            }

            Changed?.Invoke();
        }
    }
}
