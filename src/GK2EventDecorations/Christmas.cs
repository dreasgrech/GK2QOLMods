using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;

namespace GK2EventDecorations
{
    // Christmas, the game's second event (game 1.014, 17 December to 10 January; docs/seasonal-events.md, "Game 1.014"):
    // its settings, built as Halloween's (the user, 2026-12-18). Three pieces the game ties to it, each its own game
    // path: the decorations ask ChristmasConditionalLoadContentPart.ShouldLoad, the Santa hats
    // TemporaryEventHeadSkinOverride.Resolve (with Halloween's, EventHeads.cs), and the snow the gate
    // TemporaryEventDates.IsChristmasEvent itself (the game's two daily snow rows ask it; so do its flow node and
    // expression function). Unlike Halloween's ghost, the snow writes into the save (the weather and the player
    // parameter snow_calm); its end row asks only that parameter, so a snow day ends by itself whatever this says.
    internal static class Christmas
    {
        private const string Section = Events.ChristmasName;

        internal static ConfigEntry<PieceMode> Decorations;
        internal static ConfigEntry<PieceMode> SantaHats;
        internal static ConfigEntry<PieceMode> Snow;

        // The decorations' groups in the game's content (ChristmasDecorationsStatic/<Key>), read from game 1.014's bundle
        // with tools/game-bundles.py tree. The names as the Halloween tab has them where a group stands in the same place
        // (by the items' positions: InteriorStargazer is Halloween's Astrologer area, InteriorPortClub its Restaurant).
        // A group the game adds later is shown, untouched.
        internal static readonly List<Area> Areas = new List<Area>
        {
            new Area("Village", "Village", "The village streets and houses outside."),
            new Area("Port", "Port", "The port."),
            new Area("Crossroads", "Crossroads", "The crossroads by the nun."),
            new Area("PlayerZone", "Your grounds", "Outside around your graveyard and house."),
            new Area("Warehouse", "Warehouse", "Outside at the warehouse."),
            new Area("InteriorPlayerHouse", "Your house", "Inside your house."),
            new Area("InteriorTavern", "Tavern", "Inside the tavern."),
            new Area("InteriorPortClub", "Restaurant", "Inside the restaurant."),
            new Area("InteriorBarracks", "Barracks inside", "Inside the barracks."),
            new Area("InteriorWarehouse", "Warehouse inside", "Inside the warehouse."),
            new Area("InteriorStargazer", "Astrologer", "Inside the astrologer's tower.")
        };

        // Kinds by the item's object name (prefix, before " (n)"); an item no kind matches is always shown. In game 1.014
        // every item of every group matches one. Santa's shadow is no item of a group but an object of its own beside
        // them (SantaShadow, Decorations.cs).
        internal static readonly List<Kind> Kinds = new List<Kind>
        {
            new Kind("Trees", "Christmas trees", "The decorated Christmas trees, with their twinkling lights.", "common_xmas_tree"),
            new Kind("Wreaths", "Wreaths", "The wreaths on doors and walls.", "common_xmas_wreath"),
            new Kind("Bells", "Bells", "The Christmas bells.", "common_xmas_bells"),
            new Kind("Candles", "Candles", "The Christmas candles.", "common_xmas_candle"),
            new Kind("Garlands", "Garlands", "The garlands indoors.", "common_xmas_garland"),
            new Kind("OtherDecorations", "Other decorations", "The other Christmas decorations.", "common_outelements_xmas"),
            new Kind("SantaShadow", "Santa's shadow", "Santa's shadow passing over the town, with his bells.", null)
        };

        internal static ConfigEntry<bool> Glow;
        internal static ConfigEntry<bool> BlockWay;

        internal static void Bind(ConfigFile config)
        {
            Decorations = config.Bind(Section, "Decorations", PieceMode.Event,
                "The decorations (Christmas trees, wreaths, bells, candles, garlands, Santa's shadow) in the village, the port, the " +
                "crossroads, your grounds and most interiors. With Christmas (Event): while Christmas is on. Never (Off): not at all.");
            SantaHats = config.Bind(Section, "SantaHats", PieceMode.Event,
                "Zombies with either of two particular heads, and two of the townsfolk, wear Santa hats. With Christmas (Event): while Christmas " +
                "is on. Never (Off): not at all. Pictures already drawn change when the game redraws them (e.g. the next load).");
            Snow = config.Bind(Section, "Snow", PieceMode.Event,
                "Snow on the day of Wrath each week (and any other script the game runs for Christmas). With Christmas (Event): while " +
                "Christmas is on. Never (Off): no new snow day; one already falling ends at its usual time.");
            for (int i = 0; i < Areas.Count; i++)
            {
                Area a = Areas[i];
                a.Entry = config.Bind(Section, a.Key, true, "Show the Christmas decorations here: " + a.Text);
            }
            for (int i = 0; i < Kinds.Count; i++)
            {
                Kind k = Kinds[i];
                k.Entry = config.Bind(Section, k.Key, true, "Show these Christmas decorations: " + k.Text);
            }
            Glow = config.Bind(Section, "CandleGlow", true,
                "The candle flames, the lights and the trees' twinkling. Off: the decorations stay, unlit.");
            BlockWay = config.Bind(Section, "BlockTheWay", true,
                "Christmas trees block the way like the game's other objects. Off: you walk through them at once; villagers' paths are " +
                "worked out when a save loads, so they follow at the next load.");
        }

