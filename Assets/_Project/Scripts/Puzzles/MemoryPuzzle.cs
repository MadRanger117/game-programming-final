using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ZombieEscape
{
    /// <summary>
    /// The final room. Familiar objects from the café lie on a side table; five numbered places on the
    /// long table must hold them in the order that morning actually happened:
    /// keys (you came in and put them down) -> receipt (you ordered) -> cup (you sat down with it) ->
    /// notebook (you opened it) -> clock (you fell asleep - it stopped at 11:20).
    /// The photograph doesn't belong to that morning. A wrong arrangement is reset, never lost.
    /// </summary>
    public class MemoryTable : MonoBehaviour
    {
        public List<MemorySlot> Slots = new List<MemorySlot>();
        public List<MemoryObject> Objects = new List<MemoryObject>();
        public Door FinalDoor;
        public List<Light> RoomLights = new List<Light>();
        public bool Solved { get; private set; }
        public int Attempts { get; private set; }
        public MemoryObject Selected { get; private set; }
        bool checking;

        public bool Busy => checking || Solved;

        public void Select(MemoryObject o)
        {
            if (Busy) return;
            if (Selected == o) { Deselect(); return; }
            if (Selected != null) Selected.SetSelected(false);
            Selected = o;
            o.SetSelected(true);
            AudioManager.At(Sfx.Pickup, o.transform.position, 0.5f, 1.1f, 8f);
            UIManager.I?.Toast(o.Description + "\n<size=20>Now choose a place on the table for it.</size>", 4.5f);
        }

        public void Deselect()
        {
            if (Selected != null) Selected.SetSelected(false);
            Selected = null;
        }

        public void PlaceSelected(MemorySlot slot)
        {
            if (Busy || Selected == null) return;
            var obj = Selected;
            Deselect();
            var prevSlot = obj.Slot;
            var occupant = slot.Occupant;
            if (occupant == obj) return;
            if (prevSlot != null) prevSlot.Occupant = null;
            if (occupant != null)
            {
                // swap: the occupant goes where the selected object was (a slot, or back to the side table)
                if (prevSlot != null) occupant.MoveTo(prevSlot);
                else occupant.ReturnHome();
            }
            obj.MoveTo(slot);
            AudioManager.At(Sfx.ImpactWood, slot.transform.position, 0.35f, 1.5f, 8f);
            int filled = 0;
            foreach (var s in Slots) if (s.Occupant != null) filled++;
            if (filled == Slots.Count) StartCoroutine(Check());
        }

        IEnumerator Check()
        {
            checking = true;
            yield return new WaitForSeconds(0.7f);
            bool ok = true;
            for (int i = 0; i < Slots.Count; i++)
                if (Slots[i].Occupant == null || Slots[i].Occupant.Order != i) ok = false;
            if (ok) { yield return Solve(); yield break; }

            Attempts++;
            AudioManager.Play2D(Sfx.Wrong, 0.4f, 0.7f);
            AudioManager.Play2D(Sfx.Whisper, 0.4f, 0.8f);
            UIManager.I?.Subtitle("", "<i>That's not how it happened.</i>", 3f);
            foreach (var l in RoomLights) if (l != null) l.GetComponent<FlickerLight>()?.Kick(1.2f);
            yield return new WaitForSeconds(1.6f);
            foreach (var o in Objects) o.ReturnHome();
            if (Attempts == 2) UIManager.I?.Toast("Start from the moment you walked in. What did you do first?", 5f);
            else if (Attempts >= 4) UIManager.I?.Toast("The voice on the radio told you most of it. The clock remembers the end.", 5f);
            checking = false;
        }

        IEnumerator Solve()
        {
            Solved = true;
            AudioManager.Play2D(Sfx.Chime, 0.7f, 0.85f);
            yield return new WaitForSeconds(0.5f);
            Progression.Set(Flag.MemorySolved);
            yield return new WaitForSeconds(4.5f);
            if (FinalDoor != null)
            {
                FinalDoor.Unlock();
                FinalDoor.Open(FinalDoor.transform.position - FinalDoor.transform.forward);
            }
        }
    }

    /// <summary>A numbered place on the memory table.</summary>
    public class MemorySlot : MonoBehaviour, IInteractable
    {
        public MemoryTable Table;
        public int Index;
        public MemoryObject Occupant;

        public string Prompt
        {
            get
            {
                if (Table.Busy || Table.Selected == null) return null;
                return Occupant == null ? $"put the {Table.Selected.Noun} on place {Index + 1}" : $"swap with the {Occupant.Noun} (place {Index + 1})";
            }
        }
        public bool CanInteract => !Table.Busy && Table.Selected != null;
        public void Interact(PlayerInteractor who) => Table.PlaceSelected(this);
    }

    /// <summary>One of the familiar objects.</summary>
    public class MemoryObject : MonoBehaviour, IInteractable
    {
        public MemoryTable Table;
        public string Noun;
        public string Description;
        public int Order = -1;            // correct slot index, -1 = doesn't belong
        public MemorySlot Slot;
        public Vector3 HomePos;
        public Quaternion HomeRot;
        Vector3 targetPos;
        Quaternion targetRot;
        bool selected;

        void Start()
        {
            HomePos = transform.position;
            HomeRot = transform.rotation;
            targetPos = HomePos;
            targetRot = HomeRot;
        }

        public string Prompt
        {
            get
            {
                if (Table.Busy) return null;
                if (selected) return $"put the {Noun} back down";
                if (Table.Selected != null && Slot != null) return $"swap with the {Noun}";
                return "pick up the " + Noun;
            }
        }
        public bool CanInteract => !Table.Busy;

        public void Interact(PlayerInteractor who)
        {
            // clicking an object that sits in a slot while holding another = place into that slot
            if (Table.Selected != null && Table.Selected != this && Slot != null) { Table.PlaceSelected(Slot); return; }
            Table.Select(this);
        }

        public void SetSelected(bool s) { selected = s; }

        public void MoveTo(MemorySlot s)
        {
            Slot = s;
            s.Occupant = this;
            targetPos = s.transform.position;
            targetRot = s.transform.rotation;
        }

        public void ReturnHome()
        {
            if (Slot != null && Slot.Occupant == this) Slot.Occupant = null;
            Slot = null;
            targetPos = HomePos;
            targetRot = HomeRot;
        }

        void Update()
        {
            var p = targetPos + (selected ? Vector3.up * (0.12f + Mathf.Sin(Time.time * 3f) * 0.015f) : Vector3.zero);
            transform.position = Vector3.Lerp(transform.position, p, Time.deltaTime * 8f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 8f);
        }
    }

    /// <summary>Trigger in the white corridor beyond the memory room: starts the ending.</summary>
    public class EndingTrigger : MonoBehaviour
    {
        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponent<FirstPersonController>() == null) return;
            if (!Progression.Has(Flag.MemorySolved) || Progression.Has(Flag.EndingStarted)) return;
            EndingSequence.Begin();
        }
    }
}
