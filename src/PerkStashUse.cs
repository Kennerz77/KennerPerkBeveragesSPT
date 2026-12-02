using System.Linq;
using System.Reflection;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;

namespace PerkBeverages
{
    /// <summary>
    /// Perk bottles are for raids only (user, 2026-12-02): out of a raid (the stash, the hideout, the trader screens) the
    /// inventory menu has no "Use" / "Use all" for them, and a double-click opens the bottle's inspect window instead of EFT's
    /// quick use (user, 2026-12-02). Every other item keeps EFT's own rules. Also the item's "Use time"
    /// line: EFT shows the drink's med time there, ours shows the whole drink as the player sees it.
    /// </summary>
    internal static class PerkStashUse
    {
        // From the bottle in hands to the throw: OUT TO USE 32 frames + USE TO OUT 32 frames at 30 fps and 0.8 speed (BottleImporter),
        // 1.33 s each, plus the F12 "time at mouth" (0.09 s): about 2.8 s, shown as 3
        internal const float ShownUseTime = 3f;

        public static void Enable(Harmony harmony)
        {
            MethodInfo isActive = AccessTools.Method(typeof(ItemContextInteractionsSwitcher), nameof(ItemContextInteractionsSwitcher.IsActive));
            if (isActive != null)
                harmony.Patch(isActive, postfix: new HarmonyMethod(typeof(PerkStashUse).GetMethod(nameof(IsActivePostfix), BindingFlags.Static | BindingFlags.NonPublic)));
            else
                PerkPlugin.Log.LogWarning("The inventory menu's IsActive wasn't found: perk bottles can be used outside raids");

            // A double-click on a bottle outside a raid opens its inspect window (user, 2026-12-02), as it does for an
            // item with no quick use; GridItemView and the others call this base OnClick
            MethodInfo onClick = AccessTools.Method(typeof(EFT.UI.DragAndDrop.ItemView), nameof(EFT.UI.DragAndDrop.ItemView.OnClick));
            if (onClick != null)
                harmony.Patch(onClick, prefix: new HarmonyMethod(typeof(PerkStashUse).GetMethod(nameof(OnClickPrefix), BindingFlags.Static | BindingFlags.NonPublic)));

            MethodInfo useTime = AccessTools.PropertyGetter(typeof(HealthEffectsComponent), nameof(HealthEffectsComponent.UseTimeString));
            if (useTime != null)
                harmony.Patch(useTime, postfix: new HarmonyMethod(typeof(PerkStashUse).GetMethod(nameof(UseTimePostfix), BindingFlags.Static | BindingFlags.NonPublic)));
        }

        internal static bool IsBottle(Item item)
        {
            string template = item?.TemplateId.ToString();
            return template != null && PerkDef.All.Any(p => p.Bottle == template);
        }

        /// <summary>In a raid: a game world that isn't the hideout's.</summary>
        private static bool InRaid => Singleton<GameWorld>.Instantiated && !PerkPlugin.InHideout;

        private static void IsActivePostfix(EItemInfoButton button, Item ____item, ref bool __result)
        {
            if (__result && (button == EItemInfoButton.Use || button == EItemInfoButton.UseAll) && !InRaid && IsBottle(____item))
                __result = false;
        }

        private static bool OnClickPrefix(EFT.UI.DragAndDrop.ItemView __instance, UnityEngine.EventSystems.PointerEventData.InputButton button, bool doubleClick)
        {
            if (button != UnityEngine.EventSystems.PointerEventData.InputButton.Left || !doubleClick || InRaid)
                return true;
            // Ctrl / Shift + click keep EFT's quick moves
            if (UnityEngine.Input.GetKey(UnityEngine.KeyCode.LeftControl) || UnityEngine.Input.GetKey(UnityEngine.KeyCode.RightControl)
                || UnityEngine.Input.GetKey(UnityEngine.KeyCode.LeftShift) || UnityEngine.Input.GetKey(UnityEngine.KeyCode.RightShift))
                return true;
            try
            {
                if (!__instance.IsSearched || !IsBottle(__instance.Item))
                    return true;
                __instance.NewContextInteractions?.ExecuteInteraction(EItemInfoButton.Inspect);
                return false;
            }
            catch (System.Exception e)
            {
                PerkPlugin.Log.LogWarning($"Bottle double-click: inspect didn't open ({e.Message})");
                return true;
            }
        }

        private static void UseTimePostfix(HealthEffectsComponent __instance, ref string __result)
        {
            if (IsBottle(__instance.Item))
                __result = ShownUseTime.ToString("0.#");
        }
    }
}
