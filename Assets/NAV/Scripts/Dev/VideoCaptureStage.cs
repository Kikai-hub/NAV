#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using NAV.Core.Save;
using NAV.Gameplay.AI;
using NAV.Gameplay.Building;
using NAV.Gameplay.Npc;
using NAV.Gameplay.Settlements;
using NAV.Gameplay.Settlements.Housing;
using NAV.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace NAV.Dev
{
    /// <summary>
    /// Trailer staging (2026-12-20): stage=hut|hearth|village|herbalist builds a scene from the game's
    /// own pieces and residents before the clip; warm= gives it that many seconds to come alive;
    /// focus=ahead:right (metres from the player) or npc:Id moves the orbit camera's centre.
    /// </summary>
    public partial class VideoCapture
    {
        private bool _staged;
        private readonly List<(string piece, Vector3 position, Quaternion rotation)> _rising = new();
        private int _risen;
        private Vector3 _focusPoint;
        private Transform _focusActor;
        private bool _hasFocus;

        private Vector3 Spot(float ahead, float right)
        {
            Vector3 p = _motor.transform.position + _motor.transform.forward * ahead + _motor.transform.right * right;
            p.y = _world.GroundHeight(p.x, p.z);
            return p;
        }

        private void StageScene()
        {
            _staged = true;
            if (NAV.Presentation.Audio.MusicPlayer.Instance != null)
            {
                NAV.Presentation.Audio.MusicPlayer.Instance.gameObject.SetActive(false); // music is added in the edit
            }

            switch (S("stage"))
            {
                case "hut":
                    PlanHouse(F("houseAhead", 7f), 0f);
                    break;
                case "hearth":
                    PlanHouse(F("houseAhead", 7f), 0f);
                    RaiseAll();
                    Place("CampfirePiece", Spot(2.2f, 2f), Quaternion.identity);
                    break;
                case "village":
                    StageVillage();
                    break;
                case "meet": // meet=woodcutter|hunter|carpenter|herbalist: that meeting spot, 15 m ahead
                    DevConsole.Execute("encounter.trigger " + S("meet"));
                    break;
                case "herbalist":
                    DevConsole.Execute("encounter.trigger herbalist");
                    break;
            }
        }

        private static BuildingPieceDefinition Piece(string id)
        {
            BuildingPieceDefinition found = ConstructionSystem.Instance != null ? ConstructionSystem.Instance.Pieces.Get(id) : null;
            if (found == null)
            {
                Debug.LogError($"{nameof(VideoCapture)}: no building piece '{id}'.");
            }

            return found;
        }

        private static void Place(string id, Vector3 position, Quaternion rotation)
        {
            BuildingPieceDefinition definition = Piece(id);
            if (definition != null)
            {
                PiecePlacer.Place(definition, position, rotation);
            }
        }

        /// <summary>Queues the small hut's pieces in the carpenter's build order, its door toward the player.</summary>
        private void PlanHouse(float ahead, float right)
        {
            HouseBlueprint blueprint = ConstructionSystem.Instance.Blueprints[0];
            Vector3 post = Spot(ahead, right);
            float yaw = _motor.transform.eulerAngles.y; // the door looks back along the player's facing
            // sink=metres: reconstruction of the house standing in the ground (fixed 19 Dec).
            Vector3 origin = ConstructionSystem.OnGround(blueprint, post, yaw) - Vector3.up * F("sink");
            for (int i = 0; i < blueprint.Pieces.Count; i++)
            {
                blueprint.WorldPose(i, origin, yaw, out Vector3 position, out Quaternion rotation);
                _rising.Add((blueprint.Pieces[i].PieceId, position, rotation));
            }
        }

        private void RaiseAll()
        {
            for (; _risen < _rising.Count; _risen++)
            {
                Place(_rising[_risen].piece, _rising[_risen].position, _rising[_risen].rotation);
            }
        }

        private void TickRising()
        {
            if (S("stage") != "hut" || _rising.Count == 0)
            {
                return;
            }

            // rise=seconds: the whole house goes up evenly over that time.
            int due = Mathf.Min(_rising.Count, Mathf.CeilToInt(_rising.Count * ClipSeconds / F("rise", 5f)));
            for (; _risen < due; _risen++)
            {
                Place(_rising[_risen].piece, _rising[_risen].position, _rising[_risen].rotation);
            }
        }

        private void StageVillage()
        {
            Settlement village = Settlement.Instance;
            village.DebugFoundAt(_motor.transform.position, _motor.transform.eulerAngles.y);
            PlanHouse(12f, -8f);
            PlanHouse(13f, 8f);
            RaiseAll();

            Quaternion facing = _motor.transform.rotation;
            Place("CommunityChestPiece", Spot(6f, -3f), facing);
            Place("CampfirePiece", Spot(5f, 1f), facing);
            Place("DryingRackPiece", Spot(7f, 5f), facing);
            Place("WoodWorkbenchPiece", Spot(5f, 6f), facing);
            Place("HerbTablePiece", Spot(8f, -6f), facing);
            Place("CarpenterBenchPiece", Spot(4f, -6f), facing);

            // The carpenter's site, between the two houses.
            if (!On("nobuild"))
                Place("HousePlotPostPiece", Spot(16f, 0f), facing);
            DevConsole.Execute("storage fill");
            NpcManager npcs = NpcManager.Instance;
            string[] trades = { "carpenter", "woodcutter", "hunter", "herbalist" };
            for (int i = 0; i < trades.Length; i++)
            {
                Vector3 spot = Spot(8f, -4.5f + i * 3f);
                if (NavMesh.SamplePosition(spot, out NavMeshHit hit, 6f, NavMesh.AllAreas))
                {
                    spot = hit.position;
                }

                npcs.Spawn(npcs.DefinitionById(trades[i]), spot, _motor.transform.eulerAngles.y + 180f);
            }

            _world.RequestNavMeshRebuild();
            if (!On("nobuild"))
            {
                DevConsole.Execute("house build");
            }
        }

        private void BeginStagedClip()
        {
            string focus = S("focus");
            if (focus.StartsWith("npc:", StringComparison.Ordinal))
            {
                string id = focus.Substring(4);
                foreach (NpcActor actor in NpcManager.Instance.Residents)
                {
                    if (actor != null && actor.Definition != null && string.Equals(actor.Definition.Id, id, StringComparison.OrdinalIgnoreCase))
                    {
                        _focusActor = actor.transform;
                        _hasFocus = true;
                    }
                }
            }
            else if (focus.Length > 0)
            {
                string[] parts = focus.Split(':');
                _focusPoint = Spot(float.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture),
                    float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture));
                _hasFocus = true;
            }

            // close=metres: the hero starts that near the first wolf, so the fight is on film.
            TickFoes();
            if (_clip.ContainsKey("close") && _foe != null)
            {
                Vector3 toFoe = Vector3.ProjectOnPlane(_foe.transform.position - _motor.transform.position, Vector3.up).normalized;
                Vector3 near = _foe.transform.position - toFoe * F("close");
                near.y = _world.GroundHeight(near.x, near.z) + 0.1f;
                _motor.Teleport(near, Quaternion.LookRotation(toFoe));
            }

            // pickup=Name: stands by the nearest world pickup with that in its name (the herbs) and films it.
            if (_clip.ContainsKey("pickup"))
            {
                Component nearest = null;
                foreach (var item in FindObjectsByType<NAV.Gameplay.Items.ItemPickup>(FindObjectsSortMode.None))
                {
                    if (item.name.Contains(S("pickup")) && (nearest == null
                        || (item.transform.position - _motor.transform.position).sqrMagnitude < (nearest.transform.position - _motor.transform.position).sqrMagnitude))
                    {
                        nearest = item;
                    }
                }

                if (nearest != null)
                {
                    _focusPoint = nearest.transform.position;
                    _hasFocus = true;
                }

                EditorPrefs.SetString("navcap.log", EditorPrefs.GetString("navcap.log", string.Empty) + "pickup " + (nearest != null ? nearest.name : "none") + "\n");
            }

            var log = "stage " + S("stage") + ":";
            if (NpcManager.Instance != null)
            {
                foreach (NpcActor actor in NpcManager.Instance.Residents)
                {
                    log += $" {actor.Definition.Id}@{actor.transform.position:F0}";
                }
            }

            EditorPrefs.SetString("navcap.log", EditorPrefs.GetString("navcap.log", string.Empty) + log + $" player {_motor.transform.position:F0}\n");
        }

        /// <summary>stage=herbalist: the hero keeps turning on the nearest living wolf.</summary>
        private void TickFoes()
        {
            if (S("stage") != "herbalist" || (_foe != null && _foe.IsAlive))
            {
                return;
            }

            float best = float.MaxValue;
            _foe = null;
            foreach (Creature creature in FindObjectsByType<Creature>(FindObjectsSortMode.None))
            {
                float distance = (creature.transform.position - _motor.transform.position).sqrMagnitude;
                if (creature.IsAlive && creature.name.Contains("Wolf") && distance < best && distance < 900f)
                {
                    best = distance;
                    _foe = creature;
                }
            }
        }
    }
}
#endif
