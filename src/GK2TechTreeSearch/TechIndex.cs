using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using HarmonyLib;
using LazyBearTechnology;
using TMPro;
using UnityEngine.UI;

namespace GK2TechTreeSearch
{
    // Private game members the mod reads. Resolved once; a missing one throws in Verify() and disables the mod.
    internal static class Access
    {
        public static readonly AccessTools.FieldRef<TechTreePageWidget, LazyScrollRect> ScrollRect =
            AccessTools.FieldRefAccess<TechTreePageWidget, LazyScrollRect>("scrollRect");

        public static readonly AccessTools.FieldRef<TechTreePageWidget, TextMeshProUGUI> RedSpheresLabel =
            AccessTools.FieldRefAccess<TechTreePageWidget, TextMeshProUGUI>("redSpheresLabel");

        public static readonly AccessTools.FieldRef<TechTreePageWidget, TechTreeTabButton> TabButtonPrefab =
            AccessTools.FieldRefAccess<TechTreePageWidget, TechTreeTabButton>("tabButtonPrefab");

        public static readonly AccessTools.FieldRef<TechTreeElementBaseWidget, Image> Selection =
            AccessTools.FieldRefAccess<TechTreeElementBaseWidget, Image>("selection");

        // Optional: the game's styled text box to copy. Missing only means the plain box is built instead.
        public static readonly AccessTools.FieldRef<UIBugReportWindow, TMP_InputField> BugReportTitleInput =
            AccessTools.Field(typeof(UIBugReportWindow), "titleInput") != null
                ? AccessTools.FieldRefAccess<UIBugReportWindow, TMP_InputField>("titleInput")
                : null;

        public static void Verify()
        {
            if (ScrollRect == null || RedSpheresLabel == null || TabButtonPrefab == null || Selection == null)
            {
                throw new InvalidOperationException("A game member this mod relies on was not found.");
            }
        }
    }

    internal sealed class Hit
    {
        public TechDef Def;
        public string Name;     // the tech's name as its card shows it
        public string Via;      // the unlock that matched, or null when the name matched
        public int Rank;        // 0 name starts with the query, 1 name contains it, 2 an unlock matched
    }

    // Read-only: walks GameBalance.Me.techDefs and the knowledge system. Nothing here writes game state.
    internal static class TechIndex
    {
        private static readonly Regex Tags = new Regex("<[^>]*>", RegexOptions.Compiled);

        // Every visible tech whose name, or one of whose unlocks, contains every word of the query.
        // Hidden techs ("?" cards) and techs on locked tabs are never returned: the game hides them on purpose.
        public static List<Hit> Find(string query)
        {
            List<Hit> hits = new List<Hit>();
            string[] words = Words(query);
            KnowledgeSystem knowledge = MainGame.Instance?.GameSave?.knowledgeSystem;
            if (words.Length == 0 || knowledge == null || GameBalance.Me?.techDefs == null)
            {
                return hits;
            }
            CheckTexts();
            foreach (TechDef def in GameBalance.Me.techDefs)
            {
                if (def == null || string.IsNullOrEmpty(def.id) || knowledge.IsTechTabLocked(def.tab) || def.TechState == TechState.Hidden)
                {
                    continue;
                }
                Texts t = TextsOf(def);
                string name = t.Name;
                if (name != null && ContainsAll(name, words))
                {
                    hits.Add(new Hit { Def = def, Name = name, Rank = name.StartsWith(words[0], StringComparison.OrdinalIgnoreCase) ? 0 : 1 });
                    continue;
                }
                if (!Plugin.SearchUnlocks.Value || t.Headers == null)
                {
                    continue;
                }
                foreach (string header in t.Headers)
                {
                    if (header != null && ContainsAll(header, words))
                    {
                        hits.Add(new Hit { Def = def, Name = name ?? def.id, Via = header, Rank = 2 });
                        break;
                    }
                }
            }
            // Best first; then in the game's tab order, left to right, top to bottom, as the tree reads.
            hits.Sort((a, b) =>
            {
                int c = a.Rank.CompareTo(b.Rank);
                if (c == 0) c = ((int)a.Def.tab).CompareTo((int)b.Def.tab);
                if (c == 0) c = a.Def.TreePos.x.CompareTo(b.Def.TreePos.x);
                if (c == 0) c = a.Def.TreePos.y.CompareTo(b.Def.TreePos.y);
                return c;
            });
            return hits;
        }

        public static string TabName(TechTreeTab tab)
        {
            CheckTexts();
            if (!tabNames.TryGetValue(tab, out string name))
            {
                name = Plain(LLBase.L("tech_tab_" + tab));
                tabNames[tab] = name;
            }
            return name;
        }

