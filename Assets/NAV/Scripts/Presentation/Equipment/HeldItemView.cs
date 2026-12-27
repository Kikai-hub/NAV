using UnityEngine;
using NAV.Gameplay.Combat;
using NAV.Gameplay.Equipment;
using NAV.Gameplay.Items;

namespace NAV.Presentation.Equipment
{
    /// <summary>
    /// Shows the main-hand item in the character's hand: whenever PlayerEquipment changes, the
    /// held item's HeldPrefab is spawned under the hand socket (the rig's B-handProp.R bone -
    /// the attack animations are authored for props attached there at zero offset) and the
    /// previous one is removed. Purely visual - observes PlayerEquipment, owns no state, and
    /// strips colliders/rigidbodies from the spawned model so it can never block the aim rays
    /// PlayerCombat/PlayerInteractor cast or push the character around.
    ///
    /// Also PlayerCombat's IMeleeHitboxSource. Striking surfaces: the held model's MeleeHitbox
    /// capsule, plus a sphere around every free fist - both fists with empty hands (or a held
    /// item without a hitbox, e.g. the hammer), the right fist while a shield is in the left
    /// hand (its combo has a right punch). Strike timing comes from the attack animation's
    /// HitActive curve (an Animator float, baked by the combat layer setup), so each attack
    /// variant hits exactly during its own swing. During a swing PlayerAnimator plays the frame's
    /// animation in small steps and records a sample after each (RecordSample).
    /// </summary>
    public class HeldItemView : MonoBehaviour, IMeleeHitboxSource
    {
        private static readonly int HitActiveHash = Animator.StringToHash("HitActive");

        [Tooltip("What the character holds: the player's PlayerEquipment, or a network avatar's mirror (any IEquipmentView).")]
        [SerializeField] private MonoBehaviour _equipment;
        [Tooltip("Bone the held model is parented to - B-handProp.R on the Kevin Iglesias rig.")]
        [SerializeField] private Transform _handSocket;
        [Tooltip("Bone for items held in the left hand (ItemDefinition.HeldInLeftHand - shields) - B-handProp.L.")]
        [SerializeField] private Transform _leftHandSocket;
        [Tooltip("Radius of the fist hit spheres around the hand sockets.")]
        [SerializeField, Min(0.01f)] private float _fistRadius = 0.15f;

        private IEquipmentView _view;
        private GameObject _heldInstance;
        private MeleeHitbox _heldHitbox;
        private ItemDefinition _shownItem;
        private Animator _animator;
        private bool _hasHitActive;

        /// <summary>Most samples a frame can hold.</summary>
        public const int MaxSamples = 10;
        // The weapon, or both fists.
        private const int MaxCapsules = 2;

        private readonly MeleeCapsule[][] _samples = new MeleeCapsule[MaxSamples][];
        private readonly int[] _sampleSizes = new int[MaxSamples];
        private readonly bool[] _sampleStriking = new bool[MaxSamples];
        private int _sampleCount;
        private int _sampleFrame = -1;

        // Nothing recorded this frame (no swing stepping): the pose as it is now is the one sample.
        private bool HasSamples => _sampleFrame == Time.frameCount && _sampleCount > 0;

        public bool HasStrikeTiming => _hasHitActive;

        public int SampleCount => HasSamples ? _sampleCount : 1;

        public bool IsStrikingAt(int sample) => HasSamples ? _sampleStriking[sample] : IsStrikingNow;

        private bool IsStrikingNow => _hasHitActive && _animator.GetFloat(HitActiveHash) > 0.5f;

        public int GetHitCapsules(int sample, MeleeCapsule[] buffer)
        {
            if (!HasSamples)
            {
                return ReadCapsules(buffer);
            }

            int count = Mathf.Min(_sampleSizes[sample], buffer.Length);
            System.Array.Copy(_samples[sample], buffer, count);
            return count;
        }

        /// <summary>Keeps the pose the body is in at this moment as the frame's next sample.</summary>
        public void RecordSample()
        {
            if (_sampleFrame != Time.frameCount)
            {
                _sampleFrame = Time.frameCount;
                _sampleCount = 0;
            }

            if (_sampleCount >= MaxSamples)
            {
                return;
            }

            MeleeCapsule[] into = _samples[_sampleCount] ??= new MeleeCapsule[MaxCapsules];
            _sampleSizes[_sampleCount] = ReadCapsules(into);
            _sampleStriking[_sampleCount] = IsStrikingNow;
            _sampleCount++;
        }

        private int ReadCapsules(MeleeCapsule[] buffer)
        {
            int count = 0;
            if (_heldHitbox != null && count < buffer.Length)
            {
                _heldHitbox.GetWorldCapsule(out Vector3 start, out Vector3 end, out float radius);
                buffer[count++] = new MeleeCapsule(start, end, radius);
            }

            bool weaponInRight = _heldHitbox != null && _shownItem != null && !_shownItem.HeldInLeftHand;
            bool weaponInLeft = _heldHitbox != null && _shownItem != null && _shownItem.HeldInLeftHand;
            if (!weaponInRight && _handSocket != null && count < buffer.Length)
            {
                buffer[count++] = new MeleeCapsule(_handSocket.position, _handSocket.position, _fistRadius);
            }

            if (!weaponInLeft && !weaponInRight && _leftHandSocket != null && count < buffer.Length)
            {
                buffer[count++] = new MeleeCapsule(_leftHandSocket.position, _leftHandSocket.position, _fistRadius);
            }

            return count;
        }

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            if (_animator != null)
            {
                foreach (AnimatorControllerParameter parameter in _animator.parameters)
                {
                    _hasHitActive |= parameter.nameHash == HitActiveHash;
                }
            }

            _view = _equipment as IEquipmentView;
            if (_view == null || _handSocket == null)
            {
                Debug.LogError($"{nameof(HeldItemView)} on '{name}' is missing a required reference (Equipment - an IEquipmentView / Hand Socket).", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (_view != null)
            {
                _view.Changed += Refresh;
                Refresh();
            }
        }

        private void OnDisable()
        {
            if (_view != null)
            {
                _view.Changed -= Refresh;
            }
        }

        private void Refresh()
        {
            ItemDefinition item = _view.MainHand;
            if (item == _shownItem && (_heldInstance != null || item == null || item.HeldPrefab == null))
            {
                return;
            }

            if (_heldInstance != null)
            {
                Destroy(_heldInstance);
                _heldInstance = null;
                _heldHitbox = null;
            }

            _shownItem = item;
            if (item == null || item.HeldPrefab == null)
            {
                return;
            }

            Transform socket = item.HeldInLeftHand && _leftHandSocket != null ? _leftHandSocket : _handSocket;
            _heldInstance = Instantiate(item.HeldPrefab, socket, false);
            _heldInstance.name = item.HeldPrefab.name;
            foreach (Collider collider in _heldInstance.GetComponentsInChildren<Collider>(true))
            {
                Destroy(collider);
            }

            foreach (Rigidbody body in _heldInstance.GetComponentsInChildren<Rigidbody>(true))
            {
                Destroy(body);
            }

            _heldHitbox = _heldInstance.GetComponentInChildren<MeleeHitbox>();
        }
    }
}
