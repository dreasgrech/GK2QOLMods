using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace GK2EventDecorations
{
    // The events' decorations in the world: one content part per event, which the game instantiates while a save loads
    // (only when its ShouldLoad says so) and keeps loaded (keepLoaded): plain scenery, nothing of it in the save, its
    // objects never registered with the chunk streamer (docs/seasonal-events.md). So taking it down or putting it up is
    // the game's own GameSceneConfig.TryUnloadSceneDataContent / TryLoadSceneDataContentByName, and the area/kind switches
    // are SetActive on its groups and items. Since game 1.014 the game takes them down and puts them up itself too, when
    // its events setting is switched (TemporaryEventContentRefresher: the same ShouldLoad and AddMissingConditionalContent
    // this mod answers and follows).
    //   RuinedTemple_ContentPart_6_HalloweenData(Clone)       RuinedTemple_ContentPart_9_ChristmasData(Clone)
    //     HalloweenDecorationsStatic                            SantaShadow   (an object of its own: a kind)
    //       Halloween<Area>, and HalloweenFX (bats: a kind)     ChristmasDecorationsStatic
    //         <item>                                              <Area>
    //                                                               <item>
    // An item holds the picture, its glows ("DecorLight", "Decor Light"; Christmas's candles also "Point Light", its trees
    // "Fireflies") and its blockers (Halloween's "Obstacle", Christmas's trees' "CapsuleObstacle" colliders).
    internal sealed class DecorationSet
    {
        internal string Name;          // "Halloween": the log's words
        internal string ContentName;   // the content's name: the asset's without "Data"
        internal string StaticRoot;
        internal string GroupPrefix;   // before an area's key in its group's name ("" when the name is the key)
        internal string FxGroup;       // a group inside the root that is a kind, not an area (null: none)
        internal string FxKind;
        internal string SideObject;    // an object beside the root that is a kind (null: none)
        internal string SideKind;
        internal string[] GlowNames;
        internal string ObstacleName;
        internal Func<bool> WantOn;    // the decorations up, by the settings (or the game's dates, the mod off)
        internal List<Area> Areas;
        internal List<Kind> Kinds;
        internal ConfigEntry<bool> Glow;
        internal ConfigEntry<bool> BlockWay;

        private bool errorLogged;
        private string lastShown; // Apply's last line in the log: written again only when what shows changes
        private static readonly List<Collider> colliders = new List<Collider>();
        private static readonly List<Transform> transforms = new List<Transform>();

        internal void WarnOnce(string what, Exception e)
        {
            if (!errorLogged)
            {
                errorLogged = true;
                Plugin.Log.LogWarning($"{what} {e.GetType().Name}: {e.Message}");
            }
        }

        internal GameObject Find(List<GameSceneConfig> configs, out GameSceneConfig owner)
        {
            for (int i = 0; i < configs.Count; i++)
            {
                GameSceneConfig c = configs[i];
                if (c != null && c.TryGetLoadedContent(ContentName, out GameObject go) && go != null)
                {
                    owner = c;
                    return go;
                }
            }
            owner = null;
            return null;
        }

        // Make the world match the settings: up when they say on, down when off.
        internal void Sync(List<GameSceneConfig> configs, bool atLoad)
        {
            bool want = WantOn();
            GameObject instance = Find(configs, out GameSceneConfig owner);
            if (atLoad && want != (instance != null))
            {
                Plugin.Log.LogWarning($"After loading, the {Name} decorations were {(instance != null ? "up" : "down")} though the settings say {(want ? "up" : "down")} ({Events.Describe()}); putting that right now.");
            }
            if (!want && instance != null)
            {
                if (owner.TryUnloadSceneDataContent(ContentName))
                {
                    Plugin.Log.LogInfo($"{Name} decorations taken down.");
                }
                else
                {
                    Plugin.Log.LogWarning($"The {Name} decorations could not be taken down; they go at the next load.");
                }
            }
            else if (want && instance == null)
            {
                for (int i = 0; i < configs.Count; i++)
                {
                    // returns false for every config without this content; the part's own ShouldLoad asks the settings
                    if (configs[i] != null && configs[i].TryLoadSceneDataContentByName(ContentName, out SceneWgoContentData _))
                    {
                        Plugin.Log.LogInfo($"{Name} decorations put up.");
                        return;
                    }
                }
                Plugin.Log.LogWarning($"The {Name} decorations could not be put up (no scene has them in this game version); they follow at the next load if the game has them.");
            }
        }

        internal void Apply(GameObject instance)
        {
            Transform root = instance.transform.Find(StaticRoot);
            if (root == null)
            {
                return; // a game version with a different layout: everything as the game made it
            }
            // the mod switched off (General.Enabled): every group, item, glow and blocker as the game made it
            bool mod = Plugin.Enabled.Value;
            int groups = 0, groupsOn = 0, items = 0, itemsOn = 0, glows = 0, glowsOn = 0, blockers = 0, blockersOn = 0;
            if (SideObject != null)
            {
                Transform side = instance.transform.Find(SideObject);
                if (side != null)
                {
                    Kind k = KindByKey(SideKind);
                    bool on = !mod || k == null || k.Entry.Value;
                    SetActive(side.gameObject, on);
                    groups++;
                    if (on) groupsOn++;
                }
            }
            for (int g = 0; g < root.childCount; g++)
            {
                Transform group = root.GetChild(g);
                string groupName = group.name;
                bool groupOn = true;
                bool fx = FxGroup != null && groupName == FxGroup;
                if (fx)
                {
                    Kind k = KindByKey(FxKind);
                    groupOn = !mod || k == null || k.Entry.Value;
                }
                else if (groupName.StartsWith(GroupPrefix, StringComparison.Ordinal))
                {
                    Area area = AreaByKey(groupName.Substring(GroupPrefix.Length));
                    groupOn = !mod || area == null || area.Entry.Value;
                }
                SetActive(group.gameObject, groupOn);
                groups++;
                if (groupOn) groupsOn++;
                if (fx)
                {
                    continue;
                }
                for (int i = 0; i < group.childCount; i++)
                {
                    Transform item = group.GetChild(i);
                    Kind kind = KindOf(item.name);
                    bool itemOn = !mod || kind == null || kind.Entry.Value;
                    SetActive(item.gameObject, itemOn);
                    items++;
                    if (itemOn && groupOn) itemsOn++;
                }
            }

            // the glows inside the items (lanterns, candles, lit pumpkins, the trees' lights)
            transforms.Clear();
            root.GetComponentsInChildren(true, transforms);
            bool glow = !mod || Glow.Value;
            for (int i = 0; i < transforms.Count; i++)
            {
                if (IsGlow(transforms[i].name))
                {
                    SetActive(transforms[i].gameObject, glow);
                    glows++;
                    if (glow) glowsOn++;
                }
            }
            transforms.Clear();

            // the blockers: every collider on an object of the blocker's name (104 in Halloween's part of game 1.012, 18 in
            // Christmas's of 1.014). Not by isTrigger: the bats' BirdsTriggerZone boxes and Santa's shadow's box are plain
            // colliders too (m_IsTrigger false), and must keep working.
            colliders.Clear();
            root.GetComponentsInChildren(true, colliders);
            bool block = !mod || BlockWay.Value;
            for (int i = 0; i < colliders.Count; i++)
            {
                Collider c = colliders[i];
                if (c != null && c.gameObject.name.StartsWith(ObstacleName, StringComparison.Ordinal))
                {
                    if (c.enabled != block) c.enabled = block;
                    blockers++;
                    if (block) blockersOn++;
                }
            }
            colliders.Clear();

            // What the switches did, in the log once per change (a hand test reads it there): Halloween's part of game 1.012
            // has 12 groups (the 11 areas and the bats) and 140 items; Christmas's of 1.014 12 (the 11 areas and Santa's
            // shadow) and 112 (docs/seasonal-events.md).
            string shown = $"{Name} decorations: {groupsOn} of {groups} groups, {itemsOn} of {items} items in the shown groups and kinds, " +
                           $"{glowsOn} of {glows} glows, {blockersOn} of {blockers} blocking colliders on.";
            if (shown != lastShown)
            {
                lastShown = shown;
                Plugin.Log.LogInfo(shown);
            }
        }

        private bool IsGlow(string n)
        {
            for (int i = 0; i < GlowNames.Length; i++)
            {
                if (n.StartsWith(GlowNames[i], StringComparison.Ordinal)) return true;
            }
            return false;
        }

        internal Area AreaByKey(string key)
        {
            for (int i = 0; i < Areas.Count; i++)
            {
                if (Areas[i].Key == key) return Areas[i];
            }
            return null;
        }

        internal Kind KindByKey(string key)
        {
            for (int i = 0; i < Kinds.Count; i++)
            {
                if (Kinds[i].Key == key) return Kinds[i];
            }
            return null;
        }

        internal Kind KindOf(string objectName)
        {
            for (int i = 0; i < Kinds.Count; i++)
            {
                string p = Kinds[i].Prefix;
                if (p != null && objectName.StartsWith(p, StringComparison.Ordinal)) return Kinds[i];
            }
            return null;
        }

        private static void SetActive(GameObject go, bool on)
        {
            if (go.activeSelf != on)
            {
                go.SetActive(on);
            }
        }
    }

    internal static class Decorations
    {
        internal const string ContentName = "RuinedTemple_ContentPart_6_Halloween"; // the game appends "Data"; internal: the in-game tests look for it too
        internal const string ChristmasContentName = "RuinedTemple_ContentPart_9_Christmas";

        private static DecorationSet halloween, christmas;

        // Made at first use, after the settings are bound (the sets hold their entries).
        internal static DecorationSet Halloween => halloween ?? (halloween = new DecorationSet
        {
            Name = "Halloween",
            ContentName = ContentName,
            StaticRoot = "HalloweenDecorationsStatic",
            GroupPrefix = "Halloween",
            FxGroup = "HalloweenFX",
            FxKind = "Bats",
            GlowNames = new[] { "DecorLight", "Decor Light" },
            ObstacleName = "Obstacle",
            WantOn = GK2EventDecorations.Halloween.DecorationsOn,
            Areas = GK2EventDecorations.Halloween.Areas,
            Kinds = GK2EventDecorations.Halloween.Kinds,
            Glow = GK2EventDecorations.Halloween.Glow,
            BlockWay = GK2EventDecorations.Halloween.BlockWay
        });

        internal static DecorationSet Christmas => christmas ?? (christmas = new DecorationSet
        {
            Name = "Christmas",
            ContentName = ChristmasContentName,
            StaticRoot = "ChristmasDecorationsStatic",
            GroupPrefix = "",
            SideObject = "SantaShadow",
            SideKind = "SantaShadow",
            GlowNames = new[] { "DecorLight", "Decor Light", "Point Light", "Fireflies" },
            ObstacleName = "CapsuleObstacle",
            WantOn = GK2EventDecorations.Christmas.DecorationsOn,
            Areas = GK2EventDecorations.Christmas.Areas,
            Kinds = GK2EventDecorations.Christmas.Kinds,
            Glow = GK2EventDecorations.Christmas.Glow,
            BlockWay = GK2EventDecorations.Christmas.BlockWay
        });

        // WorldData.AddMissingConditionalContent (while a save loads, before the scene and its navigation are built; since
        // game 1.014 also when the game's events setting is switched): the decorations were just instantiated; switch them
        // now, so the navigation scan sees only what is shown.
        internal static void AfterGameAdded(List<GameSceneConfig> configs)
        {
            if (configs == null) return;
            ApplyIfUp(Halloween, configs);
            ApplyIfUp(Christmas, configs);
        }

        private static void ApplyIfUp(DecorationSet set, List<GameSceneConfig> configs)
        {
            try
            {
                GameObject instance = set.Find(configs, out _);
                if (instance != null)
                {
                    set.Apply(instance);
                }
            }
            catch (Exception e)
            {
                set.WarnOnce($"Switching the {set.Name} decorations' areas and kinds failed; they show as the game made them.", e);
            }
        }

        // MainGame.OnGameStarted: once more, in case anything changed during the load; and the check that the decorations
        // came up or stayed down as the settings say (a mismatch is a warning, then put right: the way the Ghost setting
        // once leaked into them would have shown here, 2026-11-15).
        internal static void OnGameStarted()
        {
            Run(Halloween, sync: true, atLoad: true);
            Run(Christmas, sync: true, atLoad: true);
        }

        // A setting changed (the cfg file, the options window): the decorations follow at once, then the game is told
        // its events changed (game 1.014), so the zombie heads are drawn again and a snow day is ended or started by the
        // game's own rows (Events.Changed).
        internal static void OnSettingChanged(object sender, EventArgs e)
        {
            Run(Halloween, sync: true, atLoad: false);
            Run(Christmas, sync: true, atLoad: false);
            Events.Changed();
        }

        private static void Run(DecorationSet set, bool sync, bool atLoad)
        {
            try
            {
                MainGame game = MainGame.Instance;
                if (game == null || game.gameState != MainGame.GameState.InGame || game.gameSceneConfigs == null)
                {
                    return;
                }
                if (sync)
                {
                    set.Sync(game.gameSceneConfigs, atLoad);
                }
                GameObject instance = set.Find(game.gameSceneConfigs, out _);
                if (instance != null)
                {
                    set.Apply(instance);
                }
            }
            catch (Exception e)
            {
                set.WarnOnce($"Changing the {set.Name} decorations failed; they stay as they are until the next load.", e);
            }
        }
    }
}
