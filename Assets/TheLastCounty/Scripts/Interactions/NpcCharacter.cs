using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>Friendly NPC: procedural body, idle animation, faces the player while talking.</summary>
    public class NpcCharacter : MonoBehaviour, IDamageable
    {
        /// <summary>Living County: everyone with a face, for witnesses and the police (kept small: no per-frame scans).</summary>
        public static readonly List<NpcCharacter> All = new List<NpcCharacter>();
        /// <summary>Living County: raised when a person is shot, punched or run over (the law decides what it was).</summary>
        public static event Action<NpcCharacter, DamageInfo> Hurt;
        /// <summary>Living County: raised when Harper keeps a gun pointed at a civilian.</summary>
        public static event Action<NpcCharacter> Threatened;
        /// <summary>Only the extras staged by the living systems can die; the campaign's people only flinch.</summary>
        public bool mortal; public float hp = 100f; public bool Dead { get; private set; }
        public string npcName;
        public EnemyRig rig;
        public HumanAnimator human;
        public NpcTalk talk;
        Transform lookTarget;
        float lookT;
        float yaw, targetYaw;
        bool crouched;
        Vector3 moveTarget; bool moving; Action onArrive;
        public float moveSpeed = 2.6f;
        float homeYaw, homeT;                  // stance to return to after a conversation
        Vector3 steer; float steerT, stuckT, progressBest;
        const int SteerMask = ~((1 << Layers.Player) | (1 << Layers.Viewmodel));
        public bool IsMoving => moving;

        public static NpcCharacter Create(Transform parent, Vector3 pos, float yaw, string name, Color shirt, Color pants, Color skin, bool hat, bool female, float scale = 1f, string modelOverride = null)
        {
            var go = new GameObject("NPC_" + name);
            go.transform.SetParent(parent, true);
            Physics.SyncTransforms();
            go.transform.position = new Vector3(pos.x, Ext.StandHeight(pos, pos.y), pos.z);   // feet on the floor, never on the furniture
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            go.transform.localScale = Vector3.one * scale;
            var n = go.AddComponent<NpcCharacter>();
            n.npcName = name; n.female = female;
            string model = modelOverride ?? ModelFor(name, female);
            var body = model != null ? CharacterModels.Spawn(model, go.transform) : null;
            if (body != null)
            {
                go.transform.localScale = Vector3.one;   // real bodies already have the right size (children are modelled as children)
                n.human = HumanAnimator.Attach(body, go.transform);
                n.human.SetClips(name.GetHashCode() % 3 == 0 ? "idle2" : "idle", "walkslow", "walk");
                // nobody walks at exactly the same cadence
                n.human.walkScale = 0.93f + (Mathf.Abs(name.GetHashCode()) % 100) * 0.0014f;
                var col = go.AddComponent<CapsuleCollider>(); col.center = new Vector3(0, body.def.height * 0.5f, 0); col.height = body.def.height; col.radius = 0.28f;
            }
            else
            {
                n.rig = EnemyBodies.BuildCivilian(go.transform, shirt, pants, skin, hat, female);
                EnemyBodies.DisableShadowsOnSmallParts(go.transform);
            }
            n.talk = go.AddComponent<NpcTalk>();
            n.talk.npcName = name;
            n.yaw = n.targetYaw = n.homeYaw = yaw;
            return n;
        }

        /// <summary>Which modelled character plays this NPC (story cast by name, extras by gender).</summary>
        public static string ModelFor(string name, bool female)
        {
            string n = name.ToLowerInvariant();
            // chapter 3 cast (Ashford) — before the generic "xerife"/name checks below
            if (n.Contains("malcolm voss")) return "voss";
            if (n.Contains("mercer")) return "mercer";
            if (n.Contains("okafor")) return "okafor";
            if (n.Contains("ortega")) return "ortega";
            if (n.Contains("thomas reed")) return "reed";
            if (n.Contains("ellen reed")) return "ellen";
            if (n.Contains("doyle")) return "doyle";
            if (n.Contains("rosa delgado")) return "rosa";
            if (n.Contains("brandt")) return "brandt";
            if (n.Contains("sal romano")) return "sal";
            if (n.Contains("gus pell")) return "gus";
            if (n.Contains("henry tan")) return "henry";
            if (n.Contains("peggy lane")) return "peggy";
            if (n.Contains("danny tan")) return "danny";
            if (n.Contains("paul whitlock")) return "paul";
            if (n.Contains("juiz") && n.Contains("pike")) return "pike";
            // chapter 2 cast
            if (n.Contains("earl parrish")) return "earl";
            if (n.Contains("june parrish")) return "june";
            if (n.Contains("amos")) return "amos";
            if (n.Contains("vernon")) return "vernon";
            if (n.Contains("otis")) return "otis";
            if (n.Contains("wade")) return "wade";
            if (n.Contains("cody")) return "cody";
            if (n.Contains("ruth") || n.Contains("xerife")) return "ruth";
            if (n.Contains("hank")) return "hank";
            if (n.Contains("caleb")) return "caleb";
            if (n.Contains("eli marsh") || n.Contains("coveiro")) return "eli";
            if (n.Contains("dorothy")) return "dorothy";
            if (n.Contains("gene")) return "gene";
            if (n.Contains("joe")) return "joe";
            if (n.Contains("abernathy")) return "abernathy";
            if (n.Contains("tommy")) return "tommy";
            if (n.Contains("lucy")) return "lucy";
            if (n.Contains("reyes")) return "reyes";
            if (n.Contains("walter")) return "walter";
            if (n.Contains("crane")) return "crane";
            if (n.Contains("pruitt")) return "pruitt";
            if (n.Contains("lyle")) return "lyle";
            if (n.Contains("nora")) return "nora";
            if (n.Contains("ray")) return "ray";
            if (n.Contains("martha")) return "martha";
            if (n.Contains("bud")) return "bud";
            if (n.Contains("lucy")) return "lucy";
            if (n.Contains("harper")) return "harper";
            string[] pool = female ? new[] { "nora", "lucy", "dorothy" } : new[] { "bud", "joe", "ray", "gene" };
            return pool[Mathf.Abs(name.GetHashCode()) % pool.Length];
        }

        void Awake() { All.Add(this); }
        void OnDestroy() { All.Remove(this); }

        /// <summary>Hands up and a frightened face for a while (witnesses, victims).</summary>
        public void Frighten(float seconds) { fearT = Mathf.Max(fearT, seconds); Express(Mood.Afraid, 1f, seconds); }

        public void TakeDamage(DamageInfo info)
        {
            if (Dead) return;
            Express(Mood.Pain, 1f, 4f);
            Frighten(8f);
            if (mortal)
            {
                hp -= info.amount;
                if (hp <= 0f)
                {
                    Dead = true;
                    if (talk != null) talk.enabled = false;
                    knockT = -1f; Knock(info.direction, 6f);
                }
            }
            Hurt?.Invoke(this, info);
        }

        public void SetLines(Func<DialogueLine[]> lines, Action onFinished = null)
        {
            talk.lines = lines;
            talk.onFinished = onFinished;
        }

        /// <summary>Resting expression (e.g. worried, friendly) and a timed one set by scripts.</summary>
        public Mood baseMood = Mood.Neutral; public float baseMoodAmount;
        /// <summary>Background chatter with another resident (lips + gestures without a dialogue box).</summary>
        public bool ambientTalk;
        public bool female;
        /// <summary>Civilians flinch when Harper points a gun at them (and the town remembers it).</summary>
        public bool civilian = true;
        float aimedAt, fearT; int lastAimDay = -1;
        Mood shownMood; float shownAmount, shownT; int lineSerial = -1;
        public void Express(Mood m, float amount, float seconds) { shownMood = m; shownAmount = amount; shownT = seconds; }

        bool IsSpeaker(string sp)
        {
            if (string.IsNullOrEmpty(sp) || talk == null) return false;
            string n = talk.npcName ?? "";
            return sp == n || n.Contains(sp) || sp.Contains(n);
        }

        public void LookAt(Transform t) { lookTarget = t; lookT = 6f; homeT = 0f; }

        public void SetCrouched(bool c)
        {
            crouched = c;
        }

        public void Teleport(Vector3 pos, float newYaw)
        {
            moving = false;
            Physics.SyncTransforms();
            transform.position = new Vector3(pos.x, Ext.StandHeight(pos, pos.y, transform), pos.z);
            yaw = targetYaw = homeYaw = newYaw;
            transform.rotation = Quaternion.Euler(0, yaw, 0);
        }

        /// <summary>Turns (eased, no snap) to a resting heading and keeps it after conversations.</summary>
        public void Face(float newYaw) { targetYaw = homeYaw = newYaw; homeT = 0f; }

        /// <summary>Simple straight-line walk (used for short scripted moves).</summary>
        public void WalkTo(Vector3 pos, Action arrive = null)
        {
            if (!moving || (pos - moveTarget).sqrMagnitude > 1f) { stuckT = 0f; progressBest = float.MaxValue; }
            moveTarget = pos; moving = true; onArrive = arrive;
        }

        /// <summary>Stops where they are (no arrival callback).</summary>
        public void Stopped() { moving = false; onArrive = null; homeYaw = targetYaw; }

        /// <summary>Picks a walking direction around furniture, walls and people (short sphere probes at hip height).</summary>
        Vector3 Steer(Vector3 want)
        {
            if (steerT > 0f) return steer;
            Vector3 origin = transform.position + Vector3.up * 0.9f;
            bool Free(Vector3 dir)
            {
                if (!Physics.SphereCast(origin, 0.28f, dir, out var h, 0.9f, SteerMask, QueryTriggerInteraction.Ignore)) return true;
                var door = h.collider.GetComponentInParent<DoorInteractable>();
                if (door != null && !door.locked) { door.SetOpen(true); return true; }   // people open doors on their way
                return false;
            }
            if (Free(want)) return want;
            foreach (float a in new[] { 35f, -35f, 70f, -70f, 105f, -105f })
            {
                Vector3 d = Quaternion.Euler(0, a, 0) * want;
                if (Free(d)) { steer = d; steerT = 0.6f; return d; }
            }
            return Vector3.zero;
        }

        // ---- knocked down by a vehicle: a quick procedural fall, a few seconds on the ground, then up again
        float knockT = -1f; Vector3 knockDir, knockFrom; float knockDist;
        public bool KnockedDown => knockT >= 0f;
        const float KnockFall = 0.35f, KnockLie = 2.6f, KnockUp = 3.4f;

        /// <summary>Hit by a car: falls away from the impact (collider off so the car is not stopped dead), gets up later.</summary>
        public void Knock(Vector3 dir, float speed)
        {
            if (knockT >= 0f) return;
            dir.y = 0f; if (dir.sqrMagnitude < 0.01f) dir = -transform.forward;
            knockDir = dir.normalized; knockFrom = transform.position; knockDist = Mathf.Clamp(speed * 0.18f, 0.6f, 3.2f);
            knockT = 0f; moving = false;
            foreach (var c in GetComponents<Collider>()) if (!c.isTrigger) c.enabled = false;
            Express(Mood.Pain, 1f, 5f);
        }

        void KnockUpdate(float dt)
        {
            knockT += dt;
            float fall = knockT < KnockFall ? Ext.SmoothStep01(0f, KnockFall, knockT) : knockT < KnockLie ? 1f : 1f - Ext.SmoothStep01(KnockLie, KnockUp, knockT);
            float slide = Ext.SmoothStep01(0f, KnockFall * 1.6f, knockT);
            Vector3 np = knockFrom + knockDir * knockDist * slide;
            np.y = Ext.StandHeight(np, transform.position.y, transform);
            transform.position = np;
            Vector3 axis = Vector3.Cross(Vector3.up, knockDir);
            transform.rotation = Quaternion.AngleAxis(84f * fall, axis) * Quaternion.Euler(0, yaw, 0);
            if (Dead && knockT > KnockLie - 0.1f) { knockT = KnockLie - 0.1f; return; }
            if (knockT >= KnockUp)
            {
                knockT = -1f;
                transform.rotation = Quaternion.Euler(0, yaw, 0);
                foreach (var c in GetComponents<Collider>()) c.enabled = true;
                Express(Mood.Angry, 0.8f, 6f);
            }
        }

        void Update()
        {
            if (knockT >= 0f) { KnockUpdate(Time.deltaTime); return; }
            bool talkingNow = talk != null && talk.talking;
            float dt = Time.deltaTime;
            // dialogue pauses the world (timeScale 0): the person you talk to still turns to you and gestures
            if (dt <= 0f && talkingNow) dt = Time.unscaledDeltaTime;
            float speed = 0f;
            if (moving && Time.deltaTime > 0f)
            {
                steerT -= dt;
                Vector3 d = moveTarget - transform.position; d.y = 0f;
                float dist = d.magnitude;
                if (dist < 0.3f) { moving = false; homeYaw = targetYaw; onArrive?.Invoke(); }
                else
                {
                    Vector3 dir = Steer(d / dist);
                    // stuck detection: if no progress for a while, finish the move off-screen-style instead of grinding into a wall
                    if (dist < progressBest - 0.25f) { progressBest = dist; stuckT = 0f; } else stuckT += dt;
                    if (stuckT > 4f)
                    {
                        Vector3 g = moveTarget;
                        var a = onArrive; Teleport(g, targetYaw); a?.Invoke();
                    }
                    else if (dir != Vector3.zero)
                    {
                        Vector3 np = transform.position + dir * Mathf.Min(dist, moveSpeed * dt);
                        np.y = Ext.StandHeight(np, transform.position.y, transform);
                        transform.position = np;
                        targetYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                        speed = 0.55f;
                    }
                }
            }
            if (talkingNow) lookT = Mathf.Max(lookT, 2f);
            if (lookT > 0f && lookTarget != null)
            {
                lookT -= dt;
                Vector3 d = lookTarget.position - transform.position;
                targetYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                if (crouched && lookT < 5.5f) SetCrouched(false);
                homeT = 0f;
            }
            else if (!moving)
            {
                // after the chat, settle back into the original stance
                homeT += dt;
                if (homeT > 2.5f) targetYaw = homeYaw;
            }
            // turn the whole body: quick start, eased finish
            float delta = Mathf.Abs(Mathf.DeltaAngle(yaw, targetYaw));
            yaw = Mathf.MoveTowardsAngle(yaw, targetYaw, Mathf.Clamp(delta * 3.2f, 45f, 190f) * dt);
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            // big turns on the spot are taken in small steps instead of spinning on planted feet
            if (human != null) human.stepInPlace = !moving && !crouched && delta > 8f ? Mathf.Lerp(0.35f, 0.75f, Mathf.InverseLerp(8f, 60f, delta)) : 0f;
            if (human != null)
            {
                // lips only move on this character's own lines; the face reads the line's tone
                bool mine = talkingNow && (!DialogueState.open || IsSpeaker(DialogueState.speaker));
                human.talking = mine || (ambientTalk && !talkingNow);
                // a gun pointed at a civilian: hands up, fear, and a reputation cost once a day
                var plr = PlayerController.I;
                if (civilian && plr != null && plr.IsAiming && !talkingNow && Time.deltaTime > 0f)
                {
                    var cam = plr.cam != null ? plr.cam.transform : plr.transform;
                    Vector3 to = transform.position + Vector3.up * 1.2f - cam.position;
                    if (to.sqrMagnitude < 12f * 12f && Vector3.Angle(cam.forward, to) < 7f) aimedAt += dt; else aimedAt = Mathf.Max(0f, aimedAt - dt);
                    if (aimedAt > 0.8f)
                    {
                        fearT = 4f; aimedAt = 0f;
                        Threatened?.Invoke(this);
                        int day = DayNight.I != null ? DayNight.I.day : 0;
                        if (day != lastAimDay)
                        {
                            lastAimDay = day;
                            Reputation.Change(-2, "apontou a arma para " + npcName);
                            if (VoiceDirector.I == null || !VoiceDirector.I.Speaking(npcName))   // a voiced reaction brings its own subtitle
                                UIManager.I?.Thought(npcName + ": \"Ei! Abaixa isso! Eu não fiz nada!\"", 2.5f);
                        }
                    }
                }
                fearT -= dt;
                human.scared = fearT > 0f;
                if (talkingNow && DialogueState.serial != lineSerial)
                {
                    lineSerial = DialogueState.serial;
                    if (mine) { var md = DialogueState.Read(DialogueState.text, out float amt); if (amt > 0f) Express(md, amt, 4f); else shownT = 0f; }
                    else if (DialogueState.Read(DialogueState.text, out float a2) == Mood.Angry && a2 > 0.5f) Express(Mood.Surprised, 0.35f, 2.5f);
                }
                shownT -= dt;
                human.mood = shownT > 0f ? shownMood : baseMood;
                human.moodAmount = shownT > 0f ? shownAmount : baseMoodAmount;
                human.crouched = crouched;
                // ambient awareness: glance at Harper (head + eyes) when she comes close, even outside a conversation
                var pl = PlayerController.I;
                bool glance = lookT <= 0f && pl != null && !moving && !crouched
                    && (pl.transform.position - transform.position).sqrMagnitude < 7f * 7f
                    && Vector3.Dot(transform.forward, (pl.transform.position - transform.position).normalized) > -0.1f;
                human.lookTarget = lookT > 0f ? lookTarget : (glance ? pl.transform : human.lookTarget);
                human.lookWeight = Mathf.MoveTowards(human.lookWeight, lookT > 0f ? 1f : (glance ? 0.55f : 0f), dt * 2f);
            }
            else if (rig != null)
            {
                rig.Animate(speed, 0f, dt);
                if (crouched && rig.visual != null) rig.visual.localPosition += new Vector3(0, -0.42f, 0);
            }
        }
    }
}
