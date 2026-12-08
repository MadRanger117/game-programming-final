using UnityEngine;
using UnityEngine.AI;

namespace ZombieEscape
{
    /// <summary>
    /// Hinged wooden door. Locked doors rattle and explain why (no coloured lamps - the state is communicated
    /// through feedback). Key-locked doors open when the player carries the right key item. Closed doors carve
    /// the NavMesh, so zombies must stop and bash them open - closing a door buys the player time.
    /// Root transform: bottom-centre of the doorway, forward = wall normal.
    /// </summary>
    public class Door : MonoBehaviour, IInteractable
    {
        public Transform Pivot;
        public Transform Panel;
        public bool Locked;
        public string Label = "door";
        public string LockedMessage = "It's locked.";
        public KeyItem? RequiredKey;
        public string KeyUnlockMessage;
        public Flag? UnlockFlag;
        /// <summary>Visible deadbolt (bookstore door) that slides back when unlocked.</summary>
        public Transform Bolt;
        public float OpenAngle = 100f;

        float angle, target;
        float bash, nextBang;
        Vector3 panelBasePos, boltLocked, boltOpen;
        bool boltMoving;

        void Start()
        {
            if (Panel != null) panelBasePos = Panel.localPosition;
            if (Bolt != null)
            {
                boltLocked = Bolt.localPosition;
                boltOpen = boltLocked + new Vector3(-0.07f, 0, 0);
                if (!Locked) Bolt.localPosition = boltOpen;
            }
        }

        public bool IsOpen => Mathf.Abs(target) > 1f;
        public float CurrentAngle => angle;

        public string Prompt
        {
            get
            {
                if (Locked && RequiredKey.HasValue && Inventory.Has(RequiredKey.Value)) return "unlock the " + Label;
                return Locked ? "try the " + Label + " (locked)" : (IsOpen ? "close the " + Label : "open the " + Label);
            }
        }
        public bool CanInteract => true;

        public void Interact(PlayerInteractor who)
        {
            if (Locked)
            {
                if (RequiredKey.HasValue && Inventory.Has(RequiredKey.Value))
                {
                    Unlock();
                    Inventory.Remove(RequiredKey.Value);
                    UIManager.I?.Toast(string.IsNullOrEmpty(KeyUnlockMessage) ? "The key turns. Unlocked." : KeyUnlockMessage, 4f);
                    return;
                }
                AudioManager.At(Sfx.Locked, transform.position + Vector3.up, 0.9f);
                if (Panel != null) StartCoroutine(Rattle());
                UIManager.I?.Toast(LockedMessage, 4f);
                return;
            }
            if (IsOpen) Close();
            else Open(who.transform.position);
        }

        System.Collections.IEnumerator Rattle()
        {
            for (float t = 0; t < 0.35f; t += Time.deltaTime)
            {
                Pivot.localRotation = Quaternion.Euler(0, angle + Mathf.Sin(t * 70f) * 0.8f * (1 - t / 0.35f), 0);
                yield return null;
            }
        }

        public void Open(Vector3 fromPosition)
        {
            if (Locked) return;
            // swing away from whoever opens it
            float side = Vector3.Dot(fromPosition - transform.position, transform.forward);
            target = side > 0 ? -OpenAngle : OpenAngle;
            AudioManager.At(Sfx.DoorOpen, transform.position + Vector3.up, 0.8f, Random.Range(0.9f, 1.1f));
        }

        public void Close()
        {
            if (!IsOpen) return;
            target = 0;
            AudioManager.At(Sfx.DoorClose, transform.position + Vector3.up, 0.9f);
        }

        /// <summary>A zombie grabbing at an open door to reach whoever is behind it: bang + shudder.</summary>
        public void Shove()
        {
            if (!IsOpen) return;
            AudioManager.At(Sfx.Bang, Pivot.position + Vector3.up, 0.8f, Random.Range(1.0f, 1.15f), 25f);
            if (Panel != null) StartCoroutine(Rattle());
        }

        /// <summary>Leaves the door slightly open (no sound) - used to dress scenes.</summary>
        public void SetAjar(float degrees) { target = degrees; }

