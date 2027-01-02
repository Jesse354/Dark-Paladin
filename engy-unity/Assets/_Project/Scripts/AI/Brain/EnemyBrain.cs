using System;
using UnityEngine;
using UnityEngine.AI;
using ClankerStudios.DarkPaladin.Core;
using ClankerStudios.DarkPaladin.Level;
using ClankerStudios.DarkPaladin.Combat;

namespace ClankerStudios.DarkPaladin.AI
{
    public enum EnemyState
    {
        Idle = 0,
        Patrol = 1,
        Alert = 2,
        Investigate = 3,
        Engage = 4,
        Attack = 5,
        Staggered = 6,
        Guarding = 7,
        Dead = 8,
    }

    /// <summary>
    /// Generic data-driven enemy state machine. Behaviour comes from EnemyDefinition + EnemyAttackDefinitions,
    /// so Jesse's enemy types are added as data. Placeholder-only visuals (gizmos, presenter flashes).
    /// Movement is code-driven (NavMeshAgent or straight-line fallback); animations are in-place, no root motion.
    /// Does no health, poise, stagger, guard or weakness math: it reacts to Gamma's poise events and
    /// delivers hits through Gamma's Hurtbox.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Dark Paladin/AI/Enemy Brain")]
    public class EnemyBrain : MonoBehaviour
    {
        [SerializeField] EnemyDefinition definition;
        [SerializeField] EnemyCombatState combat;
        [SerializeField] CombatEventAdapter reactions;
        [SerializeField] TelegraphPresenter presenter;
        [SerializeField] AttackTokenService tokenService;
        [SerializeField] EnemyStrikeDelivery strikeDelivery;
        [Tooltip("Gamma's Hurtbox on this enemy. The brain only sets isBlocking (guard intent); Gamma resolves blocks.")]
        [SerializeField] Hurtbox ownHurtbox;

        [Header("Patrol / spawn inputs (Michael's arena markers)")]
        [Tooltip("Plain waypoint list. Used first if non-empty.")]
        [SerializeField] Transform[] patrolWaypoints;
        [SerializeField] bool patrolLoop = true;
        [Tooltip("Michael's PatrolRoute (ordered waypoint list).")]
        [SerializeField] PatrolRoute patrolRoute;
        [Tooltip("Michael's EnemySpawnZone. Its PatrolRoute is used if no route is set directly.")]
        [SerializeField] EnemySpawnZone spawnZone;

        [Header("Target")]
        [Tooltip("Optional explicit target. Otherwise EnemyRegistry's player target is used.")]
        [SerializeField] Transform targetOverride;

        [Header("Debug")]
        [SerializeField] bool drawGizmos = true;

        [Header("Test arena (optional)")]
        [Tooltip("If set, this enemy stays inside this enemy test arena. Empty for normal enemies.")]
        [SerializeField] Transform testArena;
        [SerializeField] bool testArenaNavigation = true;
        [Tooltip("Stay at the spawn position, e.g. an archer on a ledge. Still turns toward and attacks the target.")]
        [SerializeField] bool holdPosition = false;
        [Tooltip("Ignore colliders belonging to this enemy, the target and other enemies when checking line of sight.")]
        [SerializeField] bool ignoreCharacterSightBlockers = true; // default on: a plain Linecast to the target hits the target's own (and this enemy's) collider, so sight would always fail
        RaycastHit[] sightHits;

        public AttackTokenService TokenService { get { return tokenService; } }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        readonly TelegraphGapTracker gapTracker = new TelegraphGapTracker();
        bool lockOnNotified;
        float debugHitSequence;
        static float debugSequence;
        public bool DebugLockOnNotified { get { return lockOnNotified; } }
        public TelegraphGapTracker DebugGap { get { return gapTracker; } }
        public float DebugGapSequence { get { return debugHitSequence; } }

        void OnDebugHit(Hurtbox hb, HitInfo hit, HitOutcome outcome)
        {
            if (hb == null || hb.TeamId != (int)CombatTeam.Player || hit.Attacker != gameObject) return;
            gapTracker.Contact(Time.time);
            debugHitSequence = ++debugSequence;
        }
#endif

        public float CurrentPhaseTimeLeft
        {
            get
            {
                if (waitingToStart) return Mathf.Max(0f, startDelayTimer);
                return EnemyArenaMath.Remaining(phaseTimer.Phase, phaseTimer.PhaseElapsed,
                    phaseTimer.TelegraphDuration, phaseTimer.ActiveDuration, phaseTimer.RecoveryDuration);
            }
        }
        public bool WaitingToStartAttack { get { return waitingToStart; } }

        public void SetTokenService(AttackTokenService service)
        {
            if (service == null || service == tokenService) return;
            ReleaseToken();
            tokenService = service;
        }

        /// <summary>Apply test-arena settings when spawning an anchored entry.</summary>
        public void ConfigureForTestArena(Transform arena, bool navigation, bool stationary)
        {
            testArena = arena;
            testArenaNavigation = navigation;
            holdPosition = stationary;
            CacheRoute();
            mover.ConfigureTestArena(arena, navigation, stationary);
            mover.RestoreTestNavigation();
        }

        // Cached
        Transform tr;
        EnemyLockOnTarget lockOnTarget;
        NavMeshAgent agent;
        EnemyMover mover;
        Transform[] routeCache;
        bool routeLoop = true;
        Transform cachedTarget;
        IDamageable targetHealth;
        Camera cachedCamera;
        int ownerId;
        System.Random rng;

