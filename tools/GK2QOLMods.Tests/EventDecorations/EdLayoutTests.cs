extern alias EDasm;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using GK2ModTestBench;
using LazyBearTechnology;
using TMPro;
using UnityEngine;
using ED = EDasm::GK2EventDecorations;
using UI = EDasm::GK2DreasUI;
using TextRoom = GK2DreasUI.TextRoom;

namespace GK2QOLMods.Tests
{
    // The options page in every language the game has, each in its own font: every text of the window in its box (the
    // window library's text-room measurer, lib\GK2DreasUI\dev\TextRoom.cs, the API's measure of its own windows), every
    // character drawn, the two lines' values in their longest cases. The game's language is switched as its Settings
    // window switches it, without saving, so the window copies the language's fonts when it opens; the mod's lookup set
    // to the same language. Every line measured goes to BepInEx\GK2-ed-text-room.tsv (one line a text and box).
    //
    // The window's layout (the library's, OptionsWindow and RowControls): 900x600, scaled down to fit the screen (0.5
    // at least); the tabs' cards one line, shrinking to 80% before they are cut; the tab's heading one bold line; a row's
    // label wraps and the row grows with it; a dropdown's face and its open list's words one line, shrinking to 80%; the
    // description line at the bottom wraps in its band, shrinking to 75% before it is cut; an info line's value wraps in
    // a box 220 wide, and its row is as tall as its label or its value needs, whichever is taller (the library since
    // 2026-12-19: before, the row was as tall as its label alone, and a value of two lines ran into the row under it);
    // when a refresh changes the value's lines, the rows are placed again. So "On today" and Status are measured as
    // the window shows them: each case put into the row itself (its value read from the case for the while), the
    // window refreshed, the value's drawn text inside its box, its box inside its row, and every row of the tab under
    // the one before; the row's own value back after, and its height with it. The line about the game's events switch at
    // the top of each tab is the library's notice row (a warm band round its label and button, 8 px taller than its label
    // needs): measured with the rest, and its band looked at in every language and tab (EdWindowTests.Notice).
    internal static class EdLayoutTests
    {
        internal const string SheetFile = "GK2-ed-text-room.tsv";
        private static readonly string[] Tabs = { "General", "Halloween", "Christmas" };
        private static readonly int[] RowsWanted = { 4, 30, 30 };   // the page as it is (EdWindowTests.ThePage lists its rows), with the game's events switch off: each tab's line about it
        private const float Slack = 0.5f;                            // a drawn text may reach this far past its box (TMP's rounding)
        private static readonly TextRoom.Sheet sheet = new TextRoom.Sheet();

        // What the run finds, a list a check; each line said once.
        private sealed class Found
        {
            internal readonly List<string> Window = new List<string>(), OneLine = new List<string>(), Wrapped = new List<string>(),
                Drawn = new List<string>(), Descriptions = new List<string>(), Choices = new List<string>(), Today = new List<string>(),
                Status = new List<string>(), StatusStart = new List<string>(), Glyphs = new List<string>(), Notice = new List<string>();
            internal int Texts, DescriptionCount, ChoiceWords, TodayCases, StatusCases, Notices;

            internal static void Add(List<string> to, string line)
            {
                if (!to.Contains(line)) to.Add(line);
            }
        }

        private static string[] Strip => new[] { UI.UiOwner.NamePrefix + "options ", UI.UiOwner.NamePrefix };

        private static string Said(TextRoom.Measured m) => $"\"{TextRoom.Short(m.Text)}\" {m.Best:0.00} (box {m.BoxW:0}x{m.BoxH:0}, {m.Font} {m.Size:0.#})";

        // An info row's value label in the open window.
        private static TextMeshProUGUI ValueBox(UI.SettingsPage.Row r)
        {
            GameObject go = r != null ? UI.OptionsWindow.TestRowObject(r) : null;
            Transform t = go != null ? go.transform.Find(UI.UiOwner.NamePrefix + "options value") : null;
            return t != null ? t.GetComponent<TextMeshProUGUI>() : null;
        }

