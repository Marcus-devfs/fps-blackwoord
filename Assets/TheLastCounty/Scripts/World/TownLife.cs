using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Daytime life in Blackwood: residents walking the sidewalks, chatting on benches and porches,
    /// each with a few lines (rumours and hints that follow the story). They head home at night.
    /// </summary>
    public class TownLife : MonoBehaviour
    {
        class Resident
        {
            public NpcCharacter npc;
            public Vector3[] route; public int idx; public float wait;
            public bool walker, scripted, barGoer, hiddenNow, atBar;
            public Vector3 home, barSpot; public float homeYaw;
        }

        readonly List<Resident> residents = new List<Resident>();

        public static TownLife I;
        static bool F(string f) => GameEvents.Has(f);

        public void Init(WorldRefs refs)
        {
            I = this;
            var rng = new Rng(4242);
            // walkers along both sidewalks of Main Street
            Walker("Nora Dunn", new[] { V(-70f, 6.4f), V(-30f, 6.4f), V(-2f, 6.4f), V(-30f, 6.4f) }, new Color(0.35f, 0.45f, 0.6f), true, rng, () =>
                F("ending_talk") ? new[] { "A feira de sábado vai voltar! Vou levar minha torta de pêssego — passe lá, investigador.", "Dizem que o Silas Crane vai abrir a cabana pra quem quiser conhecer a coleção da Ada. Quem diria." }
                : F("reyes_freed") ? new[] { "O Tom Reyes voltou vivo! A cidade inteira está falando de você.", "Meu marido voltou a deixar a varanda acesa de noite. É um começo." }
                : new[] { "Bom dia, investigador! Dizem que você é do estado. Já não era sem tempo.", "Eu caminho todo dia até a mercearia. Enquanto o sol estiver alto, ninguém me tira essa rotina." });
            Walker("Bud Carter", new[] { V(60f, -6.6f), V(20f, -6.6f), V(-20f, -6.6f), V(20f, -6.6f) }, new Color(0.55f, 0.25f, 0.2f), false, rng, () =>
                F("tommy_asked") && !F("bud_asked") ? new[] { "Eu? Mexendo na varanda da Sra. Abernathy? Passei a tarde toda no bar do Hank vendo o jogo. Pergunta pra ele!" }
                : F("ray_caught") ? new[] { "O Ray?! Ele trocou o óleo da minha caminhonete semana passada. Vou conferir se ainda tenho freio.", "O Hank do bar sabe de tudo que acontece nesta cidade. Só não sabia do Ray." }
                : new[] { "O Hank do bar sabe de tudo que acontece nesta cidade. Pague uma cerveja e ele te conta até o que não devia.", "Meu primo jura que viu luzes no Bosque dos Corvos. Eu acho que é contrabando, não fantasma." },
                name => { if (F("tommy_asked") && !F("bud_asked")) { GameEvents.SetFlag("bud_asked"); Cases.Hear("bud_alibi", "relogio", name, "Diz que passou a tarde inteira no bar do Hank."); } });
            Walker("Lucy Pruitt", new[] { V(-10f, -6.4f), V(40f, -6.4f), V(30f, -6.6f) }, new Color(0.7f, 0.6f, 0.3f), true, rng, () =>
                F("ending_talk") ? new[] { "O Daniel está em casa! De muletas, reclamando de tudo — vivo! Obrigada, investigador. Obrigada.", "A filha dele não larga o pai nem pra dormir." }
                : F("found_truck") ? new[] { "Acharam o caminhão do Daniel? E ele? Por favor, me diga que ainda há esperança." }
                : new[] { "Você está procurando meu cunhado, Daniel? Ele dirigia o caminhão vermelho. Por favor... qualquer notícia.", "A filha dele pergunta por ele toda noite." });
            Walker("Pastor Gene", new[] { V(2f, 20f), V(2f, 60f), V(4f, 74f), V(2f, 40f) }, new Color(0.12f, 0.12f, 0.14f), false, rng, () =>
                F("moore_solved") ? new[] { "Vamos rezar a missa de corpo presente do Padre Moore no domingo. A cidade inteira deve ir.", "O Eli pediu para cavar a cova do padre ele mesmo, antes de ir para a cadeia. Deixei." }
                : new[] { "Sou pastor da igreja batista de Millbrook. Vim cuidar da capela enquanto o Padre Moore não aparece.", "O Eli, o coveiro, anda nervoso. Não dorme, não come. Isso não é só luto." });
            // people who stay put
            Idle("Joe Whitaker", new Vector2(-28f, 8.3f), 180f, new Color(0.3f, 0.4f, 0.28f), false, () =>
                F("boss_dead") ? new[] { "O bosque está quieto. Quieto de verdade. Vou voltar a caçar no outono — e a primeira rodada no Hank é minha." }
                : F("oco_started") ? new[] { "Você viu o altar, não viu? Então sabe que eu não sou louco.", "As anotações da Ada Crane dizem que fogo acaba com aquilo. Ou acorda. Eu não pagaria pra ver." }
                : new[] { "Fui caçador a vida toda. Hoje não entro no bosque nem com sol a pino.",
                          "Tem uma clareira ao norte da cabana do Crane com um altar de ossos, coisa dos fundadores. Meu parceiro jura que viu olhos de brasa lá. Ria se quiser.",
                          "Se for ao norte, leve munição de sobra. E não responda se ouvir alguém te chamando pelo nome." });
            Idle("Sra. Abernathy", new Vector2(52f, 8.0f), 180f, new Color(0.55f, 0.4f, 0.55f), true, () =>
                F("watch_done") ? new[] { "Toda manhã dou corda no relógio do Harold. E deixo um pedaço de pão pro corvo, o ladrãozinho." }
                : F("got_watch") ? new[] { "O relógio do Harold! Um corvo? Ha! Bosque dos Corvos, não é à toa o nome. Leve isto — era do Harold, ele ia querer que ficasse com quem ajuda." }
                : F("watch_started") ? new[] { "O relógio é de ouro, com \"H.A. 1952\" gravado na tampa. O Tommy estava brincando aqui perto... pergunte a ele." }
                : new[] { "Investigador! O relógio de bolso do meu falecido Harold sumiu da varanda ontem à tarde. Eu sei que é pouca coisa perto dos sumiços... mas era dele." },
                name =>
                {
                    if (!F("watch_started")) { GameEvents.SetFlag("watch_started"); Cases.Open("relogio"); UIManager.I?.Notify("Caso extra: O Relógio da Sra. Abernathy"); }
                    else if (F("got_watch") && !F("watch_done"))
                    {
                        GameEvents.SetFlag("watch_done");
                        var p = PlayerController.I;
                        if (p != null) { p.Inv.AmmoReserve += 14; p.Inv.Medkits++; }
                        AudioManager.UI(SoundBank.I.Pickup, 0.7f);
                        UIManager.I?.Notify("+14 munições .45, +1 kit médico");
                        Cases.Solve("relogio", "Tommy mentiu para culpar Bud Carter, mas o ladrão era um corvo. O relógio voltou para a Sra. Abernathy.");
                    }
                });
            Idle("Tommy (menino)", new Vector2(12f, -8.3f), 10f, new Color(0.25f, 0.45f, 0.75f), false, () =>
                F("tommy_confessed") ? new[] { "O corvo fez o ninho no mourão velho, do lado da casa da Sra. Abernathy. Ele adora coisa brilhante!" }
                : Cases.Has("hank_alibi") ? new[] { "O Hank disse isso? Tá... tá bom, eu menti. O Sr. Bud brigou comigo por causa da bola. Mas eu VI quem levou: um corvo! Pegou o relógio e voou pro mourão da cerca da Sra. Abernathy." }
                : F("watch_started") ? new[] { "O relógio? Eu vi o Sr. Bud Carter mexendo na varanda dela! Juro de dedinho!" }
                : F("m2_report") ? new[] { "O Caleb está na delegacia! Vou levar meu gibi pra ele.", "O senhor tem uma arma de verdade? Uau." }
                : new[] { "O senhor tem uma arma de verdade? Uau. Meu pai disse pra eu não sair de perto de casa.", "O Caleb Hale é da minha sala. Ele vai ficar bem?" },
                name =>
                {
                    if (F("watch_started") && !F("tommy_asked")) { GameEvents.SetFlag("tommy_asked"); Cases.Collect("tommy_story"); Cases.Hear("tommy_bud", "relogio", name, "Viu Bud Carter mexendo na varanda da Sra. Abernathy."); }
                    else if (Cases.Has("hank_alibi") && !F("tommy_confessed")) { GameEvents.SetFlag("tommy_confessed"); Cases.Contradict("tommy_bud", "Hank confirma que Bud passou a tarde no bar."); Cases.Note("relogio", "Tommy confessou que mentiu: viu um corvo levar o relógio para o mourão da cerca."); }
                }).npc.transform.localScale = Vector3.one * 0.78f;
            Idle("Ray (mecânico)", WorldMap.Sheriff + new Vector2(9f, -10f), 250f, new Color(0.3f, 0.35f, 0.45f), false, () =>
                F("reyes_freed") ? new[] { "O Reyes... vivo? Que... que ótimo. Ótimo mesmo. Com licença, tenho que terminar este carro." }
                : new[] { "Estou consertando a viatura da xerife. A do Reyes ficou lá no posto... ninguém tem coragem de ir buscar.", "Rebocar, consertar, pintar. Se tem motor, o Ray resolve." });

            // the crow's nest with the stolen watch (side case)
            var nk = Props.Standalone("CrowNest", transform, new Vector2(47.5f, 9.6f), 0f);
            nk.Box(WM.Log, new Vector3(0, 0.85f, 0), new Vector3(0.16f, 1.7f, 0.16f));
            nk.mb.Sphere(WM.Log, new Vector3(0, 1.75f, 0), new Vector3(0.24f, 0.1f, 0.24f), 8, 5, 0.06f, 7);
            nk.Finish();
            ExamineSpot.Create(transform, nk.World(new Vector3(0, 1.6f, 0)), "Examinar o ninho no mourão", "watch",
                "Um ninho de corvo cheio de coisas brilhantes: tampinhas, um anel de lata... e um relógio de bolso de ouro, gravado \"H.A. 1952\".", 1.2f,
                () => F("tommy_confessed")).Also(sp => sp.onExamined = () => GameEvents.SetFlag("got_watch"));
            Debug.Log("[TownLife] " + residents.Count + " moradores");
        }

        /// <summary>Hands a resident over to a scripted story scene (no day/night hiding, no wandering).</summary>
        public NpcCharacter Claim(string namePart)
        {
            foreach (var r in residents)
            {
                if (r.npc == null || !r.npc.npcName.Contains(namePart)) continue;
                r.scripted = true;
                r.npc.gameObject.SetActive(true);
                return r.npc;
            }
            return null;
        }

        static Vector3 V(float x, float z) => new Vector3(x, 0, z);

        Resident Make(string name, Vector3 pos, float yaw, Color shirt, bool female, System.Func<string[]> lines, System.Action<string> onTalk)
        {
            var g = WorldMap.Ground(new Vector2(pos.x, pos.z));
            if (Physics.Raycast(g + Vector3.up * 2f, Vector3.down, out var hit, 4f, ~((1 << Layers.Player) | (1 << Layers.Viewmodel)), QueryTriggerInteraction.Ignore)) g = hit.point;
            var skin = Color.Lerp(new Color(0.92f, 0.76f, 0.64f), new Color(0.45f, 0.3f, 0.22f), Mathf.Abs(name.GetHashCode() % 100) / 140f);
            var pants = Color.Lerp(new Color(0.2f, 0.22f, 0.3f), new Color(0.4f, 0.34f, 0.26f), Mathf.Abs(name.GetHashCode() % 7) / 7f);
            var npc = NpcCharacter.Create(transform, g, yaw, name, shirt, pants, skin, !female && name.Length % 2 == 0, female);
            int turn = 0;
            npc.SetLines(() =>
            {
                var ls = lines();
                var l = new List<DialogueLine>();
                if (turn == 0) { var gr = Reputation.Greeting(name); if (gr != null) l.Add(new DialogueLine(name, gr)); }
                string rumor = turn % 3 == 1 ? Rumor() : null;
                l.Add(new DialogueLine(name, rumor ?? ls[turn % ls.Length]));
                turn++;
                return l.ToArray();
            }, onTalk != null ? () => onTalk(name) : (System.Action)null);
            var r = new Resident { npc = npc, home = g, homeYaw = yaw };
            residents.Add(r);
            return r;
        }

        void Walker(string name, Vector3[] route, Color shirt, bool female, Rng rng, System.Func<string[]> lines, System.Action<string> onTalk = null)
        {
            var r = Make(name, route[0], 0f, shirt, female, lines, onTalk);
            r.walker = true; r.route = route; r.idx = 1; r.wait = rng.Range(0f, 4f);
        }

        Resident Idle(string name, Vector2 pos, float yaw, Color shirt, bool female, System.Func<string[]> lines, System.Action<string> onTalk = null)
            => Make(name, new Vector3(pos.x, 0, pos.y), yaw, shirt, female, lines, onTalk);

        /// <summary>What the town is talking about in the second chapter (null = nothing new).</summary>
        static string Rumor()
        {
            if (F("c2_finished")) return F("debts_returned") ? "Recebi minha nota promissória de volta. Rasguei na frente da minha mulher. Obrigado, investigador."
                : "O Blake preso! Minha dívida está com o promotor agora. Melhor do que com aquele abutre.";
            if (F("blake_warrant")) return "Dizem que a xerife vai atrás do Vernon Blake. Já era hora... mas eu não falei nada, hein.";
            if (F("c2o_started") && !F("otis_decided")) return "O galpão do Otis Whitaker pegou fogo. O Otis está falando em matar alguém.";
            if (F("c2a_started") && !F("amos_rescued")) return "O velho Amos Kerr sumiu na mata. Ele conhece aquilo melhor que os ursos... não é normal.";
            if (F("c2b_started") && !F("bar_solved")) return "Mataram o cobrador do Blake atrás do bar. Ninguém vai chorar, mas todo mundo está com medo.";
            if (F("c2p_brief") && !F("c2p_reported")) return "Acharam uma perua do Tennessee largada na Rota 9. Gente de fora some fácil por aqui.";
            if (F("fence_fair")) return "O Clyde e o Hollis dividiram a cerca no meio, graças a você. Primeira vez em vinte anos que não brigam.";
            return null;
        }

        /// <summary>Evening at the Black Stag: a few regulars meet at the bar's door and chat until late.</summary>
        public void SetupEvening(WorldRefs refs)
        {
            if (refs == null || refs.bar == null) return;
            string[] regulars = { "Bud Carter", "Joe Whitaker", "Ray (mecânico)" };
            for (int i = 0; i < regulars.Length; i++)
                foreach (var r in residents)
                    if (r.npc != null && r.npc.npcName == regulars[i])
                    {
                        r.barGoer = true;
                        r.barSpot = refs.bar.TransformPoint(new Vector3(-4.5f + i * 1.4f, 0f, -8.6f - (i % 2) * 0.9f));
                    }
        }

        void Update()
        {
            var dn = DayNight.I;
            bool night = dn != null && dn.IsNight;
            float hr = dn != null ? dn.hour : 12f;
            bool evening = hr >= 17.5f && hr < 23f;
            float dt = Time.deltaTime;
            foreach (var r in residents)
            {
                if (r.npc == null || r.scripted) continue;
                bool hide = night && !(r.barGoer && evening);
                if (hide != r.hiddenNow)
                {
                    r.hiddenNow = hide;
                    r.npc.gameObject.SetActive(!hide);
                    if (!hide && !r.atBar) r.npc.Teleport(r.home, r.homeYaw);
                    if (hide) { r.atBar = false; r.npc.ambientTalk = false; }
                }
                if (hide || r.npc.talk.talking) continue;
                if (r.wait > 0f) { r.wait -= dt; continue; }
                Vector3 target;
                if (r.barGoer && evening) target = r.barSpot;          // evening: the regulars head to the bar
                else if (evening && r.walker) target = r.home;         // the others walk home before dark
                else if (r.walker) target = r.route[r.idx];
                else if (r.atBar) target = r.home;
                else continue;
                var p = r.npc.transform.position;
                if (new Vector2(p.x - target.x, p.z - target.z).sqrMagnitude < 0.6f)
                {
                    bool chatting = r.barGoer && evening;
                    r.atBar = chatting;
                    r.npc.ambientTalk = chatting;
                    if (chatting || (evening && r.walker) || !r.walker) { r.wait = 3f; continue; }
                    r.idx = (r.idx + 1) % r.route.Length;
                    r.wait = 2f + Mathf.Abs(Mathf.Sin(Time.time + r.idx)) * 5f;
                    continue;
                }
                r.npc.ambientTalk = false;
                r.npc.WalkTo(WorldMap.Ground(new Vector2(target.x, target.z)));
                r.wait = 0.5f; // re-issue periodically; NpcCharacter walks in a straight line
            }
        }
    }
}
