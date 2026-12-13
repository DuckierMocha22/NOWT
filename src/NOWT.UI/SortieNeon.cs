using UnityEngine;
using UnityEngine.UI;

namespace NOWT.UI
{
    /// <summary>
    /// A lit neon tube around a box (hangar board's "neon" look): a coloured outer line, a pale core inside it,
    /// a glow both ways and an optional fill. The box may have its bottom-right and bottom-left corners cut
    /// (hardpoint cards, the TYPE menu, NEXT / back buttons). One mesh, rebuilt only when something changes.
    /// Sizes are in canvas units (twice the board's pixels).
    /// </summary>
    internal class Neon : MaskableGraphic
    {
        public static readonly Color Green = new Color32(0x8F, 0xF0, 0xA4, 255);
        public static readonly Color GreenCore = new Color32(0xE4, 0xFF, 0xEA, 255);
        public static readonly Color Gold = new Color32(0xF2, 0xC1, 0x4E, 255);
        public static readonly Color GoldCore = new Color32(0xFF, 0xF3, 0xD2, 255);
        public static readonly Color Dark = new Color32(0x4A, 0x4D, 0x52, 255);

        private Color tube = Green, core = GreenCore, fill = Color.clear;
        /// <summary>How far every glow reaches, as a share of the first neon version's (tubes and rules).</summary>
        internal const float GlowReach = 0.75f;

        private float cutRX, cutRY, cutLX, cutLY, glow = 1f;

        /// <summary>Puts a neon frame over (or, with behind, under) everything else in parent, filling it.</summary>
        public static Neon Add(Transform parent, bool gold = false, bool behind = false)
        {
            var rt = Ui.Rect("Neon", parent);
            Ui.Fill(rt);
            var n = rt.gameObject.AddComponent<Neon>();
            n.raycastTarget = false;
            n.SetGold(gold);
            if (behind) rt.SetAsFirstSibling();
            return n;
        }

        public void SetGold(bool gold) => SetTube(gold ? Gold : Green, gold ? GoldCore : GreenCore);

        public void SetTube(Color t, Color c, float glowStrength = 1f)
        {
            if (t == tube && c == core && glowStrength == glow) return;
            tube = t; core = c; glow = glowStrength;
            SetVerticesDirty();
        }

        public void SetFill(Color f)
        {
            if (f == fill) return;
            fill = f;
            SetVerticesDirty();
        }

        /// <summary>Cuts: the bottom-right corner (dx along the bottom, dy up the side), and the bottom-left one.</summary>
        public void SetCuts(float rightX, float rightY, float leftX = 0f, float leftY = 0f)
        {
            if (rightX == cutRX && rightY == cutRY && leftX == cutLX && leftY == cutLY) return;
            cutRX = rightX; cutRY = rightY; cutLX = leftX; cutLY = leftY;
            SetVerticesDirty();
        }

        private readonly Vector2[] pts = new Vector2[8];
        private readonly Vector2[] miters = new Vector2[8];
        private int n;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            if (r.width < 1f || r.height < 1f) return;
            BuildShape(r);

            Color a = tube;
            if (fill.a > 0f) Fan(vh, -1f, fill);
            if (glow > 0f) Glow(vh, -1.5f, -1.5f - 9.5f * GlowReach, a, 0.16f * glow);   // inner glow
            Ring(vh, -1.5f, 0f, core, core);                          // pale core
            Ring(vh, 0f, 1.5f, a, a);                                 // the tube
            if (glow > 0f)
            {
                Glow(vh, 1.5f, 1.5f + 7.5f * GlowReach, a, 0.38f * glow);                  // close glow
                Glow(vh, 1.5f, 1.5f + 20.5f * GlowReach, a, 0.10f * glow);                 // wide glow
            }
        }

        private static Color A(Color c, float al) { c.a *= al; return c; }

        /// <summary>A glow from d0 to d1 that fades smoothly (in steps, (1-t)²), not as a flat band.</summary>
        private void Glow(VertexHelper vh, float d0, float d1, Color c, float alpha)
        {
            const int steps = 5;
            for (int k = 0; k < steps; k++)
            {
                float t0 = (float)k / steps, t1 = (float)(k + 1) / steps;
                float f0 = (1f - t0) * (1f - t0), f1 = (1f - t1) * (1f - t1);
                Ring(vh, Mathf.Lerp(d0, d1, t0), Mathf.Lerp(d0, d1, t1), A(c, alpha * f0), A(c, alpha * f1));
            }
        }

