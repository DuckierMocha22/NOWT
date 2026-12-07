namespace NOWT
{
    /// <summary>Log the game's Slow Motion toggle (5% speed): easy to hit by accident, and it makes everything crawl.</summary>
    [HarmonyLib.HarmonyPatch(typeof(GameplayUI), nameof(GameplayUI.SetTimeFactor))]
    internal static class SlowMotionLogPatch
    {
        private static void Postfix(float value)
        {
            if (value > 0f && value < 0.5f)
                NowtCore.Log.LogWarning($"Game slow motion ON (time x{value}). Press the game's 'Slow Motion' key again to turn it off.");
            else if (value >= 0.99f && GameplayUI.GameSlowMotion == false)
                NowtCore.Log.LogInfo("Game slow motion off.");
        }
    }
}
