using UnityEngine;

namespace NOWT.MouseFlight
{
    /// <summary>
    /// Hold-to-zoom (right mouse by default). While held, the view narrows to
    /// show the picture ZoomFactor times bigger, eased in and out, and the mouse slows by the same
    /// amount so the aim point keeps the same feel on screen.
    /// </summary>
    internal static class Zoom
    {
        /// <summary>Current magnification (1 = none), smoothed.</summary>
        public static float Factor { get; private set; } = 1f;

        public static bool Held
        {
            get
            {
                var cfg = Plugin.Cfg;
                return cfg.ZoomEnabled.Value && MouseAim.IsLive && GameManager.flightControlsEnabled
                       && !Cursor.visible && Input.GetKey(cfg.ZoomKey.Value);
            }
        }

        /// <summary>Ease the magnification towards its target. Call once per camera frame.</summary>
        public static void Tick(float dt)
        {
            float target = Held ? Mathf.Max(1f, Plugin.Cfg.ZoomFactor.Value) : 1f;
            Factor = Mathf.Lerp(Factor, target, 1f - Mathf.Exp(-Plugin.Cfg.ZoomSpeed.Value * dt));
            if (Mathf.Abs(Factor - target) < 0.001f) Factor = target;
        }

        public static void Reset() => Factor = 1f;

        /// <summary>The field of view that shows the picture Factor times bigger than fov.</summary>
        public static float Apply(float fov)
        {
            if (Factor <= 1.0001f) return fov;
            float half = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) / Factor;
            return Mathf.Atan(half) * 2f * Mathf.Rad2Deg;
        }
    }
}
