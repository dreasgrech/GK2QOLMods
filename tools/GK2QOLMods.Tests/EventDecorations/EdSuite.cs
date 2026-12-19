extern alias EDasm;
using System.Collections;
using BepInEx.Bootstrap;
using GK2ModTestBench;
using ED = EDasm::GK2EventDecorations;
using UI = EDasm::GK2DreasUI;

namespace GK2QOLMods.Tests
{
    // GK2 Event Decorations in the game: the suite, its holds and its tests in run order. The tests are in the files
    // beside this one, a group each; EdRun is what a run holds, EdWorld how the world is read.
    //
    // The first two groups only look (the mod as it started, the player's own settings as found). Every test after
    // them changes settings, each starting from the same known ones (EdRun.Arrange) and leaving those behind, so any
    // one of them, or any group, runs alone; the player's own settings come back at the end of the run, also when it
    // is ended from outside (the holds). Nothing is saved: the cfg file is not written during a run, and the
    // decorations are scenery that no save holds.
    //
    // What these tests don't reach is listed in docs/event-decorations-tests.md with the reason for each.
    internal static class EventDecorationsTests
    {
        internal const string ModGuid = EdRun.ModGuid;

        private const string Mod = "The mod", Found = "As the player has it", Dates = "The player's own dates", Told = "What the game is told",
            World = "The decorations in the world", Ghost = "The ghost", Window = "The options window", Languages = "Languages",
            Pictures = "Pictures (BepInEx\\GK2-ed-pictures)", PagePictures = "Page pictures (BepInEx\\GK2-page-pictures)", Others = "Other mods and later games";

