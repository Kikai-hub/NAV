using System.Collections.Generic;
using UnityEngine;

namespace NAV.Gameplay.Building
{
    /// <summary>
    /// Marker on a placed building piece in the world: which definition it was built from (for
    /// saving, snapping and demolish refunds) and its snap points. Demolishing is the hammer's
    /// job - PlayerBuilding's Demolish tool (picked in the build menu) removes the piece the
    /// player aims at and drops its cost as pickups. It used to be an IInteractable demolished by E
    /// with no refund (Building increment 1); that was removed 2026-10-18 so a stray E press
    /// can't knock a wall down and E reaches the piece's own interactables (workbench,
    /// campfire) instead.
    ///
    /// Health (2026-12-28, B1): enemies' blows wear a piece down (TakeBlow) until it breaks, the
    /// hammer's Repair tool mends it. Deliberately not an IDamageable: creatures hunt anything that
    /// is one, and hitting a wall would count as fighting. Saved as damage taken, so 0 (every save
    /// from before) is an intact piece.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class BuildingPiece : MonoBehaviour
    {
        /// <summary>Every currently-placed (Configure()d) piece in the scene, for
        /// PlayerBuilding's snap search and demolish targeting. Ghost previews never call
        /// Configure, so they never appear here. A List, not a per-frame FindObjectsByType scan -
        /// registration is cheap (Configure/OnDisable), and the number of placed pieces is what
        /// actually matters for the snap search cost, not how it's gathered.</summary>
        public static readonly List<BuildingPiece> AllPieces = new();

        /// <summary>Goes up whenever a piece is built or removed anywhere (StructureSystem's cache).</summary>
        public static int Version { get; private set; }

        [SerializeField] private BuildingPieceDefinition _definition;

        private BuildingSnapPoint[] _snapPoints;
        private float _damage;

        /// <summary>A blow landed on a piece, at this point (also the one that breaks it).</summary>
        public static event System.Action<BuildingPiece, Vector3> AnyDamaged;

        /// <summary>A piece is about to break (still standing).</summary>
        public static event System.Action<BuildingPiece> AnyBroken;

        /// <summary>A piece is about to go, demolished or broken (still standing) - StructureCollapse.</summary>
        public static event System.Action<BuildingPiece> AnyRemoving;

        /// <summary>A damaged piece was mended.</summary>
        public static event System.Action<BuildingPiece> AnyRepaired;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetEvents()
        {
            AnyDamaged = null;
            AnyBroken = null;
            AnyRemoving = null;
            AnyRepaired = null;
        }

        public BuildingPieceDefinition Definition => _definition;
        public IReadOnlyList<BuildingSnapPoint> SnapPoints => _snapPoints;

        /// <summary>Which piece this is across the network (multiplayer: who built it + a count);
        /// 0 for a piece no network session knows. Runtime only.</summary>
        public long NetworkId { get; set; }

        /// <summary>True for a real placed piece (not a ghost preview).</summary>
        public bool IsPlaced => _definition != null && AllPieces.Contains(this);

        public float MaxHealth => _definition != null ? _definition.MaxHealth : 0f;
        public bool CanBeDamaged => MaxHealth > 0f;
        public bool IsDamaged => CanBeDamaged && _damage > 0f;
        public float Health => Mathf.Max(0f, MaxHealth - _damage);
        /// <summary>0..1; 1 for a piece that can't be damaged.</summary>
        public float HealthShare => CanBeDamaged ? Health / MaxHealth : 1f;

        /// <summary>Damage taken so far, for the save (0 = intact).</summary>
        public float DamageTaken => IsDamaged ? _damage : 0f;

        /// <summary>An enemy's blow. At no health left it breaks: its materials and contents drop.</summary>
        public void TakeBlow(float amount, Vector3 point)
        {
            if (amount <= 0f || !IsPlaced || !CanBeDamaged)
            {
                return;
            }

            _damage += amount;
            AnyDamaged?.Invoke(this, point);
            if (_damage >= MaxHealth)
            {
                Debug.Log($"{name} broke.", this);
                AnyBroken?.Invoke(this);
                PieceRemoval.Remove(this);
                return;
            }

            PieceTint.Apply(this);
        }

        internal void RaiseRemoving() => AnyRemoving?.Invoke(this);

        /// <summary>Nothing holds it up any more: it comes down, whatever its health.</summary>
        public void Collapse()
        {
            if (IsPlaced)
            {
                AnyBroken?.Invoke(this);
                PieceRemoval.Remove(this);
            }
        }

        /// <summary>Rain: loses this share of its full health, but not below leastShare. No blow - nobody hears it.</summary>
        public void Wear(float share, float leastShare)
        {
            if (!IsPlaced || !CanBeDamaged || HealthShare <= leastShare)
            {
                return;
            }

            _damage = Mathf.Min(_damage + MaxHealth * share, MaxHealth * (1f - leastShare));
            PieceTint.Apply(this);
        }

        /// <summary>Back to full health. False if there was nothing to mend.</summary>
        public bool Repair()
        {
            if (!IsDamaged)
            {
                return false;
            }

            _damage = 0f;
            PieceTint.Apply(this);
            AnyRepaired?.Invoke(this);
            return true;
        }

        /// <summary>From a save. Never enough to break it, whatever its health has become since.</summary>
        public void RestoreDamage(float damage)
        {
            _damage = Mathf.Clamp(damage, 0f, MaxHealth * 0.99f);
            if (IsDamaged)
            {
                PieceTint.Apply(this);
            }
        }

        private void Awake()
        {
            _snapPoints = GetComponentsInChildren<BuildingSnapPoint>();
        }

        private void OnEnable()
        {
            TryRegister();
        }

        private void OnDisable()
        {
            if (AllPieces.Remove(this))
            {
                Version++;
            }

            NAV.Core.GrassBlockers.Remove(transform);
        }

        /// <summary>Assigned at runtime when PlayerBuilding instantiates this piece. Also
        /// registers it - OnEnable already ran (with no Definition yet) by the time Instantiate
        /// returns, so registration has to happen here too, not just in OnEnable.</summary>
        public void Configure(BuildingPieceDefinition definition)
        {
            _definition = definition;
            TryRegister();
        }

        private void TryRegister()
        {
            if (_definition != null && !AllPieces.Contains(this))
            {
                AllPieces.Add(this);
                Version++;
                NAV.Core.GrassBlockers.Add(transform);
            }
        }
    }
}
