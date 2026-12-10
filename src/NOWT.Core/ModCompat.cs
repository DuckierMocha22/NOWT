using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace NOWT
{
    /// <summary>
    /// Compatibility with other people's mods, all in one place. Each mod gets its own section below: what it is,
    /// how we find it, and what NOWT does differently while it is there. Mods are found by name at run time (no
    /// reference to their DLLs), so nothing changes when one isn't installed.
    /// To add a mod: a nested class with a <see cref="Plugin"/> for it and the properties the modules check.
    /// </summary>
    internal static class ModCompat
    {
        // ---------- key clashes ----------

        /// <summary>One of our keys that another mod also listens for.</summary>
        internal struct KeyClash
        {
            public KeyCode Key;
            public string Ours, Theirs; // "NOWT-MouseFlight: Free Look Key", "CNO-EVIL: Program2Key"
            public ConfigEntryBase OursEntry, TheirsEntry; // the settings, so a screen can rebind either
        }

        /// <summary>Mods whose own keys (read straight from the keyboard, so the game's Controls can't see them) we check against ours.</summary>
        private static IEnumerable<Plugin> KeyCheckedMods()
        {
            yield return CnoEvil.Mod;
        }

        /// <summary>
        /// Our keys (every nowt.* plugin's KeyCode and shortcut settings) that a checked mod also binds. Nothing
        /// is changed: the player decides which to move. A shortcut counts by its main key, since the other mod
        /// fires on that key whatever modifiers are held.
        /// </summary>
        public static List<KeyClash> KeyClashes()
        {
            var clashes = new List<KeyClash>();
            var ours = new List<(KeyCode key, string name, ConfigEntryBase entry)>();
            foreach (var kv in Chainloader.PluginInfos)
                if (kv.Key.StartsWith("nowt.", StringComparison.OrdinalIgnoreCase))
                    ours.AddRange(Keys(kv.Value));
            if (ours.Count == 0) return clashes;
            foreach (Plugin mod in KeyCheckedMods())
            {
                if (!mod.Installed) continue;
                foreach (var theirs in Keys(mod.Info))
                    foreach (var mine in ours)
                        if (mine.key == theirs.key)
                            clashes.Add(new KeyClash { Key = mine.key, Ours = mine.name, Theirs = theirs.name, OursEntry = mine.entry, TheirsEntry = theirs.entry });
            }
            return clashes;
        }

        /// <summary>
        /// Every key setting (KeyCode or shortcut) of the checked mods that are installed, bound or not, so a
        /// screen can list and rebind them next to ours.
        /// </summary>
        public static IEnumerable<(string mod, ConfigEntryBase entry)> OtherModKeys()
        {
            foreach (Plugin mod in KeyCheckedMods())
            {
                if (!mod.Installed) continue;
                ConfigFile cfg = (mod.Info?.Instance as BaseUnityPlugin)?.Config;
                if (cfg == null) continue;
                foreach (var kv in cfg)
                    if (kv.Value.SettingType == typeof(KeyCode) || kv.Value.SettingType == typeof(KeyboardShortcut))
                        yield return (mod.Label, kv.Value);
            }
        }

        private static IEnumerable<(KeyCode key, string name, ConfigEntryBase entry)> Keys(BepInEx.PluginInfo info)
        {
            ConfigFile cfg = (info?.Instance as BaseUnityPlugin)?.Config;
            if (cfg == null) yield break;
            string mod = info.Metadata.Name;
            foreach (var kv in cfg)
            {
                KeyCode k = kv.Value is ConfigEntry<KeyCode> kc ? kc.Value
                    : kv.Value is ConfigEntry<KeyboardShortcut> ks ? ks.Value.MainKey
                    : KeyCode.None;
                if (k != KeyCode.None) yield return (k, $"{mod}: {kv.Key.Key}", kv.Value);
            }
        }

        // ---------- finding a mod ----------

        /// <summary>
        /// Another mod's BepInEx plugin, looked up on first use. Use it in a mission (not in Awake), so every
        /// plugin has loaded by then whatever the load order. Matches the GUID, the plugin name or the DLL name,
        /// in case a later version changes one. Logs once when the mod is found.
        /// </summary>
        internal sealed class Plugin
        {
            private readonly string guid, name, dll, label;
            private readonly Func<string> onFound;
            private bool looked;
            private BepInEx.PluginInfo info;

            /// <param name="onFound">The log line saying what NOWT does about it (read when the mod is found).</param>
            public Plugin(string guid, string name, string dll, string label, Func<string> onFound)
            {
                this.guid = guid; this.name = name; this.dll = dll; this.label = label; this.onFound = onFound;
            }

            public bool Installed => Info != null;

            /// <summary>The mod's name as players know it ("CNO-EVIL").</summary>
            public string Label => label;

            /// <summary>The plugin, or null when it isn't installed.</summary>
            public BepInEx.PluginInfo Info
            {
                get
                {
                    if (looked) return info;
                    looked = true;
                    try
                    {
                        foreach (var kv in Chainloader.PluginInfos)
                        {
                            var i = kv.Value;
                            string file = i?.Location != null ? Path.GetFileNameWithoutExtension(i.Location) : null;
                            if (Same(kv.Key, guid) || Same(i?.Metadata?.Name, name) || Same(file, dll))
                            {
                                info = i;
                                NowtCore.Log.LogInfo($"{label} {i?.Metadata?.Version} found: {onFound()}");
                                break;
                            }
                        }
                    }
                    catch (Exception e) { NowtCore.Log.LogWarning($"{label} check failed: {e.Message}"); }
                    return info;
                }
            }

            /// <summary>A type from the mod's own assembly, or null.</summary>
            public Type GetType(string fullName)
            {
                Assembly asm = Info?.Instance != null ? Info.Instance.GetType().Assembly : null;
                return asm?.GetType(fullName);
            }

            private static bool Same(string a, string b) => b != null && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        // =====================================================================================================

        /// <summary>
        /// UI Plus (github.com/deworadityapanji-ai/UIPlus) is a full HUD overhaul. When it is installed it owns
        /// the HUD: ours never builds, the game's HUD is left alone for UI Plus to restyle, and our message
        /// filters and throttle readout stand down. Mouse aim's crosshair stays, since UI Plus has nothing that
        /// shows the mouse-aim point.
        /// </summary>
        internal static class UiPlus
        {
            /// <summary>UI Plus's plugin ID (its assembly name; the project sets no other GUID).</summary>
            public const string Guid = "UIPlus";

            private static readonly Plugin plugin = new Plugin(Guid, "UI Plus", "UIPlus", "UI Plus", () =>
                NowtCore.Cfg.DeferToUiPlus.Value
                    ? "it runs the HUD; NOWT's HUD, game-HUD hiding, message filters and throttle readout are off. The mouse-aim crosshair stays."
                    : "'Defer To UI Plus' is off, so both HUDs may draw.");

            public static bool Installed => plugin.Installed;

            /// <summary>True when UI Plus is loaded and "Defer To UI Plus" is on.</summary>
            public static bool OwnsHud => NowtCore.Cfg.DeferToUiPlus.Value && Installed;
        }

        // =====================================================================================================

        /// <summary>
        /// CNO-EVIL (github.com/croezus/CNO-EVIL) is a radar, sensor and EW overhaul: radar physics, faction
        /// tracks, warnings from sensor knowledge, chaff and DRFM decoys. While it is active it owns radar: our
        /// radar missile lock and radar lock warning stand down (the heat-seeker lock stays, it has nothing like
        /// it). It can be switched off in a mission (F10, single player / host); then ours come back.
        /// </summary>
        internal static class CnoEvil
        {
            public const string Guid = "com.cnoevil.nuclearoption.overhaul";

            internal static Plugin Mod => plugin;

            private static readonly Plugin plugin = new Plugin(Guid, null, "CNOEVIL", "CNO-EVIL", () =>
                "while it is active, NOWT's radar missile lock and radar lock warning are off (it handles radar). The heat-seeker lock stays.");

            private static bool flagLooked;
            private static Func<bool> isModActive;

            public static bool Installed => plugin.Installed;

            /// <summary>True while CNO-EVIL is installed and switched on (in multiplayer it follows the host).</summary>
            public static bool Active
            {
                get
                {
                    if (!Installed) return false;
                    if (!flagLooked) { flagLooked = true; isModActive = FindActiveFlag(); }
                    if (isModActive == null) return true; // couldn't read its switch: assume on
                    try { return isModActive(); }
                    catch (Exception e)
                    {
                        NowtCore.Log.LogWarning($"CNO-EVIL on/off check failed, treating it as on: {e.Message}");
                        isModActive = null;
                        return true;
                    }
                }
            }

            /// <summary>Its static CnoEvil.Config.CnoEvilConfig.IsModActive, or null if it isn't there.</summary>
            private static Func<bool> FindActiveFlag()
            {
                try
                {
                    Type t = plugin.GetType("CnoEvil.Config.CnoEvilConfig");
                    MethodInfo getter = t != null ? AccessTools.PropertyGetter(t, "IsModActive") : null;
                    if (getter != null && getter.IsStatic && getter.ReturnType == typeof(bool))
                        return (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), getter);
                }
                catch (Exception e) { NowtCore.Log.LogWarning($"CNO-EVIL: reading its on/off switch failed: {e.Message}"); }
                NowtCore.Log.LogWarning("CNO-EVIL: its on/off switch (CnoEvilConfig.IsModActive) wasn't found; treating it as always on.");
                return null;
            }
        }
    }
}
