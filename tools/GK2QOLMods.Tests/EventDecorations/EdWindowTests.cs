extern alias EDasm;
using System;
using System.Collections;
using System.Collections.Generic;
using GK2ModTestBench;
using LazyBearTechnology;
using UnityEngine;
using ED = EDasm::GK2EventDecorations;
using UI = EDasm::GK2DreasUI;

namespace GK2QOLMods.Tests
{
    // The mod's options: its page of rows, which of them are greyed when, the window itself opened over the game and
    // closed again, a switch pressed in it, Defaults, and the two lines that say what the mod is doing. The window is
    // the library's (lib\GK2DreasUI, with tests of its own in GK2 Donkey API's suite); what is tested here is this
    // mod's use of it. A test can't click: a switch is pressed through its own button, Defaults and a step back
    // through the window's own entry points for them.
    internal static class EdWindowTests
    {
        private const string General = "General", Halloween = "Halloween";
        private static readonly string[] Parts = { "Decorations", "Ghost", "ZombieHead" };
        private static readonly string[] Extras = { "CandleGlow", "BlockTheWay" };

        private static string ShownName(UI.SettingsPage.Row r) => r.ShownSection ?? r.Section;

        private static UI.SettingsPage.Row Row(UI.SettingsPage page, string key) => page.RowOfKey(key == "Enabled" ? General : Halloween, key);

        // Where every window test starts: no window open. The run itself begins with the keeper free, so none is; one
        // of ours left open is closed here, and a window of the game's opened while the run goes on is waited for.
        // `Clear` says whether the screen is free.
        internal static bool Clear;

        internal static IEnumerator Free()
        {
            if (UI.OptionsWindow.IsOpen) UI.OptionsWindow.TestClose(back: true);
            Wait free = Test.Until(() => LazyWindowsStackController.ActiveWindow == null && !UI.OptionsWindow.IsOpen, 10f);
            yield return free;
            Clear = free.Met;
            if (!Clear) Test.Warn("a window of the game's was opened while the run went on and stayed open for 10 s: the options window can't open over it; not tested");
        }

        private static bool ControlsFree() => MainGame.PlayerController != null && MainGame.PlayerController.IsControlEnabledByType(TakenControlType.ByUI);

        // ------------------------------------------------------------------ the page

        internal static IEnumerator ThePage()
        {
            if (!EdRun.Ready()) yield break;
            UI.SettingsPage page = EdRun.Page();
            if (page == null)
            {
                Test.Fail("the mod made no settings page");
                yield break;
            }
            // the rows in the window's order, by this test's own list: a key, or # and a heading; each tab first the line about the
            // game's own events setting (a button row, shown only while that setting is off: GameSwitchLine)
            string line = "button:" + ED.OptionsPage.GameSwitchRowName;
            var want = new List<string> { line, "Enabled", "info:Status", "info:On today", line, "Mode", "Start", "End", "#Parts of the event" };
            want.AddRange(Parts);
            want.Add("#Areas");
            want.AddRange(EdWorld.AreaKeys);
            want.Add("#Kinds of decorations");
            want.AddRange(EdWorld.KindKeys);
            want.Add(EdWorld.BatsKey);
            want.AddRange(Extras);
            // the Christmas tab (game 1.014), as Halloween's: its mode and dates, its three parts, its areas and kinds (Santa's shadow
            // the last kind), glow and blocking
            want.AddRange(new[] { line, "Mode", "Start", "End", "#Parts of the event", "Decorations", "SantaHats", "Snow", "#Areas" });
            foreach (ED.Area a in ED.Christmas.Areas) want.Add(a.Key);
            want.Add("#Kinds of decorations");
            foreach (ED.Kind k in ED.Christmas.Kinds) want.Add(k.Key);
            want.AddRange(Extras);
            var have = new List<string>();
            var sections = new List<string>();
            var poor = new List<string>();
            foreach (UI.SettingsPage.Row r in page.Rows)
            {
                if (!page.InOptions(r)) continue;
                if (!sections.Contains(ShownName(r))) sections.Add(ShownName(r));
                have.Add(r.Entry != null ? r.Entry.Definition.Key : r.RowKind == UI.SettingsPage.RowKind.Info ? "info:" + r.Label : r.RowKind == UI.SettingsPage.RowKind.Button ? "button:" + r.Label : "#" + r.Label);
                if (string.IsNullOrEmpty(r.Label)) poor.Add("a row without a name");
                else if (r.Entry != null && (r.Description ?? "").Length < 20) poor.Add($"'{r.Label}' has no description");
            }
            Test.Check(string.Join(", ", sections) == General + ", " + Halloween + ", Christmas", $"its tabs: {string.Join(", ", sections)}");
            Test.Check(string.Join("|", have) == string.Join("|", want), $"its {have.Count} rows are the {want.Count} expected, in order{(string.Join("|", have) == string.Join("|", want) ? "" : ": " + string.Join(", ", have))}");
            Test.Check(poor.Count == 0, $"every row has a name, every setting a description{EdWorld.Some(poor)}");
            yield return null;

            UI.SettingsPage.Row mode = Row(page, "Mode");
            var choices = new List<string>();
            if (mode != null && mode.ChoiceLabels != null) choices.Add(string.Join("/", mode.ChoiceLabels));
            foreach (string p in Parts)
            {
                UI.SettingsPage.Row r = Row(page, p);
                if (r != null && r.ChoiceLabels != null) choices.Add(string.Join("/", r.ChoiceLabels));
            }
            Test.Check(string.Join("; ", choices) == "By date/Always/Never; With Halloween/Never; With Halloween/Never; With Halloween/Never",
                $"the choices say what they do, in the cfg's order (Auto, On, Off for Halloween; Event, Off for a part, which has no Always): {string.Join("; ", choices)}");
            string status = null, today = null;
            foreach (UI.SettingsPage.Row r in page.Rows)
            {
                if (r.RowKind != UI.SettingsPage.RowKind.Info || r.InfoValue == null) continue;
                if (r.Label == "Status") status = r.InfoValue();
                if (r.Label == "On today") today = r.InfoValue();
            }
            Test.Check(status == ED.Plugin.StatusShown() && today == ED.OptionsPage.Today(), $"its two lines read: Status \"{status}\", On today \"{today}\"");
        }

