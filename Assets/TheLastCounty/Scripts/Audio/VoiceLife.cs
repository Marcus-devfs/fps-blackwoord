using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// The county talking on its own: greetings when Harper comes close, two people chatting where the life directors
    /// put them together, fear when a gun is pointed or shots ring out, shouts in a fight, Wes on the job and Harper's
    /// own remarks. Everything is rare and cooled down; nothing here blocks or waits on an interaction.
    /// </summary>
    public class VoiceLife : MonoBehaviour
    {
        VoiceDirector V => VoiceDirector.I;
        float scanT, greetCool, convCool, shotCool, combatT, tauntT, harperT, animalCool, idleT = 420f, wesT = 300f, wesCombatT, townCool, roadT;
        readonly Dictionary<NpcCharacter, float> greeted = new Dictionary<NpcCharacter, float>();
        readonly Dictionary<EnemyBase, AIState> lastState = new Dictionary<EnemyBase, AIState>();
        readonly Dictionary<EnemyBase, float> lastHp = new Dictionary<EnemyBase, float>();
        readonly Dictionary<string, float> groupCool = new Dictionary<string, float>();
        readonly Dictionary<int, float> convUsed = new Dictionary<int, float>();
        float lastHealth = -1f, hurtCool, lowCool, killCool; bool wasMounted; int nightDay = -1, fogDay = -1;
        bool wasNearTown;

        class Conv { public NpcCharacter a, b; public string[] lines; public int i; public float next; }
        Conv conv;

        void OnEnable() { NpcCharacter.Threatened += OnThreat; GameEvents.NoiseMade += OnNoise; }
        void OnDisable() { NpcCharacter.Threatened -= OnThreat; GameEvents.NoiseMade -= OnNoise; }

        static bool Quiet => UIManager.I != null && (UIManager.I.DialogueOpen || UIManager.I.InquiryOpen);
        static float Hour => DayNight.I != null ? DayNight.I.hour : 12f;
        static bool Night => Hour >= 19.5f || Hour < 5.5f;

        static string PresetOf(NpcCharacter n) => n == null ? null : Voice.PresetFor(n.npcName, n.female);

        static string PresetOf(EnemyBase e)
        {
            var pool = Voice.Pool(e.type == EnemyType.Police ? "police" : "crim");
            if (pool.Length == 0) return null;
            int n = e.type == EnemyType.Police ? Mathf.Min(2, pool.Length) : pool.Length;   // pof0 only for a female officer's own lines
            return pool[(uint)e.GetInstanceID() % (uint)n];
        }

        readonly Dictionary<EnemyBase, HumanAnimator> enemyAnim = new Dictionary<EnemyBase, HumanAnimator>();
        HumanAnimator AnimOf(EnemyBase e)
        {
            if (!enemyAnim.TryGetValue(e, out var a)) enemyAnim[e] = a = e.GetComponentInChildren<HumanAnimator>();
            return a;
        }

        void Update()
        {
            if (V == null || LC.Smoke) return;
            var p = PlayerController.I;
            if (p == null || GameManager.I == null || GameManager.I.State != GameState.Playing) return;
            float dt = Time.deltaTime;
            greetCool -= dt; convCool -= dt; shotCool -= dt; hurtCool -= dt; lowCool -= dt; killCool -= dt; animalCool -= dt; townCool -= dt;
            Conversation(p);
            Harper(p, dt);
            scanT -= dt;
            if (scanT > 0f) return;
            scanT = 0.25f;
            Combat(p);
            if (Quiet) return;
            Greet(p);
            StartConversation(p);
            Wes(p);
        }

        // ------------------------------------------------------------------ civilians

        void Greet(PlayerController p)
        {
            if (greetCool > 0f || p.InVehicle || GameInput.BlockGameplay || p.IsAiming) return;
            NpcCharacter best = null; float bd = 3.6f * 3.6f;
            foreach (var n in NpcCharacter.All)
            {
                if (n == null || !n.civilian || n.Dead || n.human == null || n.ambientTalk || (n.talk != null && n.talk.talking)) continue;
                Vector3 d = p.transform.position - n.transform.position; d.y = 0f;
                if (d.sqrMagnitude > bd) continue;
                if (Vector3.Angle(n.transform.forward, d) > 110f) continue;
                if (greeted.TryGetValue(n, out var t) && Time.time < t) continue;
                bd = d.sqrMagnitude; best = n;
            }
            if (best == null) return;
            greeted[best] = Time.time + 170f;
            greetCool = 4f;
            if (Random.value > 0.5f) return;   // plenty of people just carry on
            string cat = "civ/greet";
            float r = Random.value;
            if (Night && r < 0.6f) cat = "civ/greet_night";
            else if (r < 0.14f && DayNight.I != null) cat = DayNight.I.weather == DayNight.Weather.Fog ? "civ/fog" : DayNight.I.weather == DayNight.Weather.Overcast ? "civ/overcast" : "civ/clear";
            else if (r < 0.22f && FaunaDirector.I != null) cat = "civ/animal";
            if (V.Bark(best.transform, best.human, best.npcName, PresetOf(best), cat, 1, 20f)) greetCool = 12f;
        }

        void StartConversation(PlayerController p)
        {
            if (conv != null || convCool > 0f) return;
            convCool = 3f;
            NpcCharacter a = null, b = null;
            foreach (var x in NpcCharacter.All)
            {
                if (x == null || !x.ambientTalk || x.Dead || x.human == null) continue;
                if (LC.Flat(x.transform.position, p.transform.position) > 18f) continue;
                foreach (var y in NpcCharacter.All)
                {
                    if (y == null || y == x || !y.ambientTalk || y.Dead || y.human == null) continue;
                    if (LC.Flat(x.transform.position, y.transform.position) < 3.5f) { a = x; b = y; break; }
                }
                if (a != null) break;
            }
            if (a == null) return;
            // pick a conversation that fits the hour, the weather and what the county has been through
            bool overcast = DayNight.I != null && DayNight.I.weather == DayNight.Weather.Overcast;
            bool crime = GameEvents.Count("lc_ajudas") > 0 || (LawDirector.I != null && LawDirector.I.Wanted > 0);
            var options = new List<int>();
            for (int i = 0; i < Voice.Convs.Count; i++)
            {
                string w = Voice.Convs[i].Key;
                bool ok = w == "any" || (w == "night" && Night) || (w == "day" && !Night) || (w == "overcast" && overcast) || (w == "crime" && crime);
                if (ok && (!convUsed.TryGetValue(i, out var u) || Time.time - u > 600f)) options.Add(i);
            }
            if (options.Count == 0) { convCool = 30f; return; }
            int pick = options[Random.Range(0, options.Count)];
            convUsed[pick] = Time.time;
            conv = new Conv { a = a, b = b, lines = Voice.Convs[pick].Value, i = 0, next = Time.time + 0.6f };
        }

        void Conversation(PlayerController p)
        {
            if (conv == null) return;
            bool broken = conv.a == null || conv.b == null || conv.a.Dead || conv.b.Dead || !conv.a.ambientTalk || !conv.b.ambientTalk
                          || LC.Flat(conv.a.transform.position, p.transform.position) > 30f || Quiet;
            if (broken || conv.i >= conv.lines.Length) { conv = null; convCool = Random.Range(35f, 70f); return; }
            if (Time.time < conv.next) return;
            var who = conv.i % 2 == 0 ? conv.a : conv.b;
            float d = V.Line(who.transform, who.human, who.npcName, PresetOf(who), conv.lines[conv.i], 2);
            conv.i++;
            conv.next = Time.time + (d > 0f ? d + Random.Range(0.25f, 0.6f) : 0.2f);
        }

        void OnThreat(NpcCharacter n)
        {
            if (V == null || n == null || n.human == null) return;
            string cat = !n.female && Random.value < 0.25f ? "civ/aim_tough" : "civ/aim";
            V.Bark(n.transform, n.human, n.npcName, PresetOf(n), cat, 3, 4f);
        }

        void OnNoise(Vector3 pos, float radius)
        {
            if (V == null || radius < 60f || shotCool > 0f || LC.Smoke) return;
            var p = PlayerController.I; if (p == null) return;
            NpcCharacter best = null; float bd = 35f * 35f;
            foreach (var n in NpcCharacter.All)
            {
                if (n == null || !n.civilian || n.Dead || n.human == null) continue;
                float d = (n.transform.position - pos).sqrMagnitude;
                if (d < bd && LC.Flat(n.transform.position, p.transform.position) < 28f) { bd = d; best = n; }
            }
            if (best == null) return;
            if (V.Bark(best.transform, best.human, best.npcName, PresetOf(best), "civ/shot", 3, 6f)) shotCool = 9f;
        }

        // ------------------------------------------------------------------ fights

        void Combat(PlayerController p)
        {
            bool fight = false; EnemyBase taunter = null; int seen = 0;
            for (int k = 0; k < EnemyBase.All.Count; k++)
            {
                var e = EnemyBase.All[k];
                if (e == null || !e.IsHuman) continue;
                float dist = LC.Flat(e.transform.position, p.transform.position);
                if (dist > 45f) { lastState.Remove(e); continue; }
                var st = e.state;
                bool had = lastState.TryGetValue(e, out var prev);
                lastState[e] = st;
                bool police = e.type == EnemyType.Police;
                string g = police ? "police" : "crim";
                string grp = string.IsNullOrEmpty(e.group) ? g : e.group;
                if (st == AIState.Dead)
                {
                    if (had && prev != AIState.Dead) ManDown(e, p);
                    continue;
                }
                bool engaged = st == AIState.Chase || st == AIState.Attack || st == AIState.Cover || st == AIState.Flank;
                if (engaged) { fight = true; seen++; if (Random.value < 1f / seen) taunter = e; }
                if (!had) { lastHp[e] = e.health; continue; }
                bool calm = prev == AIState.Waiting || prev == AIState.Patrol || prev == AIState.Investigate;
                if (calm && engaged && (!groupCool.TryGetValue(grp, out var gc) || Time.time > gc))
                {
                    if (V.Bark(e.transform, AnimOf(e), "e" + e.GetInstanceID(), PresetOf(e), g + "/alert", 3, 5f)) groupCool[grp] = Time.time + 8f;
                }
                else if ((st == AIState.Cover || st == AIState.Flank) && prev != st && Random.value < 0.35f)
                    V.Bark(e.transform, AnimOf(e), "e" + e.GetInstanceID(), PresetOf(e), g + "/cover", 2, 6f);
                else if (st == AIState.Flee && prev != st && !police)
                    V.Bark(e.transform, AnimOf(e), "e" + e.GetInstanceID(), PresetOf(e), "crim/flee", 2, 6f);
                if (lastHp.TryGetValue(e, out var hp) && e.health < hp - 8f && !police && Random.value < 0.4f)
                    V.Bark(e.transform, AnimOf(e), "e" + e.GetInstanceID(), PresetOf(e), "crim/hurt", 2, 4f);
                lastHp[e] = e.health;
            }
            if (!fight) { combatT = 0f; return; }
            combatT += 0.25f;
            tauntT -= 0.25f;
            if (taunter != null && tauntT <= 0f && combatT > 4f)
            {
                tauntT = Random.Range(9f, 16f);
                bool police = taunter.type == EnemyType.Police;
                string cat = police ? (Random.value < 0.6f ? "police/surrender" : "police/chase") : (Random.value < 0.75f ? "crim/taunt" : "crim/reinforce");
                V.Bark(taunter.transform, AnimOf(taunter), "e" + taunter.GetInstanceID(), PresetOf(taunter), cat, 1, 6f);
            }
        }

        void ManDown(EnemyBase dead, PlayerController p)
        {
            EnemyBase ally = null; float bd = 25f * 25f;
            foreach (var e in EnemyBase.All)
            {
                if (e == null || e == dead || e.state == AIState.Dead || e.type != dead.type && !(e.IsHuman && dead.IsHuman && e.type != EnemyType.Police && dead.type != EnemyType.Police)) continue;
                float d = (e.transform.position - dead.transform.position).sqrMagnitude;
                if (d < bd) { bd = d; ally = e; }
            }
            if (ally != null && Random.value < 0.7f)
                V.Bark(ally.transform, AnimOf(ally), "e" + ally.GetInstanceID(), PresetOf(ally), (ally.type == EnemyType.Police ? "police" : "crim") + "/mandown", 3, 4f);
            else if (killCool <= 0f && Random.value < 0.35f && LC.Flat(dead.transform.position, p.transform.position) < 40f)
            {
                if (HarperSays(p, "harper/kill")) killCool = 30f;
            }
            if (PartnerDirector.I != null && PartnerDirector.I.Following && Random.value < 0.3f)
            {
                var w = PartnerDirector.I.Wes;
                V.Bark(w.transform, w.rig != null ? w.rig.human : null, PartnerDirector.Name, "wes", "wes/kill", 1, 6f);
            }
        }

        // ------------------------------------------------------------------ Wes

        void Wes(PlayerController p)
        {
            var pd = PartnerDirector.I;
            if (pd == null || !pd.Following || pd.Wes == null) return;
            var w = pd.Wes; var anim = w.rig != null ? w.rig.human : null;
            wesT -= 0.25f; wesCombatT -= 0.25f;
            if (combatT > 2f)
            {
                if (wesCombatT <= 0f) { wesCombatT = Random.Range(10f, 18f); V.Bark(w.transform, anim, PartnerDirector.Name, "wes", "wes/combat", 2, 5f); }
                return;
            }
            if (wesT <= 0f && !p.InVehicle && LC.Flat(w.transform.position, p.transform.position) < 12f)
            {
                wesT = Random.Range(360f, 600f);
                V.Bark(w.transform, anim, PartnerDirector.Name, "wes", "wes/idle", 1, 10f);
            }
        }

        // ------------------------------------------------------------------ Harper

        bool HarperSays(PlayerController p, string cat)
        {
            if (Quiet || V.Speaking(StoryContent.PlayerName)) return false;
            var at = p.cam != null ? p.cam.transform : p.transform;
            return V.Bark(at, PlayerView.I != null ? PlayerView.I.Anim : null, StoryContent.PlayerName, "harper", cat, 2, 8f);
        }

        void Harper(PlayerController p, float dt)
        {
            if (lastHealth < 0f) lastHealth = p.health;
            if (p.health < lastHealth - 6f && hurtCool <= 0f && !p.IsDead)
            {
                if (Random.value < 0.6f && HarperSays(p, "harper/hurt")) hurtCool = 9f;
            }
            else if (p.health < p.maxHealth * 0.3f && !p.IsDead && lowCool <= 0f)
            {
                if (HarperSays(p, "harper/lowhp")) lowCool = 80f; else lowCool = 5f;
            }
            lastHealth = p.health;
            harperT -= dt;
            if (harperT > 0f) return;
            harperT = 2f;
            if (Quiet || p.IsDead) return;
            if (p.Mounted && !wasMounted && Random.value < 0.5f) HarperSays(p, "harper/horse");
            wasMounted = p.Mounted;
            int day = DayNight.I != null ? DayNight.I.day : 0;
            if (Night && Hour >= 19.5f && nightDay != day && !p.InVehicle) { nightDay = day; if (Random.value < 0.7f) HarperSays(p, "harper/night"); return; }
            if (DayNight.I != null && DayNight.I.weather == DayNight.Weather.Fog && Hour < 11f && fogDay != day) { fogDay = day; HarperSays(p, "harper/fog"); return; }
            // animals in sight
            if (animalCool <= 0f && FaunaDirector.I != null)
            {
                foreach (var a in FaunaDirector.I.Animals)
                {
                    if (a == null || a.Dead) continue;
                    if (LC.Flat(a.transform.position, p.transform.position) > 24f) continue;
                    animalCool = 240f;
                    HarperSays(p, a.species == Species.Wolf ? "harper/wolf" : "harper/deer");
                    return;
                }
            }
            // arriving in town; long drives; quiet moments
            bool near = LC.Flat(p.transform.position, LC.G(WorldMap.Town)) < 140f;
            if (near && !wasNearTown && townCool <= 0f) { townCool = 1200f; if (Random.value < 0.6f) HarperSays(p, "harper/town"); }
            wasNearTown = near;
            if (p.InVehicle) { roadT += 2f; if (roadT > 90f && combatT <= 0f) { roadT = -800f; if (Random.value < 0.5f) HarperSays(p, "harper/road"); } }
            else if (roadT > 0f) roadT = 0f;
            idleT -= 2f;
            if (idleT <= 0f && combatT <= 0f && !p.InVehicle) { idleT = Random.Range(420f, 720f); if (Random.value < 0.5f) HarperSays(p, "harper/idle"); }
        }
    }
}
