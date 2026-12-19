using UnityEngine;

namespace NAV.World.Generation
{
    /// <summary>
    /// Tells a spawned point of interest which one it is: its kind's id and its index among that
    /// kind - a key that is the same for the same seed, so a POI's state can be saved by it (the
    /// meetings of VILLAGE_PLAN V6). Set by WorldGenerator right after spawning; a POI placed by
    /// hand or by the console keeps Key empty until Configure is called.
    /// </summary>
    public sealed class PoiInstance : MonoBehaviour
    {
        public string KindId { get; private set; }
        public int Index { get; private set; } = -1;

        /// <summary>"Kind:Index", or null when not configured.</summary>
        public string Key => string.IsNullOrEmpty(KindId) ? null : $"{KindId}:{Index}";

        public void Configure(string kindId, int index)
        {
            KindId = kindId;
            Index = index;
        }
    }
}
