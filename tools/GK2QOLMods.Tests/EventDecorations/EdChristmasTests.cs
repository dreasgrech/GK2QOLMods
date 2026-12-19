extern alias EDasm;
using System;
using System.Collections;
using System.Collections.Generic;
using GK2ModTestBench;
using UnityEngine;
using ED = EDasm::GK2EventDecorations;

namespace GK2QOLMods.Tests
{
    // Christmas (game 1.014; docs/seasonal-events.md, "Game 1.014"), built as Halloween: what the game hears of it, its two
    // head tables beside Halloween's, and its decorations in the world. Every test starts from EdRun.Arrange (Christmas
    // and Halloween on Never, every part on Never) and puts it back.
    internal static class EdChristmasTests
    {
        private static ChristmasConditionalLoadContentPart Condition()
        {
            foreach (ChristmasConditionalLoadContentPart p in Resources.FindObjectsOfTypeAll<ChristmasConditionalLoadContentPart>())
            {
                if (p != null) return p;
            }
            return null;
        }

        // Every combination of Christmas's mode (Always, Never) and its three parts (with it, Never): the gate (the snow's
        // and the game's scripts'), the decorations' condition, a zombie head of Christmas's table, the snow day's
        // start row. Halloween on Never throughout, so its table can't answer.
        internal static IEnumerator Told()
        {
            if (!EdRun.Ready()) yield break;
            EdRun.Arrange();
            try
            {
                ChristmasConditionalLoadContentPart condition = Condition();
                GameLogicDef snowRow = EdWorld.GhostRow("christmas_snow_start");
                if (condition == null || snowRow == null || snowRow.condition == null)
                {
                    Test.Fail($"the game's Christmas pieces weren't found (the condition {condition != null}, the snow row {snowRow != null})");
                    yield break;
                }
                ED.Events.Halloween.Mode.Value = ED.EventMode.Off;
                var wrong = new List<string>();
                int cases = 0;
                foreach (ED.EventMode mode in new[] { ED.EventMode.On, ED.EventMode.Off })
                {
                    foreach (ED.PieceMode dv in new[] { ED.PieceMode.Event, ED.PieceMode.Off })
                    {
                        foreach (ED.PieceMode hv in new[] { ED.PieceMode.Event, ED.PieceMode.Off })
                        {
                            foreach (ED.PieceMode sv in new[] { ED.PieceMode.Event, ED.PieceMode.Off })
                            {
                                ED.Christmas.Decorations.Value = ED.PieceMode.Off; // nothing goes up on the way
                                ED.Events.Christmas.Mode.Value = mode;
                                ED.Christmas.SantaHats.Value = hv;
                                ED.Christmas.Snow.Value = sv;
                                ED.Christmas.Decorations.Value = dv;
                                cases++;
                                bool on = mode == ED.EventMode.On;
                                bool d = on && dv == ED.PieceMode.Event, h = on && hv == ED.PieceMode.Event, s = on && sv == ED.PieceMode.Event;
                                string at = $"{mode}, decorations {dv}, hats {hv}, snow {sv}";
                                bool gate = TemporaryEventDates.IsChristmasEvent(), gateDated = TemporaryEventDates.IsChristmasEvent(DateTime.Now);
                                bool load = condition.ShouldLoad();
                                int head = TemporaryEventHeadSkinOverride.Resolve(1050);
                                bool row = snowRow.condition.EvaluateBool();
                                if (gate != s || gateDated != s) wrong.Add($"{at}: the gate {gate}/{gateDated}, not {s}");
                                if (load != d) wrong.Add($"{at}: the decorations asked for {load}, not {d}");
                                if (head != (h ? 1062 : 1050)) wrong.Add($"{at}: head 1050 shown as {head}");
                                if (row != s) wrong.Add($"{at}: the snow row's condition {row}, not {s}");
                                if (ED.Events.Bypass != 0) wrong.Add($"{at}: the way past the mod left open ({ED.Events.Bypass})");
                            }
                        }
                    }
                    yield return null;
                }
                Test.Check(wrong.Count == 0, $"{cases - wrong.Count} of {cases} combinations of Christmas's mode and parts: the gate and the snow row hear the snow part, the decorations' condition the decorations part, head 1050 its Santa hat by the hats part{EdWorld.Some(wrong, 8)}");
            }
            finally
            {
                EdRun.Arrange();
            }
        }

