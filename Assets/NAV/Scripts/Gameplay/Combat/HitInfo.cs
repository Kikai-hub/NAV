using NAV.Gameplay.Stats;
using UnityEngine;

namespace NAV.Gameplay.Combat
{
    /// <summary>
    /// Everything the target of a blow needs to know about it: how much, of what kind, who dealt
    /// it, where it landed and which way it pushes. Passed to IDamageable.TakeHit by every weapon,
    /// bite, arrow and trap, so the receiver's rules (block, parry, stagger, resistances) can
    /// depend on the blow instead of a bare number. Not to be confused with MeleeHitInfo, which
    /// tells Presentation about a contact that has already been resolved.
    /// </summary>
    public readonly struct HitInfo
    {
        /// <summary>Damage before the target's own mitigation (block, armour).</summary>
        public readonly float Amount;
        /// <summary>None when the kind isn't known (Untyped).</summary>
        public readonly DamageType DamageType;
        /// <summary>Whose blow it is - the attacker's root, or the trap. Null if nobody's.</summary>
        public readonly Transform Attacker;
        /// <summary>Where it landed, in world space. Meaningful only with HasDirection.</summary>
        public readonly Vector3 Point;
        /// <summary>Horizontal unit vector the blow pushes along, from the attacker to the target;
        /// zero when the blow comes from nowhere in particular.</summary>
        public readonly Vector3 Direction;

        /// <summary>How hard it shakes the target for its damage: damage x this builds up a
        /// creature's stagger. 0 = not at all.</summary>
        public readonly float StaggerPower;

        /// <summary>A raised guard can stop it.</summary>
        public bool CanBeBlocked { get; }
        /// <summary>A dodge can avoid it. Nothing reads it until dodging exists.</summary>
        public bool CanBeDodged { get; }

        public bool HasDirection => Direction != Vector3.zero;

        public HitInfo(float amount, DamageType damageType, Transform attacker, Vector3 point, Vector3 direction, float staggerPower = 1f)
        {
            Amount = amount;
            DamageType = damageType;
            Attacker = attacker;
            Point = point;
            direction.y = 0f;
            Direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.zero;
            StaggerPower = staggerPower;
            CanBeBlocked = true;
            CanBeDodged = true;
        }

        /// <summary>A bare amount with no known attacker, kind or direction - what
        /// IDamageable.TakeDamage(float) turns into.</summary>
        public static HitInfo Untyped(float amount) => new(amount, DamageType.None, null, Vector3.zero, Vector3.zero, 0f);

        public override string ToString()
        {
            string from = Attacker != null ? Attacker.name : "unknown";
            return $"{Amount:0.##} {DamageType} from {from}, direction {Direction:F2}";
        }
    }
}
