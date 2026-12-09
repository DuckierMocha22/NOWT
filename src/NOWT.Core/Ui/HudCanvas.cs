using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NOWT
{
    /// <summary>
    /// The one screen-space canvas (1920x1080 reference, as designed) that NOWT draws its HUD on. Each module
    /// gets its own full-screen layer and shows or hides it on its own; layers stack by order (higher on top).
    /// </summary>
    internal static class HudCanvas
    {
        /// <summary>
        /// Keeps the canvas 1080 units tall on screens wider than 16:9 (ultrawide), so cards placed from the top
        /// or bottom fit and the extra width goes to the sides; narrower screens match the width instead.
        /// </summary>
        private sealed class HudAspect : MonoBehaviour
        {
            public CanvasScaler scaler;
            private void Update()
            {
                if (scaler == null || Screen.height <= 0) return;
                float m = Screen.width >= Screen.height * (16f / 9f) - 1f ? 1f : 0f;
                if (scaler.matchWidthOrHeight != m) scaler.matchWidthOrHeight = m;
            }
        }

        public static RectTransform Rect { get; private set; }

        private static readonly List<(int order, RectTransform layer)> layers = new List<(int, RectTransform)>();

        /// <summary>A full-screen layer on the HUD canvas, built on first use. Starts hidden.</summary>
        public static RectTransform Layer(string name, int order)
        {
            if (Rect == null) Build();
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rt = (RectTransform)go.transform;
            rt.SetParent(Rect, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            go.SetActive(false);

            layers.Add((order, rt));
            layers.Sort((a, b) => a.order.CompareTo(b.order));
            for (int i = 0; i < layers.Count; i++)
                if (layers[i].layer != null) layers[i].layer.SetSiblingIndex(i);
            return rt;
        }

        private static void Build()
        {
            var root = new GameObject("NOWT.HUD");
            Object.DontDestroyOnLoad(root);
            root.layer = 5; // UI
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<HudAspect>().scaler = scaler;
            Rect = (RectTransform)root.transform;
        }

        /// <summary>World point → position on the HUD canvas. False if behind the camera.</summary>
        public static bool WorldToCanvas(Camera cam, Vector3 world, out Vector2 local)
        {
            Vector3 sp = cam.WorldToScreenPoint(world);
            local = default;
            if (sp.z <= 0f || Rect == null) return false;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(Rect, sp, null, out local);
        }
    }
}