        // The two tables together, both events on Always with their head parts: the game's order (Halloween's table
        // first), a head Halloween's doesn't swap asked of Christmas's; each part on Never takes its own table away only.
        internal static IEnumerator Heads()
        {
            if (!EdRun.Ready()) yield break;
            EdRun.Arrange();
            try
            {
                ED.Halloween.ZombieHead.Value = ED.PieceMode.Event;
                ED.Christmas.SantaHats.Value = ED.PieceMode.Event;
                ED.Events.Christmas.Mode.Value = ED.EventMode.On;
                int a = TemporaryEventHeadSkinOverride.Resolve(1051), b = TemporaryEventHeadSkinOverride.Resolve(1050),
                    c = TemporaryEventHeadSkinOverride.Resolve(124), n = TemporaryEventHeadSkinOverride.Resolve(987654);
                Test.Check(a == 1060 && b == 1062 && c == 127 && n == 987654,
                    $"both on: 1051 as Halloween's {a} (1060), 1050 as Christmas's {b} (1062), 124 as {c} (127), a head neither table names as itself");
                ED.Halloween.ZombieHead.Value = ED.PieceMode.Off;
                int a2 = TemporaryEventHeadSkinOverride.Resolve(1051);
                ED.Halloween.ZombieHead.Value = ED.PieceMode.Event;
                ED.Christmas.SantaHats.Value = ED.PieceMode.Off;
                int b2 = TemporaryEventHeadSkinOverride.Resolve(1050), a3 = TemporaryEventHeadSkinOverride.Resolve(1051);
                Test.Check(a2 == 1061 && b2 == 1050 && a3 == 1060,
                    $"Halloween's head on Never: 1051 as Christmas's {a2} (1061); the Santa hats on Never: 1050 as itself ({b2}), 1051 still Halloween's {a3}");
                // the ghost on Always must not bring Halloween's table (the head is answered by its own part, not the gate)
                ED.Halloween.ZombieHead.Value = ED.PieceMode.Off;
                ED.Christmas.SantaHats.Value = ED.PieceMode.Event;
                ED.Halloween.Ghost.Value = ED.PieceMode.Event; // no frame passes while the ghost's Halloween is on
                int a4 = TemporaryEventHeadSkinOverride.Resolve(1051);
                ED.Halloween.Ghost.Value = ED.PieceMode.Off;
                Test.Check(a4 == 1061, $"the ghost with Halloween, Halloween's head on Never: 1051 as Christmas's {a4} (1061), not Halloween's");
                yield return null;
            }
            finally
            {
                EdRun.Arrange();
            }
        }

