using System;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastCounty
{
    /// <summary>Tiny helpers to build uGUI hierarchies from code.</summary>
    public static class UIB
    {
        public static readonly Color Gold = new Color(0.86f, 0.72f, 0.45f);
        public static readonly Color Paper = new Color(0.86f, 0.82f, 0.7f);
        public static readonly Color Ink = new Color(0.16f, 0.12f, 0.09f);
        public static readonly Color Dim = new Color(0f, 0f, 0f, 0.6f);

        static Sprite round, soft, panel;

        /// <summary>A flat card with barely rounded corners.</summary>
        public static Sprite Panel
        {
            get
            {
                if (panel == null)
                {
                    var t = ProceduralTextures.Make(32, (u, v) =>
                    {
                        const float r = 6f; float x = Mathf.Abs(u - 0.5f) * 32f, y = Mathf.Abs(v - 0.5f) * 32f; float dx = Mathf.Max(0f, x - (16f - r)), dy = Mathf.Max(0f, y - (16f - r));
                        return new Color(1, 1, 1, Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy)));
                    }, true, TextureWrapMode.Clamp, "ui_panel");
                    panel = Sprite.Create(t, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(10, 10, 10, 10));
                }
                return panel;
            }
        }

        public static Sprite Round
        {
            get
            {
                if (round == null)
                {
                    var t = ProceduralTextures.Make(64, (u, v) =>
                    {
                        float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
                        return new Color(1, 1, 1, Mathf.Clamp01((1f - d) * 16f));
                    }, true, TextureWrapMode.Clamp, "ui_round");
                    round = Sprite.Create(t, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(24, 24, 24, 24));
                }
                return round;
            }
        }

        public static Sprite Soft
        {
            get
            {
                if (soft == null)
                {
                    var t = ProceduralTextures.Make(128, (u, v) =>
                    {
                        float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
                        float a = Mathf.Clamp01(1f - d); a = a * a * (3f - 2f * a);
                        return new Color(1, 1, 1, a);
                    }, true, TextureWrapMode.Clamp, "ui_soft");
                    soft = Sprite.Create(t, new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f));
                }
                return soft;
            }
        }

        public static Sprite Vignette(Color c)
        {
            var t = ProceduralTextures.Make(256, (u, v) =>
            {
                float dx = (u - 0.5f) * 2f, dy = (v - 0.5f) * 2f;
                float d = Mathf.Sqrt(dx * dx * 0.8f + dy * dy * 0.8f);
                float a = Mathf.Clamp01((d - 0.45f) / 0.65f);
                return new Color(c.r, c.g, c.b, a * a);
            }, false, TextureWrapMode.Clamp, "ui_vignette");
            return Sprite.Create(t, new Rect(0, 0, 256, 256), new Vector2(0.5f, 0.5f));
        }

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Anchor at a point (0..1), pivot, position and size.</summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(RectTransform rt, float l = 0, float b = 0, float r = 0, float t = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
            return rt;
        }

        public static Image Img(Transform parent, string name, Color c, Sprite s = null)
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = c; img.sprite = s; img.raycastTarget = false;
            if (s != null && s.border != Vector4.zero) img.type = Image.Type.Sliced;
            return img;
        }

        public static Text Txt(Transform parent, string name, string text, int size, Color c, TextAnchor align = TextAnchor.UpperLeft, FontStyle style = FontStyle.Normal, bool shadow = true)
        {
            var rt = Rect(parent, name);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Props.Font; t.text = text; t.fontSize = size; t.color = c; t.alignment = align; t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.supportRichText = true;
            if (shadow)
            {
                var sh = rt.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0, 0, 0, 0.75f); sh.effectDistance = new Vector2(1.5f, -1.5f);
            }
            return t;
        }

        public static Button Btn(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, Action onClick, int fontSize = 26)
        {
            var rt = Place(Rect(parent, "Btn_" + label), anchor, new Vector2(0.5f, 0.5f), pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Round; img.type = Image.Type.Sliced;
            img.color = Color.white;
            var b = rt.gameObject.AddComponent<Button>();
            var cb = b.colors;
            cb.normalColor = new Color(0.08f, 0.07f, 0.06f, 0.82f);
            cb.highlightedColor = new Color(0.45f, 0.32f, 0.16f, 0.95f);
            cb.pressedColor = new Color(0.6f, 0.42f, 0.2f, 1f);
            cb.selectedColor = cb.normalColor;
            cb.fadeDuration = 0.08f;
            b.colors = cb;
            b.targetGraphic = img;
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            var t = Txt(rt, "Label", label, fontSize, new Color(0.93f, 0.9f, 0.82f), TextAnchor.MiddleCenter);
            Stretch(t.rectTransform);
            b.onClick.AddListener(() => { AudioManager.UI(SoundBank.I?.UIClick, 0.6f); onClick?.Invoke(); });
            return b;
        }

        public static void SetLabel(Button b, string s) { var t = b.GetComponentInChildren<Text>(); if (t != null) t.text = s; }

        public static Slider MakeSlider(Transform parent, string label, Vector2 anchor, Vector2 pos, float min, float max, float val, Action<float> onChange)
        {
            var root = Place(Rect(parent, "Slider_" + label), anchor, new Vector2(0.5f, 0.5f), pos, new Vector2(620, 44));
            var lt = Txt(root, "Label", label, 24, new Color(0.9f, 0.87f, 0.8f), TextAnchor.MiddleLeft);
            Place(lt.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(260, 44));
            var srt = Place(Rect(root, "Slider"), new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(340, 28));
            var s = srt.gameObject.AddComponent<Slider>();
            var bg = Img(srt, "Background", new Color(0.15f, 0.13f, 0.11f, 0.9f), Round);
            Stretch(bg.rectTransform, 0, 8, 0, 8);
            var fillArea = Stretch(Rect(srt, "Fill Area"), 6, 8, 6, 8);
            var fill = Img(fillArea, "Fill", Gold, Round);
            fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(0, 1); fill.rectTransform.sizeDelta = new Vector2(0, 0);
            var handleArea = Stretch(Rect(srt, "Handle Slide Area"), 10, 0, 10, 0);
            var handle = Img(handleArea, "Handle", new Color(0.95f, 0.9f, 0.8f), Round);
            handle.raycastTarget = true;
            handle.rectTransform.sizeDelta = new Vector2(24, 0);
            s.fillRect = fill.rectTransform; s.handleRect = handle.rectTransform; s.targetGraphic = handle;
            s.direction = Slider.Direction.LeftToRight;
            s.minValue = min; s.maxValue = max; s.value = val;
            var nav = s.navigation; nav.mode = Navigation.Mode.None; s.navigation = nav;
            bg.raycastTarget = true;
            s.onValueChanged.AddListener(v => onChange?.Invoke(v));
            return s;
        }

        public static CanvasGroup Group(RectTransform rt, bool visible)
        {
            var g = rt.gameObject.AddComponent<CanvasGroup>();
            g.alpha = visible ? 1f : 0f; g.blocksRaycasts = visible; g.interactable = visible;
            rt.gameObject.SetActive(visible);
            return g;
        }
    }
}
