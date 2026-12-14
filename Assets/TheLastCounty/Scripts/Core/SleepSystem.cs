using System.Collections;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Sleep until dawn: from 18:00 to 05:00 the player can sleep in a bed (cots at the sheriff's station)
    /// or in the parked pickup ([Z]). The screen fades out, the clock jumps to 06:30, health is restored
    /// and the game is saved automatically. Refused while enemies are nearby or chasing.
    /// </summary>
    public class SleepSystem : MonoBehaviour
    {
        public static SleepSystem I;
        public const float WakeHour = 6.5f;
        public static bool Sleeping { get; private set; }

        public static void Ensure(Transform parent)
        {
            if (I != null) return;
            var go = new GameObject("SleepSystem");
            go.transform.SetParent(parent, false);
            I = go.AddComponent<SleepSystem>();
        }

        void Awake() { I = this; }

        public static bool IsSleepTime(float h) => h >= 18f || h < 5f;

        public static bool CanSleep(out string reason)
        {
            reason = null;
            var gm = GameManager.I; var p = PlayerController.I; var dn = DayNight.I;
            if (gm == null || p == null || dn == null || Sleeping) { reason = ""; return false; }
            if (gm.State != GameState.Playing || gm.OverlayOpen || p.IsDead) { reason = ""; return false; }
            if (!IsSleepTime(dn.hour)) { reason = "Ainda é cedo para dormir (a partir das 18:00)"; return false; }
            if (EnemyBase.ChasingCount() > 0) { reason = "Não dá para dormir com alguém atrás de você"; return false; }
            foreach (var e in EnemyBase.All)
                if (e != null && e.IsAlive && (e.transform.position - p.transform.position).sqrMagnitude < 70f * 70f)
                { reason = "Há perigo por perto. Não é seguro dormir aqui"; return false; }
            return true;
        }

        public static void TrySleep(string where)
        {
            if (I == null) return;
            if (!CanSleep(out string why)) { if (!string.IsNullOrEmpty(why)) UIManager.I?.Notify(why); return; }
            I.StartCoroutine(I.SleepCo(where));
        }

        IEnumerator SleepCo(string where)
        {
            Sleeping = true;
            var p = PlayerController.I; var dn = DayNight.I;
            GameManager.I.PushOverlay();   // freezes the world and blocks input while the screen is dark
            UIManager.I?.Fade(1f, 1.4f);
            yield return new WaitForSecondsRealtime(1.6f);

            float from = dn.hour;
            float slept = Mathf.Repeat(WakeHour - from, 24f);
            dn.AdvanceTo(WakeHour);
            p.health = p.maxHealth;
            p.stamina = 1f;
            if (p.FlashlightOn) p.ToggleFlashlight();
            yield return new WaitForSecondsRealtime(1.2f);

            UIManager.I?.Fade(0f, 1.8f);
            yield return new WaitForSecondsRealtime(0.4f);
            GameManager.I.PopOverlay();
            Sleeping = false;
            int hrs = Mathf.Max(1, Mathf.RoundToInt(slept));
            UIManager.I?.Notify("Você dormiu " + hrs + (hrs == 1 ? " hora" : " horas") + (string.IsNullOrEmpty(where) ? "" : " " + where) + ". Dia " + DayNight.I.day + ", " + DayNight.I.ClockText() + " (" + DayNight.I.WeatherName + ").");
            SaveSystem.SaveNow(false);
        }
    }

    /// <summary>A bed the player can use to sleep until dawn.</summary>
    public class BedInteractable : Interactable
    {
        public string where = "na delegacia";
        public override bool CanInteract => isActiveAndEnabled && !SleepSystem.Sleeping;
        public override string Prompt
        {
            get
            {
                var dn = DayNight.I;
                return dn != null && SleepSystem.IsSleepTime(dn.hour) ? "Dormir até o amanhecer" : "Cama (dormir a partir das 18:00)";
            }
        }
        public override void Interact(PlayerController p) => SleepSystem.TrySleep(where);
    }
}
