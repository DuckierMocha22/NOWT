using HarmonyLib;
using Rewired;
using UnityEngine;

namespace NOWT.Tweaks
{
    /// <summary>
    /// Clicking RESUME (or closing the big map) with the left mouse button could fire the gun.
    /// The game polls "Fire" every frame, even while paused, and only its "Menu Weapon Safety" option
    /// (no firing while the menu cursor shows) stops a menu click from firing. With that option off
    /// (it was found off on 2026-12-07) the mouse-down on RESUME fires. And after the click unpauses
    /// and hides the cursor, Rewired can still report "Fire" as held for a moment.
    /// So, independent of the game's option:
    ///   - while the menu cursor shows (pause menu, settings, map) "Fire" reads as not pressed;
    ///   - after that, and after a resume or map close, it stays not pressed until it has been seen
    ///     released (and at least 0.1 s has passed), so the click never reaches the guns.
    /// Holding the button through a resume doesn't fire either; press it again.
    /// </summary>
    internal static class FireGuard
    {
        private static bool blocked;
        private static float armedAt;

        public static void Arm()
        {
            if (!Plugin.Cfg.BlockFireAfterResume.Value) return;
            blocked = true;
            armedAt = Time.unscaledTime;
        }

        [HarmonyPatch(typeof(Player), nameof(Player.GetButton), new[] { typeof(string) })]
        private static class GetButtonPatch
        {
            private static void Postfix(string actionName, ref bool __result)
            {
                if (actionName != "Fire" || !Plugin.Cfg.BlockFireAfterResume.Value) return;
                // A menu or the big map is up (the cursor shows; left-drag pans the map): never fire.
                if (Cursor.visible || DynamicMap.mapMaximized || GameplayUI.GameIsPaused)
                {
                    if (__result) Arm(); // the button is down in a menu: keep it blocked until released
                    __result = false;
                    return;
                }
                if (!blocked) return;
                if (__result) __result = false;                            // still the click that closed the menu
                else if (Time.unscaledTime - armedAt > 0.1f) blocked = false; // released: firing works again
            }
        }

        [HarmonyPatch(typeof(GameplayUI), nameof(GameplayUI.ResumeGame))]
        private static class ResumePatch
        {
            private static void Postfix() => Arm();
        }

        [HarmonyPatch(typeof(DynamicMap), nameof(DynamicMap.Minimize))]
        private static class MapClosePatch
        {
            private static void Postfix() => Arm();
        }
    }
}
