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
using PI.NGSS;
using UnityEngine;
using ED = EDasm::GK2EventDecorations;
using PP = UnityEngine.Rendering.PostProcessing;
using UI = EDasm::GK2DreasUI;

namespace GK2QOLMods.Tests
{
    // Pictures for the eye, with the checks a picture allows: Christmas's decorations in the world area by area, Santa's
    // flyover, a townsperson in a Santa hat, and the options window's Christmas tab in three languages. Written to
    // BepInEx\GK2-ed-pictures\<yyyyMMdd-HHmmss>\ (one folder a run), each listed in its pictures.tsv.
    //
    // The world is the game's own render (the built-in pipeline, read from the game 2026-12-19): the world camera is
    // CameraSystem.WorldCamera (Camera.main is the deform texture's camera), driven by a CinemachineBrain; MainCamera
    // switches the WORLD_RENDER keyword around it, binds the depth copy and carries the post-processing; in its
    // Lightweight mode (and when it upscales) it renders into a point-filtered texture of its own (MainCamera.
    // RenderTexture) that is blitted to the screen; the light texture is rendered for the world camera only; the chunks
    // show what the world camera's frustum holds. A second camera would draw none of that faithfully, so the world
    // camera itself is moved: the brain switched off (EdCamera), the rotation and the lens kept, the camera stepped in
    // its own right and up directions a view at a time, in whole pixels of what it renders into, the chunks told after
    // each step; at the end of a frame its texture is read (in Native mode the screen, the HUD hidden) and the views
    // stitched. The screen's outermost line is drawn dark on every side (measured in the first run's pictures,
    // 2026-12-19: one pixel, about 15-25 of 255 against about 45 beside it), so the views overlap by Edge pixels on each
    // side and only their inside is stitched; a check finds any seam line still darker than the lines around it.
    // Everything is put back after, and by the suite's hold if a run ends in the middle.
    internal static class EdPictureTests
    {
        private const int MaxTiles = 30, MaxSide = 16384;
        // A stitched picture: its PNG is made in one frame. 2x3 views of 2560x1440 (Village, the largest area: 22 million
        // pixels) fit, so every area is pictured whole on a 1440p screen; a 4K screen caps Village again (said).
        private const long MaxPixels = 24000000L;
        private const int Edge = 4;            // each view's outer pixels left out of a stitched picture (two of the game's pixels at pixel size 2)
        private const float SeamDark = 12f;    // a seam line darker than the lines around it by more (mean luminance, 0-255): a dark seam (measured: 20-30 at the first run's seams, at most 7.4 elsewhere)
        private const int Colourful = 16;      // a picture with fewer different colours is taken as blank
        private const int ChannelStep = 8;     // a pixel differs when a channel moved more than this
        private const int SantaShots = 5;      // pictures of the flyover while it crosses
        private const float SantaEvery = 0.5f; // seconds between them when the flyover state's length can't be read (else spread over it)
        private const float SearchWait = 1f;   // seconds at each view for the townsfolk there to load (Hats)

        // ------------------------------------------------------------------ the run's folder

        private static string folder;
        private static readonly StringBuilder index = new StringBuilder();

        // A run's first picture makes its folder (EdCamera's hold begins a run with none).
        internal static void NewRun()
        {
            folder = null;
            index.Length = 0;
        }

