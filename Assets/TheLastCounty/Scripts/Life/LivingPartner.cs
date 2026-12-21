using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Living County 2.0: Wes Hadley, the old hunter's son, can ride along. He is met at his father's deer stand in the
    /// valley's west woods (by day) and joins once Harper has finished her first case. He follows (or waits: T), gets in
    /// and out of the truck with her, stays behind cover and shoots only at men who are already fighting her (never at
    /// civilians or the police). He takes no damage (a companion who cannot die cannot break the story), and when he is
    /// stuck or left far behind he catches up out of sight. Talking to him dismisses him back to the stand.
    /// State: flag lc_wes (recruited), counter lc_wes_espera (1 while told to wait). Nothing else is saved.
    /// </summary>
    public class PartnerDirector : MonoBehaviour
    {
        public static PartnerDirector I;
        public const string Name = "Wes Hadley", Flag = "lc_wes", WaitKey = "lc_wes_espera";
        public LcActor Wes { get; private set; }
        public bool Recruited => GameEvents.Has(Flag);
        public bool Following => Recruited && GameEvents.Count(WaitKey) == 0 && Wes != null && Wes.gameObject.activeSelf;
        Vector3 standPos; float standYaw;
        float shootT, thinkT, checkT, coverT;
        bool hiddenInCar, inited;
        ActionInteractable talk;
        readonly Rng rng = new Rng(System.Environment.TickCount ^ 0x77);

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        void Init()
        {
            inited = true;
            var site = Discoveries.Get("posto_hadley");
            Vector3 c = site != null ? site.pos : LC.G(new Vector2(-110f, -820f));
            float y = site != null ? site.yaw : 100f;
            standPos = LC.G(LC.V2(c) + LC.V2(Quaternion.Euler(0f, y, 0f) * new Vector3(2.6f, 0f, -2.2f)));
            standYaw = y + 180f;
        }

        void Spawn(Vector3 at, float yaw)
        {
            if (Wes != null) return;
            Wes = LcActor.Create(transform, at, yaw, CharacterModels.Has("ash_m2") ? "ash_m2" : "joe", NpcGun.Rifle, Name, false);
            Wes.walk = 1.6f; Wes.run = 5.6f;
            Wes.onHurt = (a, info) => { };   // he cannot be hurt
            var go = new GameObject("FalarWes");
            go.transform.SetParent(Wes.transform, false);
            go.transform.localPosition = new Vector3(0f, 1f, 0f);
            talk = go.AddComponent<ActionInteractable>();
            talk.promptFunc = () => "Falar com " + Name;
            talk.action = Talk;
            talk.EnsureTrigger(new Vector3(0.9f, 1.8f, 0.9f));
        }

        void Despawn() { if (Wes != null) Destroy(Wes.gameObject); Wes = null; }

        void Update()
        {
            if (GameManager.I == null || GameManager.I.State != GameState.Playing || SaveSystem.Restoring) return;
            var p = LC.P; if (p == null) return;
            if (!inited) Init();
            float dt = Time.deltaTime;
            checkT -= dt;
            if (!Recruited)
            {
                // at the stand by day, when the player is close
                bool there = LC.Hour >= 6.5f && LC.Hour < 19f && LC.Flat(p.transform.position, standPos) < 120f;
                if (there && Wes == null && !LC.Visible(standPos, 80f)) Spawn(standPos, standYaw);
                if (!there && Wes != null && !LC.Visible(Wes.transform.position, 120f)) Despawn();
                if (Wes != null) Wes.lookAt = LC.Flat(Wes.transform.position, p.transform.position) < 8f ? p.transform : null;
                return;
            }
            if (Wes == null)
            {
                // recruited (after a load): he is back at her side, or at the stand when told to wait
                if (GameEvents.Count(WaitKey) == 0) { if (LC.BehindSpot(12f, rng, out var at)) Spawn(at, p.transform.eulerAngles.y); }
                else if (LC.Flat(p.transform.position, standPos) < 150f && !LC.Visible(standPos, 100f)) Spawn(standPos, standYaw);
                return;
            }
            if (GameInput.PartnerPressed && !GameInput.BlockGameplay && LC.Flat(Wes.transform.position, p.transform.position) < 60f) ToggleWait();
            if (GameEvents.Count(WaitKey) == 1) { Combat(dt, 30f); return; }

            // in the truck: he rides along (hidden), and gets out with her
            if (p.InVehicle) { if (!hiddenInCar) { hiddenInCar = true; Wes.gameObject.SetActive(false); } return; }
            if (hiddenInCar)
            {
                hiddenInCar = false;
                Vector3 side = LC.PPos + p.transform.right * 2.4f - p.transform.forward * 1f;
                Wes.gameObject.SetActive(true); Wes.Teleport(side);
            }
            Vector3 pp = p.transform.position;
            float d = LC.Flat(Wes.transform.position, pp);
            // left far behind (the horse, a long run): he catches up where she cannot see
            if (d > 70f && checkT <= 0f)
            {
                checkT = 2f;
                if (LC.BehindSpot(14f, rng, out var at) && !LC.Visible(Wes.transform.position, 120f)) Wes.Teleport(at);
            }
            bool fight = Combat(dt, 45f);
            if (!fight)
            {
                Vector3 slot = pp - p.transform.forward * 2.6f + p.transform.right * 1.6f;
                if (d > 3.5f) Wes.WalkTo(slot, null, d > 9f || p.IsSprinting || p.Mounted);
                else Wes.Stop();
                Wes.lookAt = d < 6f ? null : p.transform;
            }
            // never in her way: a step aside when she walks into him
            if (d < 1.1f) Wes.Teleport(Wes.transform.position + (Wes.transform.position - pp).normalized * 0.8f);
            thinkT -= dt;
        }

        /// <summary>Shoots at the nearest man who is fighting Harper and in his line of fire. True while there is one.</summary>
        bool Combat(float dt, float range)
        {
            EnemyBase best = null; float bd = range * range;
            Vector3 wp = Wes.transform.position + Vector3.up * 1.5f;
            foreach (var e in EnemyBase.All)
            {
                if (e == null || !e.IsAlive || e.type == EnemyType.Police) continue;
                if (e.state == AIState.Waiting || e.state == AIState.Patrol) continue;   // only men who are already fighting
                float q = (e.transform.position - Wes.transform.position).sqrMagnitude;
                if (q < bd) { bd = q; best = e; }
            }
            if (best == null) { Wes.aiming = false; Wes.aimAt = null; return false; }
            Vector3 aim = best.transform.position + Vector3.up * 1.3f;
            Wes.aimAt = best.transform; Wes.aiming = true;
            // crouch-walk to cover: a step to the side of the line of fire every few seconds
            coverT -= dt;
            if (coverT <= 0f && GameEvents.Count(WaitKey) == 0)
            {
                coverT = rng.Range(3f, 5f);
                Vector3 side = Vector3.Cross(Vector3.up, (best.transform.position - Wes.transform.position).normalized) * rng.Range(-3f, 3f);
                Wes.WalkTo(LC.G(LC.V2(Wes.transform.position + side)));
            }
            shootT -= dt;
            if (shootT <= 0f)
            {
                shootT = rng.Range(1.1f, 1.8f);
                if (LC.LineClear(wp, aim) && !PlayerInLine(wp, aim)) Wes.ShootAt(best.transform, aim, 34f, Mathf.Clamp(0.65f - Mathf.Sqrt(bd) * 0.008f, 0.3f, 0.6f));
            }
            if (thinkT <= 0f) { thinkT = 25f; LC.Say(Name, rng.Chance(0.5f) ? "Te cubro!" : "Abaixa, investigador!", 2f); }
            return true;
        }

        static bool PlayerInLine(Vector3 a, Vector3 b)
        {
            Vector3 pp = LC.PPos + Vector3.up * 1f;
            Vector3 ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(pp - a, ab) / ab.sqrMagnitude);
            return (a + ab * t - pp).sqrMagnitude < 1.2f * 1.2f;
        }

        void ToggleWait()
        {
            bool wait = GameEvents.Count(WaitKey) == 0;
            LC.SetCount(WaitKey, wait ? 1 : 0);
            if (wait) { Wes.Stop(); LC.Say(Name, "Fico aqui. Grita se precisar.", 2.5f); }
            else LC.Say(Name, "Tô contigo.", 2f);
        }

        void Talk()
        {
            var p = LC.P;
            if (!Recruited)
            {
                var mm = MissionManager.I;
                bool ready = mm != null && mm.CompletedMissions >= 1;
                LC.Choose(Name, "Um homem magro, de boné de caçador, com o rifle do pai no ombro. \"Você é a investigadora da cidade. Meu pai falava que o condado ia precisar de gente como você.\"\n\n" +
                          (ready ? "\"Se quiser companhia na estrada, eu conheço cada trilha daqui até o Passo.\"" : "\"Resolve o seu primeiro caso. Aí a gente conversa.\""),
                    ready ? ("Chamar Wes para ir junto", () => { GameEvents.SetFlag(Flag); LC.SetCount(WaitKey, 0); LC.Note(Name + " agora acompanha você. T: seguir/esperar."); LC.Say(Name, "Vou pegar o casaco.", 2f); SaveSystem.RequestAutosave(); }) : ("Até mais", () => { }),
                    ("Perguntar sobre o pai", () => LC.Talk(null, new DialogueLine(Name, "Ele passava as madrugadas nesse posto. Dizia que o cervo só sai quando a cidade dorme."),
                                                              new DialogueLine(Name, "O caderno dele ficou por aí. Se achar, lê. Tem coisa que nem eu sabia."))),
                    ("Seguir caminho", () => { }));
                return;
            }
            bool waiting = GameEvents.Count(WaitKey) == 1;
            LC.Choose(Name, "\"E aí, investigador?\"",
                (waiting ? "Vem comigo (seguir)" : "Espera aqui", ToggleWait),
                ("Pode ir para casa (dispensar)", () =>
                {
                    GameEvents.Add(Flag + "_dispensas");
                    // flags cannot be cleared: being dismissed is "recruited, waiting at the stand"
                    LC.SetCount(WaitKey, 1);
                    LC.Say(Name, "Tô no posto de caça, se precisar. É só passar lá.", 3f);
                    Wes.WalkTo(standPos);
                    Destroy(Wes.gameObject, 12f); Wes = null;
                    SaveSystem.RequestAutosave();
                }),
                ("Nada, vamos", () => { }));
        }
    }
}
