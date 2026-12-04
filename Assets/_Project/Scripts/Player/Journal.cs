using System.Collections.Generic;

namespace ZombieEscape
{
    /// <summary>A document the player has read. Kept in the journal (Tab) so clues can be reread anytime.</summary>
    public class Document
    {
        public string Title;
        public string Body;
        public Symbol[] Symbols;
        public string SymbolCaption;
        public bool Collectible;
    }

    /// <summary>The small clue inventory. Physical objects use the held-item slot instead.</summary>
    public static class Journal
    {
        public static readonly List<Document> Entries = new List<Document>();

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Entries.Clear(); }

        public static void Clear() => Entries.Clear();

        /// <summary>Optional memories (collectibles) found so far.</summary>
        public const int CollectibleTotal = 7;
        public static int CollectibleCount
        {
            get { int n = 0; foreach (var e in Entries) if (e.Collectible) n++; return n; }
        }

        public static bool Add(Document d)
        {
            foreach (var e in Entries) if (e.Title == d.Title) return false;
            Entries.Add(d);
            return true;
        }
    }
}
