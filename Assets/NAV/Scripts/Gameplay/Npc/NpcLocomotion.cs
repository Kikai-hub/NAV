using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using NAV.Gameplay.Building;

namespace NAV.Gameplay.Npc
{
    /// <summary>
    /// A resident's legs (VILLAGE_PLAN V4): a NavMeshAgent with walk/run speeds from the
    /// definition, "arrived" checks, and doors - the leaves of doors and gates are left out of the
    /// NavMesh (BuildingDoor, plan 12.1), so the path goes through a shut door and the resident
    /// opens it on the way (BuildingDoor.SetOpen) and closes it again behind them. Speed01 feeds
    /// the animator (NpcAnimator). Off (agent disabled) while the resident is down or asleep in bed.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class NpcLocomotion : MonoBehaviour
    {
        private const float DoorCheckSeconds = 0.25f;
        private const float DoorReach = 1.6f;
        private const float DoorCloseDistance = 3f;
        private const float SampleDistance = 4f;

        private static readonly Collider[] Nearby = new Collider[32];

        private NavMeshAgent _agent;
        private NpcActor _actor;
        private readonly List<BuildingDoor> _openedDoors = new();
        private float _nextDoorCheck;
        private bool _running;

        public NavMeshAgent Agent => _agent;

        /// <summary>0 standing .. ~0.4 walking .. 1 running - for the animator.</summary>
        public float Speed01 { get; private set; }

        public bool IsMoving => IsReady && _agent.hasPath && _agent.remainingDistance > _agent.stoppingDistance + 0.05f;

        /// <summary>The agent is on and on the NavMesh (the NavMesh exists only near the player).</summary>
        public bool IsReady => _agent != null && _agent.enabled && _agent.isOnNavMesh;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _actor = GetComponent<NpcActor>();
            _agent.autoBraking = true;
            _agent.stoppingDistance = 0.4f;
        }

        private void OnDisable()
        {
            CloseOpenedDoors(true);
            Speed01 = 0f;
        }

        /// <summary>Walks (or runs) to a point; false if there is no NavMesh there.</summary>
        public bool MoveTo(Vector3 destination, bool run)
        {
            if (!EnsureOnNavMesh())
            {
                return false;
            }

            _running = run;
            _agent.speed = run ? _actor.Definition.RunSpeed : _actor.Definition.WalkSpeed;
            _agent.isStopped = false;
            if (!NavMesh.SamplePosition(destination, out NavMeshHit hit, SampleDistance, NavMesh.AllAreas))
            {
                return false;
            }

            return _agent.SetDestination(hit.position);
        }

        public void Stop()
        {
            if (IsReady)
            {
                _agent.isStopped = true;
                _agent.ResetPath();
            }
        }

        /// <summary>Close enough (flat distance) to a point.</summary>
        public bool IsAt(Vector3 point, float tolerance)
        {
            Vector3 d = point - transform.position;
            d.y = 0f;
            return d.magnitude <= tolerance;
        }

        /// <summary>Puts the resident at a point at once (on the NavMesh near it if there is one).</summary>
        public void Warp(Vector3 position, Quaternion rotation)
        {
            if (NavMesh.SamplePosition(position, out NavMeshHit hit, SampleDistance, NavMesh.AllAreas))
            {
                position = hit.position;
            }

            if (_agent.enabled)
            {
                _agent.Warp(position);
            }
            else
            {
                transform.position = position;
            }

            transform.rotation = rotation;
        }

        /// <summary>The agent on/off (off while lying in bed or down - the body is placed by hand).</summary>
        public void SetAgentActive(bool active)
        {
            if (_agent.enabled == active)
            {
                return;
            }

            if (active)
            {
                // Re-enabling off the NavMesh fails quietly - put it back on first.
                if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, SampleDistance, NavMesh.AllAreas))
                {
                    transform.position = hit.position;
                }
            }
            else
            {
                CloseOpenedDoors(true);
            }

            _agent.enabled = active;
        }

        public void FaceTowards(Vector3 point, float degreesPerSecond)
        {
            Vector3 flat = point - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f)
            {
                return;
            }

            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(flat), degreesPerSecond * Time.deltaTime);
        }

        private void Update()
        {
            float speed = IsReady ? _agent.velocity.magnitude : 0f;
            float run = _actor != null && _actor.Definition != null ? _actor.Definition.RunSpeed : 4f;
            Speed01 = Mathf.Clamp01(speed / run);

            if (Time.time >= _nextDoorCheck)
            {
                _nextDoorCheck = Time.time + DoorCheckSeconds;
                if (IsMoving)
                {
                    OpenDoorsAhead();
                }

                CloseOpenedDoors(false);
            }
        }

        private bool EnsureOnNavMesh()
        {
            if (_agent == null || !_agent.enabled)
            {
                return false;
            }

            if (_agent.isOnNavMesh)
            {
                return true;
            }

            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, SampleDistance, NavMesh.AllAreas))
            {
                _agent.Warp(hit.position);
            }

            return _agent.isOnNavMesh;
        }

        private void OpenDoorsAhead()
        {
            Vector3 ahead = transform.position + Vector3.up + _agent.velocity.normalized * 0.8f;
            int count = Physics.OverlapSphereNonAlloc(ahead, DoorReach, Nearby, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                BuildingDoor door = Nearby[i].GetComponentInParent<BuildingDoor>();
                if (door != null && !door.IsOpen && door.enabled)
                {
                    door.SetOpen(true);
                    if (!_openedDoors.Contains(door))
                    {
                        _openedDoors.Add(door);
                    }
                }
            }
        }

        private void CloseOpenedDoors(bool all)
        {
            for (int i = _openedDoors.Count - 1; i >= 0; i--)
            {
                BuildingDoor door = _openedDoors[i];
                if (door == null)
                {
                    _openedDoors.RemoveAt(i);
                    continue;
                }

                Vector3 d = door.transform.position - transform.position;
                d.y = 0f;
                if (all || d.magnitude > DoorCloseDistance)
                {
                    door.SetOpen(false);
                    _openedDoors.RemoveAt(i);
                }
            }
        }

        /// <summary>True while running (fleeing).</summary>
        public bool IsRunning => _running && IsMoving;
    }
}