        // An info row whose value is read from a case for the while (InfoRowCases), with its own value to give back: put
        // back by the test's end and by the window's hold (EdHolds.CloseWindow), however the run ends.
        private static UI.SettingsPage.Row swapped;
        private static Func<string> swappedWas;

        internal static void PutBackValue()
        {
            if (swapped == null) return;
            swapped.InfoValue = swappedWas;
            swapped = null;
            swappedWas = null;
            if (UI.OptionsWindow.IsOpen) UI.OptionsWindow.TestRefresh();
        }

        private static float Height(GameObject go) => go != null ? ((RectTransform)go.transform).sizeDelta.y : 0f;

        // The tab's rows one under the other: each row's top at or below the bottom of the row before, the column as
        // tall as its last row, an info row's value box inside its row. Null, or the first that isn't.
        private static string Stacked()
        {
            float bottom = 0f;
            string before = null;
            foreach (UI.SettingsPage.Row r in UI.OptionsWindow.TestRows())
            {
                GameObject go = UI.OptionsWindow.TestRowObject(r);
                if (go == null) continue;
                var rt = (RectTransform)go.transform;
                float top = -rt.anchoredPosition.y, h = rt.sizeDelta.y;
                if (before != null && top < bottom - 0.5f) return $"\"{r.Label}\" starts at {top:0}, above the end of \"{before}\" at {bottom:0}";
                if (r.RowKind == UI.SettingsPage.RowKind.Info)
                {
                    TextMeshProUGUI v = ValueBox(r);
                    if (v != null && v.rectTransform.sizeDelta.y > h + 0.5f) return $"\"{r.Label}\"'s value box is {v.rectTransform.sizeDelta.y:0} high in a row {h:0} high";
                }
                bottom = top + h;
                before = r.Label;
            }
            if (UI.OptionsWindow.TestRowsHeight < bottom - 0.5f) return $"the column is {UI.OptionsWindow.TestRowsHeight:0} high, its last row ends at {bottom:0}";
            return null;
        }

        // Each case shown in the info row itself (its value read from the case for the while), the window refreshed as
        // its half-second tick refreshes it, then measured as drawn: the value fits its box and is drawn inside it, and
        // the tab's rows are stacked (Stacked). After: the row's own value back, and its height as it was.
        private static IEnumerator InfoRowCases(Found f, string id, string where, UI.SettingsPage.Row row, string what, List<(string Name, string Text)> cases, List<string> into, List<TextRoom.Measured> all)
        {
            if (row == null || cases.Count == 0) yield break;
            GameObject go = UI.OptionsWindow.TestRowObject(row);
            float heightWas = Height(go);
            string current = null;
            PutBackValue();
            swapped = row;
            swappedWas = row.InfoValue;
            row.InfoValue = () => current;
            try
            {
                foreach ((string name, string text) in cases)
                {
                    current = text;
                    UI.OptionsWindow.TestRefresh();
                    yield return Test.Frames(1);
                    go = UI.OptionsWindow.TestRowObject(row);
                    TextMeshProUGUI box = ValueBox(row);
                    if (go == null || box == null)
                    {
                        Found.Add(f.Window, $"{where}: the value of {what} isn't drawn");
                        yield break;
                    }
                    string at = $"{where}: {what}: {name}";
                    foreach (TextRoom.Measured m in TextRoom.Measure(go.transform, at, Strip))
                    {
                        if (m.Box != box) continue; // the label is measured with the window's texts
                        all.Add(m);
                        sheet.Put(at, new List<TextRoom.Measured> { m });
                        Glyphs(f, id, m);
                        if (!m.Fits) Found.Add(into, $"{at}: {Said(m)} (its row {Height(go):0} high)");
                        if (!m.Inside(Slack)) Found.Add(into, $"{at}: \"{TextRoom.Short(m.Text)}\" drawn past its box: {m.Past(Slack)} (box {m.BoxW:0}x{m.BoxH:0})");
                    }
                    string stacked = Stacked();
                    if (stacked != null) Found.Add(into, $"{at}: {stacked}");
                }
            }
            finally
            {
                PutBackValue();
            }
            yield return Test.Frames(1);
            float heightNow = Height(UI.OptionsWindow.TestRowObject(row));
            if (Math.Abs(heightNow - heightWas) > 0.5f) Found.Add(into, $"{where}: {what} back to its own value: its row {heightNow:0} high, not {heightWas:0} as before the cases");
            string after = Stacked();
            if (after != null) Found.Add(into, $"{where}: {what} back to its own value: {after}");
        }

