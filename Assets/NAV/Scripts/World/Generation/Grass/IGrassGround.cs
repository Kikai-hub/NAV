using System.Collections.Generic;
using UnityEngine;

namespace NAV.World.Generation.Grass
{
    /// <summary>The ground the GPU grass grows on: the generated world, or the main menu's small terrain.</summary>
    public interface IGrassGround
    {
        /// <summary>Grass density 0..1 at a point; below 0 = the ground there isn't ready yet.</summary>
        float GpuGrassAt(float x, float z);

        float GroundHeight(float x, float z);

        bool GroundColorAt(float x, float z, System.Func<TerrainLayer, Color> colourOf, out Color colour);

        bool GroundLayersAt(float x, float z, List<TerrainLayer> layers, List<float> weights);
    }
}
