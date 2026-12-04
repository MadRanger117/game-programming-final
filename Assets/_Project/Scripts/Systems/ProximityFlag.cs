using UnityEngine;

namespace ZombieEscape
{
    /// <summary>Sets a progression flag (and optionally shows a hint) when the player gets near / looks at something.</summary>
    public class ProximityFlag : MonoBehaviour
    {
        public Flag Flag;
        public float Radius = 4f;
        public bool RequireLook = true;
        public string Message;

        void Update()
        {
            if (Progression.Has(Flag)) { enabled = false; return; }
            var gm = GameManager.I;
            if (gm == null || gm.Player == null || gm.State != GameState.Playing) return;
            var cam = gm.Player.Cam.transform;
            Vector3 to = transform.position - cam.position;
            if (to.magnitude > Radius) return;
            if (RequireLook && Vector3.Dot(cam.forward, to.normalized) < 0.75f) return;
            Progression.Set(Flag);
            if (!string.IsNullOrEmpty(Message)) UIManager.I?.Toast(Message, 5f);
            enabled = false;
        }
    }
}
