using UnityEngine;
using UnityEngine.UI;

namespace NOWT.UI
{
    /// <summary>
    /// Style C throttle, slim gauge (design 2026-12-04): a 34x277 dark card with an amber-outlined
    /// afterburner box on top and a 12x220 bar below. 2px gaps every 15% cut through the bar (the card
    /// shows through), and a caret on the left points at the current setting.
    /// Top-left at (33, 440) on the 1920x1080 canvas.
    /// </summary>
    internal class ThrottleBar
    {
        private const float BarX = 11, BarTop = 50, BarW = 12, BarH = 220, Gap = 2;
        private static readonly float[] Cuts = { 15, 30, 45, 60, 75, 90 }; // percent

        private readonly Image abFill;
        private readonly RectTransform[] blockFill;
        private readonly float[] blockLo, blockHi; // pixels up from the bar bottom
        private readonly Triangle caret;
        private float lastFill = -1f;
        private bool lastAb;

        public ThrottleBar(Transform parent)
        {
            RectTransform panel = Ui.Image(parent, "Throttle", Ui.CCard).rectTransform;
            Ui.Place(panel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(33, -440), new Vector2(34, 277));

            // Afterburner box: 12x34, 6px down, 1px amber outline.
            RectTransform box = Ui.Place(Ui.Rect("AB", panel), new Vector2(0, 1), new Vector2(0, 1), new Vector2(BarX, -6), new Vector2(BarW, 34));
            abFill = Ui.Image(box, "Fill", Color.clear);
            Ui.Fill(abFill.rectTransform, 1, 1, 1, 1);
            Ui.Border(box, new Color(1f, 0.71f, 0.28f, 0.5f), 1f);

            // Bar: blocks between the cuts, each with a dim track and a white fill that grows from its bottom.
            RectTransform bar = Ui.Place(Ui.Rect("Bar", panel), new Vector2(0, 1), new Vector2(0, 1), new Vector2(BarX, -BarTop), new Vector2(BarW, BarH));
            int n = Cuts.Length + 1;
            blockFill = new RectTransform[n];
            blockLo = new float[n];
            blockHi = new float[n];
            for (int i = 0; i < n; i++)
            {
                float lo = i == 0 ? 0f : Cuts[i - 1] / 100f * BarH + Gap / 2f;
                float hi = i == n - 1 ? BarH : Cuts[i] / 100f * BarH - Gap / 2f;
                blockLo[i] = lo;
                blockHi[i] = hi;
                Image track = Ui.Image(bar, "Track" + i, new Color(1f, 1f, 1f, 0.10f));
                Ui.Place(track.rectTransform, Vector2.zero, Vector2.zero, new Vector2(0, lo), new Vector2(BarW, hi - lo));
                Image fill = Ui.Image(bar, "Fill" + i, Ui.CText);
                blockFill[i] = Ui.Place(fill.rectTransform, Vector2.zero, Vector2.zero, new Vector2(0, lo), new Vector2(BarW, 0));
            }

            // Caret: 7x10 triangle pointing right, left of the bar.
            caret = Ui.Rect("Caret", panel).gameObject.AddComponent<Triangle>();
            caret.raycastTarget = false;
            Ui.Place(caret.rectTransform, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(2, -(BarTop + BarH)), new Vector2(7, 10));
        }

        public void Update(Aircraft ac)
        {
            ThrottleInfo.GetDisplay(ac, out float frac, out bool abOn);
            float fill = (abOn ? 1f : Mathf.Clamp01(frac)) * BarH;
            if (Mathf.Abs(fill - lastFill) < 0.1f && abOn == lastAb) return;
            lastFill = fill;
            lastAb = abOn;

            for (int i = 0; i < blockFill.Length; i++)
            {
                float h = Mathf.Clamp(fill - blockLo[i], 0f, blockHi[i] - blockLo[i]);
                blockFill[i].sizeDelta = new Vector2(BarW, h);
            }
            caret.rectTransform.anchoredPosition = new Vector2(2, -(BarTop + BarH - fill));
            caret.color = abOn ? Ui.Amber : Ui.CText;
            abFill.color = abOn ? Ui.Amber : new Color(1f, 0.71f, 0.28f, 0.10f);
        }

        /// <summary>Solid triangle pointing right, filling its rect.</summary>
        private class Triangle : MaskableGraphic
        {
            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                Rect r = GetPixelAdjustedRect();
                vh.AddVert(new Vector3(r.xMin, r.yMin), color, Vector2.zero);
                vh.AddVert(new Vector3(r.xMin, r.yMax), color, Vector2.zero);
                vh.AddVert(new Vector3(r.xMax, r.center.y), color, Vector2.zero);
                vh.AddTriangle(0, 1, 2);
            }
        }
    }
}
