using BepInEx.Configuration;

namespace GK2EventDecorations
{
    // A part of an event: shown with the event, or never. There is no "always" for a part (taken out 2026-11-18): a
    // part set to it showed while the event itself was off, and "Halloween: By date" beside decorations up all year
    // read as a bug, twice, to the mod's own user. The event's mode says when; a part only says whether it takes part.
    // Decorations all year without the ghost: Halloween on Always, the ghost on Never.
    internal enum PieceMode
    {
        Event, // whatever the event's Mode says today
        Off
    }

    // One area of an event's decorations: a group of the game's content part (Halloween's "Halloween<Key>",
    // Christmas's "<Key>"), its switch a cfg entry of the event's section with the key as its name.
    internal sealed class Area
    {
        internal readonly string Key, Label, Text;
        internal ConfigEntry<bool> Entry;
        internal Area(string key, string label, string text) { Key = key; Label = label; Text = text; }
    }

    // One kind of an event's decorations: the items whose object name starts with Prefix (before " (n)"); a kind with no
    // prefix is a special object of the part (Halloween's bats and glowing eyes, Christmas's Santa's shadow), switched
    // by the event's decorations code by name. Its switch a cfg entry of the event's section with the key as its name.
    internal sealed class Kind
    {
        internal readonly string Key, Label, Text, Prefix;
        internal ConfigEntry<bool> Entry;
        internal Kind(string key, string label, string text, string prefix) { Key = key; Label = label; Text = text; Prefix = prefix; }
    }
}