        // A choice row's dropdown face (its button) in the open window.
        private static Transform Face(UI.SettingsPage.Row r)
        {
            GameObject go = UI.OptionsWindow.TestRowObject(r);
            return go != null ? go.transform.Find(UI.UiOwner.NamePrefix + "options dropdown") : null;
        }

        // A dropdown's open list: a child of the window itself (the faces are deeper, under their rows).
        private static Transform OpenList(Transform window)
        {
            if (window == null) return null;
            for (int i = 0; i < window.childCount; i++)
            {
                Transform c = window.GetChild(i);
                if (c.gameObject.activeSelf && c.name == UI.UiOwner.NamePrefix + "options dropdown") return c;
            }
            return null;
        }

        // Every sentence the description line can show for the tab's rows: each row's description as it reads usable,
        // and greyed when a rule can grey it (with "Not available right now." after it); a key row's two ways of setting
        // it and its "press a key"; and the line's own two hints with no row under the mouse or the gamepad's focus.
        private static List<(string Name, string Text)> Descriptions(UI.SettingsPage page, string tab)
        {
            var list = new List<(string Name, string Text)>
            {
                ("no row (mouse)", UI.OptionsWindow.DescriptionOf(null, false, false, false)),
                ("no row (gamepad)", UI.OptionsWindow.DescriptionOf(null, false, false, true)),
            };
            foreach (UI.SettingsPage.Row r in page.Rows)
            {
                if (!page.InOptions(r) || (r.ShownSection ?? r.Section) != tab || r.RowKind == UI.SettingsPage.RowKind.Note) continue;
                if (r.Visible != null && !r.Visible()) continue;
                list.Add((r.Label, UI.OptionsWindow.DescriptionOf(r, true, false, false)));
                if (r.Enabled != null || UI.OptionsWindow.NeedsGame(r)) list.Add((r.Label + " (greyed)", UI.OptionsWindow.DescriptionOf(r, false, false, false)));
                if (r.RowKind == UI.SettingsPage.RowKind.Key)
                {
                    list.Add((r.Label + " (gamepad)", UI.OptionsWindow.DescriptionOf(r, true, false, true)));
                    list.Add((r.Label + " (setting it)", UI.OptionsWindow.DescriptionOf(r, true, true, false)));
                }
            }
            return list;
        }

