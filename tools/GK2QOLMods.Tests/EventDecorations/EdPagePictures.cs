extern alias EDasm;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using BepInEx;
using GK2ModTestBench;
using LazyBearTechnology;
using UnityEngine;
using ED = EDasm::GK2EventDecorations;
using UI = EDasm::GK2DreasUI;

namespace GK2QOLMods.Tests
{
    // The store pages' pictures of Christmas (the user, 2026-12-19: "lets automate as much as we can. i dont think we need
    // many screenshots"): a few views at the screen's own resolution, each centred on its subject, written to
    // BepInEx\GK2-page-pictures\<yyyyMMdd-HHmmss>\ with a pictures.tsv (file, what, time of day, lighting, camera, the
    // subject's box in the picture, luminance). tools/page-pictures.py cuts the media files from that folder with the
    // boxes media/README.md records. These are picture makers, not checks of the mod: a scenario checks only that its
    // pictures were written and that everything it changed is put back.
    //
    // The world is pictured as EdPictureTests pictures it (the world camera itself, its brain off, the HUD hidden:
    // EdCamera), the keeper never moved. The time of day and the lighting are the game's own, shown for the picture and
    // put back (EdTime): EnvironmentEngine.SetTimeOfDayFake, the game's "show this time" call (the light, the lamps, the
    // fog, the town's sounds follow; the clock stands still meanwhile; the scripts' time events skip shown times), and
    // the lighting preset the keeper's place would have (the keeper's own preset follows the keeper, not the camera: a
    // run from inside the house would light the village as indoors).
    internal static class EdPagePictures
    {
        internal const string FolderName = "GK2-page-pictures";

        // The dusk sweep: the outdoor lighting's keyframes in game 1.014 (the "outdoor" TimeOfDayPresets asset, read with
        // tools/game-bundles.py mono 2026-12-19) are at 0.673 (16:09) and 0.82 (19:41), the sunset's steps after; the
        // night lights' glow is the sun light's complement (LightFaker: Night lights lerp to 0 with _SunLight), drawn
        // the frame after. A time between is shown in steps and the one whose picture's mean luminance is nearest
        // DuskMean is taken: between the Halloween page's day pictures (halloween.png 0.292, street-halloween.png
        // 0.317) and its night picture (night.png 0.146), measured 2026-12-19 the way LookAt measures.
        private const float SweepFrom = 0.70f, SweepTo = 0.84f, SweepStep = 0.02f;
        private const float DuskMean = 0.21f;
        private const float DuskFallback = 0.75f; // the inside's time when no sweep ran in this run (the first pictures' 18:00 inside the tavern read well)
        private const float Noon = 0.5f;          // the zombie's time: its red hat readable
        private const float BrightLuminance = 0.6f;
        private const float FrontRadius = 5f;     // the tavern's front: the decorations whose middle is this near its door point (world units, on the ground)
        private const float SearchWait = 1f;      // seconds at each view for the zombies there to load
        private const int Colourful = 16;

        // The tavern's door, as the game names the points of its two teleports (read in its bundles 2026-12-19): one is
        // outside its front, the other inside; the one outside the tavern's inside is its front.
        private static readonly string[] DoorPoints = { "tp_point_tp_RT_tavern_enter", "tp_point_tp_RT_tavern_exit" };
        // Where the bundle puts them (RuinedTemple's GD points, 82baf3d3....bundle, read 2026-12-19): _enter at (66.24, 1.2,
        // -16.6), in the Village group's bounds, by the tavern's front; _exit at (-95.48, 0, -106.2), with the interiors.
        // The point outside, used when the save's points can't be read.
        private static readonly Vector3 FrontFromBundle = new Vector3(66.24f, 1.2f, -16.6f);

        // ------------------------------------------------------------------ the run's folder

        private static string folder;
        private static readonly StringBuilder index = new StringBuilder();
        private static float dusk = -1f; // the time the sweep chose in this run (-1: none yet)

        // A run's first picture makes its folder (the suite's hold begins a run with none).
        internal static void NewRun()
        {
            folder = null;
            index.Length = 0;
            dusk = -1f;
        }

