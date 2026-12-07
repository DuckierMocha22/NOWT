using HarmonyLib;

namespace NOWT.Tweaks
{
    /// <summary>
    /// Next / previous weapon skip stations with no ammo left (WeaponStation.Ammo, which the game's
    /// own Ready() check needs above 0 to fire). If every other station is empty the selection stays
    /// where it is. Selecting a station directly (radial menu) is left alone.
    /// </summary>
    [HarmonyPatch]
    internal static class SkipEmptyWeapons
    {
        private static readonly AccessTools.FieldRef<WeaponManager, Aircraft> AircraftRef =
            AccessTools.FieldRefAccess<WeaponManager, Aircraft>("aircraft");

        [HarmonyPatch(typeof(WeaponManager), nameof(WeaponManager.NextWeaponStation))]
        [HarmonyPrefix]
        private static bool Next(WeaponManager __instance) => !Cycle(__instance, +1);

        [HarmonyPatch(typeof(WeaponManager), nameof(WeaponManager.PreviousWeaponStation))]
        [HarmonyPrefix]
        private static bool Previous(WeaponManager __instance) => !Cycle(__instance, -1);

        /// <summary>Selects the next station with ammo in that direction. True = handled (skip the game's version).</summary>
        private static bool Cycle(WeaponManager wm, int dir)
        {
            if (!Plugin.Cfg.SkipEmptyWeapons.Value || !Plugin.AllowedHere()) return false;
            Aircraft ac = AircraftRef(wm);
            if (ac == null || !GameManager.IsLocalAircraft(ac)) return false;
            var stations = ac.weaponStations;
            int n = stations.Count;
            if (n < 2 || wm.currentWeaponStation == null) return false;

            int start = wm.currentWeaponStation.Number;
            for (int step = 1; step < n; step++)
            {
                int i = ((start + dir * step) % n + n) % n;
                WeaponStation s = stations[i];
                if (s == null || s.Ammo <= 0) continue;
                wm.currentWeaponStation = s;
                ac.SetActiveStation((byte)i);
                SceneSingleton<CombatHUD>.i?.ShowWeaponStation(s);
                return true;
            }
            return true; // nothing else has ammo: stay on the current weapon
        }
    }
}
