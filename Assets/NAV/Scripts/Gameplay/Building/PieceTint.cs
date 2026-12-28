using System.Collections.Generic;
using UnityEngine;

namespace NAV.Gameplay.Building
{
    /// <summary>
    /// The colour laid over a placed piece: the highlight of the hammer's tool aimed at it, or - with
    /// none - the wear of a damaged piece, darker the less of its health is left. The only place that
    /// writes property blocks on pieces, so the two don't wipe each other out. An intact piece carries
    /// no block at all (a block takes a renderer out of the SRP batcher).
    /// </summary>
    public static class PieceTint
    {
        private const float WornShare = 0.75f;
        private const float BrokenShare = 0.25f;
        private static readonly Color Worn = new(0.72f, 0.66f, 0.6f, 1f);
        private static readonly Color Broken = new(0.45f, 0.38f, 0.34f, 1f);

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorId = Shader.PropertyToID("_Color");
        private static readonly List<Material> Materials = new();
        private static MaterialPropertyBlock _block;

        /// <summary>Colours the piece: highlight if given, else by its wear (nothing when intact).</summary>
        public static void Apply(BuildingPiece piece, Color? highlight = null)
        {
            _block ??= new MaterialPropertyBlock();
            Color? wear = piece.HealthShare > WornShare ? null : piece.HealthShare > BrokenShare ? Worn : Broken;
            foreach (Renderer renderer in piece.GetComponentsInChildren<Renderer>())
            {
                if (renderer is ParticleSystemRenderer)
                {
                    continue; // the fire keeps its colour
                }

                renderer.GetSharedMaterials(Materials);
                for (int i = 0; i < Materials.Count; i++)
                {
                    if ((highlight == null && wear == null) || Materials[i] == null)
                    {
                        renderer.SetPropertyBlock(null, i);
                        continue;
                    }

                    Color own = Materials[i].HasProperty(BaseColorId) ? Materials[i].GetColor(BaseColorId) : Color.white;
                    Color colour = highlight ?? own * wear.Value;
                    _block.Clear();
                    _block.SetColor(BaseColorId, colour);
                    _block.SetColor(LegacyColorId, colour);
                    renderer.SetPropertyBlock(_block, i);
                }
            }
        }
    }
}