        // Runtime state
        EnemyState state = EnemyState.Idle;
        float stateTime;
        float perceptionTimer;
        float seenTimer;
        bool targetVisible;
        float lastSeenTime = -999f;
        Vector3 lastKnownPosition;
        bool hasLastKnown;
        int waypointIndex;
        int waypointDir = 1;
        float waitTimer;
        float strafeTimer;
        float strafeSign = 1f;
        float decisionTimer;
        float deathTimer;
        bool inPunish;

        // Attack runtime
        readonly AttackPhaseTimer phaseTimer = new AttackPhaseTimer();
        EnemyAttackDefinition currentAttack;
        float[] cooldownUntil;
        bool holdsToken;
        bool waitingToStart;
        float startDelayTimer;
        float telegraphMultiplier = 1f;
        float extraTelegraph;
        bool hitAppliedThisAttack;
        bool meleeSwingOpen;
        Vector3 areaCenter;
        int pendingAttackIndex = -1;

        // ---- Events ----
        public event Action<EnemyBrain, EnemyState, EnemyState> StateChanged;
        public event Action<EnemyBrain, EnemyAttackDefinition> AttackStarted;
        public event Action<EnemyBrain, EnemyAttackDefinition> AttackResolved;   // entered active
        public event Action<EnemyBrain, EnemyAttackDefinition> AttackInterrupted;
        public event Action<EnemyBrain, EnemyAttackDefinition, int> SummonRequested;
        /// <summary>Global summon hook for spawners: (brain, attack, count).</summary>
        public static event Action<EnemyBrain, EnemyAttackDefinition, int> AnySummonRequested;
        /// <summary>Raised when this enemy delivered a strike to the target's Hurtbox: (brain, attack).</summary>
        public event Action<EnemyBrain, EnemyAttackDefinition> StrikeDelivered;
        /// <summary>Ranged shot hook: (brain, attack, origin, direction). A projectile spawner can listen.</summary>
        public event Action<EnemyBrain, EnemyAttackDefinition, Vector3, Vector3> RangedShotRequested;
        /// <summary>Guard intent changed. Integration copies it to Gamma's Hurtbox.isBlocking (done automatically if ownHurtbox is set).</summary>
        public event Action<EnemyBrain, bool> GuardChanged;
        public static event Action<EnemyBrain> AnyDied;

        public EnemyState State { get { return state; } }
        public EnemyDefinition Definition { get { return definition; } }
        public EnemyCombatState Combat { get { return combat; } }
        public EnemyAttackDefinition CurrentAttack { get { return currentAttack; } }
        public AttackPhase CurrentAttackPhase { get { return phaseTimer.Phase; } }
        public bool TargetVisible { get { return targetVisible; } }
        public Transform Target { get { return cachedTarget; } }
        public EnemySpawnZone SpawnZone { get { return spawnZone; } }
        public bool InPunishWindow { get { return inPunish; } }
        public bool IsAlive { get { return state != EnemyState.Dead && (combat == null || combat.IsAlive); } }

        void Awake()
        {
            tr = transform;
            lockOnTarget = GetComponentInChildren<EnemyLockOnTarget>();
            agent = GetComponent<NavMeshAgent>();
            mover = new EnemyMover(tr, agent);
            if (combat == null) combat = GetComponent<EnemyCombatState>();
            if (reactions == null) reactions = GetComponent<CombatEventAdapter>();
            if (presenter == null) presenter = GetComponent<TelegraphPresenter>();
            if (strikeDelivery == null) strikeDelivery = GetComponent<EnemyStrikeDelivery>();
            if (ownHurtbox == null) ownHurtbox = GetComponentInChildren<Hurtbox>();
            if (testArena != null) ConfigureForTestArena(testArena, testArenaNavigation, holdPosition);
            sightHits = new RaycastHit[32];
            ownerId = GetInstanceID();
            rng = new System.Random(ownerId);
            CacheRoute();
            int n = definition != null && definition.attacks != null ? definition.attacks.Length : 0;
            cooldownUntil = new float[n];
            phaseTimer.PhaseEntered += OnPhaseEntered;
        }

        void OnEnable()
        {
            EnemyRegistry.Register(this);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Hurtbox.AnyHitResolved += OnDebugHit;
#endif
            if (combat != null)
            {
                combat.Died += OnDied;
                combat.Revived += OnRevived;
            }
            if (reactions != null)
            {
                reactions.Staggered += OnStaggered;
                reactions.GuardBroken += OnGuardBroken;
                reactions.Parried += OnParried;
                reactions.PoiseRecovered += OnPoiseRecovered;
            }
            if (combat != null && combat.Health != null) combat.Health.Damaged += OnHealthDamaged;
        }

        void OnDisable()
        {
            EnemyRegistry.Unregister(this);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Hurtbox.AnyHitResolved -= OnDebugHit;
#endif
            ReleaseToken();
            if (combat != null)
            {
                combat.Died -= OnDied;
                combat.Revived -= OnRevived;
                if (combat.Health != null) combat.Health.Damaged -= OnHealthDamaged;
            }
            if (reactions != null)
            {
                reactions.Staggered -= OnStaggered;
                reactions.GuardBroken -= OnGuardBroken;
                reactions.Parried -= OnParried;
                reactions.PoiseRecovered -= OnPoiseRecovered;
            }
        }

        void Start()
        {
            cachedCamera = Camera.main;
            if (definition != null) mover.Configure(definition.patrolSpeed, definition.acceleration, definition.turnSpeed);
            ChangeState(RouteWaypointCount() > 0 ? EnemyState.Patrol : EnemyState.Idle);
        }

        // ---------------- Patrol inputs (Michael's markers) ----------------