        // ------------------------------------------------------------------ what is greyed when

        // The rows whose "usable" isn't what the rule gives.
        // The rows of General and one event's tab (Halloween's unless said): each tab is checked on its own (game 1.014 added
        // Christmas's, whose rows follow its own mode).
        private static List<string> Wrong(UI.SettingsPage page, Func<string, bool> rule, string tab = "Halloween")
        {
            var wrong = new List<string>();
            foreach (UI.SettingsPage.Row r in page.Rows)
            {
                if (r.Entry == null || !page.InOptions(r)) continue;
                string section = r.Entry.Definition.Section;
                if (section != "General" && section != tab) continue;
                string key = r.Entry.Definition.Key;
                bool usable = UI.OptionsWindow.Usable(r), should = rule(key);
                if (usable != should) wrong.Add($"{key} is {(usable ? "usable" : "greyed")}");
            }
            return wrong;
        }

        private static bool IsDate(string key) => key == "Start" || key == "End";
        private static bool IsPart(string key) => Array.IndexOf(Parts, key) >= 0;
        private static bool IsDetail(string key) => !IsDate(key) && !IsPart(key) && key != "Mode" && key != "Enabled"; // the areas, the kinds, the glow, the blocking

        internal static IEnumerator Greyed()
        {
            if (!EdRun.Ready()) yield break;
            UI.SettingsPage page = EdRun.Page();
            if (page == null)
            {
                Test.Fail("the mod made no settings page");
                yield break;
            }
            EdRun.Arrange();
            try
            {
                EdRun.Season(false);
                ED.Events.Halloween.Mode.Value = ED.EventMode.Auto;
                ED.Halloween.Decorations.Value = ED.PieceMode.Event;
                List<string> w = Wrong(page, key => true);
                Test.Check(w.Count == 0, $"Halloween by date, the parts following it: every row can be used{EdWorld.Some(w)}");
                ED.Events.Halloween.Mode.Value = ED.EventMode.On;
                w = Wrong(page, key => !IsDate(key));
                bool up = EdWorld.Up;
                Test.Check(w.Count == 0, $"Halloween on Always: only the two dates are greyed (they count By date){EdWorld.Some(w)}");
                ED.Events.Halloween.Mode.Value = ED.EventMode.Off;
                w = Wrong(page, key => key == "Mode" || key == "Enabled");
                Test.Check(w.Count == 0, $"Halloween on Never: everything of it is greyed but the choice itself{EdWorld.Some(w)}");
                yield return null;
                ED.Events.Halloween.Mode.Value = ED.EventMode.Auto;
                ED.Halloween.Decorations.Value = ED.PieceMode.Off;
                w = Wrong(page, key => !IsDetail(key));
                Test.Check(w.Count == 0, $"the decorations on Never: their areas, kinds, glow and blocking are greyed, nothing else{EdWorld.Some(w)}");
                ED.Halloween.Decorations.Value = ED.PieceMode.Event;
                w = Wrong(page, key => true);
                Test.Check(w.Count == 0, $"the decorations with Halloween again: all usable again{EdWorld.Some(w)}");
                ED.Halloween.Decorations.Value = ED.PieceMode.Off;
                ED.Plugin.Enabled.Value = false;
                w = Wrong(page, key => key == "Enabled");
                Test.Check(w.Count == 0, $"\"Mod enabled\" off: every row is greyed but that switch{EdWorld.Some(w)}");
                ED.Plugin.Enabled.Value = true;
                Test.Info($"(with Halloween on Always the decorations following it were {(up ? "up" : "down")})");
                // the Christmas tab (game 1.014), the same rules on its own rows
                EdRun.Arrange();
                Test.Check(Wrong(page, key => key == "Mode" || key == "Enabled", "Christmas").Count == 0, $"Christmas on Never: everything of it is greyed but the choice itself{EdWorld.Some(Wrong(page, key => key == "Mode" || key == "Enabled", "Christmas"))}");
                ED.Events.Christmas.Mode.Value = ED.EventMode.Auto;
                ED.Christmas.Decorations.Value = ED.PieceMode.Event;
                EdRun.Season(false);
                Test.Check(Wrong(page, key => true, "Christmas").Count == 0, $"Christmas by date, its decorations following it: every row can be used{EdWorld.Some(Wrong(page, key => true, "Christmas"))}");
                ED.Events.Christmas.Mode.Value = ED.EventMode.On;
                Test.Check(Wrong(page, key => !IsDate(key), "Christmas").Count == 0, $"Christmas on Always: only its two dates are greyed{EdWorld.Some(Wrong(page, key => !IsDate(key), "Christmas"))}");
            }
            finally
            {
                EdRun.Arrange();
            }
        }

        // ------------------------------------------------------------------ the window

