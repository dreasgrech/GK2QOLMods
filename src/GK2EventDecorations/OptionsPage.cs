using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using GK2Shared;

namespace GK2EventDecorations
{
    // The rows of the options window (the window code, lib\GK2DreasUI: a "GK2 Event Decorations" row in the game's
    // Settings window). Every row binds the same section, key and type as the mod's own Config.Bind (Plugin, Events,
    // Halloween), so BepInEx hands the page the entries bound there and the window edits the values the mod reads; the
    // page keeps the cfg's sections as named (numberSections: false), and a section is a tab: General, one tab per event
    // (its mode and dates, then headings over its parts). Safety.StopOnChangedGameCode has no row: on by default, the
    // cfg's (Plugin.BindConfig). A change applies at once: the decorations go up or down
    // (Decorations.OnSettingChanged, on the cfg's SettingChanged), the rest is read where the game asks. The GK2 Mod
    // Framework's Settings button opens this same window (FrameworkLink): one set of rows for every player.
    internal static class OptionsPage
    {
        // The window's words for the choices, saying what each does (2026-11-15: "On" beside "Auto" read as "enabled", and a
        // part left on On showed the decorations out of season). The cfg keeps its values; each description names both.
        private static readonly string[] ModeLabels = { "By date", "Always", "Never" };          // EventMode Auto, On, Off
        private static readonly string[] HalloweenPieceLabels = { "With Halloween", "Never" };   // PieceMode Event, Off
        private static readonly string[] ChristmasPieceLabels = { "With Christmas", "Never" };
        internal const string DateChars = "0123456789-";
        internal const int DateLength = 5;

        // A part of an event: its cfg key, its row's label, its entry (for the description).
        private struct Piece
        {
            internal string Key, Label;
            internal ConfigEntry<PieceMode> Entry;
            internal Piece(string key, string label, ConfigEntry<PieceMode> entry) { Key = key; Label = label; Entry = entry; }
        }

        internal static void Declare(SettingsPage page)
        {
            // General: the line about the game's own events setting (only while it is off), the one switch, then two lines
            // saying what the mod is doing and what shows today
            GameSwitchRow(page, "General");
            page.Toggle("General", "Enabled", true, "Mod enabled", Plugin.Enabled.Description.Description);
            page.Status("General", "Status", "Whether the mod is running. After a game update that changed the game code it relies on, it says so here and stays off until an updated version.");
            page.Info("General", "On today", Today, "What of each event shows today, with the settings as they are now.");

            // The Halloween tab: its mode and own dates, then its parts, the areas and the decorations under headings.
            // Not a row: SendGhostHome (a fix for the game's lost walk home, on by default; the cfg can switch it off).
            EventTab(page, Events.Halloween, "Halloween", HalloweenPieceLabels,
                new[]
                {
                    new Piece("Decorations", "Decorations", Halloween.Decorations),
                    new Piece("Ghost", "Ghost walking at night", Halloween.Ghost),
                    new Piece("ZombieHead", "Halloween zombie head", Halloween.ZombieHead)
                },
                Halloween.Areas, Halloween.Kinds, Halloween.Glow, "Candle and lantern glow", Halloween.BlockWay, "Decorations block the way",
                Halloween.EventOff, Halloween.DecorationsCanShow);

            // The Christmas tab (game 1.014), built as Halloween's (the user, 2026-12-18).
            EventTab(page, Events.Christmas, "Christmas", ChristmasPieceLabels,
                new[]
                {
                    new Piece("Decorations", "Decorations", Christmas.Decorations),
                    new Piece("SantaHats", "Santa hats", Christmas.SantaHats),
                    new Piece("Snow", "Snow on the day of Wrath", Christmas.Snow)
                },
                Christmas.Areas, Christmas.Kinds, Christmas.Glow, "Candle flames and lights", Christmas.BlockWay, "Christmas trees block the way",
                Christmas.EventOff, Christmas.DecorationsCanShow);

            // (An event a later game adds has no tab: it is left to the game until a version of the mod knows it, Events.)

            // With "Mod enabled" off every event follows the game's dates and the decorations are as the game made them:
            // every row but that switch is greyed (its value kept).
            var greyed = new List<ConfigDefinition>();
            foreach (SettingsPage.Row r in page.Rows)
            {
                if (r.Entry != null && r.Entry.Definition.Section != "General")
                {
                    greyed.Add(r.Entry.Definition);
                }
            }
            for (int i = 0; i < greyed.Count; i++)
            {
                page.EnableWhen(greyed[i].Section, greyed[i].Key, ModOn);
            }
        }

