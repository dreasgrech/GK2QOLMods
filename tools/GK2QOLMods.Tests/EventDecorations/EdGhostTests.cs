extern alias EDasm;
using System;
using System.Collections;
using GK2ModTestBench;
using ED = EDasm::GK2EventDecorations;

namespace GK2QOLMods.Tests
{
    // Halloween's ghost. Its script (the game's, VisualScripts/WGODataScripts/npc_ghost) has three events:
    //   start_action  the evening's start: the ghost is put at the village's edge, then roll_action
    //   roll_action   a step: "is it Halloween?" yes: walk to a random village point (and roll_action again at its
    //                 end); no: straight back to its home point
    //   go_home       the morning: walk to the village's edge, then home
    // The mod answers the script's question with the Ghost setting, and sends home a ghost left standing in the
    // village while Halloween is off (the game loses the morning walk's last step in a save made during it). The
    // tests tell the ghost its events as the game's own evening row does (WgoData.FireEvent), never move it by hand.
    // Each makes its own start: a ghost that is out on its walk when the test begins is taken home first, and the
    // run's last check sets it on its evening again if its Halloween is on.
    internal static class EdGhostTests
    {
        private const string Start = "start_action", Step = "roll_action";

        // The ghost with its script running; null after saying why there is none to test with (a save without one:
        // nothing a test could make).
        private static EdWorld.Ghost Ghost()
        {
            EdWorld.Ghost g = EdWorld.FindGhost();
            if (g == null)
            {
                Test.Skip("this save has no ghost (npc_ghost) or no home point for it (RT_spot)");
                return null;
            }
            if (!g.HasScript)
            {
                Test.Warn("the ghost's script isn't running in this game (the game's own list of running scripts doesn't have it): it can't be told anything; not tested");
                return null;
            }
            return g;
        }

        // A ghost test brought the ghost home from a walk it was on when the run began (the last check of the run sets
        // it on its evening again when its Halloween is on).
        internal static bool TookHome;
        private static bool home;

        // Where every ghost test starts, whatever the hour and whatever the player's settings had the ghost doing: at
        // home and still. A ghost that is out is taken home by its own script's step with Halloween off (EdRun.Arrange
        // has set that); `home` says whether it is there.
        private static IEnumerator Home(EdWorld.Ghost g)
        {
            home = g.AtHome && !g.Busy;
            if (home) yield break;
            string was = $"{g.FromHome:0.0} from its home point, {(g.Busy ? "walking" : "standing")}";
            TookHome = true;
            SendHome(g);
            Wait there = Test.Until(() => g.AtHome && !g.Busy, 3f);
            yield return there;
            home = there.Met;
            if (home) Test.Info($"the ghost was out ({was}): taken home for the test");
            else Test.Warn($"the ghost was out ({was}) and its own step home didn't take it there ({g.FromHome:0.0} from its home point): not tested");
        }

        // Whatever a test did: the ghost home again, by its own script's step with Halloween off.
        internal static void SendHome(EdWorld.Ghost g)
        {
            if (g == null || g.Data == null || !g.HasScript || (g.AtHome && !g.Busy)) return;
            ED.Plugin.Enabled.Value = true;
            ED.Halloween.Ghost.Value = ED.PieceMode.Off;
            if (g.Busy) g.Data.MovementComponent.ForceStop();
            g.Data.FireEvent(Step);
        }