        // The two lines' values in their longest cases, made by the mod's own code in the language set now. The mod's ear
        // is taken off meanwhile (nothing goes up in the world) and every setting changed is put back before any frame
        // passes, the season left to the calendar again, the ear put back.
        // Status: as it runs (Active), switched off, and the sentences of a start that went wrong (a game update, a
        // failed patch), with a number where they take one. Each also with the game's own events switch off (the run measures
        // the window with it off, for the line at the top of the tabs: on for the other cases, then off again).
        private static void InfoCases(List<(string Name, string Text)> today, List<(string Name, string Text)> status, List<(string Name, string Text)> statusStart, List<string> notes)
        {
            var kept = new List<(ConfigEntryBase Entry, object Value)>();
            void Set(ConfigEntryBase e, object v)
            {
                kept.Add((e, e.BoxedValue));
                e.BoxedValue = v;
            }
            bool switchWas = EdRun.GameEventsOn;
            EdRun.Detach();
            try
            {
                EdRun.GameEventsOn = true; // the mod's ear off: only the words are read, nothing in the world follows
                today.Add(("as a test starts (both events on Never)", ED.OptionsPage.Today()));
                status.Add(("the mod on", ED.Plugin.StatusShown()));
                Set(ED.Events.Halloween.Mode, ED.EventMode.On);
                Set(ED.Events.Christmas.Mode, ED.EventMode.On);
                foreach (ConfigEntryBase e in new ConfigEntryBase[] { ED.Halloween.Decorations, ED.Halloween.Ghost, ED.Halloween.ZombieHead, ED.Christmas.Decorations, ED.Christmas.SantaHats, ED.Christmas.Snow })
                {
                    Set(e, ED.PieceMode.Event);
                }
                today.Add(("both events on Always, every part with them", ED.OptionsPage.Today()));
                if (EdRun.ForceWorks)
                {
                    // the longest: by date with a first day of the player's own and no last (the remark after each event)
                    Set(ED.Events.Halloween.Mode, ED.EventMode.Auto);
                    Set(ED.Events.Christmas.Mode, ED.EventMode.Auto);
                    Set(ED.Events.Halloween.Start, "01-10");
                    Set(ED.Events.Halloween.End, "");
                    Set(ED.Events.Christmas.Start, "01-12");
                    Set(ED.Events.Christmas.End, "");
                    EdRun.Season(true);
                    today.Add(("both by date, a first day of the player's own only, the game's dates saying in season, every part", ED.OptionsPage.Today()));
                    EdRun.Season(false);
                    today.Add(("the same out of season", ED.OptionsPage.Today()));
                    EdRun.Season(true);
                    Set(ED.Plugin.Enabled, false);
                    today.Add(("the mod switched off, the game's dates saying in season", ED.OptionsPage.Today()));
                }
                else
                {
                    Found.Add(notes, "the game's dates can't be turned here: the by-date cases of \"On today\" are left out (its longest is one of them)");
                    Set(ED.Plugin.Enabled, false);
                    today.Add(("the mod switched off, at today's dates", ED.OptionsPage.Today()));
                }
                status.Add(("the mod switched off", ED.Plugin.StatusShown()));
                // the game's own events switch off: every event off, said after the line; Status says it while the mod runs
                EdRun.GameEventsOn = false;
                today.Add(("the game's events switch off, the mod switched off", ED.OptionsPage.Today()));
                Set(ED.Plugin.Enabled, true);
                today.Add(("the game's events switch off, every part of both events on", ED.OptionsPage.Today()));
                status.Add(("the mod on, the game's events switch off", ED.Plugin.StatusShown()));
            }
            finally
            {
                for (int i = kept.Count - 1; i >= 0; i--) kept[i].Entry.BoxedValue = kept[i].Value;
                EdRun.GameEventsOn = switchWas;
                EdRun.Season(null);
                EdRun.Attach();
            }
            statusStart.Add(("not started", ED.EdWords.StatusNotStarted.Text));
            statusStart.Add(("its check of the game's code could not run", ED.EdWords.StatusCheckFailed.Text));
            statusStart.Add(("the game lacks what it uses", ED.EdWords.StatusMissing.Format(12)));
            statusStart.Add(("the game changed what it uses, set to stop", ED.EdWords.StatusChangedStop.Format(12)));
            statusStart.Add(("the game changed what it uses, running anyway", ED.EdWords.StatusChangedRun.Format(12)));
            statusStart.Add(("patching failed", ED.EdWords.StatusPatchFailed.Text));
        }

        // A measuring's texts into the checks: the room, where they are drawn, their glyphs. own: the labels measured in
        // checks of their own over every text they can show (the description line, the info values, the choices' faces).
        private static void Judge(Found f, string id, string where, List<TextRoom.Measured> texts, List<TextMeshProUGUI> own)
        {
            foreach (TextRoom.Measured m in texts)
            {
                f.Texts++;
                Glyphs(f, id, m);
                if (own != null && own.Contains(m.Box)) continue;
                if (!m.Fits) Found.Add(m.Wraps ? f.Wrapped : f.OneLine, $"{where}: {m.Path}: {Said(m)}");
                if (!m.Inside(Slack)) Found.Add(f.Drawn, $"{where}: {m.Path}: \"{TextRoom.Short(m.Text)}\" drawn past its box: {m.Past(Slack)} (box {m.BoxW:0}x{m.BoxH:0}, {m.Font} {m.Size:0.#})");
            }
        }

