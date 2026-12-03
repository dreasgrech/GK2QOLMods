using System;
using System.Collections.Generic;
using UnityEngine;

namespace GK2EventDecorations
{
    // Halloween's ghost (npc_ghost) lives in every save from game 1.011 on and waits at the point RT_spot (where the game
    // places it: both at (-199.68, 0, 0) in RuinedTemple, read from the bundles 2026-11-11). During
    // the event its script walks it through the village at night; every step asks the event gate, and when the event is
    // off the step teleports it home. The walk home in the morning is the exception: its last step (the teleport) is a
    // callback the save doesn't keep, so a save made during that walk loads with the ghost walking to the village edge
    // and staying there for as long as the event is off (the plain game does the same after 7 November).
    // docs/seasonal-events.md, "Save safety". While Halloween is off this sends a ghost that stands away from home one
    // step event, and its own script takes it home.
    internal static class GhostHome
    {
        private const string GhostId = "npc_ghost";
        private const string HomePointId = "RT_spot";
        private const string StepEvent = "roll_action";
        private const float CheckEverySeconds = 10f;
        private const float AtHomeDistance = 0.5f;
        private const int MaxAttemptsPerLoad = 2; // a step that doesn't take it home (a changed script) stops the check

        private static int attempts;

        private static WorldData world; // the world the cached ghost belongs to; another one = a different save
        private static WgoData ghost;
        private static Vector3 home;
        private static bool found;
        private static float nextCheck;
        private static bool errorLogged;

        // MainGame.OnGameStarted: a save (or a new game) has finished loading.
        internal static void OnGameStarted()
        {
            world = null;
            nextCheck = 0f;
            Tick();
        }

        internal static void Tick()
        {
            if (!Plugin.Enabled.Value || !Plugin.SendGhostHome.Value || Time.unscaledTime < nextCheck)
            {
                return;
            }
            nextCheck = Time.unscaledTime + CheckEverySeconds;
            try
            {
                MainGame game = MainGame.Instance;
                if (game == null || game.gameState != MainGame.GameState.InGame || game.GameSave == null)
                {
                    return;
                }
                if (game.GameSave.worldData != world)
                {
                    Find(game.GameSave.worldData);
                }
                if (!found || TemporaryEventDates.IsHalloweenEvent() || ghost.MovementComponent.IsMoving)
                {
                    return;
                }
                if ((ghost.Position - home).sqrMagnitude <= AtHomeDistance * AtHomeDistance || attempts > MaxAttemptsPerLoad)
                {
                    return;
                }
                if (attempts == MaxAttemptsPerLoad)
                {
                    attempts++;
                    Plugin.Log.LogWarning($"Halloween's ghost still stands at {ghost.Position} after {MaxAttemptsPerLoad} steps home; left as it is until the next load.");
                    return;
                }
                attempts++;
                Plugin.Log.LogInfo($"Halloween is off and the ghost stands in the village at {ghost.Position}: sent home.");
                ghost.FireEvent(StepEvent);
            }
            catch (Exception e)
            {
                if (!errorLogged)
                {
                    errorLogged = true;
                    Plugin.Log.LogWarning($"Checking on Halloween's ghost failed; it is left as it is. {e.GetType().Name}: {e.Message}");
                }
            }
        }

        // ---- before a save is written (since 1.0.1)
        //
        // The game saves when the keeper wakes up (EnergySystem.StopSleeping -> SaveSystem.Save, its only caller in
        // 1.012.9): in the morning, the hour of the ghost's walk home. That walk's last step, the jump to its home
        // point, is the walk node's own callback (Flow_GoTo's onFinish; MovementComponent.onFinishPath, not saved),
        // and the walk carries no saved event for its end (its fireEventOnFinish is empty), so a save written during
        // it loads into a ghost that walks to the village's edge and stays: for the day while Halloween is on, until
        // the next Halloween once it is off and this mod is not there to send it home (the user, 2026-11-19: "it
        // seems like a bug"; with Halloween on Always there is such a morning every day of the year). A leg of the
        // night walk is different: it is saved with its event (roll_action), and at its end the game's own script
        // sends the ghost home when Halloween is off. So before a save is written, a ghost the game could not finish
        // by itself is put home here, as the walk's own last step would: one that is on its walk home, and one that
        // stands on no walk where that walk ends (what such a save loaded into). No save made with the mod running
        // then holds the state, and removing the mod needs no care. Read from the game's code 2026-11-19 (docs/seasonal-events.md, "Save safety").

        // Since game 1.013 rewrote the ghost's script (2026-12-02, docs/seasonal-events.md): the walk home carries a saved
        // next step ("went_home") there, so the check below for a saved event leaves it to the game, and the game puts a
        // stray ghost home at each load while Halloween is off. What follows still serves saves made on earlier builds.
        // Only the game's own walk home and its end are touched, told by where they lead: the point at the village's
        // edge that go_home walks to (and start_action places the ghost at). Anything else the ghost may be doing away
        // from home, now or in a later game (another walk without a saved next step, standing somewhere on purpose for
        // an event this mod doesn't know), is left as it is.
        private const string EdgePointId = "village_brothers_jeffry_02";
        private const float AtEdgeDistance = 1.5f;
        private static Vector3 edge;
        private static bool edgeFound;

        private static bool listening;
        private static System.Reflection.FieldInfo statusField, endField;
        private static bool statusLooked, endLooked, endUnreadableSaid;

