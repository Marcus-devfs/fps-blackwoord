using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// The hold-ups play out by themselves (robbery, a resident cornered, a car stolen, a house looted). The men used to stand
    /// like statues until somebody shot at them. Now one keeps the victim covered while another watches the street, they shout,
    /// notice Harper before she is on top of them, warn her off if she comes armed, answer to a shot fired nearby, and once they
    /// have what they came for they run to the car and drive away with it.
    /// </summary>
    public partial class LivingCounty
    {
        static readonly string[] ShopShouts = { "O caixa! Tudo! Rápido!", "Mão onde eu possa ver!", "Não olha pra mim! Olha pro chão!", "Cadê o resto? Eu sei que tem mais!" };
        static readonly string[] StreetShouts = { "A carteira. Agora.", "Fica quieto e ninguém se machuca!", "Você sabe pra quem a gente trabalha.", "Anda, anda, que eu não tenho o dia todo!" };
        static readonly string[] LootShouts = { "Leva o que couber! O resto a gente queima!", "Cuidado com a caixa!", "Anda logo, antes que passe alguém!" };

        void OnShot(Vector3 pos, float radius)
        {
            if (LC.P == null || radius < 60f || (pos - LC.PPos).sqrMagnitude > 9f) return;   // Harper's own shots
            foreach (var s in Scenes) if (!s.over && !s.fight && s.crooks.Count > 0 && LC.Flat(s.pos, pos) < Mathf.Min(radius, 95f)) { Fight(s, "Tiro! Tem alguém atirando!"); break; }
        }
        void OnEnable() { GameEvents.NoiseMade += OnShot; }
        void OnDisable() { GameEvents.NoiseMade -= OnShot; }

        LcActor Man(LcScene s, int i) { int k = 0; foreach (var c in s.crooks) if (c != null && !c.dead && k++ == i) return c; return null; }
        NpcCharacter Victim(LcScene s) { foreach (var v in s.civs) if (v != null && !v.Dead) return v; return null; }
        GameObject Getaway(LcScene s) { foreach (var c in s.cars) if (c != null && c.activeSelf && (pickups.Contains(c) || sedans.Contains(c))) return c; return null; }

        /// <summary>The scene's own clock: runs while somebody could see it, whatever the player does.</summary>
        void PlayOut(LcScene s, float d, float dt)
        {
            if (d > 190f && !s.seen) return;
            var p = LC.P; s.planT += dt; s.sayT -= dt; s.lookT -= dt; s.moveT -= dt;
            if (s.leaveAt <= 0f) { s.leaveAt = s.kind == LcKind.Saque ? rng.Range(45f, 70f) : rng.Range(26f, 42f); s.sayT = 1.5f; }
            if (s.lookT <= 0f) { s.lookT = 0.35f; s.sees = d < 75f && SeesPlayer(s); }
            var a = Man(s, 0); var b = Man(s, 1); var v = Victim(s); bool armed = LC.WeaponOut && !p.InVehicle;

            // a car thrown at them
            if (d < 20f && s.sees && Speed(p) > 40f) { Fight(s, "Ele vai passar por cima! Atira!"); return; }

            // Harper noticed: the lookout turns to her, gun up if she is close; armed, she gets one warning
            bool close = s.sees && d < 42f;
            var watch = b ?? a;
            if (close && watch != null)
            {
                watch.lookAt = p.transform; s.noticeT += dt;
                bool threat = d < 30f || armed; watch.aimAt = threat ? p.cam.transform : null; watch.aiming = threat && watch.gun != NpcGun.None; if (watch.Moving && threat) watch.Stop();
                if (!s.told && s.noticeT > 0.8f) { s.told = true; s.sayT = 5f; LC.Say("Capanga", armed ? "Larga essa arma! Larga ou o sangue é teu!" : "Ei! Circulando! Isso não é da tua conta!", 3f); }
                if (armed && d < 32f) { s.armedT += dt; if (s.armedT > 6f) { Fight(s, "Eu avisei!"); return; } }
            }
            else { s.noticeT = Mathf.Max(0f, s.noticeT - dt); if (watch != null && s.kind != LcKind.Saque) { watch.aimAt = null; watch.aiming = false; } }

            // the work: one covers (or shoves) the victim, the other walks up and down watching the street, a looter carries boxes
            if (s.moveT <= 0f)
            {
                s.moveT = rng.Range(2.6f, 5f);
                if (s.kind == LcKind.Saque) { for (int i = 0; ; i++) { var m = Man(s, i); if (m == null) break; if (m.Moving || (close && m == watch)) continue; bool toTruck = ((s.trips + i) & 1) == 0; m.WalkTo(Off(s, toTruck ? 2.6f : 5f + i * 1.4f, toTruck ? 1.2f + i : 9f)); } s.trips++; }
                else
                {
                    if (!close && b != null && !b.Moving) { float side = (s.trips++ & 1) == 0 ? 1f : -1f; b.WalkTo(Off(s, side * rng.Range(3.5f, 6.5f), s.side + rng.Range(-1.2f, 0.6f))); }
                    if (a != null && v != null && !a.Moving) { Vector3 vp = v.transform.position; float r = rng.Range(1.7f, 2.6f), w = rng.Range(-60f, 60f); Vector3 away = a.transform.position - vp; away.y = 0f; if (away.sqrMagnitude < 0.1f) away = Vector3.forward; a.WalkTo(LC.G(LC.V2(vp + Quaternion.Euler(0f, w, 0f) * away.normalized * r))); }
                    var c = Man(s, 2); if (c != null && !c.Moving && rng.Chance(0.5f)) c.WalkTo(Off(s, 6f + rng.Range(-1.5f, 1.5f), s.side + rng.Range(-0.5f, 1.5f)));
                }
            }
            if (a != null && v != null && s.kind != LcKind.Saque) { a.aimAt = v.transform; a.aiming = a.gun != NpcGun.None; }
            if (v != null && s.planT > 8f && !s.knelt) { s.knelt = true; v.SetCrouched(true); }
            if (s.sayT <= 0f && d < 48f) { s.sayT = rng.Range(6f, 10f); var l = s.kind == LcKind.AssaltoLoja ? ShopShouts : s.kind == LcKind.Saque ? LootShouts : StreetShouts; LC.Say("Capanga", l[s.shout++ % l.Length], 2.6f); }

            if (s.planT > s.leaveAt || (s.ignored && s.planT > s.ignoredAt + 7f)) StartLeaving(s);
        }

        /// <summary>They have it: everybody to the car (or, with no car, off into the trees).</summary>
        void StartLeaving(LcScene s)
        {
            if (s.leaving) return; s.leaving = true; s.planT = 0f;
            var car = s.kind == LcKind.AmeacaMorador ? null : Getaway(s);
            if (LC.Flat(LC.PPos, s.pos) < 70f) LC.Say("Capanga", car != null ? "Peguei! Pro carro, vamos, vamos!" : "Já deu! Some daqui!", 2.6f);
            int i = 0; foreach (var c in s.crooks) { if (c == null || c.dead) continue; c.aiming = false; c.aimAt = null; c.lookAt = null; Vector3 to = s.exit; if (car != null) { var t = car.transform; to = LC.G(LC.V2(t.position + t.right * (i % 2 == 0 ? -1.5f : 1.5f) + t.forward * (i < 2 ? 0.3f : -0.8f))); } c.WalkTo(to, null, true); i++; }
        }

        /// <summary>The run to the car, then the drive. Aimed at or shot before the doors close, they still turn and fight.</summary>
        void Leaving(LcScene s, float dt)
        {
            s.planT += dt; var car = s.kind == LcKind.AmeacaMorador ? null : Getaway(s);
            if (car == null) { if (s.planT > 6f) { s.leaving = false; Away(s, null); } return; }
            bool all = true; foreach (var c in s.crooks) if (c != null && !c.dead) { if (LC.Flat(c.transform.position, car.transform.position) > 2.9f) all = false; }
            if (!all && s.planT < 11f) return;
            foreach (var c in s.crooks) if (c != null && !c.dead) Destroy(c.gameObject); s.crooks.Clear(); s.leaving = false;
            Away(s, car);
        }

        void Away(LcScene s, GameObject car)
        {
            List<Vector3> way = null;
            if (car != null) { if (SoundBank.I != null && SoundBank.I.DoorClose != null) AudioManager.At(AudioManager.Pick(SoundBank.I.DoorClose), car.transform.position, 0.7f, 0.1f, 3f, 35f); var m = LcMover.Attach(car); way = RoadAway(car.transform, 420f); m.Drive(way, 17f); m.hurry = true; }
            else StartCoroutine(Vanish(s));
            var v = Victim(s); if (v != null) { v.SetCrouched(false); v.LookAt(LC.P.transform); }
            if (s.over) { s.t = Mathf.Max(s.t, 24f); return; }   // talked out of it: they only leave
            s.over = true; s.t = 26f; GameEvents.Add("lc_ignorados"); float d = LC.Flat(LC.PPos, s.pos); if (!s.seen || d > 140f) return;
            if (v != null && d < 60f) LC.Say(v.npcName, s.kind == LcKind.RouboVeiculo ? "O meu carro! Levaram o meu carro!" : "Levaram tudo... Alguém chama a polícia!", 3.5f);
            else LC.Think(car != null ? "Fugiram de carro, com tudo. A polícia que se vire com a placa." : "Correram para o mato. Já era.", 3.5f);
            if (d < 120f) { Reputation.Change(-1, "viu um crime e não fez nada"); LawDirector.I?.Pursue(s.pos, way != null ? new List<Vector3>(way) : null, s.title); }
        }

        /// <summary>From where a car stands onto the right-hand lane of the nearest road and away along it.</summary>
        static List<Vector3> RoadAway(Transform car, float metres)
        {
            var l = new List<Vector3>(); Vector2 at = LC.V2(car.position), f = LC.V2(car.forward).normalized; WorldMap.NearestRoad(at, out var r);
            if (r == null) { l.Add(LC.G(at + f * 60f)); return l; }
            float len = TrafficPath.Length(r), u = 0f, best = float.MaxValue; for (float x = 0f; x < len; x += 4f) { float q = (TrafficPath.On(r, x, 0f) - at).sqrMagnitude; if (q < best) { best = q; u = x; } }
            Vector2 d = TrafficPath.On(r, Mathf.Min(len, u + 3f), 0f) - TrafficPath.On(r, Mathf.Max(0f, u - 3f), 0f); float sign = Vector2.Dot(d, f) >= 0f ? 1f : -1f; if ((sign > 0f ? len - u : u) < 90f) sign = -sign;
            float lane = Mathf.Min(1.9f, r.width * 0.25f); for (float x = 14f; x < metres; x += 8f) { float w = u + sign * x; if (w < 0f || w > len) break; l.Add(LC.G(TrafficPath.On(r, w, lane * sign))); }
            return l;
        }

        /// <summary>Metres of the nearest road left ahead of a place, facing that way.</summary>
        static float RoadLeft(Vector2 at, Vector2 f)
        {
            WorldMap.NearestRoad(at, out var r); if (r == null) return 0f; float len = TrafficPath.Length(r), u = 0f, best = float.MaxValue; for (float x = 0f; x < len; x += 4f) { float q = (TrafficPath.On(r, x, 0f) - at).sqrMagnitude; if (q < best) { best = q; u = x; } }
            Vector2 d = TrafficPath.On(r, Mathf.Min(len, u + 3f), 0f) - TrafficPath.On(r, Mathf.Max(0f, u - 3f), 0f); return Vector2.Dot(d, f) >= 0f ? len - u : u;
        }

        /// <summary>Metres to the side of a scene (towards the road is negative) where a car stands on the verge, clear of the lanes.</summary>
        float Verge(LcScene s, float most)
        {
            float d = WorldMap.NearestRoad(LC.V2(s.pos), out var r); if (r == null) return 0f; float edge = r.width * 0.5f + 1.5f;
            return d < 2f ? edge : -Mathf.Clamp(d - edge, -3f, most);
        }

        GameObject VergeCar(LcScene s, bool pickup, float along, float most)
        {
            float yaw = Yaw(s), hl = pickup ? 2.9f : 2.4f; if (RoadLeft(LC.V2(Off(s, along, 0f)), s.dir) < 160f && RoadLeft(LC.V2(Off(s, along, 0f)), -s.dir) >= 160f) yaw += 180f;   // nose to where the road goes on
            Vector3 at = RoadVehicle.Free(Off(s, along, Verge(s, most)), yaw, hl, 0.95f, null); return Car(s, pickup, at, yaw);
        }
    }
}