        // Nothing of the mod's own types is touched here: the suite is added whether the mod is installed or not, and
        // a method that names the mod's types is only compiled when it first runs.
        internal static void Register()
        {
            TestSuite s = TestBench.Suite(ModGuid, "GK2 Event Decorations");
            s.CanStart = () => Chainloader.PluginInfos.ContainsKey(ModGuid) ? null : "GK2 Event Decorations isn't installed";

            // Ended in reverse: the camera given back, the window closed, the game's language and the windows' back,
            // the season the calendar's again, then the settings (and with them the world), the log's listener last.
            s.AddHold("the mod's log, listened to", EdRun.BeginListen, EdRun.EndListen);
            s.AddHold("the player's settings", EdRun.HoldSettings, EdRun.GiveSettingsBack);
            s.AddHold("the game's own dates, which the tests can turn", EdRun.BeginSeason, EdRun.EndSeason);
            // the game's settings file: a save of it skipped while a test holds it (the options window's button saves as the game's row does)
            s.AddHold("the game's settings file, never written by a test", EdRun.BeginGameSettingsFile, EdRun.EndGameSettingsFile);
            s.AddHold("the language of the mod's windows", EdHolds.KeepLanguage, EdHolds.LanguageBack);
            // the game's own language (the layout test and the window's pictures switch it, unsaved, for its fonts)
            s.AddHold("the game's language", EdGameLanguage.Keep, EdGameLanguage.Back);
            s.AddHold("the options window, closed again", EdHolds.Nothing, EdHolds.CloseWindow);
            // the world camera moved for the pictures, its brain off, the HUD hidden: given back first
            s.AddHold("the game's camera", EdCamera.Hold, EdCamera.Give);
            // the time of day and the lighting shown for the page pictures (EdPagePictures), put back; their folder a run's own
            s.AddHold("the game's time of day and lighting, shown for the page pictures", EdPagePictures.NewRun, EdTime.GiveBack);
            s.BeforeRun = run => EdHolds.Before();
            s.AfterEach = test => EdHolds.Between();

            s.Add(Mod, "the mod is running and knows the game's events", EdStartTests.Running);
            s.Add(Mod, "every game method the mod changes carries its patch", EdStartTests.Patched);
            s.Add(Mod, "every setting is in the cfg, and has a row in the options window or is kept to the cfg on purpose", EdStartTests.Settings);
            s.Add(Mod, "nothing of the mod's at warning level or above in this session's log", EdStartTests.SessionLog);

            s.Add(Found, "the game's answer to \"is it Halloween\" is what the settings say", EdStartTests.Gate);
            s.Add(Found, "the game's own dates can still be asked past the mod, and the way past closes again", EdStartTests.PastTheMod);
            s.Add(Found, "the decorations are up or down in the world as the settings say", EdStartTests.InTheWorld);
            s.Add(Found, "the mod's areas and kinds are the ones the game's decorations were audited for", EdStartTests.AreasAndKinds);

            s.Add(Dates, "the player's own dates decide while Halloween is By date, and only then", EdDateTests.Count);
            s.Add(Dates, "the first and the last day count", EdDateTests.Ends);
            s.Add(Dates, "dates may run past the new year", EdDateTests.NewYear);
            s.Add(Dates, "what is read as a date and what isn't; one date alone", EdDateTests.Forms);
            s.Add(Dates, "a settings file of 1.0.0 keeps its days: its month-day dates turned to day-month once (scratch files)", EdDateTests.Upgrade);

            s.Add(Told, "the tests can make the game's own dates say Halloween or not", EdAnswerTests.Force);
            s.Add(Told, "every combination of the settings: the gate, the decorations at a load, the zombie head, the ghost's rows, \"On today\"", EdAnswerTests.Table);
            s.Add(Told, "no part's setting reaches another: each of the three on Never while the other two show", EdAnswerTests.Leaks);
            s.Add(Told, "the zombie head is swapped by the game's own table, and only by it", EdAnswerTests.Head);
            s.Add(Told, "Christmas (game 1.014): the gate, the decorations' condition, the Santa hats and the snow row hear what its settings say", EdChristmasTests.Told);
            s.Add(Told, "Christmas's and Halloween's head tables together: the game's order, each part takes away its own table only", EdChristmasTests.Heads);

            s.Add(World, "put up and taken down at once by the setting, nothing of them in the save", EdWorldTests.UpAndDown);
            s.Add(World, "with every switch on the mod leaves them as the game made them", EdWorldTests.AsTheGameMakesThem);
            s.Add(World, "the game's decorations are laid out as the switches expect: every group an area, every item a kind", EdWorldTests.Layout);
            s.Add(World, "each area's switch hides its own group and nothing else", EdWorldTests.Areas);
            s.Add(World, "each kind's switch hides its own items in every area and nothing else; the bats", EdWorldTests.Kinds);
            s.Add(World, "an area and a kind switched off together, and put back one by one", EdWorldTests.AreaAndKind);
            s.Add(World, "the glow switch puts the lights out and leaves the decorations", EdWorldTests.Glow);
            s.Add(World, "\"block the way\" off lets the keeper through and leaves the bats' zones working", EdWorldTests.BlockTheWay);
            s.Add(World, "with the mod switched off the game decides, and what it puts up is as it made it", EdWorldTests.ModOff);
            s.Add(World, "what decides whether they are up: Never, Always, the player's dates, the game's dates", EdWorldTests.WhatDecides);
            s.Add(World, "at a load the game asks the mod, and the areas are switched before the world is built", EdWorldTests.AtALoad);
            s.Add(World, "after a load, decorations that don't match the settings are said and put right", EdWorldTests.AfterALoad);
            s.Add(World, "up and down many times over leaves nothing behind", EdWorldTests.ManyTimes);
            s.Add(World, "what was switched stays so while the game runs on (seven seconds)", EdWorldTests.Stays);
            s.Add(World, "Christmas's decorations: up and down by the setting, each area, kind, Santa's shadow, glow and blocking switch", EdChristmasTests.World);
            s.Add(World, "the game's own events switch (game 1.014) off: nothing of any event shows, By date, Always or the player's own dates; on: as the settings say", EdChristmasTests.GameSwitch);

            s.Add(Ghost, "the ghost's script and its two rows in the balance hear what the Ghost setting says", EdGhostTests.Told);
            s.Add(Ghost, "told to start its evening, the ghost goes out only when the mod says Halloween, and its next step without takes it home", EdGhostTests.Walks);
            s.Add(Ghost, "a ghost left standing in the village while Halloween is off is sent home, and only then", EdGhostTests.SentHome);
            s.Add(Ghost, "before a save is written, a ghost on its walk home or standing at that walk's end is put home; on its night walk or anywhere else it is left", EdGhostTests.BeforeSave);

            s.Add(Window, "the page: its tabs, its rows in order, its choices, its two lines", EdWindowTests.ThePage);
            s.Add(Window, "which rows are greyed when", EdWindowTests.Greyed);
            s.Add(Window, "the window opens over the game with both tabs drawn, and closes into the game", EdWindowTests.Opens);
            s.Add(Window, "a switch pressed in the window changes the world under it at once", EdWindowTests.Pressed);
            s.Add(Window, "Defaults sets the Halloween tab back, after asking", EdWindowTests.Defaults);
            s.Add(Window, "\"On today\" and Status say what is so", EdWindowTests.Lines);
            s.Add(Window, "the date boxes take digits and the dash, and refuse what is no day of the year", EdWindowTests.DateBoxes);
            s.Add(Window, "the game's events switch off: a notice line and a button at the top of every tab, only then; the button works outside a game too (the main menu, as the window's rules take it there) and turns the switch on as the game's row does (its settings file held), and the decorations come back", EdWindowTests.GameSwitchLine);

            s.Add(Languages, "every shipped language is found and read without a complaint, with a current line for every word", EdLanguageTests.Files);
            s.Add(Languages, "in every language each row has its text and the sentences are translated", EdLanguageTests.Words);
            s.Add(Languages, "in the game's own language every character of the window has a glyph", EdLanguageTests.Glyphs);
            s.Add(Languages, "in every language of the game, in its own font, every text of the window fits its box and every character has a glyph; \"On today\" and Status in their longest cases (BepInEx\\GK2-ed-text-room.tsv)", EdLayoutTests.EveryLanguage);

            s.Add(Pictures, "Christmas's decorations, area by area, pictured from the world camera; each area's group switched off changes its picture, the world held still", EdPictureTests.World).HidesBench = true;
            s.Add(Pictures, "Santa's shadow: its trigger as the game set it, and its flyover fired, pictured while it crosses and put back", EdPictureTests.Santa).HidesBench = true;
            s.Add(Pictures, "a townsperson whose head Christmas swaps (124, 660) wears the Santa hat, pictured", EdPictureTests.Hats).HidesBench = true;
            s.Add(Pictures, "the options window's Christmas tab in English, German and Japanese, pictured at the top and at the end", EdPictureTests.Window).HidesBench = true;

            // The store pages' pictures (tools/page-pictures.py makes the media files from their folder): picture makers, not
            // checks of the mod; each checks only that its pictures were written and that what it changed is put back
            s.Add(PagePictures, "the store page's village square at dusk, Christmas only: the time chosen by a luminance sweep, one view on the Village group's middle Christmas tree", EdPagePictures.Village).HidesBench = true;
            s.Add(PagePictures, "the store page's tavern front at dusk, one view twice: Christmas only, and Christmas with Halloween's decorations", EdPagePictures.Tavern).HidesBench = true;
            s.Add(PagePictures, "the store page's tavern inside with Christmas, in the game's indoor lighting", EdPagePictures.TavernInside).HidesBench = true;
            s.Add(PagePictures, "the store page's zombie in a Santa hat (head 1050 or 1051), when one is loaded at the keeper's grounds", EdPagePictures.Zombie).HidesBench = true;
            s.Add(PagePictures, "the store page's options window: the Christmas tab, and the General tab with the game's events switch off (its notice line)", EdPagePictures.Window).HidesBench = true;

            s.Add(Others, "with GK2 Mod Framework: its Settings button opens the mod's own window", EdOtherTests.ModsMenu);
            s.Add(Others, "an event a later game adds is left to the game: named, not switched (a made-up one)", EdOtherTests.LaterEvent);

            s.AddLast("nothing went wrong in the mod during the run but what the tests provoked", EdClosingTests.NoFaults);
            s.AddVeryLast("the player's settings, the decorations, the ghost and the game are as the run found them", EdClosingTests.AsFound);
        }
    }

