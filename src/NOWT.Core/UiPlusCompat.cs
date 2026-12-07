using System;
using System.IO;
using BepInEx.Bootstrap;

namespace NOWT
{
    /// <summary>
    /// UI Plus (github.com/deworadityapanji-ai/UIPlus) is a full HUD overhaul. When it is installed
    /// it owns the HUD: ours never builds, the game's HUD is left alone for UI Plus to restyle, and
    /// our message filters and throttle readout stand down. Mouse aim's crosshair
    /// stay, since UI Plus has nothing that shows the mouse-aim point.
    /// </summary>
    internal static class UiPlusCompat
    {
        /// <summary>UI Plus's plugin ID (its assembly name; the project sets no other GUID).</summary>
        public const string Guid = "UIPlus";

        private static bool? found;

        /// <summary>True when UI Plus is loaded and "Defer To UI Plus" is on.</summary>
        public static bool OwnsHud => NowtCore.Cfg.DeferToUiPlus.Value && Installed;

        /// <summary>
        /// Looked up on first use, in a mission, so every plugin has loaded by then whatever the
        /// load order. Matches the GUID, the name, or the DLL name, in case a later version changes one.
        /// </summary>
        public static bool Installed
        {
            get
            {
                if (found.HasValue) return found.Value;
                bool hit = false;
                try
                {
                    foreach (var kv in Chainloader.PluginInfos)
                    {
                        var info = kv.Value;
                        string file = info?.Location != null ? Path.GetFileNameWithoutExtension(info.Location) : null;
                        if (string.Equals(kv.Key, Guid, StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(info?.Metadata?.Name, "UI Plus", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(file, "UIPlus", StringComparison.OrdinalIgnoreCase))
                        {
                            hit = true;
                            NowtCore.Log.LogInfo($"UI Plus {info?.Metadata?.Version} found: " +
                                (NowtCore.Cfg.DeferToUiPlus.Value
                                    ? "it runs the HUD; NOWT's HUD, game-HUD hiding, message filters and throttle readout are off. The mouse-aim crosshair stays."
                                    : "'Defer To UI Plus' is off, so both HUDs may draw."));
                            break;
                        }
                    }
                }
                catch (Exception e) { NowtCore.Log.LogWarning($"UI Plus check failed: {e.Message}"); }
                found = hit;
                return hit;
            }
        }
    }
}
