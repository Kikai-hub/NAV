using UnityEngine;

namespace NAV.Presentation.Camera
{
    /// <summary>
    /// A menu animal's idle: started somewhere in its loop (so the herd doesn't breathe in step), and the body set
    /// down on the ground - the creature prefabs hang a little above their root, which the game's CreatureAnimator
    /// corrects and the menu has to as well (developer, 2026-12-20: "олени летают").
    /// </summary>
    public class MenuIdleOffset : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float _offset;
        [Tooltip("0 = hold that pose - stand and watch.")]
        [SerializeField, Min(0f)] private float _speed = 1f;
        [Tooltip("Set the feet on the terrain (off for a body placed by hand - Leshy behind his hill).")]
        [SerializeField] private bool _onGround = true;
        [SerializeField] private float _sink = 0.04f;
        [Tooltip("Stand in the model's rest pose instead of the idle clip (the deer: its idle draws the legs up).")]
        [SerializeField] private bool _restPose;

        private static readonly string[] Feet = { "foot.L", "foot.R", "front_foot.L", "front_foot.R" };

        private void Awake()
        {
            // Before it ever writes a pose, so the bones stay as modelled.
            if (_restPose && TryGetComponent(out Animator animator))
            {
                animator.enabled = false;
            }
        }

        private void Start()
        {
            if (!_restPose && TryGetComponent(out Animator animator) && animator.runtimeAnimatorController != null)
            {
                animator.speed = _speed;
                animator.Play(0, 0, _offset);
                animator.Update(0f);
            }

            if (_onGround)
            {
                SetDown();
            }
        }

        private void SetDown()
        {
            float lowest = float.MaxValue;
            // Per leg: the deer's hooves aren't level with each other (the mesh), so it stands on the highest
            // of them and the others go a few centimetres into the grass - none hangs in the air.
            var legs = new Transform[Feet.Length];
            var legLow = new float[Feet.Length];
            foreach (Transform bone in GetComponentsInChildren<Transform>())
            {
                int i = System.Array.IndexOf(Feet, bone.name);
                if (i >= 0)
                {
                    legs[i] = bone;
                    legLow[i] = float.MaxValue;
                }
            }

            var mesh = new Mesh();
            foreach (SkinnedMeshRenderer skin in GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                skin.BakeMesh(mesh, true);
                Matrix4x4 world = Matrix4x4.TRS(skin.transform.position, skin.transform.rotation, Vector3.one);
                Vector3[] vertices = mesh.vertices;
                BoneWeight[] weights = skin.sharedMesh.boneWeights;
                Transform[] bones = skin.bones;
                for (int v = 0; v < vertices.Length; v++)
                {
                    float y = world.MultiplyPoint3x4(vertices[v]).y;
                    lowest = Mathf.Min(lowest, y);
                    Transform bone = v < weights.Length ? bones[weights[v].boneIndex0] : null;
                    for (int i = 0; bone != null && i < legs.Length; i++)
                    {
                        if (legs[i] != null && bone.IsChildOf(legs[i]))
                        {
                            legLow[i] = Mathf.Min(legLow[i], y);
                        }
                    }
                }
            }

            Destroy(mesh);
            for (int i = 0; i < legs.Length; i++)
            {
                if (legs[i] != null && legLow[i] < float.MaxValue)
                {
                    lowest = Mathf.Max(lowest, legLow[i]);
                }
            }

            Terrain terrain = Terrain.activeTerrain;
            if (lowest == float.MaxValue || terrain == null)
            {
                return;
            }

            float ground = terrain.SampleHeight(transform.position) + terrain.transform.position.y;
            transform.position += Vector3.up * (ground - _sink - lowest);
        }
    }
}
