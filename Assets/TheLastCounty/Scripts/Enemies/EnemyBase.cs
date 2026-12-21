using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace TheLastCounty
{
    public enum EnemyType { Creature, Possessed, PossessedGunner, Boss, Thug, Gunman, GangBoss, Guard, Police }
    public enum AIState { Waiting, Patrol, Investigate, Chase, Attack, Leap, Charge, Retreat, Stagger, Dead, Cover, Flank, Flee }

    /// <summary>
    /// Shared enemy AI: patrol, sight/hearing perception, chase, melee or ranged attacks,
    /// creature leaps, boss charge/summon, hurt reactions, death and checkpoint reset.
    /// </summary>
    public partial class EnemyBase : MonoBehaviour, IDamageable
    {
        public const int EnemyLayer = 29;
        public static readonly List<EnemyBase> All = new List<EnemyBase>();
        public static bool NavReady;

        public EnemyType type;
        public string group;
        public float maxHealth = 100f, health;
        public bool IsAlive => state != AIState.Dead;
        public AIState state = AIState.Waiting;
        public NavMeshAgent agent;
        public EnemyRig rig;
        public bool aggressiveOnSpawn;
        public System.Action<EnemyBase> onDeath;

        // stats
        float walkSpeed = 1.6f, runSpeed = 5.5f, attackRange = 2f, attackDamage = 15f, attackTime = 1.1f, sightRange = 30f;
        bool ranged, canLeap, isBoss;
        public bool IsHuman => type == EnemyType.Thug || type == EnemyType.Gunman || type == EnemyType.GangBoss || type == EnemyType.Guard || type == EnemyType.Police;
        float leashRange = 140f;

        Vector3 home; Vector3[] patrol; int patrolIdx; float waitT;
        Vector3 lastKnown; float lostT, perceiveT, repathT, attackT = -1f, cooldown, staggerT, leapT, chargeT, retreatT, voiceT, recentDamage, deadT;
        bool hitApplied; bool alerted;
        float gunBusy;
        Vector3 leapFrom, leapTo;
        AudioSource voice;
        PlayerController player;
        float summonedAt = 1f;

        public static float NearestCreatureDistance(Vector3 p)
        {
            float best = float.MaxValue;
            foreach (var e in All)
                if (e != null && e.IsAlive && (e.type == EnemyType.Creature || e.type == EnemyType.Boss))
                    best = Mathf.Min(best, (e.transform.position - p).magnitude);
            return best;
        }

        public static int AliveInGroup(string g)
        {
            int n = 0;
            foreach (var e in All) if (e != null && e.IsAlive && e.group == g) n++;
            return n;
        }

        public static int ChasingCount()
        {
            int n = 0;
            foreach (var e in All) if (e != null && (e.state == AIState.Chase || e.state == AIState.Attack || e.state == AIState.Leap || e.state == AIState.Charge)) n++;
            return n;
        }

        public static EnemyBase Spawn(EnemyType type, Vector3 pos, string group, Vector3[] patrolPts = null, bool aggressive = false)
        {
            var go = new GameObject(type + "_" + group);
            go.transform.position = pos;
            var e = go.AddComponent<EnemyBase>();
            e.type = type; e.group = group; e.patrol = patrolPts; e.aggressiveOnSpawn = aggressive;
            switch (type)
            {
                case EnemyType.Creature:
                    e.rig = EnemyBodies.BuildHuman(go.transform, "creature", 1.0f, true, false, false) ?? EnemyBodies.BuildCreature(go.transform, 1.0f, false);
                    e.maxHealth = 130f; e.walkSpeed = 1.8f; e.runSpeed = 7.2f; e.attackRange = 2.3f; e.attackDamage = 18f; e.attackTime = 0.9f; e.canLeap = true; e.sightRange = 34f;
                    break;
                case EnemyType.Possessed:
                    e.rig = EnemyBodies.BuildHuman(go.transform, "poss" + Random.Range(0, 4), 1.0f, false, false, false) ?? EnemyBodies.BuildPossessed(go.transform, Random.Range(0, 4), false);
                    e.maxHealth = 95f; e.walkSpeed = 1.3f; e.runSpeed = 4.6f; e.attackRange = 1.8f; e.attackDamage = 14f; e.attackTime = 1.0f; e.sightRange = 26f;
                    break;
                case EnemyType.PossessedGunner:
                    e.rig = EnemyBodies.BuildHuman(go.transform, "gunner", 1.0f, false, true, false, false, NpcGun.Pistol) ?? EnemyBodies.BuildPossessed(go.transform, Random.Range(0, 4), true);
                    e.maxHealth = 90f; e.walkSpeed = 1.3f; e.runSpeed = 3.8f; e.attackRange = 22f; e.attackDamage = 11f; e.attackTime = 0.6f; e.ranged = true; e.sightRange = 36f;
                    break;
                case EnemyType.Boss:
                    e.rig = EnemyBodies.BuildHuman(go.transform, "creature", 1.6f, true, false, true) ?? EnemyBodies.BuildCreature(go.transform, 1.65f, true);
                    e.maxHealth = 1100f; e.walkSpeed = 2.2f; e.runSpeed = 6.2f; e.attackRange = 3.6f; e.attackDamage = 28f; e.attackTime = 1.2f; e.isBoss = true; e.sightRange = 60f; e.leashRange = 400f;
                    break;
                // ---- human criminals (Lyle Dawes' gang): no supernatural behaviour
                case EnemyType.Thug:
                    e.rig = EnemyBodies.BuildHuman(go.transform, "thug" + Random.Range(0, 3), 1.0f, false, false, false, true) ?? EnemyBodies.BuildPossessed(go.transform, Random.Range(0, 4), false);
                    e.maxHealth = 110f; e.walkSpeed = 1.5f; e.runSpeed = 5.0f; e.attackRange = 1.9f; e.attackDamage = 15f; e.attackTime = 0.9f; e.sightRange = 30f;
                    break;
                case EnemyType.Gunman:
                    e.rig = EnemyBodies.BuildHuman(go.transform, "thug" + Random.Range(0, 3), 1.0f, false, true, false, true, GunFor(type)) ?? EnemyBodies.BuildPossessed(go.transform, Random.Range(0, 4), true);
                    e.maxHealth = 100f; e.walkSpeed = 1.4f; e.runSpeed = 4.2f; e.attackRange = 24f; e.attackDamage = 10f; e.attackTime = 0.65f; e.ranged = true; e.sightRange = 38f;
                    break;
                // ---- Malcolm Voss's men (chapter 3): veterans who use cover, flank and hold their ground
                case EnemyType.Guard:
                    {
                        var gk = GunFor(type);
                        e.rig = EnemyBodies.BuildHuman(go.transform, Random.value < 0.5f ? "guard0" : "guard1", 1.0f, false, true, false, true, gk)
                            ?? EnemyBodies.BuildHuman(go.transform, "thug" + Random.Range(0, 3), 1.0f, false, true, false, true, gk) ?? EnemyBodies.BuildPossessed(go.transform, Random.Range(0, 4), true);
                    }
                    e.maxHealth = 150f; e.walkSpeed = 1.5f; e.runSpeed = 4.6f; e.attackRange = 30f; e.attackDamage = 12f; e.attackTime = 0.55f; e.ranged = true; e.sightRange = 42f;
                    e.tactical = true; e.veteran = true;
                    break;
                // ---- county police (Living County): only when Harper resists arrest
                case EnemyType.Police:
                    {
                        var gk = GunFor(type);
                        e.rig = EnemyBodies.BuildHuman(go.transform, Random.value < 0.7f ? "ash_guard" : "ash_guardf", 1.0f, false, true, false, true, gk)
                            ?? EnemyBodies.BuildHuman(go.transform, "guard0", 1.0f, false, true, false, true, gk) ?? EnemyBodies.BuildPossessed(go.transform, 0, true);
                    }
                    e.maxHealth = 130f; e.walkSpeed = 1.5f; e.runSpeed = 4.8f; e.attackRange = 28f; e.attackDamage = 9f; e.attackTime = 0.7f; e.ranged = true; e.sightRange = 45f;
                    e.tactical = true;
                    break;
                case EnemyType.GangBoss:
                    e.rig = EnemyBodies.BuildHuman(go.transform, "lyle", 1.0f, false, true, false, true, GunFor(type)) ?? EnemyBodies.BuildPossessed(go.transform, 0, true);
                    e.maxHealth = 480f; e.walkSpeed = 1.6f; e.runSpeed = 4.4f; e.attackRange = 28f; e.attackDamage = 13f; e.attackTime = 0.5f; e.ranged = true; e.sightRange = 50f; e.leashRange = 200f;
                    break;
            }
            EnemyBodies.DisableShadowsOnSmallParts(go.transform);
            return e;
        }

        /// <summary>Which gun an armed man carries. Looks only: damage, range and rate stay those of his type.</summary>
        /// <summary>Smoke test only: every armed man spawned while this is set carries this gun.</summary>
        public static NpcGun TestGun = NpcGun.None;

        public static NpcGun GunFor(EnemyType t)
        {
            if (TestGun != NpcGun.None && (t == EnemyType.Gunman || t == EnemyType.Guard || t == EnemyType.GangBoss || t == EnemyType.Police)) return TestGun;
            float r = Random.value;
            switch (t)
            {
                case EnemyType.Gunman: return r < 0.72f ? NpcGun.Pistol : NpcGun.Shotgun;                                   // Lyle's gang: handguns, the odd scattergun
                case EnemyType.Guard: return r < 0.6f ? NpcGun.Rifle : r < 0.8f ? NpcGun.Shotgun : NpcGun.Pistol;            // Voss's men: rifles
                case EnemyType.GangBoss: return NpcGun.Pistol;
                case EnemyType.Police: return r < 0.75f ? NpcGun.Pistol : NpcGun.Shotgun;
                case EnemyType.PossessedGunner: return NpcGun.Pistol;
                default: return NpcGun.None;
            }
        }

        public NpcGun Gun => rig != null && rig.gun != null ? rig.gun.kind : NpcGun.None;

        void Awake() { All.Add(this); }
        void OnDestroy() { All.Remove(this); GameEvents.NoiseMade -= OnNoise; }

        void Start()
        {
            health = maxHealth;
            home = transform.position;
            player = PlayerController.I;
            voice = gameObject.AddComponent<AudioSource>();
            voice.spatialBlend = 1f; voice.minDistance = isBoss ? 6f : 2.5f; voice.maxDistance = isBoss ? 90f : 45f; voice.rolloffMode = AudioRolloffMode.Logarithmic;
            if (type == EnemyType.Possessed || type == EnemyType.PossessedGunner)
            {
                var w = gameObject.AddComponent<AudioSource>();
                w.clip = SoundBank.I?.PossessedWhisper; w.loop = true; w.spatialBlend = 1f; w.minDistance = 1.5f; w.maxDistance = 14f; w.volume = 0.55f;
                w.pitch = Random.Range(0.85f, 1.1f);
                if (w.clip != null) { w.time = Random.Range(0f, 7f); w.Play(); }
            }
            GameEvents.NoiseMade += OnNoise;
            voiceT = Random.Range(2f, 6f);
        }

        bool EnsureAgent()
        {
            if (agent != null && (state == AIState.Leap || (agent.enabled && agent.isOnNavMesh))) return true;
            if (!NavReady) return false;
            if (!NavMesh.SamplePosition(transform.position, out var hit, 8f, NavMesh.AllAreas)) return false;
            if (agent == null)
            {
                transform.position = hit.position;
                agent = gameObject.AddComponent<NavMeshAgent>();
                agent.radius = isBoss ? 0.9f : 0.4f; agent.height = isBoss ? 3.5f : 2f;
                agent.acceleration = 30f; agent.angularSpeed = 540f; agent.stoppingDistance = 0.3f;
                agent.autoBraking = true;
                agent.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;
                agent.updateRotation = false;
            }
            else agent.Warp(hit.position);
            home = hit.position;
            if (state == AIState.Waiting) state = aggressiveOnSpawn ? AIState.Chase : AIState.Patrol;
            if (aggressiveOnSpawn) { lastKnown = player != null ? player.transform.position : home; alerted = true; }
            return agent.isOnNavMesh;
        }

        void OnNoise(Vector3 pos, float radius)
        {
            if (tactical && IsAlive && radius >= 60f) TacticalOnGunfire(pos, radius);
            if (!IsAlive || state == AIState.Chase || state == AIState.Cover || state == AIState.Flank || state == AIState.Flee || state == AIState.Attack || state == AIState.Leap || state == AIState.Charge) return;
            float d = Vector3.Distance(pos, transform.position);
            if (d > radius) return;
            lastKnown = pos;
            if (radius > 40f && d < 30f) { Alert(); return; }
            state = AIState.Investigate; lostT = 8f;
        }

        /// <summary>Makes the enemy hunt the player right away (scripted encounters).</summary>
        public void ForceAlert()
        {
            if (!IsAlive) return;
            aggressiveOnSpawn = true;
            if (player == null) player = PlayerController.I;
            if (player != null) lastKnown = player.transform.position;
            if (state != AIState.Waiting) Alert();
        }

        void Alert()
        {
            if (!alerted)
            {
                alerted = true;
                if (!IsHuman) Vocal(type == EnemyType.Creature ? SoundBank.I?.CreatureShriek : (isBoss ? SoundBank.I?.BossRoar : SoundBank.I?.PossessedAttack), 1f);
            }
            if (state != AIState.Cover && state != AIState.Flank && state != AIState.Flee) state = AIState.Chase;
            lostT = 10f;
            if (player != null) lastKnown = player.transform.position;
            if (tactical) TacticalAlertGroup();
        }

        void Vocal(AudioClip c, float vol)
        {
            if (c == null || voice == null) return;
            voice.pitch = Random.Range(0.9f, 1.1f);
            voice.PlayOneShot(c, vol);
        }

        bool CanSeePlayer(out float dist)
        {
            dist = float.MaxValue;
            if (player == null || player.IsDead) return false;
            Vector3 eye = transform.position + Vector3.up * (isBoss ? 3f : 1.7f);
            Vector3 target = player.cam.transform.position;
            Vector3 to = target - eye;
            dist = to.magnitude;
            float range = sightRange;
            bool night = DayNight.I != null && DayNight.I.IsNight;
            if (night && !player.FlashlightOn) range *= 0.55f;
            if (player.FlashlightOn && night) range *= 1.35f;
            if (player.IsCrouching) range *= 0.65f;
            if (dist > range) return false;
            float ang = Vector3.Angle(transform.forward, to);
            if (ang > 65f && dist > 4f) return false;
            return !Physics.Linecast(eye, target, ~((1 << Layers.Player) | (1 << Layers.Viewmodel) | (1 << EnemyLayer) | (1 << 1)), QueryTriggerInteraction.Ignore);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (state == AIState.Dead) { DeadUpdate(dt); return; }
            if (GameManager.I != null && GameManager.I.State != GameState.Playing) { rig.Animate(0f, 0f, dt); return; }
            if (player == null) player = PlayerController.I;
            if (!EnsureAgent()) { rig.Animate(0f, 0f, dt); return; }

            cooldown -= dt; recentDamage = Mathf.Max(0f, recentDamage - dt * 30f);
            voiceT -= dt;
            if (voiceT <= 0f)
            {
                voiceT = Random.Range(4f, 9f);
                if (type == EnemyType.Creature || isBoss) Vocal(state == AIState.Chase ? SoundBank.I?.CreatureGrowl : (Random.value < 0.3f ? SoundBank.I?.CreatureShriek : SoundBank.I?.CreatureGrowl), isBoss ? 1f : 0.7f);
                else if (!IsHuman) Vocal(SoundBank.I?.PossessedGroan, 0.75f);
            }

            perceiveT -= dt;
            bool sees = false; float dist = float.MaxValue;
            if (perceiveT <= 0f || state == AIState.Chase || state == AIState.Attack)
            {
                perceiveT = 0.2f;
                sees = CanSeePlayer(out dist);
                if (sees)
                {
                    lastKnown = player.transform.position; lostT = 6f;
                    if (state == AIState.Patrol || state == AIState.Investigate) Alert();
                }
            }
            if (player != null) dist = Vector3.Distance(transform.position, player.transform.position);

            float animSpeed = agent.enabled ? agent.velocity.magnitude / runSpeed : 0.8f;
            float attackPhase = 0f; bool aiming = false;

            switch (state)
            {
                case AIState.Patrol: PatrolUpdate(dt); break;
                case AIState.Investigate:
                    agent.speed = walkSpeed * 1.5f;
                    if (repathT <= 0f) { agent.SetDestination(lastKnown); repathT = 0.5f; }
                    lostT -= dt;
                    if (lostT <= 0f || (!agent.pathPending && agent.remainingDistance < 1.2f)) { state = AIState.Patrol; waitT = 2f; }
                    break;
                case AIState.Chase:
                    ChaseUpdate(dt, sees, dist);
                    break;
                case AIState.Attack:
                    attackT += dt / attackTime;
                    attackPhase = Mathf.Clamp01(attackT);
                    aiming = ranged;
                    agent.isStopped = true;
                    Face(player.transform.position, dt * 8f);
                    if (ranged) RangedAttack(); else MeleeAttack();
                    if (attackT >= 1f)
                    {
                        agent.isStopped = false; state = AIState.Chase; cooldown = ranged ? (veteran ? Random.Range(0.7f, 1.4f) : Random.Range(1.2f, 2.2f)) : Random.Range(0.3f, 0.8f); attackT = -1f;
                        if (gunBusy > 0f) { cooldown = Mathf.Max(cooldown, gunBusy - attackTime * 0.45f); gunBusy = 0f; }   // bolt or reload still under way
                        if (tactical) TacticalAfterAttack();
                    }
                    break;
                case AIState.Leap:
                    leapT += dt / 0.55f;
                    {
                        float k = Mathf.Clamp01(leapT);
                        Vector3 p = Vector3.Lerp(leapFrom, leapTo, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.6f;
                        transform.position = p;
                        attackPhase = 0.3f + k * 0.4f;
                        if (k >= 1f)
                        {
                            agent.enabled = true; agent.Warp(leapTo);
                            if (player != null && Vector3.Distance(player.transform.position, transform.position) < 2.6f)
                                player.TakeDamage(new DamageInfo { amount = attackDamage * 1.3f, point = transform.position + Vector3.up, direction = transform.forward, source = gameObject });
                            state = AIState.Chase; cooldown = 1.5f;
                        }
                    }
                    break;
                case AIState.Charge:
                    chargeT -= dt;
                    agent.speed = runSpeed * 2.3f; agent.acceleration = 60f;
                    if (repathT <= 0f) { agent.SetDestination(leapTo); repathT = 0.1f; }
                    animSpeed = 1.4f;
                    if (player != null && Vector3.Distance(player.transform.position, transform.position) < 3.2f && !hitApplied)
                    {
                        hitApplied = true;
                        player.TakeDamage(new DamageInfo { amount = 34f, point = transform.position + Vector3.up * 1.5f, direction = transform.forward, source = gameObject });
                        player.Shake(0.8f);
                    }
                    if (chargeT <= 0f || (!agent.pathPending && agent.remainingDistance < 1f)) { state = AIState.Chase; agent.acceleration = 30f; cooldown = 2f; }
                    break;
                case AIState.Retreat:
                    retreatT -= dt;
                    agent.speed = runSpeed;
                    if (retreatT <= 0f) state = AIState.Chase;
                    break;
                case AIState.Stagger:
                    staggerT -= dt;
                    agent.isStopped = true;
                    if (staggerT <= 0f) { agent.isStopped = false; state = AIState.Chase; }
                    break;
                case AIState.Cover:
                case AIState.Flank:
                case AIState.Flee:
                    TacticalStateUpdate(dt, sees, dist, ref animSpeed, ref aiming);
                    break;
            }
            repathT -= dt;

            // face movement direction
            if (state != AIState.Attack && state != AIState.Leap && agent.enabled && agent.velocity.sqrMagnitude > 0.1f)
                Face(transform.position + agent.velocity, dt * 8f);

            rig.crawl = Mathf.MoveTowards(rig.crawl, (type == EnemyType.Creature && state == AIState.Chase && animSpeed > 0.6f) ? 1f : 0f, dt * 3f);
            rig.Animate(animSpeed, attackPhase, dt, aiming || (ranged && state == AIState.Chase && sees));

            // leash: give up if dragged too far from home
            if ((transform.position - home).magnitude > leashRange && state == AIState.Chase && dist > 30f) { state = AIState.Patrol; }
            if (tactical) TacticalLate(dt);
        }

        void Face(Vector3 target, float k)
        {
            Vector3 d = (target - transform.position).Flat();
            if (d.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Mathf.Clamp01(k));
        }

        void PatrolUpdate(float dt)
        {
            agent.speed = walkSpeed;
            agent.isStopped = false;
            if (waitT > 0f) { waitT -= dt; return; }
            if (!agent.pathPending && agent.remainingDistance < 1f)
            {
                Vector3 next;
                if (patrol != null && patrol.Length > 0) { next = patrol[patrolIdx % patrol.Length]; patrolIdx++; }
                else
                {
                    Vector2 r = Random.insideUnitCircle * 14f;
                    next = home + new Vector3(r.x, 0, r.y);
                }
                if (NavMesh.SamplePosition(next, out var hit, 6f, NavMesh.AllAreas)) agent.SetDestination(hit.position);
                waitT = Random.Range(1f, 4f);
            }
        }

        void ChaseUpdate(float dt, bool sees, float dist)
        {
            if (player == null || player.IsDead) { state = AIState.Patrol; SetCrouch(false); return; }
            agent.isStopped = false;
            agent.speed = runSpeed;
            if (tactical && TacticalChase(dt, sees, dist)) return;
            if (!sees) { lostT -= dt; if (lostT <= 0f) { state = AIState.Investigate; lostT = 10f; return; } }
            Vector3 target = sees ? player.transform.position : lastKnown;

            if (ranged)
            {
                // keep a firing distance
                if (sees && dist < 9f)
                {
                    Vector3 away = (transform.position - player.transform.position).Flat().normalized;
                    target = transform.position + away * 5f;
                }
                else if (sees && dist < attackRange) target = transform.position;
                if (repathT <= 0f) { agent.SetDestination(target); repathT = 0.3f; }
                if (sees && dist < attackRange && cooldown <= 0f) BeginAttack();
                return;
            }

            if (repathT <= 0f) { agent.SetDestination(target); repathT = 0.2f; }

            if (isBoss && cooldown <= 0f && sees && dist > 9f && dist < 30f && Random.value < dt * 0.8f)
            {
                state = AIState.Charge; chargeT = 2.2f; hitApplied = false;
                leapTo = player.transform.position + (player.transform.position - transform.position).Flat().normalized * 6f;
                if (NavMesh.SamplePosition(leapTo, out var h, 6f, NavMesh.AllAreas)) leapTo = h.position;
                Vocal(SoundBank.I?.BossRoar, 1f);
                player.Shake(0.4f);
                return;
            }
            if (canLeap && cooldown <= 0f && sees && dist > 4.5f && dist < 10f && Random.value < dt * 1.2f)
            {
                leapFrom = transform.position;
                Vector3 dir = (player.transform.position - transform.position).Flat().normalized;
                leapTo = player.transform.position - dir * 1.2f;
                if (NavMesh.SamplePosition(leapTo, out var h, 3f, NavMesh.AllAreas))
                {
                    leapTo = h.position;
                    agent.enabled = false; state = AIState.Leap; leapT = 0f;
                    Vocal(SoundBank.I?.CreatureAttack, 1f);
                    return;
                }
            }
            if (dist < attackRange && cooldown <= 0f) BeginAttack();
        }

        void BeginAttack()
        {
            state = AIState.Attack; attackT = 0f; hitApplied = false;
            if (!ranged && !IsHuman) Vocal(type == EnemyType.Possessed ? SoundBank.I?.PossessedAttack : SoundBank.I?.CreatureAttack, 0.9f);
        }

        void MeleeAttack()
        {
            if (hitApplied || attackT < 0.5f) return;
            hitApplied = true;
            AudioManager.At(SoundBank.I?.PunchWhoosh, transform.position + Vector3.up, 0.8f);
            if (player == null) return;
            Vector3 to = player.transform.position - transform.position;
            if (to.magnitude < attackRange + 0.7f && Vector3.Angle(transform.forward, to.Flat()) < 70f)
            {
                player.TakeDamage(new DamageInfo { amount = attackDamage * Random.Range(0.85f, 1.15f), point = transform.position + Vector3.up * 1.4f, direction = to.normalized, source = gameObject });
                AudioManager.At(SoundBank.I?.PunchHit, player.transform.position + Vector3.up, 0.9f);
            }
        }

        void RangedAttack()
        {
            if (hitApplied || attackT < 0.55f) return;
            hitApplied = true;
            if (player == null) return;
            Vector3 muzzle = rig.muzzle != null ? rig.muzzle.position : rig.weapon != null ? rig.weapon.position + rig.weapon.forward * 0.2f : transform.position + Vector3.up * 1.4f + transform.forward * 0.5f;
            Vector3 target = player.cam.transform.position - Vector3.up * 0.3f;
            float dist = Vector3.Distance(muzzle, target);
            float hitChance = Mathf.Clamp(0.8f - dist * 0.018f - player.Speed01 * 0.35f - (player.IsCrouching ? 0.15f : 0f), 0.15f, 0.8f);
            if (veteran) hitChance = Mathf.Min(0.85f, hitChance + 0.08f);
            if (tactical && suppressedT > 0f) hitChance *= 0.55f;   // firing blind from behind cover
            bool hit = Random.value < hitChance && !Physics.Linecast(muzzle, target, ~((1 << Layers.Player) | (1 << Layers.Viewmodel) | (1 << EnemyLayer)), QueryTriggerInteraction.Ignore);
            Vector3 end = hit ? target : target + Random.insideUnitSphere * 1.5f + (target - muzzle).normalized * 15f;
            FX.WorldMuzzle(muzzle, (target - muzzle).normalized);
            FX.Tracer(muzzle, end);
            var gk = Gun;
            if (SoundBank.I != null) SoundBank.I.PlayNpcShot(gk, muzzle);
            if (rig.gun != null) gunBusy = rig.gun.OnShot();
            if (hit) player.TakeDamage(new DamageInfo { amount = attackDamage * Random.Range(0.8f, 1.2f), point = muzzle, direction = (target - muzzle).normalized, source = gameObject });
            else if (Physics.Raycast(muzzle, (end - muzzle).normalized, out var h, 60f, ~((1 << Layers.Player) | (1 << Layers.Viewmodel) | (1 << EnemyLayer)), QueryTriggerInteraction.Ignore))
                FX.Impact(h.point, h.normal, SurfaceTag.Of(h.collider), h.collider);
        }

        public void TakeDamage(DamageInfo info)
        {
            if (!IsAlive) return;
            float amt = info.amount;
            health -= amt; recentDamage += amt;
            if (rig != null) rig.Hurt(transform.InverseTransformDirection(info.direction));
            if (state == AIState.Patrol || state == AIState.Investigate || state == AIState.Waiting) Alert();
            if (player != null) lastKnown = player.transform.position;
            lostT = 8f;
            if (health <= 0f) { Die(info); return; }
            if (tactical) TacticalOnHurt(info);
            if (Random.value < 0.5f) Vocal(IsHuman ? SoundBank.I?.HumanPain() : (type == EnemyType.Creature || isBoss ? SoundBank.I?.CreaturePain : SoundBank.I?.PossessedPain), IsHuman ? 0.75f : 0.9f);
            if (!isBoss && (info.melee || info.headshot) && state != AIState.Leap && agent != null && agent.enabled) { state = AIState.Stagger; staggerT = info.melee ? 0.6f : 0.35f; }
            if (type == EnemyType.Creature && recentDamage > 60f && Random.value < 0.35f && agent != null && agent.enabled && state != AIState.Leap)
            {
                Vector3 away = (transform.position - (player != null ? player.transform.position : transform.position)).Flat().normalized;
                if (NavMesh.SamplePosition(transform.position + away * 10f + Random.insideUnitSphere * 4f, out var h, 6f, NavMesh.AllAreas))
                {
                    agent.SetDestination(h.position); state = AIState.Retreat; retreatT = 1.6f; recentDamage = 0f;
                    Vocal(SoundBank.I?.CreatureShriek, 1f);
                }
            }
            if (isBoss)
            {
                float hp = health / maxHealth;
                if ((summonedAt > 0.66f && hp < 0.66f) || (summonedAt > 0.33f && hp < 0.33f))
                {
                    summonedAt = hp;
                    Vocal(SoundBank.I?.BossRoar, 1f);
                    if (player != null) player.Shake(0.7f);
                    for (int i = 0; i < 2; i++)
                    {
                        Vector3 p = transform.position + Quaternion.Euler(0, i * 180f + 90f, 0) * transform.forward * 8f;
                        Spawn(EnemyType.Creature, p, group + "_minion", null, true);
                    }
                    GameEvents.SetFlag("boss_summon");
                    UIManager.I?.Thought("Ele está chamando mais deles!", 3f);
                }
            }
        }

        void Die(DamageInfo info)
        {
            state = AIState.Dead; health = 0f; deadT = 0f; SetCrouch(false);
            if (agent != null) agent.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            foreach (var a in GetComponents<AudioSource>()) if (a != voice) a.Stop();
            rig.Die();
            Vocal(IsHuman ? SoundBank.I?.HumanDeath() : (isBoss ? SoundBank.I?.BossDeath : (type == EnemyType.Creature ? SoundBank.I?.CreatureDeath : SoundBank.I?.PossessedDeath)), IsHuman ? 0.85f : 1f);
            GameEvents.Add("kills");
            if (info.headshot) GameEvents.Add("headshots");
            GameEvents.RaiseEnemyKilled(this);
            onDeath?.Invoke(this);
            // loot
            if ((type == EnemyType.Possessed || type == EnemyType.PossessedGunner || IsHuman) && Random.value < 0.75f) Props.DropAmmo(transform.position + transform.forward * 0.5f, Random.Range(4, 9));
            else if (type == EnemyType.Creature && Random.value < 0.35f) Props.DropAmmo(transform.position, Random.Range(3, 7));
            if (isBoss) { player?.Shake(1f); FX.Burst(transform.position + Vector3.up * 2f, Color.black, 60, 8f); }
        }

        void DeadUpdate(float dt)
        {
            deadT += dt;
            rig.Animate(0f, 0f, dt);
            bool dissolve = type == EnemyType.Creature || isBoss;
            float start = dissolve ? 2.5f : 25f;
            if (deadT > start)
            {
                if (dissolve && Random.value < 0.5f) FX.Smoke(transform.position + Vector3.up * 0.3f + Random.insideUnitSphere * 0.6f, Vector3.up, 1, new Color(0.05f, 0.05f, 0.05f, 0.6f), isBoss ? 1.5f : 0.7f);
                transform.position += Vector3.down * dt * (dissolve ? 0.35f : 0.15f);
                if (deadT > start + 5f) Destroy(gameObject);
            }
        }

        /// <summary>Called when the player respawns at a checkpoint.</summary>
        public void ResetForCheckpoint()
        {
            if (!IsAlive) return;
            health = maxHealth; summonedAt = 1f;
            alerted = false;
            if (agent != null) { agent.enabled = true; if (agent.isOnNavMesh) { agent.Warp(home); agent.isStopped = false; } }
            else transform.position = home;
            state = aggressiveOnSpawn && !isBoss ? AIState.Patrol : AIState.Patrol;
            aggressiveOnSpawn = false;
            SetCrouch(false); coverPos = null; role = 0;
        }
    }
}
