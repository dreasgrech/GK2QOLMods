using System;
using HarmonyLib;

namespace GK2EventDecorations
{
    // The event heads: every head picture and every lying or carried zombie asks TemporaryEventHeadSkinOverride.Resolve
    // (SkinPresetGK2, SkinChangerGK2, UIWorkerIcon, DropViewAtomMesh; game 1.014). The game's own Resolve asks
    // IsHalloweenEvent() and uses Halloween's table (1051 -> 1060), else asks IsChristmasEvent() and uses Christmas's
    // (1051 -> 1061, 1050 -> 1062, and two of the townsfolk's heads: the Santa hats). Before 1.014 it was
    // HalloweenHeadSkinOverride.Resolve and Halloween's only.
    //
    // Each event's table counts only while its own piece says so (Halloween's ZombieHead, Christmas's SantaHats), never
    // through the gates: those answer the ghost and the snow (with the ghost on Always, Halloween's table would otherwise
    // win in Christmas). Halloween's table first, as the game's order; a head Halloween's table doesn't swap is then
    // asked of Christmas's. Both pieces left as the game has them: the game's own Resolve runs, bypassed.
    [HarmonyPatch(typeof(TemporaryEventHeadSkinOverride), nameof(TemporaryEventHeadSkinOverride.Resolve), new Type[] { typeof(int) })]
    internal static class TemporaryEventHeadSkinOverride_Resolve_Patch
    {
        private static bool failed;

        private static bool Prefix(int headId, ref int __result, out bool __state)
        {
            __state = false;
            if (Halloween.Untouched(Halloween.ZombieHead) && Christmas.Untouched(Christmas.SantaHats))
            {
                Events.Bypass++;
                __state = true;
                return true;
            }
            __result = headId;
            if (failed)
            {
                return false;
            }
            try
            {
                bool halloween = Halloween.Untouched(Halloween.ZombieHead) ? Events.GameDates(Events.Halloween) : Halloween.PieceOn(Halloween.ZombieHead);
                bool christmas = Christmas.Untouched(Christmas.SantaHats) ? Events.GameDates(Events.Christmas) : Christmas.PieceOn(Christmas.SantaHats);
                if (halloween)
                {
                    __result = EventHeadSkinOverride<HalloweenHeadSkinOverride>.ReplaceHead(headId);
                }
                if (christmas && __result == headId)
                {
                    __result = EventHeadSkinOverride<ChristmasHeadSkinOverride>.ReplaceHead(headId);
                }
            }
            catch (Exception e)
            {
                failed = true;
                Plugin.Log.LogWarning($"The game's event head tables could not be read; heads stay as they are. {e.GetType().Name}: {e.Message}");
                __result = headId;
            }
            return false;
        }

        private static void Finalizer(bool __state)
        {
            if (__state)
            {
                Events.Bypass--;
            }
        }
    }
}
