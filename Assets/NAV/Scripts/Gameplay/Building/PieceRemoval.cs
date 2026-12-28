using NAV.Gameplay.Items;
using UnityEngine;

namespace NAV.Gameplay.Building
{
    /// <summary>
    /// Takes a placed piece out of the world - demolished with the hammer or broken by an enemy. Its
    /// whole cost drops as pickups where it stood (same as a felled tree's yield), and whatever it held
    /// (a chest, a station's ore and fuel) spills out.
    /// </summary>
    public static class PieceRemoval
    {
        public const float DefaultScatterForce = 1.5f;
        public const float DefaultUpwardForce = 2f;

        public static void Remove(BuildingPiece piece, float scatterForce = DefaultScatterForce, float upwardForce = DefaultUpwardForce)
        {
            piece.RaiseRemoving();
            Collider pieceCollider = piece.GetComponentInChildren<Collider>();
            Bounds bounds = pieceCollider != null ? pieceCollider.bounds : new Bounds(piece.transform.position, Vector3.one);
            // Deactivate first: Destroy only happens at the end of the frame, and the drops
            // spawned inside the still-solid piece would be shoved out by depenetration.
            piece.gameObject.SetActive(false);
            Object.Destroy(piece.gameObject);

            float scatter = Mathf.Clamp(Mathf.Min(bounds.extents.x, bounds.extents.z), 0.3f, 1.2f);
            DropCost(piece.Definition, bounds.center, scatter, scatterForce, upwardForce);

            // Children included, inactive included - the piece was just deactivated above.
            var storage = piece.GetComponentInChildren<NAV.Gameplay.Inventory.IStoredContents>(true);
            storage?.DropContents(bounds.center, scatter, scatterForce, upwardForce);
        }

        /// <summary>One stack per ingredient, thrown out from the middle.</summary>
        private static void DropCost(BuildingPieceDefinition definition, Vector3 centre, float scatter, float scatterForce, float upwardForce)
        {
            foreach (NAV.Gameplay.Crafting.RecipeIngredient ingredient in definition.Cost)
            {
                if (ingredient.Item == null || ingredient.Amount <= 0)
                {
                    continue;
                }

                Vector2 offset = Random.insideUnitCircle * scatter;
                Vector3 outward = new Vector3(offset.x, 0f, offset.y);
                Vector3 impulse = (outward.sqrMagnitude > 0.0001f ? outward.normalized : Vector3.forward) * scatterForce
                    + Vector3.up * upwardForce;
                ItemPickup.SpawnInWorld(ingredient.Item, ingredient.Amount, centre + outward, Quaternion.identity, impulse);
            }
        }
    }
}
