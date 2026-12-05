using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ZombieEscape
{
    /// <summary>
    /// Raycast interaction (walls block it), the one-item held-object slot, throwing (LMB) and dropping (Q).
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        public const int IgnoreRaycastLayer = 2;
        public Camera Cam;
        public Transform HoldPoint;
        public float Reach = 2.6f;
        public float ThrowSpeed = 13f;

        public Throwable Held { get; private set; }
        public IInteractable Focus { get; private set; }
        public string FocusPrompt { get; private set; }

        int mask;
        float repeatT;
        int repeatDir;

        // focus highlight: the object under the crosshair is tinted warm so it's clear what E will use
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly Color HighlightTint = new Color(1f, 0.72f, 0.42f);
        readonly List<Renderer> lit = new List<Renderer>();
        readonly List<Renderer> scratch = new List<Renderer>();
        MaterialPropertyBlock mpb;
        IInteractable litFor;

        /// <summary>Disables all interaction (used by the ending cinematic).</summary>
        public bool Locked;

        void Awake()
        {
            mask = ~(1 << IgnoreRaycastLayer);
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null || gm.State != GameState.Playing || Locked) { Focus = null; FocusPrompt = null; repeatDir = 0; Highlight(null); return; }

            UpdateFocus();
            Highlight(Focus);

            var kb = Keyboard.current;
            var mouse = Mouse.current;
            bool fresh = gm.LastStateChangeFrame != Time.frameCount;
            if (Focus is IAdjustable adj)
            {
                // E = +1, right mouse = -1; holding repeats with acceleration on repeatable dials
                bool ePress = kb != null && kb.eKey.wasPressedThisFrame && fresh;
                bool rPress = mouse != null && mouse.rightButton.wasPressedThisFrame;
                if (ePress || rPress)
                {
                    repeatDir = ePress ? 1 : -1;
                    repeatT = 0.4f;
                    adj.Adjust(repeatDir);
                }
                bool held = repeatDir > 0 ? (kb != null && kb.eKey.isPressed) : repeatDir < 0 && mouse != null && mouse.rightButton.isPressed;
                if (!held) repeatDir = 0;
                else if (adj.Repeat)
                {
                    repeatT -= Time.deltaTime;
                    if (repeatT <= 0) { repeatT = 0.07f; adj.Adjust(repeatDir); }
                }
            }
            else
            {
                repeatDir = 0;
                if (kb != null && kb.eKey.wasPressedThisFrame && fresh && Focus != null)
                    Focus.Interact(this);
            }
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && Held != null)
                Throw();
            if (kb != null && kb.qKey.wasPressedThisFrame && Held != null)
                Drop();
        }

        void UpdateFocus()
        {
            Focus = null;
            FocusPrompt = null;
            var ray = new Ray(Cam.transform.position, Cam.transform.forward);
            if (!Physics.Raycast(ray, out var hit, Reach, mask, QueryTriggerInteraction.Ignore)) return;
            var it = hit.collider.GetComponentInParent<IInteractable>();
            if (it == null || !it.CanInteract) return;
            string p = it.Prompt;
            if (string.IsNullOrEmpty(p)) return;
            Focus = it;
            FocusPrompt = (Held != null && it is Throwable) ? p + " (swap)" : p;
        }

        void OnDisable() => Highlight(null);

        /// <summary>Tints the focused interactable's own renderers (not those of nested interactables).</summary>
        void Highlight(IInteractable it)
        {
            if (ReferenceEquals(it, litFor) && (it == null || lit.Count == 0 || lit[0] != null)) return;
            foreach (var r in lit) if (r != null) r.SetPropertyBlock(null);
            lit.Clear();
            litFor = it;
            if (!(it is Component c) || c == null || it is Throwable t && t == Held) return;
            if (mpb == null) mpb = new MaterialPropertyBlock();
            c.GetComponentsInChildren(false, scratch);
            if (scratch.Count > 60) { scratch.Clear(); return; }   // big set pieces: the prompt is enough
            foreach (var r in scratch)
            {
                if (!(r is MeshRenderer) || !r.enabled || r.sharedMaterial == null || !r.sharedMaterial.HasProperty(BaseColorId)) continue;
                if (!ReferenceEquals(r.GetComponentInParent<IInteractable>(), it)) continue;
                var baseCol = r.sharedMaterial.GetColor(BaseColorId);
                var hi = new Color(
                    Mathf.Min(1f, baseCol.r * 1.25f * HighlightTint.r + 0.1f),
                    Mathf.Min(1f, baseCol.g * 1.25f * HighlightTint.g + 0.07f),
                    Mathf.Min(1f, baseCol.b * 1.25f * HighlightTint.b + 0.03f),
                    baseCol.a);
                mpb.Clear();
                mpb.SetColor(BaseColorId, hi);
                r.SetPropertyBlock(mpb);
                lit.Add(r);
            }
            scratch.Clear();
        }

        public void PickUp(Throwable t)
        {
            if (t == null || t == Held) return;
            if (Held != null) Drop();
            Held = t;
            t.OnPickedUp(HoldPoint);
            AudioManager.Play2D(Sfx.Pickup, 0.7f);
            Progression.Set(Flag.ItemPickedUp);
        }

        /// <summary>Where a throw starts: just in front of the camera, pulled back if a wall is in the way.</summary>
        public Vector3 ThrowOrigin(Vector3 dir)
        {
            Vector3 o = Cam.transform.position;
            float d = 0.45f;
            if (Physics.SphereCast(o, 0.08f, dir, out var hit, d, mask, QueryTriggerInteraction.Ignore))
                d = Mathf.Max(0.05f, hit.distance - 0.05f);
            return o + dir * d;
        }

        public void Throw() => ThrowInDirection(Cam.transform.forward);

        public void ThrowInDirection(Vector3 dir)
        {
            if (Held == null) return;
            var t = Held;
            Held = null;
            dir.Normalize();
            Vector3 inherit = GameManager.I != null && GameManager.I.Player != null ? GameManager.I.Player.Velocity * 0.3f : Vector3.zero;
            t.Release(ThrowOrigin(dir), dir * ThrowSpeed + inherit, Random.insideUnitSphere * 8f, true);
            AudioManager.Play2D(Sfx.Throw, 0.8f, Random.Range(0.9f, 1.1f));
        }

        public void Drop()
        {
            if (Held == null) return;
            var t = Held;
            Held = null;
            var dir = Cam.transform.forward;
            t.Release(ThrowOrigin(dir), dir * 1.2f, Vector3.zero, false);
        }

        /// <summary>Called if a held item is removed by the world (e.g. respawned).</summary>
        public void ForgetHeld(Throwable t) { if (Held == t) Held = null; }
    }
}