        void CacheRoute()
        {
            if (holdPosition) { routeCache = null; return; }
            PatrolRoute r = patrolRoute;
            if (r == null && spawnZone != null) r = spawnZone.PatrolRoute;
            if (r == null) { routeCache = null; return; }
            int n = r.WaypointCount;
            routeCache = new Transform[n];
            for (int i = 0; i < n; i++) routeCache[i] = r.GetWaypoint(i);
            routeLoop = r.Loop;
        }

        /// <summary>Assign Michael's PatrolRoute at spawn time.</summary>
        public void SetPatrolRoute(PatrolRoute r) { patrolRoute = r; waypointIndex = 0; CacheRoute(); }
        /// <summary>Assign Michael's EnemySpawnZone at spawn time.</summary>
        public void SetSpawnZone(EnemySpawnZone z) { spawnZone = z; waypointIndex = 0; CacheRoute(); }
        public void SetWaypoints(Transform[] pts, bool loop) { patrolWaypoints = pts; patrolLoop = loop; waypointIndex = 0; }
        public void SetDefinition(EnemyDefinition def)
        {
            definition = def;
            int n = def != null && def.attacks != null ? def.attacks.Length : 0;
            cooldownUntil = new float[n];
            if (combat != null) combat.SetDefinition(def);
        }

        bool UsesPlainList { get { return !holdPosition && patrolWaypoints != null && patrolWaypoints.Length > 0; } }

        int RouteWaypointCount()
        {
            if (UsesPlainList) return patrolWaypoints.Length;
            return routeCache != null ? routeCache.Length : 0;
        }

        Transform RouteWaypoint(int i)
        {
            if (i < 0 || i >= RouteWaypointCount()) return null;
            return UsesPlainList ? patrolWaypoints[i] : routeCache[i];
        }

        bool RouteLoops() { return UsesPlainList ? patrolLoop : routeLoop; }

        // ---------------- Main loop ----------------

        void Update() { Tick(Time.deltaTime, Time.time); }

        public void Tick(float dt, float now)
        {
            if (definition == null) return;
            if (state == EnemyState.Dead)
            {
                deathTimer += dt;
                if (deathTimer >= definition.deathLingerTime) enabled = false;
                return;
            }
            if (combat != null && !combat.IsAlive) { EnterDead(); return; }

            stateTime += dt;
            RefreshTarget();

            perceptionTimer -= dt;
            if (perceptionTimer <= 0f)
            {
                perceptionTimer = definition.perceptionInterval;
                UpdatePerception(definition.perceptionInterval, now);
            }

            switch (state)
            {
                case EnemyState.Idle: TickIdle(); break;
                case EnemyState.Patrol: TickPatrol(dt); break;
                case EnemyState.Alert: TickAlert(dt); break;
                case EnemyState.Investigate: TickInvestigate(dt); break;
                case EnemyState.Engage: TickEngage(dt, now); break;
                case EnemyState.Attack: TickAttack(dt, now); break;
                case EnemyState.Staggered: mover.Stop(); break; // exit driven by PoiseRecovered
                case EnemyState.Guarding: TickGuarding(dt, now); break;
            }

            mover.Tick(dt);
        }

        void RefreshTarget()
        {
            Transform t = targetOverride != null ? targetOverride : EnemyRegistry.PlayerTarget;
            if (t != cachedTarget)
            {
                cachedTarget = t;
                targetHealth = t != null ? t.GetComponentInParent<IDamageable>() : null;
            }
        }

        // ---------------- Perception ----------------

        void UpdatePerception(float interval, float now)
        {
            if (cachedTarget == null) { targetVisible = false; return; }
            if (targetHealth != null && targetHealth.IsDead) { targetVisible = false; return; }
            bool sees = CanSee(cachedTarget.position);
            targetVisible = sees;
            if (sees)
            {
                lastSeenTime = now;
                lastKnownPosition = cachedTarget.position;
                hasLastKnown = true;
                seenTimer += interval;
                if ((state == EnemyState.Idle || state == EnemyState.Patrol || state == EnemyState.Investigate)
                    && seenTimer >= definition.alertBuildTime)
                {
                    ChangeState(EnemyState.Alert);
                    PropagateAlert(cachedTarget.position);
                }
            }
            else
            {
                seenTimer = 0f;
                bool engaged = state == EnemyState.Engage || state == EnemyState.Guarding || state == EnemyState.Attack;
                if (engaged && now - lastSeenTime > definition.memoryDuration)
                    ChangeState(EnemyState.Investigate);
            }
        }

        public bool CanSee(Vector3 targetPos)
        {
            Vector3 eye = tr.position + Vector3.up * definition.eyeHeight;
            Vector3 aim = targetPos + Vector3.up * 1.0f;
            Vector3 to = aim - eye;
            float dist = to.magnitude;
            if (dist > definition.sightRange) return false;
            if (dist > definition.proximitySenseRadius)
            {
                Vector3 flat = to; flat.y = 0f;
                Vector3 fwd = tr.forward; fwd.y = 0f;
                if (Vector3.Angle(fwd, flat) > definition.sightConeDegrees * 0.5f) return false;
            }
            if (definition.requiresLineOfSight)
            {
                if (!ignoreCharacterSightBlockers)
                {
                    if (Physics.Linecast(eye, aim, definition.sightBlockers, QueryTriggerInteraction.Ignore)) return false;
                }
                else
                {
                    if (sightHits == null) sightHits = new RaycastHit[32];
                    if (dist > 0.0001f)
                    {
                        int count = Physics.RaycastNonAlloc(eye, to / dist, sightHits, dist, definition.sightBlockers, QueryTriggerInteraction.Ignore);
                        if (count >= sightHits.Length) return false;
                        for (int i = 0; i < count; i++)
                        {
                            Collider c = sightHits[i].collider;
                            if (c == null) continue;
                            Transform ct = c.transform;
                            if (ct.IsChildOf(transform)) continue;
                            if (cachedTarget != null && ct.IsChildOf(cachedTarget)) continue;
                            if (c.GetComponentInParent<EnemyBrain>() != null) continue;
                            return false;
                        }
                    }
                }
            }
            return true;
        }