        // What the ghost's scripts are told, by the Ghost setting: the gate itself (the script's own question), and
        // the two rows of the balance behind the game's expression.
        internal static IEnumerator Told()
        {
            if (!EdRun.Ready()) yield break;
            EdRun.Arrange();
            try
            {
                GameLogicDef evening = EdWorld.GhostRow("halloween_npc_ghost_start_action"), morning = EdWorld.GhostRow("halloween_npc_ghost_go_home");
                if (evening == null || morning == null || evening.condition == null || morning.condition == null)
                {
                    Test.Fail("the game's balance has no halloween_npc_ghost_start_action or halloween_npc_ghost_go_home row with a condition any more: how the ghost starts has changed");
                    yield break;
                }
                bool Heard() => TemporaryEventDates.IsHalloweenEvent();
                bool Rows(bool yes) => evening.condition.EvaluateBool() == yes && morning.condition.EvaluateBool() == yes;
                // no frame passes while the answer is yes: the game's own evening row can't start the ghost under the test
                EdRun.Season(false);
                ED.Halloween.Ghost.Value = ED.PieceMode.Event; // Halloween is on Always where a test starts
                bool always = Heard() && Rows(true);
                ED.Events.Halloween.Mode.Value = ED.EventMode.Off;
                bool eventNever = !Heard() && Rows(false);
                ED.Events.Halloween.Mode.Value = ED.EventMode.Auto;
                ED.Halloween.Ghost.Value = ED.PieceMode.Off;
                EdRun.Season(true);
                bool never = !Heard() && Rows(false);
                ED.Events.Halloween.Mode.Value = ED.EventMode.On;
                bool neverThoughAlways = !Heard() && Rows(false);
                ED.Events.Halloween.Mode.Value = ED.EventMode.Auto;
                ED.Halloween.Ghost.Value = ED.PieceMode.Event;
                bool said1 = EdRun.SeasonNow, heard1 = Heard(), rows1 = Rows(said1);
                EdRun.Season(false);
                bool said2 = EdRun.SeasonNow, heard2 = Heard(), rows2 = Rows(said2);
                ED.Events.Halloween.Mode.Value = ED.EventMode.On;
                bool eventAlways = Heard() && Rows(true);
                ED.Halloween.Ghost.Value = ED.PieceMode.Off;
                Test.Check(always, $"the ghost with Halloween, Halloween on Always{(EdRun.SeasonNow ? "" : ", out of season")}: its script and both its rows hear Halloween");
                Test.Check(never && neverThoughAlways, $"the ghost on Never: they hear none, {(EdRun.ForceWorks ? "in season by the game's dates" : "by date")} ({never}) and with Halloween on Always ({neverThoughAlways})");
                Test.Check(eventNever, "the ghost with Halloween, Halloween on Never: none");
                Test.Check(heard1 == said1 && heard2 == said2 && rows1 && rows2 && eventAlways, $"with Halloween, Halloween by date: what the game's dates say (they say {said1}: heard {heard1}; they say {said2}: heard {heard2}); on Always again: heard {eventAlways}");
            }
            finally
            {
                EdRun.Arrange();
            }
        }

        // The script itself, in the running game: told to start its evening, the ghost goes out only when the mod says
        // Halloween, and its next step with Halloween off takes it home.
        internal static IEnumerator Walks()
        {
            if (!EdRun.Ready()) yield break;
            EdRun.Arrange();
            EdWorld.Ghost g = Ghost();
            if (g == null) yield break;
            yield return Home(g);
            if (!home) yield break;
            try
            {
                g.Data.FireEvent(Start);
                yield return Test.Frames(2);
                Test.Check(g.AtHome && !g.Moving, $"the ghost on Never: told to start its evening, it is at home ({g.FromHome:0.0} from its home point): its script's first step asks, hears no, and takes it home");

                ED.Halloween.Ghost.Value = ED.PieceMode.Event;
                g.Data.FireEvent(Start);
                yield return Test.Frames(2);
                Test.Check(!g.AtHome, $"the ghost with Halloween, Halloween on: told to start, it is out in the village ({g.FromHome:0} from its home point)");
                Wait walking = Test.Until(() => g.Moving, 10f);
                yield return walking;
                if (walking.Met) Test.Pass("and walks to a point of the village");
                else Test.Info("it didn't set off within 10 s (the game's own path finding, not the mod's answer): it stands at the village's edge");

                ED.Halloween.Ghost.Value = ED.PieceMode.Off;
                if (g.Busy) g.Data.MovementComponent.ForceStop(); // the walk ended here, as at its point
                g.Data.FireEvent(Step);
                yield return Test.Frames(2);
                Test.Check(g.AtHome && !g.Moving, $"set to Never while it is out: its next step takes it home ({g.FromHome:0.0} from its home point)");
            }
            finally
            {
                SendHome(g);
                EdRun.Arrange();
            }
        }

        // The mod's own fix: a ghost standing in the village while Halloween is off is sent home (the state a save
        // made during the morning walk loads into). Made here by starting its evening and stopping its walk.
        internal static IEnumerator SentHome()
        {
            if (!EdRun.Ready()) yield break;
            EdRun.Arrange();
            EdWorld.Ghost g = Ghost();
            if (g == null) yield break;
            yield return Home(g);
            if (!home) yield break;
            try
            {
                EdRun.Season(false); // "the mod switched off" below then hears no Halloween from the game's dates either
                ED.Halloween.Ghost.Value = ED.PieceMode.Event;
                g.Data.FireEvent(Start);
                Wait walking = Test.Until(() => g.Moving, 10f);
                yield return walking;
                if (g.Busy) g.Data.MovementComponent.ForceStop();
                yield return Test.Frames(2);
                if (g.AtHome || g.Busy)
                {
                    Test.Warn($"the ghost couldn't be left standing in the village ({g.FromHome:0.0} from home, {(g.Moving ? "walking" : "standing")}): not tested");
                    yield break;
                }
                Test.Pass($"the ghost stands in the village, {g.FromHome:0} from its home point, not walking");
                int mark = EdRun.Mark;
                const string sent = "the ghost stands in the village";

                // while Halloween is on for it, it is left alone
                ED.GhostHome.OnGameStarted();
                yield return Test.Frames(3);
                Test.Check(!g.AtHome && EdRun.Count(sent, mark) == 0, "while the ghost's Halloween is on it is left where it stands");

                // Halloween off, but the fix switched off in the cfg, or the whole mod off: left alone too
                ED.Halloween.Ghost.Value = ED.PieceMode.Off;
                ED.Plugin.SendGhostHome.Value = false;
                ED.GhostHome.OnGameStarted();
                yield return Test.Frames(3);
                Test.Check(!g.AtHome && EdRun.Count(sent, mark) == 0, "Halloween off with SendGhostHome = false in the cfg: left where it stands");
                ED.Plugin.SendGhostHome.Value = true;
                ED.Plugin.Enabled.Value = false;
                ED.GhostHome.OnGameStarted();
                yield return Test.Frames(3);
                Test.Check(!g.AtHome && EdRun.Count(sent, mark) == 0, "with the mod switched off: left where it stands, as the game leaves it");
                ED.Plugin.Enabled.Value = true;

                // the fix: at the game's start (and every ten seconds after it)
                ED.GhostHome.OnGameStarted();
                Wait home = Test.Until(() => g.AtHome, 3f);
                yield return home;
                Test.Check(home.Met && EdRun.Count(sent, mark) == 1, $"Halloween off: the mod sends it home, said once in the log ({g.FromHome:0.0} from its home point, {EdRun.Count(sent, mark)} line(s))");
                ED.GhostHome.OnGameStarted();
                yield return Test.Frames(3);
                Test.Check(g.AtHome && EdRun.Count(sent, mark) == 1, "and leaves a ghost that is at home alone");
            }
            finally
            {
                SendHome(g);
                EdRun.Arrange();
            }
        }

        // Is the mod among those the game tells that a save is about to be written (SaveSystem.OnSaveWriteStarted)?
        private static bool HearsSaves()
        {
            System.Reflection.FieldInfo f = typeof(SaveSystem).GetField("OnSaveWriteStarted", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            if (!(f?.GetValue(null) is Delegate d)) return false;
            foreach (Delegate one in d.GetInvocationList())
            {
                if (one.Method.DeclaringType == typeof(ED.GhostHome) && one.Method.Name == nameof(ED.GhostHome.BeforeSave)) return true;
            }
            return false;
        }

        // The mod's other fix (1.0.1): before a save is written, a ghost the game could not finish by itself is put
        // home. The game saves when the keeper wakes up, the hour of the ghost's walk home, and that walk's last step
        // (the jump home) is not saved; with Halloween on Always there is such a morning every day, and once the mod
        // was removed nothing sent the ghost home (the user, 2026-11-19). The test tells the ghost its own events and
        // calls the mod's handler of the game's "a save is about to be written" (no save is written by a test).
        internal static IEnumerator BeforeSave()
        {
            if (!EdRun.Ready()) yield break;
            EdRun.Arrange();
            EdWorld.Ghost g = Ghost();
            if (g == null) yield break;
            yield return Home(g);
            if (!home) yield break;
            try
            {
                const string said = "A save is being written";
                Test.Check(HearsSaves(), "the mod is told by the game when a save is about to be written (SaveSystem.OnSaveWriteStarted)");
                int mark = EdRun.Mark;
                ED.GhostHome.BeforeSave();
                Test.Check(g.AtHome && EdRun.Count(said, mark) == 0, "a save with the ghost at home: nothing done, nothing said");

                // a leg of the night walk: saved with its next step (roll_action), which the game takes by itself after
                // a load; left walking
                ED.Halloween.Ghost.Value = ED.PieceMode.Event; // Halloween is on Always where a test starts
                g.Data.FireEvent(Start);
                yield return Test.Frames(2);
                UnityEngine.Vector3 edge = g.Data.Position;
                Wait away = Test.Until(() => g.Busy && (g.Data.Position - edge).magnitude > 3f, 15f);
                yield return away;
                if (!away.Met)
                {
                    Test.Warn($"the ghost didn't walk off from the village's edge within 15 s ({(g.Busy ? "walking" : "standing")}, {(g.Data.Position - edge).magnitude:0.0} from it): the game's own path finding; not tested");
                    yield break;
                }
                string leg = g.Data.MovementComponent.OnPathCompleteEvent;
                ED.GhostHome.BeforeSave();
                Test.Check(leg == Step && !g.AtHome && g.Busy && EdRun.Count(said, mark) == 0, $"a save while the ghost is on a leg of its night walk (its saved next step: \"{leg}\"): left walking, {g.FromHome:0} from home");

                // the walk home. Up to game 1.012.9 its end is not saved (the case the fix is for); since 1.013 the game's
                // own script gives the walk a saved next step ("went_home", which sets the ghost home), so there the
                // fix must leave the walk to the game. Told apart by what the walk carries, not by a version.
                int saidBefore = 0; // the fix's lines so far, for the counts below
                g.Data.FireEvent("go_home");
                Wait homeward = Test.Until(() => g.Busy || g.AtHome, 10f);
                yield return homeward;
                string homeStep = g.Data.MovementComponent.OnPathCompleteEvent;
                if (!homeward.Met)
                {
                    Test.Warn($"the ghost couldn't be put on its walk home ({(g.Busy ? "walking" : "standing")}, {g.FromHome:0.0} from home, its saved next step \"{homeStep}\"): not tested");
                    yield break;
                }
                if (g.AtHome || !string.IsNullOrEmpty(homeStep))
                {
                    if (g.Busy)
                    {
                        ED.GhostHome.BeforeSave();
                        Test.Check(g.Busy && EdRun.Count(said, mark) == 0, $"a save during the walk home, which has a saved next step in this game (\"{homeStep}\"): left to the game, nothing said");
                    }
                    Wait byGame = Test.Until(() => g.AtHome && !g.Busy, 60f);
                    yield return byGame;
                    Test.Check(byGame.Met && EdRun.Count(said, mark) == 0, $"the game's own script takes the ghost home at the walk's end ({g.FromHome:0.0} from its home point, its saved next step was \"{homeStep}\"); the fix said nothing");
                    if (!byGame.Met) yield break;
                }
                else
                {
                    Test.Pass($"told the morning's go_home, the ghost walks to the village's edge with no saved next step, {g.FromHome:0} from home");
                    ED.Plugin.SendGhostHome.Value = false;
                    ED.GhostHome.BeforeSave();
                    bool leftByCfg = !g.AtHome && g.Busy;
                    ED.Plugin.SendGhostHome.Value = true;
                    ED.Plugin.Enabled.Value = false;
                    ED.GhostHome.BeforeSave();
                    bool leftWhenOff = !g.AtHome && g.Busy;
                    ED.Plugin.Enabled.Value = true;
                    Test.Check(leftByCfg && leftWhenOff && EdRun.Count(said, mark) == 0, $"a save during that walk with SendGhostHome = false in the cfg ({leftByCfg}) or the mod switched off ({leftWhenOff}): left as the game has it");
                    ED.GhostHome.BeforeSave();
                    Test.Check(g.AtHome && !g.Busy && EdRun.Count(said, mark) == 1, $"a save during the walk home: the ghost is put home first ({g.FromHome:0.0} from its home point, {(g.Busy ? "still walking" : "still")}), said once in the log");
                    Wait stirred = Test.Until(() => !g.AtHome || g.Busy, 3f);
                    yield return stirred;
                    Test.Check(!stirred.Met, "three seconds on it is still at home and still: nothing of the dropped walk came after");
                    saidBefore = 1;
                }

                // standing on no walk where the walk home ends, the village's edge (what a save made during that walk
                // loaded into): put home too, whatever Halloween says. start_action places the ghost at that very
                // point; its first walk is stopped before it has left it.
                g.Data.FireEvent(Start);
                yield return null;
                if (g.Busy) g.Data.MovementComponent.ForceStop();
                yield return Test.Frames(2);
                float fromEdge = (g.Data.Position - edge).magnitude;
                if (g.AtHome || g.Busy || fromEdge > 1f)
                {
                    Test.Warn($"the ghost couldn't be left standing at the village's edge ({g.FromHome:0.0} from home, {fromEdge:0.0} from the edge, {(g.Busy ? "walking" : "standing")}): not tested");
                    yield break;
                }
                ED.GhostHome.BeforeSave();
                Test.Check(g.AtHome && !g.Busy && EdRun.Count(said, mark) == saidBefore + 1, $"a save while the ghost stands at the village's edge on no walk, its Halloween on: put home ({g.FromHome:0.0} from its home point), said in the log");

                // standing anywhere else, on no walk: not the walk home's end, so not this fix's to move (a later game
                // may have the ghost stand somewhere on purpose); left where it is
                g.Data.FireEvent(Start);
                yield return Test.Frames(2);
                away = Test.Until(() => g.Busy && (g.Data.Position - edge).magnitude > 3f, 15f);
                yield return away;
                if (g.Busy) g.Data.MovementComponent.ForceStop();
                yield return Test.Frames(2);
                if (!away.Met || g.AtHome || g.Busy)
                {
                    Test.Warn($"the ghost couldn't be left standing further inside the village ({g.FromHome:0.0} from home, {(g.Busy ? "walking" : "standing")}): not tested");
                    yield break;
                }
                ED.GhostHome.BeforeSave();
                Test.Check(!g.AtHome && EdRun.Count(said, mark) == saidBefore + 1, $"a save while the ghost stands elsewhere in the village ({(g.Data.Position - edge).magnitude:0} from the edge): left where it stands, nothing said");
            }
            finally
            {
                SendHome(g);
                EdRun.Arrange();
            }
        }
    }
}
