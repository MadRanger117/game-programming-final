using UnityEngine;

namespace ZombieEscape
{
    /// <summary>A note, receipt, newspaper or document. Opens a readable panel and is added to the journal (Tab).</summary>
    public class Readable : MonoBehaviour, IInteractable
    {
        public string Title;
        [TextArea] public string Body;
        public Symbol[] Symbols;
        public string SymbolCaption;
        public string Verb = "read";
        public string Noun;
        public bool HasFlag;
        public Flag FlagOnRead;
        public Sfx? Sound;
        /// <summary>Optional "memory" collectible (counted in the journal, 7 in total).</summary>
        public bool Collectible;
        /// <summary>Optional: a scripted reaction the first time this is read.</summary>
        public System.Action OnFirstRead;
        bool readOnce;

        public string Prompt => Verb + " " + (string.IsNullOrEmpty(Noun) ? Title.ToLowerInvariant() : Noun);
        public bool CanInteract => isActiveAndEnabled;

        public Document ToDocument() => new Document { Title = Title, Body = Body, Symbols = Symbols, SymbolCaption = SymbolCaption, Collectible = Collectible };

        public void Interact(PlayerInteractor who)
        {
            if (Sound.HasValue) AudioManager.At(Sound.Value, transform.position, 0.8f);
            else AudioManager.Play2D(Sfx.Pickup, 0.5f, 1.3f);
            var doc = ToDocument();
            bool isNew = Journal.Add(doc);
            UIManager.I?.ShowDocument(doc, isNew);
            if (HasFlag) Progression.Set(FlagOnRead);
            if (Collectible && Journal.CollectibleCount >= Journal.CollectibleTotal) Progression.Set(Flag.AllCollectibles);
            if (!readOnce) { readOnce = true; OnFirstRead?.Invoke(); }
        }

        public static Readable Attach(GameObject go, string title, string noun, string body, Flag? flag = null,
            Symbol[] symbols = null, string caption = null, string verb = "read")
        {
            var r = go.AddComponent<Readable>();
            r.Title = title;
            r.Noun = noun;
            r.Body = body;
            r.Verb = verb;
            r.Symbols = symbols;
            r.SymbolCaption = caption;
            if (flag.HasValue) { r.HasFlag = true; r.FlagOnRead = flag.Value; }
            return r;
        }
    }
}