        /// <summary>Hearing input. loudnessRadius extends how far the noise carries.</summary>
        public void HearNoise(Vector3 position, float loudnessRadius)
        {
            if (state == EnemyState.Dead || definition == null) return;
            float range = definition.hearingRange + Mathf.Max(0f, loudnessRadius);
            if ((position - tr.position).sqrMagnitude > range * range) return;
            if (state == EnemyState.Engage || state == EnemyState.Attack || state == EnemyState.Guarding || state == EnemyState.Staggered) return;
            lastKnownPosition = position;
            hasLastKnown = true;
            if (state != EnemyState.Investigate) ChangeState(EnemyState.Investigate);
        }

        /// <summary>Called by an ally that spotted the target.</summary>
        public void ReceiveAllyAlert(Vector3 targetPos)
        {
            if (state == EnemyState.Dead || state == EnemyState.Engage || state == EnemyState.Attack || state == EnemyState.Guarding || state == EnemyState.Staggered) return;
            lastKnownPosition = targetPos;
            hasLastKnown = true;
            if (state != EnemyState.Alert) ChangeState(EnemyState.Alert);
        }

        void PropagateAlert(Vector3 targetPos)
        {
            float r = definition.alertAllyRadius;
            if (r <= 0f) return;
            float r2 = r * r;
            int n = EnemyRegistry.Count;
            for (int i = 0; i < n; i++)
            {
                var other = EnemyRegistry.Get(i);
                if (other == null || other == this || !other.IsAlive) continue;
                if ((other.transform.position - tr.position).sqrMagnitude > r2) continue;
                if (definition.alertRequiresAllyLineOfSight &&
                    Physics.Linecast(tr.position + Vector3.up * definition.eyeHeight, other.transform.position + Vector3.up, definition.sightBlockers, QueryTriggerInteraction.Ignore))
                    continue;
                other.ReceiveAllyAlert(targetPos);
            }
        }

        // ---------------- States ----------------

        void ChangeState(EnemyState next)
        {
            if (state == next) return;
            var prev = state;
            if (prev == EnemyState.Attack && next != EnemyState.Attack) AbortAttack();
            if (prev == EnemyState.Guarding && next != EnemyState.Guarding) SetGuard(false);
            state = next;
            stateTime = 0f;
            if (prev == EnemyState.Alert && next == EnemyState.Engage)
            {
                // Engy's auto lock-on. One call per Alert -> Engage transition.
                if (lockOnTarget == null) lockOnTarget = GetComponentInChildren<EnemyLockOnTarget>();
                if (lockOnTarget != null)
                {
                    LockOnSystem.NotifyCombatStarted(lockOnTarget);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    lockOnNotified = true;
#endif
                }
            }
            var h = StateChanged; if (h != null) h(this, prev, next);
        }

        void SetGuard(bool value)
        {
            if (combat != null) combat.SetGuarding(value);
            bool on = combat != null ? combat.IsGuarding : value;
            if (ownHurtbox != null) ownHurtbox.isBlocking = on;
            var g = GuardChanged; if (g != null) g(this, on);
        }

        void TickIdle()
        {
            mover.Stop();
            if (RouteWaypointCount() > 0) ChangeState(EnemyState.Patrol);
        }

        void TickPatrol(float dt)
        {
            int count = RouteWaypointCount();
            if (count == 0) { ChangeState(EnemyState.Idle); return; }
            if (waitTimer > 0f) { waitTimer -= dt; return; }
            Transform wp = RouteWaypoint(waypointIndex);
            if (wp == null) { AdvanceWaypoint(count); return; }
            mover.Configure(definition.patrolSpeed, definition.acceleration, definition.turnSpeed);
            if (mover.ReachedDestination(definition.waypointTolerance) && stateTime > 0.1f)
            {
                waitTimer = definition.patrolWaitTime;
                AdvanceWaypoint(count);
                mover.Stop();
                return;
            }
            mover.MoveTo(wp.position, definition.waypointTolerance * 0.5f);
            FaceMovement(dt);
        }

        void AdvanceWaypoint(int count)
        {
            if (RouteLoops()) { waypointIndex = (waypointIndex + 1) % count; return; }
            waypointIndex += waypointDir;
            if (waypointIndex >= count) { waypointDir = -1; waypointIndex = Mathf.Max(0, count - 2); }
            else if (waypointIndex < 0) { waypointDir = 1; waypointIndex = Mathf.Min(count - 1, 1); }
        }

        void TickAlert(float dt)
        {
            mover.Stop();
            if (hasLastKnown) FaceTowards(lastKnownPosition, dt);
            if (stateTime >= definition.alertDuration)
                ChangeState(targetVisible ? EnemyState.Engage : EnemyState.Investigate);
        }

        void TickInvestigate(float dt)
        {
            if (holdPosition)
            {
                mover.Stop();
                if (targetVisible && seenTimer >= definition.alertBuildTime)
                {
                    ChangeState(EnemyState.Alert);
                    return;
                }
                if (hasLastKnown) FaceTowards(lastKnownPosition, dt);
                return;
            }
            if (targetVisible && seenTimer >= definition.alertBuildTime) { ChangeState(EnemyState.Engage); return; }
            if (!hasLastKnown) { ChangeState(RouteWaypointCount() > 0 ? EnemyState.Patrol : EnemyState.Idle); return; }
            mover.Configure(definition.investigateSpeed, definition.acceleration, definition.turnSpeed);
            mover.MoveTo(lastKnownPosition, 0.5f);
            FaceMovement(dt);
            if (mover.ReachedDestination(definition.waypointTolerance))
            {
                mover.Stop();
                tr.rotation = Quaternion.AngleAxis(60f * dt, Vector3.up) * tr.rotation;
                if (stateTime > definition.investigateLookTime + 2f)
                {
                    hasLastKnown = false;
                    ChangeState(RouteWaypointCount() > 0 ? EnemyState.Patrol : EnemyState.Idle);
                }
            }
        }

