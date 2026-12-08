using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace NOWT.UI
{
    /// <summary>
    /// The game's turret safety icon (TurretAutoIndicator: shown while turrets are on hold fire, hidden once
    /// they engage at will) redrawn in NOWT's style: the same shape, a ring with a thin cross and a thick
    /// slash from bottom-left to top-right, in white with a faint dark outline and smooth edges, like the
    /// crosshair. The game keeps its position and its on/off logic; only the picture changes.
    /// </summary>
    internal static class TurretSafetyIcon
    {
        private const float S = 64f;                       // baked in a 64x64 box; the Image stretches it
        private const float Ring = 25f, RingW = 4.5f, CrossW = 2.2f, SlashW = 5.5f;
        private static Sprite sprite;

        public static Sprite Sprite
        {
            get
            {
                if (sprite != null) return sprite;
                float d = Ring * 0.7071f;
                sprite = SpriteBaker.Bake(2f, -S / 2, -S / 2, S, S, (x, y) =>
                {
                    float r = Mathf.Sqrt(x * x + y * y);
                    float ring = Mathf.Abs(r - Ring) - RingW / 2f;
                    float cross = Mathf.Max(Mathf.Min(Mathf.Abs(x), Mathf.Abs(y)) - CrossW / 2f, r - Ring); // + inside the ring
                    float slash = Segment(x, y, -d, -d, d, d) - SlashW / 2f;
                    return Mathf.Min(ring, Mathf.Min(cross, slash));
                }, 1f, 1.5f, 0.55f);
                return sprite;
            }
        }

        private static float Segment(float px, float py, float ax, float ay, float bx, float by)
        {
            float vx = bx - ax, vy = by - ay, wx = px - ax, wy = py - ay;
            float t = Mathf.Clamp01((wx * vx + wy * vy) / (vx * vx + vy * vy));
            float dx = wx - vx * t, dy = wy - vy * t;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }
    }

    [HarmonyPatch(typeof(TurretAutoIndicator), nameof(TurretAutoIndicator.Initialize))]
    internal static class TurretSafetyIconPatch
    {
        private static readonly AccessTools.FieldRef<TurretAutoIndicator, Image> IconRef =
            AccessTools.FieldRefAccess<TurretAutoIndicator, Image>("safetyIcon");

        private static void Postfix(TurretAutoIndicator __instance)
        {
            try
            {
                if (!Plugin.Cfg.NewHud.Value) return;
                Image img = IconRef(__instance);
                if (img == null) return;
                img.sprite = TurretSafetyIcon.Sprite;
                img.type = Image.Type.Simple;
                img.preserveAspect = true;
                img.color = Color.white;
            }
            catch (System.Exception e) { Plugin.Log.LogWarning($"HUD: couldn't restyle the turret safety icon: {e.Message}"); }
        }
    }
}
