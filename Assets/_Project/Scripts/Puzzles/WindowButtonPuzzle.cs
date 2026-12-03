using UnityEngine;

namespace ZombieEscape
{
    /// <summary>
    /// Puzzle 1, step 1: the board hanging over the wall button. A thrown object knocks it off.
    /// </summary>
    public class CoverBoard : MonoBehaviour
    {
        public Vector3 KnockDirection = Vector3.left;
        public bool Knocked { get; private set; }
        public float KnockedTime { get; private set; } = -99f;
        Rigidbody rb;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
        }

        void OnCollisionEnter(Collision c)
        {
            if (Knocked) return;
            var th = c.collider.GetComponentInParent<Throwable>();
            if (th == null || c.relativeVelocity.magnitude < 1.5f) return;
            Knock(c.relativeVelocity);
        }

        public void Knock(Vector3 impact)
        {
            if (Knocked) return;
            Knocked = true;
            KnockedTime = Time.time;
            rb.isKinematic = false;
            rb.AddForce((KnockDirection * 2.2f + Vector3.up * 0.6f + impact.normalized * 0.4f), ForceMode.VelocityChange);
            rb.AddTorque(Random.insideUnitSphere * 3f, ForceMode.VelocityChange);
            AudioManager.At(Sfx.ImpactWood, transform.position, 1f, 0.7f);
            AudioManager.At(Sfx.BookThud, transform.position, 0.8f, 0.8f);
            Progression.Set(Flag.CoverKnocked);
            UIManager.I?.Toast("The board fell. There's a button behind it.");
        }
    }

    /// <summary>
    /// Puzzle 1, step 2: the wall button. Has a generous trigger volume in front of it; only counts
    /// once the cover is gone. Pressing it unlocks the bookstore door.
    /// </summary>
    public class WallButton : MonoBehaviour
    {
        public CoverBoard Cover;
        public Door DoorToUnlock;
        public Transform ButtonCap;
        public Renderer CapRenderer;
        public Renderer StatusLamp;
        public Light StatusLight;
        public bool Pressed { get; private set; }

        void OnTriggerEnter(Collider other)
        {
            if (Pressed) return;
            var th = other.GetComponentInParent<Throwable>();
            if (th == null || th.IsHeld) return;
            if (Cover != null && (!Cover.Knocked || Time.time - Cover.KnockedTime < 0.35f)) return;
            var rb = th.Body;
            if (rb != null && rb.linearVelocity.magnitude < 0.8f) return; // must actually be thrown at it
            Press();
        }

        public void Press()
        {
            if (Pressed) return;
            Pressed = true;
            // the brass button stays pressed in; the little pilot lamp above it glows warm
            ButtonCap.localPosition += new Vector3(0, 0, 0.035f);
            if (StatusLamp != null) Mats.SetEmission(StatusLamp.material, new Color(1f, 0.7f, 0.3f) * 3f);
            if (StatusLight != null) { StatusLight.color = new Color(1f, 0.75f, 0.4f); StatusLight.intensity *= 1.5f; }
            AudioManager.At(Sfx.ButtonClick, transform.position, 1f, 1f, 30f);
            Progression.Set(Flag.ButtonPressed);
            StartCoroutine(UnlockAfter(0.6f));
        }

        System.Collections.IEnumerator UnlockAfter(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (DoorToUnlock != null) DoorToUnlock.Unlock();
            UIManager.I?.Toast("*click*  ...a lock turns somewhere nearby.");
        }
    }
}
