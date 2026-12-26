using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace TheLastCounty
{
    public enum EnemyType { Thug, Gunman, GangBoss, Guard, Police }
    public enum AIState { Waiting, Patrol, Investigate, Chase, Attack, Stagger, Dead, Cover, Flank, Flee }

    /// <summary>
    /// Shared enemy AI: patrol, sight/hearing perception, chase, melee or ranged attacks,
    /// hurt reactions, death and checkpoint reset.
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
        bool ranged;
        float leashRange = 140f;

        Vector3 home; Vector3[] patrol; int patrolIdx; float waitT;
        Vector3 lastKnown; float lostT, perceiveT, repathT, attackT = -1f, cooldown, staggerT, deadT;
        bool hitApplied;
        float gunBusy;
        int burstLeft; float burstT, sightT, strafeT, duckT, limpT; Vector3 strafeTo; bool strafing;
        /// <summary>Chapters 1 and 2: the gang's gunmen get behind things and shoot from there (no fleeing, flanking or radio: the missions count on them).</summary>
        public bool gunfighter;
        bool UsesCover => tactical || gunfighter;
        public static int Bursts, Staggers, Limps, Ducks, Strafes, CoversTaken, LabHits; public static float LabDamage;   // laboratory counters
        AudioSource voice;
        PlayerController player;

        public static int AliveInGroup(string g)
        {
            int n = 0;
            foreach (var e in All) if (e != null && e.IsAlive && e.group == g) n++;
            return n;
        }

        public static int ChasingCount()
        {
            int n = 0;
            foreach (var e in All) if (e != null && (e.state == AIState.Chase || e.state == AIState.Attack)) n++;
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
                // ---- human criminals (Lyle Dawes' gang)
                case EnemyType.Thug:
                    e.rig = EnemyBodies.BuildHuman(go.transform, "thug" + Random.Range(0, 3), 1.0f, false, true) ?? EnemyBodies.BuildFallback(go.transform, Random.Range(0, 4), false);
                    e.maxHealth = 110f; e.walkSpeed = 1.5f; e.runSpeed = 5.0f; e.attackRange = 1.9f; e.attackDamage = 15f; e.attackTime = 0.9f; e.sightRange = 30f;
                    break;
                case EnemyType.Gunman:
                    e.rig = EnemyBodies.BuildHuman(go.transform, "thug" + Random.Range(0, 3), 1.0f, true, true, GroupGun(type, group)) ?? EnemyBodies.BuildFallback(go.transform, Random.Range(0, 4), true);
                    e.maxHealth = 100f; e.walkSpeed = 1.4f; e.runSpeed = 4.2f; e.attackRange = 24f; e.attackDamage = 10f; e.attackTime = 0.65f; e.ranged = true; e.sightRange = 38f; e.gunfighter = true;
                    break;
                // ---- Malcolm Voss's men (chapter 3): veterans who use cover, flank and hold their ground
                case EnemyType.Guard:
                    {
                        var gk = GunFor(type);
                        e.rig = EnemyBodies.BuildHuman(go.transform, Random.value < 0.5f ? "guard0" : "guard1", 1.0f, true, true, gk)
                            ?? EnemyBodies.BuildHuman(go.transform, "thug" + Random.Range(0, 3), 1.0f, true, true, gk) ?? EnemyBodies.BuildFallback(go.transform, Random.Range(0, 4), true);
                    }
                    e.maxHealth = 150f; e.walkSpeed = 1.5f; e.runSpeed = 4.6f; e.attackRange = 30f; e.attackDamage = 12f; e.attackTime = 0.55f; e.ranged = true; e.sightRange = 42f;
                    e.tactical = true; e.veteran = true;
                    break;
                // ---- county police (Living County): only when Harper resists arrest
                case EnemyType.Police:
                    {
                        var gk = GunFor(type);
                        e.rig = EnemyBodies.BuildHuman(go.transform, Random.value < 0.7f ? "ash_guard" : "ash_guardf", 1.0f, true, true, gk)
                            ?? EnemyBodies.BuildHuman(go.transform, "guard0", 1.0f, true, true, gk) ?? EnemyBodies.BuildFallback(go.transform, 0, true);
                    }
                    e.maxHealth = 130f; e.walkSpeed = 1.5f; e.runSpeed = 4.8f; e.attackRange = 28f; e.attackDamage = 9f; e.attackTime = 0.7f; e.ranged = true; e.sightRange = 45f;
                    e.tactical = true;
                    break;
                case EnemyType.GangBoss:
                    e.rig = EnemyBodies.BuildHuman(go.transform, "lyle", 1.0f, true, true, GunFor(type)) ?? EnemyBodies.BuildFallback(go.transform, 0, true);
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
                default: return NpcGun.None;
            }
        }

        /// <summary>One scattergun per gang at most: by chance a whole group could turn up with shotguns and nobody fired more than one shot at a time.</summary>
        static NpcGun GroupGun(EnemyType t, string group)
        {
            var g = GunFor(t);
            if (g == NpcGun.Shotgun && TestGun == NpcGun.None) foreach (var o in All) if (o != null && o.group == group && o.IsAlive && o.Gun == NpcGun.Shotgun) return NpcGun.Pistol;
            return g;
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
            voice.spatialBlend = 1f; voice.minDistance = 2.5f; voice.maxDistance = 45f; voice.rolloffMode = AudioRolloffMode.Logarithmic;
            GameEvents.NoiseMade += OnNoise;
        }

        /// <summary>The nearest walkable place, on the ground when the wanted one is: never the top of a shed, a truck or a canopy next to it.</summary>
        public static bool GroundSpot(Vector3 want, float radius, out NavMeshHit hit)
        {
            if (!NavMesh.SamplePosition(want, out hit, radius, NavMesh.AllAreas)) return false;
            if (want.y - WorldMap.GroundHeight(want.x, want.z) > 1.2f || !Aloft(hit.position)) return true;
            for (float r = 2f; r <= 14f; r += 3f)
                for (int i = 0; i < 8; i++)
                {
                    Vector3 q = want + Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * r; q.y = WorldMap.GroundHeight(q.x, q.z) + 0.1f;
                    if (NavMesh.SamplePosition(q, out var h, 1.5f, NavMesh.AllAreas) && !Aloft(h.position)) { hit = h; return true; }
                }
            Debug.LogWarning("[Inimigo] sem chão livre perto de " + want); return true;
        }
        /// <summary>A place meant for the open air, pushed out through the nearest wall when it falls inside a building.</summary>
        public static Vector2 Outdoors(Vector2 at)
        {
            for (int k = 0; k < 3; k++)
            {
                bool moved = false;
                foreach (var b in BuildingBuilder.Built)
                {
                    var s = b.Key; var r = b.Value.root; if (r == null || (s.pos - at).sqrMagnitude > 900f) continue;
                    Vector3 l = r.InverseTransformPoint(new Vector3(at.x, r.position.y, at.y)); float hx = s.w * 0.5f + 0.5f, zb = s.d * 0.5f + 0.5f, zf = zb + (s.porch ? s.porchDepth : 0f);
                    if (Mathf.Abs(l.x) >= hx || l.z >= zb || l.z <= -zf) continue;
                    float right = hx - l.x, left = hx + l.x, back = zb - l.z, front = zf + l.z, m = Mathf.Min(Mathf.Min(right, left), Mathf.Min(back, front));
                    if (m == front) l.z = -zf - 1.2f; else if (m == right) l.x = hx + 1.2f; else if (m == left) l.x = -hx - 1.2f; else l.z = zb + 1.2f;
                    Vector3 w = r.TransformPoint(l); at = new Vector2(w.x, w.z); moved = true;
                }
                if (!moved) break;
            }
            return at;
        }

        static bool Aloft(Vector3 p) => p.y - WorldMap.GroundHeight(p.x, p.z) > 1.7f;

        bool EnsureAgent()
        {
            if (agent != null && agent.enabled && agent.isOnNavMesh) return true;
            if (!NavReady) return false;
            if (!GroundSpot(transform.position, 8f, out var hit)) return false;
            if (agent == null)
            {
                transform.position = hit.position;
                agent = gameObject.AddComponent<NavMeshAgent>();
                agent.radius = 0.4f; agent.height = 2f;
                agent.acceleration = 30f; agent.angularSpeed = 540f; agent.stoppingDistance = 0.3f;
                agent.autoBraking = true;
                agent.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;
                agent.updateRotation = false;
            }
            else agent.Warp(hit.position);
            home = hit.position;
            if (state == AIState.Waiting) state = aggressiveOnSpawn ? AIState.Chase : AIState.Patrol;
            if (aggressiveOnSpawn) { lastKnown = player != null ? player.transform.position : home; }
            return agent.isOnNavMesh;
        }

        void OnNoise(Vector3 pos, float radius)
        {
            if (tactical && IsAlive && radius >= 60f) TacticalOnGunfire(pos, radius);
            if (!IsAlive || state == AIState.Chase || state == AIState.Cover || state == AIState.Flank || state == AIState.Flee || state == AIState.Attack) return;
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
            Vector3 eye = transform.position + Vector3.up * 1.7f;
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

            cooldown -= dt;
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
                        agent.isStopped = false; state = AIState.Chase; cooldown = ranged ? (veteran ? Random.Range(0.7f, 1.4f) : Random.Range(1.3f, 2.4f)) : Random.Range(0.3f, 0.8f); attackT = -1f;
                        if (gunBusy > 0f) { cooldown = Mathf.Max(cooldown, gunBusy - attackTime * 0.45f); gunBusy = 0f; }   // bolt or reload still under way
                        if (UsesCover) TacticalAfterAttack();
                    }
                    break;
                case AIState.Stagger:
                    staggerT -= dt;
                    agent.isStopped = true;
                    if (staggerT <= 0f) { agent.isStopped = false; state = AIState.Chase; SetCrouch(false); }
                    break;
                case AIState.Cover:
                case AIState.Flank:
                case AIState.Flee:
                    TacticalStateUpdate(dt, sees, dist, ref animSpeed, ref aiming);
                    break;
            }
            repathT -= dt;
            sightT = sees ? sightT + dt : state == AIState.Attack || state == AIState.Cover ? sightT : 0f;
            if (limpT > 0f) limpT -= dt;
            if (duckT > 0f) { duckT -= dt; if (duckT <= 0f || state != AIState.Chase) { duckT = 0f; if (state != AIState.Cover) SetCrouch(false); if (agent.enabled && state == AIState.Chase) agent.isStopped = false; } }

            // face movement direction
            bool fighting = ranged && player != null && state == AIState.Chase && sees && dist < attackRange;
            bool back = false;
            if (fighting)
            {
                // eyes and gun stay on Harper: sideways steps turn the hips half way, going back he walks backwards
                Vector3 to = (player.transform.position - transform.position).Flat(), v = agent.enabled ? agent.velocity.Flat() : Vector3.zero;
                float a = v.sqrMagnitude > 0.1f ? Vector3.SignedAngle(to, v, Vector3.up) : 0f; back = Mathf.Abs(a) > 115f;
                if (back) a = Mathf.DeltaAngle(180f, a);
                Face(transform.position + Quaternion.AngleAxis(Mathf.Clamp(a, -48f, 48f), Vector3.up) * to, dt * 8f);
            }
            else if (state != AIState.Attack && agent.enabled && agent.velocity.sqrMagnitude > 0.1f)
                Face(transform.position + agent.velocity, dt * 8f);
            if (rig.human != null) rig.human.locoSign = back ? -1f : 1f;

            rig.Animate(animSpeed, attackPhase, dt, aiming || (ranged && state == AIState.Chase && sees));

            // leash: give up if dragged too far from home
            if ((transform.position - home).magnitude > leashRange && state == AIState.Chase && dist > 30f) { state = AIState.Patrol; }
            if (UsesCover) TacticalLate(dt);
            Plant(dt);
        }

        /// <summary>The walkable mesh runs up to 20 cm above slabs and kerbs: the man is lowered onto what is really under his feet.</summary>
        float plantT, plantTo;
        void Plant(float dt)
        {
            if (agent == null || !agent.enabled) return;
            plantT -= dt;
            if (plantT <= 0f)
            {
                plantT = 0.12f;
                if (Physics.Raycast(transform.position + Vector3.up * 0.7f, Vector3.down, out var h, 1.3f, CoverMask, QueryTriggerInteraction.Ignore)) plantTo = Mathf.Clamp(agent.baseOffset - (transform.position.y - h.point.y), -0.35f, 0.1f);
                else plantTo = 0f;
            }
            agent.baseOffset = Mathf.MoveTowards(agent.baseOffset, plantTo, dt * 0.9f);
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
            if (gunfighter && !tactical && TacticalChase(dt, sees, dist)) return;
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
                else if (sees && dist < attackRange) target = Strafe(dt);
                if (duckT > 0f) { agent.isStopped = true; return; }
                if (strafing) agent.speed = walkSpeed * 1.5f;
                if (limpT > 0f) agent.speed *= 0.5f;
                if (repathT <= 0f) { agent.SetDestination(target); repathT = 0.3f; }
                if (sees && dist < attackRange && cooldown <= 0f) BeginAttack();
                return;
            }

            if (repathT <= 0f) { agent.SetDestination(target); repathT = 0.2f; }

            if (dist < attackRange && cooldown <= 0f) BeginAttack();
        }

        void BeginAttack()
        {
            state = AIState.Attack; attackT = 0f; hitApplied = false;
        }

        /// <summary>In the open he does not stand like a target: a few steps to one side, a pause, a few to the other.</summary>
        Vector3 Strafe(float dt)
        {
            strafeT -= dt;
            if (strafeT <= 0f)
            {
                strafing = !strafing && !(limpT > 0f); strafeT = strafing ? Random.Range(1.2f, 2.4f) : Random.Range(0.6f, 1.6f);
                if (strafing)
                {
                    Vector3 to = (player.transform.position - transform.position).Flat().normalized, side = Vector3.Cross(Vector3.up, to) * (Random.value < 0.5f ? -1f : 1f);
                    Vector3 want = transform.position + side * Random.Range(2f, 4f) + to * Random.Range(-0.8f, 0.8f);
                    if (NavMesh.SamplePosition(want, out var h, 1.2f, NavMesh.AllAreas) && !NavMesh.Raycast(transform.position, h.position, out _, NavMesh.AllAreas)) { strafeTo = h.position; Strafes++; } else strafing = false;
                }
            }
            if (strafing && (transform.position - strafeTo).Flat().sqrMagnitude < 0.2f) strafing = false;
            return strafing ? strafeTo : transform.position;
        }

        /// <summary>The player's bullet went by: the men it passed close to duck or lose the shot.</summary>
        public static void BulletPassed(Vector3 from, Vector3 to)
        {
            Vector3 ab = to - from; float len = ab.sqrMagnitude; if (len < 1f) return;
            foreach (var e in All)
            {
                if (e == null || !e.IsAlive || !e.ranged) continue;
                Vector3 c = e.transform.position + Vector3.up * 1.3f; float k = Mathf.Clamp01(Vector3.Dot(c - from, ab) / len);
                if (k < 0.02f || (from + ab * k - c).sqrMagnitude > 1.6f * 1.6f) continue;
                e.OnBulletClose();
            }
        }
        void OnBulletClose()
        {
            if (state != AIState.Chase && state != AIState.Attack && state != AIState.Cover) return;
            float nerve = veteran ? 0.25f : type == EnemyType.GangBoss ? 0.2f : 0.55f;
            if (UsesCover) { suppressedT = Mathf.Max(suppressedT, veteran ? 0.4f : 0.9f); coverCheckT = Mathf.Min(coverCheckT, 0.1f); }
            if (state == AIState.Cover || duckT > 0f || Random.value > nerve) return;
            duckT = Random.Range(0.45f, 1f); burstLeft = 0; Ducks++;
            if (state == AIState.Attack) { state = AIState.Chase; attackT = -1f; cooldown = Mathf.Max(cooldown, Random.Range(0.5f, 1f)); if (agent.enabled) agent.isStopped = false; }
            SetCrouch(true);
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
            if (attackT < 0.55f || player == null) return;
            if (!hitApplied)
            {
                hitApplied = true;
                // handguns: one to three shots with an uneven rhythm; shotgun and bolt rifle: one and work the action
                burstLeft = Gun == NpcGun.Pistol || Gun == NpcGun.None ? (veteran || type == EnemyType.GangBoss ? Random.Range(2, 4) : Random.Range(1, 4)) : 1;
                burstT = 0f; if (burstLeft > 1) Bursts++; burstSize = burstLeft;
            }
            if (burstLeft <= 0) return;
            burstT -= Time.deltaTime;
            if (burstT > 0f) { attackT = Mathf.Min(attackT, 0.6f); return; }
            burstLeft--; burstT = Random.Range(0.2f, 0.42f);
            FireOnce();
            if (gunBusy > 0f) burstLeft = 0;      // empty: he has to reload
            if (burstLeft > 0) attackT = Mathf.Min(attackT, 0.6f);
        }
        int burstSize = 1;

        void FireOnce()
        {
            Vector3 muzzle = rig.muzzle != null ? rig.muzzle.position : rig.weapon != null ? rig.weapon.position + rig.weapon.forward * 0.2f : transform.position + Vector3.up * 1.4f + transform.forward * 0.5f;
            Vector3 target = player.cam.transform.position - Vector3.up * 0.3f;
            float dist = Vector3.Distance(muzzle, target);
            float hitChance = Mathf.Clamp(0.8f - dist * 0.018f - player.Speed01 * 0.35f - (player.IsCrouching ? 0.15f : 0f), 0.15f, 0.8f);
            if (veteran) hitChance = Mathf.Min(0.85f, hitChance + 0.08f);
            if (UsesCover && suppressedT > 0f) hitChance *= 0.55f;   // firing blind from behind cover
            // the danger per attack is the old one, spread over the shots of the burst; the first shot after seeing Harper is the worst aimed
            hitChance *= burstSize == 1 ? 1f : burstSize == 2 ? 0.62f : 0.48f;
            if (sightT < 0.9f && type != EnemyType.GangBoss) hitChance *= 0.45f;
            bool hit = Random.value < hitChance && !Physics.Linecast(muzzle, target, ~((1 << Layers.Player) | (1 << Layers.Viewmodel) | (1 << EnemyLayer)), QueryTriggerInteraction.Ignore);
            Vector3 off = Random.insideUnitSphere * 1.3f; off += off.normalized * 0.25f;   // a miss passes by, it does not go through him
            Vector3 end = hit ? target : target + off + (target + off - muzzle).normalized * 15f;
            FX.WorldMuzzle(muzzle, (target - muzzle).normalized, Gun);
            FX.Tracer(muzzle, end);
            var gk = Gun;
            if (SoundBank.I != null) SoundBank.I.PlayNpcShot(gk, muzzle);
            if (rig.gun != null) gunBusy = rig.gun.OnShot();
            if (!hit) SoundBank.I?.BulletPass(muzzle, end);
            float dealt = attackDamage * Random.Range(0.8f, 1.2f); if (hit) { LabHits++; LabDamage += dealt; }
            if (hit) player.TakeDamage(new DamageInfo { amount = dealt, point = muzzle, direction = (target - muzzle).normalized, source = gameObject });
            else if (Physics.Raycast(muzzle, (end - muzzle).normalized, out var h, 60f, ~((1 << Layers.Player) | (1 << Layers.Viewmodel) | (1 << EnemyLayer)), QueryTriggerInteraction.Ignore))
                FX.Impact(h.point, h.normal, SurfaceTag.Of(h.collider), h.collider);
        }

        public void TakeDamage(DamageInfo info)
        {
            if (!IsAlive) return;
            float amt = info.amount;
            health -= amt;
            if (rig != null) rig.Hurt(transform.InverseTransformDirection(info.direction));
            if (state == AIState.Patrol || state == AIState.Investigate || state == AIState.Waiting) Alert();
            if (player != null) lastKnown = player.transform.position;
            lostT = 8f;
            if (health <= 0f) { Die(info); return; }
            if (tactical) TacticalOnHurt(info);
            if (Random.value < 0.5f) Vocal(SoundBank.I?.HumanPain(), 0.75f);
            HitReaction(info, amt);
        }

        /// <summary>Where it hit decides what it does: a leg slows him down, an arm throws his aim off, a heavy hit to the body stops him for a moment.</summary>
        void HitReaction(DamageInfo info, float amt)
        {
            if (agent == null || !agent.enabled) return;
            int zone = info.headshot ? 0 : HitZone(info.point);   // 0 head, 1 body, 2 arm, 3 leg
            if (rig != null && rig.gun != null) rig.gun.Flinch(zone == 2 ? 1f : 0.6f);
            burstLeft = 0; if (duckT > 0f) { duckT = 0f; SetCrouch(false); }
            if (zone == 2) cooldown = Mathf.Max(cooldown, Random.Range(0.7f, 1.2f));
            if (zone == 3) { limpT = Random.Range(3f, 5f); strafing = false; Limps++; }
            bool boss = type == EnemyType.GangBoss;
            float stop = info.melee ? 0.6f : info.headshot ? 0.35f : boss ? 0f : amt >= maxHealth * 0.4f ? 0.55f : zone == 3 ? 0.4f : Random.value < (veteran ? 0.25f : 0.5f) ? 0.28f : 0f;
            if (stop <= 0f) return;
            Staggers++; state = AIState.Stagger; staggerT = stop; attackT = -1f; SetCrouch(zone == 3 && !info.melee && Random.value < 0.6f);
        }

        int HitZone(Vector3 p)
        {
            var b = rig != null && rig.human != null ? rig.human.body : null; if (b == null || b.shinL == null || b.foreL == null || b.handL == null || b.footL == null) return 1;
            float Seg(Transform x, Transform y) { Vector3 d = y.position - x.position; float k = Mathf.Clamp01(Vector3.Dot(p - x.position, d) / Mathf.Max(0.0001f, d.sqrMagnitude)); return (x.position + d * k - p).magnitude; }
            float legs = Mathf.Min(Mathf.Min(Seg(b.thighL, b.shinL), Seg(b.thighR, b.shinR)), Mathf.Min(Seg(b.shinL, b.footL), Seg(b.shinR, b.footR))) - 0.075f;
            float arms = Mathf.Min(Mathf.Min(Seg(b.armL, b.foreL), Seg(b.armR, b.foreR)), Mathf.Min(Seg(b.foreL, b.handL), Seg(b.foreR, b.handR))) - 0.06f;
            float trunk = Mathf.Min(Seg(b.root, b.spine) - 0.17f, b.neck != null ? Seg(b.spine, b.neck) - 0.18f : 9f);
            return trunk <= legs && trunk <= arms ? 1 : arms < legs ? 2 : 3;
        }

        void Die(DamageInfo info)
        {
            state = AIState.Dead; health = 0f; deadT = 0f; SetCrouch(false);
            Vector3 vel = agent != null && agent.enabled ? agent.velocity : Vector3.zero;
            if (agent != null) agent.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            foreach (var a in GetComponents<AudioSource>()) if (a != voice) a.Stop();
            var dropped = rig.gun != null && !rig.gun.Released && rig.gun.gun != null ? rig.gun.gun : null;
            Vector3 dir = info.direction.sqrMagnitude > 0.01f ? info.direction.normalized : -transform.forward;
            rig.Die(vel, info.point.sqrMagnitude > 0.01f ? info.point : transform.position + Vector3.up * 1.3f, dir, info.melee ? 1.6f : Mathf.Lerp(1.6f, 4f, Mathf.InverseLerp(20f, 120f, info.amount)));
            if (!info.headshot) Vocal(SoundBank.I?.HumanDeath(), 0.85f);
            GameEvents.Add("kills");
            if (info.headshot) GameEvents.Add("headshots");
            GameEvents.RaiseEnemyKilled(this);
            onDeath?.Invoke(this);
            // loot
            if (Random.value < 0.75f)
            {
                int n = Random.Range(4, 9); var dg = dropped != null ? dropped.GetComponent<DroppedGun>() : null;
                if (dg != null) dg.Fill(n); else Props.DropAmmo(transform.position + transform.forward * 0.5f, n);
            }
        }

        void DeadUpdate(float dt)
        {
            deadT += dt;
            rig.Animate(0f, 0f, dt);
            const float start = 25f;
            if (deadT > start)
            {
                transform.position += Vector3.down * dt * 0.15f;
                if (deadT > start + 5f) Destroy(gameObject);
            }
        }

        /// <summary>Called when the player respawns at a checkpoint.</summary>
        public void ResetForCheckpoint()
        {
            if (!IsAlive) return;
            health = maxHealth;
            if (agent != null) { agent.enabled = true; if (agent.isOnNavMesh) { agent.Warp(home); agent.isStopped = false; } }
            else transform.position = home;
            state = AIState.Patrol;
            aggressiveOnSpawn = false;
            SetCrouch(false); coverPos = null; role = 0;
        }
    }
}
