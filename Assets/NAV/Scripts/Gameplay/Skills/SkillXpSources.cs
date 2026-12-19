using NAV.Gameplay.Bosses;
using NAV.Gameplay.Combat;
using NAV.Gameplay.Items;
using NAV.Gameplay.Player;
using UnityEngine;

namespace NAV.Gameplay.Skills
{
    /// <summary>
    /// Feeds PlayerSkills from what the player does (SKILLS_AND_PERKS_v0.1.md §7.1) - every skill
    /// whose SkillActivity flags match gets the XP, so adding a skill is data only:
    ///   WeaponHit - a weapon hit (melee or arrow, PlayerCombat.HitLanded) on a living target with
    ///     one of the skill's weapon classes: Hit XP, + Kill XP for the killing hit (Boss Kill XP for
    ///     a boss); creatures capped per skill (bosses not), the training dummy x Dummy Factor and
    ///     only below Dummy Max Level;
    ///   Gather - a counted tool hit on a resource needing the skill's tool, + Gather Done XP for a
    ///     felled tree (FallingTree.AnyFelled - not again for its trunk and logs) or a rock/ore node
    ///     mined out (ResourceNode.Depleted);
    ///   Block - a blocked hit (not more than once per Block Min Interval) or a parry;
    ///   Sprint / Sneak / Swim - per second of real movement; Jump - a jump at least Jump Min
    ///     Interval and Jump Min Distance from the last one that counted.
    /// Offline single player: a felled tree / mined node is taken to be this player's.
    /// </summary>
    [RequireComponent(typeof(PlayerSkills))]
    public class SkillXpSources : MonoBehaviour
    {
        private const float MovingSpeed = 0.5f;

        private PlayerSkills _skills;
        private PlayerCombat _combat;
        private PlayerMotor _motor;
        private float _lastBlockXpTime = -100f;
        private float _lastJumpTime = -100f;
        private Vector3 _lastJumpPosition = new(float.MaxValue, 0f, 0f);

        private void Awake()
        {
            _skills = GetComponent<PlayerSkills>();
            _combat = GetComponent<PlayerCombat>();
            _motor = GetComponent<PlayerMotor>();
        }

        private void OnEnable()
        {
            if (_combat != null)
            {
                _combat.HitLanded += HandleHit;
                _combat.DamageReceived += HandleDamageReceived;
            }

            if (_motor != null)
            {
                _motor.Jumped += HandleJumped;
            }

            FallingTree.AnyFelled += HandleFelled;
            ResourceNode.Depleted += HandleDepleted;
        }

        private void OnDisable()
        {
            if (_combat != null)
            {
                _combat.HitLanded -= HandleHit;
                _combat.DamageReceived -= HandleDamageReceived;
            }

            if (_motor != null)
            {
                _motor.Jumped -= HandleJumped;
            }

            FallingTree.AnyFelled -= HandleFelled;
            ResourceNode.Depleted -= HandleDepleted;
        }

        private SkillSettings Settings => _skills.Settings;

        private void HandleHit(MeleeHitInfo hit)
        {
            if (!hit.Counted || hit.Weapon == null || hit.Collider == null)
            {
                return;
            }

            if (hit.IsCombatant)
            {
                HandleWeaponHit(hit);
                return;
            }

            // includeInactive: the blow that empties a node has already switched it off.
            ResourceNode node = hit.Collider.GetComponentInParent<ResourceNode>(true);
            if (node != null && node.Definition != null && node.Definition.RequiredTool != ToolType.None)
            {
                GiveGather(node.Definition.RequiredTool, Settings.GatherHitXp);
            }
        }

        private void HandleWeaponHit(MeleeHitInfo hit)
        {
            var target = hit.Collider.GetComponentInParent<IDamageable>(true) as Component;
            bool boss = target != null && target.GetComponentInParent<BossActor>(true) != null;
            bool dummy = target is CombatDummy;
            float xp = Settings.HitXp + (hit.Killed ? (boss ? Settings.BossKillXp : Settings.KillXp) : 0f);
            if (dummy)
            {
                xp *= Settings.DummyFactor;
            }

            foreach (SkillDefinition skill in _skills.Database.Skills)
            {
                if (skill == null || !skill.GrowsFrom(SkillActivity.WeaponHit) || !skill.UsesWeaponClass(hit.Weapon.WeaponClass))
                {
                    continue;
                }

                if (dummy && _skills.GetLevel(skill) >= Settings.DummyMaxLevel)
                {
                    continue;
                }

                _skills.AddXp(skill, xp, target, !boss);
            }
        }

        private void HandleDamageReceived(IncomingHitResult result, float amount)
        {
            float xp;
            if (result == IncomingHitResult.Parried)
            {
                xp = Settings.ParryXp;
            }
            else if (result == IncomingHitResult.Blocked && Time.time - _lastBlockXpTime >= Settings.BlockMinInterval)
            {
                xp = Settings.BlockXp;
                _lastBlockXpTime = Time.time;
            }
            else
            {
                return;
            }

            Give(SkillActivity.Block, xp);
        }

        private void HandleJumped()
        {
            Vector3 here = transform.position;
            if (Time.time - _lastJumpTime < Settings.JumpMinInterval || (here - _lastJumpPosition).sqrMagnitude < Settings.JumpMinDistance * Settings.JumpMinDistance)
            {
                return;
            }

            _lastJumpTime = Time.time;
            _lastJumpPosition = here;
            Give(SkillActivity.Jump, Settings.JumpXp);
        }

        private void HandleFelled(FallingTree tree)
        {
            if (tree != null && tree.FelledByNpc)
            {
                return; // a village woodcutter's tree - his work, not the player's
            }

            GiveGather(ToolType.Axe, Settings.GatherDoneXp);
        }

        private void HandleDepleted(ResourceNode node)
        {
            // Trees count when they fall (HandleFelled) - not again for each trunk and log.
            if (node != null && node.Definition != null && node.Definition.RequiredTool == ToolType.Pickaxe)
            {
                GiveGather(ToolType.Pickaxe, Settings.GatherDoneXp);
            }
        }

        private void Update()
        {
            if (_motor == null || _skills == null || !_skills.enabled)
            {
                return;
            }

            bool moving = _motor.CurrentSpeed > MovingSpeed;
            if (!moving)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (_motor.IsSprinting)
            {
                Give(SkillActivity.Sprint, Settings.SprintXpPerSecond * dt);
            }
            else if (_motor.IsCrouching)
            {
                Give(SkillActivity.Sneak, Settings.SneakXpPerSecond * dt);
            }

            if (_motor.IsSwimming)
            {
                Give(SkillActivity.Swim, Settings.SwimXpPerSecond * dt);
            }
        }

        private void Give(SkillActivity activity, float xp)
        {
            foreach (SkillDefinition skill in _skills.Database.Skills)
            {
                if (skill != null && skill.GrowsFrom(activity))
                {
                    _skills.AddXp(skill, xp);
                }
            }
        }

        private void GiveGather(ToolType tool, float xp)
        {
            foreach (SkillDefinition skill in _skills.Database.Skills)
            {
                if (skill != null && skill.GrowsFrom(SkillActivity.Gather) && skill.GatherTool == tool)
                {
                    _skills.AddXp(skill, xp);
                }
            }
        }
    }
}
