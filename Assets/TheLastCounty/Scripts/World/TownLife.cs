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
            public bool walker;
            public Vector3 home; public float homeYaw;
        }

        readonly List<Resident> residents = new List<Resident>();
        bool hidden;

        public void Init(WorldRefs refs)
        {
            var rng = new Rng(4242);
            // walkers along both sidewalks of Main Street
            Walker("Martha Dunn", new[] { V(-70f, 6.4f), V(-30f, 6.4f), V(-2f, 6.4f), V(-30f, 6.4f) }, new Color(0.35f, 0.45f, 0.6f), true, rng,
                "Bom dia, investigador! Dizem que você é do estado. Já não era sem tempo.",
                "Eu caminho todo dia até a mercearia. Enquanto o sol estiver alto, ninguém me tira essa rotina.");
            Walker("Bud Carter", new[] { V(60f, -6.6f), V(20f, -6.6f), V(-20f, -6.6f), V(20f, -6.6f) }, new Color(0.55f, 0.25f, 0.2f), false, rng,
                "O Hank do bar sabe de tudo que acontece nesta cidade. Pague uma cerveja e ele te conta até o que não devia.",
                "Meu primo viu luzes no Bosque dos Corvos. Eu digo que é gente do Crane. Ele diz que é coisa pior.");
            Walker("Lucy Pruitt", new[] { V(-10f, -6.4f), V(40f, -6.4f), V(30f, -6.6f) }, new Color(0.7f, 0.6f, 0.3f), true, rng,
                "Você está procurando meu cunhado, Daniel? Ele dirigia o caminhão vermelho. Por favor... qualquer notícia.",
                "A filha dele pergunta por ele toda noite.");
            Walker("Pastor Gene", new[] { V(2f, 20f), V(2f, 60f), V(4f, 74f), V(2f, 40f) }, new Color(0.12f, 0.12f, 0.14f), false, rng,
                "Sou pastor da igreja batista de Millbrook. Vim cuidar da capela enquanto o Padre Moore não aparece.",
                "O Eli, o coveiro, anda nervoso. Não dorme, não come. Isso não é só luto.");
            // people who stay put
            Idle("Joe Whitaker", new Vector2(-28f, 8.3f), 180f, new Color(0.3f, 0.4f, 0.28f), false,
                "Fui caçador a vida toda. Hoje não entro no bosque nem com sol a pino.",
                "Se for ao norte, leve munição de sobra. E não responda se ouvir alguém te chamando pelo nome.");
            Idle("Sra. Abernathy", new Vector2(52f, 8.0f), 180f, new Color(0.55f, 0.4f, 0.55f), true,
                "Eu vi o Silas Crane comprando sal na mercearia. Sacos e sacos de sal. Pra quê um homem sozinho precisa de tanto sal?");
            Idle("Tommy (menino)", new Vector2(12f, -8.3f), 10f, new Color(0.25f, 0.45f, 0.75f), false,
                "O senhor tem uma arma de verdade? Uau. Meu pai disse pra eu não sair de perto de casa.",
                "O Caleb Hale é da minha sala. Ele vai ficar bem?").npc.transform.localScale = Vector3.one * 0.78f;
            Idle("Ray (mecânico)", WorldMap.Sheriff + new Vector2(9f, -10f), 250f, new Color(0.3f, 0.35f, 0.45f), false,
                "Estou consertando a viatura da xerife. A do Reyes ficou lá no posto... ninguém tem coragem de ir buscar.");
            Debug.Log("[TownLife] " + residents.Count + " moradores");
        }

        static Vector3 V(float x, float z) => new Vector3(x, 0, z);

        Resident Make(string name, Vector3 pos, float yaw, Color shirt, bool female, string[] lines)
        {
            var g = WorldMap.Ground(new Vector2(pos.x, pos.z));
            if (Physics.Raycast(g + Vector3.up * 2f, Vector3.down, out var hit, 4f, ~((1 << Layers.Player) | (1 << Layers.Viewmodel)), QueryTriggerInteraction.Ignore)) g = hit.point;
            var skin = Color.Lerp(new Color(0.92f, 0.76f, 0.64f), new Color(0.45f, 0.3f, 0.22f), Mathf.Abs(name.GetHashCode() % 100) / 140f);
            var pants = Color.Lerp(new Color(0.2f, 0.22f, 0.3f), new Color(0.4f, 0.34f, 0.26f), Mathf.Abs(name.GetHashCode() % 7) / 7f);
            var npc = NpcCharacter.Create(transform, g, yaw, name, shirt, pants, skin, !female && name.Length % 2 == 0, female);
            int turn = 0;
            npc.SetLines(() =>
            {
                var l = new List<DialogueLine>();
                l.Add(new DialogueLine(name, lines[turn % lines.Length]));
                turn++;
                return l.ToArray();
            });
            var r = new Resident { npc = npc, home = g, homeYaw = yaw };
            residents.Add(r);
            return r;
        }

        void Walker(string name, Vector3[] route, Color shirt, bool female, Rng rng, params string[] lines)
        {
            var r = Make(name, route[0], 0f, shirt, female, lines);
            r.walker = true; r.route = route; r.idx = 1; r.wait = rng.Range(0f, 4f);
        }

        Resident Idle(string name, Vector2 pos, float yaw, Color shirt, bool female, params string[] lines)
            => Make(name, new Vector3(pos.x, 0, pos.y), yaw, shirt, female, lines);

        void Update()
        {
            bool night = DayNight.I != null && DayNight.I.IsNight;
            if (night != hidden)
            {
                hidden = night;
                foreach (var r in residents)
                {
                    if (r.npc == null) continue;
                    r.npc.gameObject.SetActive(!night);
                    if (!night) r.npc.Teleport(r.home, r.homeYaw);
                }
            }
            if (hidden) return;
            float dt = Time.deltaTime;
            foreach (var r in residents)
            {
                if (!r.walker || r.npc == null || r.npc.talk.talking) continue;
                if (r.wait > 0f) { r.wait -= dt; continue; }
                var target = r.route[r.idx];
                var p = r.npc.transform.position;
                if (new Vector2(p.x - target.x, p.z - target.z).sqrMagnitude < 0.6f)
                {
                    r.idx = (r.idx + 1) % r.route.Length;
                    r.wait = 2f + Mathf.Abs(Mathf.Sin(Time.time + r.idx)) * 5f;
                    continue;
                }
                var w = WorldMap.Ground(new Vector2(target.x, target.z));
                r.npc.WalkTo(w);
                r.wait = 0.5f; // re-issue periodically; NpcCharacter walks in a straight line
            }
        }
    }
}
