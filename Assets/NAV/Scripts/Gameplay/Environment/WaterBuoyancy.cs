using UnityEngine;

namespace NAV.Gameplay.Environment
{
    /// <summary>
    /// Makes a Rigidbody behave in water (any WaterBody - the sea with its waves): the part of it
    /// under the surface is pushed up (Archimedes: weight of the displaced water), and water drag
    /// slows it. Density is relative to water: below 1 it floats and bobs on the waves (wood, a
    /// felled trunk), above 1 it sinks - slowly, not like a stone through air.
    /// The body is treated as a box the height of its colliders' bounds - enough for loose items
    /// and logs. Sleeps on its own when out of the water.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class WaterBuoyancy : MonoBehaviour
    {
        [Tooltip("Relative to water: < 1 floats (wood 0.5-0.8), > 1 sinks (stone 2.5, metal 7).")]
        [SerializeField, Min(0.05f)] private float _density = 0.6f;
        [Tooltip("Drag (1/s) on movement while in water.")]
        [SerializeField, Min(0f)] private float _waterDrag = 1.5f;
        [SerializeField, Min(0f)] private float _waterAngularDrag = 1f;

        private Rigidbody _body;
        private Collider[] _colliders;

        // Every pickup in the loaded world has one (1300 in the woods), nearly all of them lying still: one loop goes through
        // them, and those at rest are looked at every RestSteps-th physics step (a wave can still reach and wake them).
        private const int RestSteps = 16;
        private static readonly System.Collections.Generic.List<WaterBuoyancy> All = new();
        private static Driver _driver;
        private int _index = -1;

        private sealed class Driver : MonoBehaviour
        {
            private int _step;

            private void FixedUpdate()
            {
                _step = (_step + 1) % RestSteps;
                for (int i = All.Count - 1; i >= 0; i--)
                {
                    WaterBuoyancy one = All[i];
                    if ((i + _step) % RestSteps == 0 || !one._body.IsSleeping())
                    {
                        one.Step();
                    }
                }
            }
        }

        private void OnEnable()
        {
            if (_driver == null)
            {
                _driver = new GameObject("Water Buoyancy") { hideFlags = HideFlags.HideInHierarchy }.AddComponent<Driver>();
            }

            _index = All.Count;
            All.Add(this);
        }

        private void OnDisable()
        {
            if (_index < 0)
            {
                return;
            }

            // The last one takes the freed place.
            WaterBuoyancy last = All[All.Count - 1];
            All[_index] = last;
            last._index = _index;
            All.RemoveAt(All.Count - 1);
            _index = -1;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            All.Clear();
            _driver = null;
        }

        public float Density
        {
            get => _density;
            set => _density = Mathf.Max(0.05f, value);
        }

        /// <summary>True when part of the body was under water in the last physics step.</summary>
        public bool InWater { get; private set; }

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _colliders = GetComponentsInChildren<Collider>();
        }

        private void Step()
        {
            InWater = false;
            if (_body.isKinematic || !TryGetBounds(out Bounds bounds))
            {
                return;
            }

            Vector3 centre = bounds.center;
            if (!WaterBody.TryGetSurface(centre, out float surface) || bounds.min.y >= surface)
            {
                return;
            }

            float height = Mathf.Max(0.05f, bounds.size.y);
            float submerged = Mathf.Clamp01((surface - bounds.min.y) / height);
            InWater = true;

            // Up by the displaced water's weight, relative to the body's own weight.
            float lift = -Physics.gravity.y * submerged / _density;
            _body.AddForce(Vector3.up * lift, ForceMode.Acceleration);
            _body.AddForce(-_body.linearVelocity * (_waterDrag * submerged), ForceMode.Acceleration);
            _body.AddTorque(-_body.angularVelocity * (_waterAngularDrag * submerged), ForceMode.Acceleration);
        }

        private bool TryGetBounds(out Bounds bounds)
        {
            bounds = default;
            bool found = false;
            foreach (Collider collider in _colliders)
            {
                if (collider == null || !collider.enabled || collider.isTrigger)
                {
                    continue;
                }

                if (found)
                {
                    bounds.Encapsulate(collider.bounds);
                }
                else
                {
                    bounds = collider.bounds;
                    found = true;
                }
            }

            return found;
        }
    }
}