        private static string Folder()
        {
            if (folder != null) return folder;
            folder = Path.Combine(Paths.BepInExRootPath, "GK2-ed-pictures", DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            Directory.CreateDirectory(folder);
            index.Append("picture\twhat\tsize\ttiles\tcolours\tluminance min/mean/max\tnotes\n");
            return folder;
        }

        internal struct Look
        {
            internal int Colours;
            internal float Min, Mean, Max;
            internal string Said => $"{Colours}{(Colours >= 4096 ? "+" : "")} colours, luminance {Min:0.00}/{Mean:0.00}/{Max:0.00}";
        }

        // How many different colours (counted up to 4096) and the luminance's spread, over at most a million pixels.
        internal static Look LookAt(Color32[] px)
        {
            var seen = new HashSet<int>();
            int step = Math.Max(1, px.Length / 1000000), n = 0;
            float min = 1f, max = 0f, sum = 0f;
            for (int i = 0; i < px.Length; i += step)
            {
                Color32 c = px[i];
                if (seen.Count < 4096) seen.Add((c.r << 16) | (c.g << 8) | c.b);
                float l = (0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b) / 255f;
                if (l < min) min = l;
                if (l > max) max = l;
                sum += l;
                n++;
            }
            return new Look { Colours = seen.Count, Min = n > 0 ? min : 0f, Max = max, Mean = n > 0 ? sum / n : 0f };
        }

        // The pixels that differ between two pictures of one size, counted only inside the mask when one is given (-1:
        // not of one size).
        private static int Differ(Color32[] a, Color32[] b, bool[] mask)
        {
            if (a == null || b == null || a.Length != b.Length || (mask != null && mask.Length != a.Length)) return -1;
            int n = 0;
            for (int i = 0; i < a.Length; i++)
            {
                if (mask != null && !mask[i]) continue;
                Color32 x = a[i], y = b[i];
                if (Math.Abs(x.r - y.r) > ChannelStep || Math.Abs(x.g - y.g) > ChannelStep || Math.Abs(x.b - y.b) > ChannelStep) n++;
            }
            return n;
        }

        // A picture written as PNG and listed; null, or why it couldn't be.
        private static string Save(string name, Color32[] px, int w, int h, string what, string tiles, Look look, string notes)
        {
            Texture2D tex = null;
            try
            {
                string path = Path.Combine(Folder(), name);
                tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.SetPixels32(px);
                tex.Apply(false);
                File.WriteAllBytes(path, tex.EncodeToPNG());
                index.Append(name).Append('\t').Append(what).Append('\t').Append(w).Append('x').Append(h).Append('\t').Append(tiles).Append('\t')
                     .Append(look.Colours).Append('\t').Append($"{look.Min:0.000}/{look.Mean:0.000}/{look.Max:0.000}").Append('\t').Append(notes ?? "").Append('\n');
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

        // ------------------------------------------------------------------ reading what was drawn

        // What a frame drew, read at its end: the world's own texture when it renders into one, else the screen.
        internal sealed class Grab
        {
            internal Color32[] Px;
            internal int W, H;
            internal string Source, Error;
            internal bool Moved; // the camera wasn't where it was put when the frame was drawn
        }

        internal static void ReadWorld(Grab g)
        {
            MainCamera mc = CameraSystem.Instance != null ? CameraSystem.Instance.MainCamera : null;
            RenderTexture rt = mc != null ? mc.RenderTexture : null;
            Read(g, rt, 0, 0, rt != null ? rt.width : Screen.width, rt != null ? rt.height : Screen.height);
            g.Source = rt != null ? "the world's render texture" : "the screen";
        }

        // Called at the end of a frame (WaitForEndOfFrame): rt, or the screen when null; a rectangle of it, from the
        // bottom left. Alpha made whole (the world's texture leaves it as the shaders wrote it).
        internal static void Read(Grab g, RenderTexture rt, int x, int y, int w, int h)
        {
            RenderTexture was = RenderTexture.active;
            Texture2D tex = null;
            try
            {
                RenderTexture.active = rt;
                tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(x, y, w, h), 0, 0, false);
                g.Px = tex.GetPixels32();
                for (int i = 0; i < g.Px.Length; i++) g.Px[i].a = 255;
                g.W = w;
                g.H = h;
            }
            catch (Exception e)
            {
                g.Error = e.GetType().Name + ": " + e.Message;
            }
            finally
            {
                RenderTexture.active = was;
                if (tex != null) UnityEngine.Object.Destroy(tex);
            }
        }

        // The world camera put at a spot, the chunks told, then wait seconds (real time) for parts that load.
        internal static IEnumerator Visit(Camera cam, Vector3 at, float wait)
        {
            cam.transform.position = at;
            ChunkManager chunks = LazySingleton<ChunkManager>.Instance;
            for (int f = 0; f < 3; f++)
            {
                if (chunks != null) chunks.ForceProcessVisibility();
                yield return null;
            }
            yield return Test.Seconds(wait);
            if (chunks != null) chunks.ForceProcessVisibility();
            yield return null;
        }

        // The world drawn at a spot (Visit, three frames and 0.3 s), then read at the end of a frame.
        internal static IEnumerator ShootAt(Camera cam, Vector3 at, Grab into)
        {
            yield return Visit(cam, at, 0.3f);
            yield return new WaitForEndOfFrame();
            into.Moved = (cam.transform.position - at).sqrMagnitude > 1e-8f;
            ReadWorld(into);
        }

        // ------------------------------------------------------------------ a picture of a part of the world

        // The views that hold a box of the world: the camera's own view (what it renders into), stepped in its right and
        // up directions by whole pixels from where the game had it, a view's inside (all but Edge pixels on each side)
        // apart from the next, and slid along its forward direction so the box's middle is as deep in the view as the
        // game's ground point was (an area far off along the ground would otherwise fall out of the near and far planes;
        // a slide along forward leaves an orthographic picture as it is).
        internal sealed class Plan
        {
            internal Vector3 P0, Right, Up, Slide;
            internal float Pw;          // world units a pixel
            internal int W, H;          // a view, as read
            internal int Sx, Sy;        // a view's inside: the step from one view to the next, and its share of the stitched picture
            internal int Nx, Ny, Kx0, Ky0, WantNx, WantNy;
            internal bool Capped;
            internal float MinR, MaxR, MinU, MaxU; // the box, in the camera's right and up
            internal float Depth, Slid;            // the ground point in front of the camera; how far the views are slid along forward

            internal Vector3 At(int i, int j) => P0 + Right * ((Kx0 + i * Sx) * Pw) + Up * ((Ky0 + j * Sy) * Pw) + Slide;

            // The stitched picture's span, in the camera's right and up.
            internal float CoverLeft => Vector3.Dot(P0, Right) + Kx0 * Pw - Sx * Pw / 2f;
            internal float CoverBottom => Vector3.Dot(P0, Up) + Ky0 * Pw - Sy * Pw / 2f;
            internal float CoverRight => CoverLeft + Nx * Sx * Pw;
            internal float CoverTop => CoverBottom + Ny * Sy * Pw;

            internal bool Holds => MinR >= CoverLeft - Pw && MaxR <= CoverRight + Pw && MinU >= CoverBottom - Pw && MaxU <= CoverTop + Pw;

            // A box's span in the camera's right and up.
            internal void Extent(Bounds b, out float r0, out float r1, out float u0, out float u1)
            {
                r0 = u0 = float.MaxValue;
                r1 = u1 = float.MinValue;
                for (int c = 0; c < 8; c++)
                {
                    var corner = new Vector3((c & 1) == 0 ? b.min.x : b.max.x, (c & 2) == 0 ? b.min.y : b.max.y, (c & 4) == 0 ? b.min.z : b.max.z);
                    float r = Vector3.Dot(corner, Right), u = Vector3.Dot(corner, Up);
                    r0 = Mathf.Min(r0, r);
                    r1 = Mathf.Max(r1, r);
                    u0 = Mathf.Min(u0, u);
                    u1 = Mathf.Max(u1, u);
                }
            }

            // The view whose middle is nearest the box's middle.
            internal void Middle(out int i, out int j)
            {
                float r = (MinR + MaxR) / 2f, u = (MinU + MaxU) / 2f;
                i = Mathf.Clamp(Mathf.FloorToInt((r - CoverLeft) / (Sx * Pw)), 0, Nx - 1);
                j = Mathf.Clamp(Mathf.FloorToInt((u - CoverBottom) / (Sy * Pw)), 0, Ny - 1);
            }

            // The view whose whole screen holds the most of the renderers' bounds (their area in the camera's right and
            // up), so a comparison looks at the group and not at a view beside it.
            internal void Busiest(List<Renderer> rs, out int bi, out int bj)
            {
                bi = 0;
                bj = 0;
                double best = -1;
                float hw = W * Pw / 2f, hh = H * Pw / 2f;
                for (int j = 0; j < Ny; j++)
                {
                    for (int i = 0; i < Nx; i++)
                    {
                        Vector3 c = At(i, j);
                        float cr = Vector3.Dot(c, Right), cu = Vector3.Dot(c, Up);
                        double area = 0;
                        foreach (Renderer r in rs)
                        {
                            if (r == null) continue;
                            Extent(r.bounds, out float r0, out float r1, out float u0, out float u1);
                            float a = Mathf.Max(0f, Mathf.Min(r1, cr + hw) - Mathf.Max(r0, cr - hw));
                            float b = Mathf.Max(0f, Mathf.Min(u1, cu + hh) - Mathf.Max(u0, cu - hh));
                            area += (double)a * b;
                        }
                        if (area > best)
                        {
                            best = area;
                            bi = i;
                            bj = j;
                        }
                    }
                }
            }
        }

        internal static Plan PlanFor(Camera cam, Bounds b, Vector3 p0, Vector3 ground)
        {
            MainCamera mc = CameraSystem.Instance.MainCamera;
            RenderTexture rt = mc != null ? mc.RenderTexture : null;
            Vector3 forward = cam.transform.forward;
            var p = new Plan { P0 = p0, Right = cam.transform.right, Up = cam.transform.up };
            p.Depth = Vector3.Dot(ground - p0, forward);
            p.Slid = Vector3.Dot(b.center - ground, forward);
            p.Slide = forward * p.Slid;
            p.W = rt != null ? rt.width : Screen.width;
            p.H = rt != null ? rt.height : Screen.height;
            p.Sx = Math.Max(1, p.W - 2 * Edge);
            p.Sy = Math.Max(1, p.H - 2 * Edge);
            p.Pw = 2f * cam.orthographicSize / Mathf.Max(1, p.H);
            p.Extent(b, out p.MinR, out p.MaxR, out p.MinU, out p.MaxU);
            float stepW = p.Sx * p.Pw, stepH = p.Sy * p.Pw;
            p.Nx = Mathf.Max(1, Mathf.CeilToInt((p.MaxR - p.MinR) / stepW - 0.001f));
            p.Ny = Mathf.Max(1, Mathf.CeilToInt((p.MaxU - p.MinU) / stepH - 0.001f));
            int nx = p.Nx, ny = p.Ny;
            p.WantNx = nx;
            p.WantNy = ny;
            while ((long)p.Nx * p.Ny > MaxTiles || (long)p.Nx * p.Sx * p.Ny * p.Sy > MaxPixels || p.Nx * p.Sx > MaxSide || p.Ny * p.Sy > MaxSide)
            {
                if (p.Nx >= p.Ny && p.Nx > 1) p.Nx--;
                else if (p.Ny > 1) p.Ny--;
                else break;
            }
            p.Capped = p.Nx != nx || p.Ny != ny;
            // the views' grid centred on the box, its first view's middle in whole pixels from where the camera stands
            float firstR = (p.MinR + p.MaxR) / 2f - (p.Nx - 1) * stepW / 2f, firstU = (p.MinU + p.MaxU) / 2f - (p.Ny - 1) * stepH / 2f;
            p.Kx0 = Mathf.RoundToInt((firstR - Vector3.Dot(p0, p.Right)) / p.Pw);
            p.Ky0 = Mathf.RoundToInt((firstU - Vector3.Dot(p0, p.Up)) / p.Pw);
            return p;
        }

        // The union of the shown renderers under a part, and how many there are.
        internal static int Drawn(Transform part, out Bounds b, List<Renderer> into)
        {
            b = default;
            into.Clear();
            bool any = false;
            foreach (Renderer r in part.GetComponentsInChildren<Renderer>(false))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                into.Add(r);
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            return into.Count;
        }

        private static int Visible(List<Renderer> rs)
        {
            int n = 0;
            foreach (Renderer r in rs) if (r != null && r.isVisible) n++;
            return n;
        }

        // The pixels of a view (w x h, from the bottom left, as read) inside the screen rects of the renderers: each one's
        // bounds' eight corners projected by the camera where it stands now, the rect widened by Edge pixels (a sprite's
        // last pixels, its glow's edge). count: how many pixels the mask holds.
        private static bool[] Mask(Camera cam, List<Renderer> rs, int w, int h, out int count)
        {
            var cover = new int[(w + 1) * h]; // per row: +1 where a rect starts, -1 where it ends
            foreach (Renderer r in rs)
            {
                if (r == null) continue;
                Bounds b = r.bounds;
                float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
                for (int c = 0; c < 8; c++)
                {
                    var corner = new Vector3((c & 1) == 0 ? b.min.x : b.max.x, (c & 2) == 0 ? b.min.y : b.max.y, (c & 4) == 0 ? b.min.z : b.max.z);
                    Vector3 v = cam.WorldToViewportPoint(corner);
                    x0 = Mathf.Min(x0, v.x * w);
                    x1 = Mathf.Max(x1, v.x * w);
                    y0 = Mathf.Min(y0, v.y * h);
                    y1 = Mathf.Max(y1, v.y * h);
                }
                int ix0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Clamp(x0, -1e6f, 1e6f)) - Edge, 0, w), ix1 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Clamp(x1, -1e6f, 1e6f)) + Edge, 0, w);
                int iy0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Clamp(y0, -1e6f, 1e6f)) - Edge, 0, h), iy1 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Clamp(y1, -1e6f, 1e6f)) + Edge, 0, h);
                if (ix0 >= ix1 || iy0 >= iy1) continue;
                for (int y = iy0; y < iy1; y++)
                {
                    cover[y * (w + 1) + ix0]++;
                    cover[y * (w + 1) + ix1]--;
                }
            }
            var mask = new bool[w * h];
            count = 0;
            for (int y = 0; y < h; y++)
            {
                int run = 0;
                for (int x = 0; x < w; x++)
                {
                    run += cover[y * (w + 1) + x];
                    if (run <= 0) continue;
                    mask[y * w + x] = true;
                    count++;
                }
            }
            return mask;
        }

        // Every view of the plan shot and stitched into one picture, each view's inside only (Edge pixels off each side).
        private sealed class Stitched
        {
            internal Color32[] Px;
            internal int W, H;
            internal string Error, Source;
            internal int MovedViews;
        }

        private static IEnumerator Shoot(Camera cam, Plan p, Stitched s)
        {
            s.W = p.Nx * p.Sx;
            s.H = p.Ny * p.Sy;
            s.Px = new Color32[s.W * s.H];
            for (int j = 0; j < p.Ny; j++)
            {
                for (int i = 0; i < p.Nx; i++)
                {
                    var g = new Grab();
                    yield return ShootAt(cam, p.At(i, j), g);
                    if (g.Error != null || g.Px == null || g.W != p.W || g.H != p.H)
                    {
                        s.Error = g.Error ?? $"a view read {g.W}x{g.H}, not {p.W}x{p.H}";
                        yield break;
                    }
                    s.Source = g.Source;
                    if (g.Moved) s.MovedViews++;
                    for (int y = 0; y < p.Sy; y++) Array.Copy(g.Px, (Edge + y) * p.W + Edge, s.Px, (j * p.Sy + y) * s.W + i * p.Sx, p.Sx);
                }
            }
        }

        // A line's mean luminance (0-255): a column (x) or a row (y, from the bottom) of the stitched picture.
        private static float LineMean(Stitched s, int at, bool column)
        {
            double sum = 0;
            int n = column ? s.H : s.W;
            for (int k = 0; k < n; k++)
            {
                Color32 c = column ? s.Px[k * s.W + at] : s.Px[at * s.W + k];
                sum += 0.2126 * c.r + 0.7152 * c.g + 0.0722 * c.b;
            }
            return (float)(sum / Math.Max(1, n));
        }

        // A stitched picture's seams: the line on each side of a seam against the mean of the two lines beyond each
        // side; those darker by more than SeamDark, and the largest drop of all (said in the picture's notes).
        private static List<string> DarkSeams(Stitched s, Plan p, out float worst)
        {
            var dark = new List<string>();
            worst = 0f;
            for (int i = 1; i < p.Nx; i++) Seam(s, i * p.Sx, true, dark, ref worst);
            for (int j = 1; j < p.Ny; j++) Seam(s, j * p.Sy, false, dark, ref worst);
            return dark;
        }

        private static void Seam(Stitched s, int at, bool column, List<string> dark, ref float worst)
        {
            int n = column ? s.W : s.H;
            if (at - 3 < 0 || at + 2 >= n) return;
            float around = (LineMean(s, at - 3, column) + LineMean(s, at - 2, column) + LineMean(s, at + 1, column) + LineMean(s, at + 2, column)) / 4f;
            for (int k = at - 1; k <= at; k++)
            {
                float line = LineMean(s, k, column), drop = around - line;
                if (drop > worst) worst = drop;
                if (drop > SeamDark) dark.Add($"{(column ? "column" : "row")} {k}{(column ? "" : " from the bottom")} at {line:0.0} against {around:0.0} around it");
            }
        }

        // What the camera and the world look like now: the probe line of each picture scenario, with what keeps a
        // picture moving when time is held (EdCamera.Freeze): the camera's own effects.
        internal static string Probe(Camera cam)
        {
            MainCamera mc = CameraSystem.Instance.MainCamera;
            RenderTexture rt = mc != null ? mc.RenderTexture : null;
            PP.PostProcessLayer layer = cam.GetComponent<PP.PostProcessLayer>();
            if (layer == null && mc != null) layer = mc.GetComponent<PP.PostProcessLayer>();
            var effects = new List<string>();
            PP.PostProcessVolume volume = mc != null ? mc.PostProcessVolume : null;
            PP.PostProcessProfile profile = volume != null ? volume.sharedProfile : null; // not .profile: that makes a copy
            if (profile != null)
            {
                foreach (PP.PostProcessEffectSettings fx in profile.settings)
                {
                    if (fx != null && fx.active && fx.enabled.value) effects.Add(fx.GetType().Name);
                }
            }
            var behaviours = new List<string>();
            foreach (Behaviour b in cam.GetComponents<Behaviour>()) if (b != null && b.enabled) behaviours.Add(b.GetType().Name);
            NGSS_FrustumShadows ngss = cam.GetComponent<NGSS_FrustumShadows>();
            EnvironmentEngine env = EnvironmentEngine.Instance;
            return $"probe: render mode {(mc != null ? mc.GetRenderType().ToString() : "?")}{(mc != null && mc.IsUpscaled ? " (upscaled)" : "")}, " +
                   $"the world drawn into {(rt != null ? $"a texture of {rt.width}x{rt.height} ({rt.filterMode})" : "the screen")}, screen {Screen.width}x{Screen.height}, pixel size {ResolutionConfig.PixelSize}; " +
                   $"world camera '{cam.name}' {cam.pixelWidth}x{cam.pixelHeight}, orthographic {cam.orthographic} size {cam.orthographicSize:0.###}, near {cam.nearClipPlane:0.##} far {cam.farClipPlane:0.##}, at {cam.transform.position:F3} turned {cam.transform.eulerAngles:F1}, " +
                   $"its ground point {CameraSystem.Instance.CameraGroundPos:F2}; Camera.main '{(Camera.main != null ? Camera.main.name : "none")}'; " +
                   $"its behaviours on: {(behaviours.Count == 0 ? "none" : string.Join(", ", behaviours))}; " +
                   $"post-processing {(PlatformFeatures.IsPostProcessingEnabled ? "on" : "off")} (its layer {(layer == null ? "none" : layer.enabled ? $"enabled, antialiasing {layer.antialiasingMode}" : "disabled")}; " +
                   $"the camera's volume's effects on: {(profile == null ? "no profile" : effects.Count == 0 ? "none" : string.Join(", ", effects))}); " +
                   $"NGSS frustum shadows {(ngss == null ? "none" : $"{(ngss.enabled ? "on" : "off")}, temporal jitter {(ngss.m_Temporal ? "on (a step every frame)" : "off")}")}; " +
                   $"the light texture's keyword USE_LIGHT_RT {(Shader.IsKeywordEnabled("USE_LIGHT_RT") ? "on" : "off")}; " +
                   $"game hour {(env != null ? (env.timeOfDay * 24f).ToString("0.0") : "?")}; Time.timeScale {Time.timeScale:0.##}";
        }

        // Christmas with its decorations and hats, without the snow: what every picture shows.
        internal static void ChristmasOn()
        {
            ED.Events.Christmas.Mode.Value = ED.EventMode.On;
            ED.Christmas.Decorations.Value = ED.PieceMode.Event;
            ED.Christmas.SantaHats.Value = ED.PieceMode.Event;
            ED.Christmas.Snow.Value = ED.PieceMode.Off;
        }

        private static string FileName(string s)
        {
            var sb = new StringBuilder(s.Length);
            foreach (char c in s) sb.Append(char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '-');
            return sb.ToString();
        }

        // ------------------------------------------------------------------ the decorations

        // Every area's group in one stitched picture (christmas-NN-<Area>.png). Then, at the view that holds most of the
        // group, three shots with the world held still (EdCamera.Freeze): the group on, on again, off. Counted only inside
        // the screen rects of the group's own renderers: the group off must change more pixels there than the same view
        // shot twice (the first run, 2026-12-19, counted whole views with the world running: outdoors the water, the
        // clouds, the lights and the townsfolk changed nearly as many pixels between two shots as the group did).
        internal static IEnumerator World()
        {
            if (!EdRun.Ready()) yield break;
            yield return EdWindowTests.Free();
            if (!EdWindowTests.Clear) yield break;
            Camera cam = CameraSystem.Instance != null ? CameraSystem.Instance.WorldCamera : null;
            if (cam == null || CameraSystem.Instance.MainCamera == null)
            {
                Test.Skip("there is no world camera (no game loaded)");
                yield break;
            }
            EdRun.Arrange();
            var renderers = new List<Renderer>();
            Transform root = null;
            try
            {
                ChristmasOn();
                yield return Test.Frames(3);
                GameObject part = EdChristmasTests.Content(out _);
                if (part == null)
                {
                    Test.Fail("Christmas on Always, its decorations with it: the decorations aren't up");
                    yield break;
                }
                root = part.transform.Find("ChristmasDecorationsStatic");
                Transform santa = part.transform.Find("SantaShadow");
                int groups = root != null ? root.childCount : 0, groupsShown = 0, items = 0;
                for (int g = 0; g < groups; g++)
                {
                    Transform group = root.GetChild(g);
                    if (group.gameObject.activeInHierarchy) groupsShown++;
                    items += group.childCount;
                }
                Test.Check(root != null && groups == ED.Christmas.Areas.Count && groupsShown == groups && santa != null && santa.gameObject.activeInHierarchy,
                    $"Christmas's decorations are up: {groupsShown} of {groups} groups shown for its {ED.Christmas.Areas.Count} areas, Santa's shadow {(santa == null ? "missing" : santa.gameObject.activeInHierarchy ? "shown (its picture is the flyover test's)" : "hidden")}");
                if (root == null) yield break;
                if (items == 112) Test.Pass("its groups hold the 112 items audited in game 1.014");
                else Test.Warn($"its groups hold {items} items, not the 112 audited in game 1.014: the game's content changed (docs/seasonal-events.md)");
                Test.Info(Probe(cam));

                if (!EdCamera.Take())
                {
                    Test.Fail("the world camera could not be taken");
                    yield break;
                }
                Test.Info("the world camera taken: " + EdCamera.BrainSaid + (EdCamera.HudHidden ? "; the HUD hidden" : "; the HUD was not shown"));
                Vector3 p0 = EdCamera.Position;
                var noDrawn = new List<string>();
                var notHeld = new List<string>();
                var capped = new List<string>();
                var blank = new List<string>();
                var seams = new List<string>();
                var same = new List<string>();
                var failed = new List<string>();
                var residual = new List<string>();
                bool heldSaid = false;
                for (int a = 0; a < ED.Christmas.Areas.Count; a++)
                {
                    ED.Area area = ED.Christmas.Areas[a];
                    Transform group = root.Find(area.Key);
                    string name = $"christmas-{a + 1:00}-{area.Key}.png";
                    if (group == null)
                    {
                        noDrawn.Add(area.Key + " (no group)");
                        continue;
                    }
                    if (Drawn(group, out Bounds b, renderers) == 0)
                    {
                        noDrawn.Add(area.Key);
                        continue;
                    }
                    Plan p = PlanFor(cam, b, p0, EdCamera.Ground);
                    var s = new Stitched();
                    yield return Shoot(cam, p, s);
                    if (s.Error != null)
                    {
                        failed.Add($"{area.Key}: {s.Error}");
                        continue;
                    }
                    int visible = Visible(renderers);
                    Look look = LookAt(s.Px);
                    if (!p.Holds && p.Capped) capped.Add($"{area.Key} (it needs {p.WantNx}x{p.WantNy} views of {p.W}x{p.H}, the picture takes {p.Nx}x{p.Ny}: at most {MaxTiles} views, {MaxPixels / 1000000}M pixels, {MaxSide} a side; its bounds {b.min:F1} to {b.max:F1})");
                    else if (!p.Holds) notHeld.Add($"{area.Key} (its bounds {b.min:F1} to {b.max:F1} outside the views)");
                    if (look.Colours < Colourful) blank.Add($"{area.Key} ({look.Said})");
                    List<string> dark = DarkSeams(s, p, out float worstSeam);
                    foreach (string d in dark) seams.Add($"{name}: {d}");

                    // the comparison: the view that holds most of the group, loaded with the world running, then three
                    // shots with the world held still: on, on again, the group off (put back whatever happens)
                    p.Busiest(renderers, out int ci, out int cj);
                    Vector3 at = p.At(ci, cj);
                    var running = new Grab();
                    yield return ShootAt(cam, at, running);
                    bool[] mask = Mask(cam, renderers, p.W, p.H, out int masked);
                    var on = new Grab();
                    var again = new Grab();
                    var off = new Grab();
                    bool wasShown = group.gameObject.activeSelf;
                    string held;
                    string thawed = null;
                    held = EdCamera.Freeze();
                    try
                    {
                        yield return Test.Frames(2);
                        yield return ShootAt(cam, at, on);
                        yield return ShootAt(cam, at, again);
                        group.gameObject.SetActive(false);
                        yield return ShootAt(cam, at, off);
                    }
                    finally
                    {
                        group.gameObject.SetActive(wasShown);
                        thawed = EdCamera.Thaw();
                    }
                    if (!heldSaid)
                    {
                        Test.Info("the world held for the comparison shots: " + held + "; " + thawed);
                        heldSaid = true;
                    }
                    string shotError = running.Error ?? on.Error ?? again.Error ?? off.Error;
                    if (shotError != null)
                    {
                        failed.Add($"{area.Key}'s comparison: {shotError}");
                        continue;
                    }
                    int noise = Differ(on.Px, again.Px, mask), gone = Differ(on.Px, off.Px, mask);
                    int noiseWhole = Differ(on.Px, again.Px, null), goneWhole = Differ(on.Px, off.Px, null), drift = Differ(running.Px, on.Px, mask);
                    bool differs = masked > 0 && gone >= 0 && noise >= 0 && gone > 2 * noise + 16;
                    // the whole view's counts beside the mask's: a group off changing far more outside its rects than in
                    // them would say the mask misses where it is drawn (a shader drawing away from Renderer.bounds)
                    string counted = $"in the {masked} pixels of its parts' screen rects at view {ci},{cj}: group off {gone} differ, shot twice held {noise} " +
                                     $"(the whole view: group off {goneWhole}, shot twice held {noiseWhole}; held against running, in the rects: {drift})";
                    residual.Add($"{area.Key} {noise} of {masked}");
                    if (!differs) same.Add($"{area.Key} ({(masked == 0 ? "none of its parts' screen rects in the view" : counted)}; {visible} of {renderers.Count} of its parts drawn{(area.Key.StartsWith("Interior", StringComparison.Ordinal) ? "; an interior" : "")})");
                    string notes = $"{s.Source}; bounds {b.min:F1} to {b.max:F1}; {visible} of {renderers.Count} parts drawn; {counted}; seams: largest drop {worstSeam:0.0} ({SeamDark} allowed); the views slid {p.Slid:0.##} along the view (the ground point {p.Depth:0.##} in front)" +
                                   (s.MovedViews > 0 ? $"; the camera moved during {s.MovedViews} view(s)" : "") + (p.Capped ? "; capped" : "");
                    string error = Save(name, s.Px, s.W, s.H, $"Christmas: {area.Label}", $"{p.Nx}x{p.Ny}", look, notes);
                    if (error != null) failed.Add($"{name}: {error}");
                    Test.Info($"{name}: {s.W}x{s.H} from {p.Nx}x{p.Ny} views, {look.Said}; {notes}");
                }

                Test.Check(noDrawn.Count == 0, $"every area of the {ED.Christmas.Areas.Count} has a part drawn (an enabled renderer){EdWorld.Some(noDrawn)}");
                Test.Check(failed.Count == 0, $"every picture was taken and written{EdWorld.Some(failed)}");
                Test.Check(notHeld.Count == 0, $"each area's picture holds the whole area (its renderers' bounds inside the stitched views){EdWorld.Some(notHeld)}");
                if (capped.Count > 0) Test.Warn($"an area too large for one picture within this test's limits is pictured around its middle only{EdWorld.Some(capped)}");
                Test.Check(blank.Count == 0, $"no picture is blank (at least {Colourful} colours in each){EdWorld.Some(blank)}");
                Test.Check(seams.Count == 0, $"no seam of a stitched picture is darker than the lines around it by more than {SeamDark} of 255 (each view's outer {Edge} pixels left out){EdWorld.Some(seams)}");
                Test.Info("what still moved with the world held (pixels differing between two held shots, in the group's screen rects): " + string.Join(", ", residual));
                Test.Check(same.Count == 0, $"each area's group switched off changes its picture inside its parts' screen rects, by more than twice the same view shot twice with the world held{EdWorld.Some(same, 11)}");
            }
            finally
            {
                EdCamera.Give();
                EdRun.Arrange();
            }
            if (folder != null) Test.Info("the pictures: " + folder);
        }

        // ------------------------------------------------------------------ Santa's flyover

        // A field of an object or of one of its base classes (the game's serialized ones are private or protected).
        private static object Field(object o, string name)
        {
            for (Type t = o?.GetType(); t != null; t = t.BaseType)
            {
                FieldInfo f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (f != null) return f.GetValue(o);
            }
            return null;
        }

        private static float FloatField(object o, string name) => Field(o, name) is float f ? f : float.NaN;

        // Santa's shadow, as the game's bundle made it: its root a trigger box (BoxCollider) with an
        // AnimationColliderTriggerComponent, Pivot an Animator, Pivot/GFX switched off at rest (Sprite, and the bells'
        // sound, PlaySoundOnEnable "santas_bells"). Nothing of it is drawn until a flyover: the trigger's settings read and
        // checked, then the flyover fired here (Pivot's Animator's trigger, as TrySetTrigger fires it), pictured while it
        // crosses with the camera following it, and everything put back (EdSanta; also by the camera's hold).
        internal static IEnumerator Santa()
        {
            if (!EdRun.Ready()) yield break;
            yield return EdWindowTests.Free();
            if (!EdWindowTests.Clear) yield break;
            Camera cam = CameraSystem.Instance != null ? CameraSystem.Instance.WorldCamera : null;
            if (cam == null || CameraSystem.Instance.MainCamera == null)
            {
                Test.Skip("there is no world camera (no game loaded)");
                yield break;
            }
            EdRun.Arrange();
            var renderers = new List<Renderer>();
            string back = null;
            bool atRest = false;
            try
            {
                ChristmasOn();
                yield return Test.Frames(3);
                GameObject part = EdChristmasTests.Content(out _);
                Transform santa = part != null ? part.transform.Find("SantaShadow") : null;
                if (santa == null || !santa.gameObject.activeInHierarchy)
                {
                    Test.Fail($"Christmas on Always: Santa's shadow is {(part == null ? "not there (no decorations up)" : santa == null ? "missing" : "hidden")}");
                    yield break;
                }

                // its trigger, as the game's bundle set it
                var trig = santa.GetComponent<AnimationColliderTriggerComponent>();
                if (trig == null)
                {
                    var names = new List<string>();
                    foreach (Component c in santa.GetComponents<Component>()) if (c != null) names.Add(c.GetType().Name);
                    Test.Fail("Santa's shadow's root has no AnimationColliderTriggerComponent (its components: " + string.Join(", ", names) + ")");
                    yield break;
                }
                Animator anim = Field(trig, "animator") as Animator;
                object enter = Field(trig, "onEnter"), exit = Field(trig, "onExit");
                float chance = FloatField(enter, "chance"), from = FloatField(enter, "delayFrom"), to = FloatField(enter, "delayTo"), exitChance = FloatField(exit, "chance");
                string fire = Field(enter, "trigger") as string, exitTrigger = Field(exit, "trigger") as string;
                Transform pivot = santa.Find("Pivot");
                Animator pivotAnim = pivot != null ? pivot.GetComponent<Animator>() : null;
                bool hasFire = false;
                if (anim != null) foreach (AnimatorControllerParameter cp in anim.parameters) if (cp.name == fire && cp.type == AnimatorControllerParameterType.Trigger) hasFire = true;
                var box = santa.GetComponent<BoxCollider>();
                string said = $"on entering: chance {chance}%, delays {from} to {to} s, trigger \"{fire}\"; on leaving: chance {exitChance}%, trigger \"{exitTrigger}\"; " +
                              $"its animator {(anim == null ? "none" : anim == pivotAnim ? "Pivot's" : $"'{anim.name}', not Pivot's")} ({(hasFire ? "a trigger parameter" : "no trigger parameter")} \"{fire}\"; culling {(anim != null ? anim.cullingMode.ToString() : "?")}); " +
                              $"its box {(box == null ? "missing" : $"{(box.isTrigger ? "a trigger" : "not a trigger")} at {box.bounds.center:F1}, {box.bounds.size:F1}")}";
                Test.Check(chance == 5f && from == 50f && to == 60f && fire == "fire" && exitChance == 0f && string.IsNullOrEmpty(exitTrigger) && anim != null && anim == pivotAnim && hasFire && box != null,
                    "Santa's shadow's trigger is as the game's bundle set it (5%, 50 to 60 s, \"fire\" on Pivot's Animator; nothing on leaving): " + said);
                Test.Info("how the game fires it (1.014.3, ColliderTriggerComponentBase.OnTriggerEnter and ColliderTriggerDataBase.TrySetTrigger): whatever enters the box when nothing was inside rolls the chance, 5 in 100; " +
                          "a flyover then rolls 50 to 60 s (Time.time, scaled) in which no other can fire: a wait after a flyover, not before it");
                if (anim == null) yield break;
                Transform gfxT = pivot != null ? pivot.Find("GFX") : null;
                GameObject gfx = gfxT != null ? gfxT.gameObject : null;
                if (gfx == null)
                {
                    Test.Fail("Santa's shadow has no Pivot/GFX: the flyover's picture can't be found");
                    yield break;
                }
                Test.Check(!gfx.activeSelf, $"at rest its picture (Pivot/GFX) is switched off ({(gfx.activeSelf ? "on" : "off")}): nothing of it is drawn until a flyover, by design");

                if (!EdCamera.Take())
                {
                    Test.Fail("the world camera could not be taken");
                    yield break;
                }
                Test.Info(Probe(cam));
                var clips = new List<string>();
                RuntimeAnimatorController controller = anim.runtimeAnimatorController;
                if (controller != null) foreach (AnimationClip clip in controller.animationClips) if (clip != null) clips.Add($"'{clip.name}' {clip.length:0.##} s");
                Test.Info($"Pivot's Animator's clips: {(clips.Count == 0 ? "none read" : string.Join(", ", clips))}");
                // the camera over the trigger box first, the ground there loaded, so the first shot of the flyover has it
                if (box != null)
                {
                    Plan over0 = PlanFor(cam, box.bounds, EdCamera.Position, EdCamera.Ground);
                    over0.Middle(out int bi, out int bj);
                    yield return Visit(cam, over0.At(bi, bj), 0.3f);
                }
                EdSanta.Fire(santa, anim, fire, gfx);
                Wait shown = Test.Until(() => gfx == null || gfx.activeInHierarchy, 5f);
                yield return shown;
                if (!shown.Met || gfx == null)
                {
                    Test.Fail($"\"{fire}\" set on Pivot's Animator (culling AlwaysAnimate meanwhile): its picture didn't show within 5 s ({EdSanta.State()})");
                    yield break;
                }
                float started = Time.unscaledTime;
                // the shots spread over the flyover's state (the one being entered, if still in the transition to it)
                AnimatorStateInfo flying = anim.IsInTransition(0) ? anim.GetNextAnimatorStateInfo(0) : anim.GetCurrentAnimatorStateInfo(0);
                float every = flying.length > 0f && !float.IsInfinity(flying.length) ? Mathf.Clamp(flying.length / (SantaShots + 1), 0.2f, 3f) : SantaEvery;
                Test.Info($"the flyover fired: {EdSanta.State()}; its state {flying.length:0.##} s long{(flying.loop ? " (a loop)" : "")}: a shot every {every:0.##} s");
                var wrong = new List<string>();
                int shots = 0, withSanta = 0;
                for (int k = 0; k < SantaShots && gfx != null && gfx.activeInHierarchy && !Test.Aborted; k++)
                {
                    if (k > 0) yield return Test.Seconds(every);
                    if (gfx == null || !gfx.activeInHierarchy) break;
                    var g = new Grab();
                    var where = new Bounds[1];
                    yield return Follow(cam, gfx.transform, renderers, g, where);
                    string name = $"christmas-santa-{k + 1:00}.png";
                    if (g.Error != null || g.Px == null)
                    {
                        wrong.Add($"{name}: {g.Error ?? "nothing read"}");
                        continue;
                    }
                    shots++;
                    int visible = Visible(renderers);
                    if (visible > 0) withSanta++;
                    Look look = LookAt(g.Px);
                    if (look.Colours < Colourful) wrong.Add($"{name} is blank ({look.Said})");
                    string notes = $"{g.Source}; {(Time.unscaledTime - started):0.0} s into the flyover; {visible} of {renderers.Count} of its parts drawn; their bounds {where[0].min:F1} to {where[0].max:F1}; {EdSanta.State()}";
                    string error = Save(name, g.Px, g.W, g.H, "Christmas: Santa's flyover", "1x1", look, notes);
                    if (error != null) wrong.Add($"{name}: {error}");
                    Test.Info($"{name}: {g.W}x{g.H}, {look.Said}; {notes}");
                }
                Test.Check(wrong.Count == 0 && shots >= 2 && withSanta >= 2, $"the flyover pictured while it crosses: {shots} shots, {withSanta} with Santa drawn in them (at least 2), the camera following its bounds{EdWorld.Some(wrong)}");
                // until it is over (its picture switched off by its own animation)
                Wait over = Test.Until(() => gfx == null || !gfx.activeInHierarchy, 30f);
                yield return over;
                Test.Info($"its picture showed for {Time.unscaledTime - started:0.0} s{(over.Met ? ", then switched itself off" : " and was still on after 30 s (switched off when put back)")}");
            }
            finally
            {
                back = EdSanta.PutBack(out atRest);
                if (back != null) Test.Check(atRest, "put back as it was: " + back); // here: also after a failure that ended the test early
                EdCamera.Give();
                EdRun.Arrange();
            }
            if (folder != null) Test.Info("the pictures: " + folder);
        }

        // A moving part pictured: the camera put over its renderers' bounds in whole pixels, the chunks told, put over
        // them again a frame later (it moved meanwhile), and read at the end of that frame. where[0]: the bounds used.
        private static IEnumerator Follow(Camera cam, Transform t, List<Renderer> rs, Grab into, Bounds[] where)
        {
            ChunkManager chunks = LazySingleton<ChunkManager>.Instance;
            for (int pass = 0; pass < 2; pass++)
            {
                if (t == null || Drawn(t, out Bounds b, rs) == 0)
                {
                    into.Error = "nothing of it drawn";
                    yield break;
                }
                where[0] = b;
                Plan p = PlanFor(cam, b, EdCamera.Position, EdCamera.Ground);
                p.Middle(out int i, out int j);
                cam.transform.position = p.At(i, j);
                if (chunks != null) chunks.ForceProcessVisibility();
                if (pass == 0) yield return null;
            }
            yield return new WaitForEndOfFrame();
            ReadWorld(into);
        }

        // ------------------------------------------------------------------ a Santa hat

        // The two townsfolk's heads Christmas's table swaps (124 to 127, 660 to 662): asked of the game's lookup; then the
        // townsfolk searched where the camera looks (people are loaded where it looks): where the keeper is, then each
        // outdoor area of Christmas's, view by view, a second at each; a person found with one of the two heads is
        // pictured at once, its head as drawn (its sprite's name) checked. Skipped only when no area had one; the heads
        // seen at each are said.
        internal static IEnumerator Hats()
        {
            if (!EdRun.Ready()) yield break;
            yield return EdWindowTests.Free();
            if (!EdWindowTests.Clear) yield break;
            Camera cam = CameraSystem.Instance != null ? CameraSystem.Instance.WorldCamera : null;
            if (cam == null || CameraSystem.Instance.MainCamera == null)
            {
                Test.Skip("there is no world camera (no game loaded)");
                yield break;
            }
            EdRun.Arrange();
            var renderers = new List<Renderer>();
            try
            {
                ChristmasOn();
                yield return Test.Frames(3);
                int r124 = TemporaryEventHeadSkinOverride.Resolve(124), r660 = TemporaryEventHeadSkinOverride.Resolve(660);
                bool lookup = r124 == 127 && r660 == 662;
                Test.Check(lookup, $"Christmas on Always with its Santa hats: the game's lookup gives 124 as {r124} (127) and 660 as {r660} (662)");
                GameObject part = EdChristmasTests.Content(out _);
                Transform root = part != null ? part.transform.Find("ChristmasDecorationsStatic") : null;
                Test.Info(Probe(cam));
                if (!EdCamera.Take())
                {
                    Test.Fail("the world camera could not be taken");
                    yield break;
                }
                Test.Info("the world camera taken: " + EdCamera.BrainSaid + (EdCamera.HudHidden ? "; the HUD hidden" : "; the HUD was not shown"));
                Vector3 p0 = EdCamera.Position;

                // where to look: the keeper's own spot, then every view of each outdoor area
                var spots = new List<(string Area, Vector3 At)> { ("where the keeper is", p0) };
                foreach (ED.Area area in ED.Christmas.Areas)
                {
                    if (area.Key.StartsWith("Interior", StringComparison.Ordinal)) continue;
                    Transform group = root != null ? root.Find(area.Key) : null;
                    if (group == null || Drawn(group, out Bounds b, renderers) == 0) continue;
                    Plan p = PlanFor(cam, b, p0, EdCamera.Ground);
                    for (int j = 0; j < p.Ny; j++) for (int i = 0; i < p.Nx; i++) spots.Add((area.Key, p.At(i, j)));
                }

                var seenAt = new List<string>();
                var headsHere = new List<int>();
                var pictured = new List<int>();
                var wrong = new List<string>();
                string areaNow = null;
                int views = 0;
                foreach ((string areaKey, Vector3 at) in spots)
                {
                    if (pictured.Count == 2 || Test.Aborted) break;
                    if (areaKey != areaNow)
                    {
                        if (areaNow != null) seenAt.Add(Heads(areaNow, headsHere, views));
                        areaNow = areaKey;
                        headsHere.Clear();
                        views = 0;
                    }
                    yield return Visit(cam, at, SearchWait);
                    views++;
                    var found = new List<(AnimationComponentBase Who, int Head)>();
                    foreach (AnimationComponentBase a in UnityEngine.Object.FindObjectsByType<AnimationComponentBase>(FindObjectsSortMode.None))
                    {
                        SkinPresetGK2 skin = a != null && a.gameObject.activeInHierarchy ? a.SkinPreset : null;
                        if (skin == null || skin.head == null) continue;
                        int head = skin.head.id;
                        if (!headsHere.Contains(head)) headsHere.Add(head);
                        if ((head == 124 || head == 660) && !pictured.Contains(head))
                        {
                            bool known = false;
                            foreach (var x in found) if (x.Head == head) known = true;
                            if (!known) found.Add((a, head));
                        }
                    }
                    foreach ((AnimationComponentBase who, int head) in found)
                    {
                        pictured.Add(head);
                        yield return Hat(cam, who, head, head == 124 ? 127 : 662, areaKey, renderers, wrong);
                    }
                }
                if (areaNow != null) seenAt.Add(Heads(areaNow, headsHere, views));
                Test.Info("the heads seen where the camera looked: " + string.Join("; ", seenAt));
                if (pictured.Count == 0)
                {
                    string none = $"no one with head 124 or 660 was loaded where the camera looked ({spots.Count} views: the keeper's and Christmas's outdoor areas')";
                    if (lookup) Test.Skip(none + ": the hat on a person can't be looked at");
                    else Test.Info(none);
                    yield break;
                }
                Test.Check(wrong.Count == 0, $"{pictured.Count} of the two townsfolk found ({string.Join(", ", pictured)}): each wears its Santa hat (its head's sprite is the hat's) and is pictured{EdWorld.Some(wrong)}");
            }
            finally
            {
                EdCamera.Give();
                EdRun.Arrange();
            }
            if (folder != null) Test.Info("the pictures: " + folder);
        }

        private static string Heads(string area, List<int> heads, int views)
        {
            heads.Sort();
            return $"{area} ({views} view{(views == 1 ? "" : "s")}): {(heads.Count == 0 ? "none" : string.Join(", ", heads))}";
        }

        // One person found with a swapped head: pictured where it is, its head as drawn while the camera was on it (a
        // person out of view may not have redrawn its head).
        private static IEnumerator Hat(Camera cam, AnimationComponentBase who, int head, int hat, string area, List<Renderer> renderers, List<string> wrong)
        {
            string want = hat.ToString("D4");
            if (who == null || Drawn(who.transform, out Bounds b, renderers) == 0)
            {
                wrong.Add($"{(who != null ? who.name : "a person")} (head {head}, at {area}): nothing of it is drawn");
                yield break;
            }
            b.Expand(0.5f);
            Plan p = PlanFor(cam, b, EdCamera.Position, EdCamera.Ground);
            var s = new Stitched();
            yield return Shoot(cam, p, s);
            if (who == null) yield break;
            var heads = new List<string>();
            foreach (SpriteRenderer sr in who.GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (sr.sprite != null && sr.sprite.name.IndexOf("_hed", StringComparison.Ordinal) >= 0) heads.Add(sr.sprite.name);
            }
            bool drawn = false;
            foreach (string n in heads) if (n.IndexOf(want, StringComparison.Ordinal) >= 0) drawn = true;
            if (!drawn) wrong.Add($"{who.name} (head {head}, at {area}): its head drawn as {(heads.Count == 0 ? "nothing" : string.Join(", ", heads))}, no {want}");
            string name = $"santa-hat-{head}-{FileName(who.name)}.png";
            if (s.Error != null)
            {
                wrong.Add($"{name}: {s.Error}");
                yield break;
            }
            Look look = LookAt(s.Px);
            string notes = $"{s.Source}; found at {area}; its head sprites: {string.Join(", ", heads)}";
            string error = Save(name, s.Px, s.W, s.H, $"head {head} as {hat}: {who.name}", $"{p.Nx}x{p.Ny}", look, notes);
            if (error != null) wrong.Add($"{name}: {error}");
            if (look.Colours < Colourful) wrong.Add($"{name} is blank ({look.Said})");
            Test.Info($"{name}: {s.W}x{s.H}, {look.Said}; {notes}");
        }

        // ------------------------------------------------------------------ the options window

        // The Christmas tab in English, German and Japanese (the game's language switched for the fonts, as the layout test
        // does), the whole window cut from the screen, then scrolled to its last row.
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
            string languageWas = gs.language, overrideWas = UI.Texts.LanguageOverride;
            var wrong = new List<string>();
            int pictures = 0;
            try
            {
                ChristmasOn();
                foreach (string id in new[] { "en", "de", "ja" })
                {
                    if (!LLBase.AvailableLanguages.ContainsKey(id))
                    {
                        wrong.Add($"{id}: not among the game's languages");
                        continue;
                    }
                    EdGameLanguage.Switch(gs, id);
                    UI.Texts.LanguageOverride = id;
                    UI.Texts.Forget();
                    yield return Test.Frames(2);
                    UI.OptionsWindow.Open(page);
                    yield return Test.Frames(2);
                    if (!UI.OptionsWindow.IsShown || !UI.OptionsWindow.TestShowSection("Christmas"))
                    {
                        wrong.Add($"{id}: the window or its Christmas tab didn't open");
                        if (UI.OptionsWindow.IsOpen) UI.OptionsWindow.TestClose(back: true);
                        continue;
                    }
                    yield return Test.Frames(2);
                    for (int shot = 0; shot < 2; shot++)
                    {
                        if (shot == 1)
                        {
                            Transform rowsT = UI.OptionsWindow.TestRoot.Find(UI.UiOwner.NamePrefix + "options rows");
                            UnityEngine.UI.ScrollRect rows = rowsT != null ? rowsT.GetComponent<UnityEngine.UI.ScrollRect>() : null;
                            if (rows == null)
                            {
                                wrong.Add($"{id}: the rows' scroll view isn't there");
                                break;
                            }
                            rows.verticalNormalizedPosition = 0f;
                            yield return Test.Frames(2);
                        }
                        yield return new WaitForEndOfFrame();
                        Canvas top = WindowOnScreen(out int x0, out int y0, out int x1, out int y1, out int wantW, out int wantH);
                        bool onScreen = x0 >= 0 && y0 >= 0 && x1 <= Screen.width && y1 <= Screen.height;
                        int cx0 = Mathf.Clamp(x0, 0, Screen.width - 1), cy0 = Mathf.Clamp(y0, 0, Screen.height - 1);
                        int w = Mathf.Clamp(x1, cx0 + 1, Screen.width) - cx0, h = Mathf.Clamp(y1, cy0 + 1, Screen.height) - cy0;
                        var window = (RectTransform)UI.OptionsWindow.TestRoot;
                        var g = new Grab();
                        Read(g, null, cx0, cy0, w, h);
                        string name = $"window-christmas-{id}{(shot == 1 ? "-end" : "")}.png";
                        if (g.Error != null)
                        {
                            wrong.Add($"{name}: {g.Error}");
                            continue;
                        }
                        Look look = LookAt(g.Px);
                        string notes = $"canvas {(top != null ? top.renderMode.ToString() : "none")} scale factor {(top != null ? top.scaleFactor : 0f):0.##}, window scale {window.localScale.x:0.##}; " +
                                       $"cut at {cx0},{cy0} (from the bottom left) of the screen {Screen.width}x{Screen.height}";
                        bool sized = onScreen && (top == null || top.renderMode != RenderMode.ScreenSpaceOverlay || (Math.Abs(w - wantW) <= 1 && Math.Abs(h - wantH) <= 1));
                        if (!sized) wrong.Add($"{name}: cut {w}x{h}{(onScreen ? "" : " (the window runs off the screen)")}, the window {wantW}x{wantH}");
                        if (look.Colours < Colourful) wrong.Add($"{name} is blank ({look.Said})");
                        string error = Save(name, g.Px, w, h, $"the options window, Christmas tab, {id}{(shot == 1 ? ", scrolled to the end" : "")}", "1x1", look, notes);
                        if (error != null) wrong.Add($"{name}: {error}");
                        else pictures++;
                        Test.Info($"{name}: {w}x{h} (the window {wantW}x{wantH}), {look.Said}; {notes}");
                    }
                    UI.OptionsWindow.TestClose(back: true);
                    yield return Test.Frames(2);
                }
            }
            finally
            {
                if (UI.OptionsWindow.IsOpen) UI.OptionsWindow.TestClose(back: true);
                if (gs.language != languageWas) EdGameLanguage.Switch(gs, languageWas);
                UI.Texts.LanguageOverride = overrideWas;
                UI.Texts.Forget();
                EdRun.Arrange();
            }
            Test.Check(wrong.Count == 0 && pictures == 6, $"{pictures} of 6 pictures of the Christmas tab (English, German, Japanese; at the top and scrolled to the end), each the window's own size cut from the screen and not blank{EdWorld.Some(wrong)}");
            if (folder != null) Test.Info("the pictures: " + folder);
        }

        // Where the open options window is on the screen, in pixels from the bottom left (x1, y1 past its last pixel), and
        // its own size (wantW, wantH: its rect at its scale; on an overlay canvas a unit of the world is a pixel of the
        // screen). Returns the window's root canvas (null: none).
        internal static Canvas WindowOnScreen(out int x0, out int y0, out int x1, out int y1, out int wantW, out int wantH)
        {
            var window = (RectTransform)UI.OptionsWindow.TestRoot;
            Canvas canvas = window.GetComponentInParent<Canvas>();
            Canvas top = canvas != null ? canvas.rootCanvas : null;
            Camera uiCam = top == null || top.renderMode == RenderMode.ScreenSpaceOverlay ? null : top.worldCamera;
            var corners = new Vector3[4];
            window.GetWorldCorners(corners);
            Vector2 a = RectTransformUtility.WorldToScreenPoint(uiCam, corners[0]), c = RectTransformUtility.WorldToScreenPoint(uiCam, corners[2]);
            x0 = Mathf.RoundToInt(Mathf.Min(a.x, c.x));
            y0 = Mathf.RoundToInt(Mathf.Min(a.y, c.y));
            x1 = Mathf.RoundToInt(Mathf.Max(a.x, c.x));
            y1 = Mathf.RoundToInt(Mathf.Max(a.y, c.y));
            float scale = window.lossyScale.x;
            wantW = Mathf.RoundToInt(window.rect.width * scale);
            wantH = Mathf.RoundToInt(window.rect.height * scale);
            return top;
        }
    }

    // The world camera taken for pictures and given back: where it stood, its turn and lens, its brain (the
    // CinemachineBrain that drives it, found by name: no reference to Cinemachine here); the HUD hidden meanwhile (the
    // screen is read in Native mode); the world held still for a set of shots (Freeze) and Santa's flyover (EdSanta) put
    // back with it. The suite's hold "the game's camera" gives it all back if a run ends in the middle.
    internal static class EdCamera
    {
        private static Camera cam;
        private static Vector3 position;
        private static Vector3 ground;  // the game's ground point when the camera was taken (CameraSystem.CameraGroundPos)
        private static Quaternion rotation;
        private static bool orthographic;
        private static float size;
        private static Behaviour brain;
        private static bool brainWas, hudHidden;

        internal static Vector3 Position => position;
        internal static Vector3 Ground => ground;
        internal static bool HudHidden => hudHidden;

        // What was done to the camera's driver, for the log.
        internal static string BrainSaid => brain != null ? $"its CinemachineBrain switched off (it was {(brainWas ? "on" : "off")})" : "no CinemachineBrain found on it: a view may be drawn where the game moved the camera (said per picture)";

        // The hold's start: nothing taken; the run's pictures go into a folder of their own.
        internal static void Hold()
        {
            EdPictureTests.NewRun();
        }

        internal static bool Take()
        {
            if (cam != null) return true;
            Camera c = CameraSystem.Instance != null ? CameraSystem.Instance.WorldCamera : null;
            if (c == null) return false;
            cam = c;
            position = c.transform.position;
            ground = CameraSystem.Instance.CameraGroundPos;
            rotation = c.transform.rotation;
            orthographic = c.orthographic;
            size = c.orthographicSize;
            brain = c.GetComponent("CinemachineBrain") as Behaviour;
            brainWas = brain != null && brain.enabled;
            if (brain != null) brain.enabled = false;
            HUD hud = Hud();
            if (hud != null && hud.gameObject.activeSelf)
            {
                hud.SetDisableState(HudStateType.AnimationTestingManager, false);
                hudHidden = true;
            }
            return true;
        }

        // Everything back as it was: the world running, Santa at rest, the camera, its brain, the chunks shown for it,
        // the camera's controller at its target at once (no glide back), the HUD.
        internal static void Give()
        {
            try
            {
                Thaw();
                EdSanta.PutBack(out _);
            }
            finally
            {
                GiveCamera();
            }
        }

        private static void GiveCamera()
        {
            if (cam == null) return;
            Camera c = cam;
            cam = null;
            try
            {
                c.transform.position = position;
                c.transform.rotation = rotation;
                c.orthographic = orthographic;
                c.orthographicSize = size;
                if (brain != null) brain.enabled = brainWas;
                ChunkManager chunks = LazySingleton<ChunkManager>.Instance;
                if (chunks != null) chunks.ForceProcessVisibility();
                CameraSystem.Instance?.ActiveCameraController?.UpdateTargetPosInstant();
            }
            finally
            {
                brain = null;
                if (hudHidden)
                {
                    hudHidden = false;
                    Hud()?.SetDisableState(HudStateType.AnimationTestingManager, true);
                }
            }
        }

        private static HUD Hud()
        {
            try
            {
                return LazyUI.Get<HUD>();
            }
            catch
            {
                return null;
            }
        }

        // ---- the world held still for a set of shots (EdPictureTests.World's comparison) ----
        // What moves a picture from one frame to the next, read from the game's code (1.014.3, 2026-12-19): the shaders'
        // _Time, the animators and particles (unless set to unscaled time), DOTween's tweens, the weather and the time of
        // day run on scaled time and stop at Time.timeScale 0 (the game's own freeze, ConsolesManager.FreezeGame, sets
        // it so too); the game's pause is a flag of its own (MainGame.IsGamePaused), not the time scale. Two things run
        // on real time and are held apart: the cloud shadows' wind scroll (CloudsController.AdvanceWindScroll adds the
        // real time since its last frame: EdFreezePin clears that last time every frame before the clouds' LateUpdate,
        // so each frame adds nothing) and the lights' flicker (LightFlicker.Update steps on realtimeSinceStartup:
        // switched off meanwhile, and its clock set to now when switched on again, else it would run through every
        // step it missed, one a frame). NGSS's frustum shadows step a temporal jitter every frame they render when
        // m_Temporal is set (NGSS_FrustumShadows.OnPreRender; the jitter 0 when it isn't): cleared meanwhile, set again
        // after. What is left moving is said: animators and particle systems on unscaled time, and the camera's
        // post-processing (the probe line: its grain, its antialiasing).
        private static bool frozen;
        private static float timeScaleWas;
        private static readonly List<LightFlicker> flickers = new List<LightFlicker>();
        private static readonly List<NGSS_FrustumShadows> jitters = new List<NGSS_FrustumShadows>();
        private static GameObject pin;
        private static float cloudOffsetWas;
        private static readonly FieldInfo flickerClock = typeof(LightFlicker).GetField("lastTime", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo cloudOffset = typeof(CloudsController).GetField("windScrollOffset", BindingFlags.Instance | BindingFlags.NonPublic);

        // Holds the world; what was held and what wasn't, for the log.
        internal static string Freeze()
        {
            if (frozen) return "already held";
            frozen = true;
            timeScaleWas = Time.timeScale;
            Time.timeScale = 0f;
            foreach (LightFlicker f in UnityEngine.Object.FindObjectsByType<LightFlicker>(FindObjectsSortMode.None))
            {
                if (f == null || !f.enabled) continue;
                f.enabled = false;
                flickers.Add(f);
            }
            foreach (NGSS_FrustumShadows n in UnityEngine.Object.FindObjectsByType<NGSS_FrustumShadows>(FindObjectsSortMode.None))
            {
                if (n == null || !n.m_Temporal) continue;
                n.m_Temporal = false;
                jitters.Add(n);
            }
            EdFreezePin.Clouds.Clear();
            EdFreezePin.Clouds.AddRange(UnityEngine.Object.FindObjectsByType<CloudsController>(FindObjectsSortMode.None));
            cloudOffsetWas = EdFreezePin.Clouds.Count > 0 && cloudOffset != null ? (float)cloudOffset.GetValue(EdFreezePin.Clouds[0]) : 0f;
            pin = new GameObject("GK2QOLMods.Tests world held");
            pin.AddComponent<EdFreezePin>();
            int animators = 0, particles = 0;
            foreach (Animator a in UnityEngine.Object.FindObjectsByType<Animator>(FindObjectsSortMode.None))
            {
                if (a != null && a.isActiveAndEnabled && a.updateMode == AnimatorUpdateMode.UnscaledTime) animators++;
            }
            foreach (ParticleSystem ps in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
            {
                if (ps != null && ps.isPlaying && ps.main.useUnscaledTime) particles++;
            }
            return $"Time.timeScale {timeScaleWas:0.##} to 0; {flickers.Count} light flicker(s) switched off; {jitters.Count} NGSS temporal jitter(s) cleared; {EdFreezePin.Clouds.Count} cloud layer(s)' wind scroll held" +
                   $"{(EdFreezePin.LastIntegrate == null || cloudOffset == null ? " (NOT: CloudsController's fields weren't found)" : "")}; left moving: {animators} animator(s) and {particles} particle system(s) on unscaled time";
        }

        // The world running again as it was; what moved while it was held (the clouds), for the log. Null: it wasn't held.
        internal static string Thaw()
        {
            if (!frozen) return null;
            frozen = false;
            string said = null;
            try
            {
                if (EdFreezePin.Clouds.Count > 0 && EdFreezePin.Clouds[0] != null && cloudOffset != null)
                {
                    said = $"the clouds' wind offset moved {(float)cloudOffset.GetValue(EdFreezePin.Clouds[0]) - cloudOffsetWas:0.#####} while held";
                }
            }
            finally
            {
                Time.timeScale = timeScaleWas;
                if (pin != null) UnityEngine.Object.Destroy(pin);
                pin = null;
                EdFreezePin.Clouds.Clear();
                float now = Time.realtimeSinceStartup;
                foreach (LightFlicker f in flickers)
                {
                    if (f == null) continue;
                    if (flickerClock != null) flickerClock.SetValue(f, now); // from now: not every step it missed, one a frame
                    f.enabled = true;
                }
                flickers.Clear();
                foreach (NGSS_FrustumShadows n in jitters) if (n != null) n.m_Temporal = true;
                jitters.Clear();
            }
            return said ?? "the world running again";
        }
    }

    // While the world is held (EdCamera.Freeze): every frame, before the clouds' LateUpdate, their last-integrate time
    // cleared, so CloudsController.AdvanceWindScroll adds no real time to their wind scroll.
    internal sealed class EdFreezePin : MonoBehaviour
    {
        internal static readonly List<CloudsController> Clouds = new List<CloudsController>();
        internal static readonly FieldInfo LastIntegrate = typeof(CloudsController).GetField("lastWindIntegrateTime", BindingFlags.Instance | BindingFlags.NonPublic);

        private void Update()
        {
            if (LastIntegrate == null) return;
            for (int i = 0; i < Clouds.Count; i++)
            {
                if (Clouds[i] != null) LastIntegrate.SetValue(Clouds[i], -1f);
            }
        }
    }

    // Santa's flyover fired by a test (EdPictureTests.Santa) and put back: Pivot's Animator (its "fire" trigger cleared,
    // rebound to its default state, its culling mode back), every transform under Santa's shadow (switched on or off,
    // where and how it was), its sprites (sprite, colour, shown, flipped), and the bells' sound stopped if the flyover
    // started it (PlaySoundOnEnable plays on enable and, set so in the bundle, doesn't stop on disable: its handler,
    // protected, is read and stopped).
    internal static class EdSanta
    {
        private static Animator anim;
        private static string trigger;
        private static GameObject gfx;
        private static AnimatorCullingMode cullingWas;
        private static int restHash;
        private static readonly List<(Transform T, bool Active, Vector3 Pos, Quaternion Rot, Vector3 Scale)> transforms = new List<(Transform, bool, Vector3, Quaternion, Vector3)>();
        private static readonly List<(SpriteRenderer R, Sprite Sprite, Color Colour, bool Enabled, bool FlipX)> sprites = new List<(SpriteRenderer, Sprite, Color, bool, bool)>();
        private static readonly List<(PlaySoundOnEnable S, object Handler)> sounds = new List<(PlaySoundOnEnable, object)>();
        private static readonly FieldInfo handlerField = typeof(PlaySoundOnEnable).GetField("soundHandler", BindingFlags.Instance | BindingFlags.NonPublic);

        // Its rest kept, then the trigger set as TrySetTrigger sets it. Culling: always animate meanwhile (nothing of it
        // is drawn at rest, and an animator culled with nothing drawn would not play).
        internal static void Fire(Transform santa, Animator a, string fire, GameObject picture)
        {
            PutBack(out _);
            anim = a;
            trigger = fire;
            gfx = picture;
            cullingWas = a.cullingMode;
            restHash = a.GetCurrentAnimatorStateInfo(0).fullPathHash;
            foreach (Transform t in santa.GetComponentsInChildren<Transform>(true)) transforms.Add((t, t.gameObject.activeSelf, t.localPosition, t.localRotation, t.localScale));
            foreach (SpriteRenderer r in santa.GetComponentsInChildren<SpriteRenderer>(true)) sprites.Add((r, r.sprite, r.color, r.enabled, r.flipX));
            foreach (PlaySoundOnEnable s in santa.GetComponentsInChildren<PlaySoundOnEnable>(true)) sounds.Add((s, handlerField?.GetValue(s)));
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            a.SetTrigger(fire);
        }

        // The animator's state now, for the log.
        internal static string State()
        {
            if (anim == null) return "not fired";
            AnimatorStateInfo st = anim.GetCurrentAnimatorStateInfo(0);
            return $"its state {(st.fullPathHash == restHash ? "the rest state" : "another than at rest")} ({st.fullPathHash}), {st.length:0.##} s long, at {st.normalizedTime:0.##} of it" +
                   $"{(anim.IsInTransition(0) ? ", in a transition" : "")}; its picture {(gfx != null && gfx.activeInHierarchy ? "shown" : "off")}";
        }

        // Everything as before Fire; what was done, for the log (null: nothing was fired). atRest: its picture off and
        // the animator in its rest state again.
        internal static string PutBack(out bool atRest)
        {
            atRest = true;
            if (anim == null && transforms.Count == 0 && sprites.Count == 0 && sounds.Count == 0) return null;
            var said = new List<string>();
            try
            {
                if (anim != null)
                {
                    anim.ResetTrigger(trigger);
                    anim.Rebind();
                    anim.Update(0f);
                    anim.cullingMode = cullingWas;
                    said.Add($"\"{trigger}\" cleared, the animator rebound (culling {cullingWas} again)");
                }
                int moved = 0;
                foreach ((Transform t, bool active, Vector3 pos, Quaternion rot, Vector3 scale) in transforms)
                {
                    if (t == null) continue;
                    if (t.localPosition != pos || t.localRotation != rot || t.localScale != scale || t.gameObject.activeSelf != active) moved++;
                    t.localPosition = pos;
                    t.localRotation = rot;
                    t.localScale = scale;
                    if (t.gameObject.activeSelf != active) t.gameObject.SetActive(active);
                }
                said.Add($"{transforms.Count} transforms as they were ({moved} not so after the rebind)");
                foreach ((SpriteRenderer r, Sprite sprite, Color colour, bool enabled, bool flipX) in sprites)
                {
                    if (r == null) continue;
                    r.sprite = sprite;
                    r.color = colour;
                    r.enabled = enabled;
                    r.flipX = flipX;
                }
                foreach ((PlaySoundOnEnable s, object was) in sounds)
                {
                    object h = s != null && handlerField != null ? handlerField.GetValue(s) : null;
                    if (h == null || ReferenceEquals(h, was)) continue;
                    bool playing = h.GetType().GetProperty("IsActive")?.GetValue(h) is bool b && b;
                    h.GetType().GetMethod("Stop", Type.EmptyTypes)?.Invoke(h, null);
                    said.Add($"its sound '{s.soundId}' {(playing ? "still playing: stopped" : "had ended")}");
                }
                if (sounds.Count == 0) said.Add("no sound of its own");
                bool off = gfx == null || !gfx.activeSelf;
                bool rest = anim == null || anim.GetCurrentAnimatorStateInfo(0).fullPathHash == restHash;
                atRest = off && rest;
                said.Add($"its picture {(off ? "off" : "STILL ON")}, the animator {(rest ? "in its rest state" : "NOT in its rest state")}");
            }
            catch (Exception e)
            {
                atRest = false;
                said.Add($"putting it back threw {e.GetType().Name}: {e.Message}");
            }
            finally
            {
                anim = null;
                gfx = null;
                trigger = null;
                transforms.Clear();
                sprites.Clear();
                sounds.Clear();
            }
            return string.Join("; ", said);
        }
    }
}
