using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace TheLastCounty
{
    /// <summary>
    /// Tactical behaviour for the armed men of chapter 3 (enemies spawned with <see cref="tactical"/>; the gunmen of chapters 1–2,
    /// <see cref="gunfighter"/>, only use the cover part, they never flank or run away): low cover with crouch-and-peek, reaction to gunfire, a flanker per group, area defence, group
    /// alerts and street thugs that break and run when the fight turns. Veterans (<see cref="EnemyType.Guard"/>) hold their
    /// ground longer, shoot sooner and straighter.
    /// </summary>
    public partial class EnemyBase
    {
        public bool tactical, veteran;
        /// <summary>Area this man defends (he will not chase past it).</summary>
        public Vector3? defendPos; public float defendRadius = 25f;
        /// <summary>Raised when a tactical enemy flees out of the fight (missions count him as gone).</summary>
        public static int Fled;

        Vector3? coverPos; float coverT, coverCheckT, suppressedT, peekT, flankT, fleeT;
        int role;                    // 0 rifleman, 1 flanker
        bool crouchNow, inCover;
        Vector3 flankPos;
        static readonly RaycastHit[] hitBuf = new RaycastHit[4];

        const int CoverMask = ~((1 << Layers.Player) | (1 << Layers.Viewmodel) | (1 << EnemyLayer) | (1 << 1));

        void SetCrouch(bool c)
        {
            crouchNow = c;
            if (rig != null && rig.human != null) rig.human.crouched = c;
        }

        Vector3 PlayerEye => player != null ? player.cam.transform.position : transform.position;

        bool Blocked(Vector3 from, Vector3 to) => Physics.Linecast(from, to, CoverMask, QueryTriggerInteraction.Ignore);

        /// <summary>A point where a crouching man is hidden from the player but standing up gives him a shot (cars, crates, low walls).</summary>
        bool FindCover(out Vector3 best)
        {
            best = Vector3.zero;
            if (player == null) return false;
            Vector3 eye = PlayerEye;
            Vector3 me = transform.position;
            Vector3 toP = (player.transform.position - me).Flat();
            float pd = toP.magnitude; if (pd < 0.1f) return false;
            Vector3 fwd = toP / pd;
            float bestScore = float.MinValue; bool found = false;
            for (int i = 0; i < 16; i++)
            {
                float a = (i / 16f) * 360f;
                float r = i % 2 == 0 ? 5f : 10f;
                Vector3 cand = me + Quaternion.Euler(0, a, 0) * Vector3.forward * r;
                if (defendPos.HasValue && (cand - defendPos.Value).Flat().magnitude > defendRadius) continue;
                if (!NavMesh.SamplePosition(cand, out var h, 2f, NavMesh.AllAreas)) continue;
                Vector3 c = h.position;
                float d = Vector3.Distance(c, player.transform.position);
                if (d < 6f || d > attackRange + 4f) continue;
                if (!Blocked(c + Vector3.up * 0.9f, eye)) continue;               // crouched: hidden
                bool peek = !Blocked(c + Vector3.up * 1.7f, eye);                  // standing: line of fire
                float score = (peek ? 6f : 0f) - Vector3.Distance(c, me) * 0.4f + Vector3.Dot((c - me).Flat().normalized, fwd) * 1.5f;
                // do not bunch up behind the same box
                foreach (var o in All)
                    if (o != null && o != this && o.IsAlive && o.coverPos.HasValue && (o.coverPos.Value - c).sqrMagnitude < 4f) score -= 8f;
                if (score > bestScore) { bestScore = score; best = c; found = true; }
            }
            return found && bestScore > -2f;
        }

        /// <summary>Ranged tactical chase. Returns true when it handled the frame.</summary>
        bool TacticalChase(float dt, bool sees, float dist)
        {
            // street thugs break and run when hurt badly or when their friends are down
            if (tactical && !veteran && ShouldFlee()) { BeginFlee(); return true; }
            if (!ranged) { SetCrouch(false); return false; }

            coverCheckT -= dt;
            if (role == 1 && flankT <= 0f && sees && dist > 10f && Random.value < dt * 0.4f && TryFlank()) return true;
            if (coverCheckT <= 0f)
            {
                coverCheckT = veteran ? Random.Range(1.2f, 2.2f) : Random.Range(2f, 3.5f);
                bool exposed = sees || suppressedT > 0f;
                if (exposed && (!coverPos.HasValue || !Blocked(coverPos.Value + Vector3.up * 0.9f, PlayerEye)) && FindCover(out var c))
                {
                    coverPos = c; inCover = false; state = AIState.Cover; coverT = 0f; CoversTaken++;
                    agent.SetDestination(c);
                    SetCrouch(false);
                    return true;
                }
            }
            if (coverPos.HasValue && (transform.position - coverPos.Value).Flat().magnitude < 1.2f)
            {
                state = AIState.Cover; inCover = true;
                return true;
            }
            if (duckT <= 0f) SetCrouch(false);
            return false;
        }

        bool ShouldFlee()
        {
            if (fleeT > 0f) return false;
            float hp = health / maxHealth;
            int alive = 0, total = 0;
            foreach (var o in All) if (o != null && o.group == group) { total++; if (o.IsAlive) alive++; }
            bool routed = total >= 3 && alive <= total / 3;
            if ((hp < 0.35f && Random.value < 0.012f) || (routed && Random.value < 0.01f)) return true;
            return false;
        }

        void BeginFlee()
        {
            state = AIState.Flee; fleeT = 14f; SetCrouch(false); coverPos = null;
            Vector3 away = (transform.position - PlayerEye).Flat().normalized;
            Vector3 dest = transform.position + away * 40f + Random.insideUnitSphere.Flat() * 10f;
            if (NavMesh.SamplePosition(dest, out var h, 12f, NavMesh.AllAreas)) agent.SetDestination(h.position);
            Vocal(SoundBank.I?.PlayerHurt, 0.5f);
        }

        bool TryFlank()
        {
            if (player == null) return false;
            Vector3 p = player.transform.position;
            Vector3 toMe = (transform.position - p).Flat().normalized;
            Vector3 side = Vector3.Cross(Vector3.up, toMe) * (Random.value < 0.5f ? 1f : -1f);
            Vector3 cand = p + (toMe * 0.4f + side).normalized * Random.Range(12f, 17f);
            if (defendPos.HasValue && (cand - defendPos.Value).Flat().magnitude > defendRadius + 8f) return false;
            if (!NavMesh.SamplePosition(cand, out var h, 4f, NavMesh.AllAreas)) return false;
            flankPos = h.position; flankT = 12f; state = AIState.Flank; SetCrouch(false); coverPos = null;
            agent.SetDestination(flankPos);
            return true;
        }

        void TacticalStateUpdate(float dt, bool sees, float dist, ref float animSpeed, ref bool aiming)
        {
            if (player == null || player.IsDead) { state = AIState.Patrol; SetCrouch(false); return; }
            switch (state)
            {
                case AIState.Cover:
                    agent.speed = runSpeed; agent.isStopped = false;
                    if (!coverPos.HasValue) { state = AIState.Chase; return; }
                    if (!inCover)
                    {
                        if (repathT <= 0f) { agent.SetDestination(coverPos.Value); repathT = 0.4f; }
                        if ((transform.position - coverPos.Value).Flat().magnitude < 1.2f) { inCover = true; coverT = Random.Range(0.8f, 2.2f); peekT = 0f; }
                        else if (sees && dist < attackRange && cooldown <= 0f && veteran && Random.value < dt * 1.5f) { BeginAttack(); return; }   // returns fire while moving up
                        return;
                    }
                    // in cover: stay low, then rise and shoot
                    agent.isStopped = true;
                    Face(player.transform.position, dt * 6f);
                    coverT -= dt;
                    bool low = coverT > 0f || suppressedT > 0f;
                    SetCrouch(low);
                    aiming = !low;
                    if (!low)
                    {
                        peekT += dt;
                        bool los = !Blocked(transform.position + Vector3.up * 1.7f, PlayerEye);
                        if (los && cooldown <= 0f && dist < attackRange + 4f) { SetCrouch(false); BeginAttack(); return; }
                        if (peekT > 1.2f)
                        {
                            // no shot from here: find another spot or push in
                            if (!los) { coverPos = null; agent.isStopped = false; state = AIState.Chase; SetCrouch(false); return; }
                            coverT = Random.Range(1f, 2.4f); peekT = 0f;
                        }
                    }
                    // cover compromised (player moved round it)
                    if (!Blocked(transform.position + Vector3.up * 0.9f, PlayerEye) && Random.value < dt * 2f)
                    { coverPos = null; inCover = false; agent.isStopped = false; state = AIState.Chase; SetCrouch(false); coverCheckT = 0f; }
                    break;

                case AIState.Flank:
                    agent.speed = runSpeed * 1.05f; agent.isStopped = false;
                    flankT -= dt;
                    if (repathT <= 0f) { agent.SetDestination(flankPos); repathT = 0.5f; }
                    if (flankT <= 0f || (!agent.pathPending && agent.remainingDistance < 1.5f))
                    {
                        state = AIState.Chase; flankT = Random.Range(10f, 16f);   // cooldown before the next flank
                        if (sees && dist < attackRange && cooldown <= 0f) BeginAttack();
                    }
                    break;

                case AIState.Flee:
                    agent.speed = runSpeed * 1.1f; agent.isStopped = false;
                    fleeT -= dt;
                    animSpeed = Mathf.Max(animSpeed, 0.9f);
                    if (!agent.pathPending && agent.remainingDistance < 2f && fleeT > 3f)
                    {
                        Vector3 away = (transform.position - PlayerEye).Flat().normalized;
                        if (NavMesh.SamplePosition(transform.position + away * 30f, out var h, 10f, NavMesh.AllAreas)) agent.SetDestination(h.position);
                    }
                    // got away: out of sight and far, he is gone from the fight
                    if (dist > 50f && !sees)
                    {
                        Fled++; GameEvents.Add("c3_fled");
                        UIManager.I?.Notify("Um capanga fugiu.");
                        state = AIState.Dead; if (agent != null) agent.enabled = false;
                        Destroy(gameObject);
                        return;
                    }
                    if (fleeT <= 0f) { state = AIState.Chase; fleeT = 20f; }   // cornered: fights again
                    break;
            }
        }

        void TacticalAfterAttack()
        {
            if (coverPos.HasValue && (transform.position - coverPos.Value).Flat().magnitude < 1.5f)
            {
                state = AIState.Cover; inCover = true; coverT = veteran ? Random.Range(0.6f, 1.4f) : Random.Range(1.2f, 2.4f); peekT = 0f;
                SetCrouch(true);
            }
        }

        void TacticalOnGunfire(Vector3 pos, float radius)
        {
            if (player == null) return;
            float d = Vector3.Distance(pos, transform.position);
            if (d > radius) return;
            // a shot nearby: duck, and everyone who hears it comes looking
            bool nearMiss = d < 30f;
            if (state == AIState.Patrol || state == AIState.Investigate || state == AIState.Waiting) { lastKnown = pos; Alert(); }
            if (nearMiss) suppressedT = veteran ? 0.6f : 1.4f;
            if (nearMiss && ranged && !inCover && state == AIState.Chase) coverCheckT = 0f;
        }

        void TacticalOnHurt(DamageInfo info)
        {
            suppressedT = Mathf.Max(suppressedT, veteran ? 0.4f : 1f);
            if (ranged && state == AIState.Chase) coverCheckT = 0f;
            if (inCover && coverPos.HasValue && Random.value < 0.5f) { coverPos = null; inCover = false; state = AIState.Chase; SetCrouch(false); coverCheckT = 0f; }
        }

        /// <summary>One man spots Harper: the rest of the group within earshot is told (and one of them is sent round the side).</summary>
        void TacticalAlertGroup()
        {
            int idx = 0;
            foreach (var o in All)
            {
                if (o == null || o == this || !o.IsAlive || o.group != group) continue;
                if ((o.transform.position - transform.position).sqrMagnitude > 45f * 45f) continue;
                if (o.state == AIState.Patrol || o.state == AIState.Investigate || o.state == AIState.Waiting)
                {
                    o.state = AIState.Chase; o.lostT = 10f; o.lastKnown = lastKnown;
                }
                idx++;
            }
            // pick one flanker per group (the first ranged man without a role)
            bool hasFlanker = false;
            foreach (var o in All) if (o != null && o.IsAlive && o.group == group && o.role == 1) hasFlanker = true;
            if (!hasFlanker)
                foreach (var o in All)
                    if (o != null && o.IsAlive && o.group == group && o.ranged && o != this && o.tactical) { o.role = 1; o.flankT = Random.Range(3f, 7f); break; }
        }

        void TacticalLate(float dt)
        {
            suppressedT = Mathf.Max(0f, suppressedT - dt);
            if (state != AIState.Flank) flankT = Mathf.Max(0f, flankT - dt * 0.5f);
            if (state != AIState.Flee) fleeT = Mathf.Max(0f, fleeT - dt);
            if (state != AIState.Cover && state != AIState.Stagger && duckT <= 0f && crouchNow) SetCrouch(false);
            // area defence: guards fall back to what they guard
            if (defendPos.HasValue && state == AIState.Chase && (transform.position - defendPos.Value).Flat().magnitude > defendRadius + 6f)
            {
                coverPos = null;
                agent.SetDestination(defendPos.Value);
                if (repathT <= 0f) repathT = 1f;
            }
        }

        /// <summary>Spawns a tactical enemy (chapter 3).</summary>
        public static EnemyBase SpawnTactical(EnemyType t, Vector3 pos, string group, Vector3[] patrol, bool aggressive, Vector3? defend = null, float defendR = 25f)
        {
            var e = Spawn(t, pos, group, patrol, aggressive);
            e.tactical = true;
            if (t == EnemyType.Guard) e.veteran = true;
            if (defend.HasValue) { e.defendPos = defend; e.defendRadius = defendR; e.leashRange = defendR + 30f; }
            return e;
        }
    }
}