        float DistanceToTarget()
        {
            if (cachedTarget == null) return float.PositiveInfinity;
            Vector3 d = cachedTarget.position - tr.position; d.y = 0f;
            return d.magnitude;
        }

        void TickEngage(float dt, float now)
        {
            if (cachedTarget == null) { ChangeState(EnemyState.Investigate); return; }
            float dist = DistanceToTarget();
            FaceTowards(cachedTarget.position, dt);

            decisionTimer -= dt;
            if (decisionTimer <= 0f && targetVisible)
            {
                decisionTimer = definition.attackDecisionInterval;
                int idx = ChooseAttack(dist, now);
                if (idx >= 0 && TryBeginAttack(idx, now)) return;
                if (definition.canGuard && dist <= definition.preferredRangeMax * definition.waitingRingMultiplier)
                {
                    if (rng.NextDouble() < definition.guardUptime) { ChangeState(EnemyState.Guarding); SetGuard(true); return; }
                }
            }

            // Positioning: keep preferred band; while waiting for a token, hold a wider ring and strafe.
            bool waiting = !HoldsAnyToken();
            float min = definition.preferredRangeMin;
            float max = definition.preferredRangeMax;
            if (waiting && definition.strafeWhileWaiting) max = Mathf.Max(max, definition.preferredRangeMax * definition.waitingRingMultiplier);

            mover.Configure(definition.chaseSpeed, definition.acceleration, definition.turnSpeed);
            Vector3 toTarget = cachedTarget.position - tr.position; toTarget.y = 0f;
            Vector3 dir = toTarget.normalized;
            if (dist > max)
            {
                mover.MoveTo(cachedTarget.position, (min + max) * 0.5f);
            }
            else if (dist < min)
            {
                mover.Configure(definition.strafeSpeed, definition.acceleration, definition.turnSpeed);
                mover.MoveTo(tr.position - dir * (min - dist + 0.5f), 0.1f);
            }
            else
            {
                mover.Stop();
                if (definition.strafeWhileWaiting)
                {
                    strafeTimer -= dt;
                    if (strafeTimer <= 0f) { strafeTimer = definition.strafeSwitchInterval; strafeSign = -strafeSign; }
                    Vector3 side = Vector3.Cross(Vector3.up, dir) * strafeSign;
                    mover.Configure(definition.strafeSpeed, definition.acceleration, definition.turnSpeed);
                    mover.MoveTo(tr.position + side * 1.5f, 0.05f);
                }
            }
        }

        bool HoldsAnyToken()
        {
            var svc = tokenService != null ? tokenService : AttackTokenService.Instance;
            return svc.Coordinator.HoldsToken(ownerId);
        }

        void TickGuarding(float dt, float now)
        {
            if (cachedTarget == null) { ChangeState(EnemyState.Investigate); return; }
            FaceTowards(cachedTarget.position, dt);
            float dist = DistanceToTarget();
            mover.Configure(definition.strafeSpeed * 0.6f, definition.acceleration, definition.turnSpeed);
            if (dist > definition.preferredRangeMax) mover.MoveTo(cachedTarget.position, definition.preferredRangeMax * 0.8f);
            else mover.Stop();

            decisionTimer -= dt;
            if (decisionTimer <= 0f)
            {
                decisionTimer = definition.attackDecisionInterval;
                int idx = ChooseAttack(dist, now);
                if (idx >= 0)
                {
                    SetGuard(false);
                    ChangeState(EnemyState.Engage);
                    TryBeginAttack(idx, now);
                    return;
                }
                if (rng.NextDouble() > definition.guardUptime) ChangeState(EnemyState.Engage);
            }
        }

        // ---------------- Attacks ----------------

        int ChooseAttack(float dist, float now)
        {
            var attacks = definition.attacks;
            if (attacks == null || attacks.Length == 0) return -1;
            if (cooldownUntil == null || cooldownUntil.Length != attacks.Length) cooldownUntil = new float[attacks.Length];
            float total = 0f;
            int chosen = -1;
            for (int i = 0; i < attacks.Length; i++)
            {
                var a = attacks[i];
                if (a == null || now < cooldownUntil[i] || a.weight <= 0f) continue;
                if (dist > a.range || dist < a.minRange) continue;
                total += a.weight;
                if (rng.NextDouble() * total < a.weight) chosen = i;
            }
            return chosen;
        }

        bool TryBeginAttack(int idx, float now)
        {
            var a = definition.attacks[idx];
            var pool = a.ResolvedTokenPool;
            bool onScreen = IsOnScreen();
            float teleMult = 1f;
            float delay = 0f;
            if (pool != TokenPool.None)
            {
                var svc = tokenService != null ? tokenService : AttackTokenService.Instance;
                var d = svc.Coordinator.Request(ownerId, pool, a.telegraphDuration, onScreen, now);
                if (!d.Granted) return false;
                holdsToken = true;
                delay = d.StartDelay;
                teleMult = d.TelegraphMultiplier;
            }
            if (!onScreen)
            {
                teleMult = Mathf.Max(teleMult, a.offscreenTelegraphMultiplier);
                extraTelegraph = definition.offscreenExtraTelegraph;
            }
            else extraTelegraph = 0f;

            pendingAttackIndex = idx;
            currentAttack = a;
            telegraphMultiplier = teleMult;
            hitAppliedThisAttack = false;

            SetGuard(false);
            ChangeState(EnemyState.Attack);
            mover.Stop();

            if (delay > 0f)
            {
                waitingToStart = true;
                startDelayTimer = delay;
            }
            else StartTelegraph(now);
            return true;
        }

