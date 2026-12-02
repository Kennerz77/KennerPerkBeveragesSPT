using Comfort.Common;
using EFT;
using EFT.HealthSystem;
using HarmonyLib;

namespace PerkBeverages
{
    /// <summary>
    /// PHD Flopper in a normal raid: no fall damage (user, 2026-12-02: "phd - less or no fall dmg"). EFT has no buff for it
    /// (its fall damage only follows weight), so EFT's ActiveHealthController.HandleFall answers 0 for your own player in the
    /// raid the bottle was drunk in. That raid only: the next one is a new GameWorld.
    /// </summary>
    internal static class PerkRaidPhd
    {
        private static GameWorld _drunkIn;

        public static void Enable(Harmony harmony)
        {
            harmony.Patch(AccessTools.Method(typeof(ActiveHealthController), nameof(ActiveHealthController.HandleFall)),
                prefix: new HarmonyMethod(typeof(PerkRaidPhd), nameof(FallPrefix)));
        }

        /// <summary>A PHD Flopper bottle was drunk: in a raid, no fall damage for the rest of it.</summary>
        public static void Drunk()
        {
            if (!PerkPlugin.InHideout && Singleton<GameWorld>.Instantiated)
                _drunkIn = Singleton<GameWorld>.Instance;
        }

        private static bool FallPrefix(ActiveHealthController __instance, ref float __result)
        {
            // A destroyed world compares equal to null: an old raid's drink is over
            if (_drunkIn == null || !Singleton<GameWorld>.Instantiated || Singleton<GameWorld>.Instance != _drunkIn)
                return true;
            if (__instance?.Player == null || !__instance.Player.IsYourPlayer)
                return true;
            __result = 0f;
            return false;
        }
    }
}