        private static void Glyphs(Found f, string id, TextRoom.Measured m)
        {
            if (m.NoGlyph.Length > 0) Found.Add(f.Glyphs, $"{id}: \"{TextRoom.Short(m.Text)}\" in {m.Font} has no glyph for {m.NoGlyph}");
        }

        // Texts measured in one box over all they can show: those that don't fit into the list given.
        private static void Fit(Found f, string id, List<TextRoom.Measured> texts, List<string> into, string where)
        {
            foreach (TextRoom.Measured m in texts)
            {
                Glyphs(f, id, m);
                if (!m.Fits) Found.Add(into, $"{where}: {m.Path}: {Said(m)}");
            }
        }

        internal static IEnumerator EveryLanguage()
        {
            if (!EdRun.Ready()) yield break;
            UI.SettingsPage page = EdRun.Page();
            if (page == null)
            {
                Test.Fail("the mod made no settings page");
                yield break;
            }
            GameSettings gs = GameSettings.Instance;
            if (gs == null)
            {
                Test.Skip("the game's settings aren't there");
                yield break;
            }
            var ids = new List<string>(LLBase.AvailableLanguages.Keys);
            yield return EdWindowTests.Free();
            if (!EdWindowTests.Clear) yield break;
            EdRun.Arrange();
            // the game's own events switch off (as its row turns it; nothing shows with every event on Never anyway): each tab then
            // has the line about it at its top, with its button, measured with the rest; EdRun.Arrange turns it on again after
            EdRun.SwitchGame(false);
            string languageWas = gs.language, overrideWas = UI.Texts.LanguageOverride, path = Path.Combine(Paths.BepInExRootPath, SheetFile), written = null;
            bool? testWas = UI.Texts.TestForced;
            var f = new Found();
            var notes = new List<string>();
            int languages = 0;
            sheet.Clear();
            try
            {
                UI.Texts.TestForced = false;
                foreach (string id in ids)
                {
                    EdGameLanguage.Switch(gs, id);
                    UI.Texts.LanguageOverride = id;
                    UI.Texts.Forget();
                    yield return Test.Frames(2);
                    UI.OptionsWindow.Open(page); // the fonts are read when it opens
                    yield return Test.Frames(2);
                    if (!UI.OptionsWindow.IsShown || !UI.OptionsWindow.TestDrawn)
                    {
                        Found.Add(f.Window, $"{id}: the window didn't open");
                        if (UI.OptionsWindow.IsOpen) UI.OptionsWindow.TestClose(back: true);
                        continue;
                    }
                    languages++;
                    var all = new List<TextRoom.Measured>();
                    float scale = UI.OptionsWindow.TestScale;
                    string cards = UI.OptionsWindow.TestSections();
                    int cardCount = cards.Length == 0 ? 0 : cards.Split(new[] { ", " }, StringSplitOptions.None).Length;
                    // scaled to fit its canvas (never below 0.5: on a canvas too small even then it runs off)
                    (float roomW, float roomH) = UI.UiKit.Room(UI.OptionsWindow.TestRoot.gameObject);
                    if (900f * scale > roomW + 0.5f || 600f * scale > roomH + 0.5f) Found.Add(f.Window, $"{id}: 900x600 at scale {scale:0.##} on a canvas with room for {roomW:0}x{roomH:0}");
                    if (cardCount != Tabs.Length) Found.Add(f.Window, $"{id}: {cardCount} tabs ({cards})");
                    for (int k = 0; k < Tabs.Length; k++)
                    {
                        string tab = Tabs[k], where = $"{id}: {tab}";
                        if (!UI.OptionsWindow.TestShowSection(tab))
                        {
                            Found.Add(f.Window, $"{id}: no tab {tab}");
                            continue;
                        }
                        yield return Test.Frames(1);
                        if (UI.OptionsWindow.TestRowCount != RowsWanted[k]) Found.Add(f.Window, $"{where}: {UI.OptionsWindow.TestRowCount} rows, not {RowsWanted[k]}");
                        string outside = UI.OptionsWindow.TestOutside();
                        if (outside != null) Found.Add(f.Window, $"{where}: {outside}");
                        // the line about the game's events switch, the library's notice row: its band round its label and button and as tall
                        // as the row, the row as tall as the label needs in this language with the notice's room (EdWindowTests.Notice)
                        UI.SettingsPage.Row line = null;
                        foreach (UI.SettingsPage.Row r in UI.OptionsWindow.TestRows())
                        {
                            if (r.RowKind == UI.SettingsPage.RowKind.Button && r.LabelWord == ED.EdWords.GameSwitchOff) { line = r; break; }
                        }
                        GameObject lineGo = line != null ? UI.OptionsWindow.TestRowObject(line) : null;
                        Transform lineLabel = lineGo != null ? lineGo.transform.Find(UI.UiOwner.NamePrefix + "options label") : null;
                        string notice = line == null ? "no line about the game's events switch" : EdWindowTests.Notice(line, lineLabel != null ? lineLabel.GetComponent<TextMeshProUGUI>() : null);
                        if (notice != null) Found.Add(f.Notice, $"{where}: {notice}");
                        else f.Notices++;
                        Transform root = UI.OptionsWindow.TestRoot;
                        List<UI.SettingsPage.Row> shown = UI.OptionsWindow.TestRows();

                        // the labels measured over everything they can show, in checks of their own
                        var own = new List<TextMeshProUGUI> { UI.OptionsWindow.TestDescriptionBox };
                        var choiceRows = new List<UI.SettingsPage.Row>();
                        UI.SettingsPage.Row todayRow = null, statusRow = null;
                        foreach (UI.SettingsPage.Row r in shown)
                        {
                            if (r.RowKind == UI.SettingsPage.RowKind.Info)
                            {
                                own.Add(ValueBox(r));
                                if (r.Label == "On today") todayRow = r;
                                else if (r.Label == "Status") statusRow = r;
                            }
                            else if (r.RowKind == UI.SettingsPage.RowKind.Choice)
                            {
                                choiceRows.Add(r);
                                Transform face = Face(r);
                                if (face != null) own.Add(face.GetComponentInChildren<TextMeshProUGUI>(true));
                            }
                        }

                        // every text of the window as it shows the tab
                        List<TextRoom.Measured> texts = TextRoom.Measure(root, where, Strip);
                        sheet.Put(where, texts);
                        all.AddRange(texts);
                        Judge(f, id, where, texts, own);

                        // the line at the bottom, over every sentence it can show for this tab
                        List<(string Name, string Text)> descriptions = Descriptions(page, tab);
                        f.DescriptionCount += descriptions.Count;
                        List<TextRoom.Measured> said = TextRoom.MeasureIn(UI.OptionsWindow.TestDescriptionBox, where + " (descriptions)", descriptions);
                        sheet.Put(where + " (descriptions)", said);
                        all.AddRange(said);
                        Fit(f, id, said, f.Descriptions, where);

                        // each dropdown: every word on its face, then its list opened (its own button) and measured
                        foreach (UI.SettingsPage.Row r in choiceRows)
                        {
                            var words = new List<(string Name, string Text)>();
                            for (int i = 0; r.ChoiceLabels != null && i < r.ChoiceLabels.Length; i++) words.Add(($"choice {i}", UI.Texts.Choice(r, i)));
                            f.ChoiceWords += words.Count;
                            Transform face = Face(r);
                            TextMeshProUGUI faceLabel = face != null ? face.GetComponentInChildren<TextMeshProUGUI>(true) : null;
                            UnityEngine.UI.Button button = face != null ? face.GetComponent<UnityEngine.UI.Button>() : null;
                            if (faceLabel == null || button == null)
                            {
                                Found.Add(f.Choices, $"{where}: {r.Label}: no dropdown drawn");
                                continue;
                            }
                            List<TextRoom.Measured> onFace = TextRoom.MeasureIn(faceLabel, $"{where}: {r.Label} (its face)", words);
                            sheet.Put($"{where}: {r.Label} (its face)", onFace);
                            all.AddRange(onFace);
                            Fit(f, id, onFace, f.Choices, $"{where}: {r.Label}'s face");
                            button.onClick.Invoke();
                            yield return Test.Frames(1);
                            Transform list = OpenList(root);
                            if (list == null)
                            {
                                Found.Add(f.Choices, $"{where}: {r.Label}: its list didn't open");
                                continue;
                            }
                            List<TextRoom.Measured> inList = TextRoom.Measure(list, $"{where}: {r.Label} (its list)", Strip);
                            sheet.Put($"{where}: {r.Label} (its list)", inList);
                            all.AddRange(inList);
                            foreach (TextRoom.Measured m in inList)
                            {
                                Glyphs(f, id, m);
                                if (!m.Fits) Found.Add(f.Choices, $"{where}: {r.Label}'s list: {Said(m)}");
                                if (!m.Inside(Slack)) Found.Add(f.Drawn, $"{where}: {r.Label}'s list: \"{TextRoom.Short(m.Text)}\" drawn past its box: {m.Past(Slack)}");
                            }
                            UI.OptionsWindow.TestStepBack(); // the list closed, the window stays
                            yield return Test.Frames(1);
                        }

                        // the Defaults question, with the tab's name in it (only looked at, never answered)
                        UI.OptionsWindow.TestOpenConfirm();
                        yield return Test.Frames(1);
                        if (UI.OptionsWindow.TestConfirmRoot != null)
                        {
                            List<TextRoom.Measured> ask = TextRoom.Measure(UI.OptionsWindow.TestConfirmRoot, where + " (the Defaults question)", Strip);
                            sheet.Put(where + " (the Defaults question)", ask);
                            all.AddRange(ask);
                            Judge(f, id, where + " (the Defaults question)", ask, null);
                        }
                        else Found.Add(f.Window, $"{where}: the Defaults question didn't open");
                        UI.OptionsWindow.TestConfirmNo();
                        yield return Test.Frames(1);

                        // the two lines' values, in their longest cases, each shown in its own row (InfoRowCases)
                        if (todayRow != null || statusRow != null)
                        {
                            var today = new List<(string Name, string Text)>();
                            var status = new List<(string Name, string Text)>();
                            var statusStart = new List<(string Name, string Text)>();
                            InfoCases(today, status, statusStart, notes);
                            f.TodayCases += today.Count;
                            f.StatusCases += status.Count + statusStart.Count;
                            if (todayRow == null || statusRow == null) Found.Add(f.Window, $"{where}: no {(todayRow == null ? "\"On today\"" : "Status")} row");
                            yield return InfoRowCases(f, id, where, todayRow, "On today", today, f.Today, all);
                            yield return InfoRowCases(f, id, where, statusRow, "Status", status, f.Status, all);
                            yield return InfoRowCases(f, id, where, statusRow, "Status (a start that went wrong)", statusStart, f.StatusStart, all);
                        }
                    }
                    Test.Info($"{id}: window scale {scale:0.##}; " + TextRoom.Summary(id, all));
                    UI.OptionsWindow.TestClose(back: true);
                    yield return Test.Frames(2);
                }
            }
            finally
            {
                if (UI.OptionsWindow.IsOpen) UI.OptionsWindow.TestClose(back: true);
                if (gs.language != languageWas) EdGameLanguage.Switch(gs, languageWas);
                UI.Texts.LanguageOverride = overrideWas;
                UI.Texts.TestForced = testWas;
                UI.Texts.Forget();
                EdRun.Attach();
                EdRun.Arrange();
                written = sheet.Write(path); // also when the test ends in the middle: what was measured
            }
            foreach (string n in notes) Test.Info(n);