        void StartTelegraph(float now)
        {
            waitingToStart = false;
            var a = currentAttack;
            if (a == null) return;
            float tele = a.telegraphDuration * telegraphMultiplier + extraTelegraph;
            phaseTimer.Begin(tele, a.activeDuration, a.recoveryDuration);
            if (holdsToken)
            {
                var svc = tokenService != null ? tokenService : AttackTokenService.Instance;
                svc.Coordinator.RescheduleResolve(ownerId, now + tele);
            }
            areaCenter = (a.kind == EnemyAttackKind.Area && a.areaCenteredOnTarget && cachedTarget != null) ? cachedTarget.position : tr.position;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            gapTracker.Begin(Time.time);
#endif
            if (presenter != null) presenter.BeginTelegraph(a, areaCenter, a.areaRadius);
            var s = AttackStarted; if (s != null) s(this, a);
        }

        void TickAttack(float dt, float now)
        {
            if (currentAttack == null) { ChangeState(EnemyState.Engage); return; }
            if (waitingToStart)
            {
                if (cachedTarget != null) FaceTowards(cachedTarget.position, dt);
                startDelayTimer -= dt;
                if (startDelayTimer <= 0f) StartTelegraph(now);
                return;
            }

            if (phaseTimer.Phase == AttackPhase.Telegraph && cachedTarget != null)
                FaceTowards(cachedTarget.position, dt * 0.5f); // slow tracking during windup keeps it readable

            // Late tracking: continue turning during the first part of the active phase.
            if (lateTrackingPending && currentAttack != null && phaseTimer.Phase == AttackPhase.Active)
                TrackLate(dt);

            phaseTimer.Tick(dt);

            if (currentAttack != null && lateTrackingPending && state == EnemyState.Attack)
                ResolveLateTracking();

            if (phaseTimer.Phase == AttackPhase.Active && currentAttack != null)
            {
                if (meleeSwingOpen && strikeDelivery != null) strikeDelivery.TickMeleeSwing();
                else if (!hitAppliedThisAttack && currentAttack.kind != EnemyAttackKind.Summon && currentAttack.kind != EnemyAttackKind.Melee)
                {
                    hitAppliedThisAttack = true;
                    TryDeliverStrike();
                }
                else if (!hitAppliedThisAttack && currentAttack.kind == EnemyAttackKind.Melee)
                {
                    // Melee without a Gamma hitbox: deliver once at the start of active if the target is in reach/arc.
                    hitAppliedThisAttack = true;
                    TryDeliverStrike();
                }
            }

            if (phaseTimer.Phase == AttackPhase.Complete && currentAttack != null)
            {
                if (pendingAttackIndex >= 0 && pendingAttackIndex < cooldownUntil.Length)
                    cooldownUntil[pendingAttackIndex] = now + currentAttack.cooldown;
                if (presenter != null) presenter.Finish();
                currentAttack = null;
                pendingAttackIndex = -1;
                ReleaseToken();
                ChangeState(targetVisible || now - lastSeenTime <= definition.memoryDuration ? EnemyState.Engage : EnemyState.Investigate);
            }
        }

        void OnPhaseEntered(AttackPhase p)
        {
            if (currentAttack == null || state != EnemyState.Attack) return;
            if (p == AttackPhase.Active)
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                gapTracker.Strike(Time.time);
                debugHitSequence = ++debugSequence;
#endif
                if (presenter != null) presenter.EnterActive();
                if (holdsToken)
                {
                    var svc = tokenService != null ? tokenService : AttackTokenService.Instance;
                    svc.Coordinator.NotifyResolved(ownerId, Time.time);
                }
                // Deliver ranged/area/no-hitbox melee exactly when the active phase begins, even if a long frame skips past it.
                if (currentAttack.kind == EnemyAttackKind.Melee && strikeDelivery != null)
                    meleeSwingOpen = strikeDelivery.BeginMeleeSwing(currentAttack);
                var r = AttackResolved; if (r != null) r(this, currentAttack);
                if (currentAttack != null && currentAttack.lateTracking && currentAttack.kind == EnemyAttackKind.Melee
                    && currentAttack.lateTrackingDuration > 0f && !meleeSwingOpen)
                {
                    // Defer the single direct melee hit until the target is inside the arc or the tracking window ends.
                    hitAppliedThisAttack = true;
                    lateTrackingPending = true;
                    TryLateTrackingHit();
                }
                if (currentAttack != null && !meleeSwingOpen && !hitAppliedThisAttack && currentAttack.kind != EnemyAttackKind.Summon)
                {
                    hitAppliedThisAttack = true;
                    TryDeliverStrike();
                    if (currentAttack == null) return;
                }
                if (currentAttack.kind == EnemyAttackKind.Ranged && cachedTarget != null)
                {
                    var rs = RangedShotRequested;
                    if (rs != null) rs(this, currentAttack, tr.position + Vector3.up * definition.eyeHeight, (cachedTarget.position - tr.position).normalized);
                }
                if (currentAttack.kind == EnemyAttackKind.Summon)
                {
                    int c = currentAttack.summonCount;
                    var s = SummonRequested; if (s != null) s(this, currentAttack, c);
                    var g = AnySummonRequested; if (g != null) g(this, currentAttack, c);
                }
            }
            else if (p == AttackPhase.Recovery)
            {
                if (lateTrackingPending) FinishLateTracking();
                CloseMeleeSwing();
                if (presenter != null) presenter.EnterRecovery();
            }
        }

