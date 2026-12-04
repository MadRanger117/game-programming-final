using System.Collections.Generic;
using UnityEngine;

namespace ZombieEscape
{
    /// <summary>
    /// The hallway drawer. Opens with a slide animation and always refills to at least two throwables
    /// when opened, recycling lost/far-away objects so the window puzzle can never become impossible.
    /// </summary>
    public class Drawer : MonoBehaviour, IInteractable
    {
        public static Drawer Main;

        public Transform Slide;
        public Transform[] Slots;
        public float OpenDistance = 0.3f;
        public int MinContents = 2;
        public int MaxTotalThrowables = 12;

        readonly List<Throwable> contents = new List<Throwable>();
        bool open;
        float t;
        int timesOpened;
        Vector3 closedPos;

        public IReadOnlyList<Throwable> Contents => contents;
        public bool IsOpen => open;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Main = null; }

        void Awake()
        {
            Main = this;
        }

        void Start()
        {
            closedPos = Slide.localPosition;
        }

        public string Prompt => open ? "close drawer" : "open drawer";
        public bool CanInteract => true;

        public void Interact(PlayerInteractor who)
        {
            open = !open;
            AudioManager.At(Sfx.Drawer, transform.position, 0.9f, open ? 1f : 1.15f);
            if (open)
            {
                timesOpened++;
                Progression.Set(Flag.DrawerOpened);
                bool refilled = Refill();
                if (refilled && timesOpened > 1)
                    UIManager.I?.Toast("The drawer is full again. It was empty a moment ago.");
            }
        }

        void Update()
        {
            t = Mathf.MoveTowards(t, open ? 1f : 0f, Time.deltaTime * 3f);
            float e = t * t * (3f - 2f * t);
            Slide.localPosition = closedPos + Vector3.forward * (OpenDistance * e);
        }

        public void Remove(Throwable th) => contents.Remove(th);

        /// <summary>Put an existing throwable back into a free slot (used for respawning lost objects).</summary>
        public void Store(Throwable th)
        {
            var slot = FreeSlot();
            if (slot == null) slot = Slots[0];
            contents.Remove(th);
            contents.Add(th);
            th.PlaceInDrawer(this, slot);
        }

        Transform FreeSlot()
        {
            foreach (var s in Slots)
            {
                bool used = false;
                foreach (var c in contents) if (c != null && c.transform.parent == s) { used = true; break; }
                if (!used) return s;
            }
            return null;
        }

        /// <summary>Tops the drawer up to MinContents. Returns true if anything was added.</summary>
        public bool Refill()
        {
            contents.RemoveAll(c => c == null || c.IsHeld);
            bool added = false;
            int guard = 0;
            while (contents.Count < MinContents && guard++ < 6)
            {
                var slot = FreeSlot();
                if (slot == null) break;
                Throwable th;
                if (Throwable.All.Count >= MaxTotalThrowables) th = FarthestLoose();
                else th = Throwable.Create((ThrowKind)Random.Range(0, 3), slot.position);
                if (th == null) break;
                contents.Add(th);
                th.PlaceInDrawer(this, slot);
                added = true;
            }
            return added;
        }

        Throwable FarthestLoose()
        {
            Throwable best = null;
            float bestD = -1;
            foreach (var th in Throwable.All)
            {
                if (th.IsHeld || contents.Contains(th)) continue;
                float d = (th.transform.position - transform.position).sqrMagnitude;
                if (d > bestD) { bestD = d; best = th; }
            }
            return best;
        }

        public void AddInitial(ThrowKind kind)
        {
            var slot = FreeSlot();
            if (slot == null) return;
            var th = Throwable.Create(kind, slot.position);
            contents.Add(th);
            th.PlaceInDrawer(this, slot);
        }
    }
}
