using UnityEngine;
using UnityEngine.InputSystem;

namespace ZombieEscape
{
    /// <summary>
    /// CharacterController-based first-person movement: WASD, mouse look, Shift sprint with stamina,
    /// head bob, footsteps, F flashlight, and camera shake for damage / events.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        public Camera Cam;
        public Light Flashlight;
        public float WalkSpeed = 3.6f;
        public float SprintSpeed = 6.0f;
        public float SprintDuration = 5f;
        public float EyeHeight = 1.65f;

        public Vector2 ScriptedMove;
        /// <summary>When set, the player can't move or look; the ending cinematic drives the camera with SetLook.</summary>
        public bool Cinematic;
        /// <summary>Optional field-of-view override (cinematic close-ups).</summary>
        public float? FovOverride;
        public float Stamina01 { get; private set; } = 1f;
        public bool IsSprinting { get; private set; }
        public float Yaw => yaw;
        public float Pitch => pitch;
        public Vector3 Velocity => cc != null ? cc.velocity : Vector3.zero;

        CharacterController cc;
        float yaw, pitch, yVel, bobT, stepDist, shake, lastSprintTime, menuSwayT;
        bool exhausted;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
        }

        public void Teleport(Vector3 pos, float newYaw, float newPitch = 0f)
        {
            cc.enabled = false;
            transform.position = pos;
            cc.enabled = true;
            yaw = newYaw;
            pitch = newPitch;
            ApplyLook();
        }

        public void SetLook(float newYaw, float newPitch)
        {
            yaw = newYaw;
            pitch = Mathf.Clamp(newPitch, -85f, 85f);
            ApplyLook();
        }

        public void AddShake(float amount) { shake = Mathf.Max(shake, amount); }

        void ApplyLook()
        {
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            Cam.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
        }

        void Update()
        {
            var gm = GameManager.I;
            float fovTarget = FovOverride ?? (GameSettings.Fov + (IsSprinting ? 6f : 0f));
            Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, fovTarget, Time.unscaledDeltaTime * (FovOverride.HasValue ? 2f : 6f));

            if (gm != null && gm.State == GameState.Menu)
            {
                // Slow idle drift of the view behind the main menu.
                menuSwayT += Time.unscaledDeltaTime;
                Cam.transform.localRotation = Quaternion.Euler(pitch + Mathf.Sin(menuSwayT * 0.3f) * 2f, Mathf.Sin(menuSwayT * 0.17f) * 8f, 0);
                return;
            }

            bool active = (gm == null || gm.State == GameState.Playing) && !Cinematic;
            float dt = Time.deltaTime;
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            Vector2 move = Vector2.zero;
            bool sprintHeld = false;
            if (active)
            {
                if (mouse != null)
                {
                    Vector2 md = mouse.delta.ReadValue() * 0.08f * GameSettings.Sensitivity;
                    yaw += md.x;
                    pitch = Mathf.Clamp(pitch - md.y, -85f, 85f);
                }
                if (kb != null)
                {
                    if (kb.wKey.isPressed) move.y += 1;
                    if (kb.sKey.isPressed) move.y -= 1;
                    if (kb.dKey.isPressed) move.x += 1;
                    if (kb.aKey.isPressed) move.x -= 1;
                    sprintHeld = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                    if (kb.fKey.wasPressedThisFrame && Flashlight != null)
                    {
                        Flashlight.enabled = !Flashlight.enabled;
                        AudioManager.Play2D(Sfx.Tick, 0.8f);
                    }
                }
            }
            if (active && ScriptedMove != Vector2.zero) move = ScriptedMove; // used by the automated play-test
            if (move.sqrMagnitude > 1) move.Normalize();

            // Stamina
            IsSprinting = sprintHeld && move.y > 0.1f && !exhausted && Stamina01 > 0f;
            if (IsSprinting)
            {
                Stamina01 -= dt / SprintDuration;
                lastSprintTime = Time.time;
                if (Stamina01 <= 0) { Stamina01 = 0; exhausted = true; }
            }
            else if (Time.time - lastSprintTime > 0.8f)
            {
                Stamina01 = Mathf.Min(1f, Stamina01 + dt / 6f);
                if (exhausted && Stamina01 > 0.35f) exhausted = false;
            }

            float speed = IsSprinting ? SprintSpeed : WalkSpeed;
            Vector3 wish = (transform.right * move.x + transform.forward * move.y) * speed;

            if (cc.isGrounded && yVel < 0) yVel = -2f;
            yVel += Physics.gravity.y * dt;
            if (cc.enabled && !Cinematic) cc.Move((wish + Vector3.up * yVel) * dt);

            transform.rotation = Quaternion.Euler(0, yaw, 0);

            // Head bob + footsteps
            Vector3 hv = cc.velocity; hv.y = 0;
            float hs = hv.magnitude;
            if (hs > 0.2f && cc.isGrounded)
            {
                bobT += dt * (IsSprinting ? 13f : 9f);
                stepDist += hs * dt;
                float stride = IsSprinting ? 2.4f : 1.9f;
                if (stepDist > stride)
                {
                    stepDist = 0;
                    var area = Progression.I != null ? Progression.I.CurrentArea : Area.Cafe;
                    float pitchVar = area == Area.Bunker || area == Area.Stairs ? 0.75f : 1f;
                    AudioManager.Play2D(Random.value < 0.5f ? Sfx.Footstep : Sfx.FootstepB, IsSprinting ? 0.45f : 0.3f, pitchVar * Random.Range(0.9f, 1.1f));
                }
            }
            else bobT = Mathf.Lerp(bobT, Mathf.Round(bobT / Mathf.PI) * Mathf.PI, dt * 5f);

            float bobAmt = IsSprinting ? 0.055f : 0.03f;
            Vector3 camPos = new Vector3(Mathf.Cos(bobT * 0.5f) * bobAmt * 0.5f, EyeHeight + Mathf.Sin(bobT) * bobAmt, 0);
            shake = Mathf.MoveTowards(shake, 0, Time.unscaledDeltaTime * 1.5f);
            Vector3 sh = Random.insideUnitSphere * shake * 0.06f;
            Cam.transform.localPosition = camPos + sh;
            Cam.transform.localRotation = Quaternion.Euler(pitch + sh.y * 20f, sh.x * 20f, sh.z * 15f);
        }
    }
}
