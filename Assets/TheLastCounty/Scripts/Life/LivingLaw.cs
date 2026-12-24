using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    public enum Crime { Disparo, Ameaca, FurtoVeiculo, LutaIlegal, Agressao, Assalto, Homicidio, AgressaoPolicial }

    /// <summary>
    /// Living County 2.0: crimes Harper commits, the people who see them, and a police that answers in proportion.
    /// A crime only counts where it means something: a shot in the woods while hunting, or in a fight the criminals
    /// started (or during a story mission), is no crime. Someone has to see it (distance, light, a clear line), and a
    /// witness who is close enough knows who it was. The witness runs and calls; a patrol car comes to the place,
    /// looks around, and if it was Harper (and they find her) the officers talk first: pay the fine, explain, give
    /// herself up, or run. Only resisting (shooting at them) makes them real enemies. Being wanted lasts this session
    /// only and fades when the police lose her; the reputation and the merchants remember.
    /// </summary>
    public class LawDirector : MonoBehaviour
    {
        public static LawDirector I;
        public int Wanted { get; private set; }
        public bool Identified { get; private set; }
        public Vector3 LastKnown { get; private set; }
        public float LastSeenT { get; private set; } = -999f;
        public string LastCrime = "";
        public PoliceUnit Unit { get; private set; }
        public const string PoliceGroup = LC.GroupPrefix + "policia";
        readonly Rng rng = new Rng(Environment.TickCount ^ 0x51);
        float noiseCool, threatCool, decayT, dispatchCool;
        GameObject policeCar;
        Transform root;
        readonly List<(Transform t, int i)> breakIns = new List<(Transform, int)>();

        public static int Severity(Crime c) =>
            c == Crime.Homicidio || c == Crime.AgressaoPolicial ? 3 : c == Crime.Agressao || c == Crime.Assalto ? 2 : 1;

        public static string Name(Crime c)
        {
            switch (c)
            {
                case Crime.Disparo: return "disparo em público";
                case Crime.Ameaca: return "ameaça a morador";
                case Crime.FurtoVeiculo: return "arrombamento de veículo";
                case Crime.LutaIlegal: return "luta clandestina";
                case Crime.Agressao: return "agressão";
                case Crime.Assalto: return "assalto";
                case Crime.Homicidio: return "homicídio";
                default: return "agressão a policial";
            }
        }

        void Awake()
        {
            I = this;
            root = transform.NewChild("Lei");
            GameEvents.NoiseMade -= OnNoise; GameEvents.NoiseMade += OnNoise;
            NpcCharacter.Hurt -= OnNpcHurt; NpcCharacter.Hurt += OnNpcHurt;
            NpcCharacter.Threatened -= OnThreat; NpcCharacter.Threatened += OnThreat;
            policeCar = Props.Car(root, new Vector3(0f, -300f, -1250f), 0f, WM.Black, true, false, false, false);
            if (policeCar != null) { try { ExternalWorldDressing.DressTraffic(policeCar.transform); } catch (System.Exception e) { Debug.LogWarning("[Lei] viatura: " + e.Message); } policeCar.SetActive(false); }
            SetupBreakIns();
            SetupFightRing();
        }

        void OnDestroy()
        {
            if (I == this) I = null;
            GameEvents.NoiseMade -= OnNoise; NpcCharacter.Hurt -= OnNpcHurt; NpcCharacter.Threatened -= OnThreat;
        }

        // ------------------------------------------------------------------ what counts as a crime

        /// <summary>True when what Harper just did is part of a fight (someone hostile near her, a mission) and is no crime.</summary>
        public static bool Justified(Vector3 at)
        {
            if (LC.CampaignBusy(at, 120f)) return true;
            foreach (var e in EnemyBase.All)
            {
                if (e == null || !e.IsAlive || e.type == EnemyType.Police) continue;
                if ((e.transform.position - at).sqrMagnitude < 90f * 90f) return true;
            }
            if (LivingCounty.I != null)
                foreach (var s in LivingCounty.I.Scenes) if ((s.fight || s.crooks.Count > 0) && LC.Flat(s.pos, at) < 90f) return true;
            if (FightRing.Active) return false;
            return false;
        }

        void OnNoise(Vector3 pos, float radius)
        {
            if (LC.Smoke) return;   // the smoke test checks the law on its own
            if (radius < 60f || LC.P == null || (pos - LC.PPos).sqrMagnitude > 4f) return;   // only Harper's own shots
            if (noiseCool > 0f) return;
            if (FightRing.Active) FightRing.Shot();
            if (Justified(pos)) return;
            // hunting in the woods is no crime; shots in town, near people, are
            bool town = LC.InTown(pos);
            if (!town && Witnesses(pos, 60f).Count == 0) return;
            noiseCool = 8f;
            Commit(Crime.Disparo, pos, town ? 90f : 60f);
        }

        void OnThreat(NpcCharacter n)
        {
            if (LC.Smoke) return;   // the smoke test checks the law on its own
            if (threatCool > 0f || n == null || !n.civilian || Justified(n.transform.position)) return;
            threatCool = 25f;
            Commit(Crime.Ameaca, n.transform.position, 35f, n);
        }

        void OnNpcHurt(NpcCharacter n, DamageInfo info)
        {
            if (LC.Smoke) return;   // the smoke test checks the law on its own
            if (n == null || !n.civilian) return;
            var p = LC.P; if (p == null) return;
            bool byHer = info.source == null || info.source == p.gameObject || (p.InVehicle && p.InVehicleRef != null && info.source == p.InVehicleRef.gameObject);
            if (!byHer) return;
            if (info.source == null && (n.transform.position - p.transform.position).sqrMagnitude > 200f * 200f) return;
            if (Justified(n.transform.position)) return;
            Commit(n.Dead ? Crime.Homicidio : Crime.Agressao, n.transform.position, 45f, n);
            if (n.Dead) Reputation.Change(-10, "matou um morador");
        }

        /// <summary>The people who can see a spot from where they stand (closer at night, a clear line to Harper's head).</summary>
        public List<NpcCharacter> Witnesses(Vector3 at, float range, NpcCharacter except = null)
        {
            var l = new List<NpcCharacter>();
            if (LC.Night) range *= 0.55f;
            var p = LC.P; Vector3 eye = p != null ? p.cam.transform.position : at + Vector3.up * 1.6f;
            foreach (var n in NpcCharacter.All)
            {
                if (n == null || n.Dead || !n.civilian || n == except) continue;
                Vector3 np = n.transform.position;
                if ((np - at).sqrMagnitude > range * range) continue;
                if (!LC.LineClear(np + Vector3.up * 1.6f, eye)) continue;
                l.Add(n);
            }
            return l;
        }

        /// <summary>Harper committed a crime: whoever saw it runs and calls the police.</summary>
        public void Commit(Crime c, Vector3 at, float range, NpcCharacter victim = null)
        {
            var w = Witnesses(at, range, victim);
            if (victim != null && !victim.Dead) w.Add(victim);
            bool cop = Unit != null && Unit.SeesPlayer();
            GameEvents.Add("lc_crimes");
            Debug.Log("[Lei] " + Name(c) + " em " + Mathf.RoundToInt(at.x) + "," + Mathf.RoundToInt(at.z) + ": " + w.Count + " testemunha(s)" + (cop ? ", polícia viu" : ""));
            if (w.Count == 0 && !cop) return;
            int sev = Severity(c);
            Reputation.Change(-sev * 2, Name(c));
            LastCrime = Name(c);
            if (cop) { Raise(c, true, at); return; }
            bool known = false;
            foreach (var n in w)
            {
                n.Frighten(20f);
                Vector3 away = n.transform.position - at; away.y = 0f;
                if (away.sqrMagnitude < 0.1f) away = Vector3.forward;
                n.moveSpeed = 4f;
                n.WalkTo(LC.G(LC.V2(n.transform.position + away.normalized * 22f)));
                if ((n.transform.position - LC.PPos).sqrMagnitude < 22f * 22f || (!LC.Night && (n.transform.position - LC.PPos).sqrMagnitude < 35f * 35f)) known = true;
            }
            StartCoroutine(ReportLater(c, at, known, w));
            if (sev >= 2) LC.Think(known ? "Me viram de perto. Vão chamar a polícia." : "Alguém viu. Melhor sair daqui.", 3f);
        }

        IEnumerator ReportLater(Crime c, Vector3 at, bool known, List<NpcCharacter> w)
        {
            yield return new WaitForSeconds(LC.Smoke ? 0.5f : rng.Range(12f, 25f));
            bool anyAlive = false;
            foreach (var n in w) if (n != null && !n.Dead) anyAlive = true;
            if (!anyAlive) yield break;
            Raise(c, known, at);
        }

        void Raise(Crime c, bool known, Vector3 at)
        {
            int sev = Severity(c);
            GameEvents.Add("lc_denuncias");
            if (known)
            {
                Identified = true;
                Wanted = Mathf.Max(Wanted, sev);
                LastKnown = LC.PPos; LastSeenT = Time.time;
                UIManager.I?.Notify("Procurada pela polícia (" + Stars() + ") — " + Name(c));
            }
            else UIManager.I?.Notify("Denúncia: " + Name(c) + ". A polícia vai até o local.");
            Dispatch(at, known, Name(c));
        }

        public string Stars() => new string('★', Wanted) + new string('☆', 3 - Wanted);

        /// <summary>Sends the patrol car to a place (a crime Harper saw and ignored, or one she committed).</summary>
        public void Dispatch(Vector3 at, bool forPlayer, string why)
        {
            if (Unit != null) { Unit.Retarget(at, forPlayer); return; }
            if (policeCar == null || dispatchCool > 0f) return;
            dispatchCool = 20f;
            Unit = PoliceUnit.Start(root, policeCar, at, forPlayer, rng);
            if (Unit == null) return;
            Debug.Log("[Lei] viatura a caminho de " + Mathf.RoundToInt(at.x) + "," + Mathf.RoundToInt(at.z) + " (" + why + ")");
        }

        /// <summary>1.0: a robbery the player let go is still police business: the patrol car passes after them, and later the radio says how it ended.</summary>
        public void Pursue(Vector3 at, List<Vector3> escape, string what)
        {
            Dispatch(at, false, "ocorrência: " + what); if (Unit != null && escape != null && Unit.Escape == null) Unit.Escape = escape; StartCoroutine(Outcome(what, escape != null));
        }

        IEnumerator Outcome(string what, bool byCar)
        {
            yield return new WaitForSeconds(rng.Range(70f, 120f)); if (!LC.Playing && !LC.Smoke) yield return new WaitUntil(() => LC.Playing);
            bool caught = rng.Chance(Mathf.Clamp((byCar ? 0.35f : 0.45f) + Reputation.Value * 0.003f + Org.Cleared * 0.06f, 0.15f, 0.85f)); GameEvents.Add(caught ? "crimes_presos" : "crimes_fugidos");
            LC.Note("Rádio: " + what.ToLowerInvariant() + (caught ? byCar ? ", carro parado na barreira, suspeitos presos" : ", suspeitos presos no mato" : ", suspeitos fugiram"));
        }

        public void UnitGone() { Unit = null; if (policeCar != null) { policeCar.SetActive(false); policeCar.transform.position = new Vector3(0f, -300f, -1250f); } }

        public void Seen() { LastKnown = LC.PPos; LastSeenT = Time.time; }

        public void Clear(string why)
        {
            if (Wanted > 0 && !string.IsNullOrEmpty(why)) UIManager.I?.Notify(why);
            Wanted = 0; Identified = false;
        }

        public void Escalate(int to) { Wanted = Mathf.Max(Wanted, to); Identified = true; Seen(); }

        // ------------------------------------------------------------------ loop

        void Update()
        {
            float dt = Time.deltaTime;
            noiseCool -= dt; threatCool -= dt; dispatchCool -= dt;
            if (GameManager.I == null || GameManager.I.State != GameState.Playing) return;
            if (Unit != null) { try { Unit.Tick(dt); } catch (Exception e) { Debug.LogError("[Lei] viatura: " + e); Unit.Dismiss(); } }
            // wanted fades when the police lose her
            if (Wanted > 0)
            {
                float lost = Time.time - LastSeenT;
                float need = Wanted >= 3 ? 150f : Wanted == 2 ? 100f : 70f;
                if (lost > need)
                {
                    Wanted--; LastSeenT = Time.time - need * 0.5f;
                    UIManager.I?.Notify(Wanted == 0 ? "A polícia perdeu o seu rastro." : "A polícia ainda procura você (" + Stars() + ").");
                    if (Wanted == 0) { Identified = false; Unit?.Leave(); }
                }
                decayT -= dt;
                if (decayT <= 0f)
                {
                    decayT = 30f;
                    // a known suspect: a patrol goes looking where she was last seen, never straight at her
                    if (Unit == null && Identified && !LC.CampaignBusy(LC.PPos)) Dispatch(LastKnown + new Vector3(rng.Range(-40f, 40f), 0f, rng.Range(-40f, 40f)), true, "busca");
                }
            }
        }

        // ------------------------------------------------------------------ merchants

        /// <summary>Shops: a counter that will not serve her (wanted, or she robbed it). Null when it serves.</summary>
        public static string Refusal(PlaceDef pl)
        {
            if (pl == null || pl.selfService) return null;
            int robbed = GameEvents.Count("lc_assalto_dia_" + pl.id);
            if (robbed > 0 && LC.Day - robbed < 3) return pl.displayName + ": \"Você de novo? Sai daqui antes que eu chame o xerife.\"";
            if (I != null && I.Wanted >= 2 && I.Identified) return pl.displayName + ": \"Não atendo gente procurada pela polícia. Some daqui.\"";
            return null;
        }

        public static bool Grateful(PlaceDef pl) => pl != null && (GameEvents.Has("lc_grato_" + pl.id) || (pl.poi != null && GameEvents.Has("lc_grato_" + pl.poi)));

        /// <summary>The shop counter's last line: hold up the cashier (with a gun in hand).</summary>
        public static ShopEntry RobEntry(PlaceDef pl)
        {
            if (pl == null || pl.selfService) return null;
            return new ShopEntry
            {
                label = "Assaltar o caixa  (crime)",
                enabled = LC.WeaponOut,
                buy = () => I?.Rob(pl),
            };
        }

        public void Rob(PlaceDef pl)
        {
            UIManager.I?.CloseInquiry();
            if (!LC.WeaponOut) { UIManager.I?.Notify("Você precisa estar com uma arma na mão."); return; }
            int cash = rng.Range(60, 150);
            Economy.Earn(cash, "assalto: " + pl.displayName);
            LC.SetCount("lc_assalto_dia_" + pl.id, LC.Day);
            GameEvents.Add("lc_assaltos");
            Reputation.Change(-6, "assaltou " + pl.displayName);
            LC.Think("O caixa me entregou tudo, as mãos tremendo. Não tem volta.", 3.5f);
            // the cashier always knows her; a robbery is reported even with no one else around
            Commit(Crime.Assalto, pl.counter, 30f);
            Identified = true; Wanted = Mathf.Max(Wanted, 2); Seen();
            Dispatch(pl.counter, true, "assalto");
            SaveSystem.RequestAutosave();
        }

        // ------------------------------------------------------------------ car break-ins

        void SetupBreakIns()
        {
            int i = 0;
            var seen = new HashSet<Transform>();
            foreach (var c in new[] { WorldMap.Town, WorldMap.AshTown })
            {
                var hits = Physics.OverlapSphere(LC.G(c), 130f, ~0, QueryTriggerInteraction.Ignore);
                foreach (var h in hits)
                {
                    var t = h.transform; while (t.parent != null && t.name != "Car" && t.name != "Pickup") t = t.parent;
                    if (t.name != "Car" && t.name != "Pickup") continue;
                    if (!seen.Add(t) || t.GetComponentInParent<LivingCounty>() != null || t.GetComponent<Vehicle>() != null) continue;
                    if (i >= 10) break;
                    int idx = i++;
                    var go = new GameObject("Arrombar");
                    go.transform.SetParent(t, false);
                    go.transform.localPosition = new Vector3(-1.05f, 1.0f, 0.3f);
                    var ai = go.AddComponent<ActionInteractable>();
                    ai.promptFunc = () => GameEvents.Has("lc_arrombado_" + idx) ? "" : "Arrombar o carro (crime)";
                    ai.condition = () => !GameEvents.Has("lc_arrombado_" + idx);
                    ai.action = () => BreakIn(idx, go.transform.position);
                    ai.EnsureTrigger(new Vector3(0.6f, 1f, 1.6f));
                    breakIns.Add((t, idx));
                }
            }
            Debug.Log("[Lei] " + breakIns.Count + " carros estacionados arrombáveis");
        }

        void BreakIn(int idx, Vector3 at)
        {
            if (GameEvents.Has("lc_arrombado_" + idx)) return;
            GameEvents.SetFlag("lc_arrombado_" + idx);
            AudioManager.At(SoundBank.I?.PunchHit, at, 0.9f);
            var inv = LC.P.Inv;
            int roll = rng.Range(0, 4);
            if (roll == 0) { inv.AmmoReserve += 8; LC.Note("+8 balas de pistola (porta-luvas)"); }
            else if (roll == 1) { inv.Medkits += 1; LC.Note("+1 kit médico (porta-luvas)"); }
            else { int m = rng.Range(15, 45); Economy.Earn(m, "porta-luvas"); }
            Commit(Crime.FurtoVeiculo, at, 40f);
            SaveSystem.RequestAutosave();
        }

        // ------------------------------------------------------------------ the fight ring behind the bar

        void SetupFightRing()
        {
            Vector2 at = WorldMap.Bar + new Vector2(-4f, 12f);
            var go = new GameObject("LutaClandestina");
            go.transform.SetParent(root, false);
            go.transform.position = LC.G(at, 1f);
            var ai = go.AddComponent<ActionInteractable>();
            ai.promptFunc = () => FightRing.Open ? (FightRing.Active ? "" : "Luta clandestina (apostar)") : "";
            ai.condition = () => FightRing.Open && !FightRing.Active;
            ai.action = () => FightRing.Offer(go.transform.position, rng);
            ai.EnsureTrigger(new Vector3(2.5f, 2f, 2.5f));
            FightRing.Spot = go.transform.position;
        }
    }

    /// <summary>Nights behind the Cervo Negro: a bare-knuckle fight with a bet. Shots end it (and are a crime).</summary>
    public static class FightRing
    {
        public static bool Active; public static Vector3 Spot; static EnemyBase foe; static int bet; static LcActor bookie;
        public static bool Open => LC.Hour >= 21f || LC.Hour < 2f;

        public static void Offer(Vector3 at, Rng rng)
        {
            LC.Choose("Luta clandestina", "Um círculo de caixotes atrás do bar, lanternas penduradas num varal. Um homem grande tira a camisa.\n\n" +
                "\"Sem arma de fogo. Coronhada e soco valem. Quem cair primeiro perde. Aposta dobra.\"\n\n<size=18><color=#9a9284>A luta é ilegal: se alguém chamar a polícia, conta como crime. Atirar encerra a luta.</color></size>",
                ("Apostar $20", () => Begin(at, 20, rng)),
                ("Apostar $50", () => Begin(at, 50, rng)),
                ("Só assistir", () => LC.Think("Cheiro de cerveja choca e sangue. Melhor não.", 2.5f)));
        }

        static void Begin(Vector3 at, int amount, Rng rng)
        {
            if (!Economy.Spend(amount, "aposta da luta")) { UIManager.I?.Notify("Sem dinheiro para essa aposta."); return; }
            bet = amount; Active = true;
            var p = LC.P;
            Vector3 c = at + (p.transform.position - at).normalized * -3f; c = LC.G(LC.V2(c));
            foe = EnemyBase.Spawn(EnemyType.Thug, c, LC.GroupPrefix + "luta", null, true);
            foe.maxHealth = 120f; foe.name = "Lutador";
            LC.Say("Bookie", "Valendo!", 2f);
            GameEvents.Add("lc_lutas");
            if (rng.Chance(0.2f)) LawDirector.I?.StartCoroutine(Tip(at));
            LivingCounty.I?.StartCoroutine(Watch());
        }

        static IEnumerator Tip(Vector3 at)
        {
            yield return new WaitForSeconds(25f);
            if (Active) { LC.Think("Alguém gritou: \"Polícia!\" — um vizinho chamou a viatura.", 3f); LawDirector.I?.Dispatch(at, false, "luta clandestina"); }
        }

        static IEnumerator Watch()
        {
            var p = LC.P;
            while (Active)
            {
                yield return new WaitForSeconds(0.25f);
                if (foe == null || p == null) { Stop(null); yield break; }
                if (foe.health <= 45f || !foe.IsAlive) { Stop(true); yield break; }
                if (p.health < 35f) { Stop(false); yield break; }
                if ((p.transform.position - Spot).sqrMagnitude > 30f * 30f) { Stop(false); yield break; }
            }
        }

        public static void Shot()
        {
            if (!Active) return;
            LC.Say("Bookie", "Arma de fogo?! Tá louco? Acabou a luta!", 3f);
            Stop(false);
        }

        static void Stop(bool? won)
        {
            Active = false;
            if (foe != null)
            {
                Vector3 fp = foe.transform.position; float yaw = foe.transform.eulerAngles.y;
                UnityEngine.Object.Destroy(foe.gameObject);
                // the loser walks it off
                if (LivingCounty.I != null)
                {
                    var a = LcActor.Create(LivingCounty.I.transform, fp, yaw, "thug1", NpcGun.None, "lutador", false);
                    a.WalkTo(LC.G(LC.V2(fp) + new Vector2(18f, 18f)));
                    UnityEngine.Object.Destroy(a.gameObject, 14f);
                }
                foe = null;
            }
            if (won == true) { Economy.Earn(bet * 2, "luta clandestina"); LC.Say("Bookie", "Temos um vencedor!", 3f); GameEvents.Add("lc_lutas_vencidas"); }
            else if (won == false) LC.Think("Perdi a aposta. E ganhei uns hematomas.", 3f);
            SaveSystem.RequestAutosave();
        }
    }

    /// <summary>The county's patrol car and its two officers: drive to the place, look around, talk, chase or fight.</summary>
    public class PoliceUnit
    {
        enum St { Driving, Search, Approach, Talk, Chase, Fight, Leaving, Pursuit }
        St st; GameObject car; LcMover mover; Vector3 target; bool forPlayer; float t, sirenT, talkCool, aimT;
        /// <summary>The road the robbers left by: the car does not stop at the scene, it goes after them.</summary>
        public List<Vector3> Escape; public bool Pursuing => st == St.Pursuit;
        readonly List<LcActor> men = new List<LcActor>();
        readonly Rng rng; Transform root; AudioSource siren; LocalNav nav;
        static AudioClip sirenClip;

        public static PoliceUnit Start(Transform root, GameObject car, Vector3 at, bool forPlayer, Rng rng)
        {
            // the car comes along the nearest road, from a point she cannot see
            Vector2 a2 = LC.V2(at);
            WorldMap.NearestRoad(a2, out var road);
            if (road == null || road.pts.Length < 2) return null;
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < road.pts.Length; i++) { float q = (road.pts[i] - a2).sqrMagnitude; if (q < bd) { bd = q; best = i; } }
            var path = new List<Vector3>();
            int dirStep = best >= road.pts.Length / 2 ? -1 : 1;
            int startIdx = best;
            for (int k = 0; k < road.pts.Length; k++)
            {
                int j = best - dirStep * k;
                if (j < 0 || j >= road.pts.Length) break;
                startIdx = j;
                if ((road.pts[j] - a2).magnitude > 220f && !LC.Visible(LC.G(road.pts[j]), 260f)) break;
            }
            for (int j = startIdx; j != best + dirStep; j += dirStep) { if (j < 0 || j >= road.pts.Length) break; path.Add(LC.G(road.pts[j])); }
            path.Add(LC.G(LC.V2(at) + (road.pts[best] - a2).normalized * Mathf.Min(10f, bd > 0f ? Mathf.Sqrt(bd) : 0f)));
            if (path.Count < 2) path.Insert(0, LC.G(road.pts[Mathf.Clamp(best - dirStep * 3, 0, road.pts.Length - 1)]));
            var u = new PoliceUnit(root, car, at, forPlayer, rng);
            Vector3 d = path[1] - path[0];
            car.transform.SetPositionAndRotation(path[0], Quaternion.LookRotation(new Vector3(d.x, 0f, d.z).normalized + Vector3.forward * 0.0001f));
            car.SetActive(true);
            u.mover = LcMover.Attach(car);
            u.mover.Drive(path, 20f, () => u.Arrive());
            return u;
        }

        PoliceUnit(Transform root, GameObject car, Vector3 at, bool forPlayer, Rng rng)
        {
            this.root = root; this.car = car; target = at; this.forPlayer = forPlayer; this.rng = rng;
            st = St.Driving; t = 150f;
            if (sirenClip == null) sirenClip = MakeSiren();
            siren = car.GetComponent<AudioSource>() ?? car.AddComponent<AudioSource>();
            // a real siren is loud up close and falls off with distance (logarithmic), it is not a flat wall of sound over 260 m;
            // it sounds only while the car is answering or chasing, and is switched off once the officers are on the scene (the lights stay)
            siren.clip = sirenClip; siren.loop = true; siren.spatialBlend = 1f; siren.rolloffMode = AudioRolloffMode.Logarithmic;
            siren.minDistance = 7f; siren.maxDistance = 220f; siren.dopplerLevel = 0.6f; siren.spread = 40f; siren.volume = 0f;
            if (forPlayer) siren.Play();
        }

        const float SirenVolume = 0.2f;   // was 0.55 with a linear fall-off: far too loud

        static AudioClip MakeSiren()
        {
            // wail: a rounded tone (fundamental + soft odd harmonics, low-passed) instead of a raw square wave, which was harsh
            int rate = 22050, n = rate * 4;
            var data = new float[n]; float ph = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float tt = i / (float)rate;
                float f = 620f + 520f * (0.5f - 0.5f * Mathf.Cos(tt * Mathf.PI * 2f * 0.25f));
                ph += f / rate;
                float w = ph * Mathf.PI * 2f;
                float v = Mathf.Sin(w) + 0.22f * Mathf.Sin(3f * w) + 0.08f * Mathf.Sin(5f * w);
                lp += (v - lp) * 0.35f;
                data[i] = lp;
            }
            return Synth.Clip("siren", data, rate, 0.6f);
        }

        void SirenTick(float dt)
        {
            if (siren == null) return;
            bool on = st == St.Chase || (st == St.Pursuit || ((st == St.Driving && Escape != null) || (st == St.Driving || st == St.Search) && forPlayer) && LC.Flat(car.transform.position, LC.PPos) > 25f);
            float target = on ? SirenVolume : 0f;
            siren.volume = Mathf.MoveTowards(siren.volume, target, dt * (on ? 0.25f : 0.12f));
            if (on && !siren.isPlaying) siren.Play();
            else if (!on && siren.isPlaying && siren.volume <= 0.001f) siren.Stop();
        }

        public void Retarget(Vector3 at, bool player) { target = at; forPlayer |= player; if (player && siren != null && !siren.isPlaying) siren.Play(); if (st == St.Leaving || st == St.Search) { st = St.Search; t = 60f; foreach (var m in men) m?.WalkTo(at, null, true); } }

        void Arrive()
        {
            if (car == null) return;
            if (Escape != null && Escape.Count > 2 && !forPlayer) { st = St.Pursuit; t = 45f; mover.Drive(Escape, 24f); mover.hurry = true; return; }
            Vector3 c = car.transform.position; Vector3 r = car.transform.right;
            string[] models = { "ash_guard", "ash_guardf" };
            for (int i = 0; i < 2; i++)
            {
                string m = CharacterModels.Has(models[i]) ? models[i] : "joe";
                var a = LcActor.Create(root, LC.G(LC.V2(c + r * (i == 0 ? 2.2f : -2.2f))), car.transform.eulerAngles.y, m, NpcGun.Pistol, i == 0 ? "Policial Tanner" : "Policial Ruiz", false);
                a.onHurt = (who, info) => Shot(who, info);
                men.Add(a);
            }
            st = St.Search; t = 50f;
            foreach (var m in men) m.WalkTo(target + new Vector3(rng.Range(-6f, 6f), 0f, rng.Range(-6f, 6f)));
        }

        public bool SeesPlayer()
        {
            var p = LC.P; if (p == null) return false;
            Vector3 eye = p.cam.transform.position;
            float range = LC.Night && !p.FlashlightOn ? 28f : 55f;
            foreach (var m in men)
            {
                if (m == null || m.dead) continue;
                Vector3 mp = m.transform.position + Vector3.up * 1.6f;
                if ((mp - eye).sqrMagnitude < range * range && LC.LineClear(mp, eye)) return true;
            }
            if (car != null && car.activeSelf && (car.transform.position - eye).sqrMagnitude < 40f * 40f && LC.LineClear(car.transform.position + Vector3.up * 1.4f, eye)) return true;
            return false;
        }

        public void Tick(float dt)
        {
            var law = LawDirector.I; var p = LC.P;
            t -= dt; talkCool -= dt;
            SirenTick(dt);
            bool sees = SeesPlayer();
            if (sees && law.Identified) law.Seen();
            switch (st)
            {
                case St.Driving:
                    if (t <= 0f) Dismiss();
                    break;
                case St.Pursuit:
                    if (t <= 0f || mover.done || (t < 38f && LC.Flat(car.transform.position, LC.PPos) > 120f && !LC.Visible(car.transform.position, 260f))) Dismiss();
                    break;
                case St.Search:
                    if (forPlayer && law.Wanted > 0 && sees)
                    {
                        if (law.Wanted >= 3 || p.InVehicle) { st = St.Chase; t = 90f; }
                        else { st = St.Approach; t = 40f; LC.Say("Policial Tanner", "Polícia! Parada aí, mãos onde eu possa ver!", 3f); }
                        break;
                    }
                    if (t <= 0f) Leave();
                    break;
                case St.Approach:
                    foreach (var m in men) if (m != null && !m.dead) { m.WalkTo(p.transform.position + (m.transform.position - p.transform.position).normalized * 3f, null, true); m.aimAt = p.cam.transform; m.aiming = law.Wanted >= 2; }
                    if (Closest() < 4.5f && talkCool <= 0f) { st = St.Talk; Talk(); }
                    else if (!sees && t < 25f) { st = St.Search; t = 40f; }
                    else if (t <= 0f || Closest() > 70f || p.InVehicle) { st = St.Chase; t = 90f; law.Escalate(2); }
                    CheckAim(dt);
                    break;
                case St.Talk:
                    if (Closest() > 9f) { st = St.Chase; t = 90f; law.Escalate(2); UIManager.I?.CloseInquiry(); LC.Say("Policial Ruiz", "Ele está fugindo!", 2f); }
                    CheckAim(dt);
                    break;
                case St.Chase:
                    // on foot: the officers run after her; in a car, the patrol car follows hers
                    if (siren != null && !siren.isPlaying) siren.Play();
                    if (p.InVehicle)
                    {
                        foreach (var m in men) if (m != null) m.gameObject.SetActive(false);
                        if (mover.follow == null) mover.Follow(p.InVehicleRef.transform, 12f, 34f);
                    }
                    else
                    {
                        if (mover.follow != null) mover.Halt();
                        foreach (var m in men)
                            if (m != null && !m.dead)
                            {
                                if (!m.gameObject.activeSelf) { m.gameObject.SetActive(true); m.Teleport(LC.G(LC.V2(car.transform.position + car.transform.right * 2.2f))); }
                                m.WalkTo(p.transform.position, null, true);
                                m.aimAt = p.cam.transform; m.aiming = true;
                            }
                        if (Closest() < 4f && talkCool <= 0f && law.Wanted < 3) { st = St.Talk; Talk(); }
                    }
                    CheckAim(dt);
                    if (law.Wanted == 0 || (!sees && t <= 0f)) Leave();
                    if (sees) t = Mathf.Max(t, 20f);
                    break;
                case St.Fight:
                    if (EnemyBase.AliveInGroup(LawDirector.PoliceGroup) == 0) { Leave(); law.Escalate(3); }
                    if (law.Wanted == 0) Leave();
                    break;
                case St.Leaving:
                    if (!LC.Visible(car.transform.position, 200f) || t <= 0f) Dismiss();
                    break;
            }
        }

        float Closest()
        {
            float best = 9999f; var pp = LC.PPos;
            foreach (var m in men) if (m != null && !m.dead && m.gameObject.activeSelf) best = Mathf.Min(best, LC.Flat(m.transform.position, pp));
            return best;
        }

        void CheckAim(float dt)
        {
            // pointing a gun at the officers for a moment is resisting
            var p = LC.P;
            if (!p.IsAiming) { aimT = 0f; return; }
            var cam = p.cam.transform;
            foreach (var m in men)
            {
                if (m == null || m.dead) continue;
                Vector3 to = m.transform.position + Vector3.up * 1.2f - cam.position;
                if (to.magnitude < 40f && Vector3.Angle(cam.forward, to) < 5f) { aimT += dt; if (aimT > 1.4f) Resist("Arma! Ele apontou a arma!"); return; }
            }
            aimT = 0f;
        }

        void Shot(LcActor who, DamageInfo info)
        {
            var p = LC.P;
            bool byHer = info.source == null || info.source == p.gameObject || (p.InVehicleRef != null && info.source == p.InVehicleRef.gameObject);
            if (!byHer) return;
            Reputation.Change(-8, "atacou a polícia");
            Resist("Policial ferido! Fogo!");
        }

        void Talk()
        {
            var law = LawDirector.I;
            talkCool = 20f;
            int sev = Mathf.Max(1, law.Wanted);
            int fine = 60 * sev + (sev >= 3 ? 200 : 0);
            UIManager.I?.CloseInquiry();
            var opts = new List<(string, Action)>();
            if (sev < 3) opts.Add(("Pagar a multa (" + Economy.Fmt(fine) + ")", () =>
            {
                if (Economy.Spend(fine, "multa")) { law.Clear(null); LC.Say("Policial Tanner", "Está liberado. Não quero te ver de novo nessa situação.", 3.5f); Reputation.Change(-1, "multado"); GameEvents.Add("lc_multas"); Leave(); }
                else LC.Say("Policial Tanner", "Sem dinheiro? Então vai ter que vir com a gente.", 3f);
            }));
            if (sev == 1) opts.Add(("Explicar-se", () =>
            {
                float ch = 0.35f + Reputation.Value / 150f;
                if (rng.Chance(Mathf.Clamp(ch, 0.1f, 0.9f))) { law.Clear(null); LC.Say("Policial Tanner", "Tá certo, investigador. Fica de olho, então. Boa noite.", 3.5f); Leave(); }
                else { LC.Say("Policial Tanner", "Essa história não cola. Multa ou delegacia.", 3f); talkCool = 0f; LivingCounty.I?.StartCoroutine(Again()); }
            }));
            opts.Add(("Render-se", () => Surrender(fine)));
            opts.Add(("Fugir", () => { st = St.Chase; t = 90f; law.Escalate(2); LC.Say("Policial Ruiz", "Ei! Volta aqui!", 2f); }));
            string body = "Os dois policiais do condado param a alguns metros, mãos perto do coldre.\n\n\"" +
                (sev >= 3 ? "Você está preso por " + law.LastCrime + ". Ajoelha e mãos na cabeça." : "Recebemos uma denúncia: " + law.LastCrime + ". Tem algo a dizer?") + "\"\n\n" +
                "<size=18><color=#9a9284>Procurada: " + law.Stars() + ". Atirar ou apontar a arma é resistir à prisão.</color></size>";
            LC.Choose("Polícia do condado", body, opts.ToArray());
        }

        IEnumerator Again() { yield return new WaitForSeconds(0.4f); if (st == St.Talk) Talk(); }

        void Surrender(int fine)
        {
            var law = LawDirector.I; var p = LC.P;
            int pay = Mathf.Min(Economy.Money, fine * 2);
            if (pay > 0) Economy.Spend(pay, "fiança");
            GameEvents.Add("lc_prisoes");
            law.Clear(null);
            LawDirector.I?.StartCoroutine(Cell(p, pay));
            Dismiss();
        }

        static IEnumerator Cell(PlayerController p, int pay)
        {
            UIManager.I?.Fade(1f, 0.8f);
            yield return new WaitForSeconds(0.9f);
            // a night in the sheriff's cell; the day goes on
            if (p.InVehicle && p.InVehicleRef != null) p.InVehicleRef.Exit();
            var cell = LC.G(WorldMap.Sheriff + new Vector2(0f, -9f));
            p.Teleport(cell, 0f);
            if (DayNight.I != null) DayNight.I.AdvanceTo(Mathf.Repeat(DayNight.I.hour + 8f, 24f));
            yield return new WaitForSeconds(0.3f);
            UIManager.I?.Fade(0f, 1f);
            LC.Think("Uma noite na cela do xerife. A fiança levou " + Economy.Fmt(pay) + ". Pelo menos ninguém atirou.", 5f);
            SaveSystem.RequestAutosave();
        }

        void Resist(string shout)
        {
            if (st == St.Fight) return;
            UIManager.I?.CloseInquiry();
            var law = LawDirector.I;
            law.Escalate(3); law.LastCrime = LawDirector.Name(Crime.AgressaoPolicial);
            LC.Say("Policial Tanner", shout, 2.5f);
            st = St.Fight;
            Vector3 c = car.transform.position;
            if (LocalNav.Needed(c) && nav == null) nav = LocalNav.Bake(c);
            foreach (var m in men.ToArray())
            {
                if (m == null || m.dead) continue;
                if (!m.gameObject.activeSelf) { m.gameObject.SetActive(true); m.Teleport(LC.G(LC.V2(c + car.transform.right * 2.2f))); }
                var e = m.ToEnemy(EnemyType.Police, LawDirector.PoliceGroup, true, null);
                e.maxHealth = 130f;
            }
            men.Clear();
            mover.Halt();
        }

        public void Leave()
        {
            if (st == St.Leaving) return;
            st = St.Leaving; t = 40f;
            if (siren != null) siren.Stop();
            foreach (var m in men) if (m != null) UnityEngine.Object.Destroy(m.gameObject);
            men.Clear();
            if (car != null && car.activeSelf)
            {
                Vector3 f = car.transform.forward;
                mover.Drive(new[] { car.transform.position + f * 5f, LC.G(LC.V2(car.transform.position + f * 260f)) }, 18f);
            }
        }

        public void Dismiss()
        {
            foreach (var m in men) if (m != null) UnityEngine.Object.Destroy(m.gameObject);
            men.Clear();
            foreach (var e in EnemyBase.All.ToArray())
                if (e != null && e.group == LawDirector.PoliceGroup && (!e.IsAlive || !LC.Visible(e.transform.position, 150f))) UnityEngine.Object.Destroy(e.gameObject);
            if (siren != null) siren.Stop();
            mover?.Halt();
            nav?.Remove(); nav = null;
            LawDirector.I?.UnitGone();
        }
    }
}