        // The game's own events switch (game 1.014, its Settings row "temporary events") against the mod's settings, in the
        // running game (the user, 2026-12-18: the mod's word wins; "By date" with the game's dates is the game's to decide).
        // The game's dates made to say Christmas; the switch turned off and on as the game's row does it (the value, then
        // the game's own notice, without writing the game's settings file); the decorations and a Santa-hat head looked at.
        internal static IEnumerator GameSwitch()
        {
            if (!EdRun.Ready()) yield break;
            EdRun.Arrange();
            try
            {
                if (!EdRun.InSeason())
                {
                    Test.Skip("the game's dates can't be made to say Christmas here: the switch's rows can't be told apart");
                    yield break;
                }
                ED.Events.Christmas.Mode.Value = ED.EventMode.Auto;
                ED.Christmas.Decorations.Value = ED.PieceMode.Event;
                ED.Christmas.SantaHats.Value = ED.PieceMode.Event;
                yield return Test.Frames(3);
                Test.Check(Content(out _) != null && TemporaryEventHeadSkinOverride.Resolve(1050) == 1062,
                    $"the game's switch on, Christmas by date: the decorations up ({Content(out _) != null}), head 1050 in its Santa hat ({TemporaryEventHeadSkinOverride.Resolve(1050)})");

                SwitchGame(false);
                yield return Test.Frames(3);
                Test.Check(Content(out _) == null && TemporaryEventHeadSkinOverride.Resolve(1050) == 1050,
                    $"the game's switch off, Christmas by date: the game decides, the decorations down ({Content(out _) == null}), head 1050 as itself ({TemporaryEventHeadSkinOverride.Resolve(1050)})");

                ED.Events.Christmas.Mode.Value = ED.EventMode.On;
                yield return Test.Frames(3);
                Test.Check(Content(out _) != null && TemporaryEventHeadSkinOverride.Resolve(1050) == 1062,
                    $"the game's switch off, Christmas on Always: the mod's word wins, the decorations up ({Content(out _) != null}), head 1050 in its Santa hat ({TemporaryEventHeadSkinOverride.Resolve(1050)})");

                SwitchGame(true);
                ED.Events.Christmas.Mode.Value = ED.EventMode.Off;
                yield return Test.Frames(3);
                Test.Check(Content(out _) == null && TemporaryEventHeadSkinOverride.Resolve(1050) == 1050,
                    $"the game's switch on, Christmas on Never: the mod's word wins, the decorations down ({Content(out _) == null}), head 1050 as itself ({TemporaryEventHeadSkinOverride.Resolve(1050)})");
            }
            finally
            {
                SwitchGame(true);
                EdRun.Arrange();
            }
        }

        // The game's row: its value, then the game's own notice (what GameSettings.ApplyTemporaryEventsSettings does but
        // the settings file's save, which a test never writes).
        private static void SwitchGame(bool on)
        {
            if (EdRun.GameEventsOn == on) return;
            EdRun.GameEventsOn = on;
            TemporaryEventDates.NotifyEventStateChanged();
        }

        internal static GameObject Content(out GameSceneConfig owner)
        {
            owner = null;
            List<GameSceneConfig> configs = MainGame.Instance?.gameSceneConfigs;
            if (configs == null) return null;
            for (int i = 0; i < configs.Count; i++)
            {
                if (configs[i] != null && configs[i].TryGetLoadedContent(ED.Decorations.ChristmasContentName, out GameObject go) && go != null)
                {
                    owner = configs[i];
                    return go;
                }
            }
            return null;
        }