        bool lateTrackingPending;

        bool IsInArcOfCurrentAttack()
        {
            if (currentAttack == null || cachedTarget == null) return false;
            Vector3 d = cachedTarget.position - tr.position; d.y = 0f;
            return d.magnitude <= currentAttack.EffectiveHitReach + 0.5f && IsInArc(tr.forward, d, currentAttack.arcDegrees);
        }

        void TrackLate(float dt)
        {
            if (cachedTarget == null || currentAttack == null) return;
            float window = Mathf.Min(currentAttack.lateTrackingDuration, currentAttack.activeDuration);
            if (phaseTimer.PhaseElapsed < window)
                FaceTowards(cachedTarget.position, Mathf.Min(dt, window - phaseTimer.PhaseElapsed));
        }

        void TryLateTrackingHit()
        {
            if (!lateTrackingPending) return;
            if (IsInArcOfCurrentAttack())
            {
                lateTrackingPending = false;
                TryDeliverStrike();
            }
        }

        void ResolveLateTracking()
        {
            TryLateTrackingHit();
            if (!lateTrackingPending || currentAttack == null) return;
            float window = Mathf.Min(currentAttack.lateTrackingDuration, currentAttack.activeDuration);
            if (phaseTimer.Phase != AttackPhase.Active || phaseTimer.PhaseElapsed >= window)
                FinishLateTracking();
        }

        void FinishLateTracking()
        {
            if (!lateTrackingPending) return;
            TryLateTrackingHit();
            lateTrackingPending = false;
        }

        void CloseMeleeSwing()
        {
            if (meleeSwingOpen && strikeDelivery != null) strikeDelivery.EndMeleeSwing();
            meleeSwingOpen = false;
        }

        /// <summary>Shape check, then hand the strike to Gamma's Hurtbox path. No damage math here.</summary>
        void TryDeliverStrike()
        {
            var a = currentAttack;
            if (a == null || cachedTarget == null) return;

            // Arrows fly and resolve their own collisions, so the player can dodge or use cover.
            if (a.kind == EnemyAttackKind.Ranged)
            {
                if (strikeDelivery != null) strikeDelivery.FireArrow(a, cachedTarget);
                return;
            }

            bool inShape;
            if (a.kind == EnemyAttackKind.Area)
            {
                Vector3 d = cachedTarget.position - areaCenter; d.y = 0f;
                inShape = d.magnitude <= a.areaRadius;
            }
            else
            {
                Vector3 d = cachedTarget.position - tr.position; d.y = 0f;
                float reach = a.kind == EnemyAttackKind.Melee ? a.EffectiveHitReach : a.range;
                inShape = d.magnitude <= reach + 0.5f && (a.kind != EnemyAttackKind.Melee || IsInArc(tr.forward, d, a.arcDegrees));
            }
            if (!inShape) return;
            if (strikeDelivery == null) return;
            if (strikeDelivery.Deliver(this, a, cachedTarget, areaCenter))
            {
                var h = StrikeDelivered; if (h != null) h(this, a);
            }
        }

        static bool IsInArc(Vector3 forward, Vector3 toTarget, float fullArcDegrees)
        {
            if (fullArcDegrees >= 360f) return true;
            forward.y = 0f; toTarget.y = 0f;
            if (toTarget.sqrMagnitude < 1e-6f) return true;
            return Vector3.Angle(forward, toTarget) <= fullArcDegrees * 0.5f;
        }