        private static bool ModOn() => Plugin.Enabled.Value;

        // One event's tab: its mode and own dates, its parts, the areas and the decorations under headings. The event Off:
        // its parts are off too, so their rows are greyed (the mode row says why); the areas and kinds greyed too while
        // the decorations can't show at all (the event Off, or the decorations piece Off).
        private static void EventTab(SettingsPage page, GameEvent e, string label, string[] pieceLabels, Piece[] pieces,
            List<Area> areas, List<Kind> kinds, ConfigEntry<bool> glow, string glowLabel, ConfigEntry<bool> block, string blockLabel,
            Func<bool> eventOff, Func<bool> decorationsCanShow)
        {
            EventRows(page, e, label);
            string s = e.Name;
            page.Heading(s, "Parts of the event");
            for (int i = 0; i < pieces.Length; i++)
            {
                page.Choice(s, pieces[i].Key, PieceMode.Event, pieces[i].Label, pieces[i].Entry.Description.Description, labels: pieceLabels);
            }
            page.Heading(s, "Areas");
            for (int i = 0; i < areas.Count; i++)
            {
                page.Toggle(s, areas[i].Key, true, areas[i].Label, areas[i].Entry.Description.Description);
            }
            page.Heading(s, "Kinds of decorations");
            for (int i = 0; i < kinds.Count; i++)
            {
                page.Toggle(s, kinds[i].Key, true, kinds[i].Label, kinds[i].Entry.Description.Description);
            }
            page.Toggle(s, "CandleGlow", true, glowLabel, glow.Description.Description);
            page.Toggle(s, "BlockTheWay", true, blockLabel, block.Description.Description);

            Func<bool> eventNotOff = () => !eventOff();
            for (int i = 0; i < pieces.Length; i++)
            {
                page.EnableWhen(s, pieces[i].Key, eventNotOff);
            }
            for (int i = 0; i < areas.Count; i++)
            {
                page.EnableWhen(s, areas[i].Key, decorationsCanShow);
            }
            for (int i = 0; i < kinds.Count; i++)
            {
                page.EnableWhen(s, kinds[i].Key, decorationsCanShow);
            }
            page.EnableWhen(s, "CandleGlow", decorationsCanShow);
            page.EnableWhen(s, "BlockTheWay", decorationsCanShow);
        }

        // The line at the top of a tab while the game's own events setting is off (game 1.014; the game's Settings row "Event
        // Decorations"): then no event shows, whatever the mod's settings say (Events), and the line says so, with a button
        // beside it that switches the setting back on as the game's row does (Events.SwitchGameOn). The game shows its row
        // only while an event is on by its dates, so outside them the player had no way back but this. A button row of the
        // window library (its label the line, as one word of the mod's for every tab: EdWords.GameSwitchOff), shown only
        // while the setting is off: the window asks twice a second and takes it away or brings it back when that changes,
        // from the game's own row or from this button. A notice row (the user, 2026-12-19: it must stand out): a warm band
        // across the column, the line in the warm colour (the library's Button notice:). Its button works in the main menu
        // too (outsideGame:; the library greys every other button outside a game): the game's own Settings window, open
        // there, switches the same setting with the same call, and the game reads it when a save loads (Events.SwitchGameOn).
        private static void GameSwitchRow(SettingsPage page, string section)
        {
            // the row's own label is a short fixed name: the translation keys of its description and button word are made from it
            // (button.game_events_setting.*), so a later rewording of the line (its word) leaves them as they are; the line drawn
            // is the word
            page.Button(section, GameSwitchRowName,
                "The game's own setting \"Event Decorations\" (in its Settings window, shown there only while an event is on) is off, so " +
                "no event shows: no decorations, ghost, zombie head, Santa hats or snow, whatever is set here. The button switches it " +
                "back on, as that row does.",
                Events.SwitchGameOn, "Turn it back on", visible: GameSwitchOff, notice: true, outsideGame: true);
            page.LastRowSays(EdWords.GameSwitchOff);
        }