        /// <summary>Closes slowly with a long creak (scripted "a door closes behind you" event).</summary>
        public void CloseSlowly()
        {
            if (!IsOpen) return;
            slowClose = true;
            target = 0;
            AudioManager.At(Sfx.Creak, transform.position + Vector3.up, 0.9f, 0.85f, 25f);
        }
        bool slowClose;

        public void Unlock()
        {
            if (!Locked) return;
            Locked = false;
            boltMoving = Bolt != null;
            AudioManager.At(Sfx.Unlock, transform.position + Vector3.up * 1.1f, 1f);
            if (UnlockFlag.HasValue) Progression.Set(UnlockFlag.Value);
        }

        void Update()
        {
            float speed = slowClose ? 35f : 150f;
            angle = Mathf.MoveTowards(angle, target, Time.deltaTime * speed);
            if (slowClose && Mathf.Abs(angle - target) < 0.01f)
            {
                slowClose = false;
                AudioManager.At(Sfx.DoorClose, transform.position + Vector3.up, 0.7f, 0.9f);
            }
            Pivot.localRotation = Quaternion.Euler(0, angle, 0);
            if (boltMoving)
            {
                Bolt.localPosition = Vector3.MoveTowards(Bolt.localPosition, boltOpen, Time.deltaTime * 0.12f);
                if ((Bolt.localPosition - boltOpen).sqrMagnitude < 1e-6f) boltMoving = false;
            }

            // Zombies bash closed (unlocked) doors open.
            if (Locked || IsOpen) { bash = Mathf.Max(0, bash - Time.deltaTime); return; }
            ZombieAI basher = null;
            Vector3 c = transform.position + Vector3.up;
            foreach (var z in ZombieAI.All)
            {
                if (!z.IsActiveHunter) continue;
                if ((z.transform.position + Vector3.up - c).sqrMagnitude < 1.7f * 1.7f) { basher = z; break; }
            }
            if (basher == null)
            {
                bash = Mathf.Max(0, bash - Time.deltaTime * 0.5f);
                if (Panel != null) Panel.localPosition = panelBasePos;
                return;
            }
            bash += Time.deltaTime;
            if (Time.time >= nextBang)
            {
                nextBang = Time.time + Random.Range(0.55f, 0.85f);
                AudioManager.At(Sfx.Bang, c, 1f, Random.Range(0.85f, 1.05f), 30f);
                if (Panel != null) Panel.localPosition = panelBasePos + Random.insideUnitSphere * 0.02f;
            }
            int stage = WaveDirector.I != null ? WaveDirector.I.Stage : 1;
            float needed = Mathf.Max(1.6f, 4.2f - stage * 0.55f);
            if (bash >= needed)
            {
                bash = 0;
                if (Panel != null) Panel.localPosition = panelBasePos;
                Open(basher.transform.position);
            }
        }

        /// <summary>
        /// Builds a four-panel wooden door with architrave frame, brass lever handles and escutcheons on both
        /// sides, three hinges, a threshold strip and NavMesh carving. withBolt adds a surface-mounted deadbolt.
        /// </summary>
        public static Door Build(Transform parent, string name, Vector3 bottomCenter, float yaw, float width, float height,
            Material panelMat, Material frameMat, Material handleMat, bool locked, bool withBolt = false)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = bottomCenter;
            root.rotation = Quaternion.Euler(0, yaw, 0);

            // frame: jambs + head, with an architrave lip on both wall faces
            float ft = 0.07f, depth = 0.3f;
            B.LBox(root, "FrameL", new Vector3(-width / 2 - ft / 2, height / 2, 0), new Vector3(ft, height, depth), frameMat);
            B.LBox(root, "FrameR", new Vector3(width / 2 + ft / 2, height / 2, 0), new Vector3(ft, height, depth), frameMat);
            B.LBox(root, "FrameT", new Vector3(0, height + ft / 2, 0), new Vector3(width + ft * 2, ft, depth), frameMat);
            foreach (float s in new[] { -1f, 1f })
            {
                float z = s * (depth / 2 + 0.012f);
                B.LBox(root, "ArchL", new Vector3(-width / 2 - 0.05f, height / 2 + 0.03f, z), new Vector3(0.1f, height + 0.06f, 0.025f), frameMat);
                B.LBox(root, "ArchR", new Vector3(width / 2 + 0.05f, height / 2 + 0.03f, z), new Vector3(0.1f, height + 0.06f, 0.025f), frameMat);
                B.LBox(root, "ArchT", new Vector3(0, height + 0.08f, z), new Vector3(width + 0.2f, 0.12f, 0.03f), frameMat);
            }
            B.LBox(root, "Threshold", new Vector3(0, 0.006f, 0), new Vector3(width, 0.012f, depth), handleMat, false, null, 1f, false);

