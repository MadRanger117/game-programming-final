using System;
using UnityEngine;
using UnityEngine.UI;

namespace ZombieEscape
{
    /// <summary>Helpers for building uGUI in code (no prefabs needed).</summary>
    public static class UIF
    {
        static Font font;
        public static Font Font => font != null ? font : (font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        public static readonly Color Panel = new Color(0.035f, 0.035f, 0.045f, 0.92f);
        public static readonly Color Accent = new Color(0.95f, 0.72f, 0.42f);
        public static readonly Color Danger = new Color(0.9f, 0.18f, 0.14f);
        public static readonly Color TextCol = new Color(0.92f, 0.9f, 0.86f);
        public static readonly Color Muted = new Color(0.65f, 0.63f, 0.6f);
        public static readonly Color PaperCol = new Color(0.93f, 0.9f, 0.82f);
        public static readonly Color Ink = new Color(0.13f, 0.11f, 0.1f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { font = null; }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(RectTransform r, float l = 0, float b = 0, float rr = 0, float t = 0)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(l, b);
            r.offsetMax = new Vector2(-rr, -t);
            return r;
        }

        public static RectTransform Place(RectTransform r, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = pivot;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            return r;
        }

        public static Image Img(Transform parent, string name, Color c, bool raycast = false)
        {
            var r = Rect(name, parent);
            var i = r.gameObject.AddComponent<Image>();
            i.color = c;
            i.raycastTarget = raycast;
            return i;
        }

        public static Text Txt(Transform parent, string name, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter, FontStyle st = FontStyle.Normal)
        {
            var r = Rect(name, parent);
            var t = r.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = s;
            t.fontSize = size;
            t.color = c;
            t.alignment = a;
            t.fontStyle = st;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.lineSpacing = 1.1f;
            return t;
        }

        public static Text Shadowed(Text t, float alpha = 0.8f)
        {
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0, 0, 0, alpha);
            s.effectDistance = new Vector2(2, -2);
            return t;
        }

        public static Button Btn(Transform parent, string label, Action onClick, Vector2 pos, Vector2? size = null)
        {
            var sz = size ?? new Vector2(380, 62);
            var img = Img(parent, "Button_" + label, new Color(0.1f, 0.1f, 0.12f, 0.95f), true);
            Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, sz);
            var outline = img.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(Accent.r, Accent.g, Accent.b, 0.35f);
            outline.effectDistance = new Vector2(1, -1);
            var b = img.gameObject.AddComponent<Button>();
            var cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.6f, 1.25f, 0.9f);
            cb.pressedColor = new Color(0.7f, 0.6f, 0.5f);
            cb.selectedColor = Color.white;
            cb.colorMultiplier = 1.5f;
            b.colors = cb;
            b.targetGraphic = img;
            var t = Txt(img.transform, "Label", label, 28, TextCol);
            Stretch(t.rectTransform);
            b.onClick.AddListener(() => { AudioManager.Play2D(Sfx.UiClick, 0.6f); onClick(); });
            return b;
        }

        public static Slider Sld(Transform parent, string label, float min, float max, float val, Func<float, string> fmt, Action<float> onChange, Vector2 pos)
        {
            var row = Rect("Row_" + label, parent);
            Place(row, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(760, 56));
            var lt = Txt(row, "Label", label, 26, TextCol, TextAnchor.MiddleLeft);
            Place(lt.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(280, 56));
            var vt = Txt(row, "Value", fmt(val), 24, Accent, TextAnchor.MiddleRight);
            Place(vt.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(100, 56));

            var sr = Rect("Slider", row);
            Place(sr, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(290, 0), new Vector2(350, 18));
            var bg = Img(sr, "Background", new Color(0.2f, 0.2f, 0.22f), true);
            Stretch(bg.rectTransform);
            var fillArea = Rect("Fill Area", sr);
            Stretch(fillArea);
            var fill = Img(fillArea, "Fill", Accent);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0, 1);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            var handleArea = Rect("Handle Slide Area", sr);
            Stretch(handleArea, 10, 0, 10, 0);
            var handle = Img(handleArea, "Handle", Color.white, true);
            handle.rectTransform.sizeDelta = new Vector2(20, 16);

            var s = sr.gameObject.AddComponent<Slider>();
            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            s.direction = Slider.Direction.LeftToRight;
            s.minValue = min;
            s.maxValue = max;
            s.value = val;
            s.onValueChanged.AddListener(v => { vt.text = fmt(v); onChange(v); });
            return s;
        }
    }
}