        /// <summary>The outline, counter-clockwise (y up), with each corner's miter direction.</summary>
        private void BuildShape(Rect r)
        {
            float w = r.width, h = r.height;
            float rx = Mathf.Min(cutRX, w * 0.9f), ry = Mathf.Min(cutRY, h), lx = Mathf.Min(cutLX, w * 0.9f), ly = Mathf.Min(cutLY, h);
            n = 0;
            Push(new Vector2(r.xMin, r.yMax));
            if (lx > 0f && ly > 0f) { Push(new Vector2(r.xMin, r.yMin + ly)); Push(new Vector2(r.xMin + lx, r.yMin)); }
            else Push(new Vector2(r.xMin, r.yMin));
            if (rx > 0f && ry > 0f) { Push(new Vector2(r.xMax - rx, r.yMin)); Push(new Vector2(r.xMax, r.yMin + ry)); }
            else Push(new Vector2(r.xMax, r.yMin));
            Push(new Vector2(r.xMax, r.yMax));
            // the first point may meet the last (back button cut to the top)
            if (n > 3 && (pts[n - 1] - pts[0]).sqrMagnitude < 0.01f) n--;

            for (int i = 0; i < n; i++)
            {
                Vector2 p0 = pts[(i + n - 1) % n], p1 = pts[i], p2 = pts[(i + 1) % n];
                Vector2 n0 = Normal(p0, p1), n1 = Normal(p1, p2);
                Vector2 m = (n0 + n1) / Mathf.Max(0.2f, 1f + Vector2.Dot(n0, n1));
                if (m.magnitude > 2.2f) m = m.normalized * 2.2f; // sharp corners: keep the glow from spiking
                miters[i] = m;
            }
        }

        private void Push(Vector2 p)
        {
            if (n > 0 && (pts[n - 1] - p).sqrMagnitude < 0.01f) return;
            pts[n++] = p;
        }

        private static Vector2 Normal(Vector2 a, Vector2 b)
        {
            Vector2 d = (b - a).normalized;
            return new Vector2(d.y, -d.x); // outward for a counter-clockwise outline
        }

        private Vector2 At(int i, float d) => pts[i] + miters[i] * d;