            var pivot = new GameObject("Pivot").transform;
            pivot.SetParent(root, false);
            pivot.localPosition = new Vector3(-width / 2, 0, 0);

            float pw = width - 0.02f, ph = height - 0.02f, pt = 0.05f;
            var panel = B.LBox(pivot, "Panel", new Vector3(pw / 2, ph / 2 + 0.01f, 0), new Vector3(pw, ph, pt), panelMat, true);
            var pt_ = panel.transform;
            // four raised panels per side (stiles and rails implied by the gaps)
            float iw = pw * 0.36f, ih = ph * 0.34f;
            foreach (float side in new[] { -1f, 1f })
            {
                float z = side * (pt / 2 + 0.006f);
                for (int cx = -1; cx <= 1; cx += 2)
                    for (int cy = 0; cy < 2; cy++)
                    {
                        float y = cy == 0 ? -ph * 0.2f : ph * 0.22f;
                        float h = cy == 0 ? ih : ih * 0.95f;
                        B.LBox(pt_, "RaisedPanel", new Vector3(cx * pw * 0.21f, y, z), new Vector3(iw, h, 0.012f), Pal.DoorPanel ?? frameMat);
                    }
                // brass escutcheon + lever handle
                float hz = side * (pt / 2 + 0.012f);
                B.LBox(pt_, "Escutcheon", new Vector3(pw / 2 - 0.09f, -0.06f, hz), new Vector3(0.045f, 0.2f, 0.01f), handleMat);
                B.LBox(pt_, "LeverNeck", new Vector3(pw / 2 - 0.09f, -0.02f, side * (pt / 2 + 0.035f)), new Vector3(0.022f, 0.022f, 0.045f), handleMat);
                B.LBox(pt_, "Lever", new Vector3(pw / 2 - 0.15f, -0.02f, side * (pt / 2 + 0.058f)), new Vector3(0.13f, 0.022f, 0.022f), handleMat);
                B.LBox(pt_, "Keyhole", new Vector3(pw / 2 - 0.09f, -0.12f, side * (pt / 2 + 0.018f)), new Vector3(0.012f, 0.03f, 0.004f), Pal.Black);
            }
            // hinges on the pivot edge
            foreach (float hy in new[] { 0.2f, ph / 2, ph - 0.2f })
            {
                B.Prim(PrimitiveType.Cylinder, pivot, "Hinge", new Vector3(0, hy, 0), new Vector3(0.022f, 0.06f, 0.022f), Pal.Hinge);
                B.LBox(pivot, "HingeLeaf", new Vector3(0.03f, hy, 0), new Vector3(0.05f, 0.1f, 0.056f), Pal.Hinge);
            }

            var obstacle = panel.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.size = new Vector3(pw, ph, 0.3f);
            obstacle.carving = true;
            obstacle.carveOnlyStationary = false;

            var door = root.gameObject.AddComponent<Door>();
            door.Pivot = pivot;
            door.Panel = panel.transform;
            door.Locked = locked;

            if (withBolt)
            {
                // surface-mounted deadbolt on the hallway side (local -Z), its keep on the frame
                var box = B.LBox(pt_, "BoltBox", new Vector3(pw / 2 - 0.12f, 0.18f, -(pt / 2 + 0.025f)), new Vector3(0.16f, 0.07f, 0.04f), Pal.Hinge);
                var bolt = B.LBox(pt_, "Bolt", new Vector3(pw / 2 + 0.01f, 0.18f, -(pt / 2 + 0.025f)), new Vector3(0.12f, 0.025f, 0.025f), handleMat);
                B.LBox(root, "BoltKeep", new Vector3(width / 2 + 0.03f, 0.18f + 0.01f + ph / 2 - ph / 2, -(depth / 2 + 0.03f)), new Vector3(0.06f, 0.07f, 0.05f), Pal.Hinge);
                door.Bolt = bolt.transform;
                _ = box;
            }
            return door;
        }
    }
}