        void AbortAttack()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (phaseTimer.Phase == AttackPhase.Telegraph) gapTracker.Cancel();
#endif
            lateTrackingPending = false;
            if (presenter != null && currentAttack != null) presenter.Cancel();
            CloseMeleeSwing();
            phaseTimer.Cancel();
            currentAttack = null;
            pendingAttackIndex = -1;
            waitingToStart = false;
            ReleaseToken();
        }

        void ReleaseToken()
        {
            if (!holdsToken) return;
            holdsToken = false;
            var svc = tokenService != null ? tokenService : AttackTokenService.Instance;
            svc.Coordinator.Release(ownerId);
        }

        // ---------------- Reactions to Gamma's combat events ----------------

        /// <summary>Staggered, GuardBroken and Parried: cancel any windup, open the punish window, release the token.</summary>
        void EnterPunish()
        {
            if (state == EnemyState.Dead) return;
            if (state == EnemyState.Attack)
            {
                var a = currentAttack;
                var i = AttackInterrupted; if (i != null && a != null) i(this, a);
            }
            inPunish = true;
            if (combat != null) combat.OpenPunishWindow();
            ChangeState(EnemyState.Staggered);
            SetGuard(false);
            mover.Stop();
            ReleaseToken();
        }

        void OnStaggered() { EnterPunish(); }
        void OnGuardBroken() { EnterPunish(); }
        void OnParried() { EnterPunish(); }

        /// <summary>PoiseRecovered: close the punish window and return to engage.</summary>
        void OnPoiseRecovered()
        {
            if (state == EnemyState.Dead) return;
            inPunish = false;
            if (combat != null) combat.ClosePunishWindow();
            if (state == EnemyState.Staggered) ChangeState(EnemyState.Engage);
        }

        void OnHealthDamaged(float amount)
        {
            // Interruptible telegraphs (archer draw, ritual cast) are cancelled by any damaging hit,
            // if Gamma's WeaknessProfile allows it (InterruptDrawOnHit).
            if (state == EnemyState.Attack && currentAttack != null && currentAttack.interruptibleDuringTelegraph
                && definition.InterruptDrawOnHit && !inPunish
                && (waitingToStart || phaseTimer.Phase == AttackPhase.Telegraph))
            {
                var a = currentAttack;
                AbortAttack();
                var i = AttackInterrupted; if (i != null) i(this, a);
                ChangeState(EnemyState.Engage);
            }
            // Being hit reveals the attacker.
            if ((state == EnemyState.Idle || state == EnemyState.Patrol) && cachedTarget != null)
            {
                lastKnownPosition = cachedTarget.position;
                hasLastKnown = true;
                ChangeState(EnemyState.Alert);
                PropagateAlert(cachedTarget.position);
            }
        }

        void OnDied(EnemyCombatState c) { EnterDead(); }

        void OnRevived(EnemyCombatState c)
        {
            if (state != EnemyState.Dead) return;
            enabled = true;
            deathTimer = 0f;
            inPunish = false;
            mover.Enable();
            state = EnemyState.Idle;
            ChangeState(RouteWaypointCount() > 0 ? EnemyState.Patrol : EnemyState.Idle);
        }

        /// <summary>
        /// Checkpoint reset: release the attack token, clear telegraphs, restore position/rotation,
        /// clear perception memory and return to patrol/idle. Health is revived by EnemyCombatState.
        /// </summary>
        public void ResetForCheckpoint(Vector3 position, Quaternion rotation)
        {
            if (state == EnemyState.Attack) AbortAttack();
            lateTrackingPending = false;
            ReleaseToken();
            CloseMeleeSwing();
            phaseTimer.Cancel();
            currentAttack = null;
            waitingToStart = false;
            if (presenter != null) presenter.ClearAll();
            SetGuard(false);
            inPunish = false;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            gapTracker.Reset();
            lockOnNotified = false;
            debugHitSequence = 0f;
#endif
            mover.Enable();
            mover.Teleport(position, rotation);
            enabled = true;
            deathTimer = 0f;
            stateTime = 0f;
            seenTimer = 0f;
            targetVisible = false;
            hasLastKnown = false;
            lastSeenTime = -999f;
            waitTimer = 0f;
            decisionTimer = 0f;
            waypointIndex = 0;
            waypointDir = 1;
            if (cooldownUntil != null) for (int i = 0; i < cooldownUntil.Length; i++) cooldownUntil[i] = 0f;
            hasLastPos = false;
            state = EnemyState.Idle;
            if (RouteWaypointCount() > 0) ChangeState(EnemyState.Patrol);
        }

        /// <summary>Checkpoint reset for an encounter that was already cleared: leave the enemy inactive.</summary>
        public void SetInactiveForClearedEncounter()
        {
            if (state == EnemyState.Attack) AbortAttack();
            ReleaseToken();
            if (presenter != null) presenter.ClearAll();
            mover.Stop();
        }

        void EnterDead()
        {
            if (state == EnemyState.Dead) return;
            ChangeState(EnemyState.Dead);
            mover.Stop();
            mover.SetEnabled(false);
            deathTimer = 0f;
            var d = AnyDied; if (d != null) d(this);
        }

        // ---------------- Helpers ----------------

        bool IsOnScreen()
        {
            if (cachedCamera == null) cachedCamera = Camera.main;
            if (cachedCamera == null) return true;
            Vector3 v = cachedCamera.WorldToViewportPoint(tr.position + Vector3.up);
            const float margin = 0.05f;
            return v.z > 0f && v.x > -margin && v.x < 1f + margin && v.y > -margin && v.y < 1f + margin;
        }

        void FaceTowards(Vector3 worldPos, float dt)
        {
            Vector3 d = worldPos - tr.position; d.y = 0f;
            if (d.sqrMagnitude < 1e-4f) return;
            Quaternion want = Quaternion.LookRotation(d);
            float maxDeg = definition.turnSpeed * dt;
            float ang = Vector3.Angle(tr.forward, d);
            float t = ang <= 0.01f ? 1f : Mathf.Clamp01(maxDeg / ang);
            tr.rotation = Quaternion.Slerp(tr.rotation, want, t);
        }

        Vector3 lastPos;
        bool hasLastPos;
        void FaceMovement(float dt)
        {
            if (hasLastPos)
            {
                Vector3 d = tr.position - lastPos;
                if (d.sqrMagnitude > 1e-6f) FaceTowards(tr.position + d, dt);
            }
            lastPos = tr.position;
            hasLastPos = true;
        }

        void OnDrawGizmosSelected()
        {
            if (!drawGizmos || definition == null) return;
            Vector3 p = transform.position;
            Gizmos.color = targetVisible ? Color.red : Color.yellow;
            Gizmos.DrawWireSphere(p, definition.sightRange);
            float half = definition.sightConeDegrees * 0.5f;
            Vector3 eye = p + Vector3.up * definition.eyeHeight;
            Gizmos.DrawLine(eye, eye + (Quaternion.AngleAxis(-half, Vector3.up) * transform.forward) * definition.sightRange);
            Gizmos.DrawLine(eye, eye + (Quaternion.AngleAxis(half, Vector3.up) * transform.forward) * definition.sightRange);
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(p, definition.preferredRangeMin);
            Gizmos.DrawWireSphere(p, definition.preferredRangeMax);
            Gizmos.color = Color.white;
            Gizmos.DrawWireSphere(p, definition.hearingRange);
            if (currentAttack != null && currentAttack.kind == EnemyAttackKind.Area)
            {
                Gizmos.color = currentAttack.unblockable ? Color.red : Color.magenta;
                Gizmos.DrawWireSphere(areaCenter, currentAttack.areaRadius);
            }
        }
    }
}
