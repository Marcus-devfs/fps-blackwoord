using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TheLastCounty
{
    /// <summary>
    /// Runtime-built uGUI: HUD (health, stamina, ammo, crosshair, objective, compass, marker,
    /// prompts, notifications, subtitles), and screens (loading, menu, pause, journal,
    /// documents, dialogue, death, ending). Screens live in UIScreens.cs.
    /// </summary>
    public partial class UIManager : MonoBehaviour
    {
        public static UIManager I;
        Canvas canvas;
        RectTransform root, hud;
        CanvasGroup hudGroup;

        // HUD
        Image hpFill, hpTrail, stamFill; Text medText, ammoMag, ammoRes, weaponText, reloadText, vehText;
        RectTransform hungerRow; Image hungerFill; Text hungerText;   // Fase 3: compact hunger bar under health
        Text objTitle, objText, locText, clockText;
        RectTransform compassStrip, compassMarker; readonly List<(RectTransform rt, float bearing)> compassItems = new List<(RectTransform, float)>();
        RectTransform marker; Text markerDist; CanvasGroup markerGroup;
        RectTransform[] crossLines = new RectTransform[4]; Image crossDot; CanvasGroup crossGroup;
        CanvasGroup hitGroup; Image[] hitLines = new Image[4]; float hitT;
        Text promptText; CanvasGroup promptGroup;
        readonly List<(Text t, float time)> notes = new List<(Text, float)>();
        Text thoughtText; CanvasGroup thoughtGroup; float thoughtT;
        CanvasGroup bannerGroup; Text bannerTop, bannerTitle, bannerSub; float bannerT;
        Image damageVignette; float damageA; RectTransform dmgArrow; Image dmgArrowImg; float dmgArrowT; Vector3 dmgFrom;
        CanvasGroup bossGroup; Image bossFill; Text bossName; EnemyBase boss;
        Image fade; Coroutine fadeCo;
        float hpTrailV = 1f;
        float locShowT; string lastLoc;
        int closedFrame = -10;

        public bool ClosedThisFrame => Time.frameCount <= closedFrame + 1;

        public static UIManager Create(Transform parent)
        {
            var go = new GameObject("UI");
            go.transform.SetParent(parent, false);
            var ui = go.AddComponent<UIManager>();
            ui.Build();
            return ui;
        }

        void Awake() { I = this; }

        void Build()
        {
            // event system
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.transform.SetParent(transform, false);
                es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
                var mod = es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
                mod.AssignDefaultActions();
#else
                es.AddComponent<StandaloneInputModule>();
#endif
            }

            var cgo = new GameObject("Canvas");
            cgo.layer = 5;
            cgo.transform.SetParent(transform, false);
            canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            cgo.AddComponent<GraphicRaycaster>();
            root = (RectTransform)cgo.transform;

            BuildHUD();
            BuildScreens();
            try { Minimap.Create(this, hud, root); } catch (System.Exception e) { Debug.LogWarning("[Mapa] " + e.Message); }

            fade = UIB.Img(root, "Fade", new Color(0, 0, 0, 0));
            UIB.Stretch(fade.rectTransform);
        }

        // ================================================================== HUD

        void BuildHUD()
        {
            hud = UIB.Stretch(UIB.Rect(root, "HUD"));
            hudGroup = UIB.Group(hud, false);

            damageVignette = UIB.Img(hud, "DamageVignette", new Color(1, 1, 1, 0), UIB.Vignette(new Color(0.55f, 0f, 0f)));
            UIB.Stretch(damageVignette.rectTransform);
            dmgArrow = UIB.Place(UIB.Rect(hud, "DmgArrowPivot"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            dmgArrowImg = UIB.Img(dmgArrow, "Arrow", new Color(0.8f, 0.05f, 0.02f, 0f), UIB.Soft);
            UIB.Place(dmgArrowImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 230), new Vector2(260, 70));

            // health / stamina (bottom left)
            var hp = UIB.Place(UIB.Rect(hud, "Health"), Vector2.zero, Vector2.zero, new Vector2(48, 46), new Vector2(340, 60));
            var cross = UIB.Txt(hp, "Icon", "+", 40, new Color(0.85f, 0.2f, 0.15f), TextAnchor.MiddleLeft);
            UIB.Place(cross.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 14), new Vector2(40, 40));
            var hpBg = UIB.Img(hp, "Bg", new Color(0, 0, 0, 0.55f), UIB.Round);
            UIB.Place(hpBg.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 24), new Vector2(290, 16));
            hpTrail = UIB.Img(hpBg.rectTransform, "Trail", new Color(0.95f, 0.85f, 0.7f, 0.6f));
            hpFill = UIB.Img(hpBg.rectTransform, "Fill", new Color(0.72f, 0.12f, 0.08f));
            foreach (var im in new[] { hpTrail, hpFill }) { var r = im.rectTransform; r.pivot = new Vector2(0, 0.5f); r.anchorMin = Vector2.zero; r.anchorMax = new Vector2(1, 1); r.offsetMin = new Vector2(3, 3); r.offsetMax = new Vector2(-3, -3); }
            var stBg = UIB.Img(hp, "StamBg", new Color(0, 0, 0, 0.45f));
            UIB.Place(stBg.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(43, 12), new Vector2(284, 5));
            stamFill = UIB.Img(stBg.rectTransform, "Fill", new Color(0.85f, 0.8f, 0.65f, 0.8f));
            UIB.Stretch(stamFill.rectTransform); stamFill.rectTransform.pivot = new Vector2(0, 0.5f);
            medText = UIB.Txt(hp, "Med", "", 20, new Color(0.9f, 0.87f, 0.8f), TextAnchor.LowerLeft);
            UIB.Place(medText.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(42, 44), new Vector2(300, 30));
            // hunger: a thin bar under the stamina line and its state (hidden with hunger off)
            hungerRow = UIB.Place(UIB.Rect(hp, "Hunger"), new Vector2(0, 0), new Vector2(0, 0), new Vector2(43, -20), new Vector2(300, 18));
            var hgBg = UIB.Img(hungerRow, "Bg", new Color(0, 0, 0, 0.45f));
            UIB.Place(hgBg.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 6), new Vector2(150, 6));
            hungerFill = UIB.Img(hgBg.rectTransform, "Fill", new Color(0.62f, 0.72f, 0.45f, 0.9f));
            UIB.Stretch(hungerFill.rectTransform); hungerFill.rectTransform.pivot = new Vector2(0, 0.5f);
            hungerText = UIB.Txt(hungerRow, "State", "", 15, new Color(0.82f, 0.78f, 0.68f), TextAnchor.MiddleLeft);
            UIB.Place(hungerText.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(158, 0), new Vector2(150, 18));

            // ammo (bottom right)
            var am = UIB.Place(UIB.Rect(hud, "Ammo"), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-48, 40), new Vector2(320, 100));
            ammoMag = UIB.Txt(am, "Mag", "8", 58, new Color(0.95f, 0.92f, 0.85f), TextAnchor.LowerRight, FontStyle.Bold);
            UIB.Place(ammoMag.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-110, 20), new Vector2(160, 70));
            ammoRes = UIB.Txt(am, "Res", "/ 16", 30, new Color(0.8f, 0.77f, 0.7f), TextAnchor.LowerLeft);
            UIB.Place(ammoRes.rectTransform, new Vector2(1, 0), new Vector2(0, 0), new Vector2(-104, 28), new Vector2(110, 44));
            weaponText = UIB.Txt(am, "Weapon", "REVÓLVER .45  ·  [R] recarregar", 16, new Color(0.75f, 0.72f, 0.66f), TextAnchor.LowerRight);
            UIB.Place(weaponText.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(400, 24));
            // truck gauges, above the speedometer (only while driving)
            vehText = UIB.Txt(am, "Vehicle", "", 17, new Color(0.85f, 0.81f, 0.72f), TextAnchor.LowerRight);
            UIB.Place(vehText.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 96), new Vector2(420, 24));
            reloadText = UIB.Txt(hud, "Reload", "", 22, UIB.Gold, TextAnchor.MiddleCenter);
            UIB.Place(reloadText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -110), new Vector2(500, 40));

            // objective (top left)
            var obj = UIB.Place(UIB.Rect(hud, "Objective"), new Vector2(0, 1), new Vector2(0, 1), new Vector2(48, -40), new Vector2(620, 120));
            var bar = UIB.Img(obj, "Bar", UIB.Gold);
            UIB.Place(bar.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -2), new Vector2(3, 58));
            objTitle = UIB.Txt(obj, "Title", "", 18, UIB.Gold, TextAnchor.UpperLeft, FontStyle.Bold);
            UIB.Place(objTitle.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, 0), new Vector2(600, 26));
            objText = UIB.Txt(obj, "Text", "", 23, new Color(0.95f, 0.93f, 0.88f), TextAnchor.UpperLeft);
            UIB.Place(objText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -26), new Vector2(600, 80));

            var objective = obj;
            // location + clock (top right)
            locText = UIB.Txt(hud, "Location", "", 26, new Color(0.92f, 0.9f, 0.84f, 0f), TextAnchor.UpperRight, FontStyle.Italic);
            UIB.Place(locText.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-48, -44), new Vector2(700, 40));
            clockText = UIB.Txt(hud, "Clock", "", 20, new Color(0.8f, 0.78f, 0.72f), TextAnchor.UpperRight);
            UIB.Place(clockText.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-48, -88), new Vector2(300, 30));

            // compass (top center)
            var comp = UIB.Place(UIB.Rect(hud, "Compass"), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(640, 34));
            comp.gameObject.AddComponent<RectMask2D>();
            var compBg = UIB.Img(comp, "Bg", new Color(0, 0, 0, 0.35f), UIB.Round); UIB.Stretch(compBg.rectTransform);
            compassStrip = UIB.Stretch(UIB.Rect(comp, "Strip"));
            string[] names = { "N", "NE", "L", "SE", "S", "SO", "O", "NO" };
            for (int i = 0; i < 8; i++)
            {
                var t = UIB.Txt(compassStrip, names[i], names[i], i % 2 == 0 ? 22 : 16, i == 0 ? UIB.Gold : new Color(0.9f, 0.88f, 0.82f), TextAnchor.MiddleCenter, i % 2 == 0 ? FontStyle.Bold : FontStyle.Normal);
                UIB.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(50, 34));
                compassItems.Add((t.rectTransform, i * 45f));
            }
            for (int i = 0; i < 24; i++)
            {
                if (i % 3 == 0) continue;
                var tick = UIB.Img(compassStrip, "Tick", new Color(1, 1, 1, 0.35f));
                UIB.Place(tick.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2, 8));
                compassItems.Add((tick.rectTransform, i * 15f));
            }
            var cm = UIB.Img(compassStrip, "ObjMarker", UIB.Gold);
            compassMarker = UIB.Place(cm.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(10, 10));
            compassMarker.localRotation = Quaternion.Euler(0, 0, 45);
            var center = UIB.Img(comp, "Center", new Color(1, 1, 1, 0.8f));
            UIB.Place(center.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(2, 10));

            // world marker
            marker = UIB.Place(UIB.Rect(hud, "Marker"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30));
            markerGroup = marker.gameObject.AddComponent<CanvasGroup>();
            var dia = UIB.Img(marker, "Diamond", new Color(UIB.Gold.r, UIB.Gold.g, UIB.Gold.b, 0.9f));
            UIB.Place(dia.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16, 16));
            dia.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            var diaIn = UIB.Img(dia.rectTransform, "In", new Color(0.1f, 0.08f, 0.05f, 0.9f));
            UIB.Place(diaIn.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(7, 7));
            markerDist = UIB.Txt(marker, "Dist", "", 18, new Color(0.95f, 0.92f, 0.85f), TextAnchor.UpperCenter);
            UIB.Place(markerDist.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(120, 24));

            BuildSecondary(objective);

            // crosshair
            var ch = UIB.Place(UIB.Rect(hud, "Crosshair"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80, 80));
            crossGroup = ch.gameObject.AddComponent<CanvasGroup>();
            crossDot = UIB.Img(ch, "Dot", new Color(1, 1, 1, 0.85f), UIB.Round);
            UIB.Place(crossDot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4, 4));
            for (int i = 0; i < 4; i++)
            {
                var l = UIB.Img(ch, "Line", new Color(1, 1, 1, 0.8f));
                bool vertical = i < 2;
                crossLines[i] = UIB.Place(l.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, vertical ? new Vector2(2, 9) : new Vector2(9, 2));
                l.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.6f);
            }
            var hm = UIB.Place(UIB.Rect(hud, "HitMarker"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40, 40));
            hitGroup = hm.gameObject.AddComponent<CanvasGroup>(); hitGroup.alpha = 0f;
            for (int i = 0; i < 4; i++)
            {
                hitLines[i] = UIB.Img(hm, "L", Color.white);
                float a = 45f + i * 90f;
                Vector2 dir = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                UIB.Place(hitLines[i].rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), dir * 11f, new Vector2(10, 2.5f));
                hitLines[i].rectTransform.localRotation = Quaternion.Euler(0, 0, a);
            }

            // interaction prompt
            var pr = UIB.Place(UIB.Rect(hud, "Prompt"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -70), new Vector2(700, 40));
            promptGroup = pr.gameObject.AddComponent<CanvasGroup>(); promptGroup.alpha = 0f;
            promptText = UIB.Txt(pr, "Text", "", 24, new Color(0.96f, 0.94f, 0.88f), TextAnchor.MiddleCenter);
            UIB.Stretch(promptText.rectTransform);

            // notifications (right)
            for (int i = 0; i < 5; i++)
            {
                var n = UIB.Txt(hud, "Note" + i, "", 21, new Color(0.95f, 0.92f, 0.84f, 0f), TextAnchor.MiddleRight);
                UIB.Place(n.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-48, 120 - i * 34), new Vector2(700, 32));
                notes.Add((n, -100f));
            }

            // thought subtitle
            var th = UIB.Place(UIB.Rect(hud, "Thought"), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 190), new Vector2(1200, 90));
            thoughtGroup = th.gameObject.AddComponent<CanvasGroup>(); thoughtGroup.alpha = 0f;
            var thBg = UIB.Img(th, "Bg", new Color(0, 0, 0, 0.45f), UIB.Round); UIB.Stretch(thBg.rectTransform, 120, 12, 120, 12);
            thoughtText = UIB.Txt(th, "Text", "", 25, new Color(0.95f, 0.93f, 0.86f), TextAnchor.MiddleCenter, FontStyle.Italic);
            UIB.Stretch(thoughtText.rectTransform, 150, 10, 150, 10);

            // banner
            var bn = UIB.Place(UIB.Rect(hud, "Banner"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 250), new Vector2(1400, 200));
            bannerGroup = bn.gameObject.AddComponent<CanvasGroup>(); bannerGroup.alpha = 0f;
            var bnBg = UIB.Img(bn, "Bg", new Color(1, 1, 1, 0.9f), UIB.Soft); UIB.Stretch(bnBg.rectTransform, 100, -20, 100, -20); bnBg.color = new Color(0, 0, 0, 0.6f);
            bannerTop = UIB.Txt(bn, "Top", "", 22, UIB.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIB.Place(bannerTop.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(1200, 30));
            bannerTitle = UIB.Txt(bn, "Title", "", 54, new Color(0.96f, 0.93f, 0.86f), TextAnchor.MiddleCenter, FontStyle.Bold);
            UIB.Place(bannerTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -42), new Vector2(1300, 70));
            bannerSub = UIB.Txt(bn, "Sub", "", 24, new Color(0.88f, 0.85f, 0.78f), TextAnchor.UpperCenter, FontStyle.Italic);
            UIB.Place(bannerSub.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -118), new Vector2(1100, 80));

            // boss bar
            var bb = UIB.Place(UIB.Rect(hud, "Boss"), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -80), new Vector2(760, 50));
            bossGroup = bb.gameObject.AddComponent<CanvasGroup>(); bossGroup.alpha = 0f;
            bossName = UIB.Txt(bb, "Name", "", 22, new Color(0.9f, 0.35f, 0.25f), TextAnchor.UpperCenter, FontStyle.Bold);
            UIB.Place(bossName.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(760, 28));
            var bbg = UIB.Img(bb, "Bg", new Color(0, 0, 0, 0.6f));
            UIB.Place(bbg.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(760, 12));
            bossFill = UIB.Img(bbg.rectTransform, "Fill", new Color(0.6f, 0.08f, 0.04f));
            UIB.Stretch(bossFill.rectTransform, 2, 2, 2, 2); bossFill.rectTransform.pivot = new Vector2(0, 0.5f);
        }

        public void ShowHUD(bool v)
        {
            hud.gameObject.SetActive(v);
            hudGroup.alpha = v ? 1f : 0f;
            if (v) ObjectiveChanged();
        }

        public void ObjectiveChanged()
        {
            var mm = MissionManager.I;
            if (mm == null || objTitle == null) return;
            objTitle.text = mm.ObjectiveTitle.ToUpperInvariant();
            objText.text = mm.ObjectiveText;
        }

        /// <summary>While a save is being loaded: notifications, thoughts and banners are swallowed.</summary>
        public bool Muted;
        Text savedText; float savedT = -10f;

        /// <summary>Small "saved" line in the bottom-right corner (does not interrupt anything).</summary>
        public void SavedIndicator(string msg)
        {
            if (savedText == null && hud != null)
            {
                savedText = UIB.Txt(hud, "Saved", "", 18, new Color(0.86f, 0.74f, 0.45f), TextAnchor.LowerRight, FontStyle.Italic);
                UIB.Place(savedText.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-48, 150), new Vector2(420, 28));
            }
            if (savedText == null) return;
            savedText.text = "◆ " + msg;
            savedT = Time.unscaledTime;
        }

        public void Notify(string msg)
        {
            if (Muted || notes.Count == 0) return;
            // shift down
            for (int i = notes.Count - 1; i > 0; i--)
            {
                notes[i].t.text = notes[i - 1].t.text;
                notes[i] = (notes[i].t, notes[i - 1].time);
            }
            notes[0].t.text = msg;
            notes[0] = (notes[0].t, Time.unscaledTime);
            AudioManager.UI(SoundBank.I?.UINotify, 0.35f);
        }

        public void Thought(string text, float dur = 4f)
        {
            if (Muted) return;
            thoughtText.text = text;
            VoiceDirector.Thought(text);
            thoughtT = Time.unscaledTime + Mathf.Max(dur, 1.5f + text.Length * 0.045f);
        }

        public void Banner(string top, string title, string sub)
        {
            if (Muted) return;
            bannerTop.text = top; bannerTitle.text = title; bannerSub.text = sub;
            bannerT = Time.unscaledTime;
        }

        public void DamageFlash(float amount, Vector3 from)
        {
            damageA = Mathf.Clamp01(damageA + 0.25f + amount * 0.6f);
            PostFX.I?.Hurt(0.3f + amount * 0.5f);
            if (from != Vector3.zero) { dmgFrom = from; dmgArrowT = 1.2f; }
        }

        public void HitMarker(bool head)
        {
            hitT = 1f;
            foreach (var l in hitLines) l.color = head ? new Color(1f, 0.25f, 0.15f) : Color.white;
            AudioManager.UI(SoundBank.I?.UIClick, head ? 0.35f : 0.2f, head ? 1.6f : 2.2f);
        }

        public void ShowBoss(EnemyBase b, string name) { boss = b; bossName.text = name; }

        public void Fade(float target, float duration)
        {
            if (fadeCo != null) StopCoroutine(fadeCo);
            fadeCo = StartCoroutine(FadeCo(target, duration));
        }

        IEnumerator FadeCo(float target, float dur)
        {
            fade.transform.SetAsLastSibling();
            float start = fade.color.a, t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / Mathf.Max(0.01f, dur);
                fade.color = new Color(0, 0, 0, Mathf.Lerp(start, target, t));
                yield return null;
            }
            fade.raycastTarget = target > 0.5f;
        }

        void UpdateHunger(float t)
        {
            if (hungerRow == null) return;
            bool on = Needs.Mode != HungerMode.Off;
            if (hungerRow.gameObject.activeSelf != on) hungerRow.gameObject.SetActive(on);
            if (!on) return;
            int st = Needs.State;
            hungerFill.rectTransform.localScale = new Vector3(Mathf.Clamp01(Needs.Satiety / 100f), 1, 1);
            Color c = st == 2 ? Color.Lerp(new Color(0.75f, 0.22f, 0.14f), new Color(1f, 0.42f, 0.3f), 0.5f + 0.5f * Mathf.Sin(t * 5f))
                    : st == 1 ? new Color(0.88f, 0.62f, 0.25f, 0.95f) : new Color(0.62f, 0.72f, 0.45f, 0.9f);
            hungerFill.color = c;
            string label = st == 2 ? "<color=#ff7a5c>FAMINTO</color>" : st == 1 ? "<color=#e0a050>COM FOME</color>" : "ALIMENTADO";
            label += "  <color=#7d776c>[G]</color>";
            if (hungerText.text != label) hungerText.text = label;
        }

        /// <summary>Tests: what the hunger row shows (empty when hidden).</summary>
        public string HungerHud => hungerRow != null && hungerRow.gameObject.activeSelf ? hungerText.text : "";

        void Update()
        {
            UpdateScreens();
            UpdateFps();
            if (!hud.gameObject.activeSelf) return;
            var p = PlayerController.I;
            if (p == null) return;
            float t = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            var gm = GameManager.I;
            bool overlay = gm != null && gm.OverlayOpen;
            hudGroup.alpha = Mathf.MoveTowards(hudGroup.alpha, overlay || (gm != null && gm.State == GameState.Paused) ? 0.15f : 1f, dt * 4f);

            // health
            float hp01 = Mathf.Clamp01(p.health / p.maxHealth);
            hpFill.rectTransform.localScale = new Vector3(hp01, 1, 1);
            hpTrailV = hpTrailV > hp01 ? Mathf.MoveTowards(hpTrailV, hp01, dt * 0.35f) : hp01;
            hpTrail.rectTransform.localScale = new Vector3(hpTrailV, 1, 1);
            hpFill.color = hp01 < 0.3f ? Color.Lerp(new Color(0.72f, 0.12f, 0.08f), new Color(1f, 0.3f, 0.2f), 0.5f + 0.5f * Mathf.Sin(t * 8f)) : new Color(0.72f, 0.12f, 0.08f);
            stamFill.rectTransform.localScale = new Vector3(Mathf.Clamp01(p.stamina), 1, 1);
            stamFill.transform.parent.gameObject.SetActive(p.stamina < 0.99f);
            UpdateHunger(t);
            medText.text = "KIT MÉDICO ×" + p.Inv.Medkits + "  <color=#9a9284>[H]</color>   <color=#c9b27a>$" + Economy.Money + "</color>";

            // ammo
            var gun = p.Weapons != null ? p.Weapons.Current : null;
            if (p.InVehicle)
            {
                var v = p.InVehicleRef;
                ammoMag.text = Mathf.RoundToInt(v.SpeedKmh).ToString();
                ammoMag.color = new Color(0.95f, 0.92f, 0.85f);
                ammoRes.text = "km/h";
                weaponText.text = "[E] sair  [F] faróis  [V] câmera" + (DayNight.I != null && SleepSystem.IsSleepTime(DayNight.I.hour) ? "  [Z] dormir" : "");
                string fc = v.Fuel < 15f ? "#e07050" : "#d9d0bd", cc = v.Condition < 25f ? "#e07050" : v.Condition < 60f ? "#e0a060" : "#d9d0bd";
                vehText.text = "COMBUSTÍVEL <color=" + fc + ">" + Mathf.CeilToInt(v.Fuel) + "%</color>   ·   ESTADO <color=" + cc + ">" + Mathf.CeilToInt(v.Condition) + "%</color>";
                reloadText.text = v.Fuel <= 0f ? "TANQUE VAZIO" : v.Condition <= 0f ? "MOTOR FUNDIDO — CHAME O MECÂNICO" : v.Fuel < 15f ? "COMBUSTÍVEL NA RESERVA" : v.Condition < 25f ? "MOTOR FALHANDO" : "";
            }
            else if (gun != null)
            {
                ammoMag.text = gun.Mag.ToString();
                vehText.text = "";
                ammoMag.color = gun.Mag == 0 ? new Color(0.9f, 0.3f, 0.2f) : new Color(0.95f, 0.92f, 0.85f);
                ammoRes.text = "/ " + gun.Reserve;
                weaponText.text = gun.DisplayName.ToUpperInvariant() + "  ·  [Q] guardar";
                reloadText.text = gun.Reloading ? "RECARREGANDO..." : (gun.Mag == 0 ? (gun.Reserve > 0 ? "[R] RECARREGAR" : "SEM MUNIÇÃO") : (gun.Mag <= Mathf.Max(1, gun.MagSize / 4) && gun.Reserve > 0 ? "[R] recarregar" : ""));
            }
            else
            {
                ammoMag.text = ""; ammoRes.text = ""; vehText.text = "";
                weaponText.text = p.InVehicle ? "" : "DESARMADO  ·  [Q] sacar   [F] lanterna";
                reloadText.text = "";
            }

            // objective text refresh (progress counters change)
            if (Time.frameCount % 10 == 0) ObjectiveChanged();

            // location & clock
            var loc = WorldMap.LocationAt(p.transform.position);
            string ln = loc != null ? loc.display : "";
            if (ln != lastLoc) { lastLoc = ln; if (!string.IsNullOrEmpty(ln)) { locText.text = ln; locShowT = t; } }
            float la = t - locShowT < 5f ? Mathf.Clamp01((t - locShowT) * 2f) * Mathf.Clamp01((5f - (t - locShowT)) * 1.5f) : 0f;
            locText.color = new Color(0.92f, 0.9f, 0.84f, la);
            if (DayNight.I != null) clockText.text = "DIA " + DayNight.I.day + "  ·  " + DayNight.I.ClockText();

            // compass
            float yaw = p.cam != null ? p.cam.transform.eulerAngles.y : p.Yaw;
            foreach (var (rt, bearing) in compassItems)
            {
                float d = Mathf.DeltaAngle(yaw, bearing);
                rt.gameObject.SetActive(Mathf.Abs(d) < 100f);
                rt.anchoredPosition = new Vector2(d / 90f * 300f, rt.anchoredPosition.y);
            }
            Vector3? mp = MissionManager.I != null ? MissionManager.I.MarkerPos : null; if (mp.HasValue) mp = RoadGuide.Next(p.transform.position, mp.Value);
            compassMarker.gameObject.SetActive(mp.HasValue);
            marker.gameObject.SetActive(mp.HasValue && !overlay);
            if (mp.HasValue)
            {
                Vector3 to = mp.Value - p.transform.position;
                float b = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                float d = Mathf.Clamp(Mathf.DeltaAngle(yaw, b), -98f, 98f);
                compassMarker.anchoredPosition = new Vector2(d / 90f * 300f, -10f);
                UpdateMarker(marker, markerDist, markerGroup, p, mp.Value);
            }
            UpdateSecondary(p, yaw, overlay); Tip.Tick(dt);

            // crosshair
            bool aiming = p.IsAiming;
            crossGroup.alpha = Mathf.MoveTowards(crossGroup.alpha, aiming || overlay ? 0f : 1f, dt * 8f);
            var held = p.Weapons != null ? p.Weapons.Current : null;
            float gap = 7f + p.Speed01 * 12f + (held != null && held.Reloading ? 6f : 0f);
            bool showLines = held != null && !p.InVehicle;   // unarmed: just the interaction dot
            foreach (var cl in crossLines) if (cl.gameObject.activeSelf != showLines) cl.gameObject.SetActive(showLines);
            crossLines[0].anchoredPosition = new Vector2(0, gap + 4); crossLines[1].anchoredPosition = new Vector2(0, -gap - 4);
            crossLines[2].anchoredPosition = new Vector2(gap + 4, 0); crossLines[3].anchoredPosition = new Vector2(-gap - 4, 0);
            var focus = p.Focus;
            crossDot.color = focus != null ? UIB.Gold : new Color(1, 1, 1, 0.85f);
            hitT = Mathf.MoveTowards(hitT, 0f, dt * 4f);
            hitGroup.alpha = hitT;
            hitGroup.transform.localScale = Vector3.one * (1f + (1f - hitT) * 0.3f);

            // prompt
            bool showPrompt = focus != null && !overlay && focus.CanInteract;
            if (showPrompt) promptText.text = "<color=#dcb873>[E]</color>  " + focus.Prompt;
            promptGroup.alpha = Mathf.MoveTowards(promptGroup.alpha, showPrompt ? 1f : 0f, dt * 10f);

            // notifications fade
            for (int i = 0; i < notes.Count; i++)
            {
                float age = t - notes[i].time;
                float a = age < 4.5f ? Mathf.Clamp01(age * 5f) * Mathf.Clamp01((4.5f - age) * 1.5f) : 0f;
                var c = notes[i].t.color; c.a = a; notes[i].t.color = c;
            }

            // thought
            thoughtGroup.alpha = Mathf.MoveTowards(thoughtGroup.alpha, t < thoughtT ? 1f : 0f, dt * 3f);
            if (savedText != null) { float st = t - savedT; savedText.color = new Color(0.86f, 0.74f, 0.45f, st < 2.2f ? 1f : Mathf.Clamp01(1f - (st - 2.2f))); }

            // banner
            float ba = t - bannerT;
            bannerGroup.alpha = ba < 5f ? Mathf.Clamp01(ba * 2f) * Mathf.Clamp01((5f - ba) * 1.2f) : 0f;

            // damage
            damageA = Mathf.MoveTowards(damageA, 0f, dt * 0.9f);
            float low = Mathf.Clamp01(1f - p.health / 30f) * (p.IsDead ? 0f : 1f);
            damageVignette.color = new Color(1, 1, 1, Mathf.Max(damageA, low * (0.35f + 0.15f * Mathf.Sin(t * 5f))));
            dmgArrowT = Mathf.MoveTowards(dmgArrowT, 0f, dt);
            if (dmgArrowT > 0f)
            {
                Vector3 to = dmgFrom - p.transform.position;
                float ang = Mathf.DeltaAngle(yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
                dmgArrow.localRotation = Quaternion.Euler(0, 0, -ang);
            }
            dmgArrowImg.color = new Color(0.85f, 0.05f, 0.02f, Mathf.Clamp01(dmgArrowT) * 0.8f);

            // boss
            bool bossAlive = boss != null && boss.IsAlive;
            bossGroup.alpha = Mathf.MoveTowards(bossGroup.alpha, bossAlive ? 1f : 0f, dt * 2f);
            if (bossAlive) bossFill.rectTransform.localScale = new Vector3(Mathf.Clamp01(boss.health / boss.maxHealth), 1, 1);
        }

        void UpdateMarker(RectTransform marker, Text markerDist, CanvasGroup markerGroup, PlayerController p, Vector3 world)
        {
            var cam = p.cam;
            if (cam == null) return;
            Vector3 sp = cam.WorldToScreenPoint(world);
            bool behind = sp.z < 0f;
            if (behind) { sp.x = Screen.width - sp.x; sp.y = Screen.height - sp.y; }
            float m = 60f;
            bool off = behind || sp.x < m || sp.x > Screen.width - m || sp.y < m || sp.y > Screen.height - m;
            if (off)
            {
                Vector2 c = new Vector2(Screen.width, Screen.height) * 0.5f;
                Vector2 d = new Vector2(sp.x, sp.y) - c;
                if (behind && d.sqrMagnitude < 1f) d = Vector2.down;
                float sx = (c.x - m) / Mathf.Max(0.001f, Mathf.Abs(d.x)), sy = (c.y - m) / Mathf.Max(0.001f, Mathf.Abs(d.y));
                d *= Mathf.Min(sx, sy);
                sp = new Vector3(c.x + d.x, c.y + d.y, 0f);
            }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, sp, null, out var local);
            marker.anchoredPosition = local;
            float dist = Vector3.Distance(p.transform.position, world);
            markerDist.text = Mathf.RoundToInt(dist) + " m";
            float near = Mathf.Clamp01((dist - 3f) / 6f);
            markerGroup.alpha = Mathf.Lerp(0.25f, 1f, near);
        }
    }
}