        /// <summary>
        /// An outward band with round corners, as a real glow has: each edge pushed out along its own normal, and
        /// at each corner an arc between the two edges' normals (a mitre would end in a spike at sharp corners).
        /// </summary>
        private void RoundRing(VertexHelper vh, float d0, float d1, Color c0, Color c1)
        {
            for (int i = 0; i < n; i++)
            {
                Vector2 a = pts[i], b = pts[(i + 1) % n];
                Vector2 nrm = Normal(a, b);
                Quad(vh, a + nrm * d0, a + nrm * d1, b + nrm * d1, b + nrm * d0, c0, c1);

                // the corner at b: from this edge's normal round to the next edge's
                Vector2 nNext = Normal(b, pts[(i + 2) % n]);
                float a0 = Mathf.Atan2(nrm.y, nrm.x), a1 = Mathf.Atan2(nNext.y, nNext.x);
                float delta = Mathf.DeltaAngle(a0 * Mathf.Rad2Deg, a1 * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(delta) / (Mathf.PI / 16f)));
                for (int k = 0; k < steps; k++)
                {
                    float t0 = a0 + delta * k / steps, t1 = a0 + delta * (k + 1) / steps;
                    Vector2 u0 = new Vector2(Mathf.Cos(t0), Mathf.Sin(t0)), u1 = new Vector2(Mathf.Cos(t1), Mathf.Sin(t1));
                    Quad(vh, b + u0 * d0, b + u0 * d1, b + u1 * d1, b + u1 * d0, c0, c1);
                }
            }
        }

        private static void Quad(VertexHelper vh, Vector2 in0, Vector2 out0, Vector2 out1, Vector2 in1, Color cin, Color cout)
        {
            int s = vh.currentVertCount;
            vh.AddVert(in0, cin, Vector2.zero);
            vh.AddVert(out0, cout, Vector2.zero);
            vh.AddVert(out1, cout, Vector2.zero);
            vh.AddVert(in1, cin, Vector2.zero);
            vh.AddTriangle(s, s + 1, s + 2);
            vh.AddTriangle(s, s + 2, s + 3);
        }

        private void Fan(VertexHelper vh, float d, Color c)
        {
            int start = vh.currentVertCount;
            for (int i = 0; i < n; i++) vh.AddVert(At(i, d), c, Vector2.zero);
            for (int i = 1; i < n - 1; i++) vh.AddTriangle(start, start + i, start + i + 1);
        }

        private void Ring(VertexHelper vh, float d0, float d1, Color c0, Color c1)
        {
            if (d0 >= 0f && d1 >= 0f) { RoundRing(vh, d0, d1, c0, c1); return; }
            int start = vh.currentVertCount;
            for (int i = 0; i < n; i++)
            {
                vh.AddVert(At(i, d0), c0, Vector2.zero);
                vh.AddVert(At(i, d1), c1, Vector2.zero);
            }
            for (int i = 0; i < n; i++)
            {
                int a = start + 2 * i, b = start + 2 * ((i + 1) % n);
                vh.AddTriangle(a, a + 1, b + 1);
                vh.AddTriangle(a, b + 1, b);
            }
        }
    }

    /// <summary>A lit horizontal rule (the board's neon dividers): a green line with a soft glow under or over it.</summary>
    internal class NeonRule : MaskableGraphic
    {
        public bool glowDown = true;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            Color line = Neon.Green, g0 = Neon.Green, g1 = Neon.Green;
            line.a = 0.7f; g0.a = 0.35f; g1.a = 0f;
            float y = glowDown ? r.yMax : r.yMin, s = glowDown ? -1f : 1f;
            Quad(vh, r.xMin, r.xMax, y, y + s * 2f, line, line);
            Quad(vh, r.xMin, r.xMax, y + s * 2f, y + s * (2f + 8f * Neon.GlowReach), g0, g1);
        }

        private static void Quad(VertexHelper vh, float x0, float x1, float ya, float yb, Color ca, Color cb)
        {
            int i = vh.currentVertCount;
            vh.AddVert(new Vector3(x0, ya), ca, Vector2.zero);
            vh.AddVert(new Vector3(x1, ya), ca, Vector2.zero);
            vh.AddVert(new Vector3(x1, yb), cb, Vector2.zero);
            vh.AddVert(new Vector3(x0, yb), cb, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }

        /// <summary>A rule at the top-left corner (x, y) of parent, w wide; the glow spreads 10 units under it (or over).</summary>
        public static NeonRule Add(Transform parent, float x, float y, float w, bool glowDown = true)
        {
            var rt = MenuKit.TL(parent, "Rule", x, glowDown ? y : y - 10f, w, 12f);
            var g = rt.gameObject.AddComponent<NeonRule>();
            g.glowDown = glowDown;
            g.raycastTarget = false;
            return g;
        }
    }

    /// <summary>
    /// The screen's green scanlines (the board's .crt): a line every 6 units, a faint glow in the middle and a
    /// soft band rolling down the screen every 9 s. And the displays' own (.dispcrt): green and dark lines with a
    /// band sweeping left to right every 5 s.
    /// </summary>
    internal static class SortieCrt
    {
        private static Texture2D lines, band, glow, dispLines, sweep;
        private static readonly Color G = Neon.Green;

        private static Texture2D Tex(int w, int h, System.Func<int, int, Color> f, TextureWrapMode wrap)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = wrap, filterMode = w * h <= 3 ? FilterMode.Point : FilterMode.Bilinear };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f(x, y);
            t.SetPixels(px);
            t.Apply();
            Object.DontDestroyOnLoad(t);
            return t;
        }

        /// <summary>
        /// Green at the alpha the board uses. The board blends in sRGB; the game blends in linear space, where a
        /// faint overlay on black comes out several times brighter. So the alpha is turned into the one that gives
        /// the board's brightness on black.
        /// </summary>
        private static Color Gr(float a) { Color c = G; c.a = OnBlack(a, c.g); return c; }

        internal static float OnBlack(float a, float channel)
        {
            if (QualitySettings.activeColorSpace != ColorSpace.Linear || a <= 0f) return a;
            return Mathf.Clamp01(Mathf.GammaToLinearSpace(a * channel) / Mathf.GammaToLinearSpace(channel));
        }

        private static void Make()
        {
            if (lines != null) return;
            lines = Tex(1, 3, (x, y) => y == 2 ? Gr(0.07f) : Color.clear, TextureWrapMode.Repeat);
            dispLines = Tex(1, 3, (x, y) => y == 2 ? Gr(0.08f) : y == 0 ? new Color(0, 0, 0, 0.18f) : Color.clear, TextureWrapMode.Repeat);
            band = Tex(1, 64, (x, y) => Gr(0.07f * (1f - Mathf.Abs(y / 31.5f - 1f))), TextureWrapMode.Clamp);
            sweep = Tex(64, 1, (x, y) => Gr(0.11f * (1f - Mathf.Abs(x / 31.5f - 1f))), TextureWrapMode.Clamp);
            glow = Tex(64, 64, (x, y) =>
            {
                float dx = (x / 63f - 0.5f) * 2f, dy = (y / 63f - 0.55f) * 2f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.4f;
                return Gr(0.07f * Mathf.Clamp01(1f - d));
            }, TextureWrapMode.Clamp);
        }

        private static RawImage Raw(Transform p, string name, Texture t)
        {
            var img = Ui.Rect(name, p).gameObject.AddComponent<RawImage>();
            img.texture = t;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Just the green lines, filling p (the main menu's bands).</summary>
        public static void Lines(Transform p)
        {
            Make();
            RawImage l = Raw(p, "CrtLines", lines);
            Ui.Fill(l.rectTransform);
            l.gameObject.AddComponent<Tiler>().unit = 6f;
        }

        /// <summary>Full-screen lines, glow and rolling band, as children of p (put them right after the black).</summary>
        public static void Screen(Transform p)
        {
            Make();
            RawImage g = Raw(p, "CrtGlow", glow);
            Ui.Fill(g.rectTransform);
            RawImage l = Raw(p, "CrtLines", lines);
            Ui.Fill(l.rectTransform);
            l.gameObject.AddComponent<Tiler>().unit = 6f;
            RawImage b = Raw(p, "CrtBand", band);
            b.rectTransform.anchorMin = new Vector2(0, 1);
            b.rectTransform.anchorMax = new Vector2(1, 1);
            b.rectTransform.pivot = new Vector2(0.5f, 1);
            b.rectTransform.sizeDelta = new Vector2(0, 280f);
            var roll = b.gameObject.AddComponent<Roll>();
            roll.vertical = true;
            roll.period = 9f;
            roll.size = 280f;
        }

        /// <summary>A display's lines and sweeping band, filling p (p should clip: RectMask2D).</summary>
        public static void Display(Transform p)
        {
            Make();
            RawImage l = Raw(p, "DispLines", dispLines);
            Ui.Fill(l.rectTransform);
            l.gameObject.AddComponent<Tiler>().unit = 6f;
            RawImage s = Raw(p, "DispSweep", sweep);
            s.rectTransform.anchorMin = new Vector2(0, 0);
            s.rectTransform.anchorMax = new Vector2(0, 1);
            s.rectTransform.pivot = new Vector2(0, 0.5f);
            s.rectTransform.sizeDelta = new Vector2(240f, 0);
            var roll = s.gameObject.AddComponent<Roll>();
            roll.vertical = false;
            roll.period = 5f;
            roll.size = 240f;
        }

        /// <summary>Repeats a 3-pixel line texture every unit*… so the lines keep their size whatever the box.</summary>
        internal sealed class Tiler : MonoBehaviour
        {
            public float unit = 6f;
            private RawImage img;
            private float lastH = -1f;
            private void Awake() => img = GetComponent<RawImage>();
            private void LateUpdate()
            {
                float h = ((RectTransform)transform).rect.height;
                if (Mathf.Abs(h - lastH) < 0.5f) return;
                lastH = h;
                img.uvRect = new Rect(0, 0, 1, Mathf.Max(1f, h / unit));
            }
        }

        /// <summary>Moves a band across its parent: from just outside the start to past the far edge, then again.</summary>
        internal sealed class Roll : MonoBehaviour
        {
            public bool vertical;
            public float period = 9f, size = 280f;
            private RectTransform rt, parent;
            private void Awake() { rt = (RectTransform)transform; parent = (RectTransform)transform.parent; }
            private void LateUpdate()
            {
                if (parent == null) return;
                float span = vertical ? parent.rect.height : parent.rect.width;
                float t = Time.unscaledTime % period / period;
                // the board's band travels to well past the far edge (a pause off screen) before it comes round
                float pos = Mathf.Lerp(-size, Mathf.Max(span + size, vertical ? span * 1.18f : 2800f), t);
                rt.anchoredPosition = vertical ? new Vector2(0f, -pos) : new Vector2(pos, 0f);
            }
        }
    }
}
