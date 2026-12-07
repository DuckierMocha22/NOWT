using System;
using HarmonyLib;
using Rewired;
using UnityEngine;

namespace NOWT.MouseFlight
{
    /// <summary>
    /// Wheel throttle: mouse wheel moves it in fixed steps between 0 and 100%, where
    /// 100% is the most thrust without afterburner. Holding the afterburner key (Shift) lights it.
    ///
    /// In the game, throttle 0..1 drives the engine, and each afterburner fades in between its own
    /// throttleStart and throttleEnd (JetNozzle.Afterburner). So "100%" here = just below the
    /// lowest throttleStart on the aircraft, and the afterburner key sends throttle 1.0.
    /// </summary>
    internal static class WheelThrottle
    {
        public static float Percent { get; private set; }
        public static bool AfterburnerOn { get; private set; }
        public static bool HasAfterburner { get; private set; }

        private static Aircraft current;
        private static float lastGameThrottle = -1f;
        private static int lastAppliedFrame = -100;
        private static int pendingNotches;
        private static float wheelRemainder;
        private static bool wheelSeen;

        /// <summary>True while the wheel is the throttle (so the game's wheel zoom is blocked).</summary>
        public static bool IsLive => Time.frameCount - lastAppliedFrame < 10;

        public static bool AppliesTo(Aircraft ac)
        {
            var cfg = Plugin.Cfg;
            if (!cfg.WheelThrottle.Value || !Plugin.AllowedHere() || ac == null) return false;
            if (!GameManager.IsLocalAircraft(ac)) return false;
            // Helicopters: the game's collective is the same throttle input (0..1, already
            // un-inverted by the game), and they have no afterburner, so the wheel just steps it.
            // In auto-hover the game reads it as a climb/descend command around its hover point.
            return true;
        }

        /// <summary>Collect wheel notches. Called from the game's own throttle code (runs in Update).</summary>
        public static void ReadWheel()
        {
            if (Cursor.visible || !GameManager.flightControlsEnabled || DynamicMap.mapMaximized) return;
            wheelRemainder += Input.mouseScrollDelta.y;
            int notches = (int)wheelRemainder; // truncates toward zero; smooth-scroll mice add up
            wheelRemainder -= notches;
            pendingNotches += notches;
        }

        public static void Apply(Aircraft ac, ControlInputs inputs)
        {
            var cfg = Plugin.Cfg;
            float abStart = ThrottleInfo.AfterburnerStart(ac);
            HasAfterburner = abStart < 1f;
            float dryMax = HasAfterburner ? Mathf.Max(abStart - 0.01f, 0.05f) : 1f;

            if (ac != current)
            {
                current = ac;
                Percent = Mathf.Clamp(inputs.throttle / dryMax * 100f, 0f, 100f);
                lastGameThrottle = inputs.throttle;
                pendingNotches = 0;
            }

            // The game's own throttle keys/axis still work: if they moved the throttle, follow them.
            if (Mathf.Abs(inputs.throttle - lastGameThrottle) > 0.0005f)
                Percent = Mathf.Clamp(inputs.throttle / dryMax * 100f, 0f, 100f);
            lastGameThrottle = inputs.throttle;

            if (pendingNotches != 0)
            {
                if (!wheelSeen) { wheelSeen = true; Plugin.Log.LogInfo("Throttle: mouse wheel input received."); }
                Percent = Mathf.Clamp(Percent + pendingNotches * cfg.ThrottleStep.Value, 0f, 100f);
                pendingNotches = 0;
            }

            AfterburnerOn = HasAfterburner && GameManager.flightControlsEnabled && Input.GetKey(cfg.AfterburnerKey.Value);
            inputs.throttle = AfterburnerOn ? 1f : Percent / 100f * dryMax;
            lastAppliedFrame = Time.frameCount;
            ThrottleInfo.ReportWheel(Percent / 100f, AfterburnerOn); // what NOWT-UI's throttle bar shows
        }

        // --- On-screen readout ---

        private static GUIStyle style;

        public static void Draw()
        {
            if (Event.current.type != EventType.Repaint || !IsLive || !Plugin.Cfg.ShowThrottleReadout.Value || Cursor.visible || UiPlusCompat.OwnsHud) return;
            if (style == null)
                style = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            string text = AfterburnerOn ? "THR  AB" : $"THR  {Mathf.RoundToInt(Percent)}%";
            style.normal.textColor = AfterburnerOn ? new Color(1f, 0.55f, 0.1f) : new Color(0.75f, 1f, 0.75f);
            GUI.Label(new Rect(Screen.width * 0.5f - 260f, Screen.height - 120f, 160f, 30f), text, style);
        }
    }

    [HarmonyPatch(typeof(PilotPlayerState), "PlayerThrottleAxis1Controls")]
    internal static class ThrottlePatch
    {
        private static readonly AccessTools.FieldRef<PilotBaseState, ControlInputs> InputsRef =
            AccessTools.FieldRefAccess<PilotBaseState, ControlInputs>("controlInputs");
        private static readonly AccessTools.FieldRef<PilotBaseState, Pilot> PilotRef =
            AccessTools.FieldRefAccess<PilotBaseState, Pilot>("pilot");

        private static int lastWheelFrame = -1;

        private static void Postfix(PilotPlayerState __instance)
        {
            Aircraft ac = PilotRef(__instance)?.aircraft;
            if (!WheelThrottle.AppliesTo(ac)) return;
            ControlInputs inputs = InputsRef(__instance);
            if (inputs == null) return;
            if (Time.frameCount != lastWheelFrame) // once per frame, even if the game calls this twice
            {
                lastWheelFrame = Time.frameCount;
                WheelThrottle.ReadWheel();
            }
            WheelThrottle.Apply(ac, inputs);
        }
    }

    /// <summary>
    /// While the wheel is the throttle, the game's wheel zoom ("Zoom View") reads as zero, except
    /// with the big map open, where the wheel zooms the map (the throttle ignores it there).
    /// </summary>
    [HarmonyPatch(typeof(Player), nameof(Player.GetAxis), new[] { typeof(string) })]
    internal static class BlockWheelZoomPatch
    {
        private static void Postfix(string actionName, ref float __result)
        {
            if (__result != 0f && actionName == "Zoom View" && WheelThrottle.IsLive && !DynamicMap.mapMaximized) __result = 0f;
        }
    }
}