        internal static bool PieceOn(ConfigEntry<PieceMode> piece) => piece.Value != PieceMode.Off && Events.Christmas.IsOn();

        internal static bool EventOff() => Plugin.Enabled.Value && Events.Christmas.Mode.Value == EventMode.Off;

        internal static bool DecorationsCanShow() => !EventOff() && Decorations.Value != PieceMode.Off;

        internal static bool DecorationsOn() => Plugin.Enabled.Value ? PieceOn(Decorations) : Events.GameDates(Events.Christmas);

        internal static string Overrides()
        {
            string s = "";
            if (Decorations.Value != PieceMode.Event) s += "decorations " + Decorations.Value;
            if (SantaHats.Value != PieceMode.Event) s += (s.Length > 0 ? ", " : "") + "Santa hats " + SantaHats.Value;
            if (Snow.Value != PieceMode.Event) s += (s.Length > 0 ? ", " : "") + "snow " + Snow.Value;
            return s;
        }

        internal static bool Untouched(ConfigEntry<PieceMode> piece) =>
            !Plugin.Enabled.Value || (piece.Value == PieceMode.Event && Events.Christmas.UsesGameDates());

        // The gate's answer: what the game's Christmas scripts (the snow rows) see.
        internal static bool ScriptsOn() => PieceOn(Snow);

        // The dated gate's answer: the same without the game's events switch, as the game's own dated overload (Halloween.cs).
        internal static bool ScriptsInSeason() => Snow.Value != PieceMode.Off && Events.Christmas.InSeason();
    }

    // Both overloads of Christmas's gate, as Halloween's (Halloween.cs): the decorations and the hats are answered by
    // their own patches, so what is left on the gate is the event's scripts: the snow. The plain one with the game's
    // events switch in its answer, the dated one without (as the game's own; Halloween.cs says why).
    [HarmonyPatch(typeof(TemporaryEventDates), nameof(TemporaryEventDates.IsChristmasEvent), new Type[] { })]
    internal static class TemporaryEventDates_IsChristmasEvent_Patch
    {
        private static bool Prefix(ref bool __result)
        {
            if (Events.Bypass > 0 || Christmas.Untouched(Christmas.Snow))
            {
                return true;
            }
            __result = Christmas.ScriptsOn();
            return false;
        }
    }

    [HarmonyPatch(typeof(TemporaryEventDates), nameof(TemporaryEventDates.IsChristmasEvent), new Type[] { typeof(DateTime) })]
    internal static class TemporaryEventDates_IsChristmasEventDate_Patch
    {
        private static bool Prefix(ref bool __result)
        {
            if (Events.Bypass > 0 || Christmas.Untouched(Christmas.Snow))
            {
                return true;
            }
            __result = Christmas.ScriptsInSeason();
            return false;
        }
    }

    // The decorations: asked by GameSceneConfig.CanLoadContent while a save loads, by the content part itself when it is
    // instantiated, and by the game's own refresher when its events setting is switched (UnloadDisallowedConditionalContent).
    [HarmonyPatch(typeof(ChristmasConditionalLoadContentPart), nameof(ChristmasConditionalLoadContentPart.ShouldLoad))]
    internal static class ChristmasConditionalLoadContentPart_ShouldLoad_Patch
    {
        // Untouched: the game's own ShouldLoad runs (`return TemporaryEventDates.IsChristmasEvent()`), bypassed, so the
        // snow setting answering the gate does not leak into the decorations (Halloween's lesson of 2026-11-15).
        private static bool Prefix(ref bool __result, out bool __state)
        {
            __state = false;
            if (Christmas.Untouched(Christmas.Decorations))
            {
                Events.Bypass++;
                __state = true;
                return true;
            }
            __result = Christmas.DecorationsOn();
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