        internal static IEnumerator Opens()
        {
            if (!EdRun.Ready()) yield break;
            UI.SettingsPage page = EdRun.Page();
            if (page == null)
            {
                Test.Fail("the mod made no settings page");
                yield break;
            }
            yield return Free();
            if (!Clear) yield break;
            EdRun.Arrange();
            bool pausedBefore = MainGame.IsGamePaused;
            try
            {
                UI.OptionsWindow.Open(page);
                yield return Test.Frames(2);
                Test.Check(UI.OptionsWindow.IsShown && UI.GameWindowAside.ControlsTaken, "the options window opens over the game and holds the controls");
                if (!UI.OptionsWindow.IsShown) yield break;
                Test.Check(MainGame.IsGamePaused, "the game is paused under it, as under the game's own windows");
                Test.Check(UI.OptionsWindow.TestDrawn && UI.OptionsWindow.TestScale >= 0.5f, $"it is drawn and fits the screen (scale {UI.OptionsWindow.TestScale:0.##})");
                string sections = UI.OptionsWindow.TestSections();
                Test.Check(sections == General + ", " + Halloween + ", Christmas", $"its tabs are the page's: {sections}");

                foreach (string name in new[] { General, Halloween })
                {
                    UI.OptionsWindow.TestShowSection(name);
                    yield return Test.Frames(1);
                    int shown = 0, undrawn = 0;
                    foreach (UI.SettingsPage.Row r in page.Rows)
                    {
                        if (!page.InOptions(r) || ShownName(r) != name || (r.Visible != null && !r.Visible())) continue;
                        shown++;
                        if (UI.OptionsWindow.TestRowObject(r) == null) undrawn++;
                    }
                    string outside = UI.OptionsWindow.TestOutside();
                    Test.Check(UI.OptionsWindow.TestRowCount == shown && undrawn == 0 && UI.OptionsWindow.TestGameRows() == 0 && outside == null,
                        $"{name}: its {shown} rows are drawn ({UI.OptionsWindow.TestRowCount} in the window, {undrawn} missing), inside the column ({outside ?? "nothing outside"})");
                    Test.Info($"{name}: its rows take {UI.OptionsWindow.TestRowsHeight:0} of {UI.OptionsWindow.TestRowsRoom:0} px{(UI.OptionsWindow.TestRowsHeight > UI.OptionsWindow.TestRowsRoom + 0.5f ? ": it scrolls" : "")}");
                }

                // the line at the bottom says what a row does, and why a greyed one can't be used
                UI.SettingsPage.Row village = Row(page, "Village");
                string says = UI.OptionsWindow.TestDescription(village), text = UI.Texts.Desc(village);
                Test.Check(!string.IsNullOrEmpty(text) && says.StartsWith(text, StringComparison.Ordinal) && says.Length > text.Length,
                    $"the line at the bottom for a greyed row (the village, the decorations on Never) is its description and why it can't be used: \"{says}\"");

                UI.OptionsWindow.TestStepBack();
                yield return Test.Frames(2);
                Test.Check(!UI.OptionsWindow.IsOpen && LazyWindowsStackController.ActiveWindow == null && ControlsFree(), "a step back (Escape) closes it into the game, the controls given back");
                Test.Check(MainGame.IsGamePaused == pausedBefore, $"and the game {(pausedBefore ? "is paused as before" : "runs again")}");
            }
            finally
            {
                if (UI.OptionsWindow.IsOpen) UI.OptionsWindow.TestClose(back: true);
                EdRun.Arrange();
            }
        }

        private static bool Press(UI.SettingsPage.Row row)
        {
            GameObject go = UI.OptionsWindow.TestRowObject(row);
            Transform sw = go != null ? go.transform.Find(UI.UiOwner.NamePrefix + "options switch") : null;
            UnityEngine.UI.Button button = sw != null ? sw.GetComponent<UnityEngine.UI.Button>() : null;
            if (button == null) return false;
            button.onClick.Invoke();
            return true;
        }

        internal static IEnumerator Pressed()
        {
            if (!EdRun.Ready()) yield break;
            UI.SettingsPage page = EdRun.Page();
            if (page == null)
            {
                Test.Fail("the mod made no settings page");
                yield break;
            }
            yield return Free();
            if (!Clear) yield break;
            EdRun.Arrange();
            try
            {
                ED.Halloween.Decorations.Value = ED.PieceMode.Event;
                yield return null;
                EdWorld.Survey s = EdWorld.Look();
                Transform group = s != null ? s.Group("HalloweenVillage") : null;
                if (group == null)
                {
                    Test.Fail("the decorations didn't go up, or have no village group");
                    yield break;
                }
                UI.OptionsWindow.Open(page);
                yield return Test.Frames(2);
                if (!UI.OptionsWindow.IsShown)
                {
                    Test.Fail("the options window didn't open");
                    yield break;
                }
                UI.OptionsWindow.TestShowSection(Halloween);
                yield return Test.Frames(1);
                UI.SettingsPage.Row village = Row(page, "Village");
                bool pressed = Press(village);
                yield return Test.Frames(1);
                Test.Check(pressed && !EdRun.Switch("Village").Value && !group.gameObject.activeSelf,
                    $"the village's switch pressed in the window, the game paused under it: the setting is off ({!EdRun.Switch("Village").Value}) and the village's decorations are gone at once ({!group.gameObject.activeSelf})");
                pressed = Press(village); // the row may have been drawn again: found again by Press
                yield return Test.Frames(1);
                Test.Check(pressed && EdRun.Switch("Village").Value && group.gameObject.activeSelf, "pressed again: on, and they are back");

                // a choice changed under the open window: the rows it rules grey at once, and the world follows
                ED.Halloween.Decorations.Value = ED.PieceMode.Off;
                UI.OptionsWindow.TestRefresh();
                yield return Test.Frames(1);
                bool greyed = UI.OptionsWindow.TestRowGreyed(village), down = !EdWorld.Up;
                ED.Halloween.Decorations.Value = ED.PieceMode.Event;
                UI.OptionsWindow.TestRefresh();
                yield return Test.Frames(1);
                Test.Check(greyed && down && !UI.OptionsWindow.TestRowGreyed(village) && EdWorld.Up,
                    $"the decorations set to Never with the window open: the village's row greys ({greyed}) and they come down ({down}); to Always: usable again and up ({EdWorld.Up})");
                ED.Events.Halloween.Mode.Value = ED.EventMode.Auto;
                UI.OptionsWindow.TestRefresh();
                yield return Test.Frames(1);
                bool usable = !UI.OptionsWindow.TestRowGreyed(Row(page, "Start")) && !UI.OptionsWindow.TestRowGreyed(Row(page, "End"));
                ED.Events.Halloween.Mode.Value = ED.EventMode.On;
                UI.OptionsWindow.TestRefresh();
                yield return Test.Frames(1);
                Test.Check(usable && UI.OptionsWindow.TestRowGreyed(Row(page, "Start")) && UI.OptionsWindow.TestRowGreyed(Row(page, "End")), $"Halloween set to By date: the two date rows can be used ({usable}); set to Always: they grey");
                UI.OptionsWindow.TestStepBack();
                yield return Test.Frames(2);
                Test.Check(!UI.OptionsWindow.IsOpen && ControlsFree(), "closed again, the controls given back");
            }
            finally
            {
                if (UI.OptionsWindow.IsOpen) UI.OptionsWindow.TestClose(back: true);
                EdRun.Arrange();
            }
        }

