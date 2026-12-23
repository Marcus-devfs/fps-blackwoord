using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace TheLastCounty
{
    /// <summary>Parts of the county the living systems tell apart (frequency, police response, who hears of what).</summary>
    public enum CountyArea { Blackwood, Ashford, Valley, Wild }

    /// <summary>
    /// Living County 2.0: small shared helpers for the sandbox systems (crime on the roads, the organisation, the law,
    /// the partner, homes, the horse and the pool table). Nothing here touches the campaign: every check that decides
    /// whether something may happen asks first whether a mission fight is going on near the player.
    /// </summary>
    public static class LC
    {
        public const string GroupPrefix = "lc_";
        public static PlayerController P => PlayerController.I;
        public static Vector3 PPos => P != null ? P.transform.position : Vector3.zero;
        public static float Hour => DayNight.I != null ? DayNight.I.hour : 12f;
        public static int Day => DayNight.I != null ? DayNight.I.day : 1;
        public static bool Night => DayNight.I != null && DayNight.I.IsNight;
        public static bool Smoke => SmokeTest.Requested;

        public static bool Playing
        {
            get
            {
                var gm = GameManager.I; var p = P;
                return gm != null && p != null && gm.State == GameState.Playing && !gm.OverlayOpen && !p.IsDead && !SleepSystem.Sleeping && !SaveSystem.Restoring;
            }
        }

        public static CountyArea AreaOf(Vector3 p)
        {
            if (p.z < WorldMap.CoreMinZ) return CountyArea.Valley;
            if (Flat(p, WorldMap.AshTown.XZ()) < 260f) return CountyArea.Ashford;
            if (Flat(p, WorldMap.Town.XZ()) < 230f) return CountyArea.Blackwood;
            return CountyArea.Wild;
        }

        public static string AreaName(CountyArea a) =>
            a == CountyArea.Blackwood ? "Blackwood" : a == CountyArea.Ashford ? "Ashford" : a == CountyArea.Valley ? "Vale do Cedro" : "estradas do condado";

        /// <summary>The two town centres: no gunfight is staged inside them.</summary>
        public static bool InTown(Vector3 p) => Flat(p, WorldMap.Town.XZ()) < 125f || Flat(p, WorldMap.AshTown.XZ()) < 135f;

        public static float Flat(Vector3 a, Vector3 b) { float dx = a.x - b.x, dz = a.z - b.z; return Mathf.Sqrt(dx * dx + dz * dz); }
        public static Vector3 G(Vector2 q, float y = 0f) => WorldMap.Ground(q, y);
        public static Vector2 V2(Vector3 p) => new Vector2(p.x, p.z);

        /// <summary>A campaign fight (any enemy not of ours alive within 300 m, or a boss) or the current objective nearby.</summary>
        public static bool CampaignBusy(Vector3 near, float markerRadius = 180f)
        {
            foreach (var e in EnemyBase.All)
                if (e != null && e.IsAlive && (e.group == null || !e.group.StartsWith(GroupPrefix)) && (e.transform.position - near).sqrMagnitude < 300f * 300f) return true;
            var mm = MissionManager.I;
            if (mm != null && mm.Boss != null) return true;
            var m = mm != null ? mm.MarkerPos : null;
            if (m.HasValue && Flat(m.Value, near) < markerRadius) return true;
            return false;
        }

        public static int OurEnemiesAlive()
        {
            int n = 0;
            foreach (var e in EnemyBase.All) if (e != null && e.IsAlive && e.group != null && e.group.StartsWith(GroupPrefix)) n++;
            return n;
        }

        /// <summary>Whether the player could see this point now (in front, close enough, nothing in between).</summary>
        public static bool Visible(Vector3 p, float range = 170f)
        {
            var pl = P; if (pl == null || pl.cam == null) return false;
            Vector3 eye = pl.cam.transform.position;
            Vector3 to = p + Vector3.up * 1.4f - eye;
            float d = to.magnitude;
            if (d > range) return false;
            if (Vector3.Dot(pl.cam.transform.forward, to / Mathf.Max(0.01f, d)) < 0.25f) return false;
            return !Physics.Linecast(eye, p + Vector3.up * 1.4f, SightMask, QueryTriggerInteraction.Ignore);
        }

        public static int SightMask => ~((1 << Layers.Player) | (1 << Layers.Viewmodel) | (1 << EnemyBase.EnemyLayer) | (1 << 1));

        public static bool LineClear(Vector3 a, Vector3 b) => !Physics.Linecast(a, b, SightMask, QueryTriggerInteraction.Ignore);

        public static bool GoodGround(Vector2 q, float slope = 1.2f)
        {
            if (!FaunaDirector.Walkable(q, false)) return false;
            float h0 = WorldMap.GroundHeight(q.x, q.y), worst = 0f;
            worst = Mathf.Max(worst, Mathf.Abs(WorldMap.GroundHeight(q.x + 4f, q.y) - h0));
            worst = Mathf.Max(worst, Mathf.Abs(WorldMap.GroundHeight(q.x - 4f, q.y) - h0));
            worst = Mathf.Max(worst, Mathf.Abs(WorldMap.GroundHeight(q.x, q.y + 4f) - h0));
            worst = Mathf.Max(worst, Mathf.Abs(WorldMap.GroundHeight(q.x, q.y - 4f) - h0));
            return worst < slope;
        }

        /// <summary>Away from the county's named places (and the story's), the hideouts and the homes Harper can buy.</summary>
        public static bool FarFromPlaces(Vector2 q, float extra = 45f)
        {
            foreach (var l in WorldMap.Locations)
            {
                float r = l.radius + extra;
                if ((l.pos - q).sqrMagnitude < r * r) return false;
            }
            foreach (var s in Discoveries.Sites) if ((V2(s.pos) - q).sqrMagnitude < 50f * 50f) return false;
            foreach (var h in Hideouts.Defs) if ((h.pos - q).sqrMagnitude < 90f * 90f) return false;
            foreach (var h in LcHomes.Defs) if ((V2(h.anchor) - q).sqrMagnitude < 60f * 60f) return false;
            if (WorldMap.InValley(new Vector3(q.x, 0f, q.y)))
                foreach (var poi in WorldMap.Pois) if ((poi.pos - q).sqrMagnitude < 70f * 70f) return false;
            return true;
        }

        static readonly List<(Vector2 p, Vector2 dir)> cand = new List<(Vector2, Vector2)>();

        /// <summary>
        /// A point on a road between <paramref name="minD"/> and <paramref name="maxD"/> from the player, out of sight, far
        /// from the named places, on good ground; ahead of the player (the way she moves or looks) when asked.
        /// </summary>
        public static bool RoadSpot(float minD, float maxD, bool ahead, Rng rng, out Vector2 pt, out Vector2 dir, float placesExtra = 45f)
        {
            pt = Vector2.zero; dir = Vector2.up;
            var pl = P; if (pl == null) return false;
            Vector3 pp = pl.transform.position;
            Vector3 head = pl.InVehicle && pl.InVehicleRef != null ? pl.InVehicleRef.transform.forward : (pl.cam != null ? pl.cam.transform.forward : pl.transform.forward);
            if (pl.InVehicle && pl.InVehicleRef != null && pl.InVehicleRef.SpeedKmh > 15f) head = pl.InVehicleRef.transform.forward * Mathf.Sign(pl.InVehicleRef.ForwardSpeed + 0.01f);
            Vector2 h2 = new Vector2(head.x, head.z).normalized;
            Vector2 p2 = V2(pp);
            cand.Clear();
            foreach (var r in WorldMap.Roads)
            {
                for (int i = 0; i < r.pts.Length - 1; i++)
                {
                    Vector2 a = r.pts[i], b = r.pts[i + 1];
                    // quick reject: the whole segment out of range
                    float sa = (a - p2).magnitude, sb = (b - p2).magnitude, len = (b - a).magnitude;
                    if (Mathf.Min(sa, sb) - len > maxD || Mathf.Max(sa, sb) + len < minD) continue;
                    int n = Mathf.Max(1, Mathf.CeilToInt(len / 18f));
                    Vector2 d = (b - a) / Mathf.Max(0.01f, len);
                    for (int k = 0; k <= n; k++)
                    {
                        Vector2 q = Vector2.Lerp(a, b, k / (float)n);
                        float dist = (q - p2).magnitude;
                        if (dist < minD || dist > maxD) continue;
                        if (ahead && Vector2.Dot((q - p2) / dist, h2) < 0.35f) continue;
                        cand.Add((q, d));
                    }
                }
            }
            for (int tries = 0; tries < 14 && cand.Count > 0; tries++)
            {
                int i = rng.Range(0, cand.Count);
                var c = cand[i]; cand.RemoveAt(i);
                Vector3 w = G(c.p);
                if (!WorldMap.InsideBounds(w) || InTown(w) || !FarFromPlaces(c.p, placesExtra) || Visible(w, 260f)) continue;
                if (WaterNear(c.p)) continue;
                pt = c.p; dir = c.dir;
                return true;
            }
            return false;
        }

        public static bool WaterNear(Vector2 q)
        {
            if (Vector2.Distance(q, WorldMap.Lake) < 70f) return true;
            if (WorldMap.DistanceToRiver(q, out _) < 22f) return true;
            return false;
        }

        /// <summary>A free spot near <paramref name="c"/> on walkable ground (for people placed around an event).</summary>
        public static Vector3 Around(Vector2 c, float r, Rng rng)
        {
            for (int i = 0; i < 10; i++)
            {
                Vector2 q = c + rng.InsideCircle(r);
                if (FaunaDirector.Walkable(q, false)) return G(q);
            }
            return G(c);
        }

        /// <summary>A choice for the player (uses the shop panel: one button per option, each closes it).</summary>
        public static void Choose(string title, string body, params (string label, Action act)[] opts)
        {
            var ui = UIManager.I;
            if (ui == null) { if (opts.Length > 0) opts[opts.Length - 1].act?.Invoke(); return; }
            P?.Weapons?.HolsterNow();
            ui.ShowShop(title, () => body, () =>
            {
                var list = new List<ShopEntry>();
                foreach (var o in opts)
                {
                    var cap = o;
                    list.Add(new ShopEntry { label = cap.label, buy = () => { ui.CloseInquiry(); cap.act?.Invoke(); } });
                }
                return list;
            });
        }

        public static void Say(string who, string text, float t = 4f) { UIManager.I?.Thought(who + ": \"" + text + "\"", t); VoiceDirector.Said(who, text); }
        public static void Think(string text, float t = 4f) => UIManager.I?.Thought(text, t);
        public static void Note(string text) => UIManager.I?.Notify(text);

        public static void Talk(Action done, params DialogueLine[] lines)
        {
            if (UIManager.I == null) { done?.Invoke(); return; }
            P?.Weapons?.HolsterNow();
            UIManager.I.ShowDialogue(lines, done);
        }

        public static bool WeaponOut => P != null && P.Weapons != null && P.Weapons.Current != null;

        public static float Yaw(Vector2 dir) => Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
        public static Vector2 Perp(Vector2 d) => new Vector2(d.y, -d.x);

        public static void SetCount(string key, int v) => GameEvents.Add(key, v - GameEvents.Count(key));

        /// <summary>A spot behind the player, out of sight (for those who follow her).</summary>
        public static bool BehindSpot(float dist, Rng rng, out Vector3 at)
        {
            at = Vector3.zero;
            var pl = P; if (pl == null) return false;
            Vector3 f = pl.InVehicle && pl.InVehicleRef != null ? pl.InVehicleRef.transform.forward : pl.transform.forward;
            f.y = 0f; f.Normalize();
            for (int i = 0; i < 10; i++)
            {
                Vector3 q = pl.transform.position - f * dist + Quaternion.Euler(0, rng.Range(-60f, 60f), 0) * (-f) * rng.Range(0f, 25f);
                Vector2 q2 = V2(q);
                if (!FaunaDirector.Walkable(q2, false)) continue;
                Vector3 w = G(q2);
                if (Visible(w, 400f)) continue;
                at = w; return true;
            }
            return false;
        }
    }

    // ------------------------------------------------------------------ people of the living systems

    /// <summary>
    /// A person staged by the living systems: a modelled human (optionally armed, gun held with both hands) that walks
    /// where it is sent (no navmesh needed: sphere-probe steering, a teleport if it is stuck), looks or aims at a target
    /// and reports hits. Criminals stay actors while a scene plays out and become real enemies when the shooting starts.
    /// </summary>
    public class LcActor : MonoBehaviour, IDamageable
    {
        public static readonly List<LcActor> All = new List<LcActor>();
        public EnemyRig rig; public string label, model; public NpcGun gun = NpcGun.None;
        public float walk = 1.5f, run = 4.6f;
        public Transform aimAt; public bool aiming; public Transform lookAt;
        public Action<LcActor, DamageInfo> onHurt;
        public float health = 100f; public bool dead;
        Vector3 target; bool moving, running; Action arrive; float stuckT, best = float.MaxValue, yaw, steerT; Vector3 steer;
        const int SteerMask = ~((1 << Layers.Player) | (1 << Layers.Viewmodel));

        public bool Moving => moving;

        public static LcActor Create(Transform parent, Vector3 pos, float yaw, string model, NpcGun gun, string label, bool criminal = true)
        {
            var go = new GameObject("Pessoa_" + label);
            go.transform.SetParent(parent, true);
            Physics.SyncTransforms();
            go.transform.position = new Vector3(pos.x, Ext.StandHeight(pos, pos.y + 1f), pos.z);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var a = go.AddComponent<LcActor>();
            a.label = label; a.model = model; a.gun = gun; a.yaw = yaw;
            a.rig = EnemyBodies.BuildHuman(go.transform, model, 1f, false, gun != NpcGun.None, false, criminal, gun);
            if (a.rig == null) a.rig = EnemyBodies.BuildCivilian(go.transform, new Color(0.3f, 0.3f, 0.32f), new Color(0.2f, 0.2f, 0.22f), new Color(0.75f, 0.6f, 0.5f), true, false);
            EnemyBodies.DisableShadowsOnSmallParts(go.transform);
            var col = go.AddComponent<CapsuleCollider>(); col.center = new Vector3(0f, 0.9f, 0f); col.height = 1.8f; col.radius = 0.3f;
            return a;
        }

        void Awake() { All.Add(this); }
        void OnDestroy() { All.Remove(this); }

        public void WalkTo(Vector3 p, Action onArrive = null, bool runIt = false)
        {
            target = p; moving = true; running = runIt; arrive = onArrive; stuckT = 0f; best = float.MaxValue;
        }
        public void Stop() { moving = false; arrive = null; }

        public void Face(Vector3 p) { Vector3 d = p - transform.position; d.y = 0f; if (d.sqrMagnitude > 0.01f) yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }

        public void Teleport(Vector3 p)
        {
            moving = false;
            Physics.SyncTransforms();
            transform.position = new Vector3(p.x, Ext.StandHeight(p, p.y + 1f, transform), p.z);
        }

        Vector3 Steer(Vector3 want)
        {
            if (steerT > 0f) return steer;
            Vector3 o = transform.position + Vector3.up * 0.9f;
            bool Free(Vector3 d) => !Physics.SphereCast(o, 0.28f, d, out _, 0.9f, SteerMask, QueryTriggerInteraction.Ignore);
            if (Free(want)) return want;
            foreach (float a in new[] { 35f, -35f, 70f, -70f, 110f, -110f })
            {
                Vector3 d = Quaternion.Euler(0, a, 0) * want;
                if (Free(d)) { steer = d; steerT = 0.6f; return d; }
            }
            return Vector3.zero;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || dead) { if (rig != null && dead) rig.Animate(0f, 0f, dt); return; }
            steerT -= dt;
            if (moving)
            {
                Vector3 d = target - transform.position; d.y = 0f;
                float dist = d.magnitude;
                if (dist < 0.4f) { moving = false; var a = arrive; arrive = null; a?.Invoke(); }
                else
                {
                    if (dist < best - 0.25f) { best = dist; stuckT = 0f; } else stuckT += dt;
                    if (stuckT > 4f && !LC.Visible(transform.position, 60f)) { Teleport(target); var a = arrive; arrive = null; a?.Invoke(); }
                    else
                    {
                        Vector3 dir = Steer(d / dist);
                        if (dir != Vector3.zero)
                        {
                            Vector3 np = transform.position + dir * Mathf.Min(dist, (running ? run : walk) * dt);
                            np.y = Ext.StandHeight(np, transform.position.y + 0.6f, transform);
                            transform.position = np;
                            if (aimAt == null) yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, 360f * dt);
                        }
                    }
                }
            }
            Transform face = aimAt != null ? aimAt : lookAt;
            if (face != null && (!moving || aimAt != null))
            {
                Vector3 d = face.position - transform.position; d.y = 0f;
                if (d.sqrMagnitude > 0.01f) yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 220f * dt);
            }
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (rig != null)
            {
                if (rig.gun != null) { rig.gun.aimAt = aimAt; }
                if (rig.human != null) rig.human.lookTarget = face;
                rig.Animate(0f, 0f, dt, aiming && aimAt != null);
            }
        }

        public void TakeDamage(DamageInfo info)
        {
            if (dead) return;
            rig?.Hurt(transform.InverseTransformDirection(info.direction));
            if (onHurt != null) onHurt(this, info);
            else { health -= info.amount; if (health <= 0f) Die(); }
        }

        public void Die()
        {
            if (dead) return;
            dead = true; moving = false;
            rig?.Die();
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            Destroy(gameObject, 30f);
        }

        /// <summary>The fight starts: this actor is replaced by a real enemy at the same spot (same model family and gun).</summary>
        public EnemyBase ToEnemy(EnemyType t, string group, bool aggressive = true, Vector3? defend = null)
        {
            var e = EnemyBase.SpawnTactical(t, transform.position, group, null, aggressive, defend, 30f);
            e.transform.rotation = transform.rotation;
            Destroy(gameObject);
            return e;
        }

        /// <summary>One shot at a target (partner, officers): muzzle flash, tracer, the gun's own sound, damage on a hit.</summary>
        public bool ShootAt(Transform t, Vector3 aimPoint, float damage, float hitChance)
        {
            if (rig == null) return false;
            Vector3 muzzle = rig.muzzle != null ? rig.muzzle.position : transform.position + Vector3.up * 1.45f + transform.forward * 0.5f;
            bool clear = LC.LineClear(muzzle, aimPoint);
            bool hit = clear && UnityEngine.Random.value < hitChance;
            Vector3 end = hit ? aimPoint : aimPoint + UnityEngine.Random.insideUnitSphere * 1.2f + (aimPoint - muzzle).normalized * 12f;
            FX.WorldMuzzle(muzzle, (aimPoint - muzzle).normalized);
            FX.Tracer(muzzle, end);
            if (SoundBank.I != null) SoundBank.I.PlayNpcShot(gun == NpcGun.None ? NpcGun.Pistol : gun, muzzle);
            rig.gun?.OnShot();
            if (hit && t != null)
            {
                var dmg = t.GetComponentInParent<IDamageable>();
                dmg?.TakeDamage(new DamageInfo { amount = damage, point = aimPoint, normal = -(aimPoint - muzzle).normalized, direction = (aimPoint - muzzle).normalized, source = gameObject });
            }
            else if (Physics.Raycast(muzzle, (end - muzzle).normalized, out var h, 60f, LC.SightMask, QueryTriggerInteraction.Ignore))
                FX.Impact(h.point, h.normal, SurfaceTag.Of(h.collider), h.collider);
            return hit;
        }
    }

    /// <summary>A parked or moving car of the living systems: follows a polyline on the ground at a speed (no physics).</summary>
    public class LcMover : MonoBehaviour
    {
        public readonly List<Vector3> path = new List<Vector3>();
        public float speed = 14f; public int idx; public bool done = true;
        public Action onArrive;
        public Transform follow; public float followGap = 25f; public float maxSpeed = 30f;
        AudioSource engine; RoadVehicle body; float cur, lat, heldT, pushT;
        /// <summary>Men running from a robbery: they push into the traffic after a second instead of waiting their turn.</summary>
        public bool hurry; public string HeldBy { get; private set; } = "";

        public static LcMover Attach(GameObject car)
        {
            var m = car.GetComponent<LcMover>() ?? car.AddComponent<LcMover>(); m.body = car.GetComponent<RoadVehicle>() ?? RoadVehicle.Tag(car, 5f, 0.95f);
            foreach (var rb in car.GetComponentsInChildren<Rigidbody>()) rb.isKinematic = true;
            if (m.engine == null && SoundBank.I != null && SoundBank.I.EngineLoad != null)
            {
                m.engine = car.AddComponent<AudioSource>();
                m.engine.clip = SoundBank.I.EngineLoad; m.engine.loop = true; m.engine.spatialBlend = 1f; m.engine.minDistance = 4f; m.engine.maxDistance = 90f; m.engine.volume = 0f;
                m.engine.Play();
            }
            return m;
        }

        public void Drive(IList<Vector3> pts, float spd, Action arrive = null)
        {
            path.Clear(); path.AddRange(pts); idx = 0; speed = spd; hurry = false; heldT = pushT = 0f; done = path.Count == 0; onArrive = arrive; follow = null;
            // it stops where nothing else stands (the patrol car used to end its run on top of the parked ones)
            if (path.Count > 1) { Vector3 e = path[path.Count - 1], f = e - path[path.Count - 2]; f.y = 0f; if (f.sqrMagnitude > 0.01f) path[path.Count - 1] = RoadVehicle.Free(e, Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, body.halfLen, body.halfW, transform); }
        }

        public void Follow(Transform t, float gap, float max) { follow = t; followGap = gap; maxSpeed = max; done = false; path.Clear(); }
        public void Halt() { done = true; follow = null; path.Clear(); }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            bool movingNow = false;
            if (follow != null)
            {
                Vector3 to = follow.position - transform.position; to.y = 0f;
                float d = to.magnitude;
                if (d > followGap)
                {
                    float spd = Mathf.Clamp((d - followGap) * 0.9f + 6f, 4f, maxSpeed);
                    Step(transform.position + to / d * Mathf.Min(d - followGap, spd * dt), to / d, dt);
                    movingNow = true; followSpeed = spd;
                }
            }
            else if (!done && idx < path.Count)
            {
                Vector3 tgt = path[idx];
                Vector3 to = tgt - transform.position; to.y = 0f;
                float d = to.magnitude;
                bool last = idx == path.Count - 1; if (d < (last ? 1f : 5f) || (d < 7f && Vector3.Dot(to, transform.forward) < 0f)) { idx++; if (idx >= path.Count) { done = true; var a = onArrive; onArrive = null; a?.Invoke(); } }
                else
                {
                    Vector3 dir = to / d; float go = Clear(ref dir); cur = Mathf.MoveTowards(cur, go, (go < cur ? 9f : 6f) * dt);
                    if (cur > 0.05f) { Step(transform.position + dir * Mathf.Min(d, cur * dt), dir, dt); movingNow = true; }
                }
            }
            else cur = 0f;
            body.speed = follow != null ? (movingNow ? followSpeed : 0f) : movingNow ? cur : 0f;
            if (engine != null) engine.volume = Mathf.MoveTowards(engine.volume, movingNow ? 0.55f : 0.12f, dt);
            // stopped (on a shoulder, a lot, a verge): settle once on all four wheels
            if (!movingNow && !seated) { seated = true; Seat(); }
            if (movingNow) seated = false;
        }

        bool seated; float followSpeed;

        /// <summary>The speed the road ahead allows, steering round what stands in the way. After 5 s held up it goes on regardless for a few metres (nobody waits for ever).</summary>
        float Clear(ref Vector3 dir)
        {
            Vector3 p = transform.position, right = new Vector3(dir.z, 0f, -dir.x); float gap = 99f, at = 0f; RoadVehicle hit = null; float look = 8f + cur * cur / 12f;
            foreach (var o in RoadVehicle.All)
            {
                if (o == null || o == body) continue; Vector3 to = o.transform.position - p; if (Mathf.Abs(to.y) > 3f) continue; to.y = 0f; float a = Vector3.Dot(to, dir); if (a < 0f || a > look + 8f) continue;
                float s = Vector3.Dot(to, right); if (Mathf.Abs(s) > body.halfW + o.halfW + 0.9f + Mathf.Abs(Vector3.Dot(o.transform.forward, right)) * o.halfLen) continue; float g = a - body.halfLen - o.halfLen; if (g < gap) { gap = g; hit = o; at = s; }
            }
            float dt = Time.deltaTime, want = 0f; if (hit != null) want = Mathf.Abs(at) < 3.2f ? (at <= 0.2f && hit.Speed < 1f && Vector3.Dot(hit.transform.forward, dir) < 0.3f ? 1f : -1f) : 0f;
            lat = Mathf.MoveTowards(lat, want, dt * 1.6f); if (lat != 0f && cur > 0.5f) dir = (dir + right * lat * 0.45f).normalized;
            if (hit == null || Mathf.Abs(at) > 2.3f) { heldT = Mathf.Max(0f, heldT - dt); return hit == null ? speed : speed * 0.6f; }
            float lead = Mathf.Max(0f, hit.Speed * Vector3.Dot(hit.transform.forward, dir)), v = Mathf.Min(speed, Mathf.Sqrt(lead * lead + 2f * 5f * Mathf.Max(0f, gap - 1.5f)) + (gap > 2.5f ? 3f : 0f));
            pushT -= dt; if (v < 0.5f && pushT <= 0f) { heldT += dt; HeldBy = hit.name; if (heldT > (hurry ? 1f : 5f)) { heldT = 0f; pushT = 3f; } }
            return pushT > 0f ? Mathf.Max(v, hurry ? 9f : 5f) : v;
        }
        void Seat()
        {
            Props.CarSize(name, out float hl, out float ht);
            float yaw = transform.eulerAngles.y;
            Props.CarPose(transform.position, yaw, hl, ht, transform, out float y, out var rot);
            transform.SetPositionAndRotation(new Vector3(transform.position.x, y, transform.position.z), rot);
        }

        void Step(Vector3 np, Vector3 dir, float dt)
        {
            np.y = WorldMap.GroundHeight(np.x, np.z);
            float sy = WorldMap.RoadSurface(np.x, np.z);
            if (!float.IsNaN(sy) && sy > np.y - 2f && sy < np.y + 2f) np.y = Mathf.Max(np.y, sy);
            transform.position = np;
            if (dir.sqrMagnitude > 0.01f)
            {
                Quaternion want = Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.z), Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, want, 90f * dt);
            }
        }
    }

    /// <summary>
    /// Navmesh where the county has none (Vale do Cedro): a small tile baked around a scene before its fight can start,
    /// removed when the scene ends. The old county keeps its one big navmesh.
    /// </summary>
    public class LocalNav
    {
        NavMeshData data; NavMeshDataInstance inst; AsyncOperation op;
        public Vector3 center; public float size;
        public bool Ready => op == null || op.isDone;
        static readonly List<LocalNav> live = new List<LocalNav>();

        public static bool Needed(Vector3 p) => p.z < WorldMap.CoreMinZ + 15f || !EnemyBase.NavReady;

        public static LocalNav Bake(Vector3 c, float size = 140f)
        {
            var n = new LocalNav { center = c, size = size };
            if (!Needed(c)) return n;
            try
            {
                var sources = new List<NavMeshBuildSource>();
                var marks = new List<NavMeshBuildMarkup>();
                var b = new Bounds(c + Vector3.up * 10f, new Vector3(size, 80f, size));
                int mask = ~((1 << 1) | (1 << Layers.Player) | (1 << Layers.Viewmodel) | (1 << EnemyBase.EnemyLayer));
                NavMeshBuilder.CollectSources(b, mask, NavMeshCollectGeometry.PhysicsColliders, 0, marks, sources);
                sources.RemoveAll(s => s.component != null && s.component.GetComponent<Collider>() != null && s.component.GetComponent<Collider>().isTrigger);
                var st = NavMesh.GetSettingsByID(0);
                st.agentRadius = 0.35f; st.agentHeight = 2f; st.agentClimb = 0.5f; st.agentSlope = 45f;
                st.overrideVoxelSize = true; st.voxelSize = 0.25f;
                n.data = new NavMeshData(0);
                n.inst = NavMesh.AddNavMeshData(n.data);
                n.op = NavMeshBuilder.UpdateNavMeshDataAsync(n.data, st, sources, b);
                live.Add(n);
                EnemyBase.NavReady = true;   // agents may now sample this tile (the core county sets it too)
            }
            catch (Exception e) { Debug.LogWarning("[Condado Vivo] navmesh local: " + e.Message); }
            return n;
        }

        public void Remove()
        {
            if (data == null) return;
            try { inst.Remove(); } catch { }
            data = null; live.Remove(this);
        }
    }
}
