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
    /// Story progression: an intro and three missions, each made of steps with an objective
    /// text, a HUD marker, a completion condition, checkpoints, combat encounters and rewards.
    /// </summary>
    static class MissionExt
    {
        public static T Also<T>(this T t, Action<T> a) { a(t); return t; }
    }

    public class MissionManager : MonoBehaviour
    {
        public static MissionManager I;
        public readonly List<Mission> missions = new List<Mission>();
        public int missionIndex = -1, stepIndex;
        public bool Started;
        WorldRefs R;
        PlayerController P => PlayerController.I;
        bool bartenderFirst = true;
        EnemyBase boss;
        PickupItem badge;

        public Mission Current => missionIndex >= 0 && missionIndex < missions.Count ? missions[missionIndex] : null;
        public MissionStep CurrentStep => Current != null && stepIndex < Current.steps.Count ? Current.steps[stepIndex] : null;
        public int CompletedMissions { get; private set; }

        void Awake() { I = this; }

        public void Init(WorldRefs refs)
        {
            R = refs;
            Cases.Init();
            try { CaseContent.SetupWorld(R); } catch (Exception e) { Debug.LogError("[Casos] falha ao montar a capela: " + e); }
            SetupClosureSpots();
            BuildMissions();

            // bartender is always available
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
            });
            R.caleb.talk.lines = () => (GameEvents.Has("caleb_rescued")
                ? new[] { new DialogueLine(StoryContent.Caleb, "A xerife disse que vou ficar aqui até tudo acabar. Por favor... acabe com aquilo.") }
                : StoryContent.CalebRescue());

            // garage roll-up door
            var roll = R.garageDoor.GetComponent<RollUpDoor>();
            roll.condition = () => GameEvents.Count("gas_clues") >= 3 && GameEvents.Has("doc_notebook_reyes");
            roll.failMessage = "Está emperrada... e tem algo respirando lá dentro. Melhor investigar o posto inteiro antes de abrir.";
            roll.onOpened = OnGarageOpened;

            // altar
            R.altar.condition = () => P.Inv.HasItem("lamp_oil") && GameEvents.Has("doc_ritual_pages");
            R.altar.promptFunc = () => P.Inv.HasItem("lamp_oil") && GameEvents.Has("doc_ritual_pages") ? "Derramar querosene e queimar o altar" : "Examinar o altar";
            R.altar.failMessage = "Um altar de ossos... Preciso entender como destruir isso. As respostas devem estar na cabana do Crane, e vou precisar de algo inflamável.";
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
        }

        void SetCheckpoint(Vector3 pos, float yaw)
        {
            if (P == null) return;
            P.SpawnPoint = pos + Vector3.up * 0.1f; P.SpawnYaw = yaw;
        }

        void Update()
        {
            if (!Started || GameManager.I == null || GameManager.I.State != GameState.Playing) return;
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
            }
            if (missionIndex + 1 < missions.Count) StartMission(missionIndex + 1);
            else { missionIndex = missions.Count; UIManager.I?.ObjectiveChanged(); }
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
        Vector3 StationDoor => R.sheriffStation.TransformPoint(new Vector3(0, 0, -8.5f));

        // ------------------------------------------------------------------ story

        void BuildMissions()
        {
            Vector3 gas = WorldMap.Ground(WorldMap.GasStation);
            Vector3 farm = R.farmYard;
            Vector3 church = WorldMap.Ground(WorldMap.Church + new Vector2(0, -20f));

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

            // ---------------- mission 1
            var m1 = new Mission
            {
                id = "m1", title = "O Desaparecimento",
                summary = "O ajudante Tom Reyes sumiu no posto Petro 9, a leste pela Rota 9. Descubra o que aconteceu.",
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
                text = "Investigue o posto abandonado",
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
                    UIManager.I?.Thought("Silêncio demais. Viatura de polícia com as luzes ligadas... e ninguém por perto.");
                    Spawn(EnemyType.Possessed, WorldMap.GasStation + new Vector2(-14f, 8f), "m1_yard", 12f);
                    Spawn(EnemyType.Possessed, WorldMap.GasStation + new Vector2(22f, -6f), "m1_yard", 10f);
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
                enter = () => UIManager.I?.Thought("\"Não abra a oficina sozinho\"... Bom, não tenho escolha. Melhor recarregar antes."),
                done = () => GameEvents.Has("garage_open"),
            });
            m1.steps.Add(new MissionStep
            {
                text = "Mate a criatura",
                marker = () => NearestInGroup("m1_creature"),
                done = () => GameEvents.Has("garage_open") && Alive("m1_creature") == 0,
            });
            m1.steps.Add(new MissionStep
            {
                text = "Pegue o distintivo do Reyes na oficina",
                marker = () => badge != null ? badge.transform.position + Vector3.up * 0.4f : (Vector3?)null,
                enter = () =>
                {
                    UIManager.I?.Thought("Acabou. No chão da oficina, um distintivo... e o que sobrou do uniforme do Tom Reyes. Ele não vai voltar pra casa.", 5f);
                    badge = Props.QuestItem(null, R.garageInside + Vector3.up * 0.02f, "badge_reyes", "Distintivo do ajudante Reyes",
                        "Distintivo de latão do Condado de Blackwood, manchado de sangue. Pertencia a Tom Reyes.", "got_badge", WM.Brass, new Vector3(0.14f, 0.02f, 0.1f));
                },
                done = () => P.Inv.HasItem("badge_reyes"),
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
                    P.Inv.RemoveItem("badge_reyes");
                    Cases.Solve("reyes", "Tom Reyes foi morto pela criatura escondida na oficina do Petro 9. O distintivo voltou para a xerife.");
                }),
                done = () => GameEvents.Has("m1_report"),
            });
            missions.Add(m1);

            // ---------------- mission 2
            var m2 = new Mission
            {
                id = "m2", title = "A Fazenda",
                summary = "A família Hale não é vista há uma semana. Investigue a fazenda a sudoeste da cidade.",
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
                    UIManager.I?.Thought("Tem gente andando pelo quintal... e eles não andam como gente.");
                    var walter = Spawn(EnemyType.Possessed, WorldMap.Farm + new Vector2(10f, 10f), "m2_yard", 14f);
                    walter.name = "Walter Hale (possuído)";
                    walter.onDeath = _ =>
                    {
                        UIManager.I?.Thought("Aquele era o Walter Hale... o que restava dele. O Caleb não precisa saber como foi.", 5f);
                        Cases.Note("hale", "Walter Hale estava possuído e morreu no quintal da fazenda.");
                    };
                    Spawn(EnemyType.Possessed, WorldMap.Farm + new Vector2(-14f, 8f), "m2_yard", 12f);
                    Spawn(EnemyType.PossessedGunner, WorldMap.Farm + new Vector2(-4f, -18f), "m2_yard", 10f);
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
                text = "Sobreviva à emboscada",
                progress = () => "(restantes: " + Alive("m2_yard", "m2_ambush") + ")",
                marker = () => NearestInGroup("m2_yard", "m2_ambush"),
                enter = () =>
                {
                    AudioManager.I?.Sting(SoundBank.I.StingScare, 0.9f);
                    UIManager.I?.Thought("Passos lá fora! Vieram do milharal!");
                    Spawn(EnemyType.Possessed, new Vector2(-180f, -232f), "m2_ambush", 6f, true);
                    Spawn(EnemyType.PossessedGunner, new Vector2(-172f, -240f), "m2_ambush", 6f, true);
                    Spawn(EnemyType.Creature, new Vector2(-190f, -250f), "m2_ambush", 6f, true);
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
                text = "Encontre quem está escondido no celeiro",
                marker = () => R.caleb.transform.position + Vector3.up * 1.6f,
                enter = () => UIManager.I?.Thought("Um círculo de sangue no chão... e alguém chorando atrás do feno."),
                done = () => GameEvents.Has("caleb_rescued"),
            });
            // rescue completes when the dialogue ends
            R.caleb.talk.onFinished = () =>
            {
                if (GameEvents.Has("caleb_rescued")) return;
                GameEvents.SetFlag("caleb_rescued");
                Cases.Hear("caleb", "hale", StoryContent.Caleb, "Meu pai foi à cabana do Crane e voltou com os olhos pretos. A mamãe foi atrás dele no bosque e não voltou.");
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
                    Cases.Solve("hale", "Caleb Hale foi resgatado. Walter, possuído, não pôde ser salvo. Martha seguiu o marido até o bosque.");
                }),
                done = () => GameEvents.Has("m2_report"),
            });
            missions.Add(m2);

            // ---------------- case: the empty chapel (investigation only, no combat)
            var mc = new Mission
            {
                id = "m_moore", title = "A Capela Vazia",
                summary = "O Padre Moore sumiu em 9/10, um dia depois de escrever que alguém mexeu no porão da capela. A xerife precisa de provas — não de histórias de fantasma.",
                rewardText = "+12 munições e um mandado contra Silas Crane",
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
                marker = () => CaseContent.EliNpc != null ? CaseContent.EliNpc.transform.position + Vector3.up * 2.1f : (Vector3?)null,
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
                marker = () => CaseContent.EliNpc != null ? CaseContent.EliNpc.transform.position + Vector3.up * 2.1f : (Vector3?)null,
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
                        Cases.Solve("moore", "Silas Crane matou o Padre Moore no porão da capela ao ser flagrado roubando o livro dos fundadores. Eli Marsh ocultou o corpo por dinheiro.");
                        Cases.Note("crane", "Crane é o assassino do Padre Moore. Mandado de prisão assinado pela xerife.");
                        Cases.Open("crane");
                        UIManager.I?.ShowDialogue(StoryContent.SheriffMooreSolved(), () => GameEvents.SetFlag("moore_closed"));
                    });
                }),
                done = () => GameEvents.Has("moore_closed"),
            });
            missions.Add(mc);

            // ---------------- mission 3
            var m3 = new Mission
            {
                id = "m3", title = "A Cabana",
                summary = "Silas Crane invocou algo no Bosque dos Corvos. Encontre a origem do mal e acabe com ela.",
                rewardText = "Blackwood está livre",
            };
            m3.steps.Add(new MissionStep
            {
                text = "Siga a trilha atrás da capela até a cabana de Silas Crane",
                marker = () => R.cabinPos + Vector3.up * 3f,
                checkpoint = church, checkpointYaw = 0f,
                enter = () =>
                {
                    R.sheriff.SetLines(StoryContent.SheriffWaitingM3);
                    Spawn(EnemyType.Creature, new Vector2(-40f, 182f), "m3_trail", 14f);
                    Spawn(EnemyType.Possessed, new Vector2(-70f, 236f), "m3_trail", 10f);
                    Spawn(EnemyType.Creature, new Vector2(-96f, 278f), "m3_trail", 14f);
                },
                done = () => Near(R.cabinPos, 22f),
            });
            m3.steps.Add(new MissionStep
            {
                text = "Investigue a cabana e leia os escritos de Crane",
                progress = () => "(" + ((GameEvents.Has("doc_crane_journal") ? 1 : 0) + (GameEvents.Has("doc_ritual_pages") ? 1 : 0)) + "/2)",
                marker = () => R.cabinPos + Vector3.up * 1.5f,
                checkpoint = WorldMap.Ground(WorldMap.Cabin + new Vector2(4f, -12f)), checkpointYaw = 0f,
                done = () => GameEvents.Has("doc_crane_journal") && GameEvents.Has("doc_ritual_pages"),
            });
            m3.steps.Add(new MissionStep
            {
                text = "Encontre algo inflamável (galpão ao lado da cabana)",
                marker = () => P.Inv.HasItem("lamp_oil") ? (Vector3?)null : WorldMap.Ground(WorldMap.Cabin + new Vector2(-9f, -7f), 1.2f),
                enter = () =>
                {
                    AudioManager.I?.Sting(SoundBank.I.StingScare, 0.8f);
                    UIManager.I?.Thought("Vozes no bosque... estão vindo pra cá. Eles sabem que eu li o livro.");
                    Spawn(EnemyType.PossessedGunner, WorldMap.Cabin + new Vector2(28f, 10f), "m3_cabin", 6f, true);
                    Spawn(EnemyType.Possessed, WorldMap.Cabin + new Vector2(-24f, 18f), "m3_cabin", 6f, true);
                    Spawn(EnemyType.Creature, WorldMap.Cabin + new Vector2(10f, -32f), "m3_cabin", 6f, true);
                },
                done = () => P.Inv.HasItem("lamp_oil"),
            });
            m3.steps.Add(new MissionStep
            {
                text = "Queime o altar na clareira ao norte da cabana",
                marker = () => R.altarPos + Vector3.up * 2f,
                done = () => GameEvents.Has("altar_burned"),
            });
            m3.steps.Add(new MissionStep
            {
                text = "Derrote O Oco",
                marker = () => boss != null && boss.IsAlive ? boss.transform.position + Vector3.up * 4f : (Vector3?)null,
                checkpoint = WorldMap.Ground(WorldMap.Altar + new Vector2(0f, -24f)), checkpointYaw = 0f,
                done = () => GameEvents.Has("boss_dead"),
            });
            m3.steps.Add(new MissionStep
            {
                text = "Examine o que restou junto ao altar",
                progress = () => "(" + ((Cases.Has("wallet") ? 1 : 0) + (Cases.Has("scarf") ? 1 : 0) + (Cases.Has("ring") ? 1 : 0)) + "/3)",
                marker = () =>
                {
                    foreach (var sp in closureSpots) if (sp != null && sp.CanInteract) return sp.transform.position + Vector3.up * 0.6f;
                    return null;
                },
                enter = () => UIManager.I?.Thought("O altar virou cinza. No meio dos ossos há coisas que pertenciam a gente de verdade.", 5f),
                done = () => Cases.Has("wallet") && Cases.Has("scarf") && Cases.Has("ring"),
            });
            m3.steps.Add(new MissionStep
            {
                text = "Volte a Blackwood e fale com a xerife",
                marker = () => SheriffMarker,
                checkpoint = WorldMap.Ground(WorldMap.Altar + new Vector2(0f, -24f)), checkpointYaw = 180f,
                enter = () =>
                {
                    DayNight.I?.SetHour(5.6f);
                    R.sheriff.SetLines(StoryContent.SheriffEnding, () =>
                    {
                        if (GameEvents.Has("ending_talk")) return;
                        GameEvents.SetFlag("ending_talk");
                        Cases.Solve("crane", "Silas Crane fez um pacto com o Oco para trazer Ada de volta e foi consumido por ele. O altar foi queimado.");
                        GameManager.I?.ShowEnding();
                    });
                    foreach (var e in EnemyBase.All.ToArray()) if (e != null && e.IsAlive && e.group.StartsWith("night")) Destroy(e.gameObject);
                    NightSpawner.I?.Disable();
                },
                done = () => GameEvents.Has("ending_talk"),
            });
            missions.Add(m3);
        }

        readonly List<ExamineSpot> closureSpots = new List<ExamineSpot>();

        /// <summary>Non-combat closure: the barn ritual circle and the belongings left at the altar.</summary>
        void SetupClosureSpots()
        {
            if (R.barnRitual != null)
                ExamineSpot.Create(null, R.barnRitual.position + Vector3.up * 0.3f, "Examinar o círculo de sangue", "barn_ritual",
                    "Sal, velas e ossos num círculo perfeito. O mesmo símbolo dos papéis que o Reyes copiou no caderno. Isso não é coisa do Walter.", 2.2f,
                    () => GameEvents.Has("unlocked_barn_key"));
            Func<bool> afterBoss = () => GameEvents.Has("boss_dead");
            Vector3 G(float x, float z) => WorldMap.Ground(new Vector2(R.altarPos.x + x, R.altarPos.z + z), 0.25f);
            closureSpots.Add(ExamineSpot.Create(R.altarRoot, G(3.2f, 2.4f), "Examinar a carteira", "wallet",
                "A carteira do Daniel Pruitt. Habilitação, vinte dólares e a foto de uma menina sorrindo. O caminhoneiro nunca saiu deste bosque.", 1.2f, afterBoss)
                .Also(s => s.onExamined = () => Cases.Solve("pruitt", "Daniel Pruitt foi levado pela criatura até o altar do Crane. Seus restos foram identificados pela carteira.")));
            closureSpots.Add(ExamineSpot.Create(R.altarRoot, G(-3.4f, 1.6f), "Examinar o lenço", "scarf",
                "Um lenço bordado com \"M.H.\". A Martha Hale chegou até aqui atrás do marido. Ninguém vai precisar contar isso ao Caleb hoje.", 1.2f, afterBoss)
                .Also(s => s.onExamined = () => Cases.Note("hale", "Martha Hale seguiu Walter até o altar. O lenço dela estava entre os ossos.")));
            closureSpots.Add(ExamineSpot.Create(R.altarRoot, G(0.8f, -3.4f), "Examinar os restos", "ring",
                "Uma aliança de ouro num dedo seco: \"Silas & Ada, 1971\". O Oco cobrou o último pagamento do próprio Crane.", 1.2f, afterBoss)
                .Also(s => s.onExamined = () => Cases.Note("crane", "Os restos de Silas Crane estavam junto ao altar, com a aliança de Ada.")));
        }

        void OnGarageOpened()
        {
            GameEvents.SetFlag("garage_open");
            AudioManager.I?.Sting(SoundBank.I.StingScare, 1f);
            P.Shake(0.4f);
            var e = EnemyBase.Spawn(EnemyType.Creature, R.garageInside, "m1_creature", null, true);
            e.name = "Criatura da Oficina";
            UIManager.I?.Thought("ELA ESTAVA ESPERANDO!", 2.5f);
        }

        void BurnAltar()
        {
            GameEvents.SetFlag("altar_burned");
            P.Inv.RemoveItem("lamp_oil");
            AudioManager.At(SoundBank.I.Burn, R.altarPos, 1f, 0.05f, 5f, 80f);
            FX.Fire(R.altarRoot, R.altarPos + Vector3.up * 1.1f, 1.6f, true);
            FX.Burst(R.altarPos + Vector3.up * 1.5f, new Color(1f, 0.4f, 0.1f), 40, 5f, false);
            P.Shake(0.6f);
            UIManager.I?.Thought("O fogo pegou! O chão está tremendo...", 3f);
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
                UIManager.I?.Thought("Acabou. O bosque ficou em silêncio pela primeira vez.", 5f);
            };
            UIManager.I?.ShowBoss(boss, "O OCO");
            P.Shake(1f);
        }
    }

    /// <summary>Spawns roaming creatures and possessed wanderers at night, away from town.</summary>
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
            if (!night || alive >= 2) return;
            Vector3 pp = p.transform.position;
            if (Ext.FlatDistance(pp, Vector3.zero) < 110f) return; // the town is a safe-ish zone
            if (WorldMap.ForestDensity(pp.x, pp.z) < 0.3f && Ext.FlatDistance(pp, new Vector3(WorldMap.Cabin.x, 0, WorldMap.Cabin.y)) > 120f) return; // only the deep woods are dangerous at night
            for (int tries = 0; tries < 6; tries++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized;
                Vector2 pos = new Vector2(pp.x, pp.z) + dir * Random.Range(60f, 100f);
                if (!WorldMap.InsideBounds(new Vector3(pos.x, 0f, pos.y)) || pos.magnitude < 120f) continue;
                Vector3 w = WorldMap.Ground(pos, 0.1f);
                if (!Physics.Linecast(w + Vector3.up * 1.7f, pp + Vector3.up * 1.6f, Layers.ShootMask & ~(1 << EnemyBase.EnemyLayer), QueryTriggerInteraction.Ignore))
                    continue; // clear line of sight: don't spawn in plain view
                float forest = WorldMap.ForestDensity(pos.x, pos.y);
                var type = forest > 0.35f || Random.value < 0.5f ? EnemyType.Creature : EnemyType.Possessed;
                var pts = new Vector3[4];
                for (int i = 0; i < 4; i++) pts[i] = WorldMap.Ground(pos + Random.insideUnitCircle * 25f);
                EnemyBase.Spawn(type, w, "night" + (counter++), pts, false);
                break;
            }
        }
    }
}