        internal static IEnumerator Defaults()
        {
            if (!EdRun.Ready()) yield break;
            UI.SettingsPage page = EdRun.Page();
            if (page == null)
            {
                Test.Fail("the mod made no settings page");
                yield break;
            }
            yield return Free();
            if (!Clear) yield break;
            EdRun.Arrange();
            try
            {
                EdRun.Season(false);
                // away from the defaults: a choice, a part, an area, a kind, the glow; and the cfg-only fix
                ED.Events.Halloween.Mode.Value = ED.EventMode.On;
                ED.Halloween.ZombieHead.Value = ED.PieceMode.Off;
                EdRun.Switch("Port").Value = false;
                EdRun.Switch("Garlands").Value = false;
                ED.Halloween.Glow.Value = false;
                ED.Plugin.SendGhostHome.Value = false;
                UI.OptionsWindow.Open(page);
                yield return Test.Frames(2);
                if (!UI.OptionsWindow.IsShown)
                {
                    Test.Fail("the options window didn't open");
                    yield break;
                }
                UI.OptionsWindow.TestShowSection(Halloween);
                yield return Test.Frames(1);
                UI.OptionsWindow.TestOpenConfirm();
                yield return Test.Frames(1);
                bool asked = UI.OptionsWindow.TestConfirmOpen;
                UI.OptionsWindow.TestStepBack(); // Escape: the question goes, nothing changes
                yield return Test.Frames(1);
                Test.Check(asked && !UI.OptionsWindow.TestConfirmOpen && UI.OptionsWindow.IsShown && ED.Events.Halloween.Mode.Value == ED.EventMode.On && !EdRun.Switch("Port").Value,
                    "Defaults asks first; a step back from the question keeps the tab as set and the window open");
                UI.OptionsWindow.TestOpenConfirm();
                yield return Test.Frames(1);
                UI.OptionsWindow.TestConfirmYes();
                yield return Test.Frames(1);
                var left = new List<string>();
                foreach (UI.SettingsPage.Row r in page.Rows)
                {
                    if (page.InOptions(r) && r.Entry != null && r.Section == Halloween && !Equals(r.Entry.BoxedValue, r.Entry.DefaultValue)) left.Add($"{r.Entry.Definition.Key} = {r.Entry.BoxedValue}");
                }
                Test.Check(left.Count == 0, $"Set back: every setting of the Halloween tab is its default{EdWorld.Some(left)}");
                Test.Check(!ED.Plugin.SendGhostHome.Value, "SendGhostHome, which has no row, is left as the cfg has it (false here)");
                Test.Check(EdWorld.Up == EdRun.SeasonNow, $"and the world follows the defaults: the decorations are {(EdWorld.Up ? "up" : "down")} with the game's dates saying {(EdRun.SeasonNow ? "Halloween" : "it isn't Halloween")}");
                UI.OptionsWindow.TestStepBack();
                yield return Test.Frames(2);
            }
            finally
            {
                if (UI.OptionsWindow.IsOpen) UI.OptionsWindow.TestClose(back: true);
                EdRun.Arrange();
            }
        }

        // ------------------------------------------------------------------ the two lines

        internal static IEnumerator Lines()
        {
            if (!EdRun.Ready()) yield break;
            EdRun.Arrange();
            try
            {
                Test.Check(ED.Plugin.StatusShown() == "Active", $"Status with the mod on: \"{ED.Plugin.StatusShown()}\"");
                if (!EdRun.OutOfSeason())
                {
                    Test.Skip("the game's dates say Halloween today and can't be made to say otherwise: the out-of-season lines can't be read");
                    yield break;
                }
                var wrong = new List<string>();
                int asked = 0;
                void Reads(string want, string when)
                {
                    asked++;
                    string line = ED.OptionsPage.Today();
                    bool world = line.Contains("decorations") == EdWorld.Up;
                    if (line != want || !world) wrong.Add($"{when}: \"{line}\"{(line != want ? $" (expected \"{want}\")" : "")}{(world ? "" : $" while the decorations are {(EdWorld.Up ? "up" : "down")}")}");
                }
                Reads("Halloween: off; Christmas: off", "Halloween on Always, every part on Never");
                ED.Halloween.Decorations.Value = ED.PieceMode.Event;
                Reads("Halloween: decorations; Christmas: off", "Halloween on Always, the decorations with it");
                // the same settings as the log's start line names them: the parts that don't follow the event
                string described = ED.Events.Describe();
                ED.Halloween.ZombieHead.Value = ED.PieceMode.Event;
                Reads("Halloween: decorations, zombie head; Christmas: off", "Halloween on Always, the ghost on Never");
                ED.Halloween.Ghost.Value = ED.PieceMode.Event; // no frame passes while the ghost's Halloween is on
                Reads("Halloween: decorations, ghost, zombie head; Christmas: off", "Halloween on Always, every part with it");
                ED.Halloween.Ghost.Value = ED.PieceMode.Off;
                ED.Events.Halloween.Mode.Value = ED.EventMode.Off;
                Reads("Halloween: off; Christmas: off", "Halloween on Never, the decorations and the head with it");
                ED.Events.Halloween.Mode.Value = ED.EventMode.Auto;
                ED.Halloween.Decorations.Value = ED.PieceMode.Off;
                ED.Events.Halloween.Start.Value = "01-10";
                Reads("Halloween: off (your own dates don't count: both are needed, as day-month like 24-10, so the game's dates apply); Christmas: off", "a first day without a last");
                ED.Events.Halloween.Start.Value = "";
                ED.Plugin.Enabled.Value = false;
                Reads("Halloween: off; Christmas: off (the game's own dates)", "the mod switched off, out of season");
                string statusOff = ED.Plugin.StatusShown();
                if (EdRun.InSeason())
                {
                    Reads("Halloween: decorations, ghost, zombie head; Christmas: decorations, Santa hats, snow (the game's own dates)", "the mod switched off, in season");
                    EdRun.Season(false);
                }
                ED.Plugin.Enabled.Value = true;
                // the game's own events switch off (2026-12-19): every event off whatever the settings say, and the line says why;
                // turned as the game's row turns it, the world given frames to follow the game's refresher
                ED.Events.Halloween.Mode.Value = ED.EventMode.On;
                ED.Halloween.Decorations.Value = ED.PieceMode.Event;
                ED.Halloween.Ghost.Value = ED.PieceMode.Off;
                ED.Halloween.ZombieHead.Value = ED.PieceMode.Event;
                EdRun.SwitchGame(false);
                yield return Test.Frames(3);
                Reads("Halloween: off; Christmas: off (the game's own events setting is off)", "the game's events switch off, Halloween on Always with its decorations and head");
                string statusGameOff = ED.Plugin.StatusShown();
                ED.Plugin.Enabled.Value = false;
                yield return Test.Frames(3);
                Reads("Halloween: off; Christmas: off (the game's own events setting is off)", "the game's events switch off, the mod switched off");
                string statusBothOff = ED.Plugin.StatusShown();
                ED.Plugin.Enabled.Value = true;
                EdRun.SwitchGame(true);
                yield return Test.Frames(3);
                Reads("Halloween: decorations, zombie head; Christmas: off", "the game's events switch on again");
                Test.Check(wrong.Count == 0, $"\"On today\" reads as it should in {asked - wrong.Count} of {asked} settings, and names the decorations exactly when they are up{EdWorld.Some(wrong, 8)}");
                Test.Check(statusOff == "Off: \"Mod enabled\" is unchecked", $"Status with the mod switched off: \"{statusOff}\"");
                Test.Check(statusGameOff == "Active, but the game's own events setting is off: no event shows" && statusBothOff == "Off: \"Mod enabled\" is unchecked",
                    $"Status with the game's events switch off: \"{statusGameOff}\"; with the mod switched off too, the mod's own switch named: \"{statusBothOff}\"");
                Test.Check(described == "Halloween (On; ghost Off, zombie head Off), Christmas (Off; decorations Off, Santa hats Off, snow Off)", $"the log's start line would name the same settings as \"{described}\" (Halloween on Always, the ghost and the zombie head on Never; Christmas on Never with its parts, as the tests arrange it)");
                yield return null;
            }
            finally
            {
                EdRun.Arrange();
            }
        }

        // ------------------------------------------------------------------ the date boxes

        // A row's text box in the open window.
        private static TMPro.TMP_InputField Box(UI.SettingsPage.Row row)
        {
            GameObject go = UI.OptionsWindow.TestRowObject(row);
            return go != null ? go.GetComponentInChildren<TMPro.TMP_InputField>(true) : null;
        }

        // What the box holds after these keys, one by one, through the box's own filter and limit (a test can't press keys).
        private static string Typed(TMPro.TMP_InputField box, string keys)
        {
            string text = "";
            foreach (char c in keys)
            {
                if (box.characterLimit > 0 && text.Length >= box.characterLimit) break;
                char kept = box.onValidateInput != null ? box.onValidateInput(text, text.Length, c) : c;
                if (kept != '\0') text += kept;
            }
            return text;
        }

        // The typing ended with this in the box (Enter, a click elsewhere): the box's own handler. A text the box is
        // given from code is not filtered (only typed and pasted characters are: Typed), so this also asks what happens
        // to a text the filter would never have let in.
        private static void Enter(TMPro.TMP_InputField box, string text)
        {
            box.text = text;
            box.onEndEdit.Invoke(box.text);
        }

        // The user typed "11-1A" into 1.0.0's date box and it stayed there (2026-11-19). Since 1.0.1 the two boxes take
        // digits and the dash, five characters, and what isn't a day of the year when the typing ends is refused.
        internal static IEnumerator DateBoxes()
        {
            if (!EdRun.Ready()) yield break;
            UI.SettingsPage page = EdRun.Page();
            if (page == null)
            {
                Test.Fail("the mod made no settings page");
                yield break;
            }
            yield return Free();
            if (!Clear) yield break;
            EdRun.Arrange();
            try
            {
                ED.GameEvent h = ED.Events.Halloween;
                h.Mode.Value = ED.EventMode.Auto; // the dates count, their rows are not greyed
                UI.OptionsWindow.Open(page);
                yield return Test.Frames(2);
                if (!UI.OptionsWindow.IsShown)
                {
                    Test.Fail("the options window did not open");
                    yield break;
                }
                UI.OptionsWindow.TestShowSection(Halloween);
                yield return Test.Frames(2);
                TMPro.TMP_InputField from = Box(Row(page, "Start")), to = Box(Row(page, "End"));
                Test.Check(from != null && to != null && from != to, "the two date rows each have a text box");
                if (from == null || to == null) yield break;
                Test.Check(from.characterLimit == 5 && to.characterLimit == 5 && from.onValidateInput != null && to.onValidateInput != null,
                    $"each box takes five characters ({from.characterLimit}, {to.characterLimit}) and has a filter on what is typed");

                // typing: letters, blanks and other marks never get into the box
                string keys = Typed(from, "2a4 /-.1A0xyz99");
                Test.Check(keys == "24-10", $"the keys 2 a 4 blank / - . 1 A 0 x y z 9 9 leave \"{keys}\" in the box (digits and the dash, five characters)");
                Enter(from, "11-1A");
                Test.Check(from.text == "" && h.Start.Value == "", $"\"11-1A\" in the box when the typing ends (it can't be typed, but a text can be put there) is refused: the box says \"{from.text}\" again, the setting stays \"{h.Start.Value}\"");

                // the typing ended: a day of the year is kept and tidied, anything else refused, the box back to what it held
                var wrong = new List<string>();
                void Ends(TMPro.TMP_InputField box, BepInEx.Configuration.ConfigEntry<string> entry, string typed, string want)
                {
                    Enter(box, typed);
                    if (entry.Value != want || box.text != want) wrong.Add($"\"{typed}\": the setting \"{entry.Value}\", the box \"{box.text}\" (expected \"{want}\")");
                }
                Ends(from, h.Start, "24-10", "24-10");
                Ends(from, h.Start, "10-24", "24-10"); // 1.0.0's way round: there is no month 24
                Ends(from, h.Start, "31-4", "24-10");  // April has 30 days
                Ends(from, h.Start, "45-13", "24-10");
                Ends(from, h.Start, "24-", "24-10");
                Ends(from, h.Start, "2410", "24-10");
                Ends(from, h.Start, "1-11", "01-11");  // tidied
                Ends(from, h.Start, "29-2", "29-02");
                Ends(to, h.End, "7-11", "07-11");
                Ends(to, h.End, "99-99", "07-11");
                Ends(to, h.End, "", "");               // emptied: no own date
                Ends(to, h.End, "30-11", "30-11");
                Test.Check(wrong.Count == 0, $"12 texts left in a box when the typing ends: a day of the year is kept, written day-month with two digits each; anything else is refused and the box says again what it held{EdWorld.Some(wrong, 12)}");
                Test.Check(h.CustomWindow() == "29-02 to 30-11", $"the mod reads the two boxes as \"{h.CustomWindow()}\"");
                yield return null;

                // a value the box could not have typed (a settings file of 1.0.0, the file by hand): shown whole, and
                // left alone when the box is only visited
                using (EdRun.Expect("dates are day-month"))
                {
                    h.Start.Value = "11-1A";
                    // the window reads its rows' settings again on a timer of its own, not every frame (the first run
                    // of this test waited two frames, found the box unchanged and wrote its old text over the
                    // setting itself, 2026-11-19): asked for here, as a window opened on this value would show it
                    UI.OptionsWindow.TestRefresh();
                    yield return null;
                    string shown = from.text;
                    from.onEndEdit.Invoke(from.text); // the cursor put in and taken out, nothing typed
                    bool mismatch = h.DatesDontCount();
                    Test.Check(shown == "11-1A" && h.Start.Value == "11-1A" && from.text == "11-1A" && mismatch,
                        $"\"11-1A\" already in the settings is shown whole (\"{shown}\") and stays when the box is only visited (the setting \"{h.Start.Value}\"); the \"On today\" line says the dates don't count ({mismatch})");
                    Enter(from, "11-1"); // the player takes the letter out
                    Test.Check(h.Start.Value == "11-01" && from.text == "11-01", $"with the letter taken out it is a date and is kept: \"{h.Start.Value}\"");
                }
                yield return Test.Frames(2);
                Test.Check(from.text == h.Start.Value && to.text == h.End.Value, $"two frames on, the boxes still say what the settings hold (\"{from.text}\", \"{to.text}\")");
            }
            finally
            {
                if (UI.OptionsWindow.IsOpen) UI.OptionsWindow.TestClose(back: true);
                EdRun.Arrange();
            }
        }

        // ------------------------------------------------------------------ the game's own events switch

        // While the game's own events setting is off (game 1.014, its Settings row "Event Decorations") nothing of any event
        // shows (the user, 2026-12-19), and every tab of the window says so at its top: a line, and beside it a button that
        // switches the setting back on as the game's own row does (its value, then GameSettings.ApplyTemporaryEventsSettings:
        // the game's settings file saved, the game told). The line is there only while the setting is off, and the window
        // follows a change by itself (its half-second refresh, never asked here): the switch turned off under the open
        // window brings it, the button takes it away. The button pressed through its own control in the window, with the
        // game's settings file held (EdRun.HoldGameSettingsFile: the save counted and skipped, never written); the switch,
        // the settings and the window put back after.
        internal static IEnumerator GameSwitchLine()
        {
            if (!EdRun.Ready()) yield break;
            UI.SettingsPage page = EdRun.Page();
            if (page == null)
            {
                Test.Fail("the mod made no settings page");
                yield break;
            }
            yield return Free();
            if (!Clear) yield break;
            EdRun.Arrange();
            try
            {
                if (!EdRun.HoldGameSettingsFile())
                {
                    Test.Fail("the game's SaveSystem.SaveGameSettings could not be held: the button, which saves the game's settings file, is not pressed");
                    yield break;
                }
                // something to come back: Christmas on Always with its decorations
                ED.Events.Christmas.Mode.Value = ED.EventMode.On;
                ED.Christmas.Decorations.Value = ED.PieceMode.Event;
                yield return Test.Frames(3);
                bool upBefore = EdChristmasTests.Content(out _) != null;
                UI.OptionsWindow.Open(page);
                yield return Test.Frames(2);
                if (!UI.OptionsWindow.IsShown)
                {
                    Test.Fail("the options window didn't open");
                    yield break;
                }
                var wrong = new List<string>();
                yield return LineOnTabs(false, wrong);
                Test.Check(upBefore && wrong.Count == 0, $"the game's switch on: no tab has the line (Christmas's decorations up: {upBefore}){EdWorld.Some(wrong)}");

                // switched off under the open window (as the game's own row does it), on the Christmas tab: the window brings the
                // line by itself, and the decorations go
                UI.OptionsWindow.TestShowSection("Christmas");
                yield return Test.Frames(1);
                EdRun.SwitchGame(false);
                yield return RefreshTick();
                UI.SettingsPage.Row shown = LineRow();
                bool down = EdChristmasTests.Content(out _) == null;
                Test.Check(shown != null && down, $"the game's switch turned off under the open window: the Christmas tab shows the line at its top within the window's own refresh ({shown != null}), the decorations are down ({down})");
                wrong.Clear();
                yield return LineOnTabs(true, wrong);
                Test.Check(wrong.Count == 0, $"the game's switch off: every tab has the line at its top, its words and its button's as the mod's{EdWorld.Some(wrong)}");

                // outside a game (the main menu), as the window's rules take it there (the library's TestOutsideGame: the window
                // stays open, the game stays loaded): the button is usable, not greyed at the window's refresh, and its
                // description has no "Only in a game."; the control: the same row without its opt-in is greyed and says it
                UI.OptionsWindow.TestShowSection("Christmas");
                yield return Test.Frames(1);
                UI.SettingsPage.Row l = LineRow();
                bool outUsable = false, outGreyed = true, outSays = true, ctlUsable = true, ctlGreyed = false, ctlSays = false;
                string onlyInGame = UI.Words.OnlyInGame.Text;
                if (l != null)
                {
                    UI.OptionsWindow.TestOutsideGame = true;
                    try
                    {
                        outUsable = UI.OptionsWindow.Usable(l);
                        UI.OptionsWindow.TestRefresh();
                        outGreyed = UI.OptionsWindow.TestRowGreyed(l);
                        outSays = UI.OptionsWindow.TestDescription(l).Contains(onlyInGame);
                        l.OutsideGame = false;
                        ctlUsable = UI.OptionsWindow.Usable(l);
                        UI.OptionsWindow.TestRefresh();
                        ctlGreyed = UI.OptionsWindow.TestRowGreyed(l);
                        ctlSays = UI.OptionsWindow.TestDescription(l).Contains(onlyInGame);
                    }
                    finally
                    {
                        l.OutsideGame = true;
                        UI.OptionsWindow.TestRefresh(); // the row live again, as outside a game with its opt-in
                    }
                }
                Test.Check(l != null && outUsable && !outGreyed && !outSays && !ctlUsable && ctlGreyed && ctlSays,
                    $"as outside a game (the main menu): the line's button usable ({outUsable}), not greyed ({!outGreyed}), its description without \"Only in a game.\" ({!outSays}); the control, the row without its opt-in: greyed ({ctlGreyed}, usable {ctlUsable}), saying it ({ctlSays})");

                // the button, pressed through its own control on the Christmas tab, still as outside a game (the press goes
                // through the rules there: OptionsWindow.PressRow asks Usable); the game itself is loaded, so its refresher
                // puts the decorations back
                int version = TemporaryEventDates.StateVersion, mark = EdRun.Mark;
                // The game's own Settings window, when one exists: its events row shown as the game left it, "Off" (the
                // game reads the setting into that row only when the window is made: the user saw "Off" after the button,
                // 2026-12-19); after the press it must show "On".
                UIGameSettingsWindow[] gameWindows = UnityEngine.Object.FindObjectsByType<UIGameSettingsWindow>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None);
                UISwitchButton gameRow = gameWindows.Length > 0 ? HarmonyLib.Traverse.Create(gameWindows[0]).Field("temporaryEventsButton").GetValue<UISwitchButton>() : null;
                if (gameRow != null) gameRow.UpdateField(0, false);
                UnityEngine.UI.Button button = LineButton(LineRow());
                bool pressed = button != null;
                if (pressed) button.onClick.Invoke();
                UI.OptionsWindow.TestOutsideGame = false;
                yield return Test.Frames(3);
                if (gameRow != null)
                {
                    Test.Check(gameRow.CurrentFieldIndex == 1, $"the game's own Settings window shows its events row as the setting is after the press: {(gameRow.CurrentFieldIndex == 1 ? "On" : "still Off")} (index {gameRow.CurrentFieldIndex})");
                }
                else
                {
                    Test.Info("no game Settings window exists in this session: its events row after the press is not looked at here (UIGameSettingsWindow_Open_Patch shows it as the setting is when it opens; the start test checks that patch)");
                }
                bool up = EdChristmasTests.Content(out _) != null;
                Test.Check(pressed && EdRun.GameEventsOn && EdRun.SavesHeld == 1 && TemporaryEventDates.StateVersion == version + 1 && up
                    && EdRun.Count("switched back on from the options window", mark) == 1,
                    $"the button pressed as outside a game ({pressed}): the game's switch is on ({EdRun.GameEventsOn}), the game's settings file saved once as the game's row saves it ({EdRun.SavesHeld} save(s), held: not written), the game told once ({TemporaryEventDates.StateVersion - version}), the decorations back ({up}), one line in the mod's log");
                yield return RefreshTick();
                Test.Check(LineRow() == null, "the line and its button gone from the tab within the window's own refresh");
                wrong.Clear();
                yield return LineOnTabs(false, wrong);
                Test.Check(wrong.Count == 0, $"and from every tab{EdWorld.Some(wrong)}");
            }
            finally
            {
                UI.OptionsWindow.TestOutsideGame = false;
                EdRun.LetGameSettingsFileGo();
                if (UI.OptionsWindow.IsOpen) UI.OptionsWindow.TestClose(back: true);
                EdRun.Arrange();
            }
        }