        // The texts of a tech, read from the game once and kept: its name and its unlocks' names. Asking the game for
        // a text costs a walk through its list of alias ids (LLBase.L and HasL: aliases1.IndexOf), and since game 1.013
        // that list is long (the alchemy mixes): 0.2 ms a text, measured 2026-12-03, so a search that asked for every
        // name and every unlock at each typed letter took 100 to 185 ms a letter. The texts change only with the game's
        // language (everything is dropped then) and with the tech list itself (a tech's unlock list of another length is
        // read again).
        private sealed class Texts
        {
            public string Name;       // null: the game has no text for the tech's id
            public string[] Headers;  // null: no unlock list; an entry is null where the unlock has no name
            public int Unlocks;       // the unlock list's length when read
        }

        private static readonly Dictionary<TechDef, Texts> texts = new Dictionary<TechDef, Texts>();
        private static readonly Dictionary<TechTreeTab, string> tabNames = new Dictionary<TechTreeTab, string>();
        private static string textsLanguage;
        private static List<TechDef> textsOfList;
        private static int warmNext;

        // Drops what was kept when the game's language or its tech list is another one.
        private static void CheckTexts()
        {
            string lang = LLBase.CurrentLang;
            List<TechDef> defs = GameBalance.Me?.techDefs;
            if (!string.Equals(lang, textsLanguage, StringComparison.Ordinal) || !ReferenceEquals(defs, textsOfList))
            {
                texts.Clear();
                tabNames.Clear();
                textsLanguage = lang;
                textsOfList = defs;
                warmNext = 0;
            }
        }

        private static Texts TextsOf(TechDef def)
        {
            int unlocks = def.linkedEntityWidgetDatas != null ? def.linkedEntityWidgetDatas.Count : -1;
            if (texts.TryGetValue(def, out Texts t) && t.Unlocks == unlocks)
            {
                return t;
            }
            t = new Texts { Unlocks = unlocks, Name = LLBase.HasL(def.id) ? Plain(LLBase.L(def.id)) : null };
            if (unlocks >= 0)
            {
                t.Headers = new string[unlocks];
                for (int i = 0; i < unlocks; i++)
                {
                    t.Headers[i] = Header(def.linkedEntityWidgetDatas[i]);
                }
            }
            texts[def] = t;
            return t;
        }

        // Reads the techs' texts ahead of the first search, a little each frame (the box calls this while its page is
        // shown): for at most the given time, from where the last call stopped. True once every tech is read. A search
        // before that reads what it still needs itself. Only texts are read; what the game hides stays out of the
        // results at each search, as before.
        public static bool Warm(double budgetMs)
        {
            List<TechDef> defs = GameBalance.Me?.techDefs;
            if (defs == null)
            {
                return false;
            }
            CheckTexts();
            long until = System.Diagnostics.Stopwatch.GetTimestamp() + (long)(budgetMs * System.Diagnostics.Stopwatch.Frequency / 1000.0);
            while (warmNext < defs.Count)
            {
                TechDef def = defs[warmNext++];
                if (def != null && !string.IsNullOrEmpty(def.id))
                {
                    TextsOf(def);
                }
                if (System.Diagnostics.Stopwatch.GetTimestamp() >= until)
                {
                    break;
                }
            }
            return warmNext >= defs.Count;
        }

        // For the tests: how many techs' texts are kept now.
        internal static int KeptTexts => texts.Count;

        // The title of the unlock icon's tooltip (UITooltip.ShowLinkedEntity): an item, building, perk or formula
        // name. A pure localisation lookup; any surprise in one entry only skips that entry.
        private static string Header(LinkedEntityWidgetData unlock)
        {
            if (unlock == null)
            {
                return null;
            }
            try
            {
                string h = unlock.GetLinkedEntityHeader();
                return string.IsNullOrEmpty(h) ? null : Plain(h);
            }
            catch (Exception)
            {
                return null;
            }
        }

        // The game's text without its tags and without its invisible break marks. In Japanese and Simplified Chinese the
        // game puts a zero-width space (U+200B) where a line may break: between the words of a name in Japanese (鉄の|鍛冶),
        // between single characters in Chinese (打|开), in 7,355 and 8,438 of its 9,474 lines (its word tables, 2026-11-17;
        // no other language has one, and no other invisible character occurs). The search compares letter for letter,
        // so with the marks left in, a query that spans one (a whole name typed; in Chinese nearly any two characters)
        // found nothing.
        private const char BreakMark = '​';

        private static string Plain(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                return s;
            }
            s = Tags.Replace(s, "");
            if (s.IndexOf(BreakMark) >= 0)
            {
                s = s.Replace(BreakMark.ToString(), "");
            }
            return s.Trim();
        }

        // The words typed; a break mark pasted with a name from the game counts for nothing.
        private static string[] Words(string query)
        {
            if (!string.IsNullOrEmpty(query) && query.IndexOf(BreakMark) >= 0)
            {
                query = query.Replace(BreakMark.ToString(), "");
            }
            return string.IsNullOrWhiteSpace(query)
                ? Array.Empty<string>()
                : query.Trim().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        }

        private static bool ContainsAll(string text, string[] words)
        {
            foreach (string w in words)
            {
                if (text.IndexOf(w, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    return false;
                }
            }
            return true;
        }
    }
}
