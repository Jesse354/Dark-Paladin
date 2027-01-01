using UnityEngine;
using UnityEngine.AI;

namespace ClankerStudios.DarkPaladin.AI
{
    /// <summary>
    /// Movement wrapper. Uses NavMeshAgent when one is present and on a NavMesh; otherwise falls back to
    /// straight-line transform movement (graybox / missing NavMesh). No allocations.
    /// </summary>
    public sealed class EnemyMover
    {
        readonly Transform tr;
        readonly NavMeshAgent agent;
        Vector3 fallbackTarget;
        bool hasFallbackTarget;
        float fallbackSpeed;

        public bool UsingNavMesh { get { return agent != null && agent.enabled && agent.isOnNavMesh; } }
        public Vector3 Position { get { return tr.position; } }

        public EnemyMover(Transform transform, NavMeshAgent navAgent)
        {
            tr = transform;
            agent = navAgent;
        }

        public void Configure(float speed, float acceleration, float turnSpeedDeg)
        {
            fallbackSpeed = speed;
            if (agent != null && agent.enabled)
            {
                agent.speed = speed;
                agent.acceleration = acceleration;
                agent.angularSpeed = turnSpeedDeg;
                agent.updateRotation = false; // brain controls facing
            }
        }

        public void MoveTo(Vector3 destination, float stopDistance)
        {
            if (UsingNavMesh)
            {
                agent.isStopped = false;
                agent.stoppingDistance = stopDistance;
                agent.SetDestination(destination);
            }
            else
            {
                fallbackTarget = destination;
                hasFallbackTarget = true;
                fallbackStop = stopDistance;
            }
        }
        float fallbackStop;

        public void Stop()
        {
            if (UsingNavMesh) { agent.isStopped = true; agent.ResetPath(); }
            hasFallbackTarget = false;
        }

        public bool ReachedDestination(float tolerance)
        {
            if (UsingNavMesh)
            {
                if (agent.pathPending) return false;
                return agent.remainingDistance <= Mathf.Max(tolerance, agent.stoppingDistance);
            }
            if (!hasFallbackTarget) return true;
            Vector3 d = fallbackTarget - tr.position; d.y = 0f;
            return d.magnitude <= Mathf.Max(tolerance, fallbackStop);
        }

        /// <summary>Tick fallback movement. NavMeshAgent moves itself.</summary>
        public void Tick(float dt)
        {
            if (UsingNavMesh || !hasFallbackTarget) return;
            Vector3 d = fallbackTarget - tr.position; d.y = 0f;
            float dist = d.magnitude;
            if (dist <= fallbackStop) { hasFallbackTarget = false; return; }
            float step = Mathf.Min(dist - fallbackStop, fallbackSpeed * dt);
            tr.position = tr.position + d / dist * step;
        }

        public void SetEnabled(bool enabled)
        {
            if (agent != null) agent.enabled = enabled;
        }

        /// <summary>Teleport (checkpoint reset). Uses NavMeshAgent.Warp when on a NavMesh.</summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            Stop();
            if (UsingNavMesh) agent.Warp(position);
            else tr.position = position;
            tr.rotation = rotation;
            hasFallbackTarget = false;
        }
    }
}