        // Over the window's own refresh (twice a second, by the unscaled clock: the game is paused under the window).
        internal static IEnumerator RefreshTick()
        {
            float until = Time.unscaledTime + 0.75f;
            while (Time.unscaledTime < until) yield return null;
            yield return null;
        }

        // The line's row among the shown tab's rows, or null.
        internal static UI.SettingsPage.Row LineRow()
        {
            foreach (UI.SettingsPage.Row r in UI.OptionsWindow.TestRows())
            {
                if (r.RowKind == UI.SettingsPage.RowKind.Button && r.LabelWord == ED.EdWords.GameSwitchOff) return r;
            }
            return null;
        }

        private static UnityEngine.UI.Button LineButton(UI.SettingsPage.Row r)
        {
            GameObject go = r != null ? UI.OptionsWindow.TestRowObject(r) : null;
            Transform b = go != null ? go.transform.Find(UI.UiOwner.NamePrefix + "options button") : null;
            return b != null ? b.GetComponent<UnityEngine.UI.Button>() : null;
        }

        // Each tab shown in turn: the line there or not as wanted; there, the first row, once, its label and its button's
        // word drawn as the mod's (the line's word, "Turn it back on"), the button usable (in a game; outside one: GameSwitchLine),
        // the row drawn as a notice (Notice).
        private static IEnumerator LineOnTabs(bool want, List<string> wrong)
        {
            foreach (string tab in new[] { General, Halloween, "Christmas" })
            {
                UI.OptionsWindow.TestShowSection(tab);
                yield return Test.Frames(1);
                List<UI.SettingsPage.Row> rows = UI.OptionsWindow.TestRows();
                int count = 0;
                foreach (UI.SettingsPage.Row r in rows) if (r.RowKind == UI.SettingsPage.RowKind.Button && r.LabelWord == ED.EdWords.GameSwitchOff) count++;
                if (!want)
                {
                    if (count > 0) wrong.Add($"{tab}: the line shows");
                    continue;
                }
                UI.SettingsPage.Row line = LineRow();
                if (count != 1 || rows.Count == 0 || rows[0] != line)
                {
                    wrong.Add($"{tab}: the line {(count == 0 ? "is missing" : count > 1 ? $"shows {count} times" : "is not the first row")}");
                    continue;
                }
                GameObject go = UI.OptionsWindow.TestRowObject(line);
                Transform labelT = go != null ? go.transform.Find(UI.UiOwner.NamePrefix + "options label") : null;
                TMPro.TextMeshProUGUI label = labelT != null ? labelT.GetComponent<TMPro.TextMeshProUGUI>() : null;
                UnityEngine.UI.Button button = LineButton(line);
                TMPro.TextMeshProUGUI word = button != null ? button.GetComponentInChildren<TMPro.TextMeshProUGUI>(true) : null;
                if (label == null || label.text != ED.EdWords.GameSwitchOff.English) wrong.Add($"{tab}: its label reads \"{(label != null ? label.text : "(none)")}\"");
                if (word == null || word.text != "Turn it back on") wrong.Add($"{tab}: its button reads \"{(word != null ? word.text : "(none)")}\"");
                if (!UI.OptionsWindow.Usable(line) || UI.OptionsWindow.TestRowGreyed(line)) wrong.Add($"{tab}: its button is greyed");
                string notice = Notice(line, label);
                if (notice != null) wrong.Add($"{tab}: {notice}");
            }
        }