        private static string Folder()
        {
            if (folder != null) return folder;
            folder = Path.Combine(Paths.BepInExRootPath, FolderName, DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            Directory.CreateDirectory(folder);
            index.Append("file\twhat\ttime of day\tlighting\tcamera position\tcamera size\tpicture\tsubject box\tluminance min/mean/max\tnotes\n");
            return folder;
        }

        // A picture written as PNG and listed; null, or why it couldn't be. name may hold a subfolder ("dusk-sweep/...").
        private static string Save(string name, EdPictureTests.Grab g, string what, string time, string lighting, string camera, string size, string subject,
                                   EdPictureTests.Look look, string notes)
        {
            Texture2D tex = null;
            try
            {
                string path = Path.Combine(Folder(), name.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                tex = new Texture2D(g.W, g.H, TextureFormat.RGBA32, false);
                tex.SetPixels32(g.Px);
                tex.Apply(false);
                File.WriteAllBytes(path, tex.EncodeToPNG());
                index.Append(name).Append('\t').Append(what).Append('\t').Append(time).Append('\t').Append(lighting).Append('\t').Append(camera).Append('\t')
                     .Append(size).Append('\t').Append(g.W).Append('x').Append(g.H).Append('\t').Append(subject ?? "-").Append('\t')
                     .Append($"{look.Min:0.000}/{look.Mean:0.000}/{look.Max:0.000}").Append('\t').Append(notes ?? "").Append('\n');
                File.WriteAllText(Path.Combine(Folder(), "pictures.tsv"), index.ToString(), new UTF8Encoding(false));
                return null;
            }
            catch (Exception e)
            {
                return e.GetType().Name + ": " + e.Message;
            }
            finally
            {
                if (tex != null) UnityEngine.Object.Destroy(tex);
            }
        }

        // A world picture: saved with where the camera stood, the time and lighting shown, the subject's box; what went
        // wrong added to wrong. The camera stands where the shot was taken (nothing moves it with its brain off).
        private static void SaveWorld(string name, EdPictureTests.Grab g, string what, Camera cam, Vector3 at, Bounds subject, string notes, List<string> wrong)
        {
            if (g.Error != null || g.Px == null)
            {
                wrong.Add($"{name}: {g.Error ?? "nothing read"}");
                return;
            }
            EdPictureTests.Look look = EdPictureTests.LookAt(g.Px);
            float bright = Bright(g.Px);
            string box = BoxOf(cam, subject, g.W, g.H);
            string all = $"{g.Source}; bright pixels (luminance {BrightLuminance} or more) {bright:P2}; the weather {Weather()}{(g.Moved ? "; the camera moved during the shot" : "")}" + (notes != null ? "; " + notes : "");
            string error = Save(name, g, what, EdTime.Said, EdTime.Lighting, $"({at.x:0.00}, {at.y:0.00}, {at.z:0.00})", cam.orthographicSize.ToString("0.###"), box, look, all);
            if (error != null) wrong.Add($"{name}: {error}");
            if (look.Colours < Colourful) wrong.Add($"{name} is blank ({look.Said})");
            Test.Info($"{name}: {g.W}x{g.H}, {look.Said}, at {EdTime.Said} ({EdTime.Lighting}); the subject at {box}; {all}");
        }

        // The share of pixels at BrightLuminance or above (lamps, candles, windows), over at most a million pixels.
        private static float Bright(Color32[] px)
        {
            int step = Math.Max(1, px.Length / 1000000), n = 0, bright = 0;
            for (int i = 0; i < px.Length; i += step)
            {
                Color32 c = px[i];
                if ((0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b) / 255f >= BrightLuminance) bright++;
                n++;
            }
            return n > 0 ? (float)bright / n : 0f;
        }

        // A box of the world where the camera stands now, in the picture's pixels from its top left (the form
        // media/README.md uses): left,top-right,bottom, clamped to the picture.
        private static string BoxOf(Camera cam, Bounds b, int w, int h)
        {
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            for (int c = 0; c < 8; c++)
            {
                var corner = new Vector3((c & 1) == 0 ? b.min.x : b.max.x, (c & 2) == 0 ? b.min.y : b.max.y, (c & 4) == 0 ? b.min.z : b.max.z);
                Vector3 v = cam.WorldToViewportPoint(corner);
                x0 = Mathf.Min(x0, v.x * w);
                x1 = Mathf.Max(x1, v.x * w);
                y0 = Mathf.Min(y0, (1f - v.y) * h);
                y1 = Mathf.Max(y1, (1f - v.y) * h);
            }
            int l = Mathf.Clamp(Mathf.FloorToInt(x0), 0, w), t = Mathf.Clamp(Mathf.FloorToInt(y0), 0, h);
            int r = Mathf.Clamp(Mathf.CeilToInt(x1), 0, w), bt = Mathf.Clamp(Mathf.CeilToInt(y1), 0, h);
            return $"{l},{t}-{r},{bt}";
        }

        private static string Weather()
        {
            WeatherData wd = MainGame.Instance != null && MainGame.Instance.GameSave != null ? MainGame.Instance.GameSave.weatherData : null;
            return wd == null ? "?" : (string.IsNullOrEmpty(wd.stateName) ? "(none)" : wd.stateName) + (wd.hasForceState ? " (held by the game)" : "");
        }

        // The game's day runs 0..1 from midnight.
        internal static string Clock(float t)
        {
            int minutes = Mathf.RoundToInt(Mathf.Repeat(t, 1f) * 24f * 60f) % (24 * 60);
            return $"{minutes / 60:00}:{minutes % 60:00}";
        }

        // ------------------------------------------------------------------ where things are

        private static Camera WorldCamera() => CameraSystem.Instance != null && CameraSystem.Instance.MainCamera != null ? CameraSystem.Instance.WorldCamera : null;

        private static Transform ChristmasGroup(string key)
        {
            GameObject part = EdChristmasTests.Content(out _);
            Transform root = part != null ? part.transform.Find("ChristmasDecorationsStatic") : null;
            return root != null ? root.Find(key) : null;
        }

        // The camera's spot whose view is centred on a box (in whole pixels from where the game had it, slid along the
        // view as EdPictureTests' plans are).
        private static Vector3 ViewOn(Camera cam, Bounds b)
        {
            EdPictureTests.Plan p = EdPictureTests.PlanFor(cam, b, EdCamera.Position, EdCamera.Ground);
            p.Middle(out int i, out int j);
            return p.At(i, j);
        }

        private static float Flat(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        // The Christmas tree of a group nearest its middle (on the ground), and every tree said.
        private static Transform MiddleTree(Transform group, Bounds groupBounds, List<Renderer> rs, out Bounds treeBounds, out string said)
        {
            Transform best = null;
            treeBounds = default;
            float bestD = float.MaxValue;
            var trees = new List<string>();
            foreach (Transform t in group.GetComponentsInChildren<Transform>(false))
            {
                if (!t.name.StartsWith("common_xmas_tree", StringComparison.Ordinal)) continue;
                bool inTree = false;
                for (Transform up = t.parent; up != null && up != group; up = up.parent) if (up.name.StartsWith("common_xmas_tree", StringComparison.Ordinal)) inTree = true;
                if (inTree || EdPictureTests.Drawn(t, out Bounds b, rs) == 0) continue;
                float d = Flat(b.center, groupBounds.center);
                trees.Add($"{t.name} at ({b.center.x:0.0}, {b.center.z:0.0}) {d:0.0} from the middle");
                if (d < bestD)
                {
                    bestD = d;
                    best = t;
                    treeBounds = b;
                }
            }
            said = $"the group's middle ({groupBounds.center.x:0.0}, {groupBounds.center.z:0.0}); its {trees.Count} tree(s): {(trees.Count == 0 ? "none" : string.Join("; ", trees))}";
            return best;
        }

        // The tavern's front: of the door's points, the one outside the tavern's inside (its Christmas group's bounds,
        // 4 units wider), the nearest the village's middle if more than one.
        private static bool TavernFront(Bounds inside, Bounds village, out Vector3 front, out string said)
        {
            front = default;
            var seen = new List<string>();
            float best = float.MaxValue;
            WorldData world = MainGame.Instance != null && MainGame.Instance.GameSave != null ? MainGame.Instance.GameSave.worldData : null;
            if (world == null)
            {
                said = "no world data";
                return false;
            }
            inside.Expand(4f);
            foreach (string id in DoorPoints)
            {
                List<GDPointData> points = null;
                try
                {
                    points = world.gdPointsData.GetGDPointsDataById(id);
                }
                catch (Exception e)
                {
                    seen.Add($"{id}: {e.GetType().Name}");
                }
                if (points == null || points.Count == 0)
                {
                    seen.Add($"{id}: none");
                    continue;
                }
                foreach (GDPointData p in points)
                {
                    if (p == null) continue;
                    Vector3 at = p.Position;
                    bool within = at.x >= inside.min.x && at.x <= inside.max.x && at.z >= inside.min.z && at.z <= inside.max.z;
                    float d = Flat(at, village.center);
                    seen.Add($"{id} at ({at.x:0.0}, {at.y:0.0}, {at.z:0.0}): {(within ? "inside the tavern" : $"outside, {d:0.0} from the village's middle")}");
                    if (within || d >= best) continue;
                    best = d;
                    front = at;
                }
            }
            said = "the door's points: " + string.Join("; ", seen);
            return best < float.MaxValue;
        }

        // The items of a group whose middle stands within FrontRadius of a point (on the ground): their bounds joined.
        private static int Near(Transform group, Vector3 at, List<Renderer> rs, ref Bounds union, List<string> names)
        {
            int n = 0;
            if (group == null) return 0;
            for (int i = 0; i < group.childCount; i++)
            {
                Transform item = group.GetChild(i);
                if (!item.gameObject.activeInHierarchy || EdPictureTests.Drawn(item, out Bounds b, rs) == 0 || Flat(b.center, at) > FrontRadius) continue;
                n++;
                names.Add(item.name);
                union.Encapsulate(b);
            }
            return n;
        }

        // ------------------------------------------------------------------ taking and giving back

        // The world camera and the time taken; false with the test failed when either can't be.
        private static bool Take(Camera cam)
        {
            if (!EdCamera.Take())
            {
                Test.Fail("the world camera could not be taken");
                return false;
            }
            Test.Info("the world camera taken: " + EdCamera.BrainSaid + (EdCamera.HudHidden ? "; the HUD hidden" : "; the HUD was not shown") + "; " + EdPictureTests.Probe(cam));
            if (!EdTime.Take())
            {
                Test.Fail("the game's time of day could not be taken (no environment engine)");
                return false;
            }
            Test.Info("the time of day taken: " + EdTime.Found);
            return true;
        }

        // Everything back: the time first (its check), the camera, the settings.
        private static void GiveBack()
        {
            try
            {
                string time = EdTime.Give(out bool back);
                if (time != null) Test.Check(back, "the time of day and the lighting put back: " + time);
            }
            finally
            {
                EdCamera.Give();
                EdRun.Arrange();
            }
        }

        // The dusk sweep at a view: each time shown, the view shot and kept in dusk-sweep\ (a later pick by eye needs no
        // second run, for each scenario that sweeps), the mean luminance nearest DuskMean taken (the later on a tie) when
        // no scenario of this run took one yet: every picture of a run at the same dusk.
        private static IEnumerator Dusk(Camera cam, Vector3 at, Bounds subject, string label, List<string> wrong)
        {
            bool choose = dusk < 0f;
            var rows = new List<string>();
            float best = -1f, bestGap = float.MaxValue;
            for (int k = 0; ; k++)
            {
                float t = SweepFrom + k * SweepStep;
                if (t > SweepTo + 0.0001f || Test.Aborted) break;
                string said = EdTime.Show(t, "outdoor");
                if (said != null) wrong.Add(said);
                yield return Test.Frames(3);
                var g = new EdPictureTests.Grab();
                yield return EdPictureTests.ShootAt(cam, at, g);
                if (g.Error != null || g.Px == null)
                {
                    rows.Add($"{Clock(t)}: {g.Error ?? "nothing read"}");
                    continue;
                }
                EdPictureTests.Look look = EdPictureTests.LookAt(g.Px);
                float bright = Bright(g.Px);
                string name = $"dusk-sweep/{label}-{Clock(t).Replace(":", "")}.png";
                string error = Save(name, g, $"the dusk sweep at the {label}: {Clock(t)}", EdTime.Said, EdTime.Lighting, $"({at.x:0.00}, {at.y:0.00}, {at.z:0.00})",
                                    cam.orthographicSize.ToString("0.###"), BoxOf(cam, subject, g.W, g.H), look, $"bright pixels {bright:P2}");
                if (error != null) wrong.Add($"{name}: {error}");
                rows.Add($"{Clock(t)} ({t:0.00}): mean {look.Mean:0.000}, bright {bright:P2}");
                float gap = Mathf.Abs(look.Mean - DuskMean);
                if (gap <= bestGap)
                {
                    bestGap = gap;
                    best = t;
                }
            }
            if (!choose)
            {
                Test.Info($"the dusk sweep at the {label} (luminance 0-1; kept in dusk-sweep\\): {string.Join("; ", rows)}. Here the nearest {DuskMean}: {(best >= 0f ? Clock(best) : "none")}; " +
                          $"the run's dusk stays {Clock(dusk)} ({dusk:0.00}), taken by an earlier scenario");
                yield break;
            }
            dusk = best >= 0f ? best : DuskFallback;
            Test.Info($"the dusk sweep at the {label} (luminance 0-1; kept in dusk-sweep\\): {string.Join("; ", rows)}. Taken: {Clock(dusk)} ({dusk:0.00}), " +
                      (best >= 0f ? $"its mean nearest {DuskMean} (between the Halloween page's day pictures, about 0.29-0.32, and its night picture, 0.146)" : $"no sweep picture read: {DuskFallback:0.00}"));
        }

        // ------------------------------------------------------------------ 1. the village square at dusk

        internal static IEnumerator Village()
        {
            if (!EdRun.Ready()) yield break;
            yield return EdWindowTests.Free();
            if (!EdWindowTests.Clear) yield break;
            Camera cam = WorldCamera();
            if (cam == null)
            {
                Test.Skip("there is no world camera (no game loaded)");
                yield break;
            }
            EdRun.Arrange();
            var rs = new List<Renderer>();
            var wrong = new List<string>();
            try
            {
                EdPictureTests.ChristmasOn();
                yield return Test.Frames(3);
                Transform group = ChristmasGroup("Village");
                if (group == null || EdPictureTests.Drawn(group, out Bounds gb, rs) == 0)
                {
                    Test.Fail("Christmas on Always: its Village group isn't up (or nothing of it is drawn)");
                    yield break;
                }
                Transform tree = MiddleTree(group, gb, rs, out Bounds tb, out string trees);
                Test.Info("the village square: " + trees);
                if (tree == null)
                {
                    Test.Fail("no Christmas tree (common_xmas_tree*) drawn in the Village group");
                    yield break;
                }
                if (!Take(cam)) yield break;
                Vector3 at = ViewOn(cam, tb);
                yield return EdPictureTests.Visit(cam, at, 0.5f);
                yield return Dusk(cam, at, tb, "village", wrong);
                string said = EdTime.Show(dusk, "outdoor");
                if (said != null) wrong.Add(said);
                yield return Test.Frames(3);
                var g = new EdPictureTests.Grab();
                yield return EdPictureTests.ShootAt(cam, at, g);
                SaveWorld("christmas-village.png", g, "Christmas: the village square at dusk, one view centred on the Village group's middle tree", cam, at, tb, $"the tree: {tree.name}", wrong);
                Test.Check(wrong.Count == 0, $"the village square pictured at dusk ({Clock(dusk)}) and the dusk sweep kept{EdWorld.Some(wrong)}");
            }
            finally
            {
                GiveBack();
            }
            if (folder != null) Test.Info("the pictures: " + folder);
        }

        // ------------------------------------------------------------------ 2. the tavern's front at dusk, twice

        // One view on the tavern's front: its door's point outside, and the decorations of both events within FrontRadius
        // of it (Christmas's Village group, Halloween's HalloweenVillage), framed from their bounds with both up; shot with
        // both events, then with Halloween taken down, from the same spot at the same shown time. Halloween's ghost and
        // zombie head stay Never (EdRun.Arrange): its decorations only. The view with both events is also the Nexus page
        // header's source (a 1300x372 cut at the picture's own pixels: one screen of 1300 or more wide holds it).
        internal static IEnumerator Tavern()
        {
            if (!EdRun.Ready()) yield break;
            yield return EdWindowTests.Free();
            if (!EdWindowTests.Clear) yield break;
            Camera cam = WorldCamera();
            if (cam == null)
            {
                Test.Skip("there is no world camera (no game loaded)");
                yield break;
            }
            EdRun.Arrange();
            var rs = new List<Renderer>();
            var wrong = new List<string>();
            try
            {
                EdPictureTests.ChristmasOn();
                ED.Halloween.Decorations.Value = ED.PieceMode.Event;
                Wait up = Test.Until(() => EdWorld.Up && EdChristmasTests.Content(out _) != null, 10f);
                yield return up;
                Transform village = ChristmasGroup("Village"), inside = ChristmasGroup("InteriorTavern");
                EdWorld.Survey hw = EdWorld.Look();
                Transform hwVillage = hw != null ? hw.Group("HalloweenVillage") : null;
                if (!up.Met || village == null || inside == null || hwVillage == null)
                {
                    Test.Fail($"Christmas and Halloween on Always with their decorations: up within 10 s {up.Met}; Christmas's Village group {(village != null ? "there" : "missing")}, InteriorTavern {(inside != null ? "there" : "missing")}; Halloween's HalloweenVillage {(hwVillage != null ? "there" : "missing")}");
                    yield break;
                }
                if (EdPictureTests.Drawn(inside, out Bounds ib, rs) == 0 || EdPictureTests.Drawn(village, out Bounds vb, rs) == 0)
                {
                    Test.Fail("nothing of Christmas's InteriorTavern or Village group is drawn: the tavern can't be placed");
                    yield break;
                }
                bool found = TavernFront(ib, vb, out Vector3 door, out string doors);
                Test.Info("the tavern's front: " + doors);
                if (!found)
                {
                    door = FrontFromBundle;
                    Test.Warn($"no point of the tavern's door outside it read from the save: the bundle's ({door.x:0.00}, {door.y:0.0}, {door.z:0.0}) used");
                }
                var union = new Bounds(door, Vector3.one);
                var xmasNames = new List<string>();
                var hwNames = new List<string>();
                int xmas = Near(village, door, rs, ref union, xmasNames), halloween = Near(hwVillage, door, rs, ref union, hwNames);
                Test.Info($"the tavern's front at ({door.x:0.0}, {door.y:0.0}, {door.z:0.0}): within {FrontRadius} of it {xmas} item(s) of Christmas ({string.Join(", ", xmasNames)}) and {halloween} of Halloween ({string.Join(", ", hwNames)}); framed on their bounds and the door, {union.min:F1} to {union.max:F1}");
                if (!Take(cam)) yield break;
                Vector3 at = ViewOn(cam, union);
                yield return EdPictureTests.Visit(cam, at, 0.5f);
                yield return Dusk(cam, at, union, "tavern", wrong);
                string said = EdTime.Show(dusk, "outdoor");
                if (said != null) wrong.Add(said);
                yield return EdPictureTests.Visit(cam, at, 0.3f);
                var both = new EdPictureTests.Grab();
                yield return EdPictureTests.ShootAt(cam, at, both);
                SaveWorld("tavern-christmas-halloween.png", both, "Christmas and Halloween: the tavern's front at dusk", cam, at, union, $"{xmas} Christmas and {halloween} Halloween item(s) near the door", wrong);

                ED.Halloween.Decorations.Value = ED.PieceMode.Off;
                Wait down = Test.Until(() => !EdWorld.Up, 10f);
                yield return down;
                if (!down.Met) wrong.Add("Halloween's decorations still up 10 s after being set to Never");
                yield return EdPictureTests.Visit(cam, at, 0.3f);
                var xmasOnly = new EdPictureTests.Grab();
                yield return EdPictureTests.ShootAt(cam, at, xmasOnly);
                SaveWorld("tavern-christmas.png", xmasOnly, "Christmas only: the tavern's front at dusk (the same view)", cam, at, union, $"{xmas} Christmas item(s) near the door", wrong);
                Test.Check(wrong.Count == 0 && halloween > 0 && xmas > 0, $"the tavern's front pictured twice at dusk ({Clock(dusk)}) from one spot: with both events ({halloween} Halloween item(s) framed) and Christmas only ({xmas} Christmas item(s) framed){EdWorld.Some(wrong)}");
            }
            finally
            {
                GiveBack();
            }
            if (folder != null) Test.Info("the pictures: " + folder);
        }

        // ------------------------------------------------------------------ 3. the tavern inside

        // One view on Christmas's InteriorTavern group, in the game's indoor lighting (the preset its door gives the keeper,
        // "indoor", read in its bundles) at this run's dusk.
        internal static IEnumerator TavernInside()
        {
            if (!EdRun.Ready()) yield break;
            yield return EdWindowTests.Free();
            if (!EdWindowTests.Clear) yield break;
            Camera cam = WorldCamera();
            if (cam == null)
            {
                Test.Skip("there is no world camera (no game loaded)");
                yield break;
            }
            EdRun.Arrange();
            var rs = new List<Renderer>();
            var wrong = new List<string>();
            try
            {
                EdPictureTests.ChristmasOn();
                yield return Test.Frames(3);
                Transform inside = ChristmasGroup("InteriorTavern");
                if (inside == null || EdPictureTests.Drawn(inside, out Bounds ib, rs) == 0)
                {
                    Test.Fail("Christmas on Always: its InteriorTavern group isn't up (or nothing of it is drawn)");
                    yield break;
                }
                if (!Take(cam)) yield break;
                float t = dusk >= 0f ? dusk : DuskFallback;
                string said = EdTime.Show(t, "indoor");
                if (said != null) wrong.Add(said);
                Vector3 at = ViewOn(cam, ib);
                yield return EdPictureTests.Visit(cam, at, 0.5f);
                var g = new EdPictureTests.Grab();
                yield return EdPictureTests.ShootAt(cam, at, g);
                SaveWorld("tavern-inside.png", g, "Christmas: inside the tavern", cam, at, ib, $"{inside.childCount} item(s) in the group; the time {(dusk >= 0f ? "of this run's dusk sweep" : "set (no sweep in this run)")}", wrong);
                Test.Check(wrong.Count == 0, $"inside the tavern pictured ({Clock(t)}, the indoor lighting){EdWorld.Some(wrong)}");
            }
            finally
            {
                GiveBack();
            }
            if (folder != null) Test.Info("the pictures: " + folder);
        }

        // ------------------------------------------------------------------ 4. a zombie in a Santa hat

        // Christmas's table swaps the zombie heads 1050 (to 1062) and 1051 (to 1061). Worker zombies are searched where
        // the camera looks (people are loaded where it looks): the keeper's spot, then each view of Christmas's PlayerZone
        // group (the keeper's grounds), a second at each; the first found is pictured in one view centred on it, at noon.
        // Skipped when none is loaded, with the heads seen at each place.
        internal static IEnumerator Zombie()
        {
            if (!EdRun.Ready()) yield break;
            yield return EdWindowTests.Free();
            if (!EdWindowTests.Clear) yield break;
            Camera cam = WorldCamera();
            if (cam == null)
            {
                Test.Skip("there is no world camera (no game loaded)");
                yield break;
            }
            EdRun.Arrange();
            var rs = new List<Renderer>();
            var wrong = new List<string>();
            try
            {
                EdPictureTests.ChristmasOn();
                yield return Test.Frames(3);
                int r1050 = TemporaryEventHeadSkinOverride.Resolve(1050), r1051 = TemporaryEventHeadSkinOverride.Resolve(1051);
                Test.Info($"Christmas on Always with its Santa hats: the game's lookup gives 1050 as {r1050} and 1051 as {r1051} (1062, 1061)");
                if (!Take(cam)) yield break;
                string said = EdTime.Show(Noon, "outdoor");
                if (said != null) wrong.Add(said);
                var spots = new List<(string Where, Vector3 At)> { ("where the keeper is", EdCamera.Position) };
                Transform grounds = ChristmasGroup("PlayerZone");
                if (grounds != null && EdPictureTests.Drawn(grounds, out Bounds gb, rs) > 0)
                {
                    EdPictureTests.Plan p = EdPictureTests.PlanFor(cam, gb, EdCamera.Position, EdCamera.Ground);
                    for (int j = 0; j < p.Ny; j++) for (int i = 0; i < p.Nx; i++) spots.Add(($"the keeper's grounds, view {i},{j}", p.At(i, j)));
                }
                var seen = new List<string>();
                AnimationComponentBase zombie = null;
                int head = 0;
                string where = null;
                foreach ((string w, Vector3 spot) in spots)
                {
                    if (Test.Aborted) break;
                    yield return EdPictureTests.Visit(cam, spot, SearchWait);
                    var heads = new List<int>();
                    foreach (AnimationComponentBase a in UnityEngine.Object.FindObjectsByType<AnimationComponentBase>(FindObjectsSortMode.None))
                    {
                        SkinPresetGK2 skin = a != null && a.gameObject.activeInHierarchy ? a.SkinPreset : null;
                        if (skin == null || skin.head == null) continue;
                        int h = skin.head.id;
                        if (!heads.Contains(h)) heads.Add(h);
                        if (zombie == null && (h == 1050 || h == 1051))
                        {
                            zombie = a;
                            head = h;
                            where = w;
                        }
                    }
                    heads.Sort();
                    seen.Add($"{w}: {(heads.Count == 0 ? "none" : string.Join(", ", heads))}");
                    if (zombie != null) break;
                }
                Test.Info("the heads seen where the camera looked: " + string.Join("; ", seen));
                if (zombie == null)
                {
                    Test.Skip($"no zombie with head 1050 or 1051 was loaded where the camera looked ({seen.Count} views: the keeper's spot and the keeper's grounds)");
                    yield break;
                }
                if (EdPictureTests.Drawn(zombie.transform, out Bounds zb, rs) == 0)
                {
                    Test.Fail($"{zombie.name} (head {head}, {where}): nothing of it is drawn");
                    yield break;
                }
                Vector3 at = ViewOn(cam, zb);
                var g = new EdPictureTests.Grab();
                yield return EdPictureTests.ShootAt(cam, at, g);
                // where it is now (a worker walks while the view loads): the box the picture's crop centres on
                if (zombie != null && EdPictureTests.Drawn(zombie.transform, out Bounds now, rs) > 0) zb = now;
                var sprites = new List<string>();
                if (zombie != null)
                {
                    foreach (SpriteRenderer sr in zombie.GetComponentsInChildren<SpriteRenderer>(false))
                    {
                        if (sr.sprite != null && sr.sprite.name.IndexOf("_hed", StringComparison.Ordinal) >= 0) sprites.Add(sr.sprite.name);
                    }
                }
                string hat = (head == 1050 ? 1062 : 1061).ToString("D4");
                bool hatDrawn = false;
                foreach (string n in sprites) if (n.IndexOf(hat, StringComparison.Ordinal) >= 0) hatDrawn = true;
                Test.Info($"its head as drawn: {(sprites.Count == 0 ? "no sprite named \"_hed\"" : string.Join(", ", sprites))}: {(hatDrawn ? $"the hat's {hat}" : $"no {hat} in the names (look at the picture)")}");
                SaveWorld("santa-hat-zombie.png", g, $"Christmas: a zombie in a Santa hat (head {head})", cam, at, zb, $"{(zombie != null ? zombie.name : "?")}, found at {where}; its head sprites: {string.Join(", ", sprites)}", wrong);
                Test.Check(wrong.Count == 0, $"a zombie with head {head} pictured ({where}){EdWorld.Some(wrong)}");
            }
            finally
            {
                GiveBack();
            }
            if (folder != null) Test.Info("the pictures: " + folder);
        }

        // ------------------------------------------------------------------ 5. the options window

        // The whole screen with the options window open, in English: its Christmas tab (Christmas on Always, as every
        // picture shows it), then its General tab with the game's own events switch off, its notice line at the top (the
        // switch turned as the game's row turns it, unsaved; on again after). The window's place in the picture is its
        // subject box. The game's settings file is held meanwhile (EdRun.HoldGameSettingsFile): nothing here saves it.
        internal static IEnumerator Window()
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
            yield return EdWindowTests.Free();
            if (!EdWindowTests.Clear) yield break;
            EdRun.Arrange();
            string languageWas = gs.language;
            bool held = EdRun.HoldGameSettingsFile();
            var wrong = new List<string>();
            try
            {
                if (!held) Test.Info("the game's settings file could not be held (SaveSystem.SaveGameSettings not patched); nothing here saves it either way");
                EdPictureTests.ChristmasOn();
                if (gs.language != "en" && LLBase.AvailableLanguages.ContainsKey("en")) EdGameLanguage.Switch(gs, "en");
                yield return Test.Frames(2);
                UI.OptionsWindow.Open(page);
                yield return Test.Frames(2);
                if (!UI.OptionsWindow.IsShown || !UI.OptionsWindow.TestShowSection("Christmas"))
                {
                    Test.Fail("the options window or its Christmas tab didn't open");
                    yield break;
                }
                yield return Test.Frames(2);
                yield return ShootWindow("options-christmas.png", "the options window, Christmas tab (English)", wrong);

                EdRun.SwitchGame(false);
                if (!UI.OptionsWindow.TestShowSection("General")) wrong.Add("the General tab didn't show");
                yield return EdWindowTests.RefreshTick();
                bool line = EdWindowTests.LineRow() != null;
                if (!line) wrong.Add("the notice line isn't on the General tab with the game's switch off");
                yield return ShootWindow("options-notice.png", "the options window, General tab, the game's events switch off: its notice line", wrong);
                Test.Check(wrong.Count == 0 && (!held || EdRun.SavesHeld == 0),
                    $"the options window pictured: the Christmas tab, and the General tab with the notice line ({line}); the game's settings file not saved ({EdRun.SavesHeld} save(s) asked){EdWorld.Some(wrong)}");
            }
            finally
            {
                if (UI.OptionsWindow.IsOpen) UI.OptionsWindow.TestClose(back: true);
                EdRun.LetGameSettingsFileGo();
                if (gs.language != languageWas) EdGameLanguage.Switch(gs, languageWas);
                EdRun.Arrange(); // the game's switch on again, as the game's row turns it
            }
            if (folder != null) Test.Info("the pictures: " + folder);
        }

        private static IEnumerator ShootWindow(string name, string what, List<string> wrong)
        {
            yield return new WaitForEndOfFrame();
            EdPictureTests.WindowOnScreen(out int x0, out int y0, out int x1, out int y1, out int wantW, out int wantH);
            var g = new EdPictureTests.Grab();
            EdPictureTests.Read(g, null, 0, 0, Screen.width, Screen.height);
            if (g.Error != null || g.Px == null)
            {
                wrong.Add($"{name}: {g.Error ?? "nothing read"}");
                yield break;
            }
            EdPictureTests.Look look = EdPictureTests.LookAt(g.Px);
            bool onScreen = x0 >= 0 && y0 >= 0 && x1 <= Screen.width && y1 <= Screen.height;
            if (!onScreen) wrong.Add($"{name}: the window runs off the screen ({x0},{y0} to {x1},{y1} from the bottom left)");
            string box = $"{Mathf.Clamp(x0, 0, g.W)},{Mathf.Clamp(g.H - y1, 0, g.H)}-{Mathf.Clamp(x1, 0, g.W)},{Mathf.Clamp(g.H - y0, 0, g.H)}";
            string notes = $"the screen {Screen.width}x{Screen.height}; the window {x1 - x0}x{y1 - y0} on it (its own size {wantW}x{wantH})";
            string error = Save(name, g, what, $"{Clock(EnvironmentEngine.Instance != null ? EnvironmentEngine.Instance.timeOfDay : 0f)}, the game's own", "-", "-", "-", box, look, notes);
            if (error != null) wrong.Add($"{name}: {error}");
            if (look.Colours < Colourful) wrong.Add($"{name} is blank ({look.Said})");
            Test.Info($"{name}: {g.W}x{g.H}, {look.Said}; the window at {box}; {notes}");
        }
    }

    // The game's time of day and its lighting preset, shown for a picture and put back. Read from the game's code (1.014.3,
    // EnvironmentEngine, 2026-12-19): the shown time is the engine's own field timeOfDay; SetTimeOfDayFake(t) pauses the
    // clock (IsPaused), shows t (the light preset, the shader's _TimeOfDay, the ambient sounds) and tells the listeners
    // with "fake" set (the scripts' time events skip it); ResumeTimeOfDayFromData() shows the save's time again and
    // unpauses. The save's time (Data.TimeOfDay) doesn't move while the clock is paused. The lighting preset is the
    // engine's private timesOfDay, swapped here for one of its loaded presets (availablePresets) and back: the game's own
    // SetTimeOfDayPreset would also write the save's preset name, pause or wake the weather and switch the audio
    // snapshot. The suite's hold gives it back if a run ends in the middle.
    internal static class EdTime
    {
        private static EnvironmentEngine env;
        private static bool taken, pausedWas;
        private static float shownWas, realWas;
        private static TimeOfDayPresets presetWas;
        private static readonly FieldInfo presetField = typeof(EnvironmentEngine).GetField("timesOfDay", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo presetsField = typeof(EnvironmentEngine).GetField("availablePresets", BindingFlags.Instance | BindingFlags.NonPublic);

        // The engine only in a loaded game (EnvironmentEngine.Instance logs an error each time it finds none).
        private static EnvironmentEngine Engine => MainGame.Instance != null && MainGame.Instance.GameSave != null ? EnvironmentEngine.Instance : null;

        // What was found, for the log.
        internal static string Found => taken ? $"shown {EdPagePictures.Clock(shownWas)} ({shownWas:0.0000}), the save's {EdPagePictures.Clock(realWas)} ({realWas:0.0000}), the clock {(pausedWas ? "paused" : "running")}, lighting '{(presetWas != null ? presetWas.name : "?")}'" : "not taken";

        // The time shown now, for a picture's row.
        internal static string Said
        {
            get
            {
                EnvironmentEngine e = env ?? Engine;
                return e == null ? "?" : $"{EdPagePictures.Clock(e.timeOfDay)} ({e.timeOfDay:0.000})";
            }
        }

        internal static string Lighting
        {
            get
            {
                EnvironmentEngine e = env ?? Engine;
                TimeOfDayPresets p = e != null && presetField != null ? presetField.GetValue(e) as TimeOfDayPresets : null;
                return p != null ? p.name : "?";
            }
        }

        internal static bool Take()
        {
            if (taken) return true;
            EnvironmentEngine e = Engine;
            if (e == null) return false;
            env = e;
            realWas = e.Data.TimeOfDay; // Data first: it points the engine's own data at the save's
            pausedWas = e.IsPaused;
            shownWas = e.timeOfDay;
            presetWas = presetField != null ? presetField.GetValue(e) as TimeOfDayPresets : null;
            taken = true;
            // the clock stands from the moment its values are kept (else it runs on until the first time is shown, and
            // the save's time put back would be behind)
            e.IsPaused = true;
            return true;
        }

        // A time shown with a lighting preset (null: the one there is); null, or what couldn't be done.
        internal static string Show(float t, string preset)
        {
            if (!taken || env == null) return "the time isn't taken: nothing shown";
            string said = null;
            if (preset != null)
            {
                TimeOfDayPresets now = presetField != null ? presetField.GetValue(env) as TimeOfDayPresets : null;
                if (now == null || now.name != preset)
                {
                    var all = presetsField != null ? presetsField.GetValue(env) as Dictionary<string, TimeOfDayPresets> : null;
                    if (all != null && all.TryGetValue(preset, out TimeOfDayPresets p) && p != null) presetField.SetValue(env, p);
                    else said = $"the lighting '{preset}' isn't among the engine's loaded presets ({(all == null ? "none read" : string.Join(", ", all.Keys))}): '{(now != null ? now.name : "?")}' kept";
                }
            }
            env.SetTimeOfDayFake(t);
            return said;
        }

        // Everything as it was; what was done (null: nothing was taken). back: the shown time, the save's time, the clock's
        // pause and the lighting are what they were.
        internal static string Give(out bool back)
        {
            back = true;
            if (!taken) return null;
            taken = false;
            EnvironmentEngine e = env;
            env = null;
            try
            {
                if (e == null || Engine != e)
                {
                    back = false;
                    return "the environment engine is another than the one taken (a new scene): nothing put back";
                }
                if (presetWas != null && presetField != null) presetField.SetValue(e, presetWas);
                // The save's time moves only while the clock runs (CustomUpdate: SetTimeOfDay(shown + step)); the game
                // unpauses it only to sleep, rest or load a save (EnergySystem, MainGame.LoadGame), none of which a test
                // does. Had it run under a shown time, the save would hold the shown time plus the steps: set back, and
                // the check fails with it.
                float moved = e.Data.TimeOfDay;
                if (moved != realWas) e.Data.SetTimeOfDay(realWas);
                if (pausedWas) e.SetTimeOfDayFake(shownWas); // the game had the clock paused itself (a cutscene's shown time): shown again, still paused
                else e.ResumeTimeOfDayFromData();
                TimeOfDayPresets now = presetField != null ? presetField.GetValue(e) as TimeOfDayPresets : null;
                back = moved == realWas && e.IsPaused == pausedWas && e.timeOfDay == shownWas && e.Data.TimeOfDay == realWas && (presetWas == null || now == presetWas);
                return (moved != realWas ? $"THE SAVE'S TIME HAD MOVED to {moved:0.0000} (the clock ran under a shown time): set back; " : "") +
                       $"shown {EdPagePictures.Clock(e.timeOfDay)} ({e.timeOfDay:0.0000}, was {shownWas:0.0000}), the save's {e.Data.TimeOfDay:0.0000} (was {realWas:0.0000}), " +
                       $"the clock {(e.IsPaused ? "paused" : "running")} (was {(pausedWas ? "paused" : "running")}), lighting '{(now != null ? now.name : "?")}' (was '{(presetWas != null ? presetWas.name : "?")}')";
            }
            catch (Exception ex)
            {
                back = false;
                return $"putting it back threw {ex.GetType().Name}: {ex.Message}";
            }
            finally
            {
                presetWas = null;
            }
        }

        // The suite's hold's end.
        internal static void GiveBack() => Give(out _);
    }
}
