using System;
using System.Collections.Generic;
using NAV.Core.Save;
using NAV.Gameplay.Building;
using NAV.Gameplay.Crafting;
using NAV.Gameplay.Items;
using UnityEngine;

namespace NAV.Gameplay.Settlements.Housing
{
    /// <summary>
    /// A house the carpenter can build (VILLAGE_PLAN V7): its pieces in build order (foundation, walls,
    /// roof, door, bed...), each by piece id with its place relative to the house plot's post (the post
    /// stands at the origin, facing +Z). Data, not an item. NAV > Settlement > Capture Blueprint From
    /// Selection makes one from a house built in the game.
    /// </summary>
    [CreateAssetMenu(fileName = "Blueprint", menuName = "NAV/Settlement/House Blueprint")]
    public class HouseBlueprint : ScriptableObject
    {
        [Serializable]
        public class Piece
        {
            public string PieceId;
            public Vector3 Position;
            public Quaternion Rotation = Quaternion.identity;
        }

        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField] private List<Piece> _pieces = new();

        public string Id => string.IsNullOrEmpty(_id) ? name : _id;
        public string DisplayName => NAV.Core.Localization.Loc.T(string.IsNullOrEmpty(_displayName) ? Id : _displayName);
        public IReadOnlyList<Piece> Pieces => _pieces;

        public void Set(string id, string displayName, IEnumerable<Piece> pieces)
        {
            _id = id;
            _displayName = displayName;
            _pieces = new List<Piece>(pieces);
        }

        /// <summary>Where piece i stands for a plot post at this position and yaw.</summary>
        public void WorldPose(int index, Vector3 origin, float yaw, out Vector3 position, out Quaternion rotation)
        {
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            position = origin + turn * _pieces[index].Position;
            rotation = turn * _pieces[index].Rotation;
        }

        /// <summary>The whole house's materials (each piece's cost summed).</summary>
        public Dictionary<ItemDefinition, int> TotalCost(BuildingPieceDatabase database)
        {
            var total = new Dictionary<ItemDefinition, int>();
            foreach (Piece piece in _pieces)
            {
                BuildingPieceDefinition definition = database != null ? database.Get(piece.PieceId) : null;
                if (definition == null)
                {
                    continue;
                }

                foreach (RecipeIngredient ingredient in definition.Cost)
                {
                    if (ingredient.Item != null)
                    {
                        total.TryGetValue(ingredient.Item, out int amount);
                        total[ingredient.Item] = amount + ingredient.Amount;
                    }
                }
            }

            return total;
        }
    }
}
