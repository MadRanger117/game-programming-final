using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZombieEscape
{
    public enum KeyItem { SmallKey, HallKey, Fuse }

    /// <summary>
    /// Puzzle key-items (the small register key, the hallway key, the fuse). Separate from the one-slot
    /// throwable hand, can never be dropped or lost, and is shown on the HUD.
    /// </summary>
    public static class Inventory
    {
        static readonly List<KeyItem> items = new List<KeyItem>();
        public static IReadOnlyList<KeyItem> Items => items;
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { items.Clear(); Changed = null; }

        public static void Clear() { items.Clear(); Changed = null; }

        public static bool Has(KeyItem k) => items.Contains(k);

        public static void Add(KeyItem k)
        {
            if (items.Contains(k)) return;
            items.Add(k);
            Changed?.Invoke();
        }

        public static void Remove(KeyItem k)
        {
            if (items.Remove(k)) Changed?.Invoke();
        }

        public static string Name(KeyItem k)
        {
            switch (k)
            {
                case KeyItem.SmallKey: return "small brass key";
                case KeyItem.HallKey: return "hallway door key";
                case KeyItem.Fuse: return "glass fuse";
                default: return k.ToString();
            }
        }
    }

    /// <summary>A key-item lying in the world. E picks it up.</summary>
    public class KeyItemPickup : MonoBehaviour, IInteractable
    {
        public KeyItem Item;
        public Flag? SetsFlag;
        public string Message;
        public bool Available = true;   // e.g. hidden until a compartment opens

        public string Prompt => "take the " + Inventory.Name(Item);
        public bool CanInteract => Available;

        public void Interact(PlayerInteractor who)
        {
            Inventory.Add(Item);
            AudioManager.Play2D(Sfx.Pickup, 0.8f, 1.15f);
            if (SetsFlag.HasValue) Progression.Set(SetsFlag.Value);
            UIManager.I?.Toast(string.IsNullOrEmpty(Message) ? $"You take the {Inventory.Name(Item)}." : Message, 4f);
            gameObject.SetActive(false);
        }
    }
}