        // The decorations in the world: up with Christmas, down on Never, nothing of them in the save; each area's switch
        // hides its own group, each kind's its own items, Santa's shadow its own object, the glow switch the lights, and
        // "block the way" the trees' colliders.
        internal static IEnumerator World()
        {
            if (!EdRun.Ready()) yield break;
            EdRun.Arrange();
            try
            {
                string savedBefore = EdWorld.SaveCounts();
                ED.Events.Christmas.Mode.Value = ED.EventMode.On;
                ED.Christmas.Decorations.Value = ED.PieceMode.Event;
                yield return Test.Frames(3);
                GameObject part = Content(out _);
                if (part == null)
                {
                    Test.Fail("Christmas on Always, its decorations with it: the decorations aren't up");
                    yield break;
                }
                Transform root = part.transform.Find("ChristmasDecorationsStatic");
                Transform santa = part.transform.Find("SantaShadow");
                Test.Check(root != null && santa != null && root.childCount == ED.Christmas.Areas.Count,
                    $"Christmas on Always: the decorations are up, laid out as audited ({(root != null ? root.childCount : 0)} groups for {ED.Christmas.Areas.Count} areas, Santa's shadow {(santa != null ? "there" : "missing")})");
                if (root == null) yield break;

                var wrong = new List<string>();
                foreach (ED.Area a in ED.Christmas.Areas)
                {
                    a.Entry.Value = false;
                    yield return null;
                    Transform g = root.Find(a.Key);
                    int othersOff = 0;
                    for (int i = 0; i < root.childCount; i++) if (root.GetChild(i) != g && !root.GetChild(i).gameObject.activeSelf) othersOff++;
                    if (g == null || g.gameObject.activeSelf || othersOff > 0) wrong.Add($"{a.Key}: its group {(g == null ? "missing" : g.gameObject.activeSelf ? "still shown" : "hidden")}, {othersOff} other(s) hidden");
                    a.Entry.Value = true;
                }
                Test.Check(wrong.Count == 0, $"each of the {ED.Christmas.Areas.Count} areas' switches hides its own group and nothing else{EdWorld.Some(wrong)}");

                wrong.Clear();
                foreach (ED.Kind k in ED.Christmas.Kinds)
                {
                    if (k.Prefix == null) continue;
                    k.Entry.Value = false;
                    yield return null;
                    int mine = 0, mineShown = 0, othersHidden = 0;
                    for (int g = 0; g < root.childCount; g++)
                    {
                        Transform group = root.GetChild(g);
                        for (int i = 0; i < group.childCount; i++)
                        {
                            Transform item = group.GetChild(i);
                            bool isMine = item.name.StartsWith(k.Prefix, StringComparison.Ordinal);
                            if (isMine) { mine++; if (item.gameObject.activeSelf) mineShown++; }
                            else if (!item.gameObject.activeSelf) othersHidden++;
                        }
                    }
                    if (mine == 0 || mineShown > 0 || othersHidden > 0) wrong.Add($"{k.Key}: {mine} item(s), {mineShown} still shown, {othersHidden} other(s) hidden");
                    k.Entry.Value = true;
                }
                Test.Check(wrong.Count == 0, $"each kind's switch hides its own items in every area and nothing else{EdWorld.Some(wrong)}");

                ED.Kind shadow = null;
                foreach (ED.Kind k in ED.Christmas.Kinds) if (k.Key == "SantaShadow") shadow = k;
                shadow.Entry.Value = false;
                yield return null;
                bool shadowHidden = !santa.gameObject.activeSelf, groupsKept = true;
                for (int i = 0; i < root.childCount; i++) groupsKept &= root.GetChild(i).gameObject.activeSelf;
                shadow.Entry.Value = true;
                yield return null;
                Test.Check(shadowHidden && groupsKept && santa.gameObject.activeSelf, $"Santa's shadow's switch hides it ({shadowHidden}) and nothing else ({groupsKept}), and shows it again ({santa.gameObject.activeSelf})");

                ED.Christmas.Glow.Value = false;
                yield return null;
                int glows = 0, lit = 0;
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    string n = t.name;
                    if (n.StartsWith("DecorLight", StringComparison.Ordinal) || n.StartsWith("Decor Light", StringComparison.Ordinal) || n.StartsWith("Point Light", StringComparison.Ordinal) || n.StartsWith("Fireflies", StringComparison.Ordinal))
                    {
                        glows++;
                        if (t.gameObject.activeSelf) lit++;
                    }
                }
                ED.Christmas.Glow.Value = true;
                Test.Check(glows > 0 && lit == 0, $"the glow switch puts out all {glows} lights (candle flames, lights, the trees' twinkling): {lit} still lit");

                ED.Christmas.BlockWay.Value = false;
                yield return null;
                int blockers = 0, blocking = 0;
                foreach (Collider c in root.GetComponentsInChildren<Collider>(true))
                {
                    if (c.gameObject.name.StartsWith("CapsuleObstacle", StringComparison.Ordinal)) { blockers++; if (c.enabled) blocking++; }
                }
                bool santaBox = santa.GetComponent<Collider>() == null || santa.GetComponent<Collider>().enabled;
                ED.Christmas.BlockWay.Value = true;
                Test.Check(blockers > 0 && blocking == 0 && santaBox, $"\"block the way\" off: {blocking} of the trees' {blockers} colliders still blocking; Santa's shadow's box still working ({santaBox})");

                ED.Christmas.Decorations.Value = ED.PieceMode.Off;
                yield return Test.Frames(3);
                Test.Check(Content(out _) == null && EdWorld.SaveCounts() == savedBefore,
                    $"the decorations on Never: down ({Content(out _) == null}); the save holds what it held before ({EdWorld.SaveCounts()})");
            }
            finally
            {
                EdRun.Arrange();
            }
        }
    }
}