        // Does the walk lead to the village's edge? Its destination is the game's private endPos; by plain reflection,
        // as the status. Unreadable (a later game): said once, and the walk is taken for the walk home, which is the
        // only walk without a saved next step the ghost's script has (read 2026-11-19).
        private static bool HeadsForEdge(MovementComponent m)
        {
            if (!endLooked)
            {
                endLooked = true;
                endField = typeof(MovementComponent).GetField("endPos", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            }
            if (endField != null)
            {
                try
                {
                    return ((Vector3)endField.GetValue(m) - edge).sqrMagnitude <= AtEdgeDistance * AtEdgeDistance;
                }
                catch
                {
                    endField = null;
                }
            }
            if (!endUnreadableSaid)
            {
                endUnreadableSaid = true;
                Plugin.Log.LogInfo("Where the ghost's walk leads can't be read in this version of the game: a walk of its own without a saved next step is taken for its walk home.");
            }
            return true;
        }

        // Listening to the game's own "a save is about to be written" (raised at the top of SaveSystem.Save, before
        // anything is prepared or serialized). An event, not a patch on Save: nothing of Save's body is depended on.
        internal static void ListenToSaves(bool on)
        {
            if (on == listening)
            {
                return;
            }
            if (on)
            {
                SaveSystem.OnSaveWriteStarted += BeforeSave;
            }
            else
            {
                SaveSystem.OnSaveWriteStarted -= BeforeSave;
            }
            listening = on;
        }

        // On a walk, or still working out its path. The game's own IsMoving is false while the path is being built;
        // its private status says both. By plain reflection on purpose: without the field (a later game), IsMoving
        // alone is asked, and the mod runs on.
        private static bool Busy(MovementComponent m)
        {
            if (!statusLooked)
            {
                statusLooked = true;
                statusField = typeof(MovementComponent).GetField("status", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            }
            if (statusField != null)
            {
                try
                {
                    return !Equals(statusField.GetValue(m), MovementComponent.Status.None);
                }
                catch
                {
                    statusField = null;
                }
            }
            return m.IsMoving;
        }

        internal static void BeforeSave()
        {
            if (!Plugin.Enabled.Value || !Plugin.SendGhostHome.Value)
            {
                return;
            }
            try
            {
                MainGame game = MainGame.Instance;
                if (game == null || game.gameState != MainGame.GameState.InGame || game.GameSave == null)
                {
                    return;
                }
                if (game.GameSave.worldData != world)
                {
                    Find(game.GameSave.worldData);
                }
                if (!found || !edgeFound || (ghost.Position - home).sqrMagnitude <= AtHomeDistance * AtHomeDistance)
                {
                    return;
                }
                MovementComponent m = ghost.MovementComponent;
                bool busy = Busy(m);
                if (busy)
                {
                    if (!string.IsNullOrEmpty(m.OnPathCompleteEvent))
                    {
                        return; // a leg of the night walk: saved with its next step, the game finishes it by itself
                    }
                    if (!HeadsForEdge(m))
                    {
                        return; // a walk without a saved next step to somewhere else: not the walk home (a later game's); not ours to end
                    }
                }
                else if ((ghost.Position - edge).sqrMagnitude > AtEdgeDistance * AtEdgeDistance)
                {
                    return; // standing somewhere that is not the walk home's end: left to the game (and, with Halloween off, to Tick)
                }
                Vector3 was = ghost.Position;
                if (busy)
                {
                    m.ForceStop(); // the walk home, its callback dropped with it: nothing jumps or walks later
                }
                ghost.Position = home; // as the walk's own last step does (Flow_SetWGOPosition)
                Plugin.Log.LogInfo(busy
                    ? $"A save is being written while the ghost is on its walk home (at {was}): it is put home now, the walk's last step, which the save would have lost."
                    : $"A save is being written while the ghost stands at the end of its walk home ({was}) on no walk: it is put home, the step a save lost before.");
            }
            catch (Exception e)
            {
                if (!errorLogged)
                {
                    errorLogged = true;
                    Plugin.Log.LogWarning($"Putting Halloween's ghost home before a save failed; it is left as it is. {e.GetType().Name}: {e.Message}");
                }
            }
        }

        private static void Find(WorldData data)
        {
            world = data;
            ghost = null;
            found = false;
            attempts = 0;
            if (data == null)
            {
                return;
            }
            // the quiet lookup: GetGDPointDataById warns when a point is missing (a game without the ghost)
            List<GDPointData> points = data.gdPointsData.GetGDPointsDataById(HomePointId);
            if (points == null || points.Count == 0 || points[0] == null)
            {
                return;
            }
            home = points[0].Position;
            List<GDPointData> edges = data.gdPointsData.GetGDPointsDataById(EdgePointId);
            edgeFound = edges != null && edges.Count > 0 && edges[0] != null;
            if (edgeFound)
            {
                edge = edges[0].Position;
            }
            List<GameSceneData> scenes = data.gameSceneDataList;
            for (int s = 0; s < scenes.Count && ghost == null; s++)
            {
                List<WgoData> wgos = scenes[s]?.wgoDataList;
                if (wgos == null)
                {
                    continue;
                }
                for (int w = 0; w < wgos.Count; w++)
                {
                    if (wgos[w] != null && wgos[w].id == GhostId)
                    {
                        ghost = wgos[w];
                        break;
                    }
                }
            }
            found = ghost != null;
        }
    }
}
