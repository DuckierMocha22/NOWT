using BepInEx.Configuration;
using UnityEngine;

namespace NOWT.Tweaks
{
    /// <summary>NOWT-Tweaks settings (BepInEx/config/nowt.tweaks.cfg).</summary>
    internal class Settings
    {
        public ConfigEntry<bool> EscClosesMenus, MapMouseFallback;
        public ConfigEntry<float> MapDragSpeed;
        public ConfigEntry<bool> CameraMouseFallback;
        public ConfigEntry<float> CameraMouseSpeed;
        public ConfigEntry<bool> LockRules, OneLock, SkipEmptyWeapons, BlockFireAfterResume, HoldToUnlock;
        public ConfigEntry<KeyCode> MultiLockKey;
        public ConfigEntry<float> HoldToUnlockTime;

        public Settings(ConfigFile cfg)
        {
            const string g = "1. General";
            EscClosesMenus = cfg.Bind(g, "Esc Closes Menus", true,
                "Esc goes back one step in menus (clicks the Back/Close/Cancel button on top, closes popups and the settings menu). In a mission the game's own Esc (pause/resume) is unchanged.");
            MapMouseFallback = cfg.Bind(g, "Map Mouse Fallback", true,
                "Big map: zoom with the mouse wheel and drag with the left button even if the game's binds for that ('Zoom View', 'Pan View', 'Tilt View') are missing. Only acts when the game's own binds give nothing.");
            MapDragSpeed = cfg.Bind(g, "Map Drag Speed", 12f,
                new ConfigDescription("How far the big map moves per mouse movement when dragging with the fallback.", new AcceptableValueRange<float>(1f, 100f)));
            CameraMouseFallback = cfg.Bind(g, "Camera Mouse Fallback", true,
                "Free, controlled, orbit and flyby cameras: turn with the mouse even if the game's 'Pan View' / 'Tilt View' binds have no mouse axis. Only acts while those binds have nothing on the mouse.");
            CameraMouseSpeed = cfg.Bind(g, "Camera Mouse Speed", 1f,
                new ConfigDescription("How fast those cameras turn with the fallback.", new AcceptableValueRange<float>(0.1f, 5f)));

            const string w = "2. Weapons";
            LockRules = cfg.Bind(w, "Lock Rules", true,
                "AGMs and bombs: air targets can't be locked (switching to one drops air locks). Selecting several targets works as in the game (lock button, T, the minimap) unless One Lock At A Time is on.");
            OneLock = cfg.Bind(w, "One Lock At A Time", false,
                "Keep only the newest lock, whatever the weapon; hold the Multi Lock Key while locking to add one instead. Off = the game's own multi-target selection.");
            MultiLockKey = cfg.Bind(w, "Multi Lock Key", KeyCode.LeftControl,
                "With One Lock At A Time on: hold this while pressing the lock button to add a lock instead of replacing the current one. None = off.");
            SkipEmptyWeapons = cfg.Bind(w, "Skip Empty Weapons", true,
                "Next/previous weapon skips weapons with no ammo left. If nothing else has ammo, the current weapon stays selected.");
            BlockFireAfterResume = cfg.Bind(w, "Block Fire After Resume", true,
                "The fire button does nothing while a menu or the big map is open (also when the game's own Menu Weapon Safety option is off), and after you click RESUME or close the map it waits until it has been released, so those clicks can't fire your guns.");
            HoldToUnlock = cfg.Bind(w, "Hold Select To Drop Locks", false,
                "Hold the lock button (the game's 'Select' bind) to drop all locks. Turns off the game's hold-to-paint multi-lock, which uses the same hold. Off = the game's own hold-to-paint.");
            HoldToUnlockTime = cfg.Bind(w, "Unlock Hold Time", 0.4f,
                "Seconds to hold the lock button before locks drop. Always at least the game's click delay + 0.05 s.");
        }
    }
}
