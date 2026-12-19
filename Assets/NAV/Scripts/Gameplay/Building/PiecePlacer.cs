using System;
using UnityEngine;

namespace NAV.Gameplay.Building
{
    /// <summary>
    /// Puts a building piece into the world from data (VILLAGE_PLAN V7, 12.2) - exactly what
    /// PlayerBuilding.HandlePlace and SaveManager.ApplyBuildings do (Instantiate + Configure), without
    /// the player's costs, snapping or events (PlayerAnimator listens to the player's PiecePlaced and
    /// would swing the hammer). The carpenter's build site uses it; its own event is VillagePiecePlaced.
    /// </summary>
    public static class PiecePlacer
    {
        /// <summary>A piece was placed by the village (the carpenter), not the player.</summary>
        public static event Action<BuildingPiece> VillagePiecePlaced;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            VillagePiecePlaced = null;
        }

        public static BuildingPiece Place(BuildingPieceDefinition definition, Vector3 position, Quaternion rotation)
        {
            if (definition == null || definition.Prefab == null)
            {
                Debug.LogError($"[PiecePlacer] {(definition != null ? definition.Id : "null")} has no prefab.");
                return null;
            }

            GameObject instance = UnityEngine.Object.Instantiate(definition.Prefab, position, rotation);
            if (!instance.TryGetComponent(out BuildingPiece piece))
            {
                Debug.LogError($"[PiecePlacer] Prefab for '{definition.Id}' has no BuildingPiece.", instance);
                return null;
            }

            piece.Configure(definition);
            VillagePiecePlaced?.Invoke(piece);
            return piece;
        }

        /// <summary>A see-through copy of the piece's look (no colliders, no behaviours) - the build site's
        /// "still to build" pieces. Made inside an inactive holder so none of the copy's scripts ever run.</summary>
        public static GameObject Ghost(BuildingPieceDefinition definition, Vector3 position, Quaternion rotation, Transform parent, Material material)
        {
            var holder = new GameObject("GhostHolder");
            holder.SetActive(false);
            GameObject ghost = UnityEngine.Object.Instantiate(definition.Prefab, position, rotation, holder.transform);
            ghost.name = $"{definition.Prefab.name} (Ghost)";
            // Scripts first (some require a collider or a rigidbody and would block removing it), then the rest.
            // A script another one requires goes after it (the plot post: HousePlot requires BuildingPiece) - so last
            // added first.
            MonoBehaviour[] behaviours = ghost.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = behaviours.Length - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(behaviours[i]);
            }

            foreach (Component component in ghost.GetComponentsInChildren<Component>(true))
            {
                if (component is Collider || component is Rigidbody || component is Light || component is AudioSource
                    || component is UnityEngine.AI.NavMeshObstacle || component is Joint)
                {
                    UnityEngine.Object.DestroyImmediate(component);
                }
            }

            foreach (Renderer renderer in ghost.GetComponentsInChildren<Renderer>(true))
            {
                if (material != null)
                {
                    var materials = new Material[renderer.sharedMaterials.Length];
                    for (int i = 0; i < materials.Length; i++)
                    {
                        materials[i] = material;
                    }

                    renderer.sharedMaterials = materials;
                }

                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            ghost.transform.SetParent(parent, true);
            UnityEngine.Object.Destroy(holder);
            return ghost;
        }
    }
}
