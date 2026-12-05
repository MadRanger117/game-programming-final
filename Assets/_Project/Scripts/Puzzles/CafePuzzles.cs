using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ZombieEscape
{
    /// <summary>Small animation helpers shared by compartments, drawers and lids.</summary>
    public static class Anim
    {
        public static IEnumerator Rotate(Transform t, Quaternion to, float dur)
        {
            var from = t.localRotation;
            for (float k = 0; k < dur; k += Time.deltaTime)
            {
                float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(k / dur), 3f); // ease-out
                t.localRotation = Quaternion.Slerp(from, to, e);
                yield return null;
            }
            t.localRotation = to;
        }

        public static IEnumerator Move(Transform t, Vector3 to, float dur)
        {
            var from = t.localPosition;
            for (float k = 0; k < dur; k += Time.deltaTime)
            {
                float e = Mathf.SmoothStep(0, 1, k / dur);
                t.localPosition = Vector3.Lerp(from, to, e);
                yield return null;
            }
            t.localPosition = to;
        }
    }

    // ====================================================================== register (4-digit time lock)

    /// <summary>
    /// The café register's drawer is locked with a 4-digit time (HH:MM). The receipt was printed at 08:24.
    /// Each digit has a small key below it (E = up, right mouse = down); the brass TOTAL key tries the code.
    /// A wrong code just beeps - the player can retry forever.
    /// </summary>
    public class RegisterLock : MonoBehaviour
    {
        public string Code = "0824";
        public List<RegisterDial> Dials = new List<RegisterDial>();
        public Renderer Display;          // optional status strip (ERR / OPEN)
        public Transform DrawerSlide;
        public Vector3 DrawerOpenOffset = new Vector3(0, 0, -0.26f);
        public KeyItemPickup KeyInside;
        public Readable PaperInside;
        public bool Opened { get; private set; }
        public int Attempts { get; private set; }

        public string Entered
        {
            get
            {
                var sb = new System.Text.StringBuilder();
                foreach (var d in Dials) sb.Append(d.Value);
                return sb.ToString();
            }
        }

        void Start()
        {
            if (KeyInside != null) KeyInside.Available = false;
            if (PaperInside != null) PaperInside.enabled = false;
            SetStatus("    ", new Color(0.35f, 1f, 0.55f));
        }

        void SetStatus(string text, Color col)
        {
            if (Display == null) return;
            var m = Display.material;
            m.SetTexture("_BaseMap", Tex.SevenSeg(text, col, new Color(0.02f, 0.04f, 0.03f), 32, 56));
            m.SetTexture("_EmissionMap", m.GetTexture("_BaseMap"));
        }

        public void TryOpen()
        {
            if (Opened) return;
            if (Entered == Code) { StartCoroutine(Open()); return; }
            Attempts++;
            AudioManager.At(Sfx.Wrong, transform.position, 0.7f, 1.3f);
            StartCoroutine(Flash());
            if (Attempts == 1) UIManager.I?.Toast("The register beeps. The drawer stays shut.", 3.5f);
            else if (Attempts == 3) UIManager.I?.Toast("It wants a time. Something in here was printed at a very particular time.", 5f);
            else UIManager.I?.Toast("*beep*  Wrong time.", 2.5f);
        }

        IEnumerator Flash()
        {
            for (int i = 0; i < 3; i++)
            {
                SetStatus("----", new Color(1f, 0.3f, 0.2f));
                yield return new WaitForSeconds(0.15f);
                SetStatus("    ", Color.black);
                yield return new WaitForSeconds(0.1f);
            }
        }

        IEnumerator Open()
        {
            Opened = true;
            SetStatus("0824", new Color(0.35f, 1f, 0.55f));
            AudioManager.At(Sfx.ButtonClick, transform.position, 0.9f, 1.4f);
            yield return new WaitForSeconds(0.25f);
            // the old "cha-ching"
            AudioManager.At(Sfx.Lever, transform.position, 0.8f, 1.5f);
            AudioManager.At(Sfx.Drawer, transform.position, 1f, 1.1f);
            if (DrawerSlide != null) yield return Anim.Move(DrawerSlide, DrawerSlide.localPosition + DrawerOpenOffset, 0.35f);
            if (KeyInside != null) KeyInside.Available = true;
            if (PaperInside != null) PaperInside.enabled = true;
            Progression.Set(Flag.RegisterOpened);
            UIManager.I?.Toast("The cash drawer springs open. Inside: a small brass key and a torn scrap of paper.", 4.5f);
        }
    }

    /// <summary>One digit of the register lock.</summary>
    public class RegisterDial : MonoBehaviour, IAdjustable
    {
        public RegisterLock Lock;
        public int Value;
        public int Max = 9;               // first digit of an hour can only be 0-2, etc. (kept 0-9 for simplicity)
        public Renderer Digit;
        public Transform KeyCap;

        public string Prompt => Lock.Opened ? null : "raise the digit (" + Value + ")   <size=20>right click: lower</size>";
        public bool CanInteract => !Lock.Opened;
        public bool Repeat => false;

        void Start() => Apply();

        public void Interact(PlayerInteractor who) => Adjust(1);

        public void Adjust(int dir)
        {
            if (Lock.Opened) return;
            Value = (Value + dir + Max + 1) % (Max + 1);
            Apply();
            AudioManager.At(Sfx.ButtonClick, transform.position, 0.35f, 1.8f, 8f);
            if (KeyCap != null) StartCoroutine(Press());
        }

        IEnumerator Press()
        {
            var p = KeyCap.localPosition;
            KeyCap.localPosition = p + new Vector3(0, -0.006f, 0);
            yield return new WaitForSeconds(0.08f);
            KeyCap.localPosition = p;
        }

        void Apply()
        {
            if (Digit == null) return;
            var tex = Tex.SevenSeg(Value.ToString(), new Color(0.35f, 1f, 0.55f), new Color(0.02f, 0.04f, 0.03f), 32, 56);
            var m = Digit.material;
            m.SetTexture("_BaseMap", tex);
            m.SetTexture("_EmissionMap", tex);
        }
    }

    /// <summary>The TOTAL key on the register: tries the entered time.</summary>
    public class RegisterEnter : MonoBehaviour, IInteractable
    {
        public RegisterLock Lock;
        public Transform KeyCap;
        public string Prompt => Lock.Opened ? null : $"press <color=#E0473A>TOTAL</color> to try {Lock.Entered.Substring(0, 2)}:{Lock.Entered.Substring(2, 2)}";
        public bool CanInteract => !Lock.Opened;

        public void Interact(PlayerInteractor who)
        {
            AudioManager.At(Sfx.ButtonClick, transform.position, 0.6f, 1.2f, 8f);
            if (KeyCap != null) StartCoroutine(Press());
            Lock.TryOpen();
        }

        IEnumerator Press()
        {
            var p = KeyCap.localPosition;
            KeyCap.localPosition = p + new Vector3(0, -0.008f, 0);
            yield return new WaitForSeconds(0.12f);
            KeyCap.localPosition = p;
        }
    }

    // ====================================================================== staff storage cupboard

    /// <summary>
    /// The small staff cupboard at the end of the counter. Opens with the small brass key from the register
    /// and holds the hallway key and the spare fuse.
    /// </summary>
    public class StorageCupboard : MonoBehaviour, IInteractable
    {
        public Transform DoorPivot;
        public float OpenYaw = -105f;
        public List<KeyItemPickup> Contents = new List<KeyItemPickup>();
        public bool Opened { get; private set; }

        void Start()
        {
            foreach (var c in Contents) if (c != null) c.Available = false;
        }

        public string Prompt
        {
            get
            {
                if (Opened) return null;
                return Inventory.Has(KeyItem.SmallKey) ? "unlock the staff cupboard" : "open the staff cupboard (locked)";
            }
        }
        public bool CanInteract => !Opened;

        public void Interact(PlayerInteractor who)
        {
            if (Opened) return;
            if (!Inventory.Has(KeyItem.SmallKey))
            {
                AudioManager.At(Sfx.Locked, transform.position, 0.7f, 1.3f);
                StartCoroutine(Rattle());
                UIManager.I?.Toast(Progression.Has(Flag.ReceiptRead)
                    ? "Locked. A small brass keyhole, too small for any door key. \"STAFF ONLY\"."
                    : "Locked. A small brass keyhole. \"STAFF ONLY\".", 4f);
                return;
            }
            Opened = true;
            Inventory.Remove(KeyItem.SmallKey);
            AudioManager.At(Sfx.Unlock, transform.position, 0.9f, 1.25f);
            StartCoroutine(OpenRoutine());
        }

        IEnumerator Rattle()
        {
            var r = DoorPivot.localRotation;
            for (float t = 0; t < 0.3f; t += Time.deltaTime)
            {
                DoorPivot.localRotation = r * Quaternion.Euler(0, Mathf.Sin(t * 80f) * 1.2f, 0);
                yield return null;
            }
            DoorPivot.localRotation = r;
        }

        IEnumerator OpenRoutine()
        {
            yield return new WaitForSeconds(0.35f);
            AudioManager.At(Sfx.DoorOpen, transform.position, 0.5f, 1.5f);
            yield return Anim.Rotate(DoorPivot, Quaternion.Euler(0, OpenYaw, 0), 0.7f);
            foreach (var c in Contents) if (c != null) c.Available = true;
            Progression.Set(Flag.StorageOpened);
            UIManager.I?.Toast("Inside the cupboard: a heavy door key on a café keyring, and a spare glass fuse.", 4.5f);
        }
    }
}