            Test.Check(f.Window.Count == 0 && languages == ids.Count,
                $"in {languages} of the game's {ids.Count} languages ({string.Join(", ", ids)}) the window opened, fit its canvas, had its 3 tabs and their 4, 30 and 30 rows (the line about the game's events switch at the top of each), every row inside its column, the Defaults question{EdWorld.Some(f.Window, 8)}");
            Test.Check(f.OneLine.Count == 0, $"every one-line text fits its box at its smallest size (window, tabs, rows, the Defaults question; {f.Texts} texts measured in all){EdWorld.Some(f.OneLine, 8)}");
            Test.Check(f.Wrapped.Count == 0, $"every wrapped text fits its box's height (a row's label, the Defaults question){EdWorld.Some(f.Wrapped, 8)}");
            Test.Check(f.Drawn.Count == 0, $"every text is drawn inside its box (TMP's bounds of the drawn text, {Slack} px allowed){EdWorld.Some(f.Drawn, 8)}");
            Test.Check(f.Descriptions.Count == 0, $"every description the line at the bottom can show fits it at 75% without being cut ({f.DescriptionCount} in all, greyed ones and the two hints among them){EdWorld.Some(f.Descriptions, 8)}");
            Test.Check(f.Choices.Count == 0, $"every choice's word fits its dropdown's face and its open list at 80% ({f.ChoiceWords} words in all){EdWorld.Some(f.Choices, 8)}");
            Test.Check(f.Today.Count == 0, $"\"On today\" shown in its row fits its value box (220 wide, the row as tall as the value needs), drawn inside it, the rows under it moved down, in each of its {f.TodayCases} cases across the languages; its own value and height back after{EdWorld.Some(f.Today, 8)}");
            Test.Check(f.Status.Count == 0, $"Status shown in its row fits its value box, the rows stacked, with the mod on and switched off{EdWorld.Some(f.Status, 8)}");
            // a check like the others since the rows grow to their value (2026-12-19; a warning before, for the overflow known then)
            Test.Check(f.StatusStart.Count == 0, $"Status after a start that went wrong (a game update, a failed patch: shown only then) shown in its row fits its value box, the rows stacked{EdWorld.Some(f.StatusStart, 8)}");
            Test.Check(f.Glyphs.Count == 0, $"every character of every text measured has a glyph in the font it is drawn in, in every language{EdWorld.Some(f.Glyphs, 8)}");
            Test.Check(f.Notice.Count == 0 && f.Notices == languages * Tabs.Length, $"the line about the game's events switch drawn as the library's notice in every language and tab ({f.Notices} of {languages * Tabs.Length}): its band behind the row in the notice colour, as tall as the row, round its label and button, inside the column, the label in the notice colour, the row as tall as the label needs with the notice's room{EdWorld.Some(f.Notice, 8)}");

            if (written != null) Test.Warn($"the measures could not be written to {path}: {written}");
            else Test.Info($"{sheet.Lines} lines measured in {languages} languages: {path}; the game's language back to {languageWas}");
        }
    }

    // The game's own language, held by the suite: a test switches it as the game's Settings window does, without
    // saving, to see the window in each language's own font, and it is switched back at the end of a run however the
    // run ends.
    internal static class EdGameLanguage
    {
        private static string was;

        internal static void Keep() => was = GameSettings.Instance != null ? GameSettings.Instance.language : null;

        internal static void Back()
        {
            string id = was;
            was = null;
            GameSettings gs = GameSettings.Instance;
            if (id == null || gs == null || gs.language == id) return;
            Switch(gs, id);
        }

        // The language, its fonts on the game's labels (the fonts the options window copies when it opens) and the
        // game's localized labels; the game's settings file isn't written.
        internal static void Switch(GameSettings gs, string id)
        {
            gs.language = id;
            gs.ApplyLanguageSettings(applySave: false);
            GUIElements.Instance?.UpdateLocalizedLabels();
            TextStyleComponent.RefreshAll();
        }
    }
}