        // The line drawn as the library's notice (Button notice:, RowControls.NoticeBand): the row and its button opted in
        // (notice, outside a game), a band behind everything of the row in the band's colour, as tall as the row and inside
        // the column, round the label and the button, and the label in the notice colour. Null, or what isn't.
        internal static string Notice(UI.SettingsPage.Row line, TMPro.TextMeshProUGUI label)
        {
            if (!line.Notice || !line.OutsideGame) return $"the row isn't a notice ({line.Notice}) or its button doesn't work outside a game ({line.OutsideGame})";
            UnityEngine.UI.Image band = UI.OptionsWindow.TestNoticeBand(line);
            GameObject go = UI.OptionsWindow.TestRowObject(line);
            if (band == null || go == null) return "no notice band";
            if (band.transform.GetSiblingIndex() != 0) return $"the band is drawn over part of the row (child {band.transform.GetSiblingIndex()})";
            if (band.color != UI.RowControls.NoticeBandColor) return $"the band's colour is {band.color}, not {UI.RowControls.NoticeBandColor}";
            if (band.raycastTarget) return "the band takes clicks";
            if (label == null || label.color != UI.RowControls.NoticeColor) return $"the label's colour is {(label != null ? label.color.ToString() : "(none)")}, not {UI.RowControls.NoticeColor}";
            Rect row = ((RectTransform)go.transform).rect, b = band.rectTransform.rect;
            float bx = band.rectTransform.offsetMin.x;
            if (Mathf.Abs(b.height - row.height) > 0.5f) return $"the band is {b.height:0} high in a row {row.height:0} high";
            if (bx < -0.5f || bx + b.width > row.width + 0.5f) return $"the band spans {bx:0} to {bx + b.width:0} of a row 0 to {row.width:0}";
            RectTransform lr = label.rectTransform;
            UnityEngine.UI.Button button = LineButton(line);
            RectTransform br = button != null ? (RectTransform)button.transform : null;
            if (lr.anchoredPosition.x < bx || br == null || br.anchoredPosition.x + br.sizeDelta.x > bx + b.width) return "the band doesn't reach round the label and the button";
            if (lr.sizeDelta.y > row.height + 0.5f || Mathf.Ceil(label.GetPreferredValues(label.text, lr.sizeDelta.x, 0f).y) + UI.RowControls.NoticePad > row.height + 0.5f)
                return $"the row ({row.height:0} high) is not as tall as its label needs with the notice's room ({Mathf.Ceil(label.GetPreferredValues(label.text, lr.sizeDelta.x, 0f).y)} + {UI.RowControls.NoticePad})";
            return null;
        }
    }
}
