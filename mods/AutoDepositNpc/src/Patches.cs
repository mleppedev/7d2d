using HarmonyLib;

namespace AutoDepositNpc
{
    [HarmonyPatch(typeof(EntityTrader))]
    internal static class Patches
    {
        [HarmonyPatch(nameof(EntityTrader.OnEntityActivated))]
        [HarmonyPostfix]
        private static void EntityTrader_OnEntityActivated_Postfix(EntityTrader __instance, bool __result, int _indexInBlockActivationCommands, Vector3i _tePos, EntityAlive _entityFocusing)
        {
            if (!__result)
            {
                return;
            }

            DepositLogic.TryDepositFromPlayerIntoNearbyStorage(__instance, _entityFocusing);
        }
    }
}
