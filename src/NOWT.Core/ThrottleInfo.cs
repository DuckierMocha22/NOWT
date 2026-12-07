using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace NOWT
{
    /// <summary>
    /// Throttle as the HUD shows it: a fraction of dry (no afterburner) power, and whether the afterburner
    /// is lit. NOWT-MouseFlight's wheel throttle reports its own setting here while it runs; otherwise the
    /// game's throttle input is read against the aircraft's afterburner threshold.
    /// </summary>
    internal static class ThrottleInfo
    {
        private static int wheelFrame = -100;
        private static float wheelDry;
        private static bool wheelAb;

        /// <summary>Called by the wheel throttle each frame it sets the throttle.</summary>
        public static void ReportWheel(float dryFraction, bool afterburner)
        {
            wheelFrame = Time.frameCount;
            wheelDry = dryFraction;
            wheelAb = afterburner;
        }

        /// <summary>True while the wheel throttle has reported recently.</summary>
        public static bool WheelLive => Time.frameCount - wheelFrame < 10;

        public static void GetDisplay(Aircraft ac, out float dryFraction, out bool afterburner)
        {
            if (WheelLive)
            {
                dryFraction = wheelDry;
                afterburner = wheelAb;
                return;
            }
            float thr = ac.GetInputs()?.throttle ?? 0f;
            float abStart = AfterburnerStart(ac);
            if (abStart >= 1f) { dryFraction = thr; afterburner = false; return; }
            afterburner = thr >= abStart;
            dryFraction = Mathf.Clamp01(thr / Mathf.Max(0.01f, abStart - 0.01f));
        }

        // --- Afterburner threshold, read once per aircraft from its JetNozzles ---
        //
        // In the game, throttle 0..1 drives the engine, and each afterburner fades in between its own
        // throttleStart and throttleEnd (JetNozzle.Afterburner). This returns the lowest throttleStart
        // on the aircraft, or 2 when it has no afterburner.

        private static readonly Dictionary<Aircraft, float> abCache = new Dictionary<Aircraft, float>();
        private static System.Reflection.FieldInfo nozzleAbField, abStartField;

        public static float AfterburnerStart(Aircraft ac)
        {
            if (abCache.TryGetValue(ac, out float v)) return v;
            if (abCache.Count > 64) abCache.Clear();
            v = 2f; // "none"
            int found = 0;
            try
            {
                if (nozzleAbField == null)
                {
                    nozzleAbField = AccessTools.Field(typeof(JetNozzle), "afterburners");
                    Type abType = AccessTools.Inner(typeof(JetNozzle), "Afterburner");
                    abStartField = AccessTools.Field(abType, "throttleStart");
                }
                // The aircraft's parts are separate objects at runtime, not children of the aircraft,
                // so find the nozzles through the engines (Turbojet/Turbofan register in engineStates,
                // others in engines; each keeps a "nozzles" array) and through every part.
                var nozzles = new HashSet<JetNozzle>();
                foreach (var list in new[] { ac.engineStates, ac.engines })
                {
                    if (list == null) continue;
                    foreach (IEngine e in list)
                    {
                        if (!(e is Component c) || c == null) continue;
                        if (AccessTools.Field(c.GetType(), "nozzles")?.GetValue(c) is JetNozzle[] arr)
                            foreach (JetNozzle n in arr) if (n != null) nozzles.Add(n);
                        foreach (JetNozzle n in c.GetComponentsInChildren<JetNozzle>(true)) nozzles.Add(n);
                    }
                }
                if (ac.partLookup != null)
                    foreach (UnitPart part in ac.partLookup)
                        if (part != null)
                            foreach (JetNozzle n in part.GetComponentsInChildren<JetNozzle>(true)) nozzles.Add(n);
                foreach (JetNozzle n in ac.GetComponentsInChildren<JetNozzle>(true)) nozzles.Add(n);

                found = nozzles.Count;
                foreach (JetNozzle nozzle in nozzles)
                {
                    if (!(nozzleAbField.GetValue(nozzle) is Array abs)) continue;
                    foreach (object ab in abs)
                    {
                        float s = (float)abStartField.GetValue(ab);
                        if (s > 0f && s < v) v = s;
                    }
                }
            }
            catch (Exception e)
            {
                NowtCore.Log.LogWarning($"Couldn't read afterburner settings: {e.Message}");
            }
            // Engines register as the aircraft spawns; if none are found yet, look again next time.
            if (found == 0 && (ac.engineStates?.Count ?? 0) + (ac.engines?.Count ?? 0) == 0) return v;
            abCache[ac] = v;
            NowtCore.Log.LogInfo(v < 1f
                ? $"Throttle: {ac.definition.name} afterburner starts at {v:P0} throttle ({found} nozzle(s))"
                : $"Throttle: {ac.definition.name} has no afterburner ({found} nozzle(s) found)");
            return v;
        }
    }
}
