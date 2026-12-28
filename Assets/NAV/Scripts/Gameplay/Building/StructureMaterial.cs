using UnityEngine;

namespace NAV.Gameplay.Building
{
    /// <summary>
    /// How strong what a piece is built of is (B2): support starts at Max Support on the ground and is lost
    /// with every metre away from it - less going up than going sideways. A piece with less than Min Support
    /// can't stand. Spruce, oak and bog oak each have one; a piece without a material (furniture, stations)
    /// takes no part.
    /// </summary>
    [CreateAssetMenu(fileName = "StructureMaterial", menuName = "NAV/Building/Structure Material")]
    public class StructureMaterial : ScriptableObject
    {
        [Tooltip("Support of a piece that stands on the ground - and the most any piece of this can have.")]
        [SerializeField, Min(1f)] private float _maxSupport = 100f;
        [Tooltip("With less than this a piece can't stand.")]
        [SerializeField, Min(0f)] private float _minSupport = 10f;
        [Tooltip("Share of the support lost per metre sideways.")]
        [SerializeField, Range(0f, 1f)] private float _lossSideways = 0.2f;
        [Tooltip("Share of the support lost per metre straight up.")]
        [SerializeField, Range(0f, 1f)] private float _lossUpwards = 0.14f;

        public StructureStrength Strength => new(_maxSupport, _minSupport, _lossSideways, _lossUpwards);
    }
}