    // The suite's hooks and the two holds that aren't EdRun's.
    internal static class EdHolds
    {
        private static string languageWas;
        private static bool languageKept;

        internal static void Nothing()
        {
        }

        internal static void KeepLanguage()
        {
            languageWas = UI.Texts.LanguageOverride;
            languageKept = true;
        }

        // The language the run found the mod's windows in (null: the game's own), for the test that needs that one.
        internal static void GameLanguage()
        {
            if (!languageKept || UI.Texts.LanguageOverride == languageWas) return;
            UI.Texts.LanguageOverride = languageWas;
            UI.Texts.Forget();
        }

        internal static void LanguageBack()
        {
            if (!languageKept) return;
            languageKept = false;
            if (UI.Texts.LanguageOverride == languageWas) return;
            UI.Texts.LanguageOverride = languageWas;
            UI.Texts.Forget();
        }

        internal static void CloseWindow()
        {
            EdLayoutTests.PutBackValue(); // an info row the layout test shows its cases in: its own value again
            UI.OptionsWindow.TestOutsideGame = false; // the window's rules as outside a game (GameSwitchLine): back to the owner's own check
            if (UI.OptionsWindow.IsOpen) UI.OptionsWindow.TestClose(back: true);
        }

        // Before the suite's first test: what the game's dates say and whether they can be turned, and what the run
        // finds (for the last check). A mod that didn't start is the first test's failure, and every other test's skip.
        internal static IEnumerator Before()
        {
            if (ED.Plugin.Status != "Active") yield break;
            EdRun.ProbeSeason();
            EdClosingTests.Remember();
            yield return null;
        }

        // Between tests, also after one that threw: no expectation, no window, no deaf mod and no held settings file of the
        // game's carried into the next.
        internal static IEnumerator Between()
        {
            EdRun.ForgetExpectations();
            EdRun.Attach();
            EdRun.LetGameSettingsFileGo();
            CloseWindow();
            yield break;
        }
    }
}
