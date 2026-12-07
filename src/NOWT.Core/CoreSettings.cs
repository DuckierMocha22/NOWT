using BepInEx.Configuration;

namespace NOWT
{
    /// <summary>Settings shared by every module (BepInEx/config/nowt.core.cfg).</summary>
    internal class CoreSettings
    {
        public ConfigEntry<bool> AllowInMultiplayer, DeferToUiPlus, FixBindConflicts;

        public CoreSettings(ConfigFile cfg)
        {
            const string g = "1. General";
            AllowInMultiplayer = cfg.Bind(g, "Allow In Multiplayer", true,
                "If off, none of the NOWT modules run in multiplayer sessions (the game behaves as unmodded).");
            DeferToUiPlus = cfg.Bind(g, "Defer To UI Plus", true,
                "If the UI Plus mod is installed, it runs the HUD: NOWT-UI's HUD, its hiding of game HUD parts, its message filters and NOWT-MouseFlight's throttle readout all turn off. " +
                "The mouse-aim crosshair stays. Turn off to use NOWT's HUD alongside UI Plus.");
            FixBindConflicts = cfg.Bind(g, "Fix Bind Conflicts", true,
                "While flying, unbind game actions that use the same keys as the NOWT modules (free look, afterburner, zoom, mouse wheel, multi-lock, HUD keys). " +
                "Only in memory: your game binds come back when you open the game's controls menu. The log lists what was unbound.");
        }
    }
}
