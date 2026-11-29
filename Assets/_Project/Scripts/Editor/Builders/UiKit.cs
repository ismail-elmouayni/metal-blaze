using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MetalSlugX.EditorTools
{
    /// <summary>uGUI construction helpers for the HUD / Systems / Title builders (placeholder look, 640x360 canvas).</summary>
    public static class UiKit
    {
        public static GameObject Canvas(string name, int sortingOrder)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = 5;
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = sortingOrder;
            var s = go.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(640, 360);
            s.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            s.matchWidthOrHeight = 0.5f;
            return go;
        }

        public static RectTransform Rect(GameObject parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(parent.transform, false);
            return (RectTransform)go.transform;
        }

        public static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        public static TextMeshProUGUI Text(GameObject parent, string name, string text, int size, TextAlignmentOptions align, Vector2 anchor, Vector2 pos, Vector2 box)
        {
            var rt = Rect(parent, name);
            Anchor(rt, anchor, anchor, pos, box);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.color = Color.white;
            t.raycastTarget = false;
            return t;
        }

        public static Image Panel(GameObject parent, string name, Color color)
        {
            var rt = Rect(parent, name);
            Stretch(rt);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Button Button(GameObject parent, string name, string label, Vector2 pos)
        {
            var rt = Rect(parent, name);
            Anchor(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(160, 24));
            var img = rt.gameObject.AddComponent<Image>();
            img.color = new Color(0.15f, 0.12f, 0.1f, 0.9f);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var colors = b.colors;
            colors.highlightedColor = new Color(1f, 0.8f, 0.3f);
            colors.selectedColor = new Color(1f, 0.8f, 0.3f);
            b.colors = colors;
            var t = Text(rt.gameObject, "Label", label, 12, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(160, 24));
            Stretch((RectTransform)t.transform);
            return b;
        }

        public static Slider Slider(GameObject parent, string name, Vector2 pos)
        {
            var go = DefaultControls.CreateSlider(new DefaultControls.Resources());
            go.name = name;
            go.layer = 5;
            go.transform.SetParent(parent.transform, false);
            var rt = (RectTransform)go.transform;
            Anchor(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(160, 16));
            var s = go.GetComponent<Slider>();
            s.minValue = 0;
            s.maxValue = 100;
            s.wholeNumbers = true;
            return s;
        }
    }
}