        internal static bool GameSwitchOff() => !Events.GameSwitchOn();

        // The line's rows' own label (their keys; tests find them by it): never shown, the word is.
        internal const string GameSwitchRowName = "Game events setting";

        // An event's mode and its own dates; the dates only count with the mode on Auto, so greyed otherwise.
        private static void EventRows(SettingsPage page, GameEvent e, string label)
        {
            GameSwitchRow(page, e.Name);
            page.Choice(e.Name, "Mode", EventMode.Auto, label, e.Mode.Description.Description, labels: ModeLabels);
            // A date box takes digits and the dash, five characters ("24-10"), and what isn't a day of the year when the
            // typing ends is refused: the box says again what it held (the user typed "11-1A" into 1.0.0's free text box
            // and it stayed, 2026-11-19).
            page.Text(e.Name, "Start", "", "Your own dates: from (day-month)", e.Start.Description.Description, allowed: DateChars, limit: DateLength, accept: GameEvent.TypedDate);
            page.Text(e.Name, "End", "", "Your own dates: to (day-month)", e.End.Description.Description, allowed: DateChars, limit: DateLength, accept: GameEvent.TypedDate);
            Func<bool> auto = () => e.Mode.Value == EventMode.Auto;
            page.EnableWhen(e.Name, "Start", auto);
            page.EnableWhen(e.Name, "End", auto);
        }

        // The "On today" line: what of Halloween shows today, e.g. "Halloween: decorations, ghost, zombie head" or
        // "Halloween: off"; with the mod off, the game's own answer, said as such; with the game's own events setting off,
        // every event off and that said after it. In the game's language: its words are
        // the mod's own (EdWords), and the event's name in it the window's (its tab's), so the line names it as the tab
        // beside it does.
        internal static string Today()
        {
            bool mod = Plugin.Enabled.Value;
            GameEvent h = Events.Halloween;
            bool hToday = mod ? h.IsOn() : Events.GameDates(h); // the event itself, by its mode and dates
            string halloween = EventLine(h, "section.halloween", mod,
                Join(Part(mod ? Halloween.DecorationsOn() : hToday, EdWords.TodayDecorations),
                     Part(mod ? Halloween.PieceOn(Halloween.Ghost) : hToday, EdWords.TodayGhost),
                     Part(mod ? Halloween.PieceOn(Halloween.ZombieHead) : hToday, EdWords.TodayZombieHead)));
            GameEvent c = Events.Christmas;
            bool cToday = mod ? c.IsOn() : Events.GameDates(c);
            string christmas = EventLine(c, "section.christmas", mod,
                Join(Part(mod ? Christmas.DecorationsOn() : cToday, EdWords.TodayDecorations),
                     Part(mod ? Christmas.PieceOn(Christmas.SantaHats) : cToday, EdWords.TodaySantaHats),
                     Part(mod ? Christmas.PieceOn(Christmas.Snow) : cToday, EdWords.TodaySnow)));
            string s = EdWords.TodayTwoEvents.Format(halloween, christmas);
            // the game's own events setting off: every event off (each part says "off" above), and the line says why, with the
            // mod on or off (the setting decides before the mod's settings or the game's dates)
            if (!Events.GameSwitchOn())
            {
                return EdWords.TodayGameSwitchOff.Format(s);
            }
            return mod ? s : EdWords.TodayGameDates.Format(s);
        }

        // One event's part of the line: "Halloween: decorations, ghost", with the remark when its own dates don't count.
        private static string EventLine(GameEvent e, string sectionKey, bool mod, string what)
        {
            string s = EdWords.TodayEvent.Format(Texts.Of(Texts.Api, sectionKey, e.Name), what);
            return mod && e.DatesDontCount() ? EdWords.TodayNote.Format(s, EdWords.TodayDatesDontCount.Text) : s;
        }

        // A part that shows today: its name; null: it doesn't. (A part shows only while the event is on, so the line
        // never names one beside "off".)
        private static string Part(bool on, Word name) => on ? name.Text : null;

        private static string Join(string a, string b, string c)
        {
            string s = a;
            if (b != null) s = s == null ? b : EdWords.TodayAnd.Format(s, b);
            if (c != null) s = s == null ? c : EdWords.TodayAnd.Format(s, c);
            return s ?? EdWords.TodayOff.Text;
        }
    }
}
