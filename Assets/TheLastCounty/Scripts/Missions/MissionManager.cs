using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace TheLastCounty
{
    public class MissionStep
    {
        public string text;
        public Func<string> progress;        // optional "(1/3)" suffix
        public Func<Vector3?> marker;        // world position for the HUD marker
        public Func<bool> done;
        public Action enter;
        public Vector3? checkpoint; public float checkpointYaw;
    }

    public class Mission
    {
        public string id, title, summary, rewardText;
        public List<MissionStep> steps = new List<MissionStep>();
        public Action reward;
    }

    /// <summary>
    /// Story progression: a prologue and four investigation missions (disappearance, murder,
    /// the Hale farm, the gang's camp), each made of steps with an objective text, a HUD marker,
    /// a completion condition, checkpoints and rewards. The supernatural "Lenda do Oco" is an
    /// optional side case around the altar in the woods.
    /// </summary>
    static class MissionExt
    {
        public static T Also<T>(this T t, Action<T> a) { a(t); return t; }
    }

    public partial class MissionManager : MonoBehaviour
    {
        public static MissionManager I;
        public readonly List<Mission> missions = new List<Mission>();
        public int missionIndex = -1, stepIndex;
        public bool Started;
        WorldRefs R;
        PlayerController P => PlayerController.I;
        bool bartenderFirst = true;
        EnemyBase boss;
        NpcCharacter reyesNpc, rayNpc, craneNpc, walterNpc, marthaNpc, pruittNpc;

        public Mission Current => missionIndex >= 0 && missionIndex < missions.Count ? missions[missionIndex] : null;
        public MissionStep CurrentStep => Current != null && stepIndex < Current.steps.Count ? Current.steps[stepIndex] : null;
        public int CompletedMissions { get; private set; }

        void Awake() { I = this; }

        public void Init(WorldRefs refs)
        {
            R = refs;
            Cases.Init();
            try { CaseContent.SetupWorld(R); } catch (Exception e) { Debug.LogError("[Casos] falha ao montar a capela: " + e); }
            try { SetupStoryCast(); } catch (Exception e) { Debug.LogError("[Missões] falha ao montar o elenco: " + e); }
            SetupStorySpots();
            try { SetupChapter2(); } catch (Exception e) { Debug.LogError("[Capítulo 2] falha ao montar o elenco: " + e); }
            try { SetupChapter3(); } catch (Exception e) { c3Ready = false; Debug.LogError("[Capítulo 3] falha ao montar o elenco: " + e); }
            try { Pushable.SetupWorld(); } catch (Exception e) { Debug.LogError("[Física] falha ao preparar objetos leves: " + e); }
            try { Economy.SetupServices(transform); } catch (Exception e) { Debug.LogError("[Economia] falha ao montar lojas e serviços: " + e); }
            try { RuralLife.Create(transform, R); } catch (Exception e) { Debug.LogError("[Vale] falha ao montar o tráfego e as ocorrências: " + e); }
            BuildMissions();
            var we = new GameObject("WorldEvents").AddComponent<WorldEvents>(); we.transform.SetParent(transform, false); we.Init();

            // bartender is always available
            BartenderDefault();
            R.caleb.talk.lines = () => (GameEvents.Has("ending_talk")
                ? new[] { new DialogueLine(StoryContent.Caleb, "O papai e a mamãe voltaram! O Sr. Crane disse que vai me ensinar a pescar truta no lago.") }
                : GameEvents.Has("caleb_rescued")
                ? new[] { new DialogueLine(StoryContent.Caleb, "A xerife disse que vou ficar aqui até tudo acabar. Por favor... acha meus pais antes do Lyle.") }
                : StoryContent.CalebRescue());

            // garage roll-up door
            var roll = R.garageDoor.GetComponent<RollUpDoor>();
            roll.condition = () => GameEvents.Count("gas_clues") >= 3 && GameEvents.Has("doc_notebook_reyes");
            roll.failMessage = "Cadeado novo, trancado por dentro... e ouço vozes lá dentro. Melhor investigar o posto inteiro antes de entrar.";
            roll.onOpened = OnGarageOpened;

            // altar (optional supernatural case)
            R.altar.condition = () => P.Inv.HasItem("lamp_oil") && GameEvents.Has("doc_ritual_pages");
            R.altar.promptFunc = () => P.Inv.HasItem("lamp_oil") && GameEvents.Has("doc_ritual_pages") ? "Derramar querosene e queimar o altar" : "Examinar o altar";
            R.altar.failMessage = "Um altar de ossos empilhado há duzentos anos... As anotações da Ada Crane, na cabana, devem explicar isto. E eu precisaria de algo inflamável.";
            R.altar.action = BurnAltar;
        }

        public void Begin()
        {
            Started = true;
            StartMission(0);
        }

        void StartMission(int i)
        {
            missionIndex = i; stepIndex = 0;
            var m = Current;
            if (m == null) return;
            UIManager.I?.Banner(i == 0 ? "PRÓLOGO" : "NOVA MISSÃO", m.title, m.summary);
            AudioManager.I?.Sting(SoundBank.I.StingStart, 0.6f);
            EnterStep();
        }

        void EnterStep()
        {
            var s = CurrentStep;
            if (s == null) return;
            if (s.checkpoint.HasValue) SetCheckpoint(s.checkpoint.Value, s.checkpointYaw);
            s.enter?.Invoke();
            UIManager.I?.ObjectiveChanged();
            SaveSystem.RequestAutosave();
        }

        bool suppressSpawns;

        /// <summary>
        /// Loading a save (flags, case file and inventory are already restored): re-applies the lasting
        /// world changes of the story so far, then re-enters the saved step. Earlier steps of the current
        /// mission are replayed silently (NPC lines, cast) without their enemies.
        /// </summary>
        public void Resume(int mission, int step, int completed)
        {
            Started = true;
            CompletedMissions = completed;
            bartenderFirst = !GameEvents.Has("talked_bartender");
            missionIndex = Mathf.Clamp(mission, 0, missions.Count);
            RestoreWorld();
            var m = Current;
            if (m == null) { UIManager.I?.ObjectiveChanged(); return; }
            stepIndex = Mathf.Clamp(step, 0, m.steps.Count - 1);
            // a save from a build where chapter 2 was the end of the story keeps a stale step index: start chapter 3 at the top
            if (m.id == "c3_arrive" && !GameEvents.Has("c3_brief")) stepIndex = 0;
            int target = stepIndex;
            for (int i = 0; i <= target; i++)
            {
                stepIndex = i;
                suppressSpawns = i < target;
                var s = m.steps[i];
                try
                {
                    if (s.checkpoint.HasValue) SetCheckpoint(s.checkpoint.Value, s.checkpointYaw);
                    s.enter?.Invoke();
                }
                catch (Exception e) { if (i == target) Debug.LogWarning("[Save] etapa " + m.id + "/" + i + ": " + e.Message); }
            }
            suppressSpawns = false;
            stepIndex = target;
            // the garage ambush is spawned when the door opens, not by a step
            if (m.id == "m1" && GameEvents.Has("garage_open") && stepIndex == 4) SpawnGarageAmbush();
            UIManager.I?.ObjectiveChanged();
        }

        /// <summary>Lasting world changes of the story, derived from the flags.</summary>
        void RestoreWorld()
        {
            var roll = R.garageDoor != null ? R.garageDoor.GetComponent<RollUpDoor>() : null;
            if (GameEvents.Has("garage_open") && roll != null) roll.OpenInstant();
            if (reyesNpc != null && GameEvents.Has("garage_open")) reyesNpc.gameObject.SetActive(true);
            if (reyesNpc != null && GameEvents.Has("reyes_freed"))
            {
                reyesNpc.SetCrouched(false);
                reyesNpc.Teleport(Floor(Station(3.5f, -0.6f)), StationYaw + 180f);
            }
            if (GameEvents.Has("ray_caught"))
            {
                rayNpc = TownLife.I != null ? TownLife.I.Claim("Ray") : null;
                if (rayNpc != null)
                {
                    rayNpc.Teleport(Floor(Station(-3.6f, 4.6f)), StationYaw);
                    rayNpc.SetLines(() => new[] { new DialogueLine(StoryContent.Ray, "Eu já falei tudo, investigador. Só... não deixa o Lyle saber que fui eu que abri a boca.") });
                }
            }
            if (GameEvents.Has("caleb_rescued") && R.caleb != null)
            {
                R.caleb.SetCrouched(false);
                R.caleb.Teleport(R.calebSafeSpot, R.calebSafeYaw);
            }
            int m3 = missions.FindIndex(x => x.id == "m3");
            if (GameEvents.Has("mission_done_m2") || (m3 >= 0 && missionIndex >= m3))
                foreach (var n in new[] { craneNpc, walterNpc, marthaNpc, pruittNpc }) if (n != null) n.gameObject.SetActive(true);
            if (GameEvents.Has("ending_talk")) MoveCastForEpilogue();
            if (GameEvents.Has("altar_burned") && R.altarRoot != null)
            {
                FX.Fire(R.altarRoot, R.altarPos + Vector3.up * 1.1f, 1.6f, true);
                if (!GameEvents.Has("boss_dead")) StartCoroutine(BossArrives());
            }
            if (GameEvents.Has("boss_dead")) NightSpawner.I?.Disable();
            RestoreChapter2();
            try { RestoreChapter3(); } catch (Exception e) { Debug.LogWarning("[Capítulo 3] restauração: " + e.Message); }
        }

        void SpawnGarageAmbush()
        {
            var a = EnemyBase.Spawn(EnemyType.Thug, R.garageInside + new Vector3(-1.2f, 0f, -1.6f), "m1_garage", null, true);
            var b = EnemyBase.Spawn(EnemyType.Gunman, R.garageInside + new Vector3(0.6f, 0f, 0.4f), "m1_garage", null, true);
            a.ForceAlert(); b.ForceAlert();
        }

        void SetCheckpoint(Vector3 pos, float yaw)
        {
            if (P == null) return;
            P.SpawnPoint = pos + Vector3.up * 0.1f; P.SpawnYaw = yaw;
        }

        void Update()
        {
            if (!Started || GameManager.I == null || GameManager.I.State != GameState.Playing) return;
            if (!GameEvents.Has("oco_started") && R.altarPos != Vector3.zero && Near(R.altarPos, 20f))
            {
                GameEvents.SetFlag("oco_started");
                AudioManager.I?.Sting(SoundBank.I.StingDiscover, 0.7f);
                UIManager.I?.Thought("Um altar de ossos... A lenda do Oco que a cidade tanto teme. Não tem nada a ver com a quadrilha — mas tem alguma coisa me observando daqui.", 6f);
            }
            Chapter2Update();
            Chapter3Update();
            var s = CurrentStep;
            if (s == null) return;
            if (s.done != null && s.done())
            {
                stepIndex++;
                if (stepIndex >= Current.steps.Count) CompleteMission();
                else
                {
                    AudioManager.UI(SoundBank.I.UINotify, 0.5f);
                    EnterStep();
                }
            }
        }

        /// <summary>Smoke test only: advances the current step as if its condition had been met.</summary>
        public void DebugAdvanceStep()
        {
            if (CurrentStep == null) return;
            stepIndex++;
            if (stepIndex >= Current.steps.Count) CompleteMission();
            else EnterStep();
        }

        void CompleteMission()
        {
            var m = Current;
            m.reward?.Invoke();
            if (missionIndex > 0)
            {
                CompletedMissions++;
                UIManager.I?.Banner("MISSÃO CONCLUÍDA", m.title, string.IsNullOrEmpty(m.rewardText) ? "" : "Recompensa: " + m.rewardText);
                AudioManager.I?.Sting(SoundBank.I.StingComplete, 0.8f);
                GameEvents.SetFlag("mission_done_" + m.id);
                Economy.Reward("m_" + m.id, Economy.MissionReward(m.id), m.title);
            }
            if (missionIndex + 1 < missions.Count) StartMission(missionIndex + 1);
            else { missionIndex = missions.Count; UIManager.I?.ObjectiveChanged(); SaveSystem.RequestAutosave(); }
        }

        public string ObjectiveTitle => Current != null ? Current.title : (Started ? "Livre" : "");
        public string ObjectiveText
        {
            get
            {
                var s = CurrentStep;
                if (s == null) return Started ? "Explore Blackwood livremente." : "";
                return s.text + (s.progress != null ? " " + s.progress() : "");
            }
        }
        public Vector3? MarkerPos => CurrentStep?.marker?.Invoke();
        public EnemyBase Boss => boss != null && boss.IsAlive ? boss : null;

        public void OnRespawn()
        {
            UIManager.I?.ObjectiveChanged();
        }

        void BartenderDefault()
        {
            R.bartender.SetLines(() => StoryContent.BartenderTalk(bartenderFirst), () =>
            {
                if (bartenderFirst)
                {
                    bartenderFirst = false;
                    P.Inv.Medkits++;
                    UIManager.I?.Notify("+1 kit médico  (H para usar)");
                    AudioManager.UI(SoundBank.I.Pickup, 0.6f);
                    GameEvents.SetFlag("talked_bartender");
                }
                else if (GameEvents.Has("bud_asked") && !Cases.Has("hank_alibi"))
                {
                    Cases.Collect("hank_alibi");
                    Cases.Hear("hank_bud", "relogio", StoryContent.Bartender, "Bud Carter passou a tarde inteira no bar, com cinco testemunhas.");
                }
            });
        }

        // ------------------------------------------------------------------ helpers

        static Vector3[] PatrolAround(Vector3 c, float r, int n, int seed)
        {
            var rng = new Rng(seed);
            var pts = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f + rng.Range(-0.3f, 0.3f);
                Vector2 p = new Vector2(c.x + Mathf.Cos(a) * r * rng.Range(0.6f, 1f), c.z + Mathf.Sin(a) * r * rng.Range(0.6f, 1f));
                pts[i] = WorldMap.Ground(p);
            }
            return pts;
        }

        EnemyBase Spawn(EnemyType t, Vector2 pos, string group, float patrolR = 10f, bool aggressive = false)
        {
            if (suppressSpawns) return null;   // replaying an earlier step while loading a save
            Vector3 w = WorldMap.Ground(pos, 0.1f);
            return EnemyBase.Spawn(t, w, group, PatrolAround(w, patrolR, 4, (int)(pos.x * 7 + pos.y)), aggressive);
        }

        Vector3? NearestInGroup(params string[] groups)
        {
            Vector3? best = null; float bd = float.MaxValue;
            foreach (var e in EnemyBase.All)
            {
                if (e == null || !e.IsAlive || Array.IndexOf(groups, e.group) < 0) continue;
                float d = (e.transform.position - P.transform.position).sqrMagnitude;
                if (d < bd) { bd = d; best = e.transform.position + Vector3.up * 2f; }
            }
            return best;
        }

        int Alive(params string[] groups) { int n = 0; foreach (var g in groups) n += EnemyBase.AliveInGroup(g); return n; }

        bool Near(Vector3 p, float r) => P != null && Ext.FlatDistance(P.transform.position, p) < r;

        void Give(int ammo, int medkits)
        {
            if (ammo > 0) P.Inv.AmmoReserve += ammo;
            if (medkits > 0) P.Inv.Medkits += medkits;
            AudioManager.UI(SoundBank.I.Pickup, 0.7f);
        }

        Vector3 SheriffMarker => R.sheriff.transform.position + Vector3.up * 2.1f;
        static Vector3? Above(NpcCharacter n, float h = 2.1f) => n != null && n.gameObject.activeInHierarchy ? n.transform.position + Vector3.up * h : (Vector3?)null;

        /// <summary>Floor height under a point (building floors included).</summary>
        static Vector3 Floor(Vector3 p) { Physics.SyncTransforms(); return new Vector3(p.x, Ext.StandHeight(p, p.y), p.z); }

        NpcCharacter StoryNpc(Vector3 pos, float yaw, string name, bool female = false)
            => NpcCharacter.Create(transform, Floor(pos), yaw, name, new Color(0.4f, 0.4f, 0.38f), new Color(0.25f, 0.25f, 0.28f), new Color(0.85f, 0.68f, 0.56f), false, female);

        Vector3 Station(float x, float z) => R.sheriffStation.TransformPoint(new Vector3(x, 0.2f, z));
        float StationYaw => R.sheriffStation.eulerAngles.y;
        Vector3 StationDoor => R.sheriffStation.TransformPoint(new Vector3(0, 0, -8.5f));

        // ------------------------------------------------------------------ story

        void BuildMissions()
        {
            Vector3 gas = WorldMap.Ground(WorldMap.GasStation);
            Vector3 farm = R.farmYard;
            Vector3 church = WorldMap.Ground(WorldMap.Church + new Vector2(0, -20f));
            Vector3 camp = R.gangCamp != Vector3.zero ? R.gangCamp : WorldMap.Ground(new Vector2(-323f, 10f));

            // ---------------- prologue
            var m0 = new Mission { id = "intro", title = "Chegada a Blackwood", summary = "A xerife Ruth Calloway pediu ajuda ao estado. Encontre-a na delegacia." };
            m0.steps.Add(new MissionStep
            {
                text = "Fale com a xerife na delegacia",
                marker = () => SheriffMarker,
                enter = () =>
                {
                    R.sheriff.SetLines(StoryContent.SheriffIntro, () =>
                    {
                        if (GameEvents.Has("talked_sheriff_intro")) return;
                        GameEvents.SetFlag("talked_sheriff_intro");
                        Give(12, 0);
                        UIManager.I?.Notify("+12 munições .45");
                    });
                },
                done = () => GameEvents.Has("talked_sheriff_intro"),
            });
            missions.Add(m0);

            // ---------------- mission 1: the disappearance of deputy Reyes (kidnapped by a gang, not by a monster)
            var m1 = new Mission
            {
                id = "m1", title = "O Desaparecimento",
                summary = "O ajudante Tom Reyes sumiu no posto Petro 9, a leste pela Rota 9. O último chamado falava de um caminhão e terminou em tiros.",
                rewardText = "+16 munições, +1 kit médico",
                reward = () => Give(16, 1),
            };
            m1.steps.Add(new MissionStep
            {
                text = "Vá até o posto Petro 9 (Rota 9, leste)",
                marker = () => gas + Vector3.up * 3f,
                checkpoint = StationDoor, checkpointYaw = 180f,
                enter = () => R.sheriff.SetLines(StoryContent.SheriffWaitingM1),
                done = () => Near(gas, 48f),
            });
            m1.steps.Add(new MissionStep
            {
                text = "Investigue o posto fechado",
                progress = () => "(" + Mathf.Min(3, GameEvents.Count("gas_clues")) + "/3 pistas)",
                marker = () =>
                {
                    foreach (var c in R.gasClues)
                    {
                        if (c == null) continue;
                        var cs = c.GetComponent<ClueSpot>();
                        var ai = c.GetComponent<ActionInteractable>();
                        if ((cs != null && cs.CanInteract) || (ai != null && ai.CanInteract)) return c.transform.position + Vector3.up * 0.5f;
                    }
                    return null;
                },
                checkpoint = WorldMap.Ground(WorldMap.GasStation + new Vector2(-24f, -20f)), checkpointYaw = 60f,
                enter = () =>
                {
                    UIManager.I?.Thought("Viatura com as luzes ligadas, cascalho revirado... e dois homens armados de guarda. Não são policiais.");
                    Spawn(EnemyType.Gunman, WorldMap.GasStation + new Vector2(-14f, 8f), "m1_yard", 12f);
                    Spawn(EnemyType.Thug, WorldMap.GasStation + new Vector2(22f, -6f), "m1_yard", 10f);
                },
                done = () => GameEvents.Count("gas_clues") >= 3,
            });
            m1.steps.Add(new MissionStep
            {
                text = "Procure o caderno do ajudante Reyes dentro da loja",
                marker = () => R.gasNotebook != null && R.gasNotebook.gameObject.activeSelf ? R.gasNotebook.transform.position + Vector3.up * 0.4f : (Vector3?)null,
                done = () => GameEvents.Has("doc_notebook_reyes"),
            });
            m1.steps.Add(new MissionStep
            {
                text = "Abra a porta da oficina",
                marker = () => R.garageDoor.position + Vector3.up * 0.5f,
                enter = () => UIManager.I?.Thought("Cadeado novo e vozes lá dentro. Se o Reyes estiver vivo, é ali. Melhor recarregar antes."),
                done = () => GameEvents.Has("garage_open"),
            });
            m1.steps.Add(new MissionStep
            {
                text = "Neutralize os homens de Lyle Dawes",
                progress = () => "(restantes: " + Alive("m1_yard", "m1_garage") + ")",
                marker = () => NearestInGroup("m1_garage", "m1_yard"),
                done = () => GameEvents.Has("garage_open") && Alive("m1_yard", "m1_garage") == 0,
            });
            m1.steps.Add(new MissionStep
            {
                text = "Liberte o ajudante Reyes na oficina",
                marker = () => Above(reyesNpc, 1.4f),
                enter = () => UIManager.I?.Thought("Silêncio... e alguém gemendo atrás do elevador de carros. É o Reyes — vivo!", 4f),
                done = () => GameEvents.Has("reyes_freed"),
            });
            m1.steps.Add(new MissionStep
            {
                text = "Volte à delegacia e fale com a xerife",
                marker = () => SheriffMarker,
                checkpoint = WorldMap.Ground(WorldMap.GasStation + new Vector2(-24f, -20f)), checkpointYaw = -90f,
                enter = () => R.sheriff.SetLines(StoryContent.SheriffAfterM1, () =>
                {
                    if (GameEvents.Has("m1_report")) return;
                    GameEvents.SetFlag("m1_report");
                    Cases.Solve("reyes", "Tom Reyes foi sequestrado pela quadrilha de Lyle Dawes, que usa o Petro 9 para desmanchar caminhões roubados. Foi resgatado com vida.");
                    Cases.Note("quadrilha", "Alguém da cidade passou a escala de ronda do Reyes para a quadrilha.");
                    Cases.Open("quadrilha");
                }),
                done = () => GameEvents.Has("m1_report"),
            });
            missions.Add(m1);

            // ---------------- mission 2: the empty chapel (murder investigation + an arrest)
            var mc = new Mission
            {
                id = "m_moore", title = "A Capela Vazia",
                summary = "O Padre Moore sumiu em 9/10, depois de escrever que alguém mexia no porão da capela. A cidade culpa o velho Crane. A xerife quer provas.",
                rewardText = "+12 munições — e o informante da quadrilha atrás das grades",
                reward = () => Give(12, 0),
            };
            mc.steps.Add(new MissionStep
            {
                text = "Investigue a capela e o cemitério",
                progress = () => "(" + ((Cases.Has("basement") ? 1 : 0) + (Cases.Has("glasses") ? 1 : 0) + (Cases.Has("grave") ? 1 : 0)) + "/3 evidências)",
                marker = () =>
                {
                    foreach (var sp in CaseContent.MooreSpots) if (sp != null && sp.CanInteract) return sp.transform.position + Vector3.up * 0.6f;
                    return church + Vector3.up * 3f;
                },
                checkpoint = StationDoor, checkpointYaw = 180f,
                enter = () =>
                {
                    GameEvents.SetFlag("moore_started");
                    Cases.Open("moore");
                    R.sheriff.SetLines(StoryContent.SheriffWaitingMoore);
                    UIManager.I?.Thought("Nada de tiros desta vez. Olhos abertos, caderno na mão.");
                },
                done = () => Cases.Has("basement") && Cases.Has("glasses") && Cases.Has("grave"),
            });
            mc.steps.Add(new MissionStep
            {
                text = "Interrogue Eli Marsh, o coveiro",
                marker = () => Above(CaseContent.EliNpc),
                done = () => GameEvents.Has("met_eli"),
            });
            mc.steps.Add(new MissionStep
            {
                text = "Confira a versão do Eli: galpão do coveiro, Mercearia Hollis e o caderno de fiado do bar",
                progress = () => "(" + ((Cases.Has("boots") ? 1 : 0) + (GameEvents.Has("talked_dorothy") ? 1 : 0) + (Cases.Has("ledger") ? 1 : 0)) + "/3)",
                marker = () =>
                {
                    if (!Cases.Has("boots") && CaseContent.ShedSpot != null) return CaseContent.ShedSpot.transform.position + Vector3.up * 0.8f;
                    if (!GameEvents.Has("talked_dorothy") && CaseContent.DorothyNpc != null) return CaseContent.DorothyNpc.transform.position + Vector3.up * 2.1f;
                    if (!Cases.Has("ledger") && R.bar != null) return R.bar.TransformPoint(new Vector3(-1f, 1.4f, 3f));
                    return null;
                },
                enter = () => UIManager.I?.Thought("Ele disse que estava dormindo... e que viu o Walter na capela. Uma das duas é mentira."),
                done = () => Cases.Has("boots") && GameEvents.Has("talked_dorothy") && Cases.Has("ledger"),
            });
            mc.steps.Add(new MissionStep
            {
                text = "Confronte Eli Marsh com as contradições",
                progress = () => "(" + ((Cases.Contradicted("eli_dig") ? 1 : 0) + (Cases.Contradicted("eli_walter") ? 1 : 0) + (Cases.Contradicted("eli_coin") ? 1 : 0)) + "/3 mentiras expostas)",
                marker = () => Above(CaseContent.EliNpc),
                enter = () => UIManager.I?.Thought("Hora de comparar o que o Eli disse com o que eu encontrei. Pergunte, depois apresente a evidência certa."),
                done = () => GameEvents.Has("eli_confessed") && !UIManager.I.InquiryOpen,
            });
            mc.steps.Add(new MissionStep
            {
                text = "Apresente sua conclusão à xerife",
                marker = () => SheriffMarker,
                enter = () => R.sheriff.SetLines(StoryContent.SheriffMooreReady, () =>
                {
                    if (GameEvents.Has("moore_solved")) return;
                    UIManager.I?.ShowDeduction(CaseContent.MooreDeduction(), () =>
                    {
                        GameEvents.SetFlag("moore_solved");
                        Cases.Solve("moore", "Ray Tolliver matou o Padre Moore no porão da capela, onde a quadrilha escondia carga roubada. Eli Marsh ocultou o corpo em troca de moedas antigas.");
                        Cases.Note("quadrilha", "Ray Tolliver é o informante: cuidava das viaturas e conhecia a ronda do Reyes.");
                        Cases.Note("crane", "Nenhuma prova liga Silas Crane à morte do padre. A acusação era fofoca.");
                        UIManager.I?.ShowDialogue(StoryContent.SheriffMooreSolved(), () => GameEvents.SetFlag("moore_closed"));
                    });
                }),
                done = () => GameEvents.Has("moore_closed"),
            });
            mc.steps.Add(new MissionStep
            {
                text = "Prenda Ray Tolliver, o mecânico (perto da delegacia)",
                marker = () => Above(rayNpc),
                enter = () =>
                {
                    rayNpc = TownLife.I != null ? TownLife.I.Claim("Ray") : null;
                    if (rayNpc == null) { GameEvents.SetFlag("ray_caught"); return; }
                    rayNpc.SetLines(StoryContent.RayFlees);
                    StartCoroutine(RayChase());
                },
                done = () => GameEvents.Has("ray_caught"),
            });
            missions.Add(mc);

            // ---------------- mission 3: the Hale farm (the gang got there first)
            var m2 = new Mission
            {
                id = "m2", title = "A Fazenda",
                summary = "Ray Tolliver confessou: a quadrilha de Lyle Dawes foi atrás dos Hale ontem à noite. Vá até a fazenda a sudoeste antes que seja tarde.",
                rewardText = "+16 munições, +1 kit médico",
                reward = () => Give(16, 1),
            };
            m2.steps.Add(new MissionStep
            {
                text = "Vá até a Fazenda Hale (estrada de terra, sudoeste)",
                marker = () => farm + Vector3.up * 3f,
                checkpoint = StationDoor, checkpointYaw = 180f,
                enter = () => R.sheriff.SetLines(StoryContent.SheriffWaitingM2),
                done = () => Near(farm, 75f),
            });
            m2.steps.Add(new MissionStep
            {
                text = "Procure pistas da família na casa da fazenda",
                marker = () => WorldMap.Ground(WorldMap.Farmhouse + new Vector2(0, -5f), 2.5f),
                checkpoint = WorldMap.Ground(new Vector2(-200f, -150f)), checkpointYaw = 200f,
                enter = () =>
                {
                    UIManager.I?.Thought("Picapes no quintal e homens armados revirando a fazenda. São os homens do Lyle — procurando o Walter.");
                    Spawn(EnemyType.Thug, WorldMap.Farm + new Vector2(10f, 10f), "m2_yard", 14f);
                    Spawn(EnemyType.Gunman, WorldMap.Farm + new Vector2(-14f, 8f), "m2_yard", 12f);
                    Spawn(EnemyType.Gunman, WorldMap.Farm + new Vector2(-4f, -18f), "m2_yard", 10f);
                },
                done = () => GameEvents.Has("doc_diary_martha"),
            });
            m2.steps.Add(new MissionStep
            {
                text = "Encontre a chave do celeiro (lata de biscoitos na cozinha)",
                marker = () => GameEvents.Has("got_barn_key") ? (Vector3?)null : WorldMap.Ground(WorldMap.Farmhouse + new Vector2(0, -5f), 1.6f),
                done = () => P.Inv.HasKey("barn_key"),
            });
            m2.steps.Add(new MissionStep
            {
                text = "Detenha os reforços da quadrilha",
                progress = () => "(restantes: " + Alive("m2_yard", "m2_ambush") + ")",
                marker = () => NearestInGroup("m2_yard", "m2_ambush"),
                enter = () =>
                {
                    AudioManager.I?.Sting(SoundBank.I.StingAction, 0.7f);
                    UIManager.I?.Thought("Faróis na estrada! Chegaram reforços pelo milharal!");
                    Spawn(EnemyType.Gunman, new Vector2(-180f, -232f), "m2_ambush", 6f, true);
                    Spawn(EnemyType.Thug, new Vector2(-172f, -240f), "m2_ambush", 6f, true);
                    Spawn(EnemyType.Gunman, new Vector2(-190f, -250f), "m2_ambush", 6f, true);
                    foreach (var e in EnemyBase.All) if (e != null && e.group == "m2_yard" && e.IsAlive) e.ForceAlert();
                },
                done = () => Alive("m2_yard", "m2_ambush") == 0,
            });
            m2.steps.Add(new MissionStep
            {
                text = "Abra o celeiro",
                marker = () => R.barnDoor != null ? R.barnDoor.transform.position + Vector3.up * 1.2f : (Vector3?)null,
                checkpoint = WorldMap.Ground(WorldMap.Farm + new Vector2(8f, 4f)), checkpointYaw = 250f,
                done = () => GameEvents.Has("unlocked_barn_key"),
            });
            m2.steps.Add(new MissionStep
            {
                text = "Examine o que está guardado no celeiro",
                marker = () => R.barnRitual != null ? R.barnRitual.position + Vector3.up * 1.2f : (Vector3?)null,
                enter = () => UIManager.I?.Thought("Caixas e galões empilhados no meio do celeiro. Isso não é colheita."),
                done = () => Cases.Has("barn_cargo"),
            });
            m2.steps.Add(new MissionStep
            {
                text = "Encontre quem está escondido no celeiro",
                marker = () => R.caleb.transform.position + Vector3.up * 1.6f,
                enter = () => UIManager.I?.Thought("Alguém está chorando baixinho atrás do feno."),
                done = () => GameEvents.Has("caleb_rescued"),
            });
            // rescue completes when the dialogue ends
            R.caleb.talk.onFinished = () =>
            {
                if (GameEvents.Has("caleb_rescued")) return;
                GameEvents.SetFlag("caleb_rescued");
                Cases.Hear("caleb", "hale", StoryContent.Caleb, "Os homens do Lyle chegaram de noite. A mãe me trancou no celeiro e fugiu pelo milharal até a cabana do Sr. Crane, onde o pai está escondido.");
                R.caleb.SetCrouched(false);
                Vector3 outside = R.barnInside + (R.barnDoor != null ? (R.barnDoor.transform.position - R.barnInside).Flat().normalized * 8f : Vector3.right * 8f);
                R.caleb.WalkTo(outside, () => R.caleb.Teleport(R.calebSafeSpot, R.calebSafeYaw));
            };
            m2.steps.Add(new MissionStep
            {
                text = "Volte à delegacia e conte tudo à xerife",
                marker = () => SheriffMarker,
                checkpoint = WorldMap.Ground(WorldMap.Farm + new Vector2(8f, 4f)), checkpointYaw = 30f,
                enter = () => R.sheriff.SetLines(StoryContent.SheriffAfterM2, () =>
                {
                    if (GameEvents.Has("m2_report")) return;
                    GameEvents.SetFlag("m2_report");
                    Cases.Note("hale", "Caleb foi resgatado. Walter e Martha estão escondidos na cabana de Silas Crane com o caderno de Lyle Dawes.");
                }),
                done = () => GameEvents.Has("m2_report"),
            });
            missions.Add(m2);

            // ---------------- mission 4: the woods, the cabin and Lyle Dawes' camp
            var m3 = new Mission
            {
                id = "m3", title = "O Bosque dos Corvos",
                summary = "Os Hale estão escondidos na cabana de Silas Crane com o caderno de Lyle Dawes — e a quadrilha já está no bosque. Chegue lá primeiro.",
                rewardText = "Blackwood em paz",
            };
            m3.steps.Add(new MissionStep
            {
                text = "Siga a trilha atrás da capela até a cabana de Silas Crane",
                marker = () => R.cabinPos + Vector3.up * 3f,
                checkpoint = church, checkpointYaw = 0f,
                enter = () =>
                {
                    R.sheriff.SetLines(StoryContent.SheriffWaitingM3);
                    foreach (var n in new[] { craneNpc, walterNpc, marthaNpc, pruittNpc }) if (n != null) n.gameObject.SetActive(true);
                    UIManager.I?.Thought("Lanternas entre as árvores. Os homens do Lyle já estão no bosque.");
                    Spawn(EnemyType.Gunman, new Vector2(-40f, 182f), "m3_trail", 14f);
                    Spawn(EnemyType.Thug, new Vector2(-70f, 236f), "m3_trail", 10f);
                    Spawn(EnemyType.Gunman, new Vector2(-96f, 278f), "m3_trail", 14f);
                },
                done = () => Near(R.cabinPos, 22f),
            });
            m3.steps.Add(new MissionStep
            {
                text = "Fale com Silas Crane na cabana",
                marker = () => Above(craneNpc),
                checkpoint = WorldMap.Ground(WorldMap.Cabin + new Vector2(4f, -12f)), checkpointYaw = 0f,
                done = () => GameEvents.Has("cabin_talk") || craneNpc == null,
            });
            m3.steps.Add(new MissionStep
            {
                text = "Defenda a cabana dos homens de Lyle",
                progress = () => "(restantes: " + Alive("m3_cabin") + ")",
                marker = () => NearestInGroup("m3_cabin"),
                enter = () =>
                {
                    AudioManager.I?.Sting(SoundBank.I.StingAction, 0.7f);
                    UIManager.I?.Thought("Me seguiram até aqui! Ninguém entra nesta cabana.");
                    Spawn(EnemyType.Gunman, WorldMap.Cabin + new Vector2(28f, 10f), "m3_cabin", 6f, true);
                    Spawn(EnemyType.Thug, WorldMap.Cabin + new Vector2(-24f, 18f), "m3_cabin", 6f, true);
                    Spawn(EnemyType.Gunman, WorldMap.Cabin + new Vector2(10f, -32f), "m3_cabin", 6f, true);
                    Spawn(EnemyType.Thug, WorldMap.Cabin + new Vector2(-6f, -30f), "m3_cabin", 6f, true);
                },
                done = () => Alive("m3_cabin") == 0,
            });
            m3.steps.Add(new MissionStep
            {
                text = "Vá ao acampamento de Lyle Dawes (caminhão vermelho, mata a oeste da Rota 9)",
                marker = () => camp + Vector3.up * 3f,
                checkpoint = WorldMap.Ground(WorldMap.Cabin + new Vector2(4f, -12f)), checkpointYaw = 200f,
                enter = () =>
                {
                    if (craneNpc != null) craneNpc.SetLines(StoryContent.CraneAfter);
                    UIManager.I?.Thought("O caderno do Lyle marca o acampamento junto ao caminhão do Pruitt. Hora de acabar com isso.");
                },
                done = () => Near(camp, 45f),
            });
            m3.steps.Add(new MissionStep
            {
                text = "Neutralize Lyle Dawes e seus homens",
                progress = () => "(restantes: " + Alive("m3_camp", "lyle") + ")",
                marker = () => NearestInGroup("lyle", "m3_camp"),
                checkpoint = WorldMap.Ground(new Vector2(camp.x + 45f, 0f)), checkpointYaw = -90f,
                enter = () =>
                {
                    AudioManager.I?.Sting(SoundBank.I.StingAction, 0.6f);
                    Vector2 c2 = new Vector2(camp.x, camp.z);
                    Spawn(EnemyType.Gunman, c2 + new Vector2(8f, 6f), "m3_camp", 8f);
                    Spawn(EnemyType.Thug, c2 + new Vector2(-6f, 8f), "m3_camp", 8f);
                    Spawn(EnemyType.Gunman, c2 + new Vector2(-10f, -4f), "m3_camp", 8f);
                    Spawn(EnemyType.Thug, c2 + new Vector2(4f, -8f), "m3_camp", 8f);
                    var lyle = Spawn(EnemyType.GangBoss, c2 + new Vector2(0f, 6f), "lyle", 6f);
                    lyle.name = "Lyle Dawes";
                    lyle.onDeath = _ =>
                    {
                        GameEvents.SetFlag("lyle_down");
                        AudioManager.I?.Sting(SoundBank.I.StingComplete, 0.8f);
                        UIManager.I?.Thought("Lyle Dawes caiu. Acabou a quadrilha da Rota 9.", 4f);
                    };
                    boss = lyle;
                    UIManager.I?.ShowBoss(lyle, "LYLE DAWES");
                    UIManager.I?.Thought("O acampamento. Fogueira acesa, caixas do caminhão do Pruitt... e o próprio Lyle, de rifle na mão.");
                },
                done = () => Alive("m3_camp", "lyle") == 0,
            });
            m3.steps.Add(new MissionStep
            {
                text = "Recolha as provas no acampamento",
                progress = () => "(" + ((Cases.Has("manifest") ? 1 : 0) + (Cases.Has("schedule") ? 1 : 0) + (Cases.Has("coin_box") ? 1 : 0)) + "/3)",
                marker = () =>
                {
                    foreach (var sp in campSpots) if (sp != null && sp.CanInteract) return sp.transform.position + Vector3.up * 0.6f;
                    return null;
                },
                enter = () => GameEvents.SetFlag("camp_cleared"),
                done = () => Cases.Has("manifest") && Cases.Has("schedule") && Cases.Has("coin_box"),
            });
            m3.steps.Add(new MissionStep
            {
                text = "Volte a Blackwood e fale com a xerife",
                marker = () => SheriffMarker,
                checkpoint = WorldMap.Ground(new Vector2(camp.x + 45f, 0f)), checkpointYaw = 90f,
                enter = () => R.sheriff.SetLines(StoryContent.SheriffEnding, () =>
                {
                    if (GameEvents.Has("ending_talk")) return;
                    GameEvents.SetFlag("ending_talk");
                    Cases.Solve("quadrilha", "Lyle Dawes foi neutralizado e a quadrilha da Rota 9 desmontada. Ray Tolliver, o informante, está preso.");
                    Cases.Solve("hale", "Walter e Martha Hale sobreviveram escondidos na cabana de Silas Crane. Caleb está com os pais.");
                    Cases.Solve("pruitt", "Daniel Pruitt foi assaltado na Rota 9 e escapou ferido pela mata. Silas Crane o abrigou. Está vivo.");
                    Cases.Solve("crane", "Silas Crane era inocente: abrigou as vítimas da quadrilha enquanto a cidade o chamava de bruxo.");
                    MoveCastForEpilogue();
                    GameManager.I?.ShowEnding();
                }),
                done = () => GameEvents.Has("ending_talk"),
            });
            missions.Add(m3);
            BuildChapter2Missions();
            try { BuildChapter3Missions(); } catch (Exception e) { Debug.LogError("[Capítulo 3] falha ao montar as missões: " + e); }
        }

        // ------------------------------------------------------------------ story cast and examine spots

        /// <summary>Deputy Reyes (tied up in the garage) and the people hiding at Crane's cabin.</summary>
        void SetupStoryCast()
        {
            reyesNpc = StoryNpc(R.garageInside + new Vector3(1.8f, -0.1f, 0.6f), 200f, StoryContent.Reyes);
            reyesNpc.SetCrouched(true);
            reyesNpc.SetLines(() => GameEvents.Has("reyes_freed")
                ? new[] { new DialogueLine(StoryContent.Reyes, GameEvents.Has("ending_talk") ? "Café do Hank e a minha cadeira na delegacia. Melhor lugar do mundo, Harper."
                    : GameEvents.Has("ray_caught") ? "O Ray... a gente almoçava junto toda quarta. Pegue o Lyle, Harper. Por mim."
                    : "O médico mandou eu ficar sentado. Mas se precisar de mim, é só chamar.") }
                : StoryContent.ReyesRescue(), () =>
            {
                if (GameEvents.Has("reyes_freed")) return;
                GameEvents.SetFlag("reyes_freed");
                Cases.Collect("reyes_alive");
                Cases.Hear("reyes_lyle", "reyes", StoryContent.Reyes, "Lyle Dawes e uns cinco homens usam a oficina para desmanchar caminhões roubados. \"Nosso amigo da cidade avisou que você vinha.\"");
                reyesNpc.SetCrouched(false);
                Vector3 outside = R.garageDoor.position + (R.garageDoor.position - R.garageInside).Flat().normalized * 5f;
                reyesNpc.WalkTo(Floor(outside), () => reyesNpc.Teleport(Floor(Station(3.5f, -0.6f)), StationYaw + 180f));
            });
            reyesNpc.gameObject.SetActive(false);

            if (R.cabin == null) return;
            Vector3 C(float x, float z) => R.cabin.TransformPoint(new Vector3(x, 0.3f, z));
            float cy = R.cabin.eulerAngles.y;
            craneNpc = StoryNpc(C(-1.2f, 0.4f), cy + 180f, StoryContent.Crane);
            walterNpc = StoryNpc(C(2.3f, 0.2f), cy + 210f, StoryContent.Walter);
            marthaNpc = StoryNpc(C(0.9f, 2.0f), cy + 190f, StoryContent.Martha, true);
            pruittNpc = StoryNpc(C(-3.3f, 1.5f), cy + 150f, StoryContent.Pruitt);
            pruittNpc.SetCrouched(true);
            craneNpc.SetLines(() => GameEvents.Has("ending_talk")
                ? new[] { new DialogueLine(StoryContent.Crane, "Sexta-feira eu vou ao bar do Hank. A Ada ia gostar disso.") }
                : GameEvents.Has("cabin_talk") ? StoryContent.CraneAfter() : StoryContent.CabinTalk(), () =>
            {
                if (GameEvents.Has("cabin_talk")) return;
                GameEvents.SetFlag("cabin_talk");
                Cases.Collect("ledger_lyle");
                Cases.Hear("crane_shelter", "crane", StoryContent.Crane, "Abrigou Daniel Pruitt, ferido, há duas semanas, e depois Walter e Martha Hale. Não procurou a polícia porque a quadrilha tinha um informante na cidade.");
                Cases.Hear("walter_ledger", "hale", StoryContent.Walter, "Entregou o caderno de entregas de Lyle Dawes. O acampamento fica junto ao caminhão do Pruitt, na mata a oeste da Rota 9.");
                Cases.Note("pruitt", "Daniel Pruitt está vivo, com a perna quebrada, na cabana de Silas Crane.");
            });
            walterNpc.SetLines(() => new[] { new DialogueLine(StoryContent.Walter, GameEvents.Has("ending_talk")
                ? "Vou vender o que sobrar do gado e pagar o banco do jeito certo. E vou depor contra o Lyle, tudo que eu sei."
                : "Eu sei o que fiz, investigador. Guardei carga roubada pra salvar a fazenda. Vou responder por isso. Mas tire o Lyle das ruas primeiro.") });
            marthaNpc.SetLines(() => new[] { new DialogueLine(StoryContent.Martha, GameEvents.Has("ending_talk")
                ? "Obrigada por trazer o meu menino de volta. Biscoitos lá em casa, quando quiser — a lata agora fica destrancada."
                : "O Caleb está mesmo bem? ... Deus te pague, investigador. O Silas cuidou de nós como se fôssemos filhos dele.") });
            pruittNpc.SetLines(() => new[] { new DialogueLine(StoryContent.Pruitt, GameEvents.Has("ending_talk")
                ? "Diga à Lucy que eu volto pra casa de muletas, mas volto. E que a minha filha ganha um caminhão novo de brinquedo."
                : "Perna quebrada em dois lugares. O velho Silas encanou com tala de lenha... Se não fosse ele, eu tinha morrido naquela mata.") });
            foreach (var n in new[] { craneNpc, walterNpc, marthaNpc, pruittNpc }) n.gameObject.SetActive(false);
        }

        /// <summary>After the ending talk: the Hales and Pruitt wait at the station, Silas Crane goes back to Hank's bar.</summary>
        void MoveCastForEpilogue()
        {
            if (craneNpc != null)
            {
                craneNpc.gameObject.SetActive(true);
                var bt = R.bartender.transform;
                Vector3 p = bt.position + bt.forward * 1.8f;
                craneNpc.Teleport(Floor(p), bt.eulerAngles.y + 180f);
            }
            if (walterNpc != null) { walterNpc.gameObject.SetActive(true); walterNpc.Teleport(Floor(Station(-3.2f, -4.4f)), StationYaw + 180f); }
            if (marthaNpc != null) { marthaNpc.gameObject.SetActive(true); marthaNpc.Teleport(Floor(Station(-5.8f, -4.4f)), StationYaw + 180f); }
            if (pruittNpc != null) { pruittNpc.gameObject.SetActive(true); pruittNpc.SetCrouched(false); pruittNpc.Teleport(Floor(Station(5.6f, -4.2f)), StationYaw + 200f); }
        }

        System.Collections.IEnumerator RayChase()
        {
            var ray = rayNpc;
            bool Active() => ray != null && !GameEvents.Has("ray_caught") && Current != null && Current.id == "m_moore";
            while (Active() && !Near(ray.transform.position, 10f)) yield return null;
            if (!Active()) yield break;
            AudioManager.I?.Sting(SoundBank.I.StingAction, 0.5f);
            UIManager.I?.Thought("Ray: \"Eu não vou pra cadeia por causa do Lyle!\" — Ele está fugindo pela rua principal! Corra (Shift) e alcance ele!", 5f);
            ray.human?.SetClips("idle", "walk", "run");
            ray.moveSpeed = 5.2f;
            Vector2[] route = { new Vector2(-30f, 1.5f), new Vector2(0f, 1.5f), new Vector2(35f, 1.5f), new Vector2(70f, 1f), new Vector2(105f, 0f), new Vector2(140f, 0f) };
            foreach (var wp in route)
            {
                ray.WalkTo(WorldMap.Ground(wp));
                while (Active() && ray.IsMoving && !Near(ray.transform.position, 2.6f)) yield return null;
                if (!Active() || Near(ray.transform.position, 2.6f)) break;
            }
            if (Active() && !Near(ray.transform.position, 2.6f)) UIManager.I?.Thought("Parou, sem fôlego. Agora ele não tem pra onde correr.", 3f);
            while (Active() && !Near(ray.transform.position, 2.6f)) yield return null;
            if (!Active()) yield break;
            ray.Teleport(ray.transform.position, ray.transform.eulerAngles.y);
            ray.moveSpeed = 2.6f;
            ray.human?.SetClips("idle", "walkslow", "walk");
            UIManager.I?.ShowDialogue(StoryContent.RayCaught(), () =>
            {
                GameEvents.SetFlag("ray_caught");
                Cases.Hear("ray_confession", "moore", StoryContent.Ray, "Matou o Padre Moore numa briga no porão da capela. Passava a ronda do Reyes ao Lyle. A quadrilha foi atrás dos Hale ontem à noite.");
                Cases.Note("hale", "Segundo Ray, Walter Hale guardava carga da quadrilha e fugiu com o caderno de entregas de Lyle Dawes.");
                ray.Teleport(Floor(Station(-3.6f, 4.6f)), StationYaw);
                ray.SetLines(() => new[] { new DialogueLine(StoryContent.Ray, "Eu já falei tudo, investigador. Só... não deixa o Lyle saber que fui eu que abri a boca.") });
            });
        }

        readonly List<ExamineSpot> campSpots = new List<ExamineSpot>();

        /// <summary>Non-combat evidence: the stolen cargo in the barn and the gang's papers at Lyle's camp.</summary>
        void SetupStorySpots()
        {
            if (R.barnRitual != null)
                ExamineSpot.Create(null, R.barnRitual.position + Vector3.up * 0.8f, "Examinar as caixas e os galões", "barn_cargo",
                    "Etiquetas da transportadora do Pruitt — placa BWC-4471 na lista de carga — e galões de diesel do Petro 9. O celeiro dos Hale era depósito da quadrilha.", 2.4f,
                    () => GameEvents.Has("unlocked_barn_key"));
            if (R.gangCamp == Vector3.zero) return;
            Func<bool> cleared = () => GameEvents.Has("camp_cleared");
            Vector3 K(float x, float y, float z) => R.gangCamp + Quaternion.Euler(0f, 35f, 0f) * new Vector3(x, y, z);
            campSpots.Add(ExamineSpot.Create(null, K(-0.5f, 0.95f, 1.3f), "Examinar os papéis na mesa", "manifest",
                "O manifesto de carga do caminhão do Pruitt, com preços anotados ao lado de cada caixa. Já tinham comprador para tudo.", 1.2f, cleared));
            campSpots.Add(ExamineSpot.Create(null, K(0.5f, 0.95f, 1.3f), "Examinar o caderno de horários", "schedule",
                "A escala de ronda da viatura do Reyes, copiada à mão. Conheço essa letra: é a mesma das notas de serviço do Ray Tolliver.", 1.2f, cleared));
            campSpots.Add(ExamineSpot.Create(null, K(3.3f, 1.0f, 1.2f), "Examinar a caixa de metal", "coin_box",
                "Uma caixa de ferro cheia de moedas de 1821. Tirada do porão da capela — as mesmas moedas que pagaram o silêncio do Eli.", 1.2f, cleared));
        }

        void OnGarageOpened()
        {
            GameEvents.SetFlag("garage_open");
            AudioManager.I?.Sting(SoundBank.I.StingAction, 0.8f);
            P.Shake(0.3f);
            SpawnGarageAmbush();
            if (reyesNpc != null) reyesNpc.gameObject.SetActive(true);
            UIManager.I?.Thought("Emboscada! Eles estavam esperando do lado de dentro!", 2.5f);
        }

        // ------------------------------------------------------------------ optional case: the legend of the Oco

        void BurnAltar()
        {
            GameEvents.SetFlag("altar_burned");
            P.Inv.RemoveItem("lamp_oil");
            AudioManager.At(SoundBank.I.Burn, R.altarPos, 1f, 0.05f, 5f, 80f);
            FX.Fire(R.altarRoot, R.altarPos + Vector3.up * 1.1f, 1.6f, true);
            FX.Burst(R.altarPos + Vector3.up * 1.5f, new Color(1f, 0.4f, 0.1f), 40, 5f, false);
            P.Shake(0.6f);
            UIManager.I?.Thought("O fogo pegou! O chão está tremendo... A Ada tinha razão.", 3f);
            StartCoroutine(BossArrives());
        }

        System.Collections.IEnumerator BossArrives()
        {
            yield return new WaitForSeconds(3f);
            AudioManager.I?.Sting(SoundBank.I.StingScare, 1f);
            Vector3 dir = (R.altarPos - P.transform.position).Flat().normalized;
            if (dir == Vector3.zero) dir = Vector3.forward;
            Vector3 sp = R.altarPos + dir * 14f;
            sp = WorldMap.Ground(new Vector2(sp.x, sp.z), 0.2f);
            boss = EnemyBase.Spawn(EnemyType.Boss, sp, "boss", null, true);
            boss.name = "O Oco";
            boss.onDeath = _ =>
            {
                GameEvents.SetFlag("boss_dead");
                AudioManager.I?.Sting(SoundBank.I.StingComplete, 1f);
                UIManager.I?.Thought("Acabou. O bosque ficou em silêncio pela primeira vez. Ninguém na cidade vai acreditar nisso.", 5f);
                Cases.Solve("oco", "O altar dos fundadores queimou e O Oco, seja lá o que fosse, não se levantou mais. As noites do Bosque dos Corvos voltaram a ser só noites.");
                UIManager.I?.Banner("CASO EXTRA ENCERRADO", "A Lenda do Oco", "Recompensa: +20 munições, +2 kits médicos");
                Give(20, 2);
                foreach (var e in EnemyBase.All.ToArray()) if (e != null && e.IsAlive && e.group.StartsWith("night")) Destroy(e.gameObject);
                NightSpawner.I?.Disable();
            };
            UIManager.I?.ShowBoss(boss, "O OCO");
            P.Shake(1f);
        }
    }

    /// <summary>Optional supernatural side case: once the Oco's altar has been found (and until it burns), creatures roam the deep woods at night.</summary>
    public class NightSpawner : MonoBehaviour
    {
        public static NightSpawner I;
        float t = 20f;
        bool disabled;
        int counter;

        void Awake() { I = this; }
        public void Disable() { disabled = true; }

        void Update()
        {
            if (disabled || GameManager.I == null || GameManager.I.State != GameState.Playing || !EnemyBase.NavReady) return;
            var p = PlayerController.I; if (p == null) return;
            t -= Time.deltaTime;
            if (t > 0f) return;
            t = 12f;
            bool night = DayNight.I != null && DayNight.I.IsNight;
            int alive = 0;
            foreach (var e in EnemyBase.All)
            {
                if (e == null || !e.IsAlive || !e.group.StartsWith("night")) continue;
                alive++;
                // despawn at day when far away
                if (!night && Ext.FlatDistance(e.transform.position, p.transform.position) > 90f) Destroy(e.gameObject);
            }
            if (!night || alive >= 2 || !GameEvents.Has("oco_started") || GameEvents.Has("boss_dead")) return;   // only the optional Oco case brings things out at night
            Vector3 pp = p.transform.position;
            if (Ext.FlatDistance(pp, Vector3.zero) < 110f) return; // the town is a safe-ish zone
            if (WorldMap.ForestDensity(pp.x, pp.z) < 0.3f && Ext.FlatDistance(pp, new Vector3(WorldMap.Cabin.x, 0, WorldMap.Cabin.y)) > 120f) return; // only the deep woods are dangerous at night
            for (int tries = 0; tries < 6; tries++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized;
                Vector2 pos = new Vector2(pp.x, pp.z) + dir * Random.Range(60f, 100f);
                if (!WorldMap.InsideBounds(new Vector3(pos.x, 0f, pos.y)) || pos.magnitude < 120f) continue;
                if (pos.y < WorldMap.CoreMinZ + 15f) continue;   // the navmesh (and the Oco's woods) end at the old county's south wall
                Vector3 w = WorldMap.Ground(pos, 0.1f);
                if (!Physics.Linecast(w + Vector3.up * 1.7f, pp + Vector3.up * 1.6f, Layers.ShootMask & ~(1 << EnemyBase.EnemyLayer), QueryTriggerInteraction.Ignore))
                    continue; // clear line of sight: don't spawn in plain view
                var type = EnemyType.Creature;
                var pts = new Vector3[4];
                for (int i = 0; i < 4; i++) pts[i] = WorldMap.Ground(pos + Random.insideUnitCircle * 25f);
                EnemyBase.Spawn(type, w, "night" + (counter++), pts, false);
                break;
            }
        }
    }
}
